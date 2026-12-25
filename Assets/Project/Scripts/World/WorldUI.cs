using Nava_sprint.Dialogue;
using Nava_sprint.Inventory;
using Nava_sprint.UI;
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
        [SerializeField] private DialogueView dialogue;
        [SerializeField] private ShadowPuzzle puzzle;

        private void Start() => deckButton.onClick.AddListener(() => deckWindow.Open());

        private void Update()
        {
            // The hero must not walk while the player clicks cards or talks
            var close = dialogue.IsOpen || puzzle.IsOpen;
            player.Controllable = !deckWindow.gameObject.activeSelf && !close && !GameMenu.IsOpen;
            deckButton.gameObject.SetActive(!close);
        }
    }
}
