using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Nava_sprint.Cards;

[assembly: InternalsVisibleTo("Nava_sprint.Tests")]

namespace Nava_sprint.Battle
{
    public enum Line { Front, Back }

    public class BattleSide
    {
        public int HeroHealth { get; internal set; } = BattleState.MaxHeroHealth;
        public int Mana { get; internal set; } = BattleState.StartMana;
        internal int TurnsTaken;

        public List<CardInstance> Deck { get; internal set; } = new List<CardInstance>();
        public List<CardInstance> Hand { get; } = new List<CardInstance>();
        public List<CardInstance> Discard { get; } = new List<CardInstance>();
        public List<CardInstance> Front { get; } = new List<CardInstance>();
        public List<CardInstance> Back { get; } = new List<CardInstance>();

        public IEnumerable<CardInstance> Board => Front.Concat(Back);
        public List<CardInstance> Cards(Line line) => line == Line.Front ? Front : Back;
        public bool HasRoom(Line line) => Cards(line).Count < BattleState.MaxLineSize;

        /// slot null means any free place, the middle ones first. The place matters only for the look.
        internal void Place(CardInstance card, Line line, int? slot)
        {
            card.Slot = slot ?? new[] { 2, 1, 3, 0, 4 }.First(i => IsFree(line, i));
            Cards(line).Add(card);
        }

        internal BattleSide Clone(bool withHand)
        {
            var copy = new BattleSide { HeroHealth = HeroHealth, Mana = Mana };
            if (withHand) copy.Hand.AddRange(Hand.Select(c => c.Clone()));
            copy.Front.AddRange(Front.Select(c => c.Clone()));
            copy.Back.AddRange(Back.Select(c => c.Clone()));
            return copy;
        }

        internal bool IsFree(Line line, int slot) => Cards(line).All(c => c.Slot != slot);
    }

    /// Rules of one battle. Every action returns null on success or the reason it was refused.
    public class BattleState
    {
        public const int MaxHeroHealth = 10;
        public const int StartMana = 3;
        public const int MaxMana = 10;
        public const int ManaPerTurn = 2;
        public const int StartHand = 5;
        public const int MaxHand = 8;
        public const int MaxLineSize = 5;
        public const string NotEnoughMana = "Недостатньо мани";
        public const string ChooseUnit = "Оберіть ворожого юніта, якому зменшити атаку";
        private const string SlotTaken = "Це місце вже зайняте";
        private const int ActionCost = 1;
        private const int BuffTurns = 2;

        private readonly Random _random;

        public BattleSide Player { get; } = new BattleSide();
        public BattleSide Enemy { get; } = new BattleSide();
        public BattleSide Current { get; private set; }
        public BattleSide Opponent => Current == Player ? Enemy : Player;
        public BattleSide Winner { get; private set; }

        /// The played card that waits for ChooseUnitToWeaken. The effect is lost when the turn ends.
        public CardInstance Weakener { get; private set; }

        // For animations: raised right after the action, before the caller redraws the field
        public event Action<CardInstance, CardInstance> Attacked;
        public event Action<CardInstance> SupportPlayed;

        public BattleState(IEnumerable<CardData> playerDeck, IEnumerable<CardData> enemyDeck, Random random)
        {
            _random = random;
            Setup(Player, playerDeck);
            Setup(Enemy, enemyDeck);
            Current = Player;
            StartTurn();
        }

        private BattleState(BattleState other)
        {
            _random = new Random(0);
            Player = other.Player.Clone(other.Current == other.Player);
            Enemy = other.Enemy.Clone(other.Current == other.Enemy);
            Current = other.Current == other.Player ? Player : Enemy;
            Winner = other.Winner == null ? null : other.Winner == other.Player ? Player : Enemy;
        }

        /// A copy to try actions on, without what the current side cannot know: the decks and the other hand.
        internal BattleState CloneForPlanning() => new BattleState(this);

        /// target is needed only by cards that affect one card; null means the own hero for healing.
        public string PlayCard(CardInstance card, Line line, CardInstance target = null, int? slot = null)
        {
            if (Winner != null) return "Бій завершено";
            if (!Current.Hand.Contains(card)) return "Цієї картки немає на руці";
            if (card.CurrentManaCost > Current.Mana) return NotEnoughMana;

            var value = card.Data.effectValue;
            if (card.CardType == CardData.CardType.Support)
            {
                switch (card.Data.effect)
                {
                    case CardData.CardEffect.Heal:
                        if (target != null && !Current.Board.Contains(target)) return "Оберіть союзну картку або героя";
                        Heal(target, value);
                        break;
                    case CardData.CardEffect.Damage:
                        if (!Opponent.Board.Contains(target)) return "Оберіть ворожу картку";
                        Damage(target, value);
                        break;
                    case CardData.CardEffect.BuffAllies:
                        if (!Current.Board.Any()) return "Немає союзних карток на полі";
                        foreach (var ally in Current.Board) ally.Buff(value, BuffTurns);
                        break;
                    default:
                        return "Картка підтримки не має ефекту";
                }
                Current.Discard.Add(new CardInstance(card.Data));
            }
            else
            {
                if (!Current.HasRoom(line)) return "На лінії немає місця";
                if (slot is int place && !Current.IsFree(line, place)) return SlotTaken;
                if (NeedsUnitTarget(card))
                {
                    if (target != null && !CanBeWeakened(target)) return ChooseUnit;
                    if (target != null) target.Weaken(value);
                    else Weakener = card;
                }
                Current.Place(card, line, slot);
            }

            Current.Mana -= card.CurrentManaCost;
            Current.Hand.Remove(card);
            if (card.CardType == CardData.CardType.Support) SupportPlayed?.Invoke(card);

            if (card.Data.effect == CardData.CardEffect.DrawCard)
                for (var i = 0; i < value && Current.Hand.Count < MaxHand; i++) Draw(Current);

            return null;
        }

        /// True when the card weakens a unit on entry and there is a unit to choose.
        public bool NeedsUnitTarget(CardInstance card) =>
            card.Data.effect == CardData.CardEffect.WeakenEnemyUnit && Opponent.Board.Any(IsUnit);

        public bool CanBeWeakened(CardInstance card) => Opponent.Board.Contains(card) && IsUnit(card);

        public string ChooseUnitToWeaken(CardInstance target)
        {
            if (Weakener == null || !CanBeWeakened(target)) return ChooseUnit;
            target.Weaken(Weakener.Data.effectValue);
            Weakener = null;
            return null;
        }

        public string MoveUnit(CardInstance card, Line line, int? slot = null)
        {
            if (Winner != null) return "Бій завершено";
            if (!Current.Board.Contains(card)) return "Оберіть свою картку";
            if (!card.CanMove) return "Будівлі не можуть рухатись";
            if (Current.Cards(line).Contains(card)) return "Юніт уже на цій лінії";
            if (!Current.HasRoom(line)) return "На лінії немає місця";
            if (slot is int place && !Current.IsFree(line, place)) return SlotTaken;
            if (Current.Mana < ActionCost) return NotEnoughMana;

            Current.Mana -= ActionCost;
            Current.Front.Remove(card);
            Current.Back.Remove(card);
            Current.Place(card, line, slot);
            return null;
        }

        /// target null means a hero: the enemy one for an attack, the own one for a healing building.
        public string Attack(CardInstance attacker, CardInstance target)
        {
            var refusal = CheckAttack(attacker, target);
            if (refusal != null) return refusal;

            Current.Mana -= ActionCost;
            attacker.MarkAsAttacked();

            if (Heals(attacker))
            {
                Heal(target, attacker.Data.effectValue);
            }
            else if (target == null)
            {
                Opponent.HeroHealth = Math.Max(0, Opponent.HeroHealth - attacker.CurrentDamage);
                if (Opponent.HeroHealth == 0) Winner = Current;
            }
            else
            {
                Damage(target, attacker.CurrentDamage);
            }
            Attacked?.Invoke(attacker, target);
            return null;
        }

        public string CheckAttack(CardInstance attacker, CardInstance target)
        {
            if (Winner != null) return "Бій завершено";
            if (!Current.Board.Contains(attacker)) return "Оберіть свою картку";
            if (attacker.HasAttacked) return "Ця картка вже діяла цього ходу";
            if (Current.Mana < ActionCost) return NotEnoughMana;

            if (Heals(attacker))
                return target == null || Current.Board.Contains(target) ? null : "Оберіть союзну картку або героя";

            if (attacker.CurrentDamage == 0) return "У картки немає атаки";
            if (attacker.RangeType == CardData.RangeType.Melee && !Current.Front.Contains(attacker))
                return "Ближня картка атакує лише з першої лінії";
            if (target == null) return Opponent.Board.Any() ? "Спершу знищіть картки суперника" : null;
            if (Opponent.Front.Contains(target)) return null;
            if (!Opponent.Back.Contains(target)) return "Оберіть ворожу картку";

            return attacker.RangeType == CardData.RangeType.Ranged ||
                   attacker.Data.effect == CardData.CardEffect.AttackAnyLine
                ? null
                : "Ближня картка дістає лише до першої лінії";
        }

        public string DiscardCard(CardInstance card)
        {
            if (Winner != null) return "Бій завершено";
            if (!Current.Hand.Remove(card)) return "Цієї картки немає на руці";
            Current.Discard.Add(new CardInstance(card.Data));
            return null;
        }

        public void EndTurn()
        {
            if (Winner != null) return;
            Weakener = null;
            foreach (var card in Current.Board) card.TickBuff();
            Current = Opponent;
            StartTurn();
        }

        /// Discarding is always possible, so it counts only when the hand is full and blocks mana.
        public bool HasActions()
        {
            if (Winner != null) return false;
            if (Weakener != null || Current.Hand.Count >= MaxHand || Current.Hand.Any(CanPlay)) return true;
            if (Current.Mana < ActionCost) return false;
            return Current.Front.Any(c => c.CanMove && Current.HasRoom(Line.Back)) ||
                   Current.Back.Any(c => c.CanMove && Current.HasRoom(Line.Front)) ||
                   Current.Board.Any(c => CheckAttack(c, null) == null ||
                                          Opponent.Board.Any(t => CheckAttack(c, t) == null));
        }

        public static bool Heals(CardInstance card) => card.Data.effect == CardData.CardEffect.HealInsteadOfAttack;

        public static bool IsDamaged(CardInstance card) => card.CurrentHealth < card.Data.cardHealth;

        private bool CanPlay(CardInstance card)
        {
            if (card.CurrentManaCost > Current.Mana) return false;
            if (card.CardType != CardData.CardType.Support)
                return Current.HasRoom(Line.Front) || Current.HasRoom(Line.Back);
            return card.Data.effect switch
            {
                CardData.CardEffect.Damage => Opponent.Board.Any(),
                CardData.CardEffect.BuffAllies => Current.Board.Any(),
                _ => true,
            };
        }

        private static bool IsUnit(CardInstance card) => card.CardType == CardData.CardType.Unit;

        private void Setup(BattleSide side, IEnumerable<CardData> deck)
        {
            side.Deck = Shuffled(deck.Select(data => new CardInstance(data)));
            for (var i = 0; i < StartHand; i++) Draw(side);
        }

        private void StartTurn()
        {
            var firstTurn = Current.TurnsTaken++ == 0;
            if (Current.Hand.Count < MaxHand)
            {
                if (!firstTurn) Current.Mana = Math.Min(MaxMana, Current.Mana + ManaPerTurn);
                Draw(Current);
            }

            foreach (var card in Current.Board) card.ResetTurnState();

            foreach (var healer in Current.Board.Where(c => c.Data.effect == CardData.CardEffect.HealWeakestAlly))
                Current.Board.Where(IsDamaged).OrderBy(c => c.CurrentHealth).FirstOrDefault()?.Heal(healer.Data.effectValue);
        }

        private void Draw(BattleSide side)
        {
            if (side.Deck.Count == 0)
            {
                side.Deck = Shuffled(side.Discard);
                side.Discard.Clear();
            }
            if (side.Deck.Count == 0) return;

            side.Hand.Add(side.Deck[0]);
            side.Deck.RemoveAt(0);
        }

        private List<CardInstance> Shuffled(IEnumerable<CardInstance> cards) => cards.OrderBy(_ => _random.Next()).ToList();

        private void Heal(CardInstance target, int amount)
        {
            if (target != null) target.Heal(amount);
            else Current.HeroHealth = Math.Min(MaxHeroHealth, Current.HeroHealth + amount);
        }

        private void Damage(CardInstance target, int amount)
        {
            target.TakeDamage(amount);
            if (target.IsAlive) return;

            var side = Opponent;
            var diedInFront = side.Front.Remove(target);
            side.Back.Remove(target);
            side.Discard.Add(new CardInstance(target.Data));

            // The second line steps forward only when the first one was destroyed, not when it was never filled
            if (diedInFront && side.Front.Count == 0)
            {
                side.Front.AddRange(side.Back);
                side.Back.Clear();
            }
        }
    }
}
