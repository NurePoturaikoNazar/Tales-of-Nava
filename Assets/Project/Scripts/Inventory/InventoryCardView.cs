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

        [SerializeField] private GameObject dim;
        [SerializeField] private GameObject check;

        private CardData _inventoryCardData;
        private Button _button;
        
        public event Action<InventoryCardView> OnCardClicked;
        public event Action<InventoryCardView> OnCardHovered;
        public CardInstance CardInstance { get; set; }
        public bool HasTooltip { get; set; } = true;

        public override void Initialize(CardInstance cardData)
        {
            CardInstance = cardData;
            base.Initialize(cardData);

            _inventoryCardData = cardData.Data;
            
            if (_button == null) _button = GetComponent<Button>();
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(HandleClick);
        }
        
        public void SetDimmed(bool on) => dim.SetActive(on);

        public void SetChecked(bool on) => check.SetActive(on);

        public void OnPointerEnter(PointerEventData eventData)
        {
            OnCardHovered?.Invoke(this);
            if (!HasTooltip || string.IsNullOrEmpty(_inventoryCardData.description)) return;

            tooltipText.text = $"<b>{_inventoryCardData.cardName}</b>\n{_inventoryCardData.description}";
            tooltip.gameObject.SetActive(true);
            PlaceTooltip();
        }

        // The card turns and grows while it is lifted, the tooltip must stay straight and readable
        private void LateUpdate()
        {
            if (tooltip.gameObject.activeSelf) PlaceTooltip();
        }

        private void PlaceTooltip()
        {
            // To the right of the card, or to the left when the screen ends there
            // Cards differ in size, the tooltip text does not
            var canvasScale = tooltip.GetComponentInParent<Canvas>(true).rootCanvas.scaleFactor;
            tooltip.localScale = Vector3.one * (canvasScale / transform.lossyScale.x);
            var width = TooltipOffset * transform.lossyScale.x + tooltip.rect.width * canvasScale;
            var side = transform.position.x + width > Screen.width ? -1 : 1;
            tooltip.pivot = new Vector2(side > 0 ? 0 : 1, 0.5f);
            tooltip.anchoredPosition = new Vector2(side * TooltipOffset, 0);
            tooltip.rotation = Quaternion.identity;
        }

        public void OnPointerExit(PointerEventData eventData) => tooltip.gameObject.SetActive(false);

        public void OnPointerDown(PointerEventData eventData) => tooltip.gameObject.SetActive(false);

        private void HandleClick()
        {
            OnCardClicked?.Invoke(this);
        }
    }
}