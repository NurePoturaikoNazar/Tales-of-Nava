using System;
using Nava_sprint.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nava_sprint.Inventory
{
    [RequireComponent(typeof(Button))]
    public class InventoryCardView : CardView, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        private const float TooltipOffset = 85f;

        [SerializeField] private RectTransform tooltip;
        [SerializeField] private TextMeshProUGUI tooltipText;

        private CardData _inventoryCardData;
        private Button _button;
        
        public event Action<InventoryCardView> OnCardClicked;
        public CardInstance CardInstance { get; set; }

        public override void Initialize(CardInstance cardData)
        {
            CardInstance = cardData;
            base.Initialize(cardData);

            _inventoryCardData = cardData.Data;
            
            if (_button == null) _button = GetComponent<Button>();
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(HandleClick);
        }
        
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (string.IsNullOrEmpty(_inventoryCardData.description)) return;

            tooltipText.text = $"<b>{_inventoryCardData.cardName}</b>\n{_inventoryCardData.description}";
            // To the right of the card, or to the left when the screen ends there
            var width = (TooltipOffset + tooltip.rect.width) * transform.lossyScale.x;
            var side = transform.position.x + width > Screen.width ? -1 : 1;
            tooltip.pivot = new Vector2(side > 0 ? 0 : 1, 0.5f);
            tooltip.anchoredPosition = new Vector2(side * TooltipOffset, 0);
            tooltip.rotation = Quaternion.identity; // cards in hand are tilted
            tooltip.gameObject.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData) => tooltip.gameObject.SetActive(false);

        public void OnPointerDown(PointerEventData eventData) => tooltip.gameObject.SetActive(false);

        private void HandleClick()
        {
            Debug.Log("Card Clicked" +  _inventoryCardData.cardName);
            OnCardClicked?.Invoke(this);
        }
    }
}