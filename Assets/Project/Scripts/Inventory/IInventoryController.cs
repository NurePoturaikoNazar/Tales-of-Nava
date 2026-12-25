using System;
using System.Collections.Generic;
using Nava_sprint.Cards;


namespace Nava_sprint.Inventory
{
    public interface IInventoryController
    {
        event Action OnInventoryChanged;
        // Save
        void SaveState(IEnumerable<CardInstance> deckCards, IEnumerable<CardInstance> availableCards);
        
        void AddCard(CardData card);

        // Get
        IEnumerable<CardInstance> GetAvailableCard();
        IEnumerable<CardInstance> GetDeck();

        void WriteDataToFile(List<CardInstance> deckCards, List<CardInstance> availableCards);
        
    }
    
}