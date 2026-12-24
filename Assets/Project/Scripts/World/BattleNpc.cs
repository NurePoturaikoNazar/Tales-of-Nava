using Nava_sprint.Battle;
using Nava_sprint.Inventory;
using Nava_spritnt.Scripts.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zenject;

namespace Nava_sprint.World
{
    /// Right click: the hero walks up, chooses a deck and starts the battle.
    [RequireComponent(typeof(Collider), typeof(Renderer))]
    public class BattleNpc : MonoBehaviour
    {
        // Must be unique: beaten enemies are remembered by name
        [SerializeField] private string enemyName;
        [SerializeField] private Sprite portrait;
        [SerializeField] private float talkDistance = 2.5f;
        [SerializeField] private Color highlight = Color.yellow;
        [SerializeField] private PlayerMovementController player;
        [SerializeField] private InventoryView deckWindow;

        private BattleSession _session;
        private Collider _collider;
        private Material _material;
        private Color _normalColor;
        private bool _approaching;

        [Inject]
        public void Construct(BattleSession session) => _session = session;

        private void Start()
        {
            _collider = GetComponent<Collider>();
            _material = GetComponent<Renderer>().material;
            _normalColor = _material.color;
            if (_session.Defeated.Contains(enemyName)) gameObject.SetActive(false);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || deckWindow.gameObject.activeSelf) return;

            var hovered = !EventSystem.current.IsPointerOverGameObject() &&
                          _collider.Raycast(Camera.main.ScreenPointToRay(mouse.position.ReadValue()), out _, 100f);
            _material.color = hovered ? highlight : _normalColor;
            if (mouse.rightButton.wasPressedThisFrame) _approaching = hovered;

            var offset = player.transform.position - transform.position;
            offset.y = 0;
            if (!_approaching || offset.magnitude > talkDistance) return;

            _approaching = false;
            player.Stop();
            deckWindow.Open(StartBattle);
        }

        private void StartBattle()
        {
            _session.EnemyName = enemyName;
            _session.EnemyPortrait = portrait;
            SceneManager.LoadScene("Battle");
        }
    }
}
