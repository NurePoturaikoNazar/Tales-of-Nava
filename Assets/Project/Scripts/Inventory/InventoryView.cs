using System.Collections.Generic;
using Nava_sprint.Cards;
using UnityEngine;
using Zenject;


namespace Nava_sprint.Inventory
{
    public class InventoryView : MonoBehaviour
    {
        [SerializeField] private Transform cardInventory;
        [SerializeField] private Transform deckCards;
        
        [SerializeField] private InventoryCardView cardPrefab;
        
        [SerializeField] private GameObject windowRoot;
        
        private IInventoryController _inventoryController;
        
        [Inject] 
        public void Construct(IInventoryController inventoryController)
        {
            _inventoryController = inventoryController;
        }

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            _inventoryController.GetInventory();
            _inventoryController.GetDeck();
            
            transform.SetAsLastSibling();
            var allOwnedCards = _inventoryController.GetInventory();
            foreach (var cardInstance in allOwnedCards)
            {
                var cardVisual = Instantiate(cardPrefab, cardInventory);
                cardVisual.Initialize(cardInstance);
                
                cardVisual.OnCardClicked += (clickedView) =>
                {
                    var result = _inventoryController.HandleCardClick(cardInstance);

                    switch (result)
                    {
                        case CardMoveResult.MovedToDeck:
                        case CardMoveResult.MovedToInventory:
                            UpdateCardVisualPosition(clickedView, result);
                            break;
                        case CardMoveResult.Failed:
                        case CardMoveResult.DeckFull:
                            Debug.Log(result);
                            break;
                        
                    }
                };
            }
        }
        
        private void UpdateCardVisualPosition(InventoryCardView clickedCard, CardMoveResult result)
        {
            switch (result)
            {
                case CardMoveResult.MovedToDeck:
                    clickedCard.transform.SetParent(deckCards, false);
                    break;
                case CardMoveResult.MovedToInventory:
                    clickedCard.transform.SetParent(cardInventory, false);
                    break;
            }
        }
    }
}