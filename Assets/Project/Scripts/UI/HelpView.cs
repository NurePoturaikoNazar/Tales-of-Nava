using System.Linq;
using Nava_sprint.Cards;
using Nava_sprint.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Nava_sprint.UI
{
    public class HelpView : MonoBehaviour
    {
        [SerializeField] private MenuList tabs;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private Button back;
        [SerializeField] private GameMenu menu;

        [Header("Cards")]
        [SerializeField] private InventoryCardView cardPrefab;
        [SerializeField] private Transform cardGrid;
        [SerializeField] private InventoryCardView preview;
        [SerializeField] private TextMeshProUGUI cardName;
        [SerializeField] private TextMeshProUGUI cardTraits;
        [SerializeField] private TextMeshProUGUI cardText;

        private IInventoryController _inventory;
        private InventoryCardView _shown;
        private int _count;

        [Inject]
        public void Construct(IInventoryController inventory) => _inventory = inventory;

        private void Awake()
        {
            tabs.Moved += ShowPage;
            back.onClick.AddListener(menu.Back);
            preview.HasTooltip = false;
            preview.GetComponent<CardMovement>().enabled = false;
        }

        // The hero can find new cards while the game goes on
        private void OnEnable()
        {
            var cards = _inventory.GetDeck().Concat(_inventory.GetAvailableCard()).Select(c => c.Data)
                .OrderBy(c => c.cardManaCost).ThenBy(c => c.cardType).ThenBy(c => c.cardName, System.StringComparer.Ordinal).ToList();
            if (cards.Count == _count) return;

            _count = cards.Count;
            _shown = null;
            foreach (Transform old in cardGrid) Destroy(old.gameObject);
            foreach (var data in cards)
            {
                var view = Instantiate(cardPrefab, cardGrid);
                view.Initialize(new CardInstance(data));
                view.HasTooltip = false;
                view.GetComponent<CardMovement>().enabled = false;
                view.OnCardHovered += ShowCard;
                if (_shown == null) ShowCard(view);
            }
        }

        private void ShowPage(int index)
        {
            for (var i = 0; i < pages.Length; i++) pages[i].SetActive(i == index);
        }

        private void ShowCard(InventoryCardView view)
        {
            if (_shown != null) _shown.GetComponent<CardMovement>().SetGlow(false);
            _shown = view;
            view.GetComponent<CardMovement>().SetGlow(true);
            preview.Initialize(view.CardInstance);

            var card = view.CardInstance.Data;
            var support = card.cardType == CardData.CardType.Support;
            var type = support ? "Підтримка" : card.cardType == CardData.CardType.Building ? "Будівля" : "Юніт";
            var range = card.rangeType == CardData.RangeType.Melee ? "ближня" : "дальня";
            cardName.text = card.cardName;
            cardTraits.text = $"{type}, {Mana(card.cardManaCost)}" + (support ? "" : $", {range}\nАтака {card.cardDamage}, здоров'я {card.cardHealth}");
            cardText.text = card.description;
        }

        private static string Mana(int cost) => cost == 1 ? "1 мана" : cost < 5 ? $"{cost} мани" : $"{cost} ман";
    }
}
