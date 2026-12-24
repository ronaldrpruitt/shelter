using System;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Vehicles;

/// <summary>The vehicle in the bay and the one after it.</summary>
internal static class VehicleWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        VehicleDefinition vehicle = colony.Vehicle;
        json.WriteStartObject("vehicle");
        json.WriteString("name", vehicle.DisplayName);
        json.WriteNumber("tier", (int)vehicle.Tier);
        json.WriteNumber("seats", vehicle.CrewCapacity);
        json.WriteNumber("fuelPerRing", vehicle.FuelCostFor(1));
        json.WriteBoolean("bay", colony.HasOperationalVehicleBay);
        json.WriteNumber("readyIn", Math.Max(0, colony.VehicleReadySol - colony.Sol));
        json.WriteBoolean("out", colony.InVehicle(colony.Vehicle.CanFly ? TripWay.Hopper : TripWay.Rover) != null);
        if (vehicle.Tier < VehicleTier.Lander)
        {
            VehicleDefinition next = VehicleCatalog.For(vehicle.Tier + 1);
            json.WriteString("next", next.DisplayName);
            json.WriteNumber("nextCost", next.UpgradeCostMaterials);
        }
        json.WriteEndObject();
    }
}
