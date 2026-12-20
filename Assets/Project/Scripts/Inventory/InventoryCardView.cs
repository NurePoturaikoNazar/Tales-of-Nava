using System;
using Nava_sprint.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace Nava_sprint.Inventory
{
    [RequireComponent(typeof(Button))]
    public class InventoryCardView : CardView
    {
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
        
        private void HandleClick()
        {
            Debug.Log("Card Clicked" +  _inventoryCardData.cardName);
            OnCardClicked?.Invoke(this);
        }
    }
}