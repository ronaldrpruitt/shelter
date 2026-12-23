using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Modules;

/// <summary>What the workshop is building.</summary>
internal static class ProjectWriter
{
    /// <summary>At this many sols or more the project is standing still and has no finish to show.</summary>
    private const int NeverSols = 10000;

    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("projects");
        foreach (ConstructionProject project in colony.UnderConstruction) WriteProject(json, colony, project);
        json.WriteEndArray();
    }

    private static void WriteProject(Utf8JsonWriter json, MarsColony colony, ConstructionProject project)
    {
        ModuleDefinition definition = ModuleCatalog.All.FirstOrDefault(entry => entry.DisplayName == project.What);
        json.WriteStartObject();
        json.WriteString("id", project.Id);
        json.WriteString("name", project.What);
        json.WriteNumber("progress", project.Progress);
        json.WriteString("job", project.Kind.ToString());
        if (definition != null) json.WriteString("kind", definition.Type.ToString());
        if (project.SiteId != null) json.WriteString("site", project.SiteId);
        int solsLeft = colony.SolsToFinish(project);
        if (solsLeft < NeverSols) json.WriteNumber("sols", solsLeft);
        if (project.IsRushed) json.WriteBoolean("rushed", true);
        else json.WriteNumber("rushCost", MarsColony.RushCost(project));
        json.WriteEndObject();
    }
}
