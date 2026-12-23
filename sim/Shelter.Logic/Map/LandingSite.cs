using System.Collections.Generic;

namespace Shelter.Logic.Map
{
    /// <summary>
    /// Where on Mars the colony actually is.
    ///
    /// REAL PLACES, AND THE SCALE IS WHY THIS EXISTS. The map covers roughly 250 km.
    /// Valles Marineris is 4,000 km long; Olympus Mons is 600 km across and some
    /// 1,600 km from the canyon. No colony reaches all of them, so scattering
    /// landmarks across one local map would be a lie.
    ///
    /// Instead you pick a real region and the local terrain follows from it. Each
    /// start plays differently because the geology genuinely differs — replayability
    /// out of a data table rather than a system.
    /// </summary>
    public sealed class LandingSite
    {
        public LandingSite(
            string id, string name, string blurb,
            double elevationKm,
            IDictionary<TerrainKind, double> terrainWeights,
            string landmark,
            double solarMultiplier = 1.0,
            double dustMultiplier = 1.0,
            double stormMultiplier = 1.0,
            double yieldMultiplier = 1.0,
            int supplyDropRingBonus = 0,
            double surfacePressurePa = 610.0,
            double dustDevilChance = 0.0,
            double stormWarningMultiplier = 1.0,
            string advantage = "", string cost = "",
            double waterLossMultiplier = 1.0,
            int defence = 0, double buildEffort = 1.0)
        {
            Id = id;
            Name = name;
            Blurb = blurb;
            ElevationKm = elevationKm;
            TerrainWeights = new Dictionary<TerrainKind, double>(terrainWeights);
            Landmark = landmark;
            SolarMultiplier = solarMultiplier;
            DustMultiplier = dustMultiplier;
            StormMultiplier = stormMultiplier;
            YieldMultiplier = yieldMultiplier;
            SupplyDropRingBonus = supplyDropRingBonus;
            SurfacePressurePa = surfacePressurePa;
            DustDevilChance = dustDevilChance;
            StormWarningMultiplier = stormWarningMultiplier;
            Advantage = advantage;
            Cost = cost;
            WaterLossMultiplier = waterLossMultiplier;
            Defence = defence; BuildEffort = buildEffort;
        }

        /// <summary>0 open ground .. 3 a fortress. Rough country is hard to live in and hard to attack.</summary>
        public int Defence { get; }

        /// <summary>Work to put up a building here, against flat ground.</summary>
        public double BuildEffort { get; }

        public string Id { get; }
        public string Name { get; }
        public string Blurb { get; }

        /// <summary>
        /// Elevation relative to the Mars datum, km. LOW IS GOOD: more atmosphere
        /// overhead means better aerobraking and a gentler descent, which is precisely
        /// why real missions favour the northern lowlands and Hellas.
        /// </summary>
        public double ElevationKm { get; }

        /// <summary>What terrain this region tends to produce.</summary>
        public Dictionary<TerrainKind, double> TerrainWeights { get; }

        /// <summary>The named feature on the horizon. Flavour, and orientation.</summary>
        public string Landmark { get; }

        /// <summary>
        /// Solar yield relative to the datum. Altitude means LESS air overhead to
        /// scatter and absorb sunlight, so Tharsis actually collects more; high
        /// latitude means a lower sun angle, so the northern plains collect less.
        /// </summary>
        public double SolarMultiplier { get; }

        /// <summary>
        /// How readily dust settles here. A deep basin is a dust trap — Hellas
        /// collects what the rest of the hemisphere throws up.
        /// </summary>
        public double DustMultiplier { get; }

        /// <summary>Regional storm frequency. The southern basins are where they start.</summary>
        public double StormMultiplier { get; }

        /// <summary>
        /// How rich the local rock is. Canyon country exposes deep strata; a
        /// sedimentary basin has its useful minerals buried under kilometres of fill.
        /// </summary>
        public double YieldMultiplier { get; }

        /// <summary>
        /// Extra rings out that Earth's supply pods come down.
        ///
        /// Landing a pod accurately needs atmosphere to brake against and open ground
        /// to hit. Thin air over Tharsis and broken canyon country both push the
        /// landing ellipse outward, so aid arrives FURTHER AWAY and costs more to
        /// fetch. Hellas, with the thickest air on the planet, gets the tightest drops.
        /// </summary>
        public int SupplyDropRingBonus { get; }

        /// <summary>
        /// Surface atmospheric pressure, pascals. Mars averages about 610; HELLAS IS
        /// THE HIGHEST ON THE PLANET at roughly 1155, which is the one place where
        /// liquid water is briefly stable. Tharsis, six kilometres up, sees a third
        /// of that.
        ///
        /// One number doing two jobs — see <see cref="RadiationShielding"/> and
        /// <see cref="IsruEfficiency"/>.
        /// </summary>
        public double SurfacePressurePa { get; }

        /// <summary>
        /// Dose relative to the Martian average. AIR IS SHIELDING: twice the
        /// atmospheric column overhead is measurably less radiation reaching the
        /// ground. Crew in Hellas age slower than crew on Tharsis, which is a serious
        /// hidden advantage for the dust trap and a hidden cost for the sunny flank.
        /// </summary>
        public double RadiationShielding
        {
            get { return System.Math.Max(0.55, System.Math.Min(1.35, 610.0 / SurfacePressurePa)); }
        }

        /// <summary>
        /// Sabatier throughput relative to average. The reactor needs CO2, and more
        /// pressure means more CO2 per unit volume — so less compression work for the
        /// same methane. Cheap fuel down in the basin, expensive fuel up the mountain.
        /// </summary>
        public double IsruEfficiency
        {
            get { return System.Math.Max(0.6, System.Math.Min(1.5, SurfacePressurePa / 610.0)); }
        }

        /// <summary>
        /// Per-sol chance a dust devil crosses the array and CLEANS IT, for free.
        ///
        /// Not invented: both Spirit and Opportunity received unexpected "cleaning
        /// events" from passing dust devils, and they extended those missions by
        /// years. Some regions get far more of them than others.
        /// </summary>
        public double DustDevilChance { get; }

        /// <summary>
        /// How fast the water loop leaks here. "No ice, every drop is hauled" was only ever a
        /// line on the landing card: the site started with the same water as any other and
        /// could sit untouched for 150 sols without losing any.
        /// </summary>
        public double WaterLossMultiplier { get; }

        /// <summary>
        /// How much of the normal storm warning this site gets. YOU CANNOT SEE THE SKY
        /// FROM THE BOTTOM OF A CANYON — Melas gets roughly half the notice everyone
        /// else does, which turns its isolation into real tension.
        /// </summary>
        public double StormWarningMultiplier { get; }

        /// <summary>One line on what this site gives you.</summary>
        public string Advantage { get; }

        /// <summary>One line on what it takes. EVERY SITE TAKES SOMETHING.</summary>
        public string Cost { get; }

        /// <summary>
        /// Landing difficulty from elevation alone. Thin air over Tharsis is a real
        /// problem — there is less atmosphere to slow you down.
        /// </summary>
        public double DescentRisk
        {
            get { return System.Math.Max(0.0, (ElevationKm + 8.0) / 30.0); }
        }
    }

    /// <summary>The available starts. Content, not code.</summary>
    public static class LandingSites
    {
        private static Dictionary<TerrainKind, double> W(
            double plain, double highland, double volcanic, double canyon, double crater, double ice)
        {
            return new Dictionary<TerrainKind, double>
            {
                { TerrainKind.Plain, plain },
                { TerrainKind.Highland, highland },
                { TerrainKind.VolcanicField, volcanic },
                { TerrainKind.Canyon, canyon },
                { TerrainKind.CraterField, crater },
                { TerrainKind.PolarMargin, ice }
            };
        }

        /// <summary>
        /// The northern lowlands. Salvage and safe landings — but weak sun and poor rock.
        /// </summary>
        public static readonly LandingSite UtopiaPlanitia = new LandingSite(
            "utopia", "Utopia Planitia",
            "The northern lowlands. Flat, low, and buried in dust — which is why almost " +
            "everything humanity has landed on Mars came down somewhere like here. " +
            "Thick air, easy ground to build on, and a great deal of old hardware.",
            elevationKm: -4.5,
            W(plain: 0.50, highland: 0.10, volcanic: 0.04, canyon: 0.02, crater: 0.22, ice: 0.12),
            landmark: "Viking 2's descent stage, somewhere out east",
            // High latitude: a low sun angle all year. It is a sedimentary basin, so
            // the useful rock is buried under kilometres of fill.
            solarMultiplier: 0.82, dustMultiplier: 1.05, stormMultiplier: 0.9,
            yieldMultiplier: 0.85, supplyDropRingBonus: 0,
            surfacePressurePa: 700, dustDevilChance: 0.055, stormWarningMultiplier: 1.0,
            advantage: "Salvage everywhere, gentle landings, flat ground to build on, " +
                       "and Earth can put a pod almost on your doorstep.",
            cost: "Weak sun this far north, and the minerals are buried. Salvage carries " +
                  "you early, then stops.");

        /// <summary>
        /// The deepest ground on Mars. Gentlest landings and ice — and a dust trap.
        /// </summary>
        public static readonly LandingSite HellasPlanitia = new LandingSite(
            "hellas", "Hellas Planitia",
            "The floor of the largest impact basin on the planet and the lowest ground on " +
            "Mars — the thickest atmosphere anywhere, and the gentlest descent you will get. " +
            "Ice collects down here.",
            elevationKm: -7.2,
            W(plain: 0.22, highland: 0.10, volcanic: 0.04, canyon: 0.06, crater: 0.36, ice: 0.22),
            landmark: "the basin rim, two thousand kilometres around",
            // SO DOES DUST. Hellas is a basin in the southern hemisphere: it collects
            // what the rest of the hemisphere throws up, and the great storms start here.
            solarMultiplier: 0.90, dustMultiplier: 1.55, stormMultiplier: 1.7,
            yieldMultiplier: 1.0, supplyDropRingBonus: 0,
            surfacePressurePa: 1155, dustDevilChance: 0.02, stormWarningMultiplier: 1.15,
            advantage: "Safest landings on Mars, ice in the basin floor, and the " +
                       "thickest air anywhere means the tightest supply drops.",
            cost: "A dust trap in storm country. Your panels will never be clean, and " +
                  "the big storms start here.",
            defence: 1);

        /// <summary>
        /// The great canyon. Rare metals and science — reachable only by air.
        /// </summary>
        public static readonly LandingSite VallesMarineris = new LandingSite(
            "valles", "Valles Marineris — Melas Chasma",
            "A canyon four thousand kilometres long and seven deep, with three billion " +
            "years of stratigraphy cut open along its walls. The science is extraordinary. " +
            "Getting anywhere is the problem.",
            elevationKm: -3.0,
            W(plain: 0.10, highland: 0.14, volcanic: 0.08, canyon: 0.50, crater: 0.12, ice: 0.06),
            landmark: "the north wall, five kilometres of it, straight up",
            // Canyon walls take hours out of every day, and everything worth reaching
            // is over a cliff — so the hopper is not a luxury, it is the whole
            // transport plan, and it burns fuel you have to make.
            solarMultiplier: 0.78, dustMultiplier: 0.85, stormMultiplier: 0.85,
            yieldMultiplier: 1.35, supplyDropRingBonus: 1,
            surfacePressurePa: 800, dustDevilChance: 0.01, stormWarningMultiplier: 0.45,
            advantage: "The richest rock on the planet, cut open and waiting — every " +
                       "seam here pays a third more than it would anywhere else.",
            cost: "Walls shadow the panels, almost nothing is reachable by wheel, and " +
                  "broken ground pushes Earth's pods a ring further out. You will live " +
                  "on the hopper, and the hopper lives on fuel.",
            defence: 3, buildEffort: 1.2);

        /// <summary>
        /// Tharsis. The best sun and free radiation shielding — and no water.
        /// </summary>
        public static readonly LandingSite TharsisMontes = new LandingSite(
            "tharsis", "Tharsis Montes — Pavonis flank",
            "A volcanic province the size of North America, standing kilometres above the " +
            "datum. Where the lava drained it left tubes, and a lava tube is radiation " +
            "shielding you do not have to build.",
            elevationKm: 6.5,
            W(plain: 0.12, highland: 0.14, volcanic: 0.56, canyon: 0.10, crater: 0.06, ice: 0.02),
            landmark: "Olympus Mons on the horizon, twenty-two kilometres high",
            // Six kilometres up there is far less air to scatter the light, so the
            // panels do better than anywhere else — and far less air to slow a descent.
            // It is also high, equatorial and bone dry.
            solarMultiplier: 1.22, dustMultiplier: 0.75, stormMultiplier: 0.7,
            yieldMultiplier: 1.1, supplyDropRingBonus: 2,
            surfacePressurePa: 300, dustDevilChance: 0.035, stormWarningMultiplier: 1.25,
            advantage: "The best sunlight on Mars, panels that stay clean, and lava " +
                       "tubes — radiation shielding you do not have to build.",
            cost: "No ice up here at all; every drop is hauled or found. And there is " +
                  "so little air to brake against that landings are dangerous and " +
                  "Earth's pods come down two rings out.",
            waterLossMultiplier: 1.11, defence: 2, buildEffort: 1.1);

        public static IReadOnlyList<LandingSite> All
        {
            get { return new[] { UtopiaPlanitia, HellasPlanitia, VallesMarineris, TharsisMontes }; }
        }

        public static LandingSite ById(string id)
        {
            foreach (LandingSite site in All)
                if (site.Id == id) return site;
            return UtopiaPlanitia;
        }
    }
}
