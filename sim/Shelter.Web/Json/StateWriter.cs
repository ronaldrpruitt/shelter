using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;

/// <summary>
/// Everything the screen shows, as one object. This class only decides the order;
/// each subject has a writer of its own.
/// </summary>
internal static class StateWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartObject();
        WriteGame(json, colony);
        ResourceWriter.Write(json, colony);
        WeatherWriter.Write(json, colony);
        VehicleWriter.Write(json, colony);
        WriteBase(json, colony);
        CrewWriter.Write(json, colony);
        ModuleWriter.Write(json, colony);
        ProjectWriter.Write(json, colony);
        TripWriter.WriteTeams(json, colony);
        RaidWriter.WritePending(json, colony);
        RivalWriter.Write(json, colony);
        GangWriter.Write(json, colony);
        MissionWriter.Write(json, colony);
        DefenceWriter.Write(json, colony);
        OutpostWriter.Write(json, colony);
        ScienceWriter.Write(json, colony);
        CatalogWriter.Write(json, colony);
        MapWriter.Write(json, colony);
        ObjectiveWriter.Write(json, colony);
        HumanoidWriter.Write(json, colony);
        CityWriter.Write(json, colony);
        json.WriteEndObject();
    }

    private static void WriteGame(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteNumber("sol", colony.Sol);
        json.WriteString("phase", colony.Phase.ToString());
        json.WriteString("site", colony.Map.Site?.Name ?? "Mars");
        json.WriteString("siteId", colony.Map.Site?.Id ?? "utopia");
        json.WriteBoolean("over", !colony.People.Any());
        json.WriteBoolean("testing", colony.Testing);
    }

    private static void WriteBase(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteNumber("fabrication", colony.FabricationRate);
        json.WriteBoolean("canBuild", colony.CanQueueBuilds);
        json.WriteBoolean("won", MissionControl.SignalFound(colony));
        json.WriteNumber("bunks", colony.FreeBunks);
        json.WriteNumber("waiting", colony.Waiting);
        json.WriteNumber("approval", Math.Round(colony.Approval));
        json.WriteNumber("treatIn", Math.Max(0, colony.NextTreatSol - colony.Sol));
        json.WriteStrings("complaints", colony.Complaints.Select(c => c.Key));
        json.WriteBoolean("tunnels", HasOrBuildsTunnels(colony));
        json.WriteNumber("housing", colony.CrewCapacity);
        json.WriteNumber("deficit", colony.StaffingDeficit);
    }

    private static bool HasOrBuildsTunnels(MarsColony colony)
    {
        return colony.Modules.Any(module => module.Definition.Type == ModuleType.Tunnels)
            || colony.UnderConstruction.Any(project => project.What == ModuleCatalog.TunnelsT1.DisplayName);
    }
}
