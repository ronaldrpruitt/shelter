using System;
using Shelter.Logic.Conflict;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Starting a war yourself (asked for, 2026-12-23). It costs everything you had with them, and what the
    /// others think of you, unless they attacked you first. An attack without a word costs more than a war declared.
    /// </summary>
    public sealed partial class MarsColony
    {
        private const double TrustInWar = -60.0;
        private const double WarShocks = 10.0, SurpriseShocks = 15.0;

        /// <summary>Nobody will hold it against you: they attacked you, and never made up for it.</summary>
        public static bool HasGoodReason(Rival rival) { return TheyOweYou(rival); }

        /// <summary>Why there is no declaring war on them, or null.</summary>
        public static string WhyNotDeclareWar(Rival rival)
        {
            if (rival == null || rival.Beaten) return "they are gone";
            return rival.AtWar ? "you are at war already" : null;
        }

        public string DeclareWar(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNotDeclareWar(rival);
            if (refusal != null) return refusal;

            if (!HasGoodReason(rival))
            {
                Shock(rival, WarShocks);
                rival.Blame += CaughtWrong;
            }
            rival.Relation = Math.Min(rival.Relation, TrustInWar);
            GoToWar(rival);
            return null;
        }

        private void GoToWar(Rival rival)
        {
            rival.AtWar = true;
            BreakOff(rival);
            rival.NextRaidSol = Sol + 18 + _rng.NextInt(0, 9);
        }

        /// <summary>The other colonies hear who started it.</summary>
        private void Shock(Rival victim, double trustLost)
        {
            foreach (Rival other in _rivals)
            {
                if (other != victim && !other.Beaten) Warm(other, -trustLost);
            }
        }
    }
}
