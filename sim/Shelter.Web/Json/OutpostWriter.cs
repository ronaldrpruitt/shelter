using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Outposts;

/// <summary>The places we hold away from the base.</summary>
internal static class OutpostWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("outposts");
        foreach (OutpostInstance outpost in colony.Outposts) WriteOutpost(json, colony, outpost);
        json.WriteEndArray();
    }

    private static void WriteOutpost(Utf8JsonWriter json, MarsColony colony, OutpostInstance outpost)
    {
        json.WriteStartObject();
        json.WriteString("id", outpost.Id);
        json.WriteNumber("bunks", outpost.Definition.Bunks);
        json.WriteBoolean("silent", outpost.Silent);
        if (outpost.Seen) json.WriteNumber("raiders", outpost.Raiders);
        if (outpost.Seen && outpost.IsTaken) WriteHolders(json, colony, outpost);
        json.WriteString("name", outpost.Definition.DisplayName);
        if (outpost.SiteId != null) json.WriteString("site", outpost.SiteId);
        json.WriteNumber("slots", outpost.Definition.CrewSlots);
        json.WriteStrings("guards", colony.LivingCrew
            .Where(member => member.Watching == outpost.Id)
            .Select(member => member.Name));
        json.WriteCrewNames("staff", outpost.AssignedCrewIds, colony);
        json.WriteResources("makes", outpost.Definition.ProductionPerSol);
        json.WriteEndObject();
    }

    private static void WriteHolders(Utf8JsonWriter json, MarsColony colony, OutpostInstance outpost)
    {
        json.WriteString("heldBy", colony.RivalById(outpost.RaidedBy)?.Name ?? "Raiders");
        json.WriteBoolean("theirWorker", outpost.TheirWorker);
    }
}
