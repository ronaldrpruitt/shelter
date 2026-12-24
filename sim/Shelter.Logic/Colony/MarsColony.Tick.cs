using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;

namespace Shelter.Logic.Colony
{
    /// One sol, from first light to the news in the evening.
    public sealed partial class MarsColony
    {
        /// <summary>
        /// Advances one sol.
        ///
        /// Order matters and is asserted by tests:
        ///   1. generators produce power (they need no power input, so no circularity)
        ///   2. compute power demand; derive a satisfaction factor
        ///   3. other modules produce, scaled by staffing AND power satisfaction
        ///   4. modules draw upkeep; crew consume life support and food
        ///   5. sustained shortfalls kill
        ///   6. failure rolls (acute, from MTBF)
        ///   7. dose accrues and statuses worsen
        ///
        /// It also decides the order of the dice, so moving a line changes every saved game.
        /// </summary>
        public TickReport Tick()
        {
            Sol++;
            TickReport report = new TickReport { Sol = Sol };

            // Weather first, so everything downstream feels it this sol. Then crew re-read
            // their standing orders against today's weather and dose before any work is
            // counted, so a reassignment takes effect the same sol it is made.
            AdvanceWeather(report);
            ApplyStandingOrders(report);
            AdvanceDust(report);

            RunTheBase(report);
            LookAfterCrewAndModules(report);
            AdvanceConstruction(report);
            HearFromEarth(report);
            InjureCrewCaughtInStorm(report);
            LetRivalClaimGround(report);
            AdvanceTheWorldOutside(report);

            if (Testing) Refresh();
            return report;
        }

        private void RunTheBase(TickReport report)
        {
            List<ModuleInstance> working = _modules.Where(m => m.IsOperational).ToList();
            ProducePower(working, report);

            List<ModuleInstance> consumers = working.Where(m => !MakesPower(m.Definition.Type)).ToList();
            report.PowerSatisfaction = PowerSatisfactionFor(consumers);
            ProduceGoods(consumers, report);
            ProduceAtOutposts(report);

            DrawUpkeep(consumers, report);
            FeedCrew(report);
            AdvanceWaterLoop(report);
        }

        private void LookAfterCrewAndModules(TickReport report)
        {
            ApplyStarvationAndAsphyxiation(report);
            RollFailures(report);
            AccrueDose(report);
            foreach (ModuleInstance module in _modules) module.AdvanceOutageClock();
            HealTheInjured(report);
            RunMaintenanceRepairs(report);
        }

        private void HearFromEarth(TickReport report)
        {
            TryContactEarth(report);
            LandSupplyDrop(report);
        }

        /// <summary>Sols between rival claims. Zero disables the claim race.</summary>
        public int RivalClaimIntervalSols { get; set; } = 0;

        /// <summary>How far the rival can reach. Grows as they establish themselves.</summary>
        public int RivalReach { get; set; } = 2;

        /// <summary>
        /// The rival takes ground. The map SHRINKS as the game goes on — a better late-game
        /// pressure than escalating storms.
        /// </summary>
        private void LetRivalClaimGround(TickReport report)
        {
            if (RivalClaimIntervalSols <= 0 || Sol % SolsBetweenClaims != 0) return;
            MapSite taken = Map.RivalClaimNext(RivalReach);
            if (taken == null) return;
            report.RivalClaimed = taken.Name;
            report.ClaimedBy = NearestTo(taken)?.Name;
        }

        /// <summary>People get better at what they do, and everybody else makes their move.</summary>
        private void AdvanceTheWorldOutside(TickReport report)
        {
            LearnFromWork(report);
            AdvanceExpeditions(report);
            AdvanceFirstContact(report);
            AdvanceConflict(report);
            AdvanceBandits(report);
            AdvanceSaboteurs(report);
            AdvanceDrones(report);
            AdvanceHazards(report);
            AdvanceContact(report);
            AdvanceWonBases(report);
            AdvancePrisoners(report);
            AdvanceApproval(report);
            LetPeopleJoin(report);
            AdvanceWaiting(report);
            AdvanceDiscovery(report);
            AdvanceCity(report);
            PutIdleHandsToWork();
            WriteDownWhatWeSee();
        }
    }
}
