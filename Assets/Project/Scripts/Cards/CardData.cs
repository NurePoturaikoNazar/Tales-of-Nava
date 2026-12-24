using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nava_sprint.Cards {

[CreateAssetMenu (fileName = "New CARD", menuName = "Card")]
public class CardData : ScriptableObject
{
    public Sprite cardArt;
    [Range(0, 1)] public float artFocus = 0.35f; // height of the face, from the top, for the strip in the deck list
    // ...
    public string cardName; 
    public int cardHealth;
    public int cardDamage;
    public int cardManaCost;

    public CardEffect effect;
    public int effectValue;
    [TextArea] public string description;
    public string shortDescription; // printed on the card, the full text is in the tooltip

    // False for cards the player does not own at the start (puzzle reward, cards outside the demo)
    public bool availableFromStart = true;

    public CardType cardType;   // Unit, Building, Support
    public CardFaction cardFaction; // Undead, Faint, Neutral
    public RangeType rangeType; // Melee, Ranged

    //enums values

    public enum CardType
    {
        Unit,
        Building,
        Support,
    }

    public enum CardFaction
    {
        Undead,
        Faint,
        Neutral,
    }

    public enum CardEffect
    {
        None,
        DrawCard,
        HealWeakestAlly,
        WeakenEnemyUnit,
        AttackAnyLine,
        HealInsteadOfAttack,
        Heal,
        BuffAllies,
        Damage,
    }

    public enum RangeType
    {
        Melee,
        Ranged,
    }
}

}