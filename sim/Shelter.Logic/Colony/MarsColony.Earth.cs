using System;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// Everything that comes from Earth: contact, and then a supply pod every so often.
    public sealed partial class MarsColony
    {
        private int _drops;

        /// <summary>
        /// Contact. The moment the dish reaches Earth, the colony stops being an expedition
        /// and becomes a settlement.
        /// </summary>
        private void TryContactEarth(TickReport report)
        {
            if (Phase != MissionPhase.Blackout || !MissionControl.CanEstablishContact(this)) return;
            Phase = MissionPhase.Established;
            report.ContactEstablished = true;
        }

        /// <summary>
        /// A supply pod comes down. It lands ON THE MAP, already detected (Earth tells you
        /// where it aimed), and waits to be fetched.
        ///
        /// NOTHING COMES WHILE YOU ARE DARK. Nobody knows to send it.
        /// </summary>
        private void LandSupplyDrop(TickReport report)
        {
            if (IsCutOff || !SupplyDrops.IsDropDue(Sol)) return;
            report.SupplyDropLanded = SpawnSupplyDrop().Name;
        }

        /// <summary>
        /// Puts an Earth pod on the map. It arrives ALREADY DETECTED — mission control
        /// tells you where they aimed — but unsurveyed, so collecting it still costs a
        /// real deployment.
        /// </summary>
        private MapSite SpawnSupplyDrop()
        {
            _drops++;
            // Thin air and broken ground widen the landing ellipse, so aid comes down
            // further out and costs more to fetch.
            int bonus = Map.Site?.SupplyDropRingBonus ?? 0;
            int ring = 1 + bonus + _rng.NextInt(0, SupplyDrops.MaxLandingRing);
            MapRegion nearby = Map.Regions.FirstOrDefault(r => r.Ring == ring);

            double angle = _rng.NextDouble() * 6.28318;
            double radius = ring * 40.0;
            MapSite pod = new MapSite(
                "drop" + _drops,
                "Supply Pod " + _drops.ToString("D2"),
                ring, MapSiteKind.SupplyDrop, 1.0,
                Math.Round(Math.Cos(angle) * radius, 1),
                Math.Round(Math.Sin(angle) * radius, 1),
                nearby?.Id,
                nearby?.Terrain ?? TerrainKind.Plain);

            Map.Add(pod);
            pod.Detect();
            return pod;
        }

        /// <summary>
        /// Collects a pod that a deployment reached. Contents land in storage; the site
        /// is spent. Returns false if it was never surveyed or the rival got there.
        /// </summary>
        public bool CollectSupplyDrop(string siteId)
        {
            MapSite pod = Map.ById(siteId);
            if (pod == null || !pod.IsSupplyDrop) return false;
            if (pod.State != MapSiteState.Surveyed) return false;

            Resources.Add(ResourceKind.Materials, SupplyDrops.MaterialsPerDrop);
            Resources.Add(ResourceKind.Food, SupplyDrops.FoodPerDrop);
            RobotParts++;
            pod.Exploit();
            return true;
        }

        /// <summary>
        /// Opens a pre-deployed cargo lander that a deployment reached.
        ///
        /// Contents scale with how well it landed — <see cref="MapSite.Yield"/> doubles
        /// as CONDITION here, because not everything that came down came down well.
        /// A cache that took a hard landing is still worth walking to; it is just
        /// worth less.
        /// </summary>
        public bool OpenCargoCache(string siteId)
        {
            MapSite cache = Map.ById(siteId);
            if (cache == null || cache.Kind != MapSiteKind.PreDeployedCache) return false;
            if (cache.State != MapSiteState.Surveyed) return false;

            double condition = cache.Yield;
            Resources.Add(ResourceKind.Food, 120.0 * condition);
            Resources.Add(ResourceKind.Materials, 90.0 * condition);
            Resources.Add(ResourceKind.LifeSupport, 150.0 * condition);
            cache.Exploit();
            return true;
        }
    }
}
