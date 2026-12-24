using System;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;

namespace Shelter.Logic.Colony
{
    /// Beds, posts and who is standing at which.
    public sealed partial class MarsColony
    {
        /// <summary>
        /// People the colony can HOUSE, from its habitats. The hard ceiling on
        /// colony size — you cannot accept crew you have nowhere to put.
        /// </summary>
        public int CrewCapacity
        {
            get
            {
                int total = 0;
                foreach (ModuleInstance module in _modules) total += module.Definition.CrewCapacity;
                foreach (OutpostInstance outpost in _outposts) total += outpost.Definition.Bunks + BedsAddedAt(outpost);
                return total;
            }
        }

        /// <summary>Free bunks. Humanoids do not sleep.</summary>
        public int FreeBunks { get { return Math.Max(0, CrewCapacity - People.Count()); } }

        /// <summary>
        /// Staffs an outpost. The crew member goes OUTSIDE — accruing outpost-rate
        /// dose every sol they stay. Material independence is paid for in careers.
        /// </summary>
        public bool AssignCrewToOutpost(string crewId, string outpostId, bool fromAutopilot = false)
        {
            CrewMember member = CrewById(crewId);
            OutpostInstance outpost = OutpostById(outpostId);
            if (member == null || outpost == null || outpost.Silent || !member.CanEva) return false;

            DetachFromCurrentModule(member);
            DetachFromCurrentOutpost(member);
            if (!outpost.AssignCrew(crewId)) return false;
            member.AssignTo(AssignmentKind.Outpost);
            if (!fromAutopilot) member.SetStandingOrder(StandingOrder.Manual);
            return true;
        }

        private void DetachFromCurrentOutpost(CrewMember member)
        {
            foreach (OutpostInstance outpost in _outposts) outpost.UnassignCrew(member.Id);
        }

        /// <summary>Posts a crew member to a module. False when they cannot take the post.</summary>
        /// <param name="crewId">Who to post.</param>
        /// <param name="moduleId">Where to.</param>
        /// <param name="fromAutopilot">
        /// AN EXPLICIT PLAYER ASSIGNMENT IS STICKY. When the player posts somebody by hand
        /// this flips them to <see cref="StandingOrder.Manual"/>, so the autopilot cannot
        /// quietly undo a deliberate choice on the next tick. The autopilot itself passes
        /// true, which leaves the standing order alone.
        /// </param>
        public bool AssignCrewToModule(string crewId, string moduleId, bool fromAutopilot = false)
        {
            CrewMember member = CrewById(crewId);
            ModuleInstance module = ModuleById(moduleId);
            if (member == null || module == null || !member.IsAvailable) return false;

            DetachFromCurrentModule(member);
            if (!module.AssignCrew(crewId)) return false;
            member.AssignTo(AssignmentKind.Module, moduleId);
            if (!fromAutopilot) member.SetStandingOrder(StandingOrder.Manual);
            return true;
        }

        /// <summary>Assigns a crew member to non-module work (maintenance, security, training...).</summary>
        public bool AssignCrew(string crewId, AssignmentKind assignment)
        {
            CrewMember member = CrewById(crewId);
            if (member == null || !member.IsAvailable) return false;
            if (assignment == AssignmentKind.Module)
                throw new ArgumentException("Use AssignCrewToModule for module work.", nameof(assignment));

            DetachFromCurrentModule(member);
            member.AssignTo(assignment);
            member.SetStandingOrder(StandingOrder.Manual);
            return true;
        }

        private void DetachFromCurrentModule(CrewMember member)
        {
            // Off the mine's roster too, or it goes on digging with nobody there.
            DetachFromCurrentOutpost(member);
            if (member.AssignedModuleId == null) return;
            ModuleInstance previous = ModuleById(member.AssignedModuleId);
            if (previous != null) previous.UnassignCrew(member.Id);
        }

        /// <summary>
        /// Crew slots the colony would need to run everything it has built at full
        /// output — every module staffed, every outpost manned.
        ///
        /// Compare against headcount to see the squeeze. When this exceeds your living
        /// crew, something has to be abandoned, and the player chooses what: the
        /// greenhouse cannot be dropped, so it is the ore mine that goes quiet and the
        /// deployments that stop. LOSING PEOPLE HALTS EXPANSION BEFORE IT THREATENS
        /// SURVIVAL — which is the correct order, and it falls out of the allocation
        /// puzzle rather than needing a rule.
        /// </summary>
        public int CrewSlotsRequired
        {
            get
            {
                int total = 0;
                foreach (ModuleInstance module in _modules)
                {
                    if (!IsChosenPost(module.Definition.Type)) total += module.Definition.CrewSlots;
                }
                foreach (OutpostInstance outpost in _outposts) total += outpost.OpenSlots;
                return total;
            }
        }

        /// <summary>Shortfall between what the colony needs staffed and who is available.</summary>
        public int StaffingDeficit
        {
            get { return Math.Max(0, CrewSlotsRequired - LivingCrew.Count(c => c.IsAvailable)); }
        }

        /// <summary>Crew currently doing maintenance. Fewer failures, but zero output.</summary>
        public int MaintenanceCrewCount
        {
            get { return LivingCrew.Count(c => c.Assignment == AssignmentKind.Maintenance); }
        }
    }
}
