using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// Hunger, thirst, radiation, wounds and what ends a life.
    public sealed partial class MarsColony
    {
        /// <summary>Consecutive sols without life support before someone dies.</summary>
        public const int SolsOfAsphyxiationBeforeDeath = 5;

        /// <summary>Consecutive sols without food before someone dies.</summary>
        public const int SolsOfStarvationBeforeDeath = 12;

        /// <summary>Sol of the most recent death. Earth watches this.</summary>
        public int LastDeathSol { get; internal set; } = -9999;

        private void ApplyStarvationAndAsphyxiation(TickReport report)
        {
            // Below half your committed footprint the loop cannot be kept full and
            // life support starts failing. The grace period is deliberately generous:
            // a slow visible decline that you can still act on is tense; a sudden
            // death is merely unfair. See GAME-PLAN.md §3 — every death must trace
            // to a decision, and that means the player must SEE it coming.
            bool waterCritical = report.WaterSatisfaction < WaterCriticalFraction;
            _consecutiveLifeSupportShortfalls =
                (waterCritical || report.Shortfalls.ContainsKey(ResourceKind.LifeSupport))
                    ? _consecutiveLifeSupportShortfalls + 1 : 0;
            _consecutiveFoodShortfalls =
                report.Shortfalls.ContainsKey(ResourceKind.Food) ? _consecutiveFoodShortfalls + 1 : 0;

            if (_consecutiveLifeSupportShortfalls >= SolsOfAsphyxiationBeforeDeath)
            {
                KillMostVulnerable("life support failure", report);
                _consecutiveLifeSupportShortfalls = 0;
            }
            if (_consecutiveFoodShortfalls >= SolsOfStarvationBeforeDeath)
            {
                KillMostVulnerable("starvation", report);
                _consecutiveFoodShortfalls = 0;
            }
        }

        /// <summary>
        /// Kills the crew member least able to withstand the stress — highest dose first.
        /// Deaths here are always traceable to a decision (you let life support fail),
        /// which is the rule in GAME-PLAN.md §3.
        /// </summary>
        private void KillMostVulnerable(string cause, TickReport report)
        {
            CrewMember victim = People
                .OrderByDescending(c => c.CumulativeDoseMSv)
                .FirstOrDefault();
            if (victim != null) RecordDeath(victim, cause, report);
        }

        /// <summary>
        /// Water the loop recovers from a person, in litres. A human body is roughly
        /// 60% water and closed-loop life support recovers most of what reaches it.
        /// </summary>
        public const double ReclaimedWaterPerPerson = 40.0;

        private void RecordDeath(CrewMember victim, string cause, TickReport report)
        {
            if (Testing) return;          // nobody dies in test mode

            // The good news from a moment ago is no longer good.
            report.Promotions.RemoveAll(p => p.Name == victim.Name);
            // DETACH BEFORE KILLING. Kill() nulls AssignedModuleId, and
            // DetachFromCurrentModule keys off that field — so killing first left the
            // corpse on the module's roster forever, inflating StaffingFraction and
            // producing output from dead people. Found via a save round-trip, 2026-09-09.
            DetachFromCurrentModule(victim);
            DetachFromCurrentOutpost(victim);
            victim.Kill();
            LastDeathSol = Sol;
            report.Deaths.Add(victim.Name + " — " + cause);

            // CLOSED LOOP. Real life support reclaims water from everything that
            // passes through it, and this colony is no exception. Stated plainly and
            // without ceremony, because that is how the people living here would
            // record it — and because a closed loop that made an exception would not
            // be closed.
            if (victim.IsHumanoid) return;
            Resources.Add(ResourceKind.LifeSupport, ReclaimedWaterPerPerson);
            report.Reclaimed.Add(victim.Name + " — the reclaimer will recover about "
                                 + ReclaimedWaterPerPerson.ToString("F0") + " litres");
        }

        /// <summary>
        /// Sols of recovery per sol. Bed rest in a habitat is 1.0; a staffed infirmary
        /// roughly halves a recovery, and a skilled medic does better still.
        ///
        /// THE INFIRMARY'S WHOLE JOB. Without one, a bad deployment costs you a person
        /// for a long time — and crew are the one thing you cannot manufacture.
        /// </summary>
        public double HealingRate
        {
            get
            {
                double best = 1.0;
                foreach (ModuleInstance module in _modules)
                {
                    if (module.Definition.Type != ModuleType.Infirmary || !module.IsOperational) continue;
                    // 1.6 unattended, 2.2 staffed
                    double rate = 1.6 + 0.6 * module.StaffingFraction + (module.Definition.Tier - 1) * 1.2;
                    if (rate > best) best = rate;
                }
                return best * (Knows(Science.Biology) ? 1.5 : 1.0);
            }
        }

        /// <summary>Crew currently laid up and unable to work.</summary>
        public int InjuredCrewCount
        {
            get { return LivingCrew.Count(c => c.IsInjured); }
        }

        /// <summary>Per-sol chance a severe untreated injury leaves permanent damage.</summary>
        public const double UntreatedComplicationChance = 0.04;

        /// <summary>
        /// Everybody hurt gets a sol better. An infirmary is the difference between losing
        /// somebody for a week and losing them for a fortnight.
        ///
        /// UNTREATED AND SEVERE LEAVES SOMETHING BEHIND. With no infirmary, a long injury can
        /// cost a specialist part of what they were — permanent, and deliberately not fatal.
        /// </summary>
        private void HealTheInjured(TickReport report)
        {
            double healing = HealingRate;
            foreach (CrewMember member in LivingCrew.ToList())
            {
                if (!member.IsInjured) continue;

                bool untreatedAndSevere = healing <= 1.0 && member.SolsInfirm >= 8;
                if (untreatedAndSevere
                    && _rng.NextDouble() < UntreatedComplicationChance
                    && member.TakePermanentInjury())
                {
                    report.CrewStatusChanges.Add(member.Name + " — lasting injury, skill " + member.Skill);
                }
                member.HealOneSol(member.IsHumanoid ? 1.0 + BestTier(ModuleType.RobotBay) : healing);
            }
        }

        private void AccrueDose(TickReport report)
        {
            // Air overhead is shielding: twice the atmospheric column is
            // measurably less dose reaching the ground.
            double airShielding = Map.Site?.RadiationShielding ?? 1.0;
            foreach (CrewMember member in LivingCrew.ToList())
            {
                CrewStatus before = member.Status;
                member.AccrueDose(DoseModel.RateFor(member.Assignment) * airShielding * DoseThroughRoof(member));
                if (member.Status != before)
                    report.CrewStatusChanges.Add(member.Name + " -> " + member.Status);
            }
        }

        /// <summary>The share of the dose that gets through what they have over their heads.</summary>
        private double DoseThroughRoof(CrewMember member)
        {
            if (member.Assignment == AssignmentKind.Deployment || member.Assignment == AssignmentKind.Outpost) return 1.0;
            if (BestTier(ModuleType.RadiationShelter) > 1) return 0.25;
            return SafeFromFlares ? 0.5 : 1.0;
        }
    }
}
