using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;
using Shelter.Logic.Persistence;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>Everything the 2026-12-22 playtest found, pinned so it stays fixed.</summary>
    [TestFixture]
    public sealed class PlaytestFixTests
    {
        private static MarsColony Colony(out SeededRandom rng, string site = "utopia", int seed = 11)
        {
            rng = new SeededRandom(seed);
            MarsColony c = new MarsColony(rng, MapGenerator.Generate(new SeededRandom(seed + 1), LandingSites.ById(site)));
            foreach (ModuleDefinition d in new[] { ModuleCatalog.HabitatT1, ModuleCatalog.LifeSupportT1, ModuleCatalog.GreenhouseT1,
                ModuleCatalog.GreenhouseT1, ModuleCatalog.WorkshopT1, ModuleCatalog.StorageDepotT1, ModuleCatalog.FuelPlantT1,
                ModuleCatalog.GeneratorT1, ModuleCatalog.GeneratorT1, ModuleCatalog.GeneratorT1 })
                c.AddModule(new ModuleInstance("m" + c.Modules.Count, d));
            for (int i = 0; i < 8; i++) c.AddCrew(new CrewMember("c" + i, "Crew " + i, 3));
            foreach (ResourceKind k in ResourcePool.AllKinds) c.Resources.Add(k, 5000);
            c.SetVehicle(VehicleTier.Rover);
            c.Map.Sweep(2, 6);
            c.Tick();
            return c;
        }

        private static MapSite Near(MarsColony c, int skip = 0)
        {
            return c.Map.Candidates.Where(s => s.Ring <= c.EffectiveReach && !s.RequiresFlight).OrderBy(s => s.Ring).Skip(skip).First();
        }

        [Test]
        public void AfterATrip_TheVehicleNeedsTime_AndTheTeamDoesNot()
        {
            MarsColony c = Colony(out SeededRandom rng);
            List<MapSite> far = c.Map.Candidates
                .Where(s => s.Ring <= c.EffectiveReach && !s.RequiresFlight && !MarsColony.IsWalk(s)).ToList();
            string first = far[0].Id, second = far[1].Id;
            Deployment d = c.LaunchDeployment(first, new[] { "c0", "c1" });
            d.Abort(); c.RecoverDeployment(d);

            Assert.That(c.LaunchDeployment(second, new[] { "c2" }), Is.Null, "The rover is being serviced.");
            while (c.Sol < c.VehicleReadySol) c.Tick();
            Assert.That(c.LaunchDeployment(second, new[] { "c0" }), Is.Not.Null, "Nobody has to rest.");
        }

        [Test]
        public void EveryKindOfPlace_HasItsOwnScenes_AndTheyVary()
        {
            Dictionary<MapSiteKind, HashSet<string>> seen = new Dictionary<MapSiteKind, HashSet<string>>();
            foreach (MapSiteKind kind in new[] { MapSiteKind.IceDeposit, MapSiteKind.OreDeposit, MapSiteKind.Wreck,
                MapSiteKind.SupplyDrop, MapSiteKind.LavaTube, MapSiteKind.HighGround, MapSiteKind.Anomaly })
            {
                seen[kind] = new HashSet<string>();
                for (int s = 0; s < 40; s++)
                    foreach (Encounter e in EncounterLibrary.For(new MapSite("x", "X", 1, kind, 1.0), new SeededRandom(s))) seen[kind].Add(e.Id);
                Assert.That(seen[kind].Count, Is.GreaterThanOrEqualTo(3), kind.ToString());
            }
            foreach (MapSiteKind a in seen.Keys)
                foreach (MapSiteKind b in seen.Keys)
                    if (a != b) Assert.That(seen[a].Overlaps(seen[b]), Is.False, a + " and " + b + " share a scene");
        }

        [Test]
        public void TheSignal_IsTheLastSceneOfItsRun()
        {
            MapSite source = new MapSite("signal", "Signal", 6, MapSiteKind.SignalSource, 1.0);
            Assert.That(EncounterLibrary.For(source, new SeededRandom(2)).Last().Id, Is.EqualTo("the_signal"));
        }

        [Test]
        public void AHopper_IsBuiltNotBought_AndSurvivesASave()
        {
            MarsColony c = Colony(out SeededRandom rng);
            Assert.That(c.QueueVehicle(out string why), Is.Null); Assert.That(why, Does.Contain("bay"));
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            c.Resources.Add(ResourceKind.Materials, 5000);

            Assert.That(c.QueueVehicle(out why), Is.Not.Null, why);
            Assert.That(c.Vehicle.CanFly, Is.False);
            Assert.That(c.QueueVehicle(out why), Is.Null, "One at a time.");
            c.Tick();
            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);
            for (int i = 0; i < 60 && !back.Vehicle.CanFly; i++) { back.Tick(); back.Resources.Add(ResourceKind.Power, 500); }
            Assert.That(back.Vehicle.CanFly, Is.True);
        }

        [Test]
        public void TheWaterLedger_AddsUpToWhatTheTickActuallyDoes()
        {
            MarsColony c = Colony(out _);
            c.Resources.Consume(ResourceKind.LifeSupport, 60);
            for (int i = 0; i < 5; i++) { c.Tick(); c.Resources.Add(ResourceKind.Power, 5000); }
            double expected = ResourceLedger.For(c, ResourceKind.LifeSupport).Sum(l => l.PerSol);
            double before = c.Resources.AmountOf(ResourceKind.LifeSupport);
            c.Tick();
            Assert.That(c.Resources.AmountOf(ResourceKind.LifeSupport) - before, Is.EqualTo(expected).Within(0.35));
        }

        [Test]
        public void Tharsis_LosesWaterFasterThanUtopia()
        {
            Assert.That(Colony(out _, "tharsis").WaterLossPerSol, Is.GreaterThan(Colony(out _, "utopia").WaterLossPerSol * 1.1));
        }

        [Test]
        public void AQueuedBuild_NeverStallsForWantOfABuilder()
        {
            MarsColony c = Colony(out _);
            foreach (ModuleDefinition d in new[] { ModuleCatalog.GreenhouseT1, ModuleCatalog.CommsArrayT1, ModuleCatalog.InfirmaryT1, ModuleCatalog.VehicleBayT1 })
                c.AddModule(new ModuleInstance("extra" + c.Modules.Count, d));
            for (int i = 0; i < 3; i++) c.Tick();
            foreach (ResourceKind k in ResourcePool.AllKinds) c.Resources.Add(k, 5000);
            c.RestoreConstruction(new ConstructionProject("depot", "Storage Depot", 30), ModuleCatalog.StorageDepotT1, null);

            for (int i = 0; i < 25; i++) { c.Tick(); c.Resources.Add(ResourceKind.Power, 5000); }

            Assert.That(c.CanQueueBuilds, Is.True);
            Assert.That(c.UnderConstruction, Is.Empty, "More posts than people must not stop the workshop.");
        }

        [Test]
        public void GoalsContinueAfterContact()
        {
            MarsColony c = Colony(out _);
            Assert.That(MissionControl.CurrentObjectives(c), Has.Count.EqualTo(MissionControl.BlackoutObjectives.Count));
            Assert.That(MissionControl.SettlementObjectives.Count(o => !o.IsMet(c)), Is.GreaterThanOrEqualTo(5));
            Assert.That(MissionControl.SettlementObjectives.Last().IsMet(c), Is.False);
        }

        [Test]
        public void TheEnding_CanBeReached_WithAHopperAndABetterArray()
        {
            MarsColony c = Colony(out _);
            MapSite signal = c.Map.Sites.Single(s => s.Kind == MapSiteKind.SignalSource);
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));   // no hopper without one, and it holds fuel
            c.SetVehicle(VehicleTier.Lander);
            c.RoutineScan();
            Assert.That(signal.State, Is.EqualTo(MapSiteState.Hidden), "It takes a better array to hear it.");

            c.AddModule(new ModuleInstance("dish", ModuleCatalog.CommsArrayT2));
            for (int i = 0; i < 3; i++) { c.Tick(); c.Resources.Add(ResourceKind.Power, 5000); c.Resources.Add(ResourceKind.Fuel, 5000); }
            c.RoutineScan();
            Assert.That(signal.State, Is.EqualTo(MapSiteState.Detected));
            Assert.That(c.Resources.AmountOf(ResourceKind.Fuel), Is.GreaterThanOrEqualTo(c.Vehicle.FuelCostFor(signal.Ring)), "The bay's tanks must hold enough fuel.");

            string[] team = c.LivingCrew.Take(2).Select(m => m.Id).ToArray();
            Deployment trip = c.LaunchDeployment(signal.Id, team);
            Assert.That(trip, Is.Not.Null);
            for (int i = 0; i < 20 && trip.Current != null; i++) trip.Choose(trip.Current.Choices.Count - 1, c.TeamSkill(trip));
            c.RecoverDeployment(trip);

            Assert.That(MissionControl.SignalFound(c), Is.True);
        }

        [Test]
        public void PlacesOutOfReach_DoNotStopTheScans()
        {
            MarsColony c = Colony(out _);
            foreach (MapSite far in c.Map.Sites.Where(x => x.Ring > c.EffectiveReach)) far.Detect();
            foreach (MapSite near in c.Map.Candidates.Where(x => x.Ring <= c.EffectiveReach).ToList()) near.Survey();
            Assert.That(c.Map.Candidates.Count(), Is.GreaterThanOrEqualTo(4));
            c.AddModule(new ModuleInstance("dish", ModuleCatalog.CommsArrayT1));
            while (c.Sol % MarsColony.ScanEverySols != 0) { c.Tick(); c.Resources.Add(ResourceKind.Power, 5000); }

            Assert.That(c.RoutineScan(), Is.GreaterThan(0));
        }
    }
}
