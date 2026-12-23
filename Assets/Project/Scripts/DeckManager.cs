using System.Collections.Generic;
using Nava_sprint.Cards;
using UnityEngine;

public class DeckManager : MonoBehaviour
{
    public List<CardData> allCards = new List<CardData>();

    private int _currentIndex = 0;
    
    void Start()
    {
        var cards = Resources.LoadAll<CardData>("Cards");
        
        Debug.Log(cards[1]);
        
        allCards.AddRange(cards);

        HandManager hand = FindAnyObjectByType<HandManager>();
        for (int i = 0; i < 6; i++)
        {
            DrawCard(hand);
        }
    }

    public void DrawCard(HandManager handManager)
    {
        if (allCards.Count == 0)
            return;

        var nextCard = allCards [_currentIndex];
        handManager.AddCardToHand(new CardInstance(nextCard));
        _currentIndex = (_currentIndex +1 ) % allCards.Count;
    }
}
