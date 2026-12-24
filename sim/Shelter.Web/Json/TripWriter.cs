using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Resources;

/// <summary>Trips: the ones under way, the ones that just ended, and what a team would bring to the next.</summary>
internal static class TripWriter
{
    public static void WriteTeams(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("trips");
        foreach (Expedition trip in colony.Expeditions) WriteTeam(json, colony, trip);
        json.WriteEndArray();
    }

    private static void WriteTeam(Utf8JsonWriter json, MarsColony colony, Expedition trip)
    {
        json.WriteStartObject();
        json.WriteString("site", trip.SiteId);
        json.WriteString("way", trip.Way.ToString());
        json.WriteString("phase", trip.Phase.ToString());
        json.WriteNumber("sols", Math.Max(0, trip.DueSol - colony.Sol));
        json.WriteNumber("leg", trip.LegSols);
        json.WriteStrings("ids", trip.CrewIds);
        json.WriteCrewNames("team", trip.CrewIds, colony);
        json.WriteNumber("guards", trip.GuardIds.Count);
        json.WriteEndObject();
    }

    /// <summary>How a team would go, how long that takes, or why it cannot.</summary>
    public static void WritePlan(Utf8JsonWriter json, TripPlan plan)
    {
        json.WriteStartObject();
        json.WriteString("way", plan.Way.ToString());
        json.WriteNumber("fuel", plan.Fuel);
        json.WriteNumber("sols", plan.Sols);
        if (plan.Refusal != null) json.WriteString("why", Phrases.Sentence(plan.Refusal));
        json.WriteEndObject();
    }

    /// <summary>The cards the player reads when teams come home.</summary>
    public static void WriteLast(Utf8JsonWriter json, IEnumerable<TripReport> trips)
    {
        json.WriteStartArray();
        foreach (TripReport trip in trips)
        {
            json.WriteStartObject();
            WriteOutcome(json, trip);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    public static void WriteTeamWorth(
        Utf8JsonWriter json, IReadOnlyCollection<CrewMember> team, IEnumerable<CrewMember> guards)
    {
        int extraPeople = Math.Max(0, team.Count - 1);
        int bestScout = team.Select(member => member.LevelIn(Field.Scouting)).DefaultIfEmpty(0).Max();

        json.WriteStartObject();
        json.WriteNumber("haul", Deployment.CarryPerExtraPerson * extraPeople);
        json.WriteNumber("odds", Deployment.OddsPerExtraPerson * extraPeople + Deployment.OddsPerScoutLevel * bestScout);
        json.WriteNumber("guarded", MarsColony.EscortSafety(guards));
        json.WriteNumber("haulEach", Deployment.CarryPerExtraPerson);
        json.WriteNumber("oddsEach", Deployment.OddsPerExtraPerson);
        json.WriteNumber("oddsLevel", Deployment.OddsPerScoutLevel);
        json.WriteEndObject();
    }

    private static void WriteOutcome(Utf8JsonWriter json, TripReport trip)
    {
        DeploymentOutcome outcome = trip.Outcome;
        json.WriteString("site", outcome.Site.Id);
        json.WriteString("kind", MarsColony.Plainly(outcome.Site.Kind));
        json.WriteBoolean("lost", outcome.Lost);
        json.WriteBoolean("cargo", outcome.Cargo);
        json.WriteNumber("wasted", Math.Round(outcome.WastedForLackOfStorage));

        json.WriteStartObject("haul");
        foreach (KeyValuePair<ResourceKind, double> banked in trip.Haul)
        {
            json.WriteNumber(Phrases.NameOf(banked.Key), Math.Round(banked.Value));
        }
        json.WriteEndObject();

        json.WriteStrings("hurt", outcome.Injured);
        json.WriteStrings("found", trip.Survey == "" ? outcome.Found : outcome.Found.Prepend(trip.Survey));
    }
}
