using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;

/// <summary>Every gang we know of: we found their camp, they robbed us, or there is a price on their heads.</summary>
internal static class GangWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("gangs");
        foreach (Gang gang in colony.Gangs.Where(g => g.IsKnown || g.Reward > 0 || g.CostYou > 0 || colony.ManhuntFor(g.Id) != null)) WriteGang(json, colony, gang);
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
        json.WriteBoolean("hungry", colony.AreOnlyHungry(gang));
        json.WriteNumber("homeCost", MarsColony.HomeCost * gang.Men);
        json.WriteString("noHome", Phrases.Sentence(colony.WhyNoHomeFor(gang)));
        json.WriteNumber("rank", Math.Max(0, gang.Rank));
        json.WriteNumber("costYou", Math.Round(gang.CostYou));
        json.WriteNumber("huntCost", Math.Round(gang.HuntCost));
        json.WriteStartArray("goods");
        foreach (string item in gang.Goods) LuxuryWriter.WriteItem(json, item);
        json.WriteEndArray();
        json.WriteBoolean("robot", gang.HasRobot);
        if (colony.ManhuntFor(gang.Id) is { } hunt) WriteHunt(json, colony, hunt);
        json.WriteEndObject();
    }

    private static void WriteHunt(Utf8JsonWriter json, MarsColony colony, Operation hunt)
    {
        Pursuit pursuit = hunt.Pursuit;
        json.WriteStartObject("hunt");
        json.WriteString("id", hunt.CrewIds[0]);
        json.WriteNumber("left", Math.Round(pursuit.Budget - pursuit.Spent));
        json.WriteNumber("trail", Math.Round(pursuit.Trail, 2));
        json.WriteBoolean("broke", pursuit.IsBroke);
        json.WriteBoolean("ending", hunt.ReturnSol < int.MaxValue);
        if (hunt.IsAtCamp)
        {
            json.WriteNumber("watching", Math.Max(1, pursuit.InSightUntilSol - colony.Sol));
            json.WriteNumber("arrest", colony.ManhuntOdds(hunt, Verdict.Arrest));
            json.WriteNumber("kill", colony.ManhuntOdds(hunt, Verdict.Kill));
        }
        json.WriteNumber("facing", MarsColony.Facing(hunt, colony.GangById(hunt.RivalId)));
        json.WriteEndObject();
    }
}
