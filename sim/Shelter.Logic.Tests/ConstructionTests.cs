using System;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Outposts;
using Shelter.Logic.Rng;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// Construction. You do not build Mars by hand — eight people cannot erect
    /// habitats in their spare time. Machines build; crew supervise.
    /// </summary>
    [TestFixture]
    public class ConstructionTests
    {
        private static MarsColony WithWorkshop(bool staffed = true)
        {
            // FixedRandom(1.0) never fails a module — otherwise the workshop breaks
            // partway through and construction silently stalls, which is correct
            // behaviour and a useless test. The MAP keeps its own seeded RNG.
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(3), LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            // A habitat and a reclaimer, or the stores below have nowhere to go —
            // Add() clamps to capacity, so with no tanks the supplies silently vanish,
            // the crew starve, the workshop goes unstaffed and construction stalls at
            // fabrication rate zero. That is correct behaviour and a useless fixture.
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("lsX", ModuleCatalog.LifeSupportT1));
            if (staffed)
            {
                c.AddCrew(new CrewMember("t1", "Tech1", 3));
                c.AddCrew(new CrewMember("t2", "Tech2", 3));
                c.AssignCrewToModule("t1", "shop");
                c.AssignCrewToModule("t2", "shop");
            }
            c.Resources.Add(ResourceKind.Materials, 400);
            c.Resources.Add(ResourceKind.LifeSupport, 2000);
            c.Resources.Add(ResourceKind.Food, 400);
            return c;
        }

        [Test]
        public void TheFirstBuildings_NeedNoStone_ButGunsAndTowersDo()
        {
            ModuleDefinition[] first =
            {
                ModuleCatalog.HabitatT1, ModuleCatalog.GreenhouseT1, ModuleCatalog.LifeSupportT1, ModuleCatalog.GeneratorT1,
                ModuleCatalog.WorkshopT1, ModuleCatalog.CommsArrayT1, ModuleCatalog.StorageDepotT1, ModuleCatalog.QuarryT1,
            };
            Assert.That(first.All(d => d.BuildCostStone <= 0.0), Is.True);

            MarsColony c = WithWorkshop();
            Assert.That(c.QueueBuild(ModuleCatalog.TurretT1, "gun"), Is.Null, "no stone yet");
            c.AddModule(new ModuleInstance("pit", ModuleCatalog.QuarryT1));
            c.Resources.Add(ResourceKind.Stone, 50);
            Assert.That(c.QueueBuild(ModuleCatalog.TurretT1, "gun"), Is.Not.Null);
            Assert.That(c.Resources.AmountOf(ResourceKind.Stone), Is.EqualTo(40));
        }

        [Test]
        public void WithoutAWorkshop_TheColonyCannotGrowAtAll()
        {
            // It can repair. It cannot BUILD. Nothing erects itself.
            MarsColony c = new MarsColony(new FixedRandom(1.0));
            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.Resources.Add(ResourceKind.Materials, 400);

            Assert.That(c.FabricationRate, Is.EqualTo(0.0));
            Assert.That(c.QueueBuild(ModuleCatalog.HabitatT1, "hab1"), Is.Null);
        }

        [Test]
        public void BuildingTakesTime_NotJustMaterials()
        {
            MarsColony c = WithWorkshop();
            ConstructionProject p = c.QueueBuild(ModuleCatalog.HabitatT1, "hab1");

            Assert.That(p, Is.Not.Null);
            Assert.That(c.ModuleById("hab1"), Is.Null, "It does not exist the instant you pay for it.");
            Assert.That(p.SolsRemainingAt(c.FabricationRate), Is.GreaterThan(1));

            for (int i = 0; i < 20; i++) c.Tick();
            Assert.That(c.ModuleById("hab1"), Is.Not.Null, "...but it does get finished.");
        }

        [Test]
        public void HalfTheBuilders_FinishWhatIsNearestDone_AndNothingStandsStill()
        {
            MarsColony c = WithWorkshop();
            ConstructionProject big = c.QueueBuild(ModuleCatalog.HabitatT1, "big"), small = c.QueueBuild(ModuleCatalog.GeneratorT1, "small");
            if (big.WorkRequired < small.WorkRequired) { ConstructionProject t = big; big = small; small = t; }
            int promised = c.SolsToFinish(small), later = c.SolsToFinish(big);
            c.Tick();
            Assert.That(big.WorkDone, Is.GreaterThan(0.0));
            Assert.That(small.WorkDone, Is.EqualTo(big.WorkDone * 3).Within(.01), "Half to the nearest done, and the other half shared.");
            Assert.That(promised, Is.LessThan(later));
            int sols = 1; while (!small.IsComplete && sols < 200) { c.Tick(); sols++; }
            Assert.That(sols, Is.EqualTo(promised).Within(2), "What the screen promises is what happens.");
        }

        [Test]
        public void MaterialsAreSpentUpFront()
        {
            // The rigs need the stock before they start.
            MarsColony c = WithWorkshop();
            double before = c.Resources.AmountOf(ResourceKind.Materials);
            c.QueueBuild(ModuleCatalog.HabitatT1, "hab1");

            Assert.That(c.Resources.AmountOf(ResourceKind.Materials),
                Is.EqualTo(before - ModuleCatalog.HabitatT1.BuildCostMaterials));
        }

        [Test]
        public void BuildRateIsFabricationCapacity_NotHeadcount()
        {
            // The whole point. Adding people does not make things go up faster;
            // adding WORKSHOPS does.
            MarsColony oneShop = WithWorkshop();
            double rateOne = oneShop.FabricationRate;

            MarsColony twoShops = WithWorkshop();
            twoShops.AddModule(new ModuleInstance("shop2", ModuleCatalog.WorkshopT1));
            twoShops.AddCrew(new CrewMember("t3", "Tech3", 3));
            twoShops.AddCrew(new CrewMember("t4", "Tech4", 3));
            twoShops.AssignCrewToModule("t3", "shop2");
            twoShops.AssignCrewToModule("t4", "shop2");

            Assert.That(twoShops.FabricationRate, Is.GreaterThan(rateOne));

            MarsColony crowd = WithWorkshop();
            for (int i = 0; i < 10; i++) crowd.AddCrew(new CrewMember("x" + i, "Idle" + i, 3));
            Assert.That(crowd.FabricationRate, Is.EqualTo(rateOne),
                "Ten idle colonists do not build faster than the rigs can fabricate.");
        }

        [Test]
        public void AnUnstaffedWorkshop_BuildsSlowly()
        {
            // Crew supervise the rigs. Nobody watching, less throughput — but not zero,
            // because the machines are the ones doing the work.
            MarsColony supervised = WithWorkshop(staffed: true);
            MarsColony unattended = WithWorkshop(staffed: false);

            Assert.That(unattended.FabricationRate, Is.LessThan(supervised.FabricationRate));
        }

        [Test]
        public void EverythingUnderConstruction_MovesTogether()
        {
            MarsColony c = WithWorkshop();
            c.QueueBuild(ModuleCatalog.HabitatT1, "hab1");
            c.QueueBuild(ModuleCatalog.GeneratorT1, "gen9");

            Assert.That(c.UnderConstruction.Count, Is.EqualTo(2));
            for (int i = 0; i < 3; i++) c.Tick();

            Assert.That(c.UnderConstruction[0].WorkDone, Is.GreaterThan(0.0));
            Assert.That(c.UnderConstruction[1].WorkDone, Is.GreaterThan(0.0),
                "A job stuck at 0% behind another reads as broken.");
        }

        [Test]
        public void YouCannotQueueWhatYouCannotAfford()
        {
            MarsColony c = WithWorkshop();
            c.Resources.Consume(ResourceKind.Materials, 1000);

            Assert.That(c.QueueBuild(ModuleCatalog.HabitatT1, "hab1"), Is.Null);
        }

        [Test]
        public void CompletionIsReported_SoTheHudCanCelebrateIt()
        {
            MarsColony c = WithWorkshop();
            c.QueueBuild(ModuleCatalog.HabitatT1, "hab1");

            string completed = null;
            for (int i = 0; i < 30 && completed == null; i++)
                completed = c.Tick().ConstructionCompleted;

            Assert.That(completed, Is.EqualTo(ModuleCatalog.HabitatT1.DisplayName));
        }
    
        [Test]
        public void BuildingDrawsPower_SoItCompetesWithLifeSupport()
        {
            // Sintering regolith and running autonomous rigs is energy-intensive. You
            // cannot expand through a dust storm without browning out the colony.
            MarsColony c = WithWorkshop();
            Assert.That(c.ConstructionPowerDraw, Is.EqualTo(0.0), "Idle rigs draw nothing.");

            c.QueueBuild(ModuleCatalog.HabitatT1, "hab1");

            Assert.That(c.ConstructionPowerDraw, Is.GreaterThan(0.0));
            Assert.That(c.ConstructionPowerDraw,
                Is.EqualTo(c.FabricationRate * MarsColony.PowerPerFabricationUnit).Within(0.001));
        }

        [Test]
        public void AnUpgrade_LeavesTheOldOneRunning()
        {
            // Upgrading your only water reclaimer must not be what kills you.
            MarsColony c = WithWorkshop();
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            Assert.That(c.ModuleById("ls1").IsOperational, Is.True);

            ConstructionProject p = c.QueueUpgrade("ls1", ModuleCatalog.LifeSupportT2);

            Assert.That(p, Is.Not.Null);
            Assert.That(c.ModuleById("ls1").IsOperational, Is.True,
                "The old one runs until the new one is ready.");
        }

        [Test]
        public void AnUpgradeCostsOnlyTheDifference()
        {
            MarsColony c = WithWorkshop();
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            double before = c.Resources.AmountOf(ResourceKind.Materials);

            c.QueueUpgrade("ls1", ModuleCatalog.LifeSupportT2);

            double expected = ModuleCatalog.LifeSupportT2.BuildCostMaterials
                              - ModuleCatalog.LifeSupportT1.BuildCostMaterials;
            Assert.That(before - c.Resources.AmountOf(ResourceKind.Materials),
                Is.EqualTo(expected).Within(0.001),
                "You are rebuilding it, not buying a second one.");
        }

        [Test]
        public void AFinishedUpgrade_KeepsItsCrewAndGainsTheTier()
        {
            MarsColony c = WithWorkshop();
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddCrew(new CrewMember("g1", "Gardener", 3));
            c.AssignCrewToModule("g1", "gh1");

            c.QueueUpgrade("gh1", ModuleCatalog.GreenhouseT2);
            for (int i = 0; i < 40; i++) c.Tick();

            Assert.That(c.ModuleById("gh1").Definition.Tier, Is.EqualTo(2));
            Assert.That(c.ModuleById("gh1").IsOperational, Is.True);
            Assert.That(c.ModuleById("gh1").AssignedCrewIds, Contains.Item("g1"),
                "Same room, rebuilt — the crew did not go anywhere.");
        }

        [Test]
        public void YouCannotUpgradeDownwards_OrAcrossTypes()
        {
            MarsColony c = WithWorkshop();
            c.AddModule(new ModuleInstance("ls2", ModuleCatalog.LifeSupportT2));

            Assert.That(c.QueueUpgrade("ls2", ModuleCatalog.LifeSupportT1), Is.Null);
            Assert.That(c.QueueUpgrade("ls2", ModuleCatalog.GeneratorT2), Is.Null,
                "A reclaimer does not become a solar array.");
        }

        [Test]
        public void OutpostsGoThroughTheSamePipeline()
        {
            // An outpost is a structure, and structures take time. Previously it
            // appeared the instant you paid, which was inconsistent with everything else.
            MarsColony c = WithWorkshop();
            c.Map.Sweep(3, 40);
            MapSite ice = c.Map.Candidates.First(s => s.Kind == MapSiteKind.IceDeposit);
            ice.Survey();

            ConstructionProject p = c.QueueOutpost(ice.Id, OutpostCatalog.IceMine, "ice1");

            Assert.That(p, Is.Not.Null);
            Assert.That(p.Kind, Is.EqualTo(ProjectKind.Outpost));
            Assert.That(c.OutpostById("ice1"), Is.Null, "Not the instant you pay for it.");

            for (int i = 0; i < 40; i++) c.Tick();
            Assert.That(c.OutpostById("ice1"), Is.Not.Null);
        }
    
        [Test]
        public void AnUpgradeChangesFiveThings_NotJustCapacity()
        {
            ModuleDefinition t1 = ModuleCatalog.GreenhouseT1;
            ModuleDefinition t2 = ModuleCatalog.GreenhouseT2;

            Assert.That(t2.ProductionPerSol[ResourceKind.Food],
                Is.GreaterThan(t1.ProductionPerSol[ResourceKind.Food]), "output");
            Assert.That(t2.MeanSolsBetweenFailures,
                Is.GreaterThan(t1.MeanSolsBetweenFailures * 1.5), "reliability roughly doubles");
            Assert.That(t2.CapacityAdded[ResourceKind.Food],
                Is.GreaterThan(t1.CapacityAdded[ResourceKind.Food]), "capacity");
            Assert.That(t2.UpkeepPerSol[ResourceKind.Power],
                Is.GreaterThan(t1.UpkeepPerSol[ResourceKind.Power]), "costs more power");
            Assert.That(t2.CrewSlots, Is.GreaterThan(t1.CrewSlots), "and more hands");
        }

        [Test]
        public void UpgradesAreNotFreeWins()
        {
            // Every tier-2 module demands more of something. An upgrade you cannot
            // power, staff or water is worse than the tier-1 you replaced.
            foreach (ModuleDefinition t2 in ModuleCatalog.All.Where(d => d.Tier >= 2))
            {
                ModuleDefinition t1 = ModuleCatalog.Find(t2.Type, t2.Tier - 1);
                if (t1 == null) continue;

                double powerT1, powerT2;
                t1.UpkeepPerSol.TryGetValue(ResourceKind.Power, out powerT1);
                t2.UpkeepPerSol.TryGetValue(ResourceKind.Power, out powerT2);

                // Either it costs more to RUN, or it costs disproportionately more to
                // BUILD. The solar array is the second kind: 2.3x the materials for
                // 1.7x the output, so capital efficiency is where it pays.
                bool costsMoreToRun = powerT2 > powerT1
                                      || t2.CrewSlots > t1.CrewSlots
                                      || t2.WaterFootprint > t1.WaterFootprint;
                bool costsMoreToBuild =
                    t2.BuildCostMaterials / Math.Max(1.0, Output(t2))
                    > t1.BuildCostMaterials / Math.Max(1.0, Output(t1));

                Assert.That(costsMoreToRun || costsMoreToBuild, Is.True,
                    t2.DisplayName + " demands nothing extra on any axis — then upgrading " +
                    "is never a decision, it is just a button you press when you can.");
            }
        }

        [Test]
        public void TierTwoWaterRecovery_HALVESTheLeak()
        {
            // Not a 4% improvement. Loss is footprint x (1 - recovery), so 92% -> 96%
            // cuts the leak in half — enough to tip the water loop to break-even with
            // no ice mine at all. The best upgrade in the game.
            double lossT1 = 1.0 - WaterRecovery.Tier1;
            double lossT2 = 1.0 - WaterRecovery.Tier2;
            Assert.That(lossT2, Is.EqualTo(lossT1 / 2.0).Within(0.005));
        }

        private static double Output(ModuleDefinition d)
        {
            double sum = 0;
            foreach (var kv in d.ProductionPerSol) sum += kv.Value;
            return sum;
        }

        [Test]
        public void ABiggerSolarFarm_IsMoreToKeepClean()
        {
            // Dust falls as a FRACTION, the same on every panel — so the farm's size
            // bites on the cleaning side. One technician covers a smaller share of a
            // bigger farm.
            MarsColony small = WithWorkshop();
            small.AddCrew(new CrewMember("m1", "Tech", 3));
            small.AssignCrew("m1", AssignmentKind.Maintenance);

            MarsColony sprawling = WithWorkshop();
            for (int i = 0; i < 5; i++)
                sprawling.AddModule(new ModuleInstance("a" + i, ModuleCatalog.GeneratorT1));
            sprawling.AddCrew(new CrewMember("m1", "Tech", 3));
            sprawling.AssignCrew("m1", AssignmentKind.Maintenance);

            for (int i = 0; i < 40; i++) { small.Tick(); sprawling.Tick(); }

            Assert.That(sprawling.Dust, Is.GreaterThan(small.Dust),
                "The same technician cannot keep five times the panels clean.");
        }
    }
}
