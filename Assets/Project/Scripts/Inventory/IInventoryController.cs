using System.Collections.Generic;
using Nava_sprint.Cards;


namespace Nava_sprint.Inventory
{
    public enum CardMoveResult
    {
        Failed,
        MovedToInventory,
        MovedToDeck,
        DeckFull,
    }
    
    public interface IInventoryController
    {
        // Save
        void SaveInventory();
        void SaveDeck();
        
        // Get
        List<CardInstance> GetInventory();
        List<CardInstance> GetDeck();

        CardMoveResult HandleCardClick(CardInstance card);
        /*
        void MoveCardToDeck(CardInstance card);
        void MoveCardToInventory(CardInstance card);
        */
    }
    
}