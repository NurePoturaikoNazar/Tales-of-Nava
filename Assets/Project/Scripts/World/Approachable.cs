using System.Linq;
using Nava_sprint.UI;
using Nava_spritnt.Scripts.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Nava_sprint.World
{
    /// Lights up under the mouse; after a right click the hero walks up and the interaction starts.
    [RequireComponent(typeof(Collider))]
    public abstract class Approachable : MonoBehaviour
    {
        [SerializeField] private float talkDistance = 2.5f;
        [SerializeField] private Color highlight = Color.yellow;
        [SerializeField] private PlayerMovementController player;

        private Collider _collider;
        private Material[] _materials;
        private Color[] _normalColors;
        private bool _approaching;

        protected abstract Renderer[] Highlighted { get; }

        protected virtual void Start()
        {
            _collider = GetComponent<Collider>();
            _materials = Highlighted.SelectMany(r => r.materials).ToArray();
            _normalColors = _materials.Select(m => m.color).ToArray();
        }

        protected abstract void Interact();

        protected void SetHighlight(bool on)
        {
            for (var i = 0; i < _materials.Length; i++)
                _materials[i].color = on ? Color.Lerp(_normalColors[i], highlight, 0.3f) : _normalColors[i];
        }

        /// Call every frame while the object waits for the hero.
        protected void WaitForHero()
        {
            var mouse = Mouse.current;
            if (mouse == null || GameMenu.IsOpen || !player.Controllable) return;

            var hovered = !EventSystem.current.IsPointerOverGameObject() &&
                          _collider.Raycast(Camera.main.ScreenPointToRay(mouse.position.ReadValue()), out _, 100f);
            SetHighlight(hovered);
            if (mouse.rightButton.wasPressedThisFrame)
            {
                _approaching = hovered;
                if (hovered) player.MoveTo(transform.position, talkDistance);
            }

            var offset = player.transform.position - transform.position;
            offset.y = 0;
            if (!_approaching || player.IsMoving || offset.magnitude > talkDistance + 0.4f) return;

            _approaching = false;
            SetHighlight(false);
            Interact();
        }
    }
}
