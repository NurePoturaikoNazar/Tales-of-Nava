using System.Collections.Generic;
using System.Linq;

namespace Nava_sprint.Cards
{
    public static class DeckRules
    {
        public const int DeckSize = 12;
        public const int MaxSupport = 3;
        public const int MaxBuildings = 3;

        // Returns null when the deck is valid, otherwise the reason to show the player
        public static string Validate(IReadOnlyCollection<CardData> deck)
        {
            if (deck.Count(c => c.cardType == CardData.CardType.Support) > MaxSupport)
                return $"Не більше {MaxSupport} карт підтримки";
            if (deck.Count(c => c.cardType == CardData.CardType.Building) > MaxBuildings)
                return $"Не більше {MaxBuildings} будівель";
            if (deck.Count != DeckSize)
                return $"Карт у колоді: {deck.Count} з {DeckSize}";
            return null;
        }
    }
}
