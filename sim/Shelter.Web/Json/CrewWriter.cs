using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Crew;

/// <summary>Everybody alive.</summary>
internal static class CrewWriter
{
    private static readonly IReadOnlyList<Field> AllFields =
        Enumerable.Range(0, Experience.Fields).Select(index => (Field)index).ToList();

    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("crew");
        foreach (CrewMember member in colony.LivingCrew) WriteMember(json, colony, member);
        json.WriteEndArray();
    }

    private static void WriteMember(Utf8JsonWriter json, MarsColony colony, CrewMember member)
    {
        json.WriteStartObject();
        json.WriteString("id", member.Id);
        json.WriteString("name", member.Name);
        if (member.IsHumanoid) json.WriteBoolean("humanoid", true);
        json.WriteNumbers("levels", AllFields.Select(field => member.LevelIn(field)));
        json.WriteNumbers("toNext", AllFields.Select(field => ProgressToNextLevel(member, field)));
        json.WriteBoolean("free", colony.CanDefend(member));
        json.WriteNumber("weapon", member.Weapon);
        json.WriteNumber("armour", member.Armour);
        if (member.Gun != null)
        {
            json.WritePropertyName("gun");
            LuxuryWriter.WriteItem(json, member.Gun);
        }
        if (member.From != "") json.WriteString("from", member.From);
        if (member.HasJetpack) json.WriteBoolean("jet", true);
        json.WriteNumbers("talents", member.Talents.Select(talent => (int)talent));
        json.WriteString("noLesson", Phrases.Sentence(colony.WhyNoLesson(member)));
        json.WriteNumber("experience", member.OverallExperience);
        if (colony.CanTalk(member)) json.WriteBoolean("canTalk", true);
        if (colony.CanMoveAway(member)) json.WriteBoolean("canMove", true);
        json.WriteNumber("dose", Math.Round(member.CumulativeDoseMSv));
        json.WriteNumber("infirm", member.SolsInfirm);
        json.WriteNumber("order", (int)MarsColony.RoleOf(member));
        json.WriteBoolean("eva", member.CanEva);
        WriteWhereabouts(json, colony, member);
        json.WriteEndObject();
    }

    private static void WriteWhereabouts(Utf8JsonWriter json, MarsColony colony, CrewMember member)
    {
        json.WriteString("doing", DescribeActivity(colony, member));
        if (member.Watching != null) json.WriteString("watching", member.Watching);
        string captor = colony.HeldBy(member.Id);
        if (captor != null) json.WriteString("heldBy", captor);
        if (member.Assignment == AssignmentKind.Module) json.WriteString("at", member.AssignedModuleId);
        if (member.HeldBackReason != null) json.WriteString("why", member.HeldBackReason);
    }

    private static string DescribeActivity(MarsColony colony, CrewMember member)
    {
        if (member.IsInjured) return "Recovering";
        if (MarsColony.IsOutThere(member)) return "OutpostGuard";
        if (member.Assignment != AssignmentKind.Module) return member.Assignment.ToString();
        return colony.ModuleById(member.AssignedModuleId)?.Definition.DisplayName ?? "Module";
    }

    /// <summary>From 0 to 1, where 1 also means there is nothing left to learn.</summary>
    private static double ProgressToNextLevel(CrewMember member, Field field)
    {
        int level = member.LevelIn(field);
        if (level >= Experience.MaxLevel) return 1.0;
        double reached = Experience.NeededFor(level);
        double needed = Experience.NeededFor(level + 1);
        return Math.Round((member.ExperienceIn(field) - reached) / (needed - reached), 2);
    }
}
