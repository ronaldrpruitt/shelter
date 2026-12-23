using System;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Modules;

/// <summary>The buildings that stand, and what each could become.</summary>
internal static class ModuleWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("modules");
        foreach (ModuleInstance module in colony.Modules) WriteModule(json, colony, module);
        json.WriteEndArray();
    }

    /// <summary>Metres a gun or a mast covers.</summary>
    public static void WriteRange(Utf8JsonWriter json, ModuleDefinition definition)
    {
        if (definition.Type == ModuleType.Turret) json.WriteNumber("range", MarsColony.TurretRange(definition.Tier));
        if (definition.Type == ModuleType.Watchtower) json.WriteNumber("range", MarsColony.SensorRadius(definition.Tier));
    }

    private static void WriteModule(Utf8JsonWriter json, MarsColony colony, ModuleInstance module)
    {
        ModuleDefinition definition = module.Definition;
        json.WriteStartObject();
        json.WriteString("id", module.Id);
        json.WriteNumber("type", (int)definition.Type);
        json.WriteString("kind", definition.Type.ToString());
        json.WriteNumber("tier", definition.Tier);
        json.WriteString("name", definition.DisplayName);
        json.WriteBoolean("ok", module.IsOperational);
        if (!module.IsOperational)
        {
            json.WriteNumber("repairIn", colony.SolsToRepair(module));
            json.WriteNumber("repairCost", definition.RepairCostMaterials);
        }
        json.WriteNumber("slots", definition.CrewSlots);
        WriteRange(json, definition);
        json.WriteNumber("water", definition.WaterFootprint);
        json.WriteNumber("bunks", definition.CrewCapacity);
        json.WriteCrewNames("staff", module.AssignedCrewIds, colony);
        json.WriteResources("makes", definition.ProductionPerSol);
        json.WriteResources("uses", definition.UpkeepPerSol);
        json.WriteNumber("bonus", Math.Round(colony.WorkBonus(module) - 1.0, 2));
        WriteUpgrade(json, colony, definition);
        json.WriteEndObject();
    }

    private static void WriteUpgrade(Utf8JsonWriter json, MarsColony colony, ModuleDefinition current)
    {
        ModuleDefinition next = ModuleCatalog.Find(current.Type, current.Tier + 1);
        if (next == null || !colony.CanMake(next)) return;

        json.WriteString("next", next.DisplayName);
        json.WriteNumber("nextCost", colony.PriceOf(current, next));
        json.WriteNumber("nextTier", next.Tier);
        if (next.BuildCostStone > 0) json.WriteNumber("nextStone", next.BuildCostStone - current.BuildCostStone);
        json.WriteResources("nextMakes", next.ProductionPerSol);
        json.WriteNumber("nextBunks", next.CrewCapacity);
    }
}
