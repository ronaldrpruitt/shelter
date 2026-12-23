using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class TickTests
    {
        /// <summary>A colony that never suffers a random failure, so tests isolate one rule at a time.</summary>
        private static MarsColony NoFailureColony()
        {
            return new MarsColony(new FixedRandom(1.0));   // roll of 1.0 never beats any probability
        }

        private static ModuleInstance Build(MarsColony colony, string id, ModuleDefinition def)
        {
            ModuleInstance m = new ModuleInstance(id, def);
            colony.AddModule(m);
            return m;
        }

        [Test]
        public void AutomatedPlant_RunsWithoutAnyone()
        {
            // Solar arrays, water reclaimers and Sabatier reactors are automated
            // plant, not workshops. Requiring a body in each of them made the colony
            // strand itself: nine crew slots against eight people meant the fuel
            // plant was permanently last in line and never ran.
            MarsColony colony = NoFailureColony();
            Build(colony, "gen1", ModuleCatalog.GeneratorT1);   // deliberately no crew

            colony.Tick();

            Assert.That(colony.Resources.AmountOf(ResourceKind.Power), Is.GreaterThan(0.0));
            Assert.That(ModuleCatalog.GeneratorT1.CrewSlots, Is.EqualTo(0));
            Assert.That(ModuleCatalog.LifeSupportT1.CrewSlots, Is.EqualTo(0));
            Assert.That(ModuleCatalog.FuelPlantT1.CrewSlots, Is.EqualTo(0));
        }

        [Test]
        public void CrewedWork_StillNeedsHands()
        {
            // Biological and craft work does not automate: planting, harvesting,
            // fabricating, researching.
            Assert.That(ModuleCatalog.GreenhouseT1.CrewSlots, Is.GreaterThan(0));
            Assert.That(ModuleCatalog.WorkshopT1.CrewSlots, Is.GreaterThan(0));
            Assert.That(ModuleCatalog.LaboratoryT1.CrewSlots, Is.GreaterThan(0));

            MarsColony colony = NoFailureColony();
            Build(colony, "gen", ModuleCatalog.GeneratorT1);
            Build(colony, "gh", ModuleCatalog.GreenhouseT1);    // unstaffed
            colony.Tick();

            Assert.That(colony.Resources.AmountOf(ResourceKind.Food), Is.EqualTo(0.0),
                "An empty greenhouse grows nothing.");
        }

        [Test]
        public void PartialStaffing_ScalesOutputLinearly()
        {
            // Greenhouse has 2 slots; staffing one gives half output.
            MarsColony half = NoFailureColony();
            // Autopilot off in BOTH colonies: it would fill the greenhouse's empty slot,
            // which would make "half-staffed" impossible to construct. This test is about
            // the staffing-to-output curve, not about who decides the staffing.
            half.AutopilotEnabled = false;
            Build(half, "gh", ModuleCatalog.GreenhouseT1);
            Build(half, "gen", ModuleCatalog.GeneratorT1);
            half.AddCrew(new CrewMember("a", "A", 3));
            half.AddCrew(new CrewMember("b", "B", 3));
            half.AssignCrewToModule("a", "gh");
            half.AssignCrewToModule("b", "gen");
            TickReport halfReport = half.Tick();

            MarsColony full = NoFailureColony();
            full.AutopilotEnabled = false;
            Build(full, "gh", ModuleCatalog.GreenhouseT1);
            Build(full, "gen", ModuleCatalog.GeneratorT1);
            full.AddCrew(new CrewMember("a", "A", 3));
            full.AddCrew(new CrewMember("b", "B", 3));
            full.AddCrew(new CrewMember("c", "C", 3));
            full.AssignCrewToModule("a", "gh");
            full.AssignCrewToModule("b", "gh");
            full.AssignCrewToModule("c", "gen");
            TickReport fullReport = full.Tick();

            double halfFood = halfReport.Produced.ContainsKey(ResourceKind.Food) ? halfReport.Produced[ResourceKind.Food] : 0;
            double fullFood = fullReport.Produced.ContainsKey(ResourceKind.Food) ? fullReport.Produced[ResourceKind.Food] : 0;
            Assert.That(fullFood, Is.GreaterThan(halfFood));
        }

        [Test]
        public void PowerShortage_DegradesEveryPoweredModule()
        {
            // Life support + greenhouse + fuel plant draw more than one array supplies.
            MarsColony colony = NoFailureColony();
            Build(colony, "gen", ModuleCatalog.GeneratorT1);
            Build(colony, "ls", ModuleCatalog.LifeSupportT1);
            Build(colony, "gh", ModuleCatalog.GreenhouseT1);
            Build(colony, "fuel", ModuleCatalog.FuelPlantT1);
            for (int i = 0; i < 5; i++)
            {
                colony.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            }
            colony.AssignCrewToModule("c0", "gen");
            colony.AssignCrewToModule("c1", "ls");
            colony.AssignCrewToModule("c2", "gh");
            colony.AssignCrewToModule("c3", "gh");
            colony.AssignCrewToModule("c4", "fuel");

            TickReport report = colony.Tick();

            Assert.That(report.PowerSatisfaction, Is.LessThan(1.0),
                "Demand exceeds one array — everything should run degraded.");
            Assert.That(report.PowerSatisfaction, Is.GreaterThan(0.0));
        }

        [Test]
        public void FailedModule_StopsProducing_ButStillHoldsItsStorage()
        {
            MarsColony colony = NoFailureColony();
            ModuleInstance gen = Build(colony, "gen", ModuleCatalog.GeneratorT1);
            colony.AddCrew(new CrewMember("c1", "Vasquez", 3));
            colony.AssignCrewToModule("c1", "gen");

            double capBefore = colony.Resources.CapOf(ResourceKind.Power);
            gen.Fail();
            colony.Tick();

            Assert.That(colony.Resources.AmountOf(ResourceKind.Power), Is.EqualTo(0.0));
            Assert.That(colony.Resources.CapOf(ResourceKind.Power), Is.EqualTo(capBefore),
                "A broken tank is still a tank.");
        }

        [Test]
        public void SustainedLifeSupportFailure_KillsSomeone_AndTracesToADecision()
        {
            // GAME-PLAN.md §3: death must always be traceable to a decision.
            // Here the decision is leaving life support unbuilt.
            MarsColony colony = NoFailureColony();
            Build(colony, "hab", ModuleCatalog.HabitatT1);
            colony.AddCrew(new CrewMember("c1", "Bren", 3));

            TickReport last = null;
            for (int sol = 0; sol < MarsColony.SolsOfAsphyxiationBeforeDeath; sol++)
                last = colony.Tick();

            Assert.That(last.Deaths, Is.Not.Empty);
            Assert.That(last.Deaths[0], Does.Contain("life support"));
            Assert.That(colony.LivingCrew.Count(), Is.EqualTo(0));
        }

        [Test]
        public void BriefShortfall_IsSurvivable()
        {
            MarsColony colony = NoFailureColony();
            Build(colony, "hab", ModuleCatalog.HabitatT1);
            colony.AddCrew(new CrewMember("c1", "Bren", 3));

            TickReport first = colony.Tick();

            Assert.That(first.Shortfalls.ContainsKey(ResourceKind.LifeSupport), Is.True);
            Assert.That(first.Deaths, Is.Empty, "One bad sol should scare you, not kill you.");
        }
    
        [Test]
        public void Dust_AccumulatesAndCostsSolarOutput()
        {
            // Mars's defining nuisance. Two rovers died of it.
            MarsColony colony = NoFailureColony();
            Build(colony, "gen1", ModuleCatalog.GeneratorT1);
            Build(colony, "gen2", ModuleCatalog.GeneratorT1);

            for (int i = 0; i < 30; i++) colony.Tick();

            Assert.That(colony.Dust, Is.GreaterThan(0.0), "Dust settles whether you like it or not.");
            Assert.That(colony.SolarEfficiency, Is.LessThan(1.0));
        }

        [Test]
        public void Technicians_CleanThePanels()
        {
            MarsColony dirty = NoFailureColony();
            Build(dirty, "gen1", ModuleCatalog.GeneratorT1);
            for (int i = 0; i < 30; i++) dirty.Tick();

            MarsColony tended = NoFailureColony();
            Build(tended, "gen1", ModuleCatalog.GeneratorT1);
            tended.AddCrew(new CrewMember("t1", "Tech", 3));
            tended.AssignCrew("t1", AssignmentKind.Maintenance);
            for (int i = 0; i < 30; i++) tended.Tick();

            Assert.That(tended.Dust, Is.LessThan(dirty.Dust),
                "Maintenance crew have a second job beyond repairs.");
        }

        [Test]
        public void ABiggerSolarFarm_NeedsMoreHands()
        {
            // Dust is a tax that GROWS WITH YOU — per-panel work, like the water
            // footprint. One technician cannot keep an unlimited farm clean.
            MarsColony small = NoFailureColony();
            Build(small, "gen1", ModuleCatalog.GeneratorT1);
            small.AddCrew(new CrewMember("t1", "Tech", 3));
            small.AssignCrew("t1", AssignmentKind.Maintenance);

            MarsColony sprawling = NoFailureColony();
            for (int i = 0; i < 6; i++) Build(sprawling, "gen" + i, ModuleCatalog.GeneratorT1);
            sprawling.AddCrew(new CrewMember("t1", "Tech", 3));
            sprawling.AssignCrew("t1", AssignmentKind.Maintenance);

            for (int i = 0; i < 40; i++) { small.Tick(); sprawling.Tick(); }

            Assert.That(sprawling.Dust, Is.GreaterThan(small.Dust),
                "More panels, more cleaning — expansion carries a maintenance debt.");
        }

        [Test]
        public void DustNeverFullyBuriesAnArray()
        {
            MarsColony colony = NoFailureColony();
            for (int i = 0; i < 8; i++) Build(colony, "gen" + i, ModuleCatalog.GeneratorT1);
            for (int i = 0; i < 400; i++) colony.Tick();

            Assert.That(colony.SolarEfficiency,
                Is.GreaterThanOrEqualTo(MarsColony.MinimumSolarEfficiency),
                "Neglect should cripple you, not instantly end the run.");
        }
    }
}
