using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;

/// <summary>What you own and can make, and what each colony has and likes.</summary>
internal static class LuxuryWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartObject("luxuries");
        json.WriteStartArray("owned");
        foreach (string item in colony.Luxuries) WriteItem(json, item, 0.0);
        json.WriteEndArray();
        json.WriteStartArray("makes");
        foreach (Luxury luxury in LuxuryCatalog.From(LuxuryCatalog.Workshop))
            WriteItem(json, luxury.Id, MarsColony.CostToMake(luxury));
        json.WriteEndArray();
        json.WriteNumber("found", colony.EverOwned.Count(id => !IsTreasure(id)));
        json.WriteNumber("all", LuxuryCatalog.All.Count);
        json.WriteNumber("gunsFound", colony.EverOwned.Count(id => LuxuryCatalog.Find(id)?.Kind == LuxuryKind.Guns));
        json.WriteNumber("engraving", MarsColony.EngravingCost);
        json.WriteString("noWork", Phrases.Sentence(colony.WhyNoFineWork(0.0)));
        json.WriteNumber("awards", colony.Awards);
        json.WriteString("spare", colony.CanSpare?.Name);
        json.WriteString("spareId", colony.CanSpare?.Id);
        json.WriteEndObject();
    }

    /// <summary>Counted on its own, or not at all.</summary>
    private static bool IsTreasure(string id) { return LuxuryCatalog.Find(id)?.Kind >= LuxuryKind.Guns; }

    public static void WriteItem(Utf8JsonWriter json, string item, double cost = 0.0)
    {
        Luxury luxury = MarsColony.LuxuryOf(item);
        json.WriteStartObject();
        json.WriteString("item", item);
        json.WriteString("id", luxury.Id);
        json.WriteString("name", luxury.Name);
        json.WriteString("kind", luxury.Kind.ToString());
        json.WriteNumber("rarity", luxury.Rarity);
        json.WriteString("home", luxury.Home);
        if (cost > 0.0) json.WriteNumber("cost", cost);
        if (MarsColony.LastOwnerOf(item) is { } owner) json.WriteString("owner", owner);
        if (MarsColony.IsEngraved(item)) json.WriteBoolean("engraved", true);
        json.WriteEndObject();
    }

    public static void WriteCellar(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        json.WriteStartArray("cellar");
        foreach (string id in rival.Cellar) WriteItem(json, id, MarsColony.PriceOf(MarsColony.LuxuryOf(id)));
        json.WriteEndArray();
        json.WriteStartObject("pays");
        foreach (string item in colony.Luxuries.Distinct()) json.WriteNumber(item, MarsColony.SellingPrice(rival, item));
        json.WriteEndObject();
        json.WriteString("noLuxuries", Phrases.Sentence(MarsColony.WhyNoLuxuries(rival)));
        json.WriteStartArray("lessons");
        foreach (Science science in colony.CanTeach(rival))
        {
            json.WriteStartObject();
            json.WriteNumber("id", (int)science);
            json.WriteString("name", MarsColony.ScienceName(science));
            json.WriteEndObject();
        }
        json.WriteEndArray();
        // by kind of thing: from 0 to 3, and -1 for an insult. Only once they have had one
        json.WriteStartObject("tastes");
        foreach (Luxury luxury in LuxuryCatalog.Everything.Where(l => l.Home != rival.Id).GroupBy(l => l.Kind).Select(g => g.First()))
            if (MarsColony.HasTasted(rival, luxury.Kind)) json.WriteNumber(luxury.Kind.ToString(), MarsColony.IsInsult(rival, luxury) ? -1 : MarsColony.Delight(rival, luxury));
        json.WriteEndObject();
    }
}
