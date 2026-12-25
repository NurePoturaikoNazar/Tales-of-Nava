using System;
using System.Collections.Generic;
using System.Linq;
using Nava_sprint.Cards;

namespace Nava_sprint.Battle
{
    public enum AiCharacter { Balanced, Aggressive, Defensive }

    /// What an opponent values, in points of card health. The defaults are tuned on simulated battles.
    public class AiStyle
    {
        public float Damage = 0.5f;
        public float OwnHero = 1.8f;
        public float EnemyHero = 1.8f;
        public float OwnHealth = 1f;
        public float Mana = 2.4f; // the higher, the more the opponent saves up and the less often it acts
        public float Cover = 0.3f;
        public float Threat = 1.5f;
        public float Whim; // how much worse than the best an action may be and still be chosen

        public static AiStyle Of(AiCharacter character) => character switch
        {
            AiCharacter.Aggressive => new AiStyle { Damage = 0.9f, OwnHero = 1.4f, EnemyHero = 3f, Mana = 2.6f, Threat = 0.4f, Whim = 2.6f },
            AiCharacter.Defensive => new AiStyle { OwnHero = 2.2f, EnemyHero = 1.3f, OwnHealth = 1.25f, Mana = 2.7f, Cover = 0.8f },
            _ => new AiStyle(),
        };
    }

    /// Opponent shared by all enemies: tries sequences of actions for the whole turn and starts the best one.
    /// It sees only what a player would see: not the other hand and not the order of the deck.
    public static class EnemyAi
    {
        private const int BeamWidth = 6;

        // The same for every character, in the same points as AiStyle
        private const float CardWorth = 1f;
        private const float HandWorth = 1.6f;
        private const float IdleMelee = 0.5f; // part of the damage worth left to a melee card on the back line
        private const float FullHandPenalty = 5f;

        private enum Kind { Play, Move, Attack, Discard }

        // Cards are remembered by their places in the lists, so an action fits any copy of the battle
        private struct Move
        {
            public Kind Kind;
            public int Card; // in the hand for Play and Discard, on the own board otherwise
            public Line Line;
            public int Target; // -1 is a hero or nothing, own cards for healing, enemy cards otherwise
        }

        private class Plan
        {
            public BattleState Battle;
            public Move First;
            public float Drawn; // cards taken from the deck are unknown, only their number counts
            public float Score;
        }

        /// Performs one action for the side whose turn it is. Returns false when nothing useful is left.
        public static bool Step(BattleState battle, AiStyle style = null, Random random = null)
        {
            style ??= new AiStyle();
            var start = new Plan { Battle = battle.CloneForPlanning() };
            start.Score = Evaluate(start, style);
            var best = start;
            var firsts = new Dictionary<Move, float>(); // how good a turn that begins with this action can be
            var beam = new List<Plan> { start };
            while (beam.Count > 0)
            {
                var next = new List<Plan>();
                foreach (var plan in beam)
                {
                    foreach (var move in Moves(plan.Battle))
                    {
                        var copy = plan.Battle.CloneForPlanning();
                        var draws = move.Kind == Kind.Play && copy.Current.Hand[move.Card].Data.effect == CardData.CardEffect.DrawCard;
                        if (Perform(copy, move) != null) continue;
                        var child = new Plan
                        {
                            Battle = copy,
                            First = plan == start ? move : plan.First,
                            Drawn = plan.Drawn + (draws ? 1 : 0),
                        };
                        child.Score = Evaluate(child, style);
                        next.Add(child);
                        firsts[child.First] = Math.Max(child.Score, firsts.GetValueOrDefault(child.First, float.MinValue));
                        if (child.Score > best.Score + 0.001f) best = child;
                    }
                }
                // The same actions in another order give the same score and mana, one of them is enough
                beam = next.Where(p => p.Battle.Winner == null)
                    .GroupBy(p => (p.Score, p.Battle.Current.Mana)).Select(g => g.First())
                    .OrderByDescending(p => p.Score).Take(BeamWidth).ToList();
            }
            if (best == start) return false;

            // A won battle is never given away
            var first = best.First;
            if (style.Whim > 0 && random != null && best.Battle.Winner == null)
            {
                var tempting = firsts.Where(f => f.Value > start.Score && f.Value >= best.Score - style.Whim).Select(f => f.Key).ToList();
                if (tempting.Count > 0) first = tempting[random.Next(tempting.Count)];
            }
            return Perform(battle, first) == null;
        }

        private static string Perform(BattleState battle, Move move)
        {
            var me = battle.Current;
            var card = move.Kind == Kind.Play || move.Kind == Kind.Discard ? me.Hand[move.Card] : me.Board.ElementAt(move.Card);
            if (move.Kind == Kind.Discard) return battle.DiscardCard(card);
            if (move.Kind == Kind.Move) return battle.MoveUnit(card, move.Line);

            var ownTarget = card.Data.effect == CardData.CardEffect.Heal || BattleState.Heals(card);
            var target = move.Target < 0 ? null : (ownTarget ? me : battle.Opponent).Board.ElementAt(move.Target);
            return move.Kind == Kind.Play ? battle.PlayCard(card, move.Line, target) : battle.Attack(card, target);
        }

        private static IEnumerable<Move> Moves(BattleState battle)
        {
            var me = battle.Current;
            var own = me.Board.ToList();
            var enemies = battle.Opponent.Board.ToList();

            for (var i = 0; i < me.Hand.Count; i++)
            {
                var card = me.Hand[i];
                if (me.Hand.Count >= BattleState.MaxHand) yield return new Move { Kind = Kind.Discard, Card = i };
                if (card.CurrentManaCost > me.Mana) continue;

                var effect = card.Data.effect;
                var needsEnemy = effect == CardData.CardEffect.Damage || battle.NeedsUnitTarget(card);
                var targets = needsEnemy ? enemies.Count : effect == CardData.CardEffect.Heal ? own.Count : 0;
                for (var target = needsEnemy ? 0 : -1; target < targets; target++)
                {
                    if (card.CardType == CardData.CardType.Support || me.HasRoom(Line.Front))
                        yield return new Move { Kind = Kind.Play, Card = i, Line = Line.Front, Target = target };
                    if (card.CardType != CardData.CardType.Support && me.HasRoom(Line.Back))
                        yield return new Move { Kind = Kind.Play, Card = i, Line = Line.Back, Target = target };
                }
            }

            for (var i = 0; i < own.Count && me.Mana > 0; i++)
            {
                var other = i < me.Front.Count ? Line.Back : Line.Front;
                if (own[i].CanMove && me.HasRoom(other)) yield return new Move { Kind = Kind.Move, Card = i, Line = other };
                if (own[i].HasAttacked) continue;
                var targets = BattleState.Heals(own[i]) ? own : enemies;
                for (var target = -1; target < targets.Count; target++)
                    if (battle.CheckAttack(own[i], target < 0 ? null : targets[target]) == null)
                        yield return new Move { Kind = Kind.Attack, Card = i, Target = target };
            }
        }

        private static float Evaluate(Plan plan, AiStyle style)
        {
            var battle = plan.Battle;
            var me = battle.Current;
            var enemy = battle.Opponent;
            if (battle.Winner != null) return 1000;

            var hand = me.Hand.Count + plan.Drawn;
            // Mana that the next turn would push over the limit is worth nothing
            var mana = Math.Min(me.Mana, BattleState.MaxMana - BattleState.ManaPerTurn);
            var score = SideWorth(me, style, style.OwnHero, style.OwnHealth) - SideWorth(enemy, style, style.EnemyHero, 1) +
                        hand * HandWorth + mana * style.Mana;
            if (hand >= BattleState.MaxHand) score -= FullHandPenalty;

            // Damage that can break through all own cards on the next turn
            var threat = enemy.Board.Sum(c => c.CurrentDamage) - me.Board.Sum(c => c.CurrentHealth);
            if (threat > 0) score -= threat * style.Threat;
            return score;
        }

        private static float SideWorth(BattleSide side, AiStyle style, float hero, float health)
        {
            var worth = side.HeroHealth * hero;
            foreach (var card in side.Front) worth += Worth(card, true, style, health);
            foreach (var card in side.Back) worth += Worth(card, false, style, health) + (side.Front.Count > 0 ? style.Cover : 0);
            return worth;
        }

        private static float Worth(CardInstance card, bool front, AiStyle style, float health)
        {
            var damage = card.CurrentDamage * style.Damage;
            if (!front && card.RangeType == CardData.RangeType.Melee) damage *= IdleMelee;
            return CardWorth + damage + card.CurrentHealth * health;
        }
    }
}
