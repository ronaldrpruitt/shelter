using System.Collections.Generic;

namespace Shelter.Logic.Conflict
{
    /// <summary>What a colony has put away for its friends, and what you know of its taste.</summary>
    public sealed partial class Rival
    {
        /// <summary>The few luxuries they have left to sell, by id.</summary>
        public List<string> Cellar { get; } = new List<string>();

        /// <summary>When they find another one to part with.</summary>
        public int NextCellarSol { get; internal set; }

        /// <summary>One bit for each kind of luxury you have sent them.</summary>
        public int Tasted { get; internal set; }

        /// <summary>One bit for each discovery you have shared with them.</summary>
        public int Taught { get; internal set; }
    }
}
