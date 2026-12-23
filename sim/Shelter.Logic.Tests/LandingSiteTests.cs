using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Map;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// Real Mars regions. The map covers ~250 km; Valles Marineris is 4,000 km long
    /// and Olympus Mons is 1,600 km from it — so you pick a place and the local
    /// geology follows, rather than scattering landmarks across one map.
    /// </summary>
    [TestFixture]
    public class LandingSiteTests
    {
        private static double ShareOf(LandingSite site, TerrainKind kind, int seeds = 8)
        {
            int match = 0, total = 0;
            for (int seed = 1; seed <= seeds; seed++)
                foreach (MapRegion r in MapGenerator.Generate(new SeededRandom(seed), site).Regions)
                {
                    total++;
                    if (r.Terrain == kind) match++;
                }
            return total == 0 ? 0 : match / (double)total;
        }

        [Test]
        public void MelasChasma_IsCanyonCountry()
        {
            double canyon = ShareOf(LandingSites.VallesMarineris, TerrainKind.Canyon);
            Assert.That(canyon, Is.GreaterThan(0.3),
                "Landing on the floor of Valles Marineris should put you in canyons.");
        }

        [Test]
        public void TharsisIsVolcanic_SoLavaTubesAreEverywhere()
        {
            double volcanic = ShareOf(LandingSites.TharsisMontes, TerrainKind.VolcanicField);
            Assert.That(volcanic, Is.GreaterThan(0.35));

            int tubes = 0;
            for (int seed = 1; seed <= 6; seed++)
                tubes += MapGenerator.Generate(new SeededRandom(seed), LandingSites.TharsisMontes)
                    .Sites.Count(s => s.Kind == MapSiteKind.LavaTube);

            int plainsTubes = 0;
            for (int seed = 1; seed <= 6; seed++)
                plainsTubes += MapGenerator.Generate(new SeededRandom(seed), LandingSites.UtopiaPlanitia)
                    .Sites.Count(s => s.Kind == MapSiteKind.LavaTube);

            Assert.That(tubes, Is.GreaterThan(plainsTubes),
                "Lava tubes should be a Tharsis speciality — and they are free radiation shielding.");
        }

        [Test]
        public void UtopiaIsWhereTheHardwareIs()
        {
            // Flat northern lowlands: the only terrain a lander reliably survives, and
            // where almost everything humanity has landed came down.
            int utopiaWrecks = 0, tharsisWrecks = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                utopiaWrecks += MapGenerator.Generate(new SeededRandom(seed), LandingSites.UtopiaPlanitia)
                    .Sites.Count(s => s.Kind == MapSiteKind.Wreck);
                tharsisWrecks += MapGenerator.Generate(new SeededRandom(seed), LandingSites.TharsisMontes)
                    .Sites.Count(s => s.Kind == MapSiteKind.Wreck);
            }
            Assert.That(utopiaWrecks, Is.GreaterThan(tharsisWrecks));
        }

        [Test]
        public void HellasHoldsIce_BecauseItIsABasin()
        {
            int hellasIce = 0, tharsisIce = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                hellasIce += MapGenerator.Generate(new SeededRandom(seed), LandingSites.HellasPlanitia)
                    .Sites.Count(s => s.Kind == MapSiteKind.IceDeposit);
                tharsisIce += MapGenerator.Generate(new SeededRandom(seed), LandingSites.TharsisMontes)
                    .Sites.Count(s => s.Kind == MapSiteKind.IceDeposit);
            }
            Assert.That(hellasIce, Is.GreaterThan(tharsisIce));
        }

        [Test]
        public void ElevationDecidesHowHardLandingIs()
        {
            // Low is good: more atmosphere overhead means better aerobraking. Hellas is
            // the lowest ground on Mars; Tharsis stands kilometres above the datum.
            Assert.That(LandingSites.HellasPlanitia.ElevationKm,
                Is.LessThan(LandingSites.TharsisMontes.ElevationKm));
            Assert.That(LandingSites.HellasPlanitia.DescentRisk,
                Is.LessThan(LandingSites.TharsisMontes.DescentRisk),
                "Thin air over Tharsis is a real problem — less atmosphere to slow you.");
        }

        [Test]
        public void CanyonStarts_AreHeavilyFlightGated()
        {
            // You cannot drive down a five-kilometre wall. Landing in Melas Chasma
            // should make the hopper matter far earlier.
            double canyonFlight = FlightShare(LandingSites.VallesMarineris);
            double plainsFlight = FlightShare(LandingSites.UtopiaPlanitia);

            Assert.That(canyonFlight, Is.GreaterThan(plainsFlight));
        }

        private static double FlightShare(LandingSite site)
        {
            int flight = 0, total = 0;
            for (int seed = 1; seed <= 6; seed++)
                foreach (MapSite s in MapGenerator.Generate(new SeededRandom(seed), site).Sites)
                {
                    total++;
                    if (s.RequiresFlight) flight++;
                }
            return total == 0 ? 0 : flight / (double)total;
        }

        [Test]
        public void EachSiteHasALandmarkOnTheHorizon()
        {
            foreach (LandingSite site in LandingSites.All)
            {
                Assert.That(site.Landmark, Is.Not.Empty);
                Assert.That(site.Blurb, Is.Not.Empty);
                Assert.That(site.Name, Is.Not.Empty);
            }
            Assert.That(LandingSites.TharsisMontes.Landmark, Does.Contain("Olympus"));
        }

        [Test]
        public void TheMapRemembersWhereItIs()
        {
            ColonyMap map = MapGenerator.Generate(new SeededRandom(1), LandingSites.HellasPlanitia);
            Assert.That(map.Site.Id, Is.EqualTo("hellas"));
        }
    
        [Test]
        public void EverySiteGivesSomethingAndTakesSomething()
        {
            // NO SITE IS THE RIGHT ANSWER. Each is a different bet.
            foreach (LandingSite site in LandingSites.All)
            {
                Assert.That(site.Advantage, Is.Not.Empty, site.Name + " has no stated advantage.");
                Assert.That(site.Cost, Is.Not.Empty, site.Name + " has no stated cost.");
            }
        }

        [Test]
        public void NoSiteWinsOnEveryAxis()
        {
            // The test that actually enforces balance: for each site, something else
            // must beat it at something.
            foreach (LandingSite site in LandingSites.All)
            {
                bool beatenSomewhere = LandingSites.All.Any(other =>
                    other.Id != site.Id &&
                    (other.SolarMultiplier > site.SolarMultiplier
                     || other.DustMultiplier < site.DustMultiplier
                     || other.StormMultiplier < site.StormMultiplier
                     || other.DescentRisk < site.DescentRisk));
                Assert.That(beatenSomewhere, Is.True,
                    site.Name + " is not beaten on any axis — that makes it the right answer, " +
                    "and then there is no choice to make.");
            }
        }

        [Test]
        public void HellasBuysSafeLandings_WithDustAndStorms()
        {
            // The basin that collects ice also collects everything the hemisphere
            // throws up, and the great storms start there.
            LandingSite hellas = LandingSites.HellasPlanitia;
            Assert.That(hellas.DescentRisk, Is.LessThan(LandingSites.TharsisMontes.DescentRisk));
            Assert.That(hellas.DustMultiplier, Is.GreaterThan(1.2), "A basin is a dust trap.");
            Assert.That(hellas.StormMultiplier, Is.GreaterThan(1.2), "And storm country.");
        }

        [Test]
        public void TharsisBuysSunlightAndShelter_WithThirstAndDanger()
        {
            LandingSite tharsis = LandingSites.TharsisMontes;
            Assert.That(tharsis.SolarMultiplier, Is.GreaterThan(1.0),
                "Six kilometres up there is less air to scatter the light.");
            Assert.That(tharsis.DustMultiplier, Is.LessThan(1.0));
            Assert.That(tharsis.TerrainWeights[TerrainKind.PolarMargin], Is.LessThan(0.05),
                "...and no ice. Water is the whole problem up here.");
            Assert.That(tharsis.DescentRisk, Is.GreaterThan(0.4), "Thin air, hard landings.");
        }

        [Test]
        public void MelasBuysRichRock_WithShadowAndDependenceOnFlight()
        {
            LandingSite melas = LandingSites.VallesMarineris;
            Assert.That(melas.SolarMultiplier, Is.LessThan(0.85),
                "Canyon walls take hours out of every day.");
            Assert.That(melas.TerrainWeights[TerrainKind.Canyon], Is.GreaterThan(0.4));
        }

        [Test]
        public void UtopiaBuysSalvage_WithWeakSunAndBuriedOre()
        {
            LandingSite utopia = LandingSites.UtopiaPlanitia;
            Assert.That(utopia.SolarMultiplier, Is.LessThan(0.9), "A low sun this far north.");
            Assert.That(utopia.TerrainWeights[TerrainKind.Plain], Is.GreaterThan(0.4));
        }

        [Test]
        public void TheTradeoffsAreREAL_NotJustDescriptions()
        {
            // Same colony, same seed, different ground: the numbers must actually differ.
            double tharsisPower = SolarOver(LandingSites.TharsisMontes);
            double utopiaPower = SolarOver(LandingSites.UtopiaPlanitia);

            Assert.That(tharsisPower, Is.GreaterThan(utopiaPower),
                "Tharsis really does collect more sunlight than the northern plains.");
        }

        private static double SolarOver(LandingSite site)
        {
            Shelter.Logic.Colony.MarsColony c = new Shelter.Logic.Colony.MarsColony(
                new SeededRandom(5), MapGenerator.Generate(new SeededRandom(5), site));
            c.AddModule(new Shelter.Logic.Modules.ModuleInstance("gen1",
                Shelter.Logic.Content.ModuleCatalog.GeneratorT1));
            // FIRST TICK ONLY. Power storage caps at 60, so after a sol or two both
            // sites are simply full and the difference is invisible. An earlier version
            // of this test summed twenty sols and compared 60.0 against 60.0.
            Shelter.Logic.Colony.TickReport first = c.Tick();
            double p;
            return first.Produced.TryGetValue(Shelter.Logic.Resources.ResourceKind.Power, out p) ? p : 0;
        }
    
        [Test]
        public void CanyonRockPaysMore_AndCanyonPodsLandFurtherOut()
        {
            // The trade in one place: the richest seams on Mars, and Earth cannot put
            // a pod anywhere near you.
            LandingSite melas = LandingSites.VallesMarineris;
            Assert.That(melas.YieldMultiplier, Is.GreaterThan(1.2));
            Assert.That(melas.SupplyDropRingBonus, Is.GreaterThan(0));

            double melasYield = MapGenerator.Generate(new SeededRandom(3), melas)
                .Sites.Where(s => s.Yield > 0).Average(s => s.Yield);
            double utopiaYield = MapGenerator.Generate(new SeededRandom(3), LandingSites.UtopiaPlanitia)
                .Sites.Where(s => s.Yield > 0).Average(s => s.Yield);

            Assert.That(melasYield, Is.GreaterThan(utopiaYield),
                "Exposed strata really should pay better than a buried sedimentary basin.");
        }

        [Test]
        public void ThinAirPushesSupplyPodsAwayFromYou()
        {
            // Landing a pod accurately needs atmosphere to brake against. Six km up
            // there is barely any.
            Assert.That(LandingSites.TharsisMontes.SupplyDropRingBonus,
                Is.GreaterThan(LandingSites.HellasPlanitia.SupplyDropRingBonus),
                "The thickest air on the planet should get the tightest drops.");
        }

        [Test]
        public void TharsisPanelsStayCleaner()
        {
            // High, dry and away from the storm tracks — the panels keep working.
            Assert.That(LandingSites.TharsisMontes.DustMultiplier,
                Is.LessThan(LandingSites.HellasPlanitia.DustMultiplier * 0.6));
        }
    
        [Test]
        public void HellasHasTheHighestPressureOnMars()
        {
            // ~1155 Pa against a planetary average of 610 — the one place liquid water
            // is briefly stable. Tharsis, six km up, sees a third of that.
            Assert.That(LandingSites.HellasPlanitia.SurfacePressurePa, Is.GreaterThan(1000));
            Assert.That(LandingSites.TharsisMontes.SurfacePressurePa, Is.LessThan(400));
        }

        [Test]
        public void AirOverheadIsShielding_SoBasinCrewAgeSlower()
        {
            // A serious hidden advantage for the dust trap, and a hidden cost for the
            // sunny flank: careers end sooner up the mountain.
            Assert.That(LandingSites.HellasPlanitia.RadiationShielding,
                Is.LessThan(LandingSites.TharsisMontes.RadiationShielding));

            double hellasDose = DoseAfter(LandingSites.HellasPlanitia, 200);
            double tharsisDose = DoseAfter(LandingSites.TharsisMontes, 200);
            Assert.That(hellasDose, Is.LessThan(tharsisDose),
                "Twice the atmospheric column really is measurably less dose.");
        }

        private static double DoseAfter(LandingSite site, int sols)
        {
            Shelter.Logic.Colony.MarsColony c = new Shelter.Logic.Colony.MarsColony(
                new SeededRandom(9), MapGenerator.Generate(new SeededRandom(9), site));
            c.AddModule(new Shelter.Logic.Modules.ModuleInstance("hab",
                Shelter.Logic.Content.ModuleCatalog.HabitatT1));
            c.AddCrew(new Shelter.Logic.Crew.CrewMember("c0", "Subject", 3));
            c.Resources.Add(Shelter.Logic.Resources.ResourceKind.LifeSupport, 4000);
            c.Resources.Add(Shelter.Logic.Resources.ResourceKind.Food, 4000);
            for (int i = 0; i < sols; i++) c.Tick();
            return c.CrewById("c0").CumulativeDoseMSv;
        }

        [Test]
        public void PressureMakesFuelCheapOrExpensive()
        {
            // The Sabatier reactor needs CO2, and more pressure means more CO2 per
            // unit volume — less compression for the same methane.
            Assert.That(LandingSites.HellasPlanitia.IsruEfficiency, Is.GreaterThan(1.2));
            Assert.That(LandingSites.TharsisMontes.IsruEfficiency, Is.LessThan(0.8));
        }

        [Test]
        public void DustDevilsCleanThePanelsForFree()
        {
            // Spirit and Opportunity both got unexpected cleaning events that extended
            // those missions by years.
            Assert.That(LandingSites.UtopiaPlanitia.DustDevilChance, Is.GreaterThan(0.0));

            Shelter.Logic.Colony.MarsColony c = new Shelter.Logic.Colony.MarsColony(
                new SeededRandom(4),
                MapGenerator.Generate(new SeededRandom(4), LandingSites.UtopiaPlanitia));
            for (int i = 0; i < 4; i++)
                c.AddModule(new Shelter.Logic.Modules.ModuleInstance("gen" + i,
                    Shelter.Logic.Content.ModuleCatalog.GeneratorT1));

            bool cleaned = false;
            for (int i = 0; i < 400 && !cleaned; i++) cleaned = c.Tick().DustDevilCleaned;

            Assert.That(cleaned, Is.True, "Sooner or later one crosses the array.");
        }

        [Test]
        public void YouCannotSeeTheSkyFromACanyon()
        {
            // Melas gets roughly half the storm warning everyone else does — and a
            // warning you barely get is one you may not act on in time.
            Assert.That(LandingSites.VallesMarineris.StormWarningMultiplier, Is.LessThan(0.6));

            Shelter.Logic.Environment.MarsEnvironment canyon =
                new Shelter.Logic.Environment.MarsEnvironment(new SeededRandom(2))
                { WarningMultiplier = LandingSites.VallesMarineris.StormWarningMultiplier };
            Shelter.Logic.Environment.MarsEnvironment openGround =
                new Shelter.Logic.Environment.MarsEnvironment(new SeededRandom(2));

            canyon.ForceStorm(0.8, 10, warningSols: 6);
            openGround.ForceStorm(0.8, 10, warningSols: 6);

            Assert.That(canyon.StormWarningSols, Is.LessThan(openGround.StormWarningSols));
        }
    }
}
