using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>The robots that work, learn, fight and charge; and rushing a build to have one sooner.</summary>
    [TestFixture]
    public class HumanoidTests
    {
        private static readonly string[] Dome = { "hab1", "hab2" };

        private static MarsColony Landed(int seed = 5)
        {
            MarsColony colony = new MarsColony(
                new SeededRandom(seed), MapGenerator.Generate(new SeededRandom(seed + 1), LandingSites.UtopiaPlanitia));
            foreach (string id in Dome) colony.AddModule(new ModuleInstance(id, ModuleCatalog.HabitatT1));
            colony.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            colony.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            colony.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT2));
            colony.AddModule(new ModuleInstance("store", ModuleCatalog.StorageDepotT1));
            colony.AddModule(new ModuleInstance("fuel", ModuleCatalog.FuelPlantT1));
            colony.AddLandingParty();
            Fill(colony);
            return colony;
        }

        private static void Fill(MarsColony colony)
        {
            foreach (ResourceKind kind in ResourcePool.AllKinds) colony.Resources.Add(kind, 9000);
        }

        private static MarsColony WithBay(MarsColony colony)
        {
            colony.AddModule(new ModuleInstance("bay", ModuleCatalog.RobotBayT1));
            return colony;
        }

        private static MarsColony SaveAndLoad(MarsColony colony)
        {
            return ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(1)), out _);
        }

        [Test]
        public void AHumanoid_EatsNothing_AndNeedsNoBed()
        {
            MarsColony colony = Landed();
            int bunks = colony.FreeBunks;
            double water = colony.TotalWaterFootprint;

            colony.AddHumanoid("h2");

            Assert.That(colony.FreeBunks, Is.EqualTo(bunks));
            Assert.That(colony.TotalWaterFootprint, Is.EqualTo(water));
            Assert.That(colony.Tick().Consumed[ResourceKind.Food], Is.EqualTo(colony.People.Count()).Within(0.001));
        }

        [Test]
        public void AnotherOne_NeedsABay_PartsAndACharger()
        {
            MarsColony colony = Landed();
            Assert.That(colony.BuildHumanoid(), Does.Contain("robot bay"));

            WithBay(colony);
            Assert.That(colony.BuildHumanoid(), Does.Contain("robot parts"));

            colony.RobotParts = 9;
            for (int i = colony.Humanoids.Count(); i < colony.ChargingSpots; i++)
            {
                Fill(colony);
                Assert.That(colony.BuildHumanoid(), Is.Null);
            }
            Assert.That(colony.BuildHumanoid(), Does.Contain("charger"));
        }

        [Test]
        public void ABetterWorkshop_MakesThePartsHere()
        {
            MarsColony colony = WithBay(Landed());
            colony.AddModule(new ModuleInstance("shop2", ModuleCatalog.WorkshopT2));
            Fill(colony);
            Assert.That(colony.HumanoidCost, Is.EqualTo(MarsColony.HumanoidCostFromScratch));
            Assert.That(colony.BuildHumanoid(), Is.Null);
        }

        [Test]
        public void WhenItIsBuilt_ItJoinsTheCrew()
        {
            MarsColony colony = WithBay(Landed());
            colony.RobotParts = 1;
            Assert.That(colony.BuildHumanoid(), Is.Null);
            Assert.That(colony.RobotParts, Is.Zero);

            colony = SaveAndLoad(colony);
            for (int i = 0; i < 40 && colony.Humanoids.Count() < 2; i++)
            {
                Fill(colony);
                colony.Tick();
            }
            Assert.That(colony.Humanoids.Count(), Is.EqualTo(2));
            Assert.That(SaveAndLoad(colony).Humanoids.Count(), Is.EqualTo(2));
        }

        [Test]
        public void OnAuto_ItFightsToo_AndInSecurityItFightsBetter()
        {
            MarsColony colony = Landed();
            CrewMember robot = colony.Humanoids.Single();
            Assert.That(colony.Defenders(), Does.Contain(robot));
            double onAuto = colony.FighterFor(robot, 0, 0).Damage;

            colony.GiveOrder(robot.Id, StandingOrder.Guard);
            Assert.That(colony.Defenders(), Does.Contain(robot));
            Assert.That(colony.FighterFor(robot, 0, 0).Damage, Is.GreaterThan(onAuto));

            colony.GiveOrder(robot.Id, StandingOrder.Maintenance);
            Assert.That(colony.Defenders(), Does.Not.Contain(robot), "it has a job of its own now");
        }

        [Test]
        public void WithAGun_ItReachesMuchFurther()
        {
            MarsColony colony = Landed();
            CrewMember robot = colony.Humanoids.Single();
            Fighter unarmed = colony.FighterFor(robot, 0, 0);
            Assert.That(colony.BuyKit(robot.Id), Is.Null);
            Fighter armed = colony.FighterFor(robot, 0, 0);
            Assert.That(armed.Range, Is.GreaterThan(unarmed.Range));
            Assert.That(armed.Damage, Is.GreaterThan(unarmed.Damage));
            Assert.That(armed.MaxHp, Is.GreaterThan(unarmed.MaxHp));
        }

        [Test]
        public void ItCanDoQuietWork_LikeAnybodyInSecurity()
        {
            MarsColony colony = Landed();
            colony.StartConflict(new SeededRandom(1));
            colony.MeetEverybody();
            CrewMember robot = colony.Humanoids.Single();
            string[] alone = { robot.Id };
            Assert.That(colony.SendMission("vostok", MissionKind.Scout, alone), Does.Contain("only security"));
            colony.GiveOrder(robot.Id, StandingOrder.Guard);
            Assert.That(colony.SendMission("vostok", MissionKind.Scout, alone), Is.Null);
        }

        [Test]
        public void AnOldSave_GetsAHumanoidForEachGuardRobot()
        {
            MarsColony colony = Landed();
            colony.AddModule(new ModuleInstance("bay", ModuleCatalog.RobotBayT2));
            ColonySnapshot old = ColonySerializer.Capture(colony, new SeededRandom(1));
            old.HasHumanoids = false;
            old.Crew.RemoveAll(entry => entry.IsHumanoid);

            MarsColony loaded = ColonySerializer.Restore(old, out _);

            Assert.That(loaded.Humanoids.Count(), Is.EqualTo(2));
            Assert.That(loaded.Humanoids.All(robot => robot.Weapon > 0), "the old ones carried guns");
        }

        [Test]
        public void ASaveWithoutARobot_GetsOne_AndOnlyOnce()
        {
            ColonySnapshot old = ColonySerializer.Capture(Landed(), new SeededRandom(1));
            old.GotFirstRobot = false;
            old.Crew.RemoveAll(entry => entry.IsHumanoid);

            MarsColony loaded = ColonySerializer.Restore(old, out _);
            Assert.That(loaded.Humanoids.Count(), Is.EqualTo(1));
            Assert.That(SaveAndLoad(loaded).Humanoids.Count(), Is.EqualTo(1));
        }

        [Test]
        public void ARushedBuild_TakesTwoSols_AndCostsExtra()
        {
            MarsColony colony = Landed();
            ConstructionProject bay = colony.QueueBuild(ModuleCatalog.RobotBayT1, "bay");
            Fill(colony);
            double price = MarsColony.RushCost(bay);
            double before = colony.Resources.AmountOf(ResourceKind.Materials);

            Assert.That(colony.Rush("bay"), Is.Null);
            Assert.That(colony.Resources.AmountOf(ResourceKind.Materials), Is.EqualTo(before - price));
            Assert.That(colony.Rush("bay"), Is.Not.Null, "once is enough");

            colony = SaveAndLoad(colony);
            colony.Tick();
            colony.Tick();
            Assert.That(colony.ModuleById("bay"), Is.Not.Null);
        }

        [Test]
        public void NeighboursFindYou_OneAtATime_TheFriendlyOneFirst()
        {
            MarsColony colony = Landed();
            colony.StartConflict(new SeededRandom(3));
            Assert.That(colony.Rivals, Is.Empty);
            Assert.That(colony.MarsIsSettled, Is.False, "having met nobody is not the same as peace");

            List<string> order = new List<string>();
            for (int sol = 0; sol < 45; sol++)
            {
                Fill(colony);
                colony.Resources.Consume(ResourceKind.Materials, 100);
                if (sol == 15) colony = SaveAndLoad(colony);
                colony.Tick();
                order.AddRange(colony.Rivals.Select(rival => rival.Id).Except(order));
            }
            Assert.That(order, Is.EqualTo(new[] { "aurora", "tianlong", "vostok" }));
        }

        [Test]
        public void WithAJetpack_ARobotNeedsNoVehicle_AndIsBackSooner()
        {
            MarsColony colony = new MarsColony(
                new SeededRandom(4), MapGenerator.Generate(new SeededRandom(6), LandingSites.UtopiaPlanitia));
            for (int i = 0; i < 4; i++) colony.AddModule(new ModuleInstance("m" + i, ModuleCatalog.StorageDepotT1));
            colony.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            colony.AddModule(new ModuleInstance("tank", ModuleCatalog.FuelPlantT1));
            CrewMember robot = colony.AddHumanoid("h1");
            colony.AddCrew(new CrewMember("c1", "Ana", 4));
            colony.Resources.Add(ResourceKind.Materials, 9000);
            colony.Resources.Add(ResourceKind.Fuel, 9000);
            MapSite far = new MapSite("far", "Far", 3, MapSiteKind.OreDeposit, .5, 0, 1);
            colony.Map.Add(far);
            far.Detect();
            colony.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Rover);
            Assert.That(colony.BuyJetpack("c1"), Is.Not.Null, "people do not fly");
            colony.Testing = true;
            Assert.That(colony.BuyJetpack("h1"), Is.Null);
            colony.Testing = false;
            Assert.That(robot.HasJetpack, Is.True);
            Assert.That(colony.GoesByJet(far, new[] { "h1" }), Is.True);
            Assert.That(colony.GoesByJet(far, new[] { "h1", "c1" }), Is.False, "somebody has to walk");
            colony.VehicleReadySol = colony.Sol + 9;
            Assert.That(colony.SendExpedition("far", new[] { "c1" }), Is.False, "the rover is in the garage");
            Assert.That(robot.CanEva, Is.True, "eva");
            Assert.That(colony.Resources.AmountOf(ResourceKind.Fuel), Is.GreaterThan(5), "fuel");
            Assert.That(far.IsAvailable, Is.True, "available");
            Assert.That(colony.SendExpedition("far", new[] { "h1" }), Is.True);
            Assert.That(colony.InVehicle(TripWay.Rover), Is.Null);
        }
    }
}
