using System;
using System.Collections.Generic;
using System.Linq;
using Nava_sprint.Cards;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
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
        [SerializeField] private TextMeshProUGUI saveButtonText;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI statusText;

        private Action _onSaved;
        
        private IInventoryController _inventoryController;
        
        private readonly List<InventoryCardView> _spawnedCards = new List<InventoryCardView>();
        
        [Inject] 
        public void Construct(IInventoryController inventoryController)
        {
            _inventoryController = inventoryController;
        }
        
        /// onSaved runs after a valid deck is saved, e.g. to start the battle.
        public void Open(Action onSaved = null)
        {
            _onSaved = onSaved;
            saveButtonText.text = onSaved == null ? "Зберегти" : "До бою";
            windowRoot.SetActive(true);
        }

        private void Close() => windowRoot.SetActive(false);

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            if (saveButton != null) saveButton.onClick.AddListener(HandleSaveButtonClick);
            _inventoryController.OnInventoryChanged += RefreshUI;
            
            RefreshUI();
        }
        
        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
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

            UpdateStatus();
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

            UpdateStatus();
        }
        
        private void ClearSpawnedCards()
        {
            foreach (var card in _spawnedCards)
            {
                if (card == null) continue;
                card.OnCardClicked -= HandleCardClick;
                // Destroy waits for the end of the frame, so detach to keep old cards out of the count
                card.transform.SetParent(null, false);
                Destroy(card.gameObject);
            }
            _spawnedCards.Clear();
        }

        private static List<CardInstance> CardsIn(Transform container) => container
            .GetComponentsInChildren<InventoryCardView>()
            .Select(view => view.CardInstance).ToList();

        private void UpdateStatus()
        {
            var error = DeckRules.Validate(CardsIn(deckCards).Select(card => card.Data).ToList());
            statusText.text = error ?? "Колода готова";
            saveButton.interactable = error == null;
        }

        private void HandleSaveButtonClick()
        {
            var deckCardsData = CardsIn(deckCards);
            
            var availableCardsData = CardsIn(cardInventory);
            
            _inventoryController.SaveState(deckCardsData, availableCardsData);
            
            Debug.Log("Saved");

            Close();
            _onSaved?.Invoke();
        }
        
    }
}