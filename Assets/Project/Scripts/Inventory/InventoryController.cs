using System.Collections.Generic;
using UnityEngine;
using Nava_sprint.Cards;

namespace Nava_sprint.Inventory
{
    public sealed class InventoryController : IInventoryController
    {
        private readonly List<CardInstance> _allOwnedCards = new List<CardInstance>();
        private readonly List<CardInstance> _currentDeck = new List<CardInstance>();
        
        private const int MaxDeckSize = 6;

        public InventoryController()
        {
            LoadTestData();
        }
        
        // Saving data
        public void SaveInventory()
        {
            // later
        }
        
        public void SaveDeck()
        {
            
        }

        public List<CardInstance> GetInventory()
        {
            return _allOwnedCards;
        }
        
        public List<CardInstance> GetDeck()
        {
            return _currentDeck;
        }

        private void LoadTestData()
        {
            var allCardsInResources = Resources.LoadAll<CardData>("");
            
            foreach (var cardData in allCardsInResources)
            {
                _allOwnedCards.Add(new CardInstance(cardData));
            }
            
            Debug.Log($"Loaded {allCardsInResources.Length} cards");
        }
        
        private bool MoveCardToDeck(CardInstance card)
        {
            if (card == null) return false;
            if (_currentDeck.Count >= MaxDeckSize)
            {
                Debug.Log($"Deck is already full");
                return false;
            }
            Debug.Log($"{_currentDeck.Count} cards deck");
            _allOwnedCards.Remove(card);
            _currentDeck.Add(card);
            return true;
        }

        private bool MoveCardToInventory(CardInstance card)
        {
            if (card == null) return false;
            _currentDeck.Remove(card);
            _allOwnedCards.Add(card);
            return true;
        }
        
        public CardMoveResult HandleCardClick(CardInstance card)
        {
            if (_currentDeck.Contains(card))
            {
                return MoveCardToInventory(card)
                    ? CardMoveResult.MovedToInventory
                    : CardMoveResult.Failed;
            }
            if (_allOwnedCards.Contains(card))
            {
                return MoveCardToDeck(card)
                    ? CardMoveResult.MovedToDeck
                    : CardMoveResult.DeckFull;
            }
            Debug.Log($"{_allOwnedCards.Count} cards inventory \n" +
                      $"{_currentDeck} cards in deck");
            return CardMoveResult.Failed;
        }
    }
    
    
    
}