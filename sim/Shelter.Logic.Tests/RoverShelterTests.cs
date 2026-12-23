using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// A pressurised rover is a heated box you can shut the door on, so it shelters —
    /// but only partly, ON PURPOSE. Full shelter from the first vehicle upgrade onward
    /// would retire the night clock, and the night clock is half of the press-your-luck
    /// loop. The scale is: nothing &lt; the cabin you came in &lt; a manned installation.
    /// </summary>
    [TestFixture]
    public class RoverShelterTests
    {
        private static Deployment Run(ShelterQuality shelter, VehicleDefinition vehicle = null)
        {
            MapSite site = new MapSite("t", "Target", 3, MapSiteKind.OreDeposit, 1.0);
            site.Detect();
            return new Deployment(site, vehicle ?? VehicleCatalog.Rover,
                new List<string> { "c1", "c2" },
                new List<Encounter> { EncounterLibrary.DustSlope(), EncounterLibrary.CollapsedLander() },
                new FixedRandom(0.5), startingOxygen: 200,
                effectiveReach: 6, daylightHours: 0.0, shelterQuality: shelter);
        }

        [Test]
        public void SuitsAreNotShelter_ARoverIs()
        {
            Assert.That(VehicleCatalog.Eva.Pressurised, Is.False,
                "The suit IS the thing failing to keep you warm.");
            Assert.That(VehicleCatalog.Rover.Pressurised, Is.True);
            Assert.That(VehicleCatalog.Lander.Pressurised, Is.True);
        }

        [Test]
        public void TheCabinCostsLessAirThanTheOpenGround()
        {
            Deployment exposed = Run(ShelterQuality.None);
            Deployment inCabin = Run(ShelterQuality.Vehicle);
            Deployment inStation = Run(ShelterQuality.Installation);

            double oxygenSpent(Deployment d)
            {
                double before = d.Oxygen;
                d.Choose(0, 3);
                return before - d.Oxygen;
            }

            double open = oxygenSpent(exposed);
            double cabin = oxygenSpent(inCabin);
            double station = oxygenSpent(inStation);

            Assert.That(cabin, Is.LessThan(open), "A heated cabin beats a cold plain.");
            Assert.That(cabin, Is.GreaterThan(station),
                "And loses to a real airlock — the heat comes out of the reserves that get you home.");
        }

        [Test]
        public void WorkingOutOfTheCabinStillCountsAsWorkingAfterDark()
        {
            // The night is BLUNTED, not cancelled. If the rover silenced this flag the
            // player would stop feeling the second clock at all.
            Deployment d = Run(ShelterQuality.Vehicle);
            EncounterResult r = d.Choose(0, 3);

            Assert.That(r.WorkedAfterDark, Is.True);
            Assert.That(d.IsBenighted, Is.False, "But they are not stranded in the open.");
        }

        [Test]
        public void AManneedInstallationIsTheOnlyThingThatRetiresTheNight()
        {
            Deployment d = Run(ShelterQuality.Installation);
            EncounterResult r = d.Choose(0, 3);

            Assert.That(r.WorkedAfterDark, Is.False,
                "Inside a real outpost, after dark is just indoors.");
        }

        [Test]
        public void ColdInjuryIsMuchLessLikelyInTheCabin_ButNotImpossible()
        {
            // 9% per action in the cabin against 30% in the open. Over a long night that
            // is still a real risk, which is the point.
            int Injuries(ShelterQuality shelter, double roll)
            {
                MapSite site = new MapSite("t", "Target", 3, MapSiteKind.OreDeposit, 1.0);
                site.Detect();
                Deployment d = new Deployment(site, VehicleCatalog.Rover,
                    new List<string> { "c1", "c2" },
                    new List<Encounter> { EncounterLibrary.DustSlope() },
                    new FixedRandom(roll), startingOxygen: 200,
                    effectiveReach: 6, daylightHours: 0.0, shelterQuality: shelter);
                d.Choose(0, 3);
                return d.Injured.Count;
            }

            // A roll of 0.2 clears the cabin's 9% gate but not the open ground's 30%.
            Assert.That(Injuries(ShelterQuality.Vehicle, 0.2), Is.EqualTo(0));
            Assert.That(Injuries(ShelterQuality.None, 0.2), Is.EqualTo(1));
            // A very unlucky roll gets through the cabin too.
            Assert.That(Injuries(ShelterQuality.Vehicle, 0.01), Is.EqualTo(1));
            Assert.That(Injuries(ShelterQuality.Installation, 0.01), Is.EqualTo(0));
        }

        [Test]
        public void TheColonyHandsTheRightShelterQualityToADeployment()
        {
            MarsColony c = new MarsColony(new SeededRandom(3),
                MapGenerator.Generate(new SeededRandom(3), LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            for (int i = 0; i < 4; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.Resources.Add(ResourceKind.LifeSupport, 800);
            c.Resources.Add(ResourceKind.Food, 800);
            c.Resources.Add(ResourceKind.Fuel, 400);
            c.Map.Sweep(maxRing: 3, count: 30);

            // On foot: no shelter of any kind.
            string near = c.Map.Candidates
                .Where(s => !s.RequiresFlight && s.Ring <= 1).OrderBy(s => s.Ring).First().Id;
            Deployment onFoot = c.LaunchDeployment(near, new List<string> { "c0" });
            Assert.That(onFoot, Is.Not.Null);
            Assert.That(onFoot.Shelter, Is.EqualTo(ShelterQuality.None));

            // In the rover: the cabin comes with you.
            c.SetVehicle(VehicleTier.Rover);
            Deployment driven = c.LaunchDeployment(near, new List<string> { "c1" });
            Assert.That(driven, Is.Not.Null);
            Assert.That(driven.Shelter, Is.EqualTo(ShelterQuality.Vehicle),
                "A pressurised rover travels with its own heat.");
        }
    }
}
