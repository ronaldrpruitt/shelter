namespace Shelter.Logic.Presentation
{
    /// <summary>
    /// A named stretch of ground — "Cerberus Fossae", "the Ashfall", a crater field — with
    /// somewhere to draw it and something to draw it as.
    ///
    /// THE MAP HAD NO GROUND. Until this existed the view could draw markers and reach
    /// circles and nothing else, so it read as icons floating in black rather than a place.
    /// Terrain is not decoration either: canyon floor is flight-only, and a rover sent to
    /// one is refused. A map that cannot show you why somewhere is unreachable is asking the
    /// player to memorise it instead.
    ///
    /// POSITIONED FROM ITS OWN MARKERS, not from the region's true coordinates. Sites are
    /// laid out by RING and then de-overlapped, so a patch drawn at the region's real
    /// position would sit somewhere its own sites are not.
    /// </summary>
    public sealed class MapTerrainPatch
    {
        public string RegionId { get; set; }

        /// <summary>What the crew call it. Null until something in it has been found.</summary>
        public string Name { get; set; }

        public MapTerrainKind Terrain { get; set; }

        /// <summary>Centre, in the same normalised -1..1 space as <see cref="MapMarker"/>.</summary>
        public double X { get; set; }
        public double Y { get; set; }

        /// <summary>
        /// How far its markers spread from that centre, normalised. A floor is applied so a
        /// region with a single known site still has an area rather than a point.
        /// </summary>
        public double Radius { get; set; }

        /// <summary>How many of its sites the player has found. Drives how solidly to draw it.</summary>
        public int KnownSiteCount { get; set; }

        /// <summary>
        /// Where to put the name, normalised, or null when it could not be placed without
        /// colliding with another name.
        ///
        /// A CHART DOES NOT LABEL EVERY SCRAP OF GROUND. Overlapping names are worse than
        /// absent ones — two names on top of each other are both unreadable, where one name
        /// and one unlabelled patch still tells you something. Best-known ground is named
        /// first; whatever cannot fit is left for the detail panel.
        /// </summary>
        public double? LabelX { get; set; }
        public double? LabelY { get; set; }

        /// <summary>
        /// True when a rover cannot enter this ground at all. The single most important
        /// thing terrain says, and currently invisible on the map.
        /// </summary>
        public bool FlightOnly { get; set; }
    }

    /// <summary>
    /// Ground types, mirrored into the presentation layer so the view never reaches into
    /// the map model. Ordered roughly by how hard the going is.
    /// </summary>
    public enum MapTerrainKind
    {
        Plain = 0,
        Highland = 1,
        CraterField = 2,
        VolcanicField = 3,
        Canyon = 4,
        PolarMargin = 5
    }
}
