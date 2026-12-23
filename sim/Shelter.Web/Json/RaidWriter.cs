using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;

/// <summary>Raids: the one on its way, and the fight on screen.</summary>
internal static class RaidWriter
{
    public static void WritePending(Utf8JsonWriter json, MarsColony colony)
    {
        if (colony.PendingRaid == null) return;

        Rival attacker = colony.WhoIs(colony.PendingRaid.RivalId);
        json.WriteStartObject("raid");
        json.WriteString("rival", attacker.Name);
        json.WriteNumber("angle", attacker.Angle);
        json.WriteNumber("count", colony.PendingRaid.Count);
        json.WriteEndObject();
    }

    public static void WriteFight(Utf8JsonWriter json, Skirmish fight)
    {
        json.WriteStartObject();
        json.WriteBoolean("over", fight.Over);
        json.WriteBoolean("retreat", fight.Retreating);

        json.WriteStartArray("fighters");
        foreach (Fighter fighter in fight.Fighters) WriteFighter(json, fighter);
        json.WriteEndArray();

        json.WriteStrings("wrecked", fight.Structures.Where(building => building.Wrecked).Select(building => building.Id));

        json.WriteStartObject("wear");
        foreach (Structure building in fight.Structures.Where(building => building.Wear > 0 && !building.Wrecked))
        {
            json.WriteNumber(building.Id, Math.Round(building.Wear, 2));
        }
        json.WriteEndObject();
        json.WriteEndObject();
    }

    private static void WriteFighter(Utf8JsonWriter json, Fighter fighter)
    {
        json.WriteStartObject();
        json.WriteString("id", fighter.Id);
        json.WriteBoolean("ours", fighter.Friendly);
        json.WriteBoolean("turret", fighter.Turret);
        json.WriteBoolean("down", fighter.Down);
        json.WriteBoolean("gone", fighter.Gone);
        json.WriteNumber("hp", fighter.Hp / fighter.MaxHp);
        json.WriteNumber("range", fighter.Range);
        json.WriteNumber("x", Math.Round(fighter.X, 2));
        json.WriteNumber("z", Math.Round(fighter.Z, 2));
        if (fighter.GoalId != null) json.WriteString("goal", fighter.GoalId);
        if (fighter.FoeId != null) json.WriteString("foe", fighter.FoeId);
        if (fighter.ShotAt != null)
        {
            json.WriteString("shot", fighter.ShotAt);
            json.WriteBoolean("hit", fighter.Hit);
        }
        json.WriteEndObject();
    }
}
