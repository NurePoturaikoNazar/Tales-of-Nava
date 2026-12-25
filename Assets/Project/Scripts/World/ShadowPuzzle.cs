using System;
using System.Collections;
using System.Linq;
using DG.Tweening;
using Nava_sprint.Audio;
using Nava_sprint.Battle;
using Nava_sprint.Cards;
using Nava_sprint.Dialogue;
using Nava_sprint.Inventory;
using Nava_sprint.UI;
using Nava_spritnt.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Zenject;

namespace Nava_sprint.World
{
    /// Three things turn in front of a candle until their shadows make a heart. The things are modelled so that 0 degrees is the answer.
    public class ShadowPuzzle : Approachable
    {
        [Serializable]
        private class Item
        {
            public Transform body;
            public float startAngle;
            public bool symmetric; // looks the same after half a turn
        }

        [Serializable]
        private class Hint
        {
            public float second;
            [TextArea] public string text;
        }

        public const float Tolerance = 7f;
        private const float DegreesPerSecond = 60f;
        private const float DegreesPerScreen = 400f;
        private const float HintSeconds = 7f;
        private const float SolvedLight = 1.8f;

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Item[] items;
        [SerializeField] private Renderer sheet;
        [SerializeField, ColorUsage(false, true)] private Color heartColor = Color.red;
        [SerializeField] private TalkCandle candle;
        [SerializeField] private Flicker beam; // casts the shadows
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Transform shot;
        [SerializeField] private float shotDistance = 3.4f;
        [SerializeField] private CardData reward;

        [Header("Hints")]
        [SerializeField] private DialogueData speaker;
        [SerializeField] private Hint[] hints;

        [Header("Window")]
        [SerializeField] private CanvasGroup window;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private MenuList list;
        [SerializeField] private Button leave;
        [SerializeField] private CanvasGroup hintGroup;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private CanvasGroup rewardGroup;
        [SerializeField] private InventoryCardView rewardCard;
        [SerializeField] private TextMeshProUGUI rewardTitle;
        [SerializeField] private TextMeshProUGUI rewardText;
        [SerializeField] private Button take;

        private BattleSession _session;
        private IInventoryController _inventory;
        private Material _sheet;
        private Color _cloth;
        private Vector3 _beamPlace;
        private float[] _angles;
        private bool _playing;
        private bool _dragging;
        private bool _taken;
        private float _time;
        private int _nextHint;

        public bool IsOpen { get; private set; }

        protected override Renderer[] Highlighted => items.Select(item => item.body.GetComponent<Renderer>()).ToArray();

        [Inject]
        public void Construct(BattleSession session, IInventoryController inventory)
        {
            _session = session;
            _inventory = inventory;
        }

        protected override void Start()
        {
            base.Start();
            _sheet = sheet.material;
            _cloth = _sheet.color;
            _beamPlace = beam.transform.localPosition;
            _angles = _session.PuzzleAngles ??= items.Select(item => item.startAngle).ToArray();
            for (var i = 0; i < items.Length; i++) Turn(i, 0);
            Redden(_session.PuzzleSolved ? 1 : 0);
            window.gameObject.SetActive(false);
            leave.onClick.AddListener(() => { if (_playing) Leave(); });
            take.onClick.AddListener(() => _taken = true);
        }

        private void OnDestroy()
        {
            if (IsOpen) GameMenu.EscapeTaken = false;
        }

        private void Update()
        {
            if (!IsOpen && !_session.PuzzleSolved) WaitForHero();
            if (!_playing) return;

            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                Leave();
                return;
            }
            ReadInput(keys);
            SayHints();
            var closeness = 1 - items.Select((item, i) => Error(_angles[i], item.symmetric) / (item.symmetric ? 90 : 180)).Average();
            SetLight(Mathf.Lerp(0.45f, 1.1f, closeness * closeness));
            if (items.Select((item, i) => Error(_angles[i], item.symmetric)).All(error => error < Tolerance)) StartCoroutine(Solve());
        }

        /// Degrees left to the answer.
        public static float Error(float angle, bool symmetric)
        {
            var error = Mathf.Abs(Mathf.DeltaAngle(angle, 0));
            return symmetric ? Mathf.Min(error, 180 - error) : error;
        }

        // ---------- opening and leaving ----------

        protected override void Interact()
        {
            IsOpen = true;
            GameMenu.EscapeTaken = true;
            cameraFollow.Focus(shot, shotDistance);
            controls.alpha = 1;
            hintGroup.alpha = 0;
            rewardGroup.gameObject.SetActive(false);
            window.gameObject.SetActive(true);
            window.DOKill();
            window.alpha = 0;
            window.DOFade(1, 0.5f).SetDelay(0.7f).SetLink(gameObject).OnComplete(() => _playing = true);
        }

        private void Leave()
        {
            _playing = _dragging = false;
            Sounds.Play(Sfx.Button);
            if (!_session.PuzzleSolved) SetLight(1);
            cameraFollow.Release();
            window.DOKill();
            window.DOFade(0, 0.3f).SetLink(gameObject).OnComplete(() =>
            {
                window.gameObject.SetActive(false);
                IsOpen = GameMenu.EscapeTaken = false;
            });
        }

        // ---------- turning ----------

        private void ReadInput(Keyboard keys)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    var under = ItemUnder(mouse.position.ReadValue());
                    _dragging = under >= 0;
                    if (_dragging) list.Select(under);
                }
                if (!mouse.leftButton.isPressed) _dragging = false;
                if (_dragging) Turn(list.Index, -mouse.delta.ReadValue().x / Screen.width * DegreesPerScreen);
            }

            if (keys == null) return;
            for (var i = 0; i < items.Length; i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) list.Select(i);
            var turn = (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0) - (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0);
            if (turn != 0) Turn(list.Index, turn * DegreesPerSecond * Time.deltaTime);
        }

        private int ItemUnder(Vector2 point)
        {
            var ray = Camera.main.ScreenPointToRay(point);
            var found = -1;
            var nearest = float.MaxValue;
            for (var i = 0; i < items.Length; i++)
            {
                if (!items[i].body.GetComponent<Collider>().Raycast(ray, out var hit, 20) || hit.distance > nearest) continue;
                nearest = hit.distance;
                found = i;
            }
            return found;
        }

        private void Turn(int index, float degrees)
        {
            _angles[index] += degrees;
            items[index].body.localRotation = Quaternion.Euler(0, _angles[index], 0);
        }

        private void SetLight(float level)
        {
            candle.SetLevel(level);
            beam.Level = level;
        }

        // ---------- hints ----------

        private void SayHints()
        {
            _time += Time.deltaTime;
            if (_nextHint >= hints.Length || _time < hints[_nextHint].second) return;

            hintText.text = hints[_nextHint++].text;
            hintGroup.DOKill();
            DOTween.Sequence().SetTarget(hintGroup).SetLink(gameObject)
                .Append(hintGroup.DOFade(1, 0.4f)).AppendInterval(HintSeconds).Append(hintGroup.DOFade(0, 0.8f));
            StartCoroutine(Mumble());
        }

        private IEnumerator Mumble()
        {
            var voice = speaker.voice;
            for (var i = 0; i < hintText.text.Length / voice.lettersPerSecond * voice.syllablesPerSecond && _playing; i++)
            {
                Sounds.Play(voice.syllables, voice.volume, voice.pitch, voice.pitchSpread);
                yield return new WaitForSeconds(1 / voice.syllablesPerSecond);
            }
        }

        // ---------- the end ----------

        private IEnumerator Solve()
        {
            _playing = _dragging = false;
            // Given at once, so nothing can be lost during the show
            _session.PuzzleSolved = true;
            _session.UsedAnswers.Add($"{speaker.speaker}/shadow"); // nothing left to ask the innkeeper
            _inventory.AddCard(reward);

            controls.DOFade(0, 0.3f).SetLink(gameObject);
            hintGroup.DOKill();
            hintGroup.DOFade(0, 0.3f).SetLink(gameObject);
            for (var i = 0; i < items.Length; i++)
            {
                var answer = Mathf.Round(_angles[i] / (items[i].symmetric ? 180 : 360)) * (items[i].symmetric ? 180 : 360);
                _angles[i] = answer;
                items[i].body.DOLocalRotate(new Vector3(0, answer, 0), 0.6f).SetEase(Ease.OutCubic).SetLink(gameObject);
            }
            SetLight(1);
            yield return new WaitForSeconds(0.7f);

            Sounds.Play(Sfx.Magic);
            yield return DOVirtual.Float(0, 1, 0.9f, Redden).SetLink(gameObject).WaitForCompletion();
            for (var i = 0; i < 3; i++)
            {
                Sounds.Play(Sfx.Heartbeat);
                yield return DOVirtual.Float(0, 1, 0.85f, Beat).SetEase(Ease.Linear).SetLink(gameObject).WaitForCompletion();
            }

            rewardCard.HasTooltip = false;
            rewardCard.GetComponent<CardMovement>().enabled = false;
            rewardCard.Initialize(new CardInstance(reward));
            rewardTitle.text = $"Нова картка: {reward.cardName}";
            rewardText.text = reward.description;
            rewardGroup.gameObject.SetActive(true);
            rewardGroup.alpha = 0;
            rewardGroup.DOFade(1, 0.4f).SetLink(gameObject);
            var size = rewardCard.transform.localScale;
            rewardCard.transform.localScale = size * 0.7f;
            rewardCard.transform.DOScale(size, 0.5f).SetEase(Ease.OutBack).SetLink(gameObject);
            Sounds.Play(Sfx.Heal);

            _taken = false;
            yield return new WaitForSeconds(0.4f);
            while (!_taken)
            {
                var keys = Keyboard.current;
                _taken |= keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame);
                yield return null;
            }
            Leave();
        }

        // The sheet glows, so only the shadow looks red
        private void Redden(float amount)
        {
            _sheet.SetColor(Emission, heartColor * amount);
            // A darker cloth in a stronger light looks the same, but its shadow gets deeper
            _sheet.color = Color.Lerp(_cloth, _cloth * 0.55f, amount);
            beam.Level = Mathf.Lerp(1, SolvedLight, amount);
        }

        // Two quick strokes and a rest: the flame moves closer to the things and their shadow grows
        private void Beat(float time)
        {
            var stroke = Mathf.Max(Stroke(time, 0.12f), 0.6f * Stroke(time, 0.42f));
            beam.transform.localPosition = _beamPlace + Vector3.forward * (0.025f * stroke);
            Redden(1 + 0.7f * stroke);
        }

        private static float Stroke(float time, float at) => Mathf.Max(0, 1 - Mathf.Abs(time - at) / 0.13f);
    }
}
