using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;

/// <summary>Teams out on a job against a rival, or helping an outpost.</summary>
internal static class MissionWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("missions");
        foreach (Operation mission in colony.Missions)
        {
            json.WriteStartObject();
            json.WriteString("rival", colony.OutpostById(mission.RivalId)?.SiteId ?? mission.RivalId);
            json.WriteNumber("kind", (int)mission.Kind);
            if (mission.ReturnSol < int.MaxValue) json.WriteNumber("sols", mission.ReturnSol - colony.Sol);
            if (mission.ByHopper) json.WriteBoolean("hopper", true);
            if (mission.IsAtCamp && mission.Won == null) json.WriteBoolean("atCamp", true);
            json.WriteStrings("ids", mission.CrewIds);
            json.WriteCrewNames("team", mission.CrewIds, colony);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }
}
