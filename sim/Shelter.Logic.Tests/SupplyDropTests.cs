using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// Earth's cheap, frequent help — which lands ON THE MAP and has to be fetched.
    /// </summary>
    [TestFixture]
    public class SupplyDropTests
    {
        private static MarsColony Colony()
        {
            MarsColony c = new MarsColony(new SeededRandom(7),
                MapGenerator.Generate(new SeededRandom(7)));
            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            // NOTHING COMES WHILE YOU ARE DARK. The blackout objectives — power,
            // water loop, something growing, and a dish — have to be met before Earth
            // knows to send anything at all.
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("comms", ModuleCatalog.CommsArrayT1));
            c.AddCrew(new CrewMember("c0", "Okonkwo", 3));
            c.AddCrew(new CrewMember("c1", "Vasquez", 3));
            c.AssignCrewToModule("c0", "gh1");
            SurveyATransmissionSite(c);
            c.Resources.Add(ResourceKind.LifeSupport, 2000);
            c.Resources.Add(ResourceKind.Food, 200);
            return c;
        }

        private static MapSite RunToFirstDrop(MarsColony c)
        {
            for (int i = 0; i < SupplyDrops.IntervalSols + 2; i++)
            {
                TickReport r = c.Tick();
                if (r.SupplyDropLanded != null)
                    return c.Map.Sites.First(s => s.Name == r.SupplyDropLanded);
            }
            return null;
        }

        [Test]
        public void PodsComeDownOnTheMap_NotAtYourDoor()
        {
            // Mars landing ellipses are tens of kilometres wide. "Near the base" means
            // somewhere out there.
            MarsColony c = Colony();
            MapSite pod = RunToFirstDrop(c);

            Assert.That(pod, Is.Not.Null);
            Assert.That(pod.Kind, Is.EqualTo(MapSiteKind.SupplyDrop));
            Assert.That(pod.Ring, Is.GreaterThanOrEqualTo(1));
            Assert.That(pod.DistanceFromColony, Is.GreaterThan(0.0));
        }

        [Test]
        public void EarthTellsYouWhereTheyAimed_ButYouStillHaveToGo()
        {
            MarsColony c = Colony();
            MapSite pod = RunToFirstDrop(c);

            Assert.That(pod.State, Is.EqualTo(MapSiteState.Detected),
                "Mission control gives you the coordinates...");
            Assert.That(c.CollectSupplyDrop(pod.Id), Is.False,
                "...but nothing arrives until somebody drives out and gets it.");
        }

        [Test]
        public void CollectingAPod_DeliversSuppliesAndSpendsTheSite()
        {
            MarsColony c = Colony();
            MapSite pod = RunToFirstDrop(c);
            pod.Survey();                                   // a deployment reached it

            double materials = c.Resources.AmountOf(ResourceKind.Materials);
            double food = c.Resources.AmountOf(ResourceKind.Food);

            Assert.That(c.CollectSupplyDrop(pod.Id), Is.True);
            Assert.That(c.Resources.AmountOf(ResourceKind.Materials), Is.GreaterThan(materials));
            Assert.That(c.Resources.AmountOf(ResourceKind.Food), Is.GreaterThan(food));
            Assert.That(pod.State, Is.EqualTo(MapSiteState.Exploited));
            Assert.That(c.CollectSupplyDrop(pod.Id), Is.False, "A pod pays out once.");
        }

        [Test]
        public void TheRivalCanTakeAPodYouLeftSitting()
        {
            // Which makes the claim race personal — it is not a site you lost, it is
            // YOUR supplies sitting in someone else's cargo bay.
            MarsColony c = Colony();
            MapSite pod = RunToFirstDrop(c);
            pod.Survey();

            pod.RivalClaim();

            Assert.That(c.CollectSupplyDrop(pod.Id), Is.False);
            Assert.That(pod.State, Is.EqualTo(MapSiteState.RivalClaimed));
        }

        [Test]
        public void DropsKeepComing_TheyAreTheFrequentTier()
        {
            MarsColony c = Colony();
            int landed = 0;
            for (int i = 0; i < SupplyDrops.IntervalSols * 3 + 3; i++)
                if (c.Tick().SupplyDropLanded != null) landed++;

            Assert.That(landed, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void PodsLandWithinReachableRings()
        {
            // Earth aims for somewhere you can actually drive to.
            MarsColony c = Colony();
            for (int i = 0; i < SupplyDrops.IntervalSols * 4; i++) c.Tick();

            foreach (MapSite pod in c.Map.Sites.Where(s => s.IsSupplyDrop))
                Assert.That(pod.Ring, Is.LessThanOrEqualTo(SupplyDrops.MaxLandingRing));
        }
    
        /// <summary>
        /// Walks out to a ridge and surveys it. The antenna cannot go next to the hab,
        /// so contact is impossible until somebody has found high ground.
        /// </summary>
        private static void SurveyATransmissionSite(MarsColony colony)
        {
            foreach (MapSite s in colony.Map.Sites)
                if (s.Kind == MapSiteKind.HighGround) { s.Survey(); return; }
        }
    }
}
