using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>The part of a trip worth telling somebody about: people, a box, a view of somewhere new.</summary>
    public sealed partial class MarsColony
    {
        public const double BasaltFromACave = 25.0;

        private void Discover(MapSite site, DeploymentOutcome outcome)
        {
            switch (site.Kind)
            {
                case MapSiteKind.LavaTube:
                    CutBasalt(outcome);
                    break;
                case MapSiteKind.Settlement:
                    site.Exploit();
                    Welcome(3, "an old settlement");
                    outcome.Found.Add("Three people were still alive there, and they want to join you");
                    break;
                case MapSiteKind.Box:
                    site.Exploit();
                    OpenBox(outcome);
                    break;
                case MapSiteKind.Wreck:
                    if (_rng.NextDouble() >= .3) break;
                    Welcome(1, "a wreck");
                    outcome.Found.Add("Somebody was still alive in the wreck. They want to join you");
                    break;
                default:
                    SpotSomethingOnTheWay(site, outcome);
                    break;
            }
        }

        private void CutBasalt(DeploymentOutcome outcome)
        {
            double lost = Resources.Add(ResourceKind.Materials, BasaltFromACave);
            double cut = BasaltFromACave - lost;
            outcome.Found.Add("The cave is dry and deep. " + (cut >= 1
                ? "They cut " + cut.ToString("F0") + " materials from its walls"
                : "People could live in it"));
        }

        private void SpotSomethingOnTheWay(MapSite site, DeploymentOutcome outcome)
        {
            if (site.Ring < 2 || _rng.NextDouble() >= .25) return;
            MapSite spotted = Map.Sites
                .Where(s => s.State == MapSiteState.Hidden && Math.Abs(s.Ring - site.Ring) <= 1)
                .OrderBy(s => Math.Abs(s.X - site.X) + Math.Abs(s.Y - site.Y))
                .FirstOrDefault();
            if (spotted == null) return;
            Chart(spotted);
            outcome.Found.Add("On the way back they spotted " + Plainly(spotted.Kind));
        }

        private void OpenBox(DeploymentOutcome outcome)
        {
            switch (_rng.NextInt(0, 4))
            {
                case 0 when WeaponTier < MaxGear:
                    WeaponTier++;
                    outcome.Found.Add("The box held weapons nobody admits to making. Every guard has one now");
                    return;
                case 1 when ArmourTier < MaxGear:
                    ArmourTier++;
                    outcome.Found.Add("The box held armoured suits, still sealed. Every guard has one now");
                    return;
                case 2 when ReadOldMaps(outcome):
                    return;
            }
            double lostMaterials = Resources.Add(ResourceKind.Materials, 90.0);
            double lostFuel = Resources.Add(ResourceKind.Fuel, 60.0);
            outcome.Found.Add("The box was full of spare parts: " + (90.0 - lostMaterials).ToString("F0") + " materials and "
                + (60.0 - lostFuel).ToString("F0") + " fuel");
        }

        /// <summary>False when there was nothing on them you did not know.</summary>
        private bool ReadOldMaps(DeploymentOutcome outcome)
        {
            List<MapSite> marked = Map.Sites
                .Where(s => s.State == MapSiteState.Hidden && s.Kind != MapSiteKind.SignalSource)
                .OrderBy(s => s.Ring)
                .Take(4)
                .ToList();
            if (marked.Count == 0) return false;
            foreach (MapSite site in marked) Chart(site);
            outcome.Found.Add("The box held old maps: " + marked.Count + " new places are marked");
            return true;
        }

        /// <summary>What anybody would call it.</summary>
        public static string Plainly(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.IceDeposit: return "ice";
                case MapSiteKind.OreDeposit: return "ore";
                case MapSiteKind.RareMetals: return "rare metals";
                case MapSiteKind.LavaTube: return "a cave";
                case MapSiteKind.Wreck: return "a wreck";
                case MapSiteKind.Anomaly: return "something strange";
                case MapSiteKind.Box: return "a strange box";
                case MapSiteKind.Settlement: return "a small colony";
                case MapSiteKind.SignalSource: return "whoever is calling";
                case MapSiteKind.HighGround: return "a ridge";
                default: return "supplies";
            }
        }
    }
}
