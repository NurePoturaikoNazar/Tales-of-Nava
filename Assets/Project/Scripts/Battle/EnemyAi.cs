using System.Collections.Generic;
using System.Linq;
using Nava_sprint.Cards;

namespace Nava_sprint.Battle
{
    /// Basic opponent shared by all enemies.
    public static class EnemyAi
    {
        /// Performs one action for the side whose turn it is. Returns false when nothing useful is left.
        public static bool Step(BattleState battle) => 
            PlayBestCard(battle) || AttackWithAny(battle) || DiscardFromFullHand(battle);

        private static bool PlayBestCard(BattleState battle)
        {
            foreach (var card in battle.Current.Hand.OrderByDescending(c => c.CurrentManaCost).ToList())
            {
                if (!TryChooseTarget(battle, card, out var target)) continue;

                var line = card.CardType == CardData.CardType.Unit && card.RangeType == CardData.RangeType.Melee
                    ? Line.Front
                    : Line.Back;
                if (!battle.Current.HasRoom(line)) line = line == Line.Front ? Line.Back : Line.Front;

                if (battle.PlayCard(card, line, target) == null) return true;
            }
            return false;
        }

        // False when playing the card now would be a waste
        private static bool TryChooseTarget(BattleState battle, CardInstance card, out CardInstance target)
        {
            target = null;
            switch (card.Data.effect)
            {
                case CardData.CardEffect.Heal:
                    target = MostDamaged(battle.Current.Board);
                    return target != null;
                case CardData.CardEffect.Damage:
                    target = battle.Opponent.Board
                        .Where(c => c.CurrentHealth <= card.Data.effectValue)
                        .OrderByDescending(c => c.Data.cardManaCost)
                        .FirstOrDefault();
                    return target != null;
                case CardData.CardEffect.BuffAllies:
                    return battle.Current.Board.Any(c => c.CurrentDamage > 0);
                case CardData.CardEffect.WeakenEnemyUnit:
                    target = battle.Opponent.Board
                        .Where(c => c.CardType == CardData.CardType.Unit)
                        .OrderByDescending(c => c.CurrentDamage)
                        .FirstOrDefault();
                    return true;
                default:
                    return true;
            }
        }

        private static bool AttackWithAny(BattleState battle)
        {
            foreach (var attacker in battle.Current.Board.ToList())
            {
                CardInstance target;
                if (BattleState.Heals(attacker))
                {
                    target = MostDamaged(battle.Current.Board);
                    if (target == null && battle.Current.HeroHealth == BattleState.MaxHeroHealth) continue;
                }
                else
                {
                    // The lowest health is also the target one hit can destroy, if there is any
                    target = battle.Opponent.Board
                        .Where(c => battle.CheckAttack(attacker, c) == null)
                        .OrderBy(c => c.CurrentHealth)
                        .FirstOrDefault();
                }
                if (battle.Attack(attacker, target) == null) return true;
            }
            return false;
        }

        // A full hand stops mana from growing, so without this the opponent could get stuck forever
        private static bool DiscardFromFullHand(BattleState battle)
        {
            if (battle.Current.Hand.Count < BattleState.MaxHand) return false;
            return battle.DiscardCard(battle.Current.Hand.OrderByDescending(c => c.CurrentManaCost).First()) == null;
        }

        private static CardInstance MostDamaged(IEnumerable<CardInstance> cards) =>
            cards.Where(BattleState.IsDamaged)
                .OrderByDescending(c => c.Data.cardHealth - c.CurrentHealth)
                .FirstOrDefault();
    }
}
