namespace Shelter.Logic.Presentation
{
    /// <summary>
    /// One thing to draw on the map screen, already resolved into what the player should
    /// see. The view places it and picks a sprite; it decides nothing.
    ///
    /// Positions are NORMALISED to -1..1 with the colony at the origin, so the same
    /// markers work on any screen size, in any aspect ratio, and in a unit test with no
    /// renderer at all.
    /// </summary>
    public sealed class MapMarker
    {
        public string SiteId { get; set; }

        /// <summary>What to print. Already redacted for unsurveyed sites.</summary>
        public string Label { get; set; }

        /// <summary>-1..1, colony at 0. Multiply by the map widget's half-extent.</summary>
        public double X { get; set; }
        public double Y { get; set; }

        /// <summary>Which concentric ring this sits in. Drives distance readouts.</summary>
        public int Ring { get; set; }

        public MapMarkerKind Kind { get; set; }
        public MapMarkerState State { get; set; }

        /// <summary>
        /// Can the crew actually get there right now, accounting for network reach, the
        /// vehicle's range, AND whether the terrain demands flight. A canyon floor one
        /// ring out is unreachable to a rover however close it looks, which is exactly
        /// the kind of thing a player will misread off a map unless it is stated.
        /// </summary>
        public bool Reachable { get; set; }

        /// <summary>Why not, in words, when <see cref="Reachable"/> is false.</summary>
        public string Unreachable { get; set; }

        /// <summary>Terrain word for the detail panel ("canyon floor", "crater field").</summary>
        public string Terrain { get; set; }

        /// <summary>Richness, 0 when the site has not been surveyed yet.</summary>
        public double KnownYield { get; set; }
    }

    /// <summary>
    /// What the marker is, for icon selection. Mirrors MapSiteKind but lives in the
    /// presentation layer so the view never has to reach into the map model.
    /// </summary>
    public enum MapMarkerKind
    {
        Ice = 0,
        Ore = 1,
        RareMetals = 2,
        Wreck = 3,
        LavaTube = 4,
        Anomaly = 5,
        Signal = 6,
        SupplyDrop = 7,
        Cache = 8,
        HighGround = 9,
        Unknown = 10,
        Box = 11,
        Settlement = 12,
        Spot = 13
    }

    /// <summary>How much the player knows, which is how boldly it should be drawn.</summary>
    public enum MapMarkerState
    {
        /// <summary>Swept and pinged, contents unknown. Draw it as a rumour.</summary>
        Detected = 0,

        /// <summary>Visited. Yield and contents are known.</summary>
        Surveyed = 1,

        /// <summary>We have an installation on it.</summary>
        Exploited = 2,

        /// <summary>Somebody else got there first.</summary>
        RivalClaimed = 3
    }
}
