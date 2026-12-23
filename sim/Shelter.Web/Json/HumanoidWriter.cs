using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;

/// <summary>What the next humanoid needs, how many there is room for, and when Earth sends more parts.</summary>
internal static class HumanoidWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartObject("humanoids");
        json.WriteNumber("count", colony.Humanoids.Count());
        json.WriteNumber("building", colony.HumanoidsBeingBuilt);
        json.WriteNumber("chargers", colony.ChargingSpots);
        json.WriteNumber("parts", colony.RobotParts);
        json.WriteNumber("cost", colony.HumanoidCost);
        json.WriteNumber("power", MarsColony.HumanoidPower);
        if (!colony.IsCutOff) json.WriteNumber("nextPod", SupplyDrops.IntervalSols - colony.Sol % SupplyDrops.IntervalSols);
        string refusal = colony.WhyNoHumanoid();
        if (refusal != null) json.WriteString("why", Phrases.Sentence(refusal));
        json.WriteEndObject();
    }
}
