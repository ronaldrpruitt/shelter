using System.Collections.Generic;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Colony
{
    /// <summary>The hopper sets guards down beside a friend under attack (asked for, 2026-12-23). They are there the
    /// next sol, and the hopper brings them home.</summary>
    public sealed partial class MarsColony
    {
        private const int HopperDropSols = 2;
        private const double ThereInTime = .08;

        /// <summary>A hopper that is home, ready, and has a seat for each of them.</summary>
        public bool CanDropOff(ICollection<string> crewIds)
        {
            return Vehicle.Tier == VehicleTier.Lander && Sol >= VehicleReadySol && InVehicle(TripWay.Hopper) == null
                && crewIds.Count > 0 && crewIds.Count <= Vehicle.CrewCapacity;
        }
    }
}
