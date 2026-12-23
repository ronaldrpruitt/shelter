using System;
using System.Collections.Generic;

namespace Shelter.Logic.Vehicles
{
    /// <summary>
    /// What a transport tier can do. A vehicle is a CAPABILITY, not a module and
    /// not a crew member — it produces nothing and holds no job slot. It exists to
    /// answer one question: can this team reach that tile?
    /// </summary>
    public sealed class VehicleDefinition
    {
        public VehicleDefinition(
            VehicleTier tier,
            string displayName,
            int maxRange,
            int crewCapacity,
            double fuelPerRangeUnit,
            bool canFly = false,
            bool pressurised = false,
            int upgradeCostMaterials = 0)
        {
            if (maxRange < 0) throw new ArgumentOutOfRangeException(nameof(maxRange));
            if (crewCapacity < 1) throw new ArgumentOutOfRangeException(nameof(crewCapacity));
            if (fuelPerRangeUnit < 0.0) throw new ArgumentOutOfRangeException(nameof(fuelPerRangeUnit));

            Tier = tier;
            DisplayName = displayName;
            MaxRange = maxRange;
            CrewCapacity = crewCapacity;
            FuelPerRangeUnit = fuelPerRangeUnit;
            CanFly = canFly;
            Pressurised = pressurised;
            UpgradeCostMaterials = upgradeCostMaterials;
        }

        public VehicleTier Tier { get; }

        /// <summary>
        /// Materials to move UP to this tier.
        ///
        /// Vehicle upgrades used to be free, instant and ungated — a single unchecked
        /// setter. That made the whole transport progression a non-decision, and it made
        /// Valles Marineris's stated trade-off ("the good ground needs flying to") a lie:
        /// the hopper cost nothing, so there was no trade at all.
        /// </summary>
        public int UpgradeCostMaterials { get; }

        /// <summary>
        /// A pressurised, heated cabin the crew can shut the door on. Counts as partial
        /// shelter after dark — see <see cref="Deployments.ShelterQuality"/> for why it is
        /// deliberately only partial. Suits are not pressurised in this sense: the suit IS
        /// the thing that is failing to keep you warm.
        /// </summary>
        public bool Pressurised { get; }
        public string DisplayName { get; }

        /// <summary>Furthest reachable map ring.</summary>
        public int MaxRange { get; }

        /// <summary>Crew carried per deployment.</summary>
        public int CrewCapacity { get; }

        /// <summary>
        /// Methane consumed per unit of range. EVA is free (you walk); powered
        /// vehicles are not — which is what ties the ice chain to mobility.
        /// </summary>
        public double FuelPerRangeUnit { get; }

        /// <summary>Fuel needed for a round trip to <paramref name="range"/>.</summary>
        public double FuelCostFor(int range) { return FuelPerRangeUnit * range * 2.0; }

        /// <summary>
        /// True for a suborbital hopper — a rocket burning methane you made yourself
        /// via Sabatier. Real technology, and the reason the ice chain ends in range.
        /// Only a flier can reach terrain no wheel can cross.
        /// </summary>
        public bool CanFly { get; }

        /// <summary>True when this vehicle can physically reach that range.</summary>
        public bool CanReach(int range) { return range <= MaxRange; }

        /// <summary>True when this vehicle can reach that specific site.</summary>
        public bool CanReachSite(int range, bool requiresFlight)
        {
            if (requiresFlight && !CanFly) return false;
            return CanReach(range);
        }
    }

    /// <summary>The three transport tiers. Content, not code — see GAME-PLAN.md §5.</summary>
    public static class VehicleCatalog
    {
        public static readonly VehicleDefinition Eva =
            new VehicleDefinition(VehicleTier.Eva, "EVA Suits", maxRange: 1, crewCapacity: 2, fuelPerRangeUnit: 0.0);

        public static readonly VehicleDefinition Rover =
            new VehicleDefinition(VehicleTier.Rover, "Pressurised Rover", maxRange: 3, crewCapacity: 3, fuelPerRangeUnit: 4.0,
                pressurised: true, upgradeCostMaterials: 60);

        public static readonly VehicleDefinition Lander =
            new VehicleDefinition(VehicleTier.Lander, "Suborbital Hopper", maxRange: 6, crewCapacity: 4, fuelPerRangeUnit: 11.0,
                canFly: true, pressurised: true, upgradeCostMaterials: 110);

        public static IReadOnlyList<VehicleDefinition> All
        {
            get { return new[] { Eva, Rover, Lander }; }
        }

        public static VehicleDefinition For(VehicleTier tier)
        {
            switch (tier)
            {
                case VehicleTier.Rover: return Rover;
                case VehicleTier.Lander: return Lander;
                default: return Eva;
            }
        }
    }
}
