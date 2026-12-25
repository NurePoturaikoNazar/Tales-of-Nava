using System.Collections.Generic;
using System.Linq;
using Nava_sprint.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Nava_sprint.Tests
{
    public class DialogueTests
    {
        private static DialogueData[] All() => Resources.LoadAll<DialogueData>("Dialogues");

        [Test]
        public void EveryAnswerLeadsSomewhere()
        {
            Assert.That(All().Length, Is.EqualTo(3));
            foreach (var dialogue in All())
            {
                var ids = dialogue.lines.Select(line => line.id).ToList();
                Assert.That(ids, Is.Unique, dialogue.speaker);
                Assert.That(ids, Is.SupersetOf(new[] { DialogueData.First, DialogueData.Again, DialogueData.Won, DialogueData.Lost }));
                foreach (var answer in dialogue.questions.Concat(dialogue.lines.SelectMany(line => line.answers)))
                    Assert.That(ids, Does.Contain(answer.next), $"{dialogue.speaker}: {answer.text}");
                Assert.That(dialogue.timeouts, Is.Not.Empty);
                Assert.That(dialogue.voice.syllables, Is.Not.Empty.And.All.Not.Null);
            }
        }

        [Test]
        public void BattleAndLeavingStayAvailableForever()
        {
            foreach (var dialogue in All())
            {
                var used = new HashSet<string>(dialogue.questions.Select(dialogue.Key));
                var left = dialogue.AnswersTo(dialogue.Find(DialogueData.Again), used).Select(answer => dialogue.Find(answer.next)).ToList();
                Assert.That(left.Any(line => line.battle), dialogue.speaker);
                Assert.That(left.Any(line => line.ends), dialogue.speaker);
            }
        }

        [Test]
        public void AskedQuestionDisappearsAndTheNextOneTakesItsPlace()
        {
            var dialogue = All().First();
            var first = dialogue.Find(DialogueData.First);
            var before = dialogue.AnswersTo(first, new HashSet<string>());
            var after = dialogue.AnswersTo(first, new HashSet<string> { dialogue.Key(before[0]) });
            Assert.That(before.Count, Is.EqualTo(DialogueData.MaxAnswers));
            Assert.That(after, Has.No.Member(before[0]));
            Assert.That(after.Count, Is.EqualTo(DialogueData.MaxAnswers));
        }
    }
}
