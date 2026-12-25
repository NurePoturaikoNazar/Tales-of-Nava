using DG.Tweening;
using Nava_sprint.Battle;
using Nava_sprint.Dialogue;
using Nava_sprint.Inventory;
using Nava_sprint.UI;
using Nava_spritnt.Scripts.Player;
using UnityEngine;
using Zenject;

namespace Nava_sprint.World
{
    /// Right click: the hero walks up and talks, the talk can lead to a battle.
    public class BattleNpc : Approachable
    {
        // Must be unique: the battle result finds its opponent by name
        [SerializeField] private string enemyName;
        [SerializeField] private Sprite portrait;
        [SerializeField] private AiCharacter character;
        [SerializeField] private InventoryView deckWindow;

        [Header("Conversation")]
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private DialogueView dialogueView;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Transform shot; // the close camera
        [SerializeField] private TalkCandle candle;
        [SerializeField] private string[] gestures; // animator states
        [SerializeField] private float turnTime = 0.6f;

        private BattleSession _session;
        private Animator _animator;
        private Quaternion _rotation;
        private int _gesture;

        protected override Renderer[] Highlighted => new[] { GetComponentInChildren<Renderer>() };

        [Inject]
        public void Construct(BattleSession session) => _session = session;

        protected override void Start()
        {
            base.Start();
            _animator = GetComponent<Animator>();
            _animator.Play("Idle", 0, Random.value); // the guests must not breathe in step
            _rotation = transform.rotation;

            // Everybody has something to say after a battle
            if (_session.LastBattleWon is not { } won || _session.EnemyName != enemyName) return;
            _session.LastBattleWon = null;
            Talk(won ? DialogueData.Won : DialogueData.Lost);
        }

        private void Update() => WaitForHero();

        protected override void Interact()
        {
            var known = !_session.UsedAnswers.Add(enemyName);
            var praises = _session.PuzzleSolved && dialogue.Has(DialogueData.Solved) && _session.UsedAnswers.Add(enemyName + "/" + DialogueData.Solved);
            Talk(praises ? DialogueData.Solved : known ? DialogueData.Again : DialogueData.First);
        }

        private void Talk(string firstLine)
        {
            var toCamera = shot.position - transform.position;
            toCamera.y = 0;
            transform.DOKill();
            transform.DORotateQuaternion(Quaternion.LookRotation(toCamera), turnTime).SetLink(gameObject);
            SetHighlight(false);
            cameraFollow.Focus(shot, toCamera.magnitude);
            dialogueView.Open(dialogue, firstLine, candle, Speak, EndTalk);
        }

        private void Speak(bool speaking)
        {
            // Never the same gesture twice in a row
            if (speaking) _gesture = (_gesture + Random.Range(1, gestures.Length)) % gestures.Length;
            _animator.CrossFadeInFixedTime(speaking ? gestures[_gesture] : "Idle", 0.35f);
        }

        private void EndTalk(bool battle)
        {
            cameraFollow.Release();
            transform.DORotateQuaternion(_rotation, turnTime).SetLink(gameObject);
            if (battle) deckWindow.Open(StartBattle);
        }

        private void StartBattle()
        {
            _session.EnemyName = enemyName;
            _session.EnemyPortrait = portrait;
            _session.EnemyCharacter = character;
            Loader.Load(Loader.Battle, true);
        }
    }
}
