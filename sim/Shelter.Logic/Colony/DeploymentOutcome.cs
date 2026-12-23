using System.Collections.Generic;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>What a returning deployment actually delivered to the colony.</summary>
    public sealed class DeploymentOutcome
    {
        public MapSite Site { get; internal set; }

        /// <summary>Resources that made it into storage.</summary>
        public Dictionary<ResourceKind, double> Banked { get; } = new Dictionary<ResourceKind, double>();

        /// <summary>Haul that did not fit — a signal to build capacity before the next trip.</summary>
        public double WastedForLackOfStorage { get; internal set; }

        /// <summary>Crew hurt out there, by name. They will be off duty for sols.</summary>
        /// <summary>True when a pod or cache was loaded up and brought home.</summary>
        public bool Cargo { get; internal set; }
        public List<Shelter.Logic.Crew.Promotion> Promotions { get; } = new List<Shelter.Logic.Crew.Promotion>();

        /// <summary>People, boxes and views worth telling the player about, each a whole sentence.</summary>
        public List<string> Found { get; } = new List<string>();

        public List<string> Injured { get; } = new List<string>();

        /// <summary>True when the target went from a guess to a fact you can build on.</summary>
        public bool Surveyed { get; internal set; }

        /// <summary>True when they ran out of oxygen and came home with nothing.</summary>
        public bool Lost { get; internal set; }
    }
}
