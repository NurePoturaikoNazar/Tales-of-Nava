using System.Collections.Generic;
using UnityEngine;

namespace Nava_sprint.Battle
{
    /// Survives scene changes: who the player is fighting and what has been said.
    public class BattleSession
    {
        public string EnemyName { get; set; } = "Корчмар";
        public Sprite EnemyPortrait { get; set; } // null keeps the one set in the Battle scene
        public AiCharacter EnemyCharacter { get; set; }
        public BattleState Battle { get; set; } // the unfinished one, it goes on after a visit to the main menu
        public Vector3? WorldPosition { get; set; } // where the hero left the world, null before that
        public Quaternion WorldRotation { get; set; }
        public bool? LastBattleWon { get; set; } // read once by the opponent, who comments on the battle
        public bool PuzzleSolved { get; set; }
        public float[] PuzzleAngles { get; set; } // null until the hero has seen the tavern
        public bool HintsOff { get; set; } // after the first finished battle or at the player's wish
        public HashSet<string> SeenHints { get; } = new HashSet<string>();
        public HashSet<string> UsedAnswers { get; } = new HashSet<string>(); // questions the hero has already asked
    }
}
