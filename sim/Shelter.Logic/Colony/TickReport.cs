using System.Collections.Generic;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Everything that happened in one sol.
    ///
    /// The tick returns a report rather than mutating a log or raising events, so
    /// the simulation stays pure and testable: a test asserts on the returned value,
    /// and the UI renders it. See GAME-PLAN.md §5.
    /// </summary>
    public sealed class TickReport
    {
        public int Sol { get; internal set; }

        /// <summary>Produced this sol, by resource, before storage clamping.</summary>
        public Dictionary<ResourceKind, double> Produced { get; } = new Dictionary<ResourceKind, double>();

        /// <summary>Consumed this sol, by resource.</summary>
        public Dictionary<ResourceKind, double> Consumed { get; } = new Dictionary<ResourceKind, double>();

        /// <summary>Demand that could NOT be met, by resource. Empty means a good sol.</summary>
        public Dictionary<ResourceKind, double> Shortfalls { get; } = new Dictionary<ResourceKind, double>();

        /// <summary>Produced but discarded because storage was full — a signal to build capacity.</summary>
        public Dictionary<ResourceKind, double> Wasted { get; } = new Dictionary<ResourceKind, double>();

        /// <summary>Ids of modules that failed THIS sol. Acute events, not decay.</summary>
        public List<string> ModulesFailed { get; } = new List<string>();

        /// <summary>Modules the maintenance crew put back online this sol, unasked.</summary>
        public List<string> ModulesRepaired { get; } = new List<string>();

        /// <summary>Crew whose status worsened this sol, with the new status.</summary>
        public List<string> CrewStatusChanges { get; } = new List<string>();

        /// <summary>Crew who died this sol, with the cause.</summary>
        public List<string> Deaths { get; } = new List<string>();

        /// <summary>
        /// What the loop recovered. Not macabre — the colony is closed-loop, and a
        /// closed loop that made an exception would not be closed.
        /// </summary>
        public List<string> Reclaimed { get; } = new List<string>();

        /// <summary>
        /// Fraction of power demand that could be met, 0..1. Below 1 means every
        /// powered module ran degraded this sol.
        /// </summary>
        public double PowerSatisfaction { get; internal set; } = 1.0;

        /// <summary>Water the colony has committed to circulation this sol.</summary>
        public double WaterFootprint { get; internal set; }

        /// <summary>
        /// Held water as a fraction of committed footprint, 0..1. Below 1 means the
        /// colony has built more than its water reserve can fill — the classic
        /// over-expansion failure.
        /// </summary>
        public double WaterSatisfaction { get; internal set; } = 1.0;

        /// <summary>Mean surface temperature this sol, Celsius.</summary>
        public double TemperatureC { get; internal set; }

        /// <summary>Short weather state for the HUD — "clear", "STORM INBOUND 4 sols".</summary>
        public string Conditions { get; internal set; }

        /// <summary>
        /// True on the sol the signal first reached Earth. The single biggest beat in
        /// the opening — everything changes at once.
        /// </summary>
        public bool ContactEstablished { get; internal set; }

        /// <summary>An Earth pod came down this sol, if one did.</summary>
        public string SupplyDropLanded { get; internal set; }

        /// <summary>Module finished building this sol, if any.</summary>
        public string ConstructionCompleted { get; internal set; }

        /// <summary>Dust on the arrays, 0..1. Cleared only by technicians.</summary>
        public double Dust { get; internal set; }

        /// <summary>Fraction of rated solar output achievable through the dust.</summary>
        public double SolarEfficiency { get; internal set; } = 1.0;

        /// <summary>True when a passing dust devil scoured the panels clean, for free.</summary>
        public bool DustDevilCleaned { get; internal set; }

        /// <summary>Site the rival claimed this sol, if any. The world closing in.</summary>
        public string RivalClaimed { get; internal set; }

        /// <summary>Who claimed it, or null when it is nobody you know.</summary>
        public string ClaimedBy { get; internal set; }

        /// <summary>What a drone has just identified.</summary>
        public MapSite DroneFound { get; internal set; }

        private readonly List<DeploymentOutcome> _tripsHome = new List<DeploymentOutcome>();

        /// <summary>What each team that came home this sol brought.</summary>
        public IReadOnlyList<DeploymentOutcome> TripsHome { get { return _tripsHome; } }
        internal void AddTripHome(DeploymentOutcome outcome) { _tripsHome.Add(outcome); }

        /// <summary>People who went up a level this sol.</summary>
        public List<Promotion> Promotions { get; } = new List<Promotion>();

        /// <summary>Raids, missions and what came of them.</summary>
        public List<News> News { get; } = new List<News>();

        internal void AddNews(string kind, string text)
        {
            News.Add(new News(kind, text));
        }

        /// <summary>True when nothing went wrong — useful for fast-forwarding quiet sols.</summary>
        public bool IsQuiet
        {
            get
            {
                return Shortfalls.Count == 0
                       && ModulesFailed.Count == 0
                       && Deaths.Count == 0
                       && RivalClaimed == null
                       && CrewStatusChanges.Count == 0;
            }
        }
    }
}
