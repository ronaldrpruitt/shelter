using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Map
{
    /// <summary>
    /// The terrain around the colony, mostly dark.
    ///
    /// THE MAP IS THE GAME'S LENGTH (GAME-PLAN.md §1, governing rule): content comes
    /// from more territory, never from more systems. Everything here is the same
    /// three verbs — detect, survey, exploit — applied to more ground.
    /// </summary>
    public sealed class ColonyMap
    {
        private readonly List<MapSite> _sites = new List<MapSite>();
        private readonly List<MapRegion> _regions = new List<MapRegion>();
        private readonly IRandomSource _rng;

        public ColonyMap(IRandomSource rng)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        public IReadOnlyList<MapSite> Sites { get { return _sites; } }

        /// <summary>Where on Mars this colony is. Drives the terrain and the flavour.</summary>
        public LandingSite Site { get; private set; }

        internal void SetLandingSite(LandingSite site) { Site = site; }

        /// <summary>Named terrain areas. The map has PLACES, not just coordinates.</summary>
        public IReadOnlyList<MapRegion> Regions { get { return _regions; } }

        public void AddRegion(MapRegion region)
        {
            if (region == null) throw new ArgumentNullException(nameof(region));
            if (_regions.Any(r => r.Id == region.Id))
                throw new InvalidOperationException("Duplicate region id: " + region.Id);
            _regions.Add(region);
        }

        public MapRegion RegionById(string id) { return _regions.FirstOrDefault(r => r.Id == id); }

        /// <summary>Sites within one region.</summary>
        public IEnumerable<MapSite> SitesIn(string regionId)
        {
            return _sites.Where(s => s.RegionId == regionId);
        }

        /// <summary>
        /// Regions the player has seen anything in. A region becomes "known" as soon
        /// as one site inside it is detected — which is how the map fills in as
        /// PLACES rather than as scattered dots.
        /// </summary>
        public IEnumerable<MapRegion> KnownRegions
        {
            get
            {
                return _regions.Where(r => _sites.Any(s => s.RegionId == r.Id && s.IsKnown));
            }
        }

        public void Add(MapSite site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            if (_sites.Any(s => s.Id == site.Id))
                throw new InvalidOperationException("Duplicate site id: " + site.Id);
            _sites.Add(site);
        }

        public MapSite ById(string id) { return _sites.FirstOrDefault(s => s.Id == id); }

        /// <summary>Sites the player knows about at all.</summary>
        public IEnumerable<MapSite> Known { get { return _sites.Where(s => s.IsKnown); } }

        /// <summary>Detected but not yet visited — the shortlist a player chooses from.</summary>
        public IEnumerable<MapSite> Candidates
        {
            get { return _sites.Where(s => s.State == MapSiteState.Detected); }
        }

        /// <summary>Surveyed and still unclaimed — ready to build on or salvage.</summary>
        public IEnumerable<MapSite> ReadyToExploit
        {
            get { return _sites.Where(s => s.State == MapSiteState.Surveyed); }
        }

        /// <summary>
        /// What this vehicle can physically get to. Range is the gate, so every
        /// vehicle upgrade visibly enlarges the world.
        /// </summary>
        public IEnumerable<MapSite> ReachableBy(VehicleDefinition vehicle)
        {
            if (vehicle == null) return Enumerable.Empty<MapSite>();
            return _sites.Where(s => vehicle.CanReachSite(s.Ring, s.RequiresFlight));
        }

        /// <summary>
        /// Fraction of the map the player has any knowledge of, 0..1. Fog clearing is
        /// the most reliable pleasure in the genre; this is the number that drives it.
        /// </summary>
        public double ExploredFraction
        {
            get { return _sites.Count == 0 ? 0.0 : (double)_sites.Count(s => s.IsKnown) / _sites.Count; }
        }

        /// <summary>
        /// Remote sensing sweep — comms array, probe, or recovered drone. Detects up
        /// to <paramref name="count"/> hidden sites within <paramref name="maxRing"/>,
        /// nearest first, because signal falls off with distance.
        ///
        /// THE DRONE REVEALS, THE ROVER REACHES: this needs no crew and carries no
        /// risk, so it is a separate progression from vehicle range.
        /// </summary>
        public IReadOnlyList<MapSite> Sweep(int maxRing, int count)
        {
            List<MapSite> found = new List<MapSite>();
            List<MapSite> pool = _sites
                .Where(s => s.State == MapSiteState.Hidden && s.Ring <= maxRing && s.Kind < MapSiteKind.Box)
                .OrderBy(s => s.Ring)
                .ToList();

            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                // Bias toward the nearest ring without being fully deterministic —
                // a sweep should feel like sensing, not like reading a list.
                int span = Math.Min(pool.Count, 3);
                int pick = _rng.NextInt(0, span);
                MapSite site = pool[pick];
                pool.RemoveAt(pick);
                if (site.Detect()) found.Add(site);
            }
            return found;
        }

        /// <summary>
        /// The rival takes the best thing it can still reach. Deposits first, and the
        /// richest of those — losing a site you had surveyed and were saving is the
        /// point. Hesitation has to cost something.
        /// </summary>
        public MapSite RivalClaimNext(int rivalReach)
        {
            MapSite target = _sites
                .Where(s => s.Ring <= rivalReach && s.Kind < MapSiteKind.Box
                            && s.State != MapSiteState.Exploited
                            && s.State != MapSiteState.RivalClaimed)
                .OrderByDescending(s => s.IsDeposit)
                .ThenByDescending(s => s.Yield)
                .FirstOrDefault();

            if (target == null) return null;
            target.RivalClaim();
            return target;
        }

        /// <summary>Sites lost to the rival. The map shrinking is the late-game pressure.</summary>
        public int RivalClaimedCount
        {
            get { return _sites.Count(s => s.State == MapSiteState.RivalClaimed); }
        }
    }
}
