using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// THIS IS WHY THE LOGIC LAYER IS PURE.
    ///
    /// Because the simulation depends on nothing else, these tests run thousands of
    /// sols headlessly in milliseconds and assert properties of the ECONOMY rather
    /// than of a single tick. Balance stops being "play for twenty minutes and
    /// guess" and becomes something you can regression-test. See GAME-PLAN.md §5.
    /// </summary>
    [TestFixture]
    public class EconomyBalanceTests
    {
        /// <summary>A plausible early colony: power, air, food, storage, and six people.</summary>
        private static MarsColony StarterColony(int seed)
        {
            MarsColony colony = new MarsColony(new SeededRandom(seed));
            colony.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            colony.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            colony.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            colony.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            colony.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            colony.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));

            string[] names = { "Okonkwo", "Vasquez", "Bren", "Haddad", "Sørensen", "Ito" };
            for (int i = 0; i < names.Length; i++)
                colony.AddCrew(new CrewMember("c" + i, names[i], 3));

            colony.AssignCrewToModule("c0", "gen1");
            colony.AssignCrewToModule("c1", "gen2");
            colony.AssignCrewToModule("c2", "ls1");
            colony.AssignCrewToModule("c3", "gh1");
            colony.AssignCrewToModule("c4", "gh1");
            colony.AssignCrew("c5", AssignmentKind.Maintenance);

            // Landed stores. The expedition arrives with spares AND full water tanks —
            // you do not touch down on Mars with an empty loop. Add() clamps to
            // capacity, so this fills whatever the built tanks can hold.
            colony.Resources.Add(ResourceKind.Materials, 100);
            colony.Resources.Add(ResourceKind.LifeSupport, 1000);
            return colony;
        }

        /// <summary>Runs sols, repairing whatever broke, and reports what happened.</summary>
        private static (int deaths, int failures, int solsSurvived) Simulate(MarsColony colony, int sols)
        {
            int deaths = 0, failures = 0, s = 0;
            for (; s < sols; s++)
            {
                TickReport report = colony.Tick();
                deaths += report.Deaths.Count;
                failures += report.ModulesFailed.Count;

                // A competent operator repairs what broke, as soon as they can.
                foreach (ModuleInstance broken in colony.Modules.Where(m => !m.IsOperational).ToList())
                    colony.TryRepair(broken.Id);

                if (!colony.LivingCrew.Any()) break;
            }
            return (deaths, failures, s);
        }

        /// <summary>
        /// Simulates deployments bringing materials home every <paramref name="everySols"/> sols.
        /// </summary>
        private static (int deaths, int failures, int solsSurvived) SimulateWithResupply(
            MarsColony colony, int sols, int everySols, double payload)
        {
            int deaths = 0, failures = 0, s = 0;
            for (; s < sols; s++)
            {
                TickReport report = colony.Tick();
                deaths += report.Deaths.Count;
                failures += report.ModulesFailed.Count;

                if (everySols > 0 && colony.Sol % everySols == 0)
                    colony.Resources.Add(ResourceKind.Materials, payload);

                foreach (ModuleInstance broken in colony.Modules.Where(m => !m.IsOperational).ToList())
                    colony.TryRepair(broken.Id);

                if (!colony.LivingCrew.Any()) break;
            }
            return (deaths, failures, s);
        }

        [Test]
        public void WithoutResupply_TheColonyIsDoomed()
        {
            // THE CENTRAL CLAIM OF THE DESIGN, as a test.
            //
            // Nothing in the base produces Materials, and every repair consumes them.
            // A sealed colony therefore runs its cache down, stops repairing, and
            // dies — which is precisely WHY anyone ever goes outside. See
            // GAME-PLAN.md §3, "Deployments".
            //
            // Verified 2026-09-09 with the headless harness: the starter colony
            // exhausts 100 materials by ~sol 86 and is lost by ~sol 145.
            MarsColony colony = StarterColony(seed: 31337);
            var result = Simulate(colony, 400);

            // Materials run out first, repairs stop, and the death spiral follows:
            // once the water reclaimer breaks and cannot be fixed, recovery collapses
            // from 92% to 70% and the leak triples. Verified with Shelter.Sim.Diag.
            Assert.That(colony.LivingCrew.Count(), Is.EqualTo(0),
                "A sealed colony must die. If this ever passes, exploration has become optional.");
            Assert.That(result.solsSurvived, Is.LessThan(400));
        }

        [Test]
        public void ResupplyAlone_DoesNotSaveYou_BecauseWaterStillLeaks()
        {
            // Hauling alloys keeps the machines running. It does not refill the water
            // loop — only ice does. A colony that only ever resupplies still dies,
            // slower. This is what forces the player from "survive" to "establish".
            MarsColony colony = StarterColony(seed: 31337);
            var result = SimulateWithResupply(colony, 400, everySols: 25, payload: 30);

            Assert.That(result.deaths, Is.GreaterThan(0),
                "Hauled alloys do not refill the water loop. Only ice does — so exploration " +
                "must lead to a SOURCE, not just to salvage.");
        }

        [Test]
        public void IceMinePlusResupply_MakesTheColonyViable()
        {
            // THE WIN CONDITION OF THE EARLY GAME.
            // Ice reverses the water countdown; hauled alloys keep repairs going; and
            // crucially the colony needs ENOUGH PEOPLE to staff the mine without
            // stripping the greenhouse. Solving one constraint by robbing another is
            // how colonies die — see GrowingTooFast_KillsYou.
            MarsColony colony = StarterColony(seed: 31337);
            colony.AddCrew(new CrewMember("c6", "Nakamura", 3));
            colony.AddCrew(new CrewMember("c7", "Adeyemi", 3));
            colony.AddOutpost(new OutpostInstance("ice1", OutpostCatalog.IceMine));
            colony.AssignCrewToOutpost("c6", "ice1");
            colony.AssignCrewToOutpost("c7", "ice1");

            var result = SimulateWithResupply(colony, 400, everySols: 25, payload: 30);

            Assert.That(result.solsSurvived, Is.EqualTo(400));
            Assert.That(colony.LivingCrew.Count(), Is.GreaterThan(0),
                "Ice + alloys + enough hands = a colony that holds.");
        }

        [Test]
        public void StaffingAnOutpost_CostsCrewTheirCareers()
        {
            // Outpost duty is surface duty. Material independence is paid for in dose.
            // Feed the extra mouth BEFORE adding it — a second greenhouse. Skipping
            // that starves the colony, and the first to die is the outpost worker,
            // because KillMostVulnerable takes the highest-dose crew and that is
            // always the person standing outside. (An earlier draft of this test
            // learned that the hard way.)
            MarsColony colony = StarterColony(seed: 4242);
            colony.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT1));
            colony.AddCrew(new CrewMember("c6", "Nakamura", 3));
            colony.AddCrew(new CrewMember("c7", "Adeyemi", 3));
            colony.AssignCrewToModule("c7", "gh2");
            colony.AddOutpost(new OutpostInstance("ice1", OutpostCatalog.IceMine));
            Assert.That(colony.AssignCrewToOutpost("c6", "ice1"), Is.True, "Outpost assignment must succeed.");
            colony.CrewById("c6").SetStandingOrder(StandingOrder.OutpostDuty); // goes back after a storm or an injury
            colony.Resources.Add(ResourceKind.LifeSupport, 1000);

            SimulateWithResupply(colony, 300, everySols: 25, payload: 30);
            Assert.That(colony.CrewById("c6").Status, Is.Not.EqualTo(CrewStatus.Dead),
                "This test measures dose, so the subject has to survive it.");

            CrewMember outside = colony.CrewById("c6");
            CrewMember inside = colony.CrewById("c0");
            Assert.That(outside.CumulativeDoseMSv, Is.GreaterThan(inside.CumulativeDoseMSv * 3),
                "Standing outside must cost far more than standing inside.");
        }

        [Test]
        public void AWellRunColony_SurvivesTwoHundredSols()
        {
            // Resupply alone buys time, not viability — the reserve still drains.
            // 200 sols is inside the runway the landed reserve provides.
            MarsColony colony = StarterColony(seed: 12345);
            var result = SimulateWithResupply(colony, 200, everySols: 25, payload: 30);

            Assert.That(colony.LivingCrew.Count(), Is.GreaterThan(0));
            Assert.That(result.solsSurvived, Is.EqualTo(200));
        }

        [Test]
        public void ThingsStillBreak_TheColonyIsNeverSolved()
        {
            // The absorbing state is what killed Fallout Shelter's endgame: a maxed
            // vault with nothing left to push against. Entropy must never stop.
            MarsColony colony = StarterColony(seed: 999);
            var result = Simulate(colony, 300);

            Assert.That(result.failures, Is.GreaterThan(0),
                "If nothing ever breaks, the colony reaches a stable state and the game is over.");
        }

        [Test]
        public void NoMaintenanceCrew_MeansMoreBreakage()
        {
            MarsColony withTech = StarterColony(seed: 4242);
            var staffed = Simulate(withTech, 300);

            MarsColony withoutTech = StarterColony(seed: 4242);
            withoutTech.AssignCrewToModule("c5", "gh1");   // technician moved to production
            var unstaffed = Simulate(withoutTech, 300);

            Assert.That(unstaffed.failures, Is.GreaterThanOrEqualTo(staffed.failures),
                "Pulling the technician onto production must cost reliability — that is the allocation puzzle.");
        }

        [Test]
        public void AbandonedColony_Dies()
        {
            // The failure case must be real, or survival means nothing.
            MarsColony colony = StarterColony(seed: 7);
            colony.AutopilotEnabled = false;
            foreach (CrewMember member in colony.LivingCrew.ToList())
                colony.AssignCrew(member.Id, AssignmentKind.Idle);

            var result = Simulate(colony, 60);

            Assert.That(result.deaths, Is.GreaterThan(0),
                "Nobody working means nobody breathing. Survival must be earned.");
        }

        [Test]
        public void DoseAccumulates_SoTheRosterTurnsOver()
        {
            // Over a long run, crew should be visibly aging out of surface work even
            // while sheltered — which is what forces training and colony growth.
            MarsColony colony = StarterColony(seed: 31337);
            colony.AddCrew(new CrewMember("c6", "Nakamura", 3));
            colony.AddCrew(new CrewMember("c7", "Adeyemi", 3));
            colony.AddOutpost(new OutpostInstance("ice1", OutpostCatalog.IceMine));
            colony.AssignCrewToOutpost("c6", "ice1");
            colony.AssignCrewToOutpost("c7", "ice1");
            SimulateWithResupply(colony, 400, everySols: 25, payload: 30);

            double highest = colony.LivingCrew.Max(c => c.CumulativeDoseMSv);
            Assert.That(highest, Is.GreaterThan(0.0));
            Assert.That(colony.LivingCrew.All(c => c.CumulativeDoseMSv > 0), Is.True,
                "Everyone accrues dose. There is no safe place on Mars, only safer.");
        }

        /// <summary>Same six crew, same cache — but far more infrastructure than they can run.</summary>
        private static MarsColony OverbuiltColony(int seed)
        {
            MarsColony colony = new MarsColony(new SeededRandom(seed));
            // Twice the plant, spread across the same headcount.
            colony.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            colony.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            colony.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            colony.AddModule(new ModuleInstance("ls2", ModuleCatalog.LifeSupportT1));
            colony.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            colony.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT2));
            colony.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            colony.AddModule(new ModuleInstance("hab2", ModuleCatalog.HabitatT1));
            colony.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            colony.AddModule(new ModuleInstance("lab", ModuleCatalog.LaboratoryT1));
            colony.AddModule(new ModuleInstance("fuel", ModuleCatalog.FuelPlantT1));

            string[] names = { "Okonkwo", "Vasquez", "Bren", "Haddad", "Sorensen", "Ito" };
            for (int i = 0; i < names.Length; i++)
                colony.AddCrew(new CrewMember("c" + i, names[i], 3));

            // Six people cannot staff eleven modules. Everything runs thin.
            colony.AssignCrewToModule("c0", "gen1");
            colony.AssignCrewToModule("c1", "gen2");
            colony.AssignCrewToModule("c2", "ls1");
            colony.AssignCrewToModule("c3", "ls2");
            colony.AssignCrewToModule("c4", "gh1");
            colony.AssignCrew("c5", AssignmentKind.Maintenance);

            colony.Resources.Add(ResourceKind.Materials, 100);
            colony.Resources.Add(ResourceKind.LifeSupport, 1000);
            return colony;
        }

        [Test]
        public void GrowingTooFast_KillsYou()
        {
            // THE CORE TENSION: expansion is not free. More plant means more upkeep,
            // more failures to repair, and the same crew spread thinner across it.
            // A colony that overbuilds should do measurably worse than a lean one
            // given identical crew, materials and luck.
            const int seed = 20260909;
            const int sols = 300;

            var lean = SimulateWithResupply(StarterColony(seed), sols, everySols: 25, payload: 30);
            MarsColony leanColony = StarterColony(seed);
            SimulateWithResupply(leanColony, sols, everySols: 25, payload: 30);

            MarsColony bloated = OverbuiltColony(seed);
            var overbuilt = SimulateWithResupply(bloated, sols, everySols: 25, payload: 30);

            // NOTE ON METRICS: neither total failures NOR failure-rate works here.
            // A dying colony racks up fewer absolute failures (it stops early), and
            // its rate is deflated too because BROKEN modules no longer roll. Both
            // fooled earlier drafts of this test. Survival and committed footprint
            // are the honest signals.
            Assert.That(overbuilt.solsSurvived, Is.LessThan(lean.solsSurvived),
                "Overbuilding on a fixed crew must kill you sooner. Sprawl has to hurt.");
            Assert.That(bloated.LivingCrew.Count(), Is.LessThanOrEqualTo(leanColony.LivingCrew.Count()));
        }

        [Test]
        public void SimulationIsDeterministic_ForAGivenSeed()
        {
            // Reproducibility is what makes balancing possible at all: "my colony died
            // at sol 340" must be replayable.
            var a = Simulate(StarterColony(seed: 555), 250);
            var b = Simulate(StarterColony(seed: 555), 250);

            Assert.That(a.failures, Is.EqualTo(b.failures));
            Assert.That(a.deaths, Is.EqualTo(b.deaths));
            Assert.That(a.solsSurvived, Is.EqualTo(b.solsSurvived));
        }
    }
}
