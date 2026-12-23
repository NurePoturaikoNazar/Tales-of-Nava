using System.Collections.Generic;

namespace Nava_sprint.Battle
{
    /// Survives scene changes: who the player is fighting and who is already beaten.
    public class BattleSession
    {
        public string EnemyName { get; set; } = "Суперник";
        public HashSet<string> Defeated { get; } = new HashSet<string>();
    }
}
