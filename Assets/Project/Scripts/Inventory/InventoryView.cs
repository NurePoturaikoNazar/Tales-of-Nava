using System.Collections.Generic;
using System.Linq;
using Nava_sprint.Cards;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Nava_sprint.Inventory
{
    public class InventoryView : MonoBehaviour
    {
        [SerializeField] private Transform cardInventory;
        [SerializeField] private Transform deckCards;
        
        [SerializeField] private InventoryCardView cardPrefab;
        
        [SerializeField] private GameObject windowRoot;
        
        [SerializeField] private Button saveButton;
        
        private IInventoryController _inventoryController;
        
        private readonly List<InventoryCardView> _spawnedCards = new List<InventoryCardView>();
        
        [Inject] 
        public void Construct(IInventoryController inventoryController)
        {
            _inventoryController = inventoryController;
        }
        
        private void OnEnable()
        {
            if (saveButton != null) saveButton.onClick.AddListener(HandleSaveButtonClick);
            _inventoryController.OnInventoryChanged += RefreshUI;
            
            RefreshUI();
        }
        
        private void OnDisable()
        {
            if (saveButton != null)saveButton.onClick.RemoveListener(HandleSaveButtonClick);
            _inventoryController.OnInventoryChanged -= RefreshUI;
        }
        
        private void RefreshUI()
        {
            if (_inventoryController == null) return;
            ClearSpawnedCards();
                
            var cardsInInventory = _inventoryController.GetAvailableCard();
            var cardsInDeck = _inventoryController.GetDeck();
                
            foreach (var cardInstance in cardsInInventory)
            {
                CreateCardVisual(cardInstance, cardInventory);
            }

            foreach (var cardInstance in cardsInDeck)
            {
                CreateCardVisual(cardInstance, deckCards);
            }
        }
        
        private void CreateCardVisual(CardInstance cardInstance, Transform container)
        {
            var cardVisual = Instantiate(cardPrefab, container);
            cardVisual.Initialize(cardInstance);
            _spawnedCards.Add(cardVisual);

            cardVisual.OnCardClicked += HandleCardClick;
        }

        private void HandleCardClick(InventoryCardView clickedCard)
        {
            if (clickedCard == null) return;
            
            if (clickedCard.transform.parent == deckCards)
            {
                clickedCard.transform.SetParent(cardInventory, false);
            }
            else if (clickedCard.transform.parent == cardInventory)
            {
                clickedCard.transform.SetParent(deckCards, false);
            }
        }
        
        private void ClearSpawnedCards()
        {
            foreach (var card in _spawnedCards)
            {
                if (card == null) continue;
                card.OnCardClicked -= HandleCardClick;
                Destroy(card.gameObject);
            }
            _spawnedCards.Clear();
        }

        private void HandleSaveButtonClick()
        {
            var deckCardsData = deckCards
                .GetComponentsInChildren<InventoryCardView>()
                .Select(view => view.CardInstance).ToList();
            
            var availableCardsData = cardInventory
                .GetComponentsInChildren<InventoryCardView>()
                .Select(view => view.CardInstance).ToList();
            
            _inventoryController.SaveState(deckCardsData, availableCardsData);
            
            Debug.Log("Saved");
        }
        
    }
}