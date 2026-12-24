using System.Collections.Generic;
using UnityEngine;

namespace Nava_sprint.Battle
{
    /// Survives scene changes: who the player is fighting and who is already beaten.
    public class BattleSession
    {
        public string EnemyName { get; set; } = "Корчмар";
        public Sprite EnemyPortrait { get; set; } // null keeps the one set in the Battle scene
        public HashSet<string> Defeated { get; } = new HashSet<string>();
    }
}
