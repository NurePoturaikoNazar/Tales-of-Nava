using System;
using System.Collections.Generic;

namespace Nava_sprint.Inventory
{
    [Serializable]
    public class InventoryDto
    {
        public List<string> DeckCardsName = new List<string>();
        public List<string> AvailableCardsName = new List<string>();
        
        public InventoryDto()
        {
            DeckCardsName = new List<string>();
            AvailableCardsName = new List<string>();
        }
    }
}