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
    /// What you landed with, and what Earth landed before you.
    ///
    /// Cargo pre-deployment is how Mars missions are actually planned — consumables
    /// go on an earlier transfer window so they are already on the ground when
    /// people arrive.
    /// </summary>
    [TestFixture]
    public class CacheAndBufferTests
    {
        private static MarsColony JustLanded()
        {
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(8), LandingSites.UtopiaPlanitia));
            c.AddModule(new ModuleInstance("shelter", ModuleCatalog.HabitatInflatable));
            c.AddModule(new ModuleInstance("depot", ModuleCatalog.StorageDepotT1));
            for (int i = 0; i < 4; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.Resources.Add(ResourceKind.Food, 90);
            return c;
        }

        [Test]
        public void EarthLandedCargoBeforeYouArrived()
        {
            MarsColony c = JustLanded();
            var caches = c.Map.Sites.Where(s => s.Kind == MapSiteKind.PreDeployedCache).ToList();

            Assert.That(caches, Is.Not.Empty);
            Assert.That(caches.All(s => s.Ring <= 2), Is.True,
                "Pre-deployed cargo should be within reach of the landing site.");
        }

        [Test]
        public void MissionControlGaveYouTheCoordinates()
        {
            // Already DETECTED — you know where they aimed. You still have to go.
            MarsColony c = JustLanded();
            foreach (MapSite cache in c.Map.Sites.Where(s => s.Kind == MapSiteKind.PreDeployedCache))
                Assert.That(cache.State, Is.EqualTo(MapSiteState.Detected));
        }

        [Test]
        public void CachesAreReachableWhileStillCutOff()
        {
            // The prologue needs a reason to go outside that is not "explore" — and
            // during a blackout, walking to the cargo IS the plan.
            MarsColony c = JustLanded();
            Assert.That(c.IsCutOff, Is.True);

            MapSite cache = c.Map.Sites.First(s => s.Kind == MapSiteKind.PreDeployedCache);
            Assert.That(cache.Ring, Is.LessThanOrEqualTo(VehicleCatalogRange()),
                "You can walk to at least one of them with what you landed with.");
        }

        private static int VehicleCatalogRange()
        {
            return Shelter.Logic.Vehicles.VehicleCatalog.Eva.MaxRange + 1;
        }

        [Test]
        public void OpeningACacheDeliversSupplies()
        {
            MarsColony c = JustLanded();
            MapSite cache = c.Map.Sites.First(s => s.Kind == MapSiteKind.PreDeployedCache);
            cache.Survey();

            double foodBefore = c.Resources.AmountOf(ResourceKind.Food);
            Assert.That(c.OpenCargoCache(cache.Id), Is.True);

            Assert.That(c.Resources.AmountOf(ResourceKind.Food), Is.GreaterThan(foodBefore));
            Assert.That(cache.State, Is.EqualTo(MapSiteState.Exploited));
            Assert.That(c.OpenCargoCache(cache.Id), Is.False, "A lander is opened once.");
        }

        [Test]
        public void NotEverythingCameDownWell()
        {
            // Yield doubles as CONDITION. A cache that took a hard landing is still
            // worth walking to; it is just worth less.
            var conditions = MapGenerator.Generate(new SeededRandom(12), LandingSites.UtopiaPlanitia)
                .Sites.Where(s => s.Kind == MapSiteKind.PreDeployedCache)
                .Select(s => s.Yield).ToList();

            Assert.That(conditions, Is.Not.Empty);
            Assert.That(conditions.Any(y => y < 1.0), Is.True,
                "Landing is hard. Some of it should be damaged.");
        }

        [Test]
        public void YouMustReachIt_KnowingWhereItIsIsNotEnough()
        {
            MarsColony c = JustLanded();
            MapSite cache = c.Map.Sites.First(s => s.Kind == MapSiteKind.PreDeployedCache);

            Assert.That(cache.State, Is.EqualTo(MapSiteState.Detected));
            Assert.That(c.OpenCargoCache(cache.Id), Is.False,
                "Nothing arrives until somebody drives out and opens it.");
        }

        [Test]
        public void RationsAreARunwayYouCanSeeDraining()
        {
            // "Rations: 34 sols" is a countdown you can act on. A food bar is decoration.
            // Keep them alive, or the runway gets LONGER as people die and the test
            // measures the wrong thing entirely.
            MarsColony c = JustLanded();
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AssignCrew("c3", AssignmentKind.Maintenance);
            c.Resources.Add(ResourceKind.LifeSupport, 400);

            int runway = c.SolsOfFoodRemaining;
            Assert.That(runway, Is.GreaterThan(0));
            Assert.That(runway, Is.LessThan(int.MaxValue),
                "With nothing growing, the buffer is finite and the player should see it.");

            for (int i = 0; i < 10; i++) c.Tick();
            Assert.That(c.LivingCrew.Count(), Is.EqualTo(4), "Nobody died — this is about food.");
            Assert.That(c.SolsOfFoodRemaining, Is.LessThan(runway), "And it should visibly shrink.");
        }

        [Test]
        public void OnceSomethingIsGrowing_TheCountdownStops()
        {
            MarsColony c = JustLanded();
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("gh", ModuleCatalog.GreenhouseT1));
            c.AssignCrewToModule("c0", "gh");
            c.AssignCrewToModule("c1", "gh");

            Assert.That(c.SolsOfFoodRemaining, Is.EqualTo(int.MaxValue),
                "Production covers the mouths — there is no longer a clock.");
        }

        [Test]
        public void WaterHasARunwayToo()
        {
            MarsColony c = JustLanded();
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.Resources.Add(ResourceKind.LifeSupport, 400);

            int runway = c.SolsOfWaterRemaining;
            Assert.That(runway, Is.GreaterThan(0));
            Assert.That(runway, Is.LessThan(int.MaxValue),
                "The loop leaks. That is the clock the prologue is racing.");
        }
    }
}
