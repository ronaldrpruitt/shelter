using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;

namespace Shelter.Logic.Colony
{
    /// <summary>The two biggest things one colony can give another: what it knows, and one of its people (asked for,
    /// 2026-12-23). Both ways.</summary>
    public sealed partial class MarsColony
    {
        private const double KnowledgeWarms = 16.0, PersonWarms = 26.0;

        /// <summary>Fewer than this and nobody can be spared.</summary>
        private const int FewestPeople = 6;

        /// <summary>What you know that they do not.</summary>
        public IEnumerable<Science> CanTeach(Rival rival)
        {
            return _known.Where(science => (rival.Taught & (1 << (int)science)) == 0);
        }

        /// <summary>Null, or why no gift of any size will do now.</summary>
        private string WhyNoGreatGift(Rival rival)
        {
            if (rival == null || rival.Beaten) return "they are gone";
            if (rival.Grudge) return Shuns;
            if (rival.AtWar) return "you are at war";
            return Sol < rival.NextGiftSol ? "they just had something. Again in " + (rival.NextGiftSol - Sol) + " sols" : null;
        }

        public string ShareDiscovery(string rivalId, Science science)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoGreatGift(rival);
            if (refusal != null) return refusal;
            if (!CanTeach(rival).Contains(science)) return "they know that already";
            rival.Taught |= 1 << (int)science;
            Warm(rival, KnowledgeWarms);
            RestFromGifts(rival);
            return null;
        }

        /// <summary>Who would go: somebody at home, with the least to lose here. Never security.</summary>
        public CrewMember CanSpare
        {
            get
            {
                if (People.Count() < FewestPeople) return null;
                return People
                    .Where(CanMoveAway)
                    .OrderBy(c => Enumerable.Range(0, Experience.Fields).Sum(field => c.ExperienceIn((Field)field)))
                    .FirstOrDefault();
            }
        }

        public bool CanMoveAway(CrewMember member)
        {
            return !member.IsHumanoid && CanDefend(member) && RoleOf(member) != StandingOrder.Guard;
        }

        public string SendPerson(string rivalId, string crewId = null)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoGreatGift(rival);
            if (refusal != null) return refusal;
            CrewMember leaving = CanSpare;
            CrewMember picked = string.IsNullOrEmpty(crewId) ? null : CrewById(crewId);
            if (leaving != null && picked != null && CanMoveAway(picked)) leaving = picked;
            if (leaving == null) return "you cannot spare anybody";
            MoveAway(leaving);
            Warm(rival, PersonWarms);
            RestFromGifts(rival);
            return null;
        }

        // ---------------------------------------------------------- what they give ---

        /// <summary>The end of a sentence, or null when they know nothing you do not.</summary>
        private string TeachesYou()
        {
            List<Science> theirs = EveryScience().Where(s => s != Science.Unknown && !_known.Contains(s)).ToList();
            if (theirs.Count == 0) return null;
            Science science = theirs[_rng.NextInt(0, theirs.Count)];
            Learn(science);
            return "shared a discovery with you: " + ScienceName(science).ToLowerInvariant();
        }

        private string SendsSomebody(Rival rival)
        {
            if (FreeBunks <= Waiting) return null;
            Welcome(1, rival.Name);
            return "sent one of their own people to live and work with you";
        }
    }
}
