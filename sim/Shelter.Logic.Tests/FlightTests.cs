using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Map;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// The suborbital hopper. Real technology — Zubrin's Mars Direct specifies a
    /// ballistic vehicle burning methane made on site, which is why the ice chain
    /// ends in range.
    /// </summary>
    [TestFixture]
    public class FlightTests
    {
        private static MapSite Cliff(int ring = 1)
        {
            MapSite s = new MapSite("cliff", "Chasma Floor", ring, MapSiteKind.RareMetals, 2.0,
                0, 0, null, TerrainKind.Canyon, requiresFlight: true);
            s.Detect();
            return s;
        }

        [Test]
        public void OnlyTheHopperCanFly()
        {
            Assert.That(VehicleCatalog.Lander.CanFly, Is.True);
            Assert.That(VehicleCatalog.Rover.CanFly, Is.False);
            Assert.That(VehicleCatalog.Eva.CanFly, Is.False);
        }

        [Test]
        public void SomePlacesAreUnreachableByWheel_HoweverClose()
        {
            // Range gates how FAR. This gates WHERE. A canyon floor one ring out is
            // still a canyon floor.
            MapSite near = Cliff(ring: 1);

            Assert.That(VehicleCatalog.Rover.CanReach(near.Ring), Is.True, "It is well within range...");
            Assert.That(VehicleCatalog.Rover.CanReachSite(near.Ring, near.RequiresFlight), Is.False,
                "...and still unreachable, because you cannot drive down a cliff.");
            Assert.That(VehicleCatalog.Lander.CanReachSite(near.Ring, near.RequiresFlight), Is.True);
        }

        [Test]
        public void ARoverDeployment_ToAFlightOnlySite_IsRefused()
        {
            MapSite cliff = Cliff();
            ArgumentException ex = Assert.Throws<ArgumentException>(() =>
                new Deployment(cliff, VehicleCatalog.Rover, new List<string> { "c1" },
                    EncounterLibrary.For(cliff, new SeededRandom(1)), new SeededRandom(1)));
            Assert.That(ex.Message, Does.Contain("air"));
        }

        [Test]
        public void FlyingSomewhere_MeansLandingThere()
        {
            // The descent IS the drama — the closest this design gets to piloting,
            // without a real-time 3D terrain renderer.
            MapSite cliff = Cliff();
            List<Encounter> run = EncounterLibrary.For(cliff, new SeededRandom(1));

            Assert.That(run.First().Id, Is.EqualTo("descent"),
                "Getting down is the first problem, not an afterthought.");
            Assert.That(run.First().Choices.Any(c => c.EndsDeployment), Is.True,
                "There is always an abort — threats must be counterable by preparation.");
        }

        [Test]
        public void GroundSitesDoNotGetADescent()
        {
            MapSite plain = new MapSite("p", "Ferric Outcrop", 1, MapSiteKind.OreDeposit, 1.0,
                0, 0, null, TerrainKind.Plain);
            plain.Detect();

            Assert.That(EncounterLibrary.For(plain, new SeededRandom(1)).Any(e => e.Id == "descent"),
                Is.False);
        }

        [Test]
        public void TheMapHoldsPlacesYouCannotYetReach()
        {
            // Visible, wanted, and out of reach — which is what makes the hopper
            // feel earned rather than incremental.
            ColonyMap map = MapGenerator.Generate(new SeededRandom(11));
            int flightOnly = map.Sites.Count(s => s.RequiresFlight);
            Assert.That(flightOnly, Is.GreaterThan(0));

            int roverReach = map.ReachableBy(VehicleCatalog.Rover).Count();
            int hopperReach = map.ReachableBy(VehicleCatalog.Lander).Count();
            Assert.That(hopperReach, Is.GreaterThan(roverReach));
        }

        [Test]
        public void FlightOnlySites_AreCanyonsAndCraters()
        {
            for (int seed = 1; seed <= 8; seed++)
                foreach (MapSite s in MapGenerator.Generate(new SeededRandom(seed)).Sites)
                    if (s.RequiresFlight)
                        Assert.That(s.Terrain, Is.EqualTo(TerrainKind.Canyon)
                            .Or.EqualTo(TerrainKind.CraterField),
                            "Flight-only should mean the terrain genuinely blocks a wheel.");
        }

        [Test]
        public void AVehicleUpgradeCostsMaterialsAndNeedsABay()
        {
            // Upgrades used to be free, instant and ungated — a single unchecked setter.
            // That made the entire transport progression a non-decision AND made Valles
            // Marineris's stated trade ("the good ground needs flying to") a lie: the
            // hopper cost nothing, so there was nothing to trade.
            MarsColony c = Colony();
            c.Resources.Add(ResourceKind.Materials, 400);
            Assert.That(c.Resources.AmountOf(ResourceKind.Materials),
                Is.GreaterThanOrEqualTo(VehicleCatalog.Lander.UpgradeCostMaterials),
                "precondition: the materials actually fit in storage");

            Assert.That(c.TryUpgradeVehicle(VehicleTier.Lander, out string why), Is.False);
            Assert.That(why, Is.EqualTo("needs an operational vehicle bay"));

            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            double before = c.Resources.AmountOf(ResourceKind.Materials);

            Assert.That(c.TryUpgradeVehicle(VehicleTier.Lander, out why), Is.True, why);
            Assert.That(c.Vehicle.CanFly, Is.True);
            Assert.That(c.Resources.AmountOf(ResourceKind.Materials),
                Is.EqualTo(before - VehicleCatalog.Lander.UpgradeCostMaterials).Within(1e-9));
        }

        [Test]
        public void ABrokenBayStillCountsAsNoBay()
        {
            MarsColony c = Colony();
            c.Resources.Add(ResourceKind.Materials, 400);
            ModuleInstance bay = new ModuleInstance("bay", ModuleCatalog.VehicleBayT1);
            c.AddModule(bay);
            bay.Fail();

            Assert.That(c.HasOperationalVehicleBay, Is.False);
            Assert.That(c.TryUpgradeVehicle(VehicleTier.Lander, out string why), Is.False);
            Assert.That(why, Is.EqualTo("needs an operational vehicle bay"));
        }

        [Test]
        public void YouCannotBuyAVehicleYouCannotAffordOrAlreadyHave()
        {
            MarsColony c = Colony();
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));

            Assert.That(c.TryUpgradeVehicle(VehicleTier.Lander, out string why), Is.False);
            Assert.That(why, Does.Contain("materials"));

            c.Resources.Add(ResourceKind.Materials, 400);
            Assert.That(c.TryUpgradeVehicle(VehicleTier.Lander, out why), Is.True, why);
            // And not twice.
            Assert.That(c.TryUpgradeVehicle(VehicleTier.Lander, out why), Is.False);
            Assert.That(why, Does.Contain("already have"));
        }

        /// <summary>A colony with power, air and people, but no vehicle bay.</summary>
        private static MarsColony Colony()
        {
            MarsColony c = new MarsColony(new SeededRandom(21),
                MapGenerator.Generate(new SeededRandom(21), LandingSites.VallesMarineris));
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            // Depots, because Resources.Add CLAMPS to capacity: without somewhere to put
            // them, "add 400 materials" silently stores far fewer and the upgrade is
            // refused for a reason that looks nothing like the cause.
            c.AddModule(new ModuleInstance("depot1", ModuleCatalog.StorageDepotT1));
            c.AddModule(new ModuleInstance("depot2", ModuleCatalog.StorageDepotT1));
            for (int i = 0; i < 4; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.Resources.Add(ResourceKind.LifeSupport, 800);
            c.Resources.Add(ResourceKind.Food, 800);
            return c;
        }
    }
}
