using System.Collections.Generic;

namespace Shelter.Logic.Colony
{
    /// <summary>A drone with the player at the stick. Positions are map positions, the base at 0,0 and the rim at 1.</summary>
    public sealed class Flight
    {
        public double X, Y, Battery, Full, Hull = 1.0;
        public bool Down;
        public string Why;
        public int Missiles;
        public bool HasFired;
        /// <summary>Ids of the colonies it shot at.</summary>
        public HashSet<string> Attacked = new HashSet<string>();
        /// <summary>Those of them that did not see it coming.</summary>
        public HashSet<string> Surprised = new HashSet<string>();
        public List<string> Tagged = new List<string>();
    }
}
