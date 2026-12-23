using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// The prologue: land, survive, get a signal home.
    ///
    /// A tutorial that never announces itself — you learn power, then the water loop,
    /// then food, then comms, because that is the only order that works.
    /// </summary>
    [TestFixture]
    public class MissionTests
    {
        /// <summary>What you actually land with: a shelter, some stores, and people.</summary>
        private static MarsColony JustLanded()
        {
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                Shelter.Logic.Map.MapGenerator.Generate(new SeededRandom(8)));
            c.AddModule(new ModuleInstance("shelter", ModuleCatalog.HabitatInflatable));
            for (int i = 0; i < 4; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.Resources.Add(ResourceKind.Materials, 300);
            c.Resources.Add(ResourceKind.LifeSupport, 500);
            c.Resources.Add(ResourceKind.Food, 500);
            return c;
        }

        [Test]
        public void YouLandInBlackout()
        {
            MarsColony c = JustLanded();
            Assert.That(c.Phase, Is.EqualTo(MissionPhase.Blackout));
            Assert.That(c.IsCutOff, Is.True);
        }

        [Test]
        public void CutOffMeansCUTOFF()
        {
            // Mechanically real, not narrative dressing. Whatever came down with you
            // is all there is.
            // Survivable but DARK — power, water and food, and no dish. Otherwise the
            // colony simply starves before the transit window and the test proves
            // nothing about the blackout.
            MarsColony c = JustLanded();
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("depot", ModuleCatalog.StorageDepotT1));
            c.AssignCrewToModule("c0", "gh");
            c.AssignCrewToModule("c1", "gh");
            // A technician, or dust silts the array to the efficiency floor over 220
            // sols, power browns out, the greenhouse stops and they starve in the dark.
            c.AssignCrew("c2", AssignmentKind.Maintenance);
            c.Resources.Add(ResourceKind.LifeSupport, 500);
            c.Resources.Add(ResourceKind.Food, 500);
            int crewBefore = c.LivingCrew.Count();
            double materialsBefore = c.Resources.AmountOf(ResourceKind.Materials);

            for (int i = 0; i < SupplyDrops.IntervalSols * 4 + 2; i++) c.Tick();

            Assert.That(c.LivingCrew.Count(), Is.EqualTo(crewBefore), "No ship comes.");
            Assert.That(c.Resources.AmountOf(ResourceKind.Materials),
                Is.LessThanOrEqualTo(materialsBefore), "And no pods either.");
            Assert.That(c.Map.Sites.Any(s => s.IsSupplyDrop), Is.False);
        }

        [Test]
        public void TheObjectivesAreOrderedByDEPENDENCY()
        {
            // Power first because nothing runs without it; then the water loop, which
            // is the clock you are racing; then food; then the dish, which needs the
            // other three standing before you can spare the power and the hands.
            MarsColony c = JustLanded();
            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("power"));

            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.Tick();
            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("water"));

            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("food"));

            c.AddModule(new ModuleInstance("gh", ModuleCatalog.GreenhouseT1));
            c.AssignCrewToModule("c0", "gh");
            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("site"),
                "The antenna needs high ground before it needs building.");

            SurveyRidge(c);
            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("comms"));
        }

        /// <summary>Walks out to a ridge and surveys it — the last prologue errand.</summary>
        private static void SurveyRidge(MarsColony c)
        {
            foreach (Shelter.Logic.Map.MapSite s in c.Map.Sites)
                if (s.Kind == Shelter.Logic.Map.MapSiteKind.HighGround) { s.Survey(); return; }
        }

        [Test]
        public void AnUnstaffedGreenhouse_DoesNotCountAsFood()
        {
            // "Get something growing" means growing, not built. Somebody has to be
            // in the bay.
            MarsColony c = JustLanded();
            // Autopilot off: it would staff the greenhouse on the first tick, which is
            // exactly what it is for. This test is about the OBJECTIVE's predicate.
            c.AutopilotEnabled = false;
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh", ModuleCatalog.GreenhouseT1));
            c.Tick();

            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("food"));
            c.AssignCrewToModule("c0", "gh");
            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("site"));
        }

        [Test]
        public void ObjectivesArePredicates_NotFlags()
        {
            // The game never remembers that you did something; it looks at whether the
            // lights are on. A generator that fails UN-completes the power objective,
            // which is correct — it was never "build a generator", it was "have power".
            MarsColony c = JustLanded();
            ModuleInstance gen = new ModuleInstance("gen", ModuleCatalog.GeneratorT1);
            c.AddModule(gen);
            c.Tick();
            Assert.That(MissionControl.NextObjective(c).Id, Is.Not.EqualTo("power"));

            gen.Fail();
            Assert.That(MissionControl.NextObjective(c).Id, Is.EqualTo("power"),
                "The lights went out. That is the objective again.");
        }

        [Test]
        public void ContactChangesEverythingAtOnce()
        {
            MarsColony c = JustLanded();
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh", ModuleCatalog.GreenhouseT1));
            c.AssignCrewToModule("c0", "gh");
            c.Tick();
            Assert.That(c.IsCutOff, Is.True);

            SurveyRidge(c);
            c.AddModule(new ModuleInstance("comms", ModuleCatalog.CommsArrayT1));
            TickReport r = c.Tick();

            Assert.That(r.ContactEstablished, Is.True, "The single biggest beat in the opening.");
            Assert.That(c.Phase, Is.EqualTo(MissionPhase.Established));
        }

        [Test]
        public void ProgressIsVisible_SoThereIsAlwaysANextGoal()
        {
            MarsColony c = JustLanded();
            Assert.That(MissionControl.BlackoutProgress(c), Is.EqualTo(0.0));

            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.Tick();
            Assert.That(MissionControl.BlackoutProgress(c), Is.EqualTo(0.2));
            Assert.That(MissionControl.NextObjective(c).Title, Is.Not.Empty);
            Assert.That(MissionControl.NextObjective(c).Detail, Is.Not.Empty);
        }

        [Test]
        public void TheShelterYouLandWith_IsWorseThanWhatYouBuild()
        {
            // Canvas over a frame. It houses fewer people, tears more often, and
            // shields almost nothing — the first thing worth replacing.
            Assert.That(ModuleCatalog.HabitatInflatable.CrewCapacity,
                Is.LessThan(ModuleCatalog.HabitatT1.CrewCapacity));
            Assert.That(ModuleCatalog.HabitatInflatable.MeanSolsBetweenFailures,
                Is.LessThan(ModuleCatalog.HabitatT1.MeanSolsBetweenFailures));
            Assert.That(ModuleCatalog.HabitatInflatable.Tier,
                Is.LessThan(ModuleCatalog.HabitatT1.Tier), "So it can be upgraded in place.");
        }

        [Test]
        public void TheShelterCanBeUpgradedIntoAPermanentStructure()
        {
            MarsColony c = JustLanded();
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            c.AddModule(new ModuleInstance("lsX", ModuleCatalog.LifeSupportT1));
            // AFTER the workshop, or there is nowhere to put them: JustLanded adds
            // materials while the only structure is a shelter with no materials
            // capacity, so Add() clamps the lot to zero.
            c.Resources.Add(ResourceKind.Materials, 300);
            c.AssignCrewToModule("c1", "shop");
            c.AssignCrewToModule("c2", "shop");

            Assert.That(c.QueueUpgrade("shelter", ModuleCatalog.HabitatT1), Is.Not.Null);
            for (int i = 0; i < 40; i++) c.Tick();

            Assert.That(c.ModuleById("shelter").Definition.DisplayName, Is.EqualTo("Habitat Ring"));
        }
    }
}
