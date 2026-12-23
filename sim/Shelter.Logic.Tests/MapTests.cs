using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Map;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class MapTests
    {
        private static ColonyMap NewMap(int seed = 1) { return MapGenerator.Generate(new SeededRandom(seed)); }

        [Test]
        public void EverythingStartsHidden()
        {
            ColonyMap map = NewMap();
            Assert.That(map.Sites, Is.Not.Empty);
            // Not FULLY dark any more: mission control gave you coordinates for the
            // cargo it landed years ago. Everything else starts hidden.
            // Known at the start: the cargo mission control landed for you, and the
            // ridges you can see on the horizon. Everything else is dark.
            Assert.That(map.Known.All(s => s.Kind == MapSiteKind.PreDeployedCache
                                           || s.Kind == MapSiteKind.HighGround), Is.True);
            Assert.That(map.Sites.Count(s => !s.IsKnown), Is.GreaterThan(map.Sites.Count / 2));
        }

        [Test]
        public void DiscoveryIsTwoStage_DetectThenSurvey()
        {
            // GAME-PLAN.md §3: cheap remote sensing generates CHOICES; the expensive
            // crewed commitment is made on incomplete information.
            ColonyMap map = NewMap();
            map.Sweep(maxRing: 2, count: 3);
            MapSite site = map.Candidates.First();

            Assert.That(site.State, Is.EqualTo(MapSiteState.Detected));
            Assert.That(site.Exploit(), Is.False, "You cannot build on a place nobody has been.");

            Assert.That(site.Survey(), Is.True);
            Assert.That(site.Exploit(), Is.True);
            Assert.That(site.Exploit(), Is.False, "A site pays out once.");
        }

        [Test]
        public void Sweeping_CannotReachBeyondItsRange()
        {
            ColonyMap map = NewMap();
            // Ignore the pre-deployed cargo: mission control gave those coordinates,
            // they were not found by sweeping.
            var found = map.Sweep(maxRing: 1, count: 50);

            Assert.That(found, Is.Not.Empty);
            Assert.That(found.All(s => s.Ring <= 1), Is.True);
        }

        [Test]
        public void VehicleTier_GatesHowMuchWorldExists()
        {
            // Range IS the pacing spine — each upgrade visibly enlarges the map.
            ColonyMap map = NewMap();
            int onFoot = map.ReachableBy(VehicleCatalog.Eva).Count();
            int byRover = map.ReachableBy(VehicleCatalog.Rover).Count();
            int byLander = map.ReachableBy(VehicleCatalog.Lander).Count();

            Assert.That(byRover, Is.GreaterThan(onFoot));
            Assert.That(byLander, Is.GreaterThan(byRover));
        }

        [Test]
        public void TheFarMapIsWorthTheFuel()
        {
            ColonyMap map = NewMap(seed: 7);
            double nearYield = map.Sites.Where(s => s.Ring <= 2 && s.Yield > 0).Average(s => s.Yield);
            double farYield = map.Sites.Where(s => s.Ring >= 4 && s.Yield > 0).Average(s => s.Yield);

            Assert.That(farYield, Is.GreaterThan(nearYield),
                "If distance did not pay, upgrading a vehicle would be pointless.");
        }

        [Test]
        public void TheRivalTakesTheBestThingItCanReach()
        {
            ColonyMap map = NewMap(seed: 3);
            MapSite taken = map.RivalClaimNext(rivalReach: 3);

            Assert.That(taken, Is.Not.Null);
            Assert.That(taken.IsDeposit, Is.True, "Rivals prioritise what sustains a colony.");
            Assert.That(taken.State, Is.EqualTo(MapSiteState.RivalClaimed));
            Assert.That(taken.IsAvailable, Is.False);
        }

        [Test]
        public void HesitationCosts_ASurveyedSiteCanStillBeLost()
        {
            // Surveying something and saving it for later must be a RISK, or there is
            // no urgency and the claim race does nothing.
            ColonyMap map = NewMap(seed: 11);
            map.Sweep(maxRing: 6, count: 100);
            MapSite prize = map.Candidates.Where(s => s.IsDeposit).OrderByDescending(s => s.Yield).First();
            prize.Survey();

            map.RivalClaimNext(rivalReach: 6);

            Assert.That(prize.State, Is.EqualTo(MapSiteState.RivalClaimed));
            Assert.That(prize.IsAvailable, Is.False);
        }

        [Test]
        public void ExploitedSites_CannotBeStolen()
        {
            ColonyMap map = NewMap(seed: 5);
            map.Sweep(maxRing: 6, count: 100);
            MapSite mine = map.Candidates.First(s => s.IsDeposit);
            mine.Survey();
            mine.Exploit();

            Assert.That(mine.RivalClaim(), Is.False, "What you have built, you keep.");
            Assert.That(mine.State, Is.EqualTo(MapSiteState.Exploited));
        }

        [Test]
        public void TheMapShrinks_AsTheRivalExpands()
        {
            // The late-game pressure: not escalating storms, but a world closing in.
            ColonyMap map = NewMap(seed: 99);
            for (int i = 0; i < 8; i++) map.RivalClaimNext(rivalReach: 4);

            Assert.That(map.RivalClaimedCount, Is.EqualTo(8));
            Assert.That(map.Sites.Count(s => s.IsAvailable || s.State == MapSiteState.Hidden),
                Is.LessThan(map.Sites.Count));
        }

        [Test]
        public void GenerationIsDeterministic_ForAGivenSeed()
        {
            ColonyMap a = NewMap(seed: 4242);
            ColonyMap b = NewMap(seed: 4242);

            Assert.That(a.Sites.Count, Is.EqualTo(b.Sites.Count));
            for (int i = 0; i < a.Sites.Count; i++)
            {
                Assert.That(a.Sites[i].Kind, Is.EqualTo(b.Sites[i].Kind));
                Assert.That(a.Sites[i].Ring, Is.EqualTo(b.Sites[i].Ring));
                Assert.That(a.Sites[i].Yield, Is.EqualTo(b.Sites[i].Yield));
            }
        }

        [Test]
        public void StoryBeatsLiveInTheFarMap()
        {
            // The signal gates on the final vehicle tier, so the mystery is something
            // you reach by progressing rather than stumble into on sol 3.
            ColonyMap map = NewMap();
            MapSite signal = map.ById("signal");

            Assert.That(signal, Is.Not.Null);
            Assert.That(signal.Kind, Is.EqualTo(MapSiteKind.SignalSource));
            Assert.That(signal.Ring, Is.GreaterThan(VehicleCatalog.Rover.MaxRange),
                "The signal must be out of reach until the lander exists.");
        }
    
        [Test]
        public void TheMapHasPlaces_NotJustCoordinates()
        {
            ColonyMap map = NewMap();
            Assert.That(map.Regions, Is.Not.Empty);
            Assert.That(map.Regions.All(r => !string.IsNullOrWhiteSpace(r.Name)), Is.True);
            Assert.That(map.Sites.All(s => s.RegionId != null), Is.True,
                "Every site belongs somewhere.");
        }

        [Test]
        public void RegionNames_FollowMartianConvention()
        {
            // "Acidalia Planitia", "Tharsis Fossae" — a proper name plus a descriptor.
            ColonyMap map = NewMap(seed: 17);
            foreach (MapRegion r in map.Regions)
                Assert.That(r.Name.Split(' ').Length, Is.GreaterThanOrEqualTo(2), r.Name);
        }

        [Test]
        public void LavaTubes_ExistOnlyWhereLavaFlowed()
        {
            // Terrain is not decoration — it is WHY a site holds what it holds.
            for (int seed = 1; seed <= 12; seed++)
                foreach (MapSite s in MapGenerator.Generate(new SeededRandom(seed)).Sites)
                    if (s.Kind == MapSiteKind.LavaTube)
                        Assert.That(s.Terrain, Is.EqualTo(TerrainKind.VolcanicField)
                            .Or.EqualTo(TerrainKind.Canyon),
                            "A lava tube in " + s.Terrain + " is geological nonsense.");
        }

        [Test]
        public void IceConcentrates_WhereMarsActuallyKeepsIt()
        {
            // Crater floors and mid-latitude debris-covered glaciers, per MARSIS/SHARAD.
            int inColdGround = 0, elsewhere = 0;
            for (int seed = 1; seed <= 12; seed++)
                foreach (MapSite s in MapGenerator.Generate(new SeededRandom(seed)).Sites)
                {
                    if (s.Kind != MapSiteKind.IceDeposit) continue;
                    if (s.Terrain == TerrainKind.PolarMargin || s.Terrain == TerrainKind.CraterField)
                        inColdGround++;
                    else elsewhere++;
                }
            Assert.That(inColdGround, Is.GreaterThan(0));
            Assert.That(inColdGround, Is.GreaterThan(elsewhere / 2),
                "Ice should cluster in the terrain that holds it, not scatter uniformly.");
        }

        [Test]
        public void Wrecks_ClusterWhereALanderCouldSurvive()
        {
            // Low flat plains. The hardware is where the hardware could land.
            int onPlains = 0, total = 0;
            for (int seed = 1; seed <= 12; seed++)
                foreach (MapSite s in MapGenerator.Generate(new SeededRandom(seed)).Sites)
                {
                    if (s.Kind != MapSiteKind.Wreck) continue;
                    total++;
                    if (s.Terrain == TerrainKind.Plain) onPlains++;
                }
            Assert.That(total, Is.GreaterThan(0));
            Assert.That(onPlains / (double)total, Is.GreaterThan(0.3),
                "Most wrecks should be on the terrain a lander survives.");
        }

        [Test]
        public void SitesHavePositions_SoAMapCanBeDrawn()
        {
            ColonyMap map = NewMap();
            Assert.That(map.Sites.Any(s => s.X != 0.0 || s.Y != 0.0), Is.True);
            // Further rings really are further away.
            double near = map.Sites.Where(s => s.Ring == 1).Average(s => s.DistanceFromColony);
            double far = map.Sites.Where(s => s.Ring >= 4).Average(s => s.DistanceFromColony);
            Assert.That(far, Is.GreaterThan(near * 2));
        }

        [Test]
        public void ARegionBecomesKnown_WhenAnythingInItIsFound()
        {
            ColonyMap map = NewMap(seed: 23);
            int before = map.KnownRegions.Count();
            map.Sweep(maxRing: 4, count: 8);
            Assert.That(map.KnownRegions.Count(), Is.GreaterThan(before),
                "The map should fill in as places, not as scattered dots.");
        }
    }
}
