using Nava_sprint.Inventory;
using Nava_spritnt.Scripts.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Nava_sprint.World
{
    public class WorldUI : MonoBehaviour
    {
        [SerializeField] private Button deckButton;
        [SerializeField] private InventoryView deckWindow;
        [SerializeField] private PlayerMovementController player;

        private void Start() => deckButton.onClick.AddListener(() => deckWindow.Open());

        // The hero must not walk while the player clicks cards
        private void Update() => player.enabled = !deckWindow.gameObject.activeSelf;
    }
}
