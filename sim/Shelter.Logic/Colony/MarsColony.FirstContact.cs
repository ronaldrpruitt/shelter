using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// NOBODY KNOWS YOU ARE HERE YET. The neighbours find you one at a time, the friendly one first. Until then
    /// they cannot trade, talk, rob or attack (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double HelloGift = 30.0;

        private readonly List<Rival> _strangers = new List<Rival>();

        /// <summary>Colonies out there that have not found you.</summary>
        public IReadOnlyList<Rival> Strangers { get { return _strangers; } }

        internal void RestoreStranger(Rival rival) { _strangers.Add(rival); }

        private void ExpectNeighbours(double angle, SeededRandom rng)
        {
            Rival tianlong = new Rival(RivalIds.Tianlong, "Tianlong", angle + 2.2 + rng.NextDouble() * 1.8)
            {
                Strength = 6,
                Relation = 5.0,
                MeetSol = 20 + rng.NextInt(0, 6),
            };
            Rival vostok = new Rival(RivalIds.Vostok, "Vostok", angle) { Relation = -32.0, MeetSol = 32 + rng.NextInt(0, 6) };
            Rival aurora = Aurora(angle);
            aurora.MeetSol = 8 + rng.NextInt(0, 4);
            _strangers.AddRange(new[] { aurora, tianlong, vostok });
        }

        private void AdvanceFirstContact(TickReport report)
        {
            foreach (Rival rival in _strangers.Where(r => r.MeetSol <= Sol).ToList())
            {
                _strangers.Remove(rival);
                _rivals.Add(rival);
                if (rival.Grudge) TurnAgainstYou(rival);
                report.AddNews("hello", Greeting(rival));
            }
        }

        private string Greeting(Rival rival)
        {
            if (rival.Grudge) return rival.Name + (rival.Lands ? " has landed" : " has found you") + ". They hate you already, and want no deals";
            if (rival.Lands) return LandingNews(rival);
            if (rival.Relation < 0.0) return rival.Name + " has found you. They say this ground is theirs";
            if (rival.Nature != Nature.Kind) return rival.Name + " has found you. They want to see what you do";
            double fitted = HelloGift - Resources.Add(ResourceKind.Materials, HelloGift);
            return fitted >= 1.0
                ? rival.Name + " says hello, and sent " + fitted.ToString("F0") + " materials as a present"
                : rival.Name + " says hello";
        }

        /// <summary>For test mode: everybody who is here finds you now.</summary>
        internal void MeetEverybody()
        {
            foreach (Rival rival in _strangers.Where(r => !r.Lands)) rival.MeetSol = Sol;
            AdvanceFirstContact(new TickReport());
        }
    }
}
