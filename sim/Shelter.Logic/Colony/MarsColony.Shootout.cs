using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// The one fight the player can take on in person: a team has found a camp, and somebody has to go in first.
    /// Left alone, the team does it by itself, on the odds that were shown (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        private const int SolsHurtInShootout = 6;

        private void ReachCamps(TickReport report)
        {
            foreach (Operation hunt in _missions.Where(m => m.Kind == MissionKind.Hunt && !m.IsAtCamp && m.ReturnSol == Sol + 1))
            {
                Gang gang = GangById(hunt.RivalId);
                if (gang == null || !gang.IsAround() || AliveAmong(hunt.CrewIds).Count == 0) continue;
                hunt.IsAtCamp = true;
                report.AddNews("camp", NamesOf(AliveAmong(hunt.CrewIds)) + " found " + gang.Called());
            }
        }

        /// <summary>How it went. Whoever is left of the gang stays; whoever fired the shots may come home hurt.</summary>
        public string FinishShootout(string gangId, string shooterId, int down, bool isShooterHurt)
        {
            Gang gang = GangById(gangId);
            Operation hunt = _missions.FirstOrDefault(m => m.RivalId == gangId && m.IsAtCamp && m.Won == null);
            if (gang == null || hunt == null || !hunt.CrewIds.Contains(shooterId)) return "nobody is there any more";
            hunt.Won = down >= gang.Men && !isShooterHurt;
            if (hunt.Won == false) gang.Men = Math.Max(1, gang.Men - Math.Max(0, down));
            CrewMember shooter = CrewById(shooterId);
            if (isShooterHurt && shooter != null) shooter.Injure(SolsHurtInShootout);
            return null;
        }
    }
}
