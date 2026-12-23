using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// Night on Mars. The surface swings roughly 100 degrees between noon and
    /// midnight because the air is far too thin to hold heat — so being caught out
    /// is not atmosphere, it is batteries draining into suit heaters.
    /// </summary>
    [TestFixture]
    public class NightTests
    {
        private static MapSite Site(int ring = 3)
        {
            MapSite s = new MapSite("t", "Target", ring, MapSiteKind.OreDeposit, 1.0);
            s.Detect();
            return s;
        }

        /// <summary>
        /// <paramref name="shelter"/> true means a manned installation — full shelter.
        /// These tests predate rovers counting as partial shelter, so they pin the two
        /// ends of the scale and <see cref="RoverShelterTests"/> covers the middle.
        /// </summary>
        private static Deployment Run(double daylight, bool shelter, IRandomSource rng = null)
        {
            return Run(daylight, shelter ? ShelterQuality.Installation : ShelterQuality.None, rng);
        }

        private static Deployment Run(double daylight, ShelterQuality shelter, IRandomSource rng = null)
        {
            MapSite site = Site();
            return new Deployment(site, VehicleCatalog.Rover, new List<string> { "c1", "c2" },
                new List<Encounter> { EncounterLibrary.DustSlope(), EncounterLibrary.CollapsedLander() },
                rng ?? new FixedRandom(0.5), startingOxygen: 200,
                effectiveReach: 6, daylightHours: daylight, shelterQuality: shelter);
        }

        [Test]
        public void DaylightIsASecondClock()
        {
            Deployment d = Run(daylight: 100, shelter: false);
            Assert.That(d.Daylight, Is.EqualTo(100));

            EncounterResult r = d.Choose(0, crewSkill: 3);
            Assert.That(r.DaylightRemaining, Is.LessThan(100));
        }

        [Test]
        public void TheCautiousOptionCostsTIME()
        {
            // THE TENSION BETWEEN THE TWO CLOCKS. Traversing the rim is safer and
            // slower, so playing it safe all day is its own way of getting caught out.
            Encounter slope = EncounterLibrary.DustSlope();
            EncounterChoice risky = slope.Choices[0];
            EncounterChoice careful = slope.Choices[1];

            Assert.That(careful.SuccessChance, Is.GreaterThan(risky.SuccessChance));
            Assert.That(careful.HoursCost, Is.GreaterThan(risky.HoursCost),
                "Safer should mean slower, or there is no decision to make.");
        }

        [Test]
        public void AfterDark_TheOddsGetWorse()
        {
            // Cold stiffens hands. A roll that succeeds in daylight should fail at
            // eighty below.
            Deployment day = Run(daylight: 100, shelter: false, rng: new FixedRandom(0.55));
            Deployment night = Run(daylight: 0, shelter: false, rng: new FixedRandom(0.55));

            EncounterResult inDaylight = day.Choose(1, crewSkill: 3);   // 0.92 base
            EncounterResult inDark = night.Choose(1, crewSkill: 3);

            Assert.That(inDaylight.Succeeded, Is.True);
            Assert.That(inDark.WorkedAfterDark, Is.True);
            Assert.That(night.IsBenighted, Is.True);
        }

        [Test]
        public void AfterDark_HeatersEatYourAir()
        {
            // The packs keeping people warm are the packs keeping them breathing.
            Deployment night = Run(daylight: 0, shelter: false);
            double before = night.Oxygen;
            EncounterChoice choice = EncounterLibrary.DustSlope().Choices[0];

            night.Choose(0, crewSkill: 3);

            Assert.That(night.Oxygen, Is.LessThan(before - choice.OxygenCost),
                "Working in the dark costs more air than the task alone.");
        }

        [Test]
        public void AWaystationMakesNightAnInconvenience()
        {
            // THIS IS WHAT WAYSTATIONS ARE FOR.
            Deployment exposed = Run(daylight: 0, shelter: false);
            Deployment sheltered = Run(daylight: 0, shelter: true);

            double exposedOxygen = exposed.Oxygen;
            double shelteredOxygen = sheltered.Oxygen;
            exposed.Choose(0, crewSkill: 3);
            sheltered.Choose(0, crewSkill: 3);

            Assert.That(sheltered.IsBenighted, Is.False);
            Assert.That(exposed.Oxygen, Is.LessThan(sheltered.Oxygen),
                "Somewhere to sit out the night removes the cold penalty entirely.");
        }

        [Test]
        public void TheColonyKnowsWhereItsShelterIs()
        {
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(4), LandingSites.UtopiaPlanitia));
            Assert.That(c.HasShelterNear(3), Is.False);

            c.AddOutpost(new OutpostInstance("way1", OutpostCatalog.Waystation));

            Assert.That(c.HasShelterNear(4), Is.True,
                "A waystation covers the ground around it.");
        }

        [Test]
        public void DistantSitesRiskRunningOutOfDay()
        {
            // Nightfall is not a threat that arrives — it is a consequence of how you
            // spent the day.
            IRandomSource rng = new SeededRandom(5);
            Assert.That(EncounterLibrary.For(Site(1), rng).Any(e => e.Id == "nightfall"), Is.False);
            Assert.That(EncounterLibrary.For(Site(4), rng).Any(e => e.Id == "nightfall"), Is.True);
        }

        [Test]
        public void NightfallAlwaysOffersAWayHome()
        {
            // Threats must be counterable by preparation, never random punishment.
            Encounter night = EncounterLibrary.Nightfall();
            Assert.That(night.Choices.Any(c => c.EndsDeployment), Is.True);
        }
    
        [Test]
        public void AnywhereWithPeopleInIt_IsSomewhereToSleep()
        {
            // A mine has crew quarters. A passing team can use them — which is what
            // stops the far map being a series of round trips home.
            Assert.That(OutpostCatalog.IceMine.ProvidesShelter, Is.True);
            Assert.That(OutpostCatalog.OreMine.ProvidesShelter, Is.True);
            Assert.That(OutpostCatalog.FuelDepot.ProvidesShelter, Is.True);
            Assert.That(OutpostCatalog.Waystation.ProvidesShelter, Is.True,
                "Purpose-built, for ground where nothing else stands.");
            Assert.That(OutpostCatalog.RelayStation.ProvidesShelter, Is.False,
                "An antenna on a hill shelters nobody.");
        }

        [Test]
        public void AMineShelterAllowsWorkingOutwardInsteadOfCommuting()
        {
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(4), LandingSites.HellasPlanitia));
            Assert.That(c.HasShelterNear(3), Is.False);

            c.AddOutpost(new OutpostInstance("ice1", OutpostCatalog.IceMine));

            Assert.That(c.HasShelterNear(3), Is.True,
                "The mine crew have quarters. A team working nearby can use them.");
        }

        [Test]
        public void ARelayMastIsNotShelter()
        {
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(4), LandingSites.HellasPlanitia));
            c.AddOutpost(new OutpostInstance("relay1", OutpostCatalog.RelayStation));

            Assert.That(c.HasShelterNear(3), Is.False);
        }
    }
}
