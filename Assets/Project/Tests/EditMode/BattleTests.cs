using System.Collections.Generic;
using System.Linq;
using Nava_sprint.Battle;
using Nava_sprint.Cards;
using Nava_sprint.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace Nava_sprint.Tests
{
    public class BattleTests
    {
        private static CardData Find(string name) => Resources.LoadAll<CardData>("Cards").Single(c => c.cardName == name);

        private static List<CardData> ValidDeck() => Resources.LoadAll<CardData>("Cards")
            .Where(c => c.availableFromStart)
            .OrderByDescending(c => c.cardType).ThenBy(c => c.name)
            .Take(DeckRules.DeckSize).ToList();

        // Player to move with empty hands and boards, so each test sets only what it needs
        private static BattleState Empty(int mana)
        {
            var battle = new BattleState(ValidDeck(), ValidDeck(), new System.Random(1));
            battle.Player.Hand.Clear();
            battle.Enemy.Hand.Clear();
            battle.Player.Mana = mana;
            return battle;
        }

        private static CardInstance Put(List<CardInstance> place, string name)
        {
            var card = new CardInstance(Find(name));
            place.Add(card);
            return card;
        }

        private static void Ok(string refusal) => Assert.IsNull(refusal);
        private static void Refused(string refusal) => Assert.IsNotNull(refusal);

        [TestCase("Селянин", CardData.CardType.Unit, 1, 1, 2, CardData.RangeType.Melee)]
        [TestCase("Відступник", CardData.CardType.Unit, 2, 3, 2, CardData.RangeType.Melee)]
        [TestCase("Домовик", CardData.CardType.Unit, 2, 2, 2, CardData.RangeType.Ranged)]
        [TestCase("Священник", CardData.CardType.Unit, 3, 2, 3, CardData.RangeType.Ranged)]
        [TestCase("Мавка", CardData.CardType.Unit, 3, 3, 2, CardData.RangeType.Ranged)]
        [TestCase("Пан", CardData.CardType.Unit, 4, 4, 5, CardData.RangeType.Melee)]
        [TestCase("Русалка", CardData.CardType.Unit, 4, 5, 3, CardData.RangeType.Ranged)]
        [TestCase("Лісовик", CardData.CardType.Unit, 5, 3, 8, CardData.RangeType.Melee)]
        [TestCase("Вій", CardData.CardType.Unit, 6, 6, 6, CardData.RangeType.Melee)]
        [TestCase("Башта лучників", CardData.CardType.Building, 3, 1, 5, CardData.RangeType.Ranged)]
        [TestCase("Церква", CardData.CardType.Building, 3, 0, 4, CardData.RangeType.Ranged)]
        [TestCase("Гармата", CardData.CardType.Building, 5, 5, 6, CardData.RangeType.Ranged)]
        public void CardMatchesDesign(string name, CardData.CardType type, int mana, int damage, int health, CardData.RangeType range)
        {
            var card = Find(name);
            Assert.AreEqual((type, mana, damage, health, range),
                (card.cardType, card.cardManaCost, card.cardDamage, card.cardHealth, card.rangeType));
        }

        [TestCase("Зцілення", 2, CardData.CardEffect.Heal, 4)]
        [TestCase("Сила Перуна", 2, CardData.CardEffect.BuffAllies, 1)]
        [TestCase("Блискавка", 3, CardData.CardEffect.Damage, 4)]
        public void SupportMatchesDesign(string name, int mana, CardData.CardEffect effect, int value)
        {
            var card = Find(name);
            Assert.AreEqual((CardData.CardType.Support, mana, effect, value),
                (card.cardType, card.cardManaCost, card.effect, card.effectValue));
        }

        [Test]
        public void PlayerStartsWith14CardsAndEarnsHealing()
        {
            var start = Resources.LoadAll<CardData>("Cards").Where(c => c.availableFromStart).ToList();
            Assert.AreEqual(14, start.Count);
            Assert.That(start, Has.No.Member(Find("Зцілення")));

            var inventory = new InventoryController();
            inventory.AddCard(Find("Зцілення"));
            Assert.That(inventory.GetDeck().Concat(inventory.GetAvailableCard()).Select(c => c.Data), Is.EquivalentTo(start.Append(Find("Зцілення"))));
        }

        [Test]
        public void DeckRulesLimitSizeAndTypes()
        {
            var units = Enumerable.Repeat(Find("Селянин"), 12).ToList();
            Ok(DeckRules.Validate(units));
            Refused(DeckRules.Validate(units.Take(11).ToList()));
            Refused(DeckRules.Validate(units.Take(8).Concat(Enumerable.Repeat(Find("Гармата"), 4)).ToList()));
            Refused(DeckRules.Validate(units.Take(8).Concat(Enumerable.Repeat(Find("Блискавка"), 4)).ToList()));
        }

        [Test]
        public void CardThatBreaksDeckRulesCannotBeAdded()
        {
            var units = Enumerable.Repeat(Find("Селянин"), 12).ToList();
            Ok(DeckRules.CheckAdd(units.Take(11).ToList(), Find("Гармата")));
            Refused(DeckRules.CheckAdd(units, Find("Пан")));
            Refused(DeckRules.CheckAdd(Enumerable.Repeat(Find("Гармата"), 3).ToList(), Find("Гармата")));
            Refused(DeckRules.CheckAdd(Enumerable.Repeat(Find("Блискавка"), 3).ToList(), Find("Блискавка")));
        }

        [Test]
        public void PlayerChoosesFreePlaceOnLine()
        {
            var battle = Empty(10);
            var pan = Put(battle.Player.Hand, "Пан");
            var villager = Put(battle.Player.Hand, "Селянин");
            Ok(battle.PlayCard(pan, Line.Front, slot: 4));
            Refused(battle.PlayCard(villager, Line.Front, slot: 4));
            Assert.AreEqual(6, battle.Player.Mana);
            Ok(battle.PlayCard(villager, Line.Back, slot: 4));
            Refused(battle.MoveUnit(villager, Line.Front, 4));
            Ok(battle.MoveUnit(villager, Line.Front));
            Assert.AreEqual((4, 2), (pan.Slot, villager.Slot), "without a choice the middle place is taken");
        }

        [Test]
        public void ExampleTurnFromDesign()
        {
            var battle = Empty(5);
            Put(battle.Player.Hand, "Пан");
            Put(battle.Player.Hand, "Мавка");
            var lightning = Put(battle.Player.Hand, "Блискавка");
            var renegade = Put(battle.Player.Back, "Відступник");
            var leshy = Put(battle.Enemy.Front, "Лісовик");
            var mermaid = Put(battle.Enemy.Back, "Русалка");

            Ok(battle.PlayCard(lightning, Line.Front, mermaid));
            Assert.AreEqual(2, battle.Player.Mana);
            Assert.IsEmpty(battle.Enemy.Back);

            Ok(battle.MoveUnit(renegade, Line.Front));
            Ok(battle.Attack(renegade, leshy));
            Assert.AreEqual(5, leshy.CurrentHealth);
            Assert.AreEqual(2, renegade.CurrentHealth, "no counter-attack");
            Assert.AreEqual(0, battle.Player.Mana);
            Assert.IsFalse(battle.HasActions());
        }

        [Test]
        public void StartGivesHandAndMana()
        {
            var battle = new BattleState(ValidDeck(), ValidDeck(), new System.Random(1));
            Assert.AreSame(battle.Player, battle.Current);
            Assert.AreEqual(BattleState.StartMana, battle.Player.Mana);
            Assert.AreEqual(BattleState.StartHand + 1, battle.Player.Hand.Count, "5 cards and the first draw");
            Assert.AreEqual(BattleState.StartHand, battle.Enemy.Hand.Count);
        }

        [Test]
        public void ManaGrowsIsCappedAndStopsWithFullHand()
        {
            var battle = Empty(3);
            battle.EndTurn();
            Assert.AreEqual(3, battle.Enemy.Mana, "no mana on the first turn");
            battle.EndTurn();
            Assert.AreEqual(5, battle.Player.Mana);

            battle.Player.Mana = 9;
            battle.EndTurn();
            battle.EndTurn();
            Assert.AreEqual(10, battle.Player.Mana);

            battle.Player.Mana = 4;
            while (battle.Player.Hand.Count < BattleState.MaxHand) Put(battle.Player.Hand, "Пан");
            battle.EndTurn();
            battle.EndTurn();
            Assert.AreEqual(4, battle.Player.Mana);
            Assert.AreEqual(BattleState.MaxHand, battle.Player.Hand.Count);
        }

        [Test]
        public void EmptyDeckIsRefilledFromUsedCards()
        {
            var battle = Empty(3);
            battle.Player.Deck.Clear();
            Ok(battle.DiscardCard(Put(battle.Player.Hand, "Пан")));
            battle.EndTurn();
            battle.EndTurn();
            Assert.AreEqual("Пан", battle.Player.Hand.Single().CardName);
            Assert.IsEmpty(battle.Player.Discard);
        }

        [Test]
        public void RangeDecidesWhichLineIsReachable()
        {
            var battle = Empty(10);
            var melee = Put(battle.Player.Front, "Пан");
            var ranged = Put(battle.Player.Back, "Русалка");
            var viy = Put(battle.Player.Front, "Вій");
            Put(battle.Enemy.Front, "Лісовик");
            var back = Put(battle.Enemy.Back, "Гармата");

            Refused(battle.Attack(melee, back));
            Refused(battle.Attack(ranged, null));
            Ok(battle.CheckAttack(viy, back));
            Ok(battle.Attack(ranged, back));
            Refused(battle.Attack(ranged, back));
        }

        [TestCase("Пан")]
        [TestCase("Вій")]
        public void MeleeAttacksOnlyFromFrontLine(string name)
        {
            var battle = Empty(10);
            var melee = Put(battle.Player.Back, name);
            Refused(battle.Attack(melee, null));
            var target = Put(battle.Enemy.Front, "Лісовик");
            Refused(battle.Attack(melee, target));
            Assert.AreEqual(10, battle.Player.Mana);

            Ok(battle.MoveUnit(melee, Line.Front));
            Ok(battle.Attack(melee, target));
        }

        [Test]
        public void BackLineStepsForwardWhenFrontIsDestroyed()
        {
            var battle = Empty(10);
            var attacker = Put(battle.Player.Front, "Пан");
            var front = Put(battle.Enemy.Front, "Селянин");
            var back = Put(battle.Enemy.Back, "Гармата");
            Ok(battle.Attack(attacker, front));
            CollectionAssert.AreEqual(new[] { back }, battle.Enemy.Front);
            Assert.IsEmpty(battle.Enemy.Back);
        }

        [Test]
        public void HeroDiesAndBattleEnds()
        {
            var battle = Empty(10);
            battle.Enemy.HeroHealth = 5;
            Ok(battle.Attack(Put(battle.Player.Front, "Вій"), null));
            Assert.AreSame(battle.Player, battle.Winner);
            Refused(battle.Attack(Put(battle.Player.Front, "Пан"), null));
        }

        [Test]
        public void LineHoldsFiveCardsAndBuildingsDoNotMove()
        {
            var battle = Empty(10);
            for (var i = 0; i < 5; i++) Put(battle.Player.Front, "Селянин");
            Refused(battle.PlayCard(Put(battle.Player.Hand, "Селянин"), Line.Front));
            Refused(battle.MoveUnit(Put(battle.Player.Back, "Пан"), Line.Front));
            battle.Player.Front.Clear();
            Refused(battle.MoveUnit(Put(battle.Player.Back, "Гармата"), Line.Front));
            Assert.AreEqual(10, battle.Player.Mana);
        }

        [Test]
        public void EntryEffects()
        {
            var battle = Empty(10);
            var pan = Put(battle.Enemy.Front, "Пан");
            var mavka = Put(battle.Player.Hand, "Мавка");
            Ok(battle.PlayCard(mavka, Line.Back, pan));
            Assert.AreEqual(3, pan.CurrentDamage);

            Ok(battle.PlayCard(Put(battle.Player.Hand, "Домовик"), Line.Back));
            Assert.AreEqual(1, battle.Player.Hand.Count);
        }

        [Test]
        public void MavkaEntersTheFieldAndThenAsksForAUnit()
        {
            var battle = Empty(10);
            var gun = Put(battle.Enemy.Back, "Гармата");
            Ok(battle.PlayCard(Put(battle.Player.Hand, "Мавка"), Line.Back));
            Assert.IsNull(battle.Weakener, "no unit to choose");

            var pan = Put(battle.Enemy.Front, "Пан");
            Ok(battle.PlayCard(Put(battle.Player.Hand, "Мавка"), Line.Back));
            Assert.AreEqual(4, battle.Player.Mana);
            Refused(battle.ChooseUnitToWeaken(gun));
            Ok(battle.ChooseUnitToWeaken(pan));
            Refused(battle.ChooseUnitToWeaken(pan));
            Assert.AreEqual(3, pan.CurrentDamage);

            Ok(battle.PlayCard(Put(battle.Player.Hand, "Мавка"), Line.Back));
            battle.EndTurn();
            Assert.IsNull(battle.Weakener, "the effect is lost with the turn");
            Assert.AreEqual(3, pan.CurrentDamage);
        }

        [Test]
        public void HealingIsCappedAndChurchHealsInsteadOfAttacking()
        {
            var battle = Empty(10);
            var church = Put(battle.Player.Back, "Церква");
            battle.Player.HeroHealth = 9;
            Ok(battle.Attack(church, null));
            Assert.AreEqual(10, battle.Player.HeroHealth);
            Assert.AreEqual(10, battle.Enemy.HeroHealth);

            var leshy = Put(battle.Player.Front, "Лісовик");
            leshy.TakeDamage(5);
            Ok(battle.PlayCard(Put(battle.Player.Hand, "Зцілення"), Line.Front, leshy));
            Assert.AreEqual(7, leshy.CurrentHealth);
        }

        [Test]
        public void PriestHealsWeakestDamagedAllyOnOwnTurn()
        {
            var battle = Empty(3);
            Put(battle.Player.Back, "Священник");
            var leshy = Put(battle.Player.Front, "Лісовик");
            leshy.TakeDamage(5);
            battle.EndTurn();
            Assert.AreEqual(3, leshy.CurrentHealth);
            battle.EndTurn();
            Assert.AreEqual(4, leshy.CurrentHealth);
        }

        [Test]
        public void PerunBuffLastsTwoOwnTurnsAndSkipsLaterCards()
        {
            var battle = Empty(10);
            var pan = Put(battle.Player.Front, "Пан");
            Ok(battle.PlayCard(Put(battle.Player.Hand, "Сила Перуна"), Line.Front));
            var late = Put(battle.Player.Front, "Пан");
            Assert.AreEqual(5, pan.CurrentDamage);
            Assert.AreEqual(4, late.CurrentDamage);
            battle.EndTurn();
            battle.EndTurn();
            Assert.AreEqual(5, pan.CurrentDamage);
            battle.EndTurn();
            Assert.AreEqual(4, pan.CurrentDamage);
        }

        [Test]
        public void AiFindsTheWinningSequence()
        {
            // Lightning clears the way, the unit steps to the front line and finishes the hero
            var battle = Empty(5);
            battle.Enemy.HeroHealth = 4;
            Put(battle.Enemy.Front, "Русалка");
            Put(battle.Player.Hand, "Блискавка");
            Put(battle.Player.Hand, "Лісовик");
            Put(battle.Player.Back, "Пан");
            while (EnemyAi.Step(battle)) { }
            Assert.AreSame(battle.Player, battle.Winner);
        }

        [Test]
        public void AiDoesNotUseHiddenCards()
        {
            string Turn(string otherHand, int deckSeed)
            {
                var battle = Empty(6);
                Put(battle.Enemy.Hand, otherHand);
                battle.Player.Deck = battle.Player.Deck.OrderBy(c => (c.CardName.GetHashCode() ^ deckSeed) % 97).ToList();
                foreach (var name in new[] { "Мавка", "Селянин", "Пан", "Блискавка" }) Put(battle.Player.Hand, name);
                Put(battle.Player.Front, "Відступник");
                Put(battle.Enemy.Front, "Пан");
                while (EnemyAi.Step(battle)) { }
                return string.Join(" ", battle.Player.Board.Concat(battle.Enemy.Board)
                    .Select(c => $"{c.CardName}{c.CurrentDamage}/{c.CurrentHealth}")) + battle.Player.Mana;
            }

            Assert.AreEqual(Turn("Вій", 1), Turn("Зцілення", 12345));
        }

        [Test]
        public void EveryCharacterFinishesBattlesAndTakesASureWin([Values] AiCharacter character)
        {
            var random = new System.Random(1);
            var sure = Empty(1);
            sure.Enemy.HeroHealth = 4;
            Put(sure.Player.Front, "Пан");
            Assert.IsTrue(EnemyAi.Step(sure, AiStyle.Of(character), random));
            Assert.AreSame(sure.Player, sure.Winner);

            var finished = 0;
            for (var seed = 0; seed < 10; seed++)
            {
                var battle = new BattleState(ValidDeck(), ValidDeck(), new System.Random(seed));
                for (var turn = 0; turn < 300 && battle.Winner == null; turn++, battle.EndTurn())
                    for (var steps = 0; EnemyAi.Step(battle, AiStyle.Of(character), random); steps++) Assert.Less(steps, 100, "AI must stop acting");
                if (battle.Winner != null) finished++;
            }
            Assert.GreaterOrEqual(finished, 8);
        }

        [Test]
        public void FullHandWithoutManaIsNotADeadEnd()
        {
            var battle = Empty(0);
            while (battle.Player.Hand.Count < BattleState.MaxHand) Put(battle.Player.Hand, "Пан");
            Assert.IsTrue(battle.HasActions());
            Assert.IsTrue(EnemyAi.Step(battle));
            Assert.IsFalse(battle.HasActions());
            battle.EndTurn();
            battle.EndTurn();
            Assert.AreEqual(2, battle.Player.Mana);
        }

        [Test]
        public void AiBattlesKeepInvariants([NUnit.Framework.Range(1, 50)] int seed) => PlayAiBattle(seed);

        // Too much health or healing makes battles endless: check this after every change of the card numbers
        [Test]
        public void MostAiBattlesFinish() =>
            Assert.GreaterOrEqual(Enumerable.Range(1, 50).Count(seed => PlayAiBattle(seed).Winner != null), 45);

        private static BattleState PlayAiBattle(int seed)
        {
            var battle = new BattleState(ValidDeck(), ValidDeck(), new System.Random(seed));
            for (var turn = 0; turn < 300 && battle.Winner == null; turn++)
            {
                for (var steps = 0; EnemyAi.Step(battle); steps++) Assert.Less(steps, 100, "AI must stop acting");
                foreach (var side in new[] { battle.Player, battle.Enemy })
                {
                    Assert.AreEqual(DeckRules.DeckSize,
                        side.Deck.Count + side.Hand.Count + side.Discard.Count + side.Board.Count(), "no card is lost");
                    Assert.That(side.Mana, Is.InRange(0, BattleState.MaxMana));
                    Assert.LessOrEqual(side.Hand.Count, BattleState.MaxHand);
                    Assert.LessOrEqual(side.Front.Count, BattleState.MaxLineSize);
                    Assert.LessOrEqual(side.Back.Count, BattleState.MaxLineSize);
                    CollectionAssert.AllItemsAreUnique(side.Front.Select(c => c.Slot));
                    CollectionAssert.AllItemsAreUnique(side.Back.Select(c => c.Slot));
                }
                battle.EndTurn();
            }
            return battle;
        }
    }
}
