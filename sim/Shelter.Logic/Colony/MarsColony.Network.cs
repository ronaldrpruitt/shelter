using System;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;

namespace Shelter.Logic.Colony
{
    /// How far the colony reaches: vehicles, depots, relays and the scans that find new ground.
    public sealed partial class MarsColony
    {
        /// <summary>How far out an installation really is. The catalogue's figure is a guess made before it had a site.</summary>
        private int RangeOf(OutpostInstance outpost)
        {
            MapSite site = outpost.SiteId == null ? null : Map.ById(outpost.SiteId);
            return site != null ? site.Ring : outpost.Definition.Range;
        }

        /// <summary>Mines go on what they mine; masts, depots and shelters go anywhere somebody has been.</summary>
        public static bool Suits(OutpostDefinition definition, MapSite site)
        {
            if (site.State != MapSiteState.Surveyed || site.IsSupplyDrop) return false;
            if (site.Kind == MapSiteKind.PreDeployedCache || site.Kind == MapSiteKind.SignalSource) return false;

            if (definition == OutpostCatalog.IceMine) return site.Kind == MapSiteKind.IceDeposit;
            if (definition == OutpostCatalog.OreMine)
                return site.Kind == MapSiteKind.OreDeposit || site.Kind == MapSiteKind.RareMetals;
            if (definition == OutpostCatalog.CapturedBase) return false;
            if (definition == OutpostCatalog.CaveColony) return site.Kind == MapSiteKind.LavaTube;
            if (definition == OutpostCatalog.SecondColony) return site.Kind == MapSiteKind.BaseSpot;
            return !site.IsDeposit && site.Kind != MapSiteKind.Box && site.Kind != MapSiteKind.Settlement;
        }

        /// <summary>
        /// How far a crewed deployment can actually go, counting the network.
        ///
        /// THIS IS WHAT COLONISING MEANS MECHANICALLY. A fuel depot at ring 3 means a
        /// rover no longer has to carry a round trip's worth of methane — it tops up
        /// out there. Reach stops being a property of the VEHICLE and becomes a
        /// property of the NETWORK you have built, which is the difference between
        /// running a base and settling a region.
        ///
        /// Only LINKED installations count: a depot nobody can supply is a shed.
        /// </summary>
        public int EffectiveReach
        {
            get
            {
                int best = Vehicle.MaxRange;
                foreach (OutpostInstance o in _outposts)
                {
                    if (HasWorking(o, RivalBase.HopperPad)) best = Math.Max(best, RangeOf(o));
                    if (o.Definition.ReachExtension <= 0) continue;
                    if (o.Definition.RequiresLink && !IsLinked(o)) continue;
                    int fromHere = RangeOf(o) + o.Definition.ReachExtension;
                    if (fromHere > best) best = fromHere;
                }
                return best;
            }
        }

        /// <summary>
        /// True when this installation can be supplied — either it sits inside the
        /// vehicle's own range, or another linked installation reaches it.
        ///
        /// SOME THINGS CHAIN AND SOME DO NOT. A mine is self-contained; a depot or a
        /// relay is a link, and a broken chain is worth nothing. That makes WHERE you
        /// put it a real decision rather than a formality.
        /// </summary>
        public bool IsLinked(OutpostInstance outpost)
        {
            if (outpost == null) return false;
            if (!outpost.Definition.RequiresLink) return true;
            if (RangeOf(outpost) <= Vehicle.MaxRange) return true;

            // Walk outward: anything a linked installation can reach is itself linked.
            int reach = Vehicle.MaxRange;
            for (int pass = 0; pass < _outposts.Count + 1; pass++)
            {
                int improved = reach;
                foreach (OutpostInstance other in _outposts)
                {
                    if (other == outpost || other.Definition.ReachExtension <= 0) continue;
                    if (RangeOf(other) > reach) continue;
                    int extended = RangeOf(other) + other.Definition.ReachExtension;
                    if (extended > improved) improved = extended;
                }
                if (improved == reach) break;
                reach = improved;
            }
            return RangeOf(outpost) <= reach;
        }

        /// <summary>Sols between routine scans of the surface.</summary>
        public const int ScanEverySols = 20;

        /// <summary>
        /// The routine scan. New contacts appear while there are fewer than four places left
        /// that somebody could actually go: counting the ones out of reach stopped scans for
        /// good (played, 2026-12-22).
        ///
        /// The transmission is loud. The moment the array can hear that far and the vehicle
        /// can get there it shows up, because it is the last goal in the game and must not
        /// wait its turn behind every nearer rock.
        /// </summary>
        public int RoutineScan()
        {
            int found = Map.Sites.Where(IsHiddenSignalInReach).ToList().Count(signal => signal.Detect());
            if (Sol % ScanEverySols != 0) return found;

            int open = Map.Candidates.Count(site =>
                site.Ring <= EffectiveReach && (!site.RequiresFlight || Vehicle.CanFly));
            return open < FewestOpenSites ? found + Map.Sweep(DetectionRange, 4).Count : found;
        }

        /// <summary>With fewer places to go than this, the scan looks for more.</summary>
        private const int FewestOpenSites = 4;

        private bool IsHiddenSignalInReach(MapSite site)
        {
            return site.Kind == MapSiteKind.SignalSource
                && site.State == MapSiteState.Hidden
                && site.Ring <= DetectionRange
                && site.Ring <= EffectiveReach;
        }

        /// <summary>How far a sweep can detect, counting comms arrays and relays.</summary>
        public int DetectionRange
        {
            get
            {
                int best = 2;
                foreach (ModuleInstance m in _modules)
                {
                    if (m.Definition.Type != ModuleType.CommsArray || !m.IsOperational) continue;
                    int fromArray = 2 + m.Definition.Tier * 2;
                    if (fromArray > best) best = fromArray;
                }
                foreach (OutpostInstance o in _outposts)
                {
                    if (o.Definition.Role != OutpostRole.Relay || !IsLinked(o)) continue;
                    int fromRelay = RangeOf(o) + o.Definition.ReachExtension;
                    if (fromRelay > best) best = fromRelay;
                }
                return best;
            }
        }

        /// <summary>
        /// True when any manned installation covers this distance — somewhere to sit
        /// out the night rather than working through it.
        ///
        /// ANYWHERE WITH PEOPLE IN IT IS SOMEWHERE TO SLEEP. A mine has crew quarters;
        /// a passing team can use them. Only the relay mast shelters nobody, because
        /// it is an antenna on a hill.
        ///
        /// This is what stops the far map being a series of round trips home. A
        /// network of manned installations lets a team work outward for sols, stopping
        /// where there is warmth — which is the difference between exploring a region
        /// and commuting to it.
        /// </summary>
        public bool HasShelterNear(int ring)
        {
            foreach (OutpostInstance o in _outposts)
                if (o.Definition.ProvidesShelter && RangeOf(o) >= ring - 1)
                    return true;
            return false;
        }

        /// <summary>
        /// True once a transmission site has been surveyed.
        ///
        /// YOU CANNOT PUT THE ANTENNA NEXT TO THE HAB — it needs elevation and clear
        /// sky. So the last objective of the prologue is the first one that requires
        /// going outside, and how hard that is depends on where you landed: a ridge is
        /// on the horizon from the northern plains, and a long way up from a canyon
        /// floor.
        /// </summary>
        public bool HasTransmissionSite
        {
            get
            {
                foreach (MapSite s in Map.Sites)
                    if (s.Kind == MapSiteKind.HighGround
                        && (s.State == MapSiteState.Surveyed || s.State == MapSiteState.Exploited))
                        return true;
                return false;
            }
        }
    }
}
