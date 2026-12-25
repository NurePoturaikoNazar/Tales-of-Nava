using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Nava_sprint.Cards;
using Newtonsoft.Json;

namespace Nava_sprint.Inventory
{
    public sealed class InventoryController : IInventoryController
    {
        public event Action OnInventoryChanged;

        private readonly List<CardInstance> _availableCards = new List<CardInstance>();
        private readonly List<CardInstance> _deckCards = new List<CardInstance>();

        public InventoryController()
        {
            LoadTestData();
#if UNITY_EDITOR
            RestoreDeck();
#endif
        }

#if UNITY_EDITOR
        // Between Play Mode runs the deck lives until the editor is closed
        private const string EditorDeckKey = "Nava_sprint.Deck";

        private void RestoreDeck()
        {
            var names = UnityEditor.SessionState.GetString(EditorDeckKey, "").Split('\n');
            var deck = _availableCards.Where(card => names.Contains(card.CardName)).ToList();
            if (DeckRules.Validate(deck.Select(card => card.Data).ToList()) != null) return;

            _deckCards.AddRange(deck);
            _availableCards.RemoveAll(deck.Contains);
        }
#endif

        public IEnumerable<CardInstance> GetAvailableCard()
        {
            return _availableCards;
        }

        public IEnumerable<CardInstance> GetDeck()
        {
            return _deckCards;
        }

        private void LoadTestData()
        {
            var allCardsInResources = Resources.LoadAll<CardData>("Cards")
                .Where(card => card.availableFromStart).ToList();

            foreach (var cardData in allCardsInResources)
            {
                _availableCards.Add(new CardInstance(cardData));
            }

            Debug.Log($"Loaded {allCardsInResources.Count} cards");
        }

        public void AddCard(CardData card)
        {
            _availableCards.Add(new CardInstance(card));
            OnInventoryChanged?.Invoke();
        }

        public void SaveState(IEnumerable<CardInstance> deckCards, IEnumerable<CardInstance> availableCards)
        {
            if (deckCards == null || availableCards == null) return;
            if (DeckRules.Validate(deckCards.Select(card => card.Data).ToList()) != null) return;

            _availableCards.Clear();
            _deckCards.Clear();

            _availableCards.AddRange(availableCards.ToList());
            _deckCards.AddRange(deckCards.ToList());

            // debug logging
            Debug.Log($"Saving {_availableCards.Count} cards");
            Debug.Log($"Saving {_deckCards.Count} cards");

            WriteDataToFile(_deckCards, _availableCards);
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(EditorDeckKey, string.Join("\n", _deckCards.Select(card => card.CardName)));
#endif

            OnInventoryChanged?.Invoke();
        }
        
        public void WriteDataToFile(List<CardInstance> deckCards, List<CardInstance> availableCards)
        {
            var inventoryDto = new InventoryDto();
            var path = Path.Combine(Application.persistentDataPath,  "inventory.json");
            
            inventoryDto.AvailableCardsName = availableCards.Select(card => card.CardName).ToList();
            inventoryDto.DeckCardsName = deckCards.Select(card => card.CardName).ToList();
            
            var json = JsonConvert.SerializeObject(inventoryDto, Formatting.Indented);
            
            File.WriteAllText(path, json);
            
            Debug.Log(json);
            
            Debug.Log($@"Saving
                {deckCards.Count} cards in deck
                {availableCards.Count} cards in inventory
                saved in {path} ");

        }
    }
}