using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;

/// <summary>Every gang we know of: those whose camp we found, and those with a price on their heads.</summary>
internal static class GangWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("gangs");
        foreach (Gang gang in colony.Gangs.Where(g => g.IsKnown || g.Reward > 0)) WriteGang(json, colony, gang);
        json.WriteEndArray();
    }

    private static void WriteGang(Utf8JsonWriter json, MarsColony colony, Gang gang)
    {
        json.WriteStartObject();
        json.WriteString("id", gang.Id);
        json.WriteString("name", gang.Men == 1 ? gang.Leader : gang.Name);
        json.WriteString("leader", gang.Leader);
        json.WriteString("from", gang.From);
        json.WriteBoolean("known", gang.IsKnown);
        json.WriteNumber("reward", gang.Reward);
        json.WriteString("wantedBy", gang.WantedBy);
        json.WriteNumber("angle", gang.Angle);
        json.WriteNumber("distance", gang.Distance);
        json.WriteNumber("men", gang.Men);
        json.WriteNumber("skill", gang.Skill);
        json.WriteNumber("loot", Math.Floor(gang.Loot));
        json.WriteStrings("holds", colony.HeldByGang(gang).Select(c => c.Name));
        json.WriteNumber("joinsIn", Math.Max(0, gang.CaptiveJoinsSol - colony.Sol));
        json.WriteNumber("homeCost", MarsColony.HomeCost * gang.Men);
        json.WriteString("noHome", Phrases.Sentence(colony.WhyNoHomeFor(gang)));
        json.WriteEndObject();
    }
}
