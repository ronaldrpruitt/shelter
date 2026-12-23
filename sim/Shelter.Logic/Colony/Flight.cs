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
        public List<string> Tagged = new List<string>();
    }
}
