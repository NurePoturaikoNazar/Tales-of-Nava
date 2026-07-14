using UnityEngine;

namespace Nava_sprint.Cards {

public class CardInstance
{
    public CardData Data { get; }
    public string CardName => Data.cardName;
    public Sprite CardArt => Data.cardArt;
    public CardData.CardType CardType => Data.cardType;
    public CardData.CardFaction CardFaction => Data.cardFaction;
    public CardData.RangeType RangeType => Data.rangeType;

    public int CurrentHealth { get; private set; }
    public int CurrentDamage { get; private set; }
    public int CurrentManaCost { get; private set; }
    public bool HasAttacked { get; private set; }
 
    public bool CanMove => Data.cardType != CardData.CardType.Building;
    public bool IsAlive => CurrentHealth > 0;
 
    public CardInstance(CardData data)
    {
        Data = data;
 
        CurrentHealth = data.cardHealth;
        CurrentDamage = data.cardDamage;
        CurrentManaCost = data.cardManaCost;
        HasAttacked = false;
    }
 
    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
    }
    public void Heal(int amount)
    {
        if (amount <= 0) return;

        CurrentHealth = Mathf.Min(Data.cardHealth, CurrentHealth + amount);
    }
 
    public void MarkAsAttacked() => HasAttacked = true;
 
    public void ResetTurnState() => HasAttacked = false;
}

}