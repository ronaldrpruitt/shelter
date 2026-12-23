using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Environment;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// The whole simulation. Pure C# — no rendering, no I/O, no statics.
    ///
    /// That constraint is what lets the economy be balanced OFFLINE: a test can run
    /// ten thousand sols headlessly and assert the colony neither death-spirals nor
    /// trivially solves itself. Balance stops being a vibe. See GAME-PLAN.md §5.
    ///
    /// This file holds what the colony IS. What it does is split by subject over the
    /// other MarsColony.*.cs files; <see cref="Tick"/> is the place to start reading.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>Radians, as rounded as the first saved map had them. Changing it moves everything.</summary>
        private const double FullCircle = 6.28318;

        private readonly List<ModuleInstance> _modules = new List<ModuleInstance>();
        private readonly List<OutpostInstance> _outposts = new List<OutpostInstance>();
        private readonly List<CrewMember> _crew = new List<CrewMember>();
        private readonly IRandomSource _rng;

        private int _consecutiveLifeSupportShortfalls;
        private int _consecutiveFoodShortfalls;
        private double _dust;
        private readonly List<ConstructionProject> _building = new List<ConstructionProject>();
        private readonly Dictionary<string, ModuleDefinition> _pending =
            new Dictionary<string, ModuleDefinition>();
        private readonly Dictionary<string, OutpostDefinition> _pendingOutposts =
            new Dictionary<string, OutpostDefinition>();

        public MarsColony(IRandomSource rng, ColonyMap map = null)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            Resources = new ResourcePool();
            Vehicle = VehicleCatalog.Eva;
            Map = map ?? new ColonyMap(_rng);
            Weather = new MarsEnvironment(_rng);
            if (Map.Site != null)
            {
                Weather.StormFrequencyMultiplier = Map.Site.StormMultiplier;
                Weather.WarningMultiplier = Map.Site.StormWarningMultiplier;
            }
            Sol = 0;
        }

        /// <summary>The terrain around the colony. Where the game's length lives.</summary>
        public ColonyMap Map { get; }

        /// <summary>
        /// Where the colony is in its life. Starts in BLACKOUT: landed, cut off, and
        /// on its own until a signal reaches Earth.
        /// </summary>
        public MissionPhase Phase { get; private set; } = MissionPhase.Blackout;

        /// <summary>
        /// True while nobody on Earth knows the landing was survived.
        ///
        /// MECHANICALLY REAL, not narrative dressing: no supply pods, no crew
        /// requests, no help of any kind. Whatever came down with you is all there is.
        /// </summary>
        public bool IsCutOff { get { return Phase == MissionPhase.Blackout; } }

        /// <summary>Conditions outside. Not decoration — see <see cref="MarsEnvironment"/>.</summary>
        public MarsEnvironment Weather { get; }

        /// <summary>Sols elapsed since landing.</summary>
        public int Sol { get; private set; }

        /// <summary>Restores the sol counter when loading a save. Not for gameplay use.</summary>
        public void SetSol(int sol)
        {
            if (sol < 0) throw new ArgumentOutOfRangeException(nameof(sol));
            Sol = sol;
        }

        public ResourcePool Resources { get; }

        /// <summary>Best transport currently available. Gates deployment range.</summary>
        public VehicleDefinition Vehicle { get; private set; }

        public IReadOnlyList<ModuleInstance> Modules { get { return _modules; } }
        public IReadOnlyList<OutpostInstance> Outposts { get { return _outposts; } }
        public IReadOnlyList<CrewMember> Crew { get { return _crew; } }

        /// <summary>Crew who are alive, in any status.</summary>
        public IEnumerable<CrewMember> LivingCrew
        {
            get { return _crew.Where(c => c.Status != CrewStatus.Dead); }
        }

        public void AddModule(ModuleInstance module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            if (_modules.Any(m => m.Id == module.Id))
                throw new InvalidOperationException("Duplicate module id: " + module.Id);
            _modules.Add(module);
            RecomputeCapacities();
        }

        /// <summary>
        /// Builds a remote site. Outposts are how the colony stops depending on hauled
        /// resupply — an ice mine reverses the water countdown, an ore mine ends the
        /// materials drain. Neither is manufacturing: the resource still comes from
        /// outside, you have simply industrialised the trip.
        /// </summary>
        public void AddOutpost(OutpostInstance outpost)
        {
            if (outpost == null) throw new ArgumentNullException(nameof(outpost));
            if (_outposts.Any(o => o.Id == outpost.Id))
                throw new InvalidOperationException("Duplicate outpost id: " + outpost.Id);
            _outposts.Add(outpost);
            RecomputeCapacities();
        }

        public OutpostInstance OutpostById(string id) { return _outposts.FirstOrDefault(o => o.Id == id); }

        public void AddCrew(CrewMember member)
        {
            if (member == null) throw new ArgumentNullException(nameof(member));
            if (_crew.Any(c => c.Id == member.Id))
                throw new InvalidOperationException("Duplicate crew id: " + member.Id);
            _crew.Add(member);
        }

        public ModuleInstance ModuleById(string id) { return _modules.FirstOrDefault(m => m.Id == id); }
        public CrewMember CrewById(string id) { return _crew.FirstOrDefault(c => c.Id == id); }

        private IEnumerable<ModuleInstance> WorkingModules(ModuleType type)
        {
            return _modules.Where(m => m.Definition.Type == type && m.IsOperational);
        }

        /// <summary>The best working building of a kind, or zero without one.</summary>
        public int BestTier(ModuleType type)
        {
            return WorkingModules(type).Select(m => m.Definition.Tier).DefaultIfEmpty(0).Max();
        }

        /// <summary>The people behind the ids. Ids nobody answers to are left out.</summary>
        private List<CrewMember> KnownAmong(IEnumerable<string> crewIds)
        {
            return (crewIds ?? Enumerable.Empty<string>()).Select(CrewById).Where(c => c != null).ToList();
        }

        /// <summary>The people behind the ids who are still alive.</summary>
        private List<CrewMember> AliveAmong(IEnumerable<string> crewIds)
        {
            return KnownAmong(crewIds).Where(c => c.Status != CrewStatus.Dead).ToList();
        }

        /// <summary>"Ana, Ben and Cem".</summary>
        private static string NamesOf(IEnumerable<CrewMember> team)
        {
            List<string> names = team.Select(c => c.Name).ToList();
            if (names.Count < 2) return names.FirstOrDefault() ?? "";
            return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[names.Count - 1];
        }

        /// <summary>
        /// Puts back the colony-level state that is not implied by its modules and crew.
        ///
        /// FOR PERSISTENCE ONLY. Every value here was silently reset to its default on load
        /// before this existed, and each one was quietly exploitable or broken:
        ///
        /// - <paramref name="phase"/>: the colony forgot it had ever reached Earth, which
        ///   re-blocked supply drops and crew requests permanently.
        /// - <paramref name="dust"/>: reloading gave the solar arrays a free full clean. On
        ///   a phone, which backgrounds constantly, that removes the dust mechanic entirely.
        /// - the shortfall counters: these are the death clock. Resetting them on load means
        ///   a player one sol from starvation could reload and be safe again.
        /// </summary>
        public void RestoreColonyState(MissionPhase phase, double dust,
            int lifeSupportShortfalls, int foodShortfalls,
            int arrivals, int drops)
        {
            Phase = phase;
            _dust = dust < 0.0 ? 0.0 : dust > 1.0 ? 1.0 : dust;
            _consecutiveLifeSupportShortfalls = lifeSupportShortfalls;
            _consecutiveFoodShortfalls = foodShortfalls;
            _arrivals = arrivals;
            _drops = drops;
        }

        /// <summary>Consecutive sols without life support. Persistence reads this.</summary>
        public int ConsecutiveLifeSupportShortfalls { get { return _consecutiveLifeSupportShortfalls; } }

        /// <summary>Consecutive sols without food. Persistence reads this.</summary>
        public int ConsecutiveFoodShortfalls { get { return _consecutiveFoodShortfalls; } }

        /// <summary>People who have moved in since landing. Persistence reads this.</summary>
        public int ArrivalsSoFar { get { return _arrivals; } }

        /// <summary>Supply drops already sent. Persistence reads this.</summary>
        public int DropsSoFar { get { return _drops; } }
    }
}
