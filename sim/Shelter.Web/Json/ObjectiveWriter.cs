using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Mission;

/// <summary>What the player is asked to do next.</summary>
internal static class ObjectiveWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("objectives");
        foreach (Objective objective in MissionControl.CurrentObjectives(colony))
        {
            json.WriteStartObject();
            json.WriteString("id", objective.Id);
            json.WriteString("title", objective.Title);
            json.WriteString("detail", objective.Detail);
            json.WriteBoolean("met", objective.IsMet(colony));
            json.WriteString("screen", objective.Screen);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }
}
