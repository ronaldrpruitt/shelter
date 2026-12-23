using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

/// <summary>Passes building orders to the colony. Each answers "" or why not.</summary>
internal static class BuildOrders
{
    public static string Build(GameSession game, ModuleType type, int tier)
    {
        MarsColony colony = game.Colony;
        ModuleDefinition definition = ModuleCatalog.Find(type, tier);
        if (definition == null) return "Unknown building.";
        if (colony.QueueBuild(definition, game.FreshId("m")) != null) return Ordered(colony);
        return Shortage(colony, colony.PriceOf(definition), definition.BuildCostStone) ?? "Cannot build that now.";
    }

    public static string Upgrade(GameSession game, string moduleId)
    {
        MarsColony colony = game.Colony;
        ModuleInstance module = colony.ModuleById(moduleId);
        if (module == null) return "No better version exists.";

        ModuleDefinition current = module.Definition;
        ModuleDefinition next = ModuleCatalog.Find(current.Type, current.Tier + 1);
        if (next == null || !colony.CanMake(next)) return "No better version exists.";
        if (colony.QueueUpgrade(moduleId, next) != null) return Ordered(colony);
        return Shortage(colony, colony.PriceOf(current, next), next.BuildCostStone - current.BuildCostStone)
            ?? "Already being worked on.";
    }

    public static string Outpost(GameSession game, string siteId, string outpostName)
    {
        MarsColony colony = game.Colony;
        OutpostDefinition definition = OutpostCatalog.Find(outpostName);
        if (definition == null) return "Unknown outpost.";
        if (colony.QueueOutpost(siteId, definition, game.FreshId("op")) != null) return Ordered(colony);
        return Shortage(colony, colony.PriceOf(definition)) ?? "Survey the deposit first.";
    }

    public static string UpgradeVehicle(MarsColony colony)
    {
        return colony.QueueVehicle(out string refusal) != null ? Ordered(colony) : Phrases.Sentence(refusal);
    }

    public static string Humanoid(MarsColony colony)
    {
        string refusal = colony.BuildHumanoid();
        return refusal == null ? Ordered(colony) : Phrases.Sentence(refusal);
    }

    public static string Rush(MarsColony colony, string projectId) => Phrases.Sentence(colony.Rush(projectId));

    /// <summary>In test mode whatever was just ordered is already standing.</summary>
    private static string Ordered(MarsColony colony)
    {
        if (colony.Testing) colony.FinishBuilding();
        return "";
    }

    /// <summary>What is missing to build at this price, or null when nothing is.</summary>
    private static string Shortage(MarsColony colony, double materials, double stone = 0)
    {
        if (!colony.CanQueueBuilds) return "The workshop is not working.";
        if (!colony.Resources.Has(ResourceKind.Materials, materials))
        {
            return "Needs " + materials.ToString("F0") + " materials.";
        }
        if (stone > 0 && !colony.Resources.Has(ResourceKind.Stone, stone))
        {
            return "Needs " + stone.ToString("F0") + " stone.";
        }
        return null;
    }
}
