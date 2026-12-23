using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class DeploymentTests
    {
        private static MapSite Site(int ring = 1, MapSiteKind kind = MapSiteKind.OreDeposit)
        {
            MapSite s = new MapSite("t1", "Target", ring, kind, 1.0);
            s.Detect();
            return s;
        }

        private static Deployment New(IRandomSource rng, MapSite site = null,
            VehicleDefinition vehicle = null, double oxygen = 100.0)
        {
            site = site ?? Site();
            vehicle = vehicle ?? VehicleCatalog.Rover;
            return new Deployment(site, vehicle, new List<string> { "c1", "c2" },
                EncounterLibrary.For(site, rng), rng, oxygen);
        }

        [Test]
        public void ADeploymentIsDecisions_NotATimer()
        {
            // The point of the whole design: it resolves in a minute of play.
            Deployment d = New(new FixedRandom(0.0));
            int decisions = 0;
            while (d.Current != null && decisions < 20)
            {
                d.Choose(0, crewSkill: 3);
                decisions++;
            }
            Assert.That(decisions, Is.GreaterThan(1));
            Assert.That(decisions, Is.LessThan(8), "A deployment must be minutes, never hours.");
            Assert.That(d.State, Is.Not.EqualTo(DeploymentState.InProgress));
        }

        [Test]
        public void EveryEncounterOffersARealChoice()
        {
            Deployment d = New(new SeededRandom(1));
            while (d.Current != null)
            {
                Assert.That(d.Current.Choices.Count, Is.GreaterThanOrEqualTo(2),
                    "One option is not a decision.");
                bool hasCheap = d.Current.Choices.Any(c => c.OxygenCost <= 14);
                bool hasRisky = d.Current.Choices.Any(c => c.SuccessChance < 0.75);
                Assert.That(hasCheap || hasRisky, Is.True,
                    "Each encounter needs a push/cautious tension.");
                d.Choose(d.Current.Choices.Count - 1, 3);
            }
        }

        [Test]
        public void RunningOutOfOxygen_LosesTheEntireHaul()
        {
            // Press-your-luck must have teeth, or the optimal play is always "push".
            Deployment d = New(new FixedRandom(0.0), oxygen: 20.0);
            while (d.Current != null && d.State == DeploymentState.InProgress)
                d.Choose(0, crewSkill: 5);   // always the expensive option

            Assert.That(d.State, Is.EqualTo(DeploymentState.Lost));
            Assert.That(d.Haul, Is.Empty, "Everything they were carrying is gone.");
        }

        [Test]
        public void TurningBack_BanksTheHaul()
        {
            Deployment d = New(new FixedRandom(0.0));
            d.Choose(0, crewSkill: 5);            // succeed at something first
            double carried = d.Haul.Values.Sum();
            d.Abort();

            Assert.That(d.State, Is.EqualTo(DeploymentState.Returned));
            Assert.That(d.Haul.Values.Sum(), Is.EqualTo(carried), "Walking away is always safe.");
        }

        [Test]
        public void SkillImprovesOdds_ButNeverGuarantees()
        {
            // A 0.94 roll should fail even a 5-skill team on a 0.55 base chance,
            // because the bonus is capped at 0.95 overall.
            MapSite site = Site();
            Deployment expert = new Deployment(site, VehicleCatalog.Rover, new List<string> { "c1" },
                new List<Encounter> { EncounterLibrary.CollapsedLander() }, new FixedRandom(0.94));
            EncounterResult r = expert.Choose(0, crewSkill: 5);

            Assert.That(r.Succeeded, Is.False, "Skill is an edge, not a bypass.");
        }

        [Test]
        public void FailureCostsDose_AndSometimesPeople()
        {
            Deployment d = new Deployment(Site(), VehicleCatalog.Rover, new List<string> { "c1", "c2" },
                new List<Encounter> { EncounterLibrary.CollapsedLander() }, new FixedRandom(0.99));
            EncounterResult r = d.Choose(0, crewSkill: 1);

            Assert.That(r.Succeeded, Is.False);
            Assert.That(r.DoseTaken, Is.GreaterThan(0.0));
            Assert.That(d.AccruedDose, Is.GreaterThan(0.0));
        }

        [Test]
        public void AVehicleCannotBeSentBeyondItsRange()
        {
            MapSite far = Site(ring: 6);
            Assert.Throws<ArgumentException>(() =>
                new Deployment(far, VehicleCatalog.Rover, new List<string> { "c1" },
                    new List<Encounter> { EncounterLibrary.DustSlope() }, new SeededRandom(1)),
                "Range is a hard gate — that is what makes vehicle tiers the pacing spine.");
        }

        [Test]
        public void CrewCapacity_IsEnforced()
        {
            Assert.Throws<ArgumentException>(() =>
                new Deployment(Site(), VehicleCatalog.Eva, new List<string> { "a", "b", "c", "d" },
                    new List<Encounter> { EncounterLibrary.DustSlope() }, new SeededRandom(1)));
        }

        [Test]
        public void ReachingTheTarget_SurveysIt()
        {
            // The trip is worth taking even when the haul is thin, because it converts
            // a Detected guess into a Surveyed fact you can build on.
            MapSite site = Site();
            Deployment d = New(new SeededRandom(3), site);
            d.Abort();

            Assert.That(d.SurveyTarget(), Is.True);
            Assert.That(site.State, Is.EqualTo(MapSiteState.Surveyed));
        }

        [Test]
        public void ALostDeployment_SurveysNothing()
        {
            MapSite site = Site();
            Deployment d = New(new FixedRandom(0.0), site, oxygen: 15.0);
            while (d.Current != null && d.State == DeploymentState.InProgress)
                d.Choose(0, crewSkill: 3);

            Assert.That(d.State, Is.EqualTo(DeploymentState.Lost));
            Assert.That(d.SurveyTarget(), Is.False, "You learn nothing from a trip nobody came back from.");
        }

        [Test]
        public void DistantSites_AreLongerRuns()
        {
            IRandomSource rng = new SeededRandom(5);
            int near = EncounterLibrary.For(Site(1), rng).Count;
            int far = EncounterLibrary.For(Site(5), rng).Count;
            Assert.That(far, Is.GreaterThan(near),
                "The far map should be a longer press-your-luck chain as well as a richer one.");
        }

        [Test]
        public void SolarFlareEncounter_AlwaysOffersAnOut()
        {
            // GAME-PLAN.md §3: threats must be counterable by preparation, never
            // random punishment. A flare must always have an abort.
            Encounter flare = EncounterLibrary.SolarWarning();
            Assert.That(flare.Choices.Any(c => c.EndsDeployment), Is.True);
            Assert.That(flare.Choices.Any(c => c.DoseOnFailure > 20), Is.True,
                "...but staying out there has to genuinely hurt.");
        }
    }
}
