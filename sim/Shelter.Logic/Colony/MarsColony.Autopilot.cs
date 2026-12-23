using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// Standing orders: who works where when the player has not said.
    public sealed partial class MarsColony
    {
        /// <summary>
        /// THE AUTOPILOT. Every sol, each crew member on a standing order works out what
        /// that order means today — which post is short-handed, whether it is safe to be
        /// outside, whether they should be in the infirmary instead.
        ///
        /// Crew on <see cref="StandingOrder.Manual"/> are never touched: a deployment the
        /// player chose must not be quietly reverted on the next tick.
        ///
        /// Runs BEFORE production, so a reassignment takes effect the same sol it is made.
        /// </summary>
        private void ApplyStandingOrders(TickReport report)
        {
            if (!AutopilotEnabled) return;

            CallInUnsafeCrew(report);
            List<CrewMember> free = CrewForTheAutopilot();
            HoldBackMaintainers(free, MaintainersWanted());

            // SPECIFIC ORDERS ARE PLACED FIRST. A fabricator or an outpost hand has exactly
            // one post that satisfies their order, while Operations crew will take anything
            // — so if the generic fill runs first it can occupy the bench and leave the
            // fabricator standing in a greenhouse, nominally assigned to a job they are not
            // doing.
            foreach (CrewMember member in free
                         .OrderBy(m => m.StandingOrder == StandingOrder.Operations ? 1 : 0)
                         .ToList())
            {
                if (member.Assignment == AssignmentKind.Maintenance
                    && member.StandingOrder == StandingOrder.Operations) continue;
                PlaceUnderStandingOrder(member);
            }

            KeepTheWorkshopRunning(free);
            FillTheSecondBench(free);
        }

        /// <summary>Pulls anybody in who should not be outside.</summary>
        private void CallInUnsafeCrew(TickReport report)
        {
            foreach (CrewMember member in LivingCrew.ToList())
            {
                if (member.StandingOrder == StandingOrder.Manual) continue;
                if (member.Assignment != AssignmentKind.Outpost) continue;
                if (IsSafeOutside(member, out string danger)) continue;

                member.AssignTo(AssignmentKind.Idle);
                member.HeldBackReason = danger;
                report.CrewStatusChanges.Add(member.Name + " — came inside (" + danger + ")");
            }
        }

        private bool IsSafeOutside(CrewMember member, out string danger)
        {
            return CrewSafety.WillWorkOutside(
                Posture, Weather.IsStorming, Weather.StormIntensity,
                Weather.StormWarningSols,
                daylightHours: FullSolDaylightHours,
                shelterInReach: true,          // a manned outpost IS the shelter
                doseMSv: member.CumulativeDoseMSv,
                reason: out danger);
        }

        private List<CrewMember> CrewForTheAutopilot()
        {
            return LivingCrew
                .Where(member => member.StandingOrder != StandingOrder.Manual
                    && !member.IsInjured                       // the infirmary has them
                    && member.Assignment != AssignmentKind.Deployment)
                .ToList();
        }

        /// <summary>
        /// UPKEEP NEVER OUTRANKS AIR, POWER OR FOOD. Scaling maintainers with dust is
        /// right, but uncapped it pulled hands out of the greenhouses to go sweeping and
        /// starved somebody over a long run. Cleaning is insurance; food is not optional.
        /// </summary>
        private int MaintainersWanted()
        {
            int criticalPosts = _modules
                .Where(module => module.Definition.CrewSlots > 0 && IsCriticalPost(module.Definition.Type))
                .Sum(module => module.Definition.CrewSlots);
            int spareAfterCritical = Math.Max(0, LivingCrew.Count(IsFreeForIndoorWork) - criticalPosts);
            return Math.Min(MaintainersWantedFor(LivingCrew.Count(), Dust), Math.Max(1, spareAfterCritical));
        }

        /// <summary>Life support, power and food.</summary>
        private static bool IsCriticalPost(ModuleType type) { return ModuleStaffingPriority.For(type) <= 2; }

        /// <summary>
        /// Counts only hands actually free for indoor work. Crew committed to an outpost
        /// or out on a deployment are "available" in the medical sense but cannot sweep
        /// an array — counting them made the maintenance cap non-binding, dust spiked during a
        /// storm, four of eight went cleaning, the greenhouses ran on two, and somebody
        /// starved at sol 658 of a 668-sol run.
        /// </summary>
        private static bool IsFreeForIndoorWork(CrewMember member)
        {
            return member.IsAvailable
                && !IsAway(member)
                && member.Assignment != AssignmentKind.Outpost
                && member.StandingOrder != StandingOrder.OutpostDuty
                && member.StandingOrder != StandingOrder.Guard;
        }

        /// <summary>
        /// RESERVES MAINTAINERS FIRST.
        ///
        /// Somebody has to sweep the arrays. This is not an optimisation — it is the
        /// difference between a colony that lives and one that starves, and it was a
        /// real bug: the first autopilot filled every module post, left nobody on
        /// maintenance, and every colony silted its panels to the solar floor and
        /// starved by about sol 100 with full water tanks. No player would ever
        /// manually assign "stand around cleaning things", and no real crew would
        /// ever NOT do it. So the autopilot does it unasked.
        /// </summary>
        private void HoldBackMaintainers(List<CrewMember> free, int wanted)
        {
            List<CrewMember> generalists = free.Where(m => m.StandingOrder == StandingOrder.Operations).ToList();

            // Prefer whoever is already on maintenance, so the roster does not churn.
            int held = Math.Min(wanted, generalists.Count(m => m.Assignment == AssignmentKind.Maintenance));
            foreach (CrewMember member in generalists)
            {
                if (held >= wanted) break;
                if (member.Assignment == AssignmentKind.Maintenance) continue;

                DetachFromCurrentModule(member);
                member.AssignTo(AssignmentKind.Maintenance);
                member.HeldBackReason = null;
                held++;
            }
        }

        /// <summary>
        /// With nothing broken, a second person waiting for repairs is better used building.
        /// Half the workshop stood empty for whole games while two people waited for something
        /// to break (played, 2026-12-23).
        /// </summary>
        private void FillTheSecondBench(List<CrewMember> free)
        {
            if (_building.Count == 0 || Dust > 0.2 || _modules.Any(m => !m.IsOperational)) return;

            List<CrewMember> waiting = free
                .Where(m => m.IsAvailable
                    && m.StandingOrder == StandingOrder.Operations
                    && m.Assignment == AssignmentKind.Maintenance)
                .ToList();
            if (waiting.Count > 1) TryStaffModuleOfType(waiting[0], ModuleType.Workshop);
        }

        /// <summary>
        /// Something is queued and nobody is building it: spare one pair of hands.
        ///
        /// The workshop sits below almost every other post, so a colony with a few extra
        /// buildings filled those first and construction stopped, silently and for good. A
        /// hopper started on sol 114 was still at the same percentage on sol 260 (played,
        /// 2026-12-22). One person is enough to keep it moving. They come from upkeep if
        /// there are two on it, else from the least important post with somebody to spare —
        /// never from the last hand in a greenhouse.
        /// </summary>
        private void KeepTheWorkshopRunning(List<CrewMember> free)
        {
            if (_building.Count == 0 || FabricationRate > 0.0) return;
            if (!_modules.Any(m => m.Definition.Type == ModuleType.Workshop && m.IsOperational)) return;

            // Only with power and food in hand. Pulling people off panels and crops on a thin
            // margin starved Hellas: 23 of 24 trial colonies lived without this rule, 15 with
            // looser limits, 22 with these.
            if (Dust > 0.2 || Resources.AmountOf(ResourceKind.Power) < 120.0) return;
            if (Resources.AmountOf(ResourceKind.Food) < People.Count() * 15.0) return;

            CrewMember builder = SpareBuilder(free);
            if (builder != null) TryStaffModuleOfType(builder, ModuleType.Workshop);
        }

        /// <summary>Whoever is missed least, or null when nobody can be spared.</summary>
        private CrewMember SpareBuilder(List<CrewMember> free)
        {
            List<CrewMember> spare = free.Where(m => m.StandingOrder == StandingOrder.Operations && m.IsAvailable).ToList();
            List<CrewMember> maintainers = spare.Where(m => m.Assignment == AssignmentKind.Maintenance).ToList();
            if (maintainers.Count > 1) return maintainers[0];

            return spare
                .Where(m => m.Assignment == AssignmentKind.Module)
                .Select(m => new { Member = m, Post = ModuleById(m.AssignedModuleId) })
                .Where(x => x.Post != null && !IsLastHandInGreenhouse(x.Post))
                .OrderByDescending(x => ModuleStaffingPriority.For(x.Post.Definition.Type))
                .Select(x => x.Member)
                .FirstOrDefault();
        }

        private static bool IsLastHandInGreenhouse(ModuleInstance post)
        {
            return post.Definition.Type == ModuleType.Greenhouse && post.AssignedCrewIds.Count <= 1;
        }

        /// <summary>
        /// How many hands the autopilot holds back for upkeep — sweeping arrays, chasing
        /// failures. One always, and another for every six people, because a bigger colony
        /// has proportionally more to go wrong.
        /// </summary>
        private static int MaintainersWantedFor(int crewCount, double dust)
        {
            if (crewCount <= 2) return 0;       // too few to spare anyone

            int wanted = 1 + crewCount / 6;

            // DIRTY PANELS NEED MORE HANDS. Cleaning scales with how much dust is on the
            // arrays, not with how many people live here, and a fixed allowance loses that
            // race: in site trials the colony silted to 88% dust at Hellas, power
            // satisfaction collapsed, and every colony starved with full water tanks and
            // two technicians politely cleaning at a fixed rate.
            if (dust > 0.50) wanted += 2;
            else if (dust > 0.25) wanted += 1;

            // Never commit so many to upkeep that nobody is left to operate anything.
            int ceiling = Math.Max(1, crewCount / 2);
            return wanted > ceiling ? ceiling : wanted;
        }

        /// <summary>Resolves one crew member's standing order into a concrete assignment.</summary>
        private void PlaceUnderStandingOrder(CrewMember member)
        {
            switch (member.StandingOrder)
            {
                case StandingOrder.Maintenance:
                    member.AssignTo(AssignmentKind.Maintenance);
                    member.HeldBackReason = null;
                    return;

                case StandingOrder.Guard:
                    DetachFromCurrentModule(member);
                    member.AssignTo(AssignmentKind.Security);
                    member.HeldBackReason = null;
                    return;

                case StandingOrder.OutpostDuty:
                    PlaceOnOutpost(member);
                    return;

                case StandingOrder.Fabrication:
                    // AT THE BENCH, QUEUE OR NO QUEUE.
                    //
                    // This used to go to the workshop only when something was already
                    // building — which is a deadlock, because QueueBuild refuses while
                    // FabricationRate is zero and the rate is zero until somebody is
                    // standing in the workshop. A fabricator posted elsewhere could
                    // therefore never start the FIRST build, and the order silently did
                    // nothing. Found by playing the game, not by reading this.
                    if (TryStaffModuleOfType(member, ModuleType.Workshop)) return;
                    // No workshop, or every bench taken: make yourself useful.
                    PlaceOnBestOpenPost(member);
                    return;

                default:
                    PlaceOnBestOpenPost(member);
                    return;
            }
        }

        /// <summary>Staffs the highest-priority post that is short a pair of hands.</summary>
        private void PlaceOnBestOpenPost(CrewMember member)
        {
            // THE AUTOPILOT REBALANCES, it does not only fill vacancies.
            //
            // It used to leave anyone already on a module exactly where they were, so a
            // newly built greenhouse stood empty beside a fully staffed workshop while the
            // colony went hungry — the priority order applied only to the first placement
            // and never again. Found by playing: a third hydroponics bay was built to lift
            // the food surplus, nobody moved into it, and the bay's water draw made things
            // strictly worse than not building it.
            //
            // A move only happens when the open post genuinely outranks the current one, so
            // this cannot churn people between equals every sol.
            int currentRank = RankOfCurrentPost(member);
            ModuleInstance best = BestOpenPost(betterThan: currentRank);
            if (best != null)
            {
                AssignCrewToModule(member.Id, best.Id, fromAutopilot: true);
                member.HeldBackReason = null;
                return;
            }

            // Already on the best post available — leave them alone.
            if (currentRank < int.MaxValue) return;

            // Every post is filled. Maintenance is strictly better than standing around.
            member.AssignTo(AssignmentKind.Maintenance);
            member.HeldBackReason = null;
        }

        /// <summary>How important their post is, lowest first. The largest number there is without one.</summary>
        private int RankOfCurrentPost(CrewMember member)
        {
            if (member.Assignment != AssignmentKind.Module) return int.MaxValue;
            ModuleInstance current = ModuleById(member.AssignedModuleId);
            return current == null ? int.MaxValue : ModuleStaffingPriority.For(current.Definition.Type);
        }

        /// <summary>The most important post with a place free that outranks the given one, or null.</summary>
        private ModuleInstance BestOpenPost(int betterThan)
        {
            ModuleInstance best = null;
            int bestRank = betterThan;
            foreach (ModuleInstance module in _modules)
            {
                if (module.Definition.CrewSlots <= 0) continue;
                if (module.AssignedCrewIds.Count >= module.Definition.CrewSlots) continue;
                if (IsChosenPost(module.Definition.Type) && !HasFindToStudy(module)) continue;

                int rank = ModuleStaffingPriority.For(module.Definition.Type);
                if (rank >= bestRank) continue;
                bestRank = rank;
                best = module;
            }
            return best;
        }

        /// <summary>A lab is worth working in while there is something on the bench.</summary>
        private bool HasFindToStudy(ModuleInstance module)
        {
            return module.Definition.Type == ModuleType.Laboratory && _finds.Count > 0;
        }

        /// <summary>Staffs a specific module type, if one has room. Used by Fabrication.</summary>
        private bool TryStaffModuleOfType(CrewMember member, ModuleType type)
        {
            if (member.Assignment == AssignmentKind.Module)
            {
                ModuleInstance current = ModuleById(member.AssignedModuleId);
                if (current != null && current.Definition.Type == type) return true;
            }

            foreach (ModuleInstance m in _modules)
            {
                if (m.Definition.Type != type) continue;
                if (m.Definition.CrewSlots <= 0) continue;
                if (m.AssignedCrewIds.Count >= m.Definition.CrewSlots) continue;

                AssignCrewToModule(member.Id, m.Id, fromAutopilot: true);
                member.HeldBackReason = null;
                return true;
            }
            return TryReplaceGeneralist(member, type);
        }

        /// <summary>
        /// EVERY SLOT TAKEN — but possibly by generalists merely filling in. Somebody
        /// whose standing order names this post has a better claim to it than somebody
        /// who would have taken any post at all, so evict one and hand over the bench.
        /// The evicted generalist is re-placed in the same pass.
        /// </summary>
        private bool TryReplaceGeneralist(CrewMember member, ModuleType type)
        {
            foreach (ModuleInstance m in _modules)
            {
                if (m.Definition.Type != type) continue;

                foreach (string occupantId in m.AssignedCrewIds.ToList())
                {
                    CrewMember occupant = CrewById(occupantId);
                    if (occupant == null) continue;
                    if (occupant.StandingOrder != StandingOrder.Operations) continue;

                    DetachFromCurrentModule(occupant);
                    occupant.AssignTo(AssignmentKind.Maintenance);   // re-placed this pass
                    if (!AssignCrewToModule(member.Id, m.Id, fromAutopilot: true)) continue;
                    member.HeldBackReason = null;
                    PlaceOnBestOpenPost(occupant);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Posts a crew member to an outpost if it is safe and there is a slot.</summary>
        private void PlaceOnOutpost(CrewMember member)
        {
            if (!IsSafeOutside(member, out string danger))
            {
                // Held back from the posting, but not useless — put them to work indoors.
                PlaceOnBestOpenPost(member);
                member.HeldBackReason = danger;
                return;
            }

            if (member.Assignment == AssignmentKind.Outpost) return;

            // an empty mine comes before a second pair of hands at another
            foreach (OutpostInstance o in _outposts.OrderBy(o => o.AssignedCrewIds.Count).ToList())
            {
                if (o.Silent || o.AssignedCrewIds.Count >= o.Definition.CrewSlots) continue;
                AssignCrewToOutpost(member.Id, o.Id, fromAutopilot: true);
                member.HeldBackReason = null;
                return;
            }

            PlaceOnBestOpenPost(member);
            member.HeldBackReason = "no outpost slot";
        }

        /// <summary>
        /// EVERYBODY COMES HOME. One action, for the moment a storm warning lands and you
        /// do not want to think about who is where.
        /// </summary>
        public void RecallAll()
        {
            foreach (CrewMember member in LivingCrew.ToList())
            {
                if (member.Assignment != AssignmentKind.Outpost) continue;
                member.AssignTo(AssignmentKind.Idle);
                member.HeldBackReason = "recalled";
                member.SetStandingOrder(StandingOrder.Operations);
            }
        }

        /// <summary>Daylight in a full sol, for autopilot decisions that are not intra-sol.</summary>
        private const double FullSolDaylightHours = 12.0;

        /// <summary>
        /// How much risk the autopilot will accept on the player's behalf. Colony-wide,
        /// because the player should be able to say "we are pushing this week" in one
        /// action rather than setting it on eight people.
        /// </summary>
        public RiskPosture Posture { get; set; } = RiskPosture.Standard;

        /// <summary>
        /// Whether the autopilot places crew at all. On by default — the game is played
        /// by setting standing orders, not by posting eight people every sol.
        ///
        /// Off gives the player total manual control, and is what the unit tests use when
        /// they need a deliberately unstaffed colony to stay unstaffed.
        /// </summary>
        public bool AutopilotEnabled { get; set; } = true;
    }
}
