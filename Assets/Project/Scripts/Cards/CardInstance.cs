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
    public int CurrentDamage => Mathf.Max(0, _damage + _buff);
    public int CurrentManaCost { get; private set; }
    public bool HasAttacked { get; private set; }
    public int Slot { get; internal set; } // place on the line, 0-4

    private int _damage;
    private int _buff;
    private int _buffTurns;
 
    public bool CanMove => Data.cardType != CardData.CardType.Building;
    public bool IsAlive => CurrentHealth > 0;
 
    public CardInstance(CardData data)
    {
        Data = data;
 
        CurrentHealth = data.cardHealth;
        _damage = data.cardDamage;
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
 
    public void Weaken(int amount) => _damage = Mathf.Max(0, _damage - amount);

    public void Buff(int amount, int turns)
    {
        _buff += amount;
        _buffTurns = turns;
    }

    // Called when the owner's turn ends
    public void TickBuff()
    {
        if (_buffTurns > 0 && --_buffTurns == 0) _buff = 0;
    }

    internal CardInstance Clone() => (CardInstance)MemberwiseClone();

    public void MarkAsAttacked() => HasAttacked = true;
 
    public void ResetTurnState() => HasAttacked = false;
}

}