using System;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

/// <summary>The places we hold away from the base.</summary>
internal static class OutpostWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray("outposts");
        foreach (OutpostInstance outpost in colony.Outposts) WriteOutpost(json, colony, outpost);
        json.WriteEndArray();
    }

    private static void WriteOutpost(Utf8JsonWriter json, MarsColony colony, OutpostInstance outpost)
    {
        json.WriteStartObject();
        json.WriteString("id", outpost.Id);
        json.WriteNumber("bunks", outpost.Definition.Bunks);
        json.WriteBoolean("silent", outpost.Silent);
        if (outpost.Seen) json.WriteNumber("raiders", outpost.Raiders);
        if (outpost.Seen && outpost.IsTaken) WriteHolders(json, colony, outpost);
        json.WriteString("name", colony.TitleOf(outpost));
        if (outpost.SiteId != null) json.WriteString("site", outpost.SiteId);
        json.WriteNumber("slots", outpost.OpenSlots);
        json.WriteStrings("guards", colony.LivingCrew
            .Where(member => member.Watching == outpost.Id)
            .Select(member => member.Name));
        json.WriteCrewNames("staff", outpost.AssignedCrewIds, colony);
        json.WriteResources("makes", outpost.Definition.ProductionPerSol);
        if (colony.IsWonBase(outpost)) WriteBuildings(json, colony, outpost);
        json.WriteEndObject();
    }

    /// <summary>A base that was theirs: every building, and what it does for us.</summary>
    private static void WriteBuildings(Utf8JsonWriter json, MarsColony colony, OutpostInstance outpost)
    {
        json.WriteNumber("locals", outpost.Locals);
        json.WriteStartArray("buildings");
        foreach (WonBuilding building in colony.BuildingsAt(outpost))
        {
            json.WriteStartObject();
            json.WriteString("name", building.Place.Name);
            json.WriteNumber("x", building.Place.X);
            json.WriteNumber("y", building.Place.Y);
            if (building.Kind.HasValue) json.WriteString("kind", Phrases.NameOf(building.Kind.Value));
            json.WriteNumber("perSol", building.PerSol);
            json.WriteBoolean("job", building.NeedsWorker);
            json.WriteBoolean("works", building.Works);
            json.WriteBoolean("down", colony.IsDown(colony.RivalById(outpost.SiteId), building.Place.Name));
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteStartArray("offers");
        foreach (WonWork work in colony.OffersAt(outpost).Where(work => work.Name != outpost.Work))
        {
            json.WriteStartObject();
            json.WriteString("name", work.Name);
            json.WriteNumber("cost", colony.CostOf(outpost, work));
            json.WriteNumber("sols", colony.SolsFor(outpost, work));
            string refusal = colony.WhyCannotBuildAt(outpost, work);
            if (refusal != null) json.WriteString("why", Phrases.Sentence(refusal));
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteBoolean("rail", colony.HasRail(outpost));
        json.WriteNumber("usesPower", colony.UsedAt(outpost, ResourceKind.Power));
        json.WriteNumber("usesFood", colony.UsedAt(outpost, ResourceKind.Food));
        if (outpost.Work == null) return;
        json.WriteString("work", outpost.Work);
        json.WriteNumber("workLeft", Math.Max(1, outpost.WorkDueSol - colony.Sol));
        json.WriteNumber("workSols", colony.SolsFor(outpost, WonWork.Find(outpost.Work)));
    }

    private static void WriteHolders(Utf8JsonWriter json, MarsColony colony, OutpostInstance outpost)
    {
        json.WriteString("heldBy", colony.RivalById(outpost.RaidedBy)?.Name ?? "Raiders");
        json.WriteBoolean("theirWorker", outpost.TheirWorker);
    }
}
