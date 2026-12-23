using System;

namespace Shelter.Logic.Map
{
    /// <summary>
    /// A named area of terrain holding several sites.
    ///
    /// Regions exist so the map has PLACES rather than coordinates. "We found the
    /// ice in Acidalia" is a thing a player remembers; "site s17" is not.
    /// </summary>
    public sealed class MapRegion
    {
        public MapRegion(string id, string name, TerrainKind terrain, double x, double y, int ring)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Id required.", nameof(id));
            Id = id;
            Name = name;
            Terrain = terrain;
            X = x;
            Y = y;
            Ring = ring;
        }

        public string Id { get; }

        /// <summary>Real Martian naming convention — "Acidalia Planitia", "Cerberus Fossae".</summary>
        public string Name { get; }

        public TerrainKind Terrain { get; }

        /// <summary>Position relative to the colony at the origin. Kilometres, notionally.</summary>
        public double X { get; }
        public double Y { get; }

        /// <summary>Distance band. Gates which vehicle can get here.</summary>
        public int Ring { get; }

        public override string ToString()
        {
            return Name + " (" + TerrainInfo.NameOf(Terrain) + ", ring " + Ring + ")";
        }
    }
}
