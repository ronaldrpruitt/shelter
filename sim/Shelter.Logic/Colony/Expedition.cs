using System.Collections.Generic;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    public enum ExpeditionPhase { Outbound = 0, Arrived = 1, Homebound = 2 }

    /// <summary>
    /// A team away in the vehicle while the base carries on.
    ///
    /// NOBODY IS ASKED ANYTHING ON THE WAY. The player sends people; they do what they think is
    /// best; and when they are home the player learns who was hurt, what they carried and what
    /// they found. Choosing between percentages every trip was tiring (asked for, 2026-12-22).
    /// </summary>
    public sealed class Expedition
    {
        public string SiteId;
        public List<string> CrewIds = new List<string>();

        /// <summary>The ones who went to keep the others safe. Also in <see cref="CrewIds"/>.</summary>
        public List<string> GuardIds = new List<string>();

        /// <summary>Whether somebody attacked them, and how it went. Null when nobody did.</summary>
        public string Trouble;
        public ExpeditionPhase Phase;

        /// <summary>Sol the current leg ends: arriving, or home.</summary>
        public int DueSol;
        public int LegSols = 1;

        /// <summary>They all have jetpacks, and left the vehicle at home.</summary>
        public bool ByJet;

        /// <summary>Called back before they got there.</summary>
        public bool Recalled;

        // What they are bringing back, once they have turned for home.
        public Dictionary<ResourceKind, double> Haul = new Dictionary<ResourceKind, double>();
        public List<string> Injured = new List<string>();
        public double Dose;
        public bool Lost;
    }
}
