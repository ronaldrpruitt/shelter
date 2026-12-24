using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Outposts;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// ONE SECURITY TEAM OF AT MOST SIX, the same for every colony. There are no separate spies: anybody in it can
    /// guard, fight or work unseen, and what they were trained in decides how well (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int MostGuards = 6;

        /// <summary>The security team, wherever they are.</summary>
        public IEnumerable<CrewMember> Guards
        {
            get { return LivingCrew.Where(c => RoleOf(c) == StandingOrder.Guard); }
        }

        /// <summary>What somebody is for, also while they are out.</summary>
        public static StandingOrder RoleOf(CrewMember member)
        {
            return IsAway(member) ? member.OrderBeforeDeployment : member.StandingOrder;
        }

        /// <summary>Somebody far away on a job: their orders are for when they are back.</summary>
        public static bool IsAway(CrewMember member)
        {
            return member.Assignment == AssignmentKind.Mission
                || member.Assignment == AssignmentKind.Deployment
                || member.Assignment == AssignmentKind.Captive;
        }

        /// <summary>
        /// A new job. Null, or why not. People who are out keep at what they are doing and start it when they get home.
        /// </summary>
        public string GiveOrder(string crewId, StandingOrder order)
        {
            CrewMember member = CrewById(crewId);
            if (member == null || member.Status == CrewStatus.Dead) return "they are not here";
            bool joinsSecurity = order == StandingOrder.Guard && RoleOf(member) != StandingOrder.Guard;
            if (joinsSecurity && Guards.Count() >= MostGuards) return MostGuards + " in security is the most you can have";
            SetRole(member, order);
            return null;
        }

        /// <summary>Off a mine or another outpost, at once. Null, or why not.</summary>
        public string BringHome(string crewId)
        {
            CrewMember member = CrewById(crewId);
            OutpostInstance post = _outposts.FirstOrDefault(o => o.AssignedCrewIds.Contains(crewId));
            if (member == null || post == null) return "they are home already";
            if (post.Silent) return "nobody can reach them. Send help first";
            DetachFromCurrentModule(member);
            if (member.Status != CrewStatus.Dead && member.Status != CrewStatus.Grounded) member.AssignTo(AssignmentKind.Idle);
            member.SetStandingOrder(StandingOrder.Operations);
            return null;
        }

        /// <summary>Back to ordinary work.</summary>
        public string StandDown(string crewId) { return GiveOrder(crewId, StandingOrder.Operations); }

        private static void SetRole(CrewMember member, StandingOrder order)
        {
            if (order != StandingOrder.Guard) member.Watching = null;
            if (IsAway(member)) member.OrderBeforeDeployment = order;
            else member.SetStandingOrder(order);
        }

        /// <summary>Saves from when there could be any number: the most experienced stay, the rest go back to work.</summary>
        internal void KeepTheBest()
        {
            List<CrewMember> tooMany = Guards
                .OrderByDescending(c => c.ExperienceIn(Field.Combat) + c.ExperienceIn(Field.Spying))
                .Skip(MostGuards)
                .ToList();
            foreach (CrewMember member in tooMany) SetRole(member, StandingOrder.Operations);
        }
    }
}
