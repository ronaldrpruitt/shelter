using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// The map screen's rules, tested with no renderer attached. Fog of war is a RULE, and
    /// rules do not belong in rendering code — which is the whole reason this presenter
    /// exists as a pure class instead of living inside a MonoBehaviour.
    /// </summary>
    [TestFixture]
    public class MapPresenterTests
    {
        private static MarsColony Colony(LandingSite site = null)
        {
            MarsColony c = new MarsColony(new SeededRandom(11),
                MapGenerator.Generate(new SeededRandom(11), site ?? LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            for (int i = 0; i < 4; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.Resources.Add(ResourceKind.LifeSupport, 800);
            c.Resources.Add(ResourceKind.Food, 800);
            c.Resources.Add(ResourceKind.Fuel, 400);
            return c;
        }

        [Test]
        public void AFreshMapShowsOnlyWhatEarthTOLDYou()
        {
            // The map starts dark EXCEPT for the pre-deployed caches and supply drops —
            // Earth knows where it aimed, so those are on the map from sol 1 and are the
            // only reason the opening has anywhere to go. Everything else needs a sweep.
            MarsColony c = Colony();
            List<MapMarker> markers = MapPresenter.Markers(c);

            Assert.That(markers, Is.Not.Empty);
            Assert.That(markers.All(m =>
                    c.Map.ById(m.SiteId).Kind == MapSiteKind.PreDeployedCache
                    || c.Map.ById(m.SiteId).Kind == MapSiteKind.SupplyDrop
                    || c.Map.ById(m.SiteId).Kind == MapSiteKind.HighGround),
                Is.True, "Nothing else should be visible before a single sweep.");
            Assert.That(markers.Count, Is.LessThan(c.Map.Sites.Count / 2));

            // AND THEY KEEP THEIR NAMES. Redacting these to "Unsurveyed contact" would
            // break the prologue: you could not tell a cargo lander from a random ping,
            // nor pick high ground for the comms mast, which is objective one.
            Assert.That(markers.Any(m => m.Label.Contains("Cargo Lander")), Is.True);
            Assert.That(markers.Any(m => m.Label.Contains("Ridge")), Is.True);
            Assert.That(markers.Any(m => m.Kind == MapMarkerKind.HighGround), Is.True);
        }

        [Test]
        public void HiddenSitesAreNotReturnedAtAll()
        {
            // Not returned-and-flagged-invisible, which would leave the entire map one
            // view bug away from leaking to the screen.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 2, count: 3);

            List<MapMarker> markers = MapPresenter.Markers(c);

            Assert.That(markers.Count, Is.EqualTo(c.Map.Sites.Count(s => s.IsKnown)));
            Assert.That(markers.Count, Is.LessThan(c.Map.Sites.Count), "Most of the map is still dark.");
        }

        [Test]
        public void AnUnsurveyedContactDoesNotAdvertiseWhatItIs()
        {
            // You swept a return off it. You do not yet know it is ice.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 3, count: 5);

            MapMarker rumour = MapPresenter.Markers(c).First(m => m.State == MapMarkerState.Detected);

            // Named, but not identified: the player can refer to it without knowing what
            // it is. Ten rows all reading "Unsurveyed contact" cannot be chosen between.
            Assert.That(rumour.Label, Does.StartWith("Contact "));
            Assert.That(rumour.Label, Is.Not.EqualTo("Contact ??"));
            Assert.That(rumour.Kind, Is.EqualTo(MapMarkerKind.Unknown));
            Assert.That(rumour.KnownYield, Is.EqualTo(0.0), "And it does not leak its richness either.");
        }

        [Test]
        public void ASurveyedSiteTellsYouEverything()
        {
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 3, count: 5);
            MapSite site = c.Map.Sites.First(s => s.IsKnown);
            site.Survey();

            MapMarker m = MapPresenter.Markers(c).First(x => x.SiteId == site.Id);

            Assert.That(m.Label, Is.EqualTo(site.Name));
            Assert.That(m.KnownYield, Is.EqualTo(site.Yield));
            Assert.That(m.Terrain, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void PositionsAreNormalisedWithTheColonyAtTheOrigin()
        {
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 40);

            List<MapMarker> markers = MapPresenter.Markers(c);

            Assert.That(markers, Is.Not.Empty);
            foreach (MapMarker m in markers)
            {
                Assert.That(m.X, Is.InRange(-1.05, 1.05), m.SiteId + " X is off-map");
                Assert.That(m.Y, Is.InRange(-1.05, 1.05), m.SiteId + " Y is off-map");
            }
        }

        [Test]
        public void TheMapDoesNotRESCALEAsYouExplore()
        {
            // Normalising against the furthest KNOWN site would zoom the map every time a
            // sweep found something further out, making distances impossible to learn.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 2, count: 4);
            MapMarker before = MapPresenter.Markers(c).OrderBy(m => m.SiteId).First();
            double x = before.X, y = before.Y;

            c.Map.Sweep(maxRing: 6, count: 30);
            MapMarker after = MapPresenter.Markers(c).First(m => m.SiteId == before.SiteId);

            Assert.That(after.X, Is.EqualTo(x).Within(1e-9));
            Assert.That(after.Y, Is.EqualTo(y).Within(1e-9));
        }

        [Test]
        public void ACanyonFloorIsUnreachableToARoverHoweverCloseItLooks()
        {
            // THE MISREAD THIS PREVENTS: a flight-only site one ring out looks nearer than
            // a drivable site three rings out, and a map that does not say so is lying.
            MarsColony c = Colony(LandingSites.VallesMarineris);
            c.SetVehicle(VehicleTier.Rover);
            c.Map.Sweep(maxRing: 6, count: 40);

            MapMarker flightOnly = MapPresenter.Markers(c)
                .First(m => c.Map.ById(m.SiteId).RequiresFlight && c.Map.ById(m.SiteId).Ring <= c.EffectiveReach);

            Assert.That(flightOnly.Reachable, Is.False);
            Assert.That(flightOnly.Unreachable, Is.EqualTo("needs a flight-capable vehicle"));
        }

        [Test]
        public void ASiteBeyondReachSaysHowFarBeyond()
        {
            MarsColony c = Colony();
            c.SetVehicle(VehicleTier.Rover);
            c.Map.Sweep(maxRing: 6, count: 40);

            MapMarker far = MapPresenter.Markers(c)
                .First(m => m.Ring > c.EffectiveReach && !c.Map.ById(m.SiteId).RequiresFlight);

            Assert.That(far.Reachable, Is.False);
            Assert.That(far.Unreachable, Does.Contain("beyond reach"));
        }

        [Test]
        public void RingsAreEvenlySpaced_WiderApartThanAMarkerIsWide()
        {
            // The guarantee that makes the map readable. A true-to-scale plot squeezed the
            // first two rings into an untappable knot at the colony; a power-law spread
            // fixed that end and squeezed the OUTER rings until adjacent ones sat 0.103
            // apart against a 0.115-wide marker. Even spacing gives every gap the same
            // width, and that width is comfortably larger than a marker.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 40);
            MapRings rings = MapPresenter.Rings(c);

            Assert.That(rings.RingRadii.Count, Is.EqualTo(rings.OutermostRing));
            Assert.That(rings.RingRadii[0], Is.EqualTo(MapPresenter.InnerRingRadius).Within(1e-9),
                "Ring 1 must stand well clear of the colony mark.");

            double expectedGap = (1.0 - MapPresenter.InnerRingRadius) / (rings.OutermostRing - 1);
            for (int i = 1; i < rings.RingRadii.Count; i++)
                Assert.That(rings.RingRadii[i] - rings.RingRadii[i - 1],
                    Is.EqualTo(expectedGap).Within(1e-9),
                    "ring " + (i + 1) + " is not evenly spaced");

            Assert.That(expectedGap, Is.GreaterThan(MapPresenter.MinMarkerSeparation),
                "A ring gap narrower than a marker means adjacent rings can collide.");
            Assert.That(rings.RingRadii.Last(), Is.EqualTo(1.0).Within(1e-9));
        }

        [Test]
        public void RadialJitterIsDiscarded_SoRingsReadAsRings()
        {
            // MapGenerator scatters sites radially inside their ring. Drawn literally that
            // is ragged banding which reads like precision the map does not have.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);
            MapRings rings = MapPresenter.Rings(c);

            foreach (MapMarker m in MapPresenter.Markers(c))
            {
                double r = Math.Sqrt(m.X * m.X + m.Y * m.Y);
                Assert.That(r, Is.EqualTo(rings.RingRadii[m.Ring - 1]).Within(1e-9),
                    m.SiteId + " does not sit exactly on ring " + m.Ring);
            }
        }

        [Test]
        public void DeOverlapPreservesBEARINGORDER_NotExactBearing()
        {
            // THE TRADE, STATED. De-overlapping necessarily moves a marker's angle, so
            // exact bearing cannot survive. What must survive is the ORDER you read going
            // around the map — if two sites swapped sides, the map would be lying about
            // which one is north of the other. A map whose markers you cannot tell apart
            // has already lost more than a few degrees of bearing carries.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 40);
            List<MapMarker> markers = MapPresenter.Markers(c);

            foreach (IGrouping<int, MapMarker> ring in markers.GroupBy(m => m.Ring))
            {
                List<MapMarker> inRing = ring.ToList();
                if (inRing.Count < 2) continue;

                List<string> worldOrder = inRing
                    .OrderBy(m => Math.Atan2(c.Map.ById(m.SiteId).Y, c.Map.ById(m.SiteId).X))
                    .Select(m => m.SiteId).ToList();
                List<string> screenOrder = inRing
                    .OrderBy(m => Math.Atan2(m.Y, m.X))
                    .Select(m => m.SiteId).ToList();

                Assert.That(RotationOf(screenOrder, worldOrder), Is.True,
                    "ring " + ring.Key + " changed the order sites appear in going round");
            }
        }

        /// <summary>Same cyclic sequence, allowing for where the circle was cut.</summary>
        private static bool RotationOf(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int offset = 0; offset < a.Count; offset++)
            {
                bool match = true;
                for (int i = 0; i < a.Count; i++)
                    if (a[(i + offset) % a.Count] != b[i]) { match = false; break; }
                if (match) return true;
            }
            return false;
        }

        [Test]
        public void NoTwoMarkersLandOnTopOfEachOther()
        {
            // The defect this whole pass exists to remove: MapGenerator scatters several
            // sites around a shared region centre, so distinct sites landed within a few
            // units of each other and stacked into a knot that could be neither read nor
            // tapped — worst of all near the colony, on the sites the player uses most.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);
            List<MapMarker> markers = MapPresenter.Markers(c);

            for (int i = 0; i < markers.Count; i++)
                for (int j = i + 1; j < markers.Count; j++)
                {
                    double dx = markers[i].X - markers[j].X;
                    double dy = markers[i].Y - markers[j].Y;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    Assert.That(d, Is.GreaterThan(MapPresenter.MinMarkerSeparation * 0.9),
                        markers[i].SiteId + " and " + markers[j].SiteId + " overlap");
                }
        }

        [Test]
        public void AMarkerNEVERMovesOnceThePlayerHasSeenIt()
        {
            // De-overlap depends on which markers share a ring, so laying out from the
            // VISIBLE subset would shift a marker every time a sweep revealed a neighbour.
            // The player would watch the map rearrange as they explored and could never
            // learn where anything is. Layout is computed from every site, then filtered.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 2, count: 4);
            Dictionary<string, MapMarker> before = MapPresenter.Markers(c)
                .ToDictionary(m => m.SiteId);

            c.Map.Sweep(maxRing: 6, count: 40);

            foreach (MapMarker after in MapPresenter.Markers(c))
            {
                if (!before.TryGetValue(after.SiteId, out MapMarker was)) continue;
                Assert.That(after.X, Is.EqualTo(was.X).Within(1e-9), after.SiteId + " moved");
                Assert.That(after.Y, Is.EqualTo(was.Y).Within(1e-9), after.SiteId + " moved");
            }
        }

        [Test]
        public void SpreadingKeepsRingsAndMarkersOnTheSameTransform()
        {
            // If markers were spread and the guide circles were not, a ring-3 site would
            // float between the ring-4 and ring-5 circles and the map would be lying.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 40);
            MapRings rings = MapPresenter.Rings(c);

            foreach (MapMarker m in MapPresenter.Markers(c))
            {
                double r = Math.Sqrt(m.X * m.X + m.Y * m.Y);
                double inner = m.Ring <= 1 ? 0.0 : rings.RingRadii[m.Ring - 2];
                double outer = m.Ring >= rings.RingRadii.Count
                    ? 1.0 : rings.RingRadii[m.Ring];

                Assert.That(r, Is.InRange(inner * 0.85, outer * 1.15),
                    m.SiteId + " (ring " + m.Ring + ") does not sit on its own ring");
            }
        }

        [Test]
        public void AClaimedSiteIsDrawnAsLostAndIsNotReachable()
        {
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 2, count: 4);
            MapSite site = c.Map.Sites.First(s => s.IsKnown);
            site.RivalClaim();

            MapMarker m = MapPresenter.Markers(c).First(x => x.SiteId == site.Id);

            Assert.That(m.State, Is.EqualTo(MapMarkerState.RivalClaimed));
            Assert.That(m.Reachable, Is.False);
        }

        [Test]
        public void BothReachCirclesAreReported_BecauseTheyAreDifferentNumbers()
        {
            // A player who cannot see both has no way to understand why building a fuel
            // depot suddenly opened up the map.
            MarsColony c = Colony();
            c.SetVehicle(VehicleTier.Rover);
            c.Map.Sweep(maxRing: 6, count: 40);

            MapRings rings = MapPresenter.Rings(c);

            Assert.That(rings.VehicleRangeRadius, Is.GreaterThan(0));
            Assert.That(rings.NetworkReachRadius, Is.GreaterThanOrEqualTo(rings.VehicleRangeRadius),
                "The network can only ever extend the vehicle, never shorten it.");
            Assert.That(rings.RingRadii.Count, Is.EqualTo(rings.OutermostRing));
            // The outermost RING circle sits inside the edge, not on it: the extent carries
            // a jitter margin so sites scattered past their ring still land in the widget.
            Assert.That(rings.RingRadii.Last(), Is.InRange(0.8, 1.0));
        }

        [Test]
        public void GroundIsOnlyNAMEDWhereSomethingHasBeenFound()
        {
            // The same fog rule as markers: a region the player has never touched is not a
            // blank patch labelled "unknown", it is simply absent. The gaps ARE the fog.
            MarsColony c = Colony();
            Assert.That(MapPresenter.Terrain(c).Count,
                Is.LessThan(c.Map.Regions.Count), "precondition: most ground is undiscovered");

            c.Map.Sweep(maxRing: 6, count: 60);
            List<MapTerrainPatch> patches = MapPresenter.Terrain(c);

            Assert.That(patches, Is.Not.Empty);
            foreach (MapTerrainPatch patch in patches)
            {
                Assert.That(patch.KnownSiteCount, Is.GreaterThan(0));
                Assert.That(patch.Name, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public void APatchSitsWhereItsOwnMarkersAre()
        {
            // Sites are laid out by RING and then de-overlapped, so a patch drawn at the
            // region's true coordinates would sit somewhere its own sites are not — the
            // labels would point at empty ground.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);
            List<MapMarker> markers = MapPresenter.Markers(c);

            foreach (MapTerrainPatch patch in MapPresenter.Terrain(c))
            {
                List<MapMarker> mine = markers
                    .Where(m => c.Map.ById(m.SiteId).RegionId == patch.RegionId).ToList();
                if (mine.Count == 0) continue;

                foreach (MapMarker m in mine)
                {
                    double d = Math.Sqrt((m.X - patch.X) * (m.X - patch.X)
                                       + (m.Y - patch.Y) * (m.Y - patch.Y));
                    Assert.That(d, Is.LessThanOrEqualTo(patch.Radius + 1e-9),
                        m.SiteId + " lies outside the patch that is supposed to contain it");
                }
            }
        }

        [Test]
        public void ASingleKnownSiteStillMakesAPLACE()
        {
            // Otherwise the first thing you find in a region draws as a zero-radius point
            // and the ground under it is invisible.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 2, count: 2);

            foreach (MapTerrainPatch patch in MapPresenter.Terrain(c))
                Assert.That(patch.Radius, Is.GreaterThanOrEqualTo(MapPresenter.MinPatchRadius));
        }

        [Test]
        public void GroundARoverCannotEnterSaysSo()
        {
            // The single most important thing terrain carries, and it was invisible: canyon
            // floor is flight-only, and a rover sent there is refused. Valles Marineris is
            // mostly canyon, which is why a map that cannot show this is close to useless
            // there.
            MarsColony c = Colony(LandingSites.VallesMarineris);
            c.Map.Sweep(maxRing: 6, count: 60);

            List<MapTerrainPatch> patches = MapPresenter.Terrain(c);
            Assert.That(patches.Any(p => p.FlightOnly), Is.True,
                "Valles should have ground no rover can enter");

            foreach (MapTerrainPatch patch in patches.Where(p => p.FlightOnly))
                foreach (MapSite s in c.Map.SitesIn(patch.RegionId))
                    Assert.That(s.RequiresFlight, Is.True,
                        "a patch is only flight-only when ALL of its ground is");
        }

        [Test]
        public void NoTwoGroundNamesLandOnTopOfEachOther()
        {
            // Overlapping names are worse than absent ones: two names on top of each other
            // are BOTH unreadable, where one name and one unlabelled patch still tells you
            // something. Every rendered direction had this defect.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);

            List<MapTerrainPatch> labelled = MapPresenter.Terrain(c)
                .Where(p => p.LabelX.HasValue).ToList();
            Assert.That(labelled, Is.Not.Empty, "some ground should still be named");

            for (int i = 0; i < labelled.Count; i++)
                for (int j = i + 1; j < labelled.Count; j++)
                {
                    // Footprint scales with the NAME — a long caption needs more room than
                    // a short one, and checking both against one fixed width let the long
                    // ones overlap anyway.
                    double roomNeeded = HalfWidth(labelled[i].Name) + HalfWidth(labelled[j].Name);
                    bool sameBand = Math.Abs(labelled[i].LabelY.Value - labelled[j].LabelY.Value) < 0.11;
                    bool overlapping = Math.Abs(labelled[i].LabelX.Value - labelled[j].LabelX.Value) < roomNeeded;
                    Assert.That(sameBand && overlapping, Is.False,
                        labelled[i].Name + " and " + labelled[j].Name + " collide");
                }
        }

        [Test]
        public void TheBestKnownGroundIsNamedFirst()
        {
            // The ground you have worked is the ground you most need to identify — and
            // ordering by it keeps names stable as the map fills in, instead of a name
            // hopping to a different patch every sweep.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);
            List<MapTerrainPatch> patches = MapPresenter.Terrain(c);

            MapTerrainPatch bestKnown = patches.OrderByDescending(p => p.KnownSiteCount).First();
            Assert.That(bestKnown.KnownSiteCount, Is.GreaterThan(1), "precondition");
            Assert.That(bestKnown.LabelX.HasValue, Is.True,
                "the most surveyed region must be the one that keeps its name");
        }

        [Test]
        public void ANameIsPlacedWholeOrNotAtAll()
        {
            // Dropping is what makes non-collision achievable, but it is not guaranteed —
            // on a map where every name fits, none are dropped, which is the good case. The
            // invariant is that a name never ends up half-placed.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);

            foreach (MapTerrainPatch p in MapPresenter.Terrain(c))
                Assert.That(p.LabelX.HasValue, Is.EqualTo(p.LabelY.HasValue),
                    "a label position is both coordinates or neither");
        }

        [Test]
        public void ANameNeverLandsUnderAContact()
        {
            // A name under a marker is unreadable AND it hides the thing the player is
            // trying to tap. Markers are obstacles for label placement, not just each other.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);
            List<MapMarker> markers = MapPresenter.Markers(c);

            foreach (MapTerrainPatch patch in MapPresenter.Terrain(c))
            {
                if (!patch.LabelX.HasValue) continue;
                foreach (MapMarker m in markers)
                {
                    bool over = Math.Abs(m.X - patch.LabelX.Value) < HalfWidth(patch.Name) + 0.05
                             && Math.Abs(m.Y - patch.LabelY.Value) < 0.11 * 0.75;
                    Assert.That(over, Is.False,
                        patch.Name + " is captioned underneath " + m.SiteId);
                }
            }
        }

        [Test]
        public void ASingleContactIsNotAPlaceWorthNaming()
        {
            // Captioning every patch produced a wall of names denser than the map under it.
            MarsColony c = Colony();
            c.Map.Sweep(maxRing: 6, count: 60);

            foreach (MapTerrainPatch patch in MapPresenter.Terrain(c))
                if (patch.KnownSiteCount < 2)
                    Assert.That(patch.LabelX.HasValue, Is.False,
                        patch.Name + " has one known site and should not be captioned");
        }

        /// <summary>Mirrors the presenter's caption-width estimate.</summary>
        private static double HalfWidth(string name)
        {
            int chars = string.IsNullOrEmpty(name) ? 6 : name.Length;
            return Math.Max(0.10, chars * 0.026 * 0.5);
        }
    }
}
