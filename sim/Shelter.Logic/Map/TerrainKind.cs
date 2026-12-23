namespace Shelter.Logic.Map
{
    /// <summary>
    /// Martian landform types, using real nomenclature.
    ///
    /// TERRAIN DETERMINES WHAT IS FOUND IN IT. That is what turns the map from a
    /// list of sites into a place: ice sits in crater floors and mid-latitude
    /// glaciers because that is where Mars actually keeps it, lava tubes only exist
    /// in volcanic provinces, and wrecks cluster on low flat plains because that is
    /// the only terrain a lander survives.
    ///
    /// It is also good play. Learning "the canyons have the rare metals" is
    /// knowledge the player builds, which uniform random scatter can never teach.
    /// </summary>
    public enum TerrainKind
    {
        /// <summary>Planitia — low, flat, dust-covered. Thicker air; where landers set down.</summary>
        Plain = 0,

        /// <summary>Terra — ancient cratered highlands. High, rough, heavily impacted.</summary>
        Highland = 1,

        /// <summary>Tharsis-style volcanic province. Basalt flows and LAVA TUBES.</summary>
        VolcanicField = 2,

        /// <summary>Chasma — deep canyon exposing billions of years of layered strata.</summary>
        Canyon = 3,

        /// <summary>Impact basins. Crater floors trap ice; central peaks exhume deep rock.</summary>
        CraterField = 4,

        /// <summary>Mid-latitude ice margin — debris-covered glaciers, confirmed by radar.</summary>
        PolarMargin = 5
    }

    /// <summary>Human-facing descriptions of each terrain, for the map view.</summary>
    public static class TerrainInfo
    {
        public static string NameOf(TerrainKind kind)
        {
            switch (kind)
            {
                case TerrainKind.Plain: return "Planitia";
                case TerrainKind.Highland: return "Terra";
                case TerrainKind.VolcanicField: return "Volcanic Province";
                case TerrainKind.Canyon: return "Chasma";
                case TerrainKind.CraterField: return "Impact Basin";
                case TerrainKind.PolarMargin: return "Ice Margin";
                default: return "Unknown";
            }
        }

        public static string DescriptionOf(TerrainKind kind)
        {
            switch (kind)
            {
                case TerrainKind.Plain:
                    return "Low, flat, deep in dust. The thicker air here is why landers come down on it.";
                case TerrainKind.Highland:
                    return "Ancient cratered upland. Rough going, and the rock is four billion years old.";
                case TerrainKind.VolcanicField:
                    return "Old basalt flows. Where the lava drained, it left tubes.";
                case TerrainKind.Canyon:
                    return "Layered strata cut kilometres deep. The planet's history, exposed.";
                case TerrainKind.CraterField:
                    return "Impact basins. Their floors hold ice; their central peaks hold what was buried.";
                case TerrainKind.PolarMargin:
                    return "Debris-covered glaciers. Radar says there is more ice below than above.";
                default: return "";
            }
        }
    }
}
