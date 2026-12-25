using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nava_sprint.Dialogue
{
    [CreateAssetMenu(fileName = "Dialogue", menuName = "Dialogue")]
    public class DialogueData : ScriptableObject
    {
        public const int MaxAnswers = 4;
        // Names of the lines a conversation can start with
        public const string First = "first", Again = "again", Won = "won", Lost = "lost", Solved = "solved";

        [Serializable]
        public class Line
        {
            public string id;
            [TextArea] public string remark; // what the character does, may be empty
            [TextArea] public string text;
            public Answer[] answers = Array.Empty<Answer>(); // empty means the common questions
            public bool ends;
            public bool battle;
        }

        [Serializable]
        public class Answer
        {
            [TextArea] public string text;
            public string next; // id of the line it leads to
            public bool once; // disappears after it has been chosen
        }

        [Serializable]
        public class Voice
        {
            public AudioClip[] syllables;
            [Range(0, 1)] public float volume = 0.6f;
            public float pitch = 1;
            [Range(0, 0.3f)] public float pitchSpread = 0.1f;
            public float syllablesPerSecond = 7;
            public float lettersPerSecond = 34;
        }

        public string speaker;
        public Voice voice;
        public Answer[] questions;
        public Line[] lines;
        public Line[] timeouts; // said in turn when the hero keeps silent

        public Line Find(string id) => lines.First(line => line.id == id);

        public bool Has(string id) => lines.Any(line => line.id == id);

        /// used holds the keys of the answers chosen before, see Key.
        public List<Answer> AnswersTo(Line line, ICollection<string> used) =>
            (line.answers.Length > 0 ? line.answers : questions)
            .Where(answer => !answer.once || !used.Contains(Key(answer))).Take(MaxAnswers).ToList();

        public string Key(Answer answer) => speaker + "/" + answer.next;
    }
}
