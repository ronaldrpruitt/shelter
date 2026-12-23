using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;

/// <summary>What can be built new: buildings at the base and outposts on the map.</summary>
internal static class CatalogWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("catalog");
        foreach (ModuleDefinition definition in ModuleCatalog.All)
        {
            if (IsOffered(colony, definition)) WriteModule(json, colony, definition);
        }
        json.WriteEndArray();

        json.WriteStartArray("outpostCatalog");
        foreach (OutpostDefinition definition in OutpostCatalog.All) WriteOutpost(json, colony, definition);
        json.WriteEndArray();
    }

    /// <summary>
    /// Better tiers are upgrades. Tunnels are part of the bunker now, and the wall does
    /// what barricades did. Old saves keep theirs.
    /// </summary>
    private static bool IsOffered(MarsColony colony, ModuleDefinition definition)
    {
        return definition.Tier <= 1
            && definition.Type != ModuleType.Tunnels
            && definition.Type != ModuleType.Barricade
            && colony.CanMake(definition);
    }

    private static void WriteModule(Utf8JsonWriter json, MarsColony colony, ModuleDefinition definition)
    {
        json.WriteStartObject();
        json.WriteNumber("type", (int)definition.Type);
        json.WriteNumber("tier", definition.Tier);
        json.WriteString("kind", definition.Type.ToString());
        json.WriteString("name", definition.DisplayName);
        json.WriteNumber("cost", colony.PriceOf(definition));
        if (definition.BuildCostStone > 0) json.WriteNumber("stone", definition.BuildCostStone);
        ModuleWriter.WriteRange(json, definition);
        json.WriteNumber("work", definition.BuildWork);
        json.WriteNumber("slots", definition.CrewSlots);
        json.WriteNumber("water", definition.WaterFootprint);
        json.WriteNumber("bunks", definition.CrewCapacity);
        json.WriteResources("makes", definition.ProductionPerSol);
        json.WriteResources("uses", definition.UpkeepPerSol);
        json.WriteResources("stores", definition.CapacityAdded);
        json.WriteEndObject();
    }

    private static void WriteOutpost(Utf8JsonWriter json, MarsColony colony, OutpostDefinition definition)
    {
        json.WriteStartObject();
        json.WriteString("name", definition.DisplayName);
        json.WriteNumber("cost", colony.PriceOf(definition));
        json.WriteNumber("slots", definition.CrewSlots);
        json.WriteNumber("reach", definition.ReachExtension);
        json.WriteNumber("bunks", definition.Bunks);
        json.WriteResources("makes", definition.ProductionPerSol);
        json.WriteResources("makes", definition.ProductionPerSol);
        json.WriteEndObject();
    }
}
