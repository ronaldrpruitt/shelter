using System;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;

/// <summary>The stores: how much, how long it lasts and where it goes.</summary>
internal static class ResourceWriter
{
    /// <summary>From here on a store lasts so long that saying how long says nothing.</summary>
    private const int EndlessSols = 1000;

    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("resources");
        foreach (ResourceKind kind in ResourcePool.AllKinds)
        {
            // Nothing to show before there is a quarry, except in test mode, where there is always enough.
            if (kind == ResourceKind.Stone && !colony.Testing && colony.Resources.CapOf(kind) <= 0) continue;
            WriteResource(json, colony, kind);
        }
        json.WriteEndArray();
    }

    private static void WriteResource(Utf8JsonWriter json, MarsColony colony, ResourceKind kind)
    {
        json.WriteStartObject();
        json.WriteString("name", Phrases.NameOf(kind));
        json.WriteNumber("amount", Math.Round(colony.Resources.AmountOf(kind), 1));
        json.WriteNumber("cap", Math.Round(colony.Resources.CapOf(kind)));
        int solsLeft = SolsLeft(colony, kind);
        if (solsLeft < EndlessSols) json.WriteNumber("sols", Math.Max(0, solsLeft));

        json.WriteStartArray("ledger");
        foreach (LedgerLine line in ResourceLedger.For(colony, kind))
        {
            json.WriteStartObject();
            json.WriteString("label", line.Label);
            json.WriteNumber("perSol", Math.Round(line.PerSol, 2));
            if (line.Note != null) json.WriteString("note", line.Note);
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static int SolsLeft(MarsColony colony, ResourceKind kind)
    {
        return kind switch
        {
            ResourceKind.LifeSupport => colony.SolsOfWaterRemaining,
            ResourceKind.Food => colony.SolsOfFoodRemaining,
            _ => int.MaxValue,
        };
    }
}
