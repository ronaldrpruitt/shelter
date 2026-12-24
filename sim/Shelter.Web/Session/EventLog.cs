using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

/// <summary>What happened, in words, in the order the player reads it.</summary>
internal sealed class EventLog
{
    private readonly List<(string Kind, string Text)> _events = new List<(string, string)>();

    /// <summary>Everything one sol brought. wellStocked is what the stores still held before it.</summary>
    public void AddSol(MarsColony colony, TickReport report, ICollection<ResourceKind> wellStocked)
    {
        AddBaseNews(colony, report);
        AddArrivals(colony, report);
        foreach (ResourceKind kind in report.Shortfalls.Keys.Where(wellStocked.Contains))
        {
            Add("short", Phrases.NameOf(kind) + " is short");
        }
        AddNewsAndPromotions(report);
        if (report.DroneFound != null)
        {
            Add("drone", "The drone found " + MarsColony.Plainly(report.DroneFound.Kind) + " at " + report.DroneFound.Name);
        }
    }

    public void AddTrip(TripReport trip)
    {
        DeploymentOutcome outcome = trip.Outcome;
        Add("home", trip.Headline);
        foreach (string found in outcome.Found) Add("found", found);
        if (outcome.WastedForLackOfStorage > 0.5)
        {
            Add("short", outcome.WastedForLackOfStorage.ToString("F0") + " did not fit in your stores");
        }
        foreach (string name in outcome.Injured) Add("crew", name + " was hurt on the trip");
        foreach (Promotion promotion in outcome.Promotions) AddPromotion(promotion);
    }

    public void AddScan(int contacts)
    {
        if (contacts > 0) Add("scan", contacts + " new contact" + (contacts > 1 ? "s" : "") + " on the map");
    }

    public void AddRaid(TickReport report)
    {
        foreach (string death in report.Deaths) Add("death", death);
        foreach (string change in report.CrewStatusChanges) Add("crew", change);
        AddNewsAndPromotions(report);
    }

    public string ToJson()
    {
        return JsonText.Build(json =>
        {
            json.WriteStartArray();
            foreach ((string kind, string text) in _events)
            {
                json.WriteStartObject();
                json.WriteString("kind", kind);
                json.WriteString("text", text);
                json.WriteEndObject();
            }
            json.WriteEndArray();
        });
    }

    private void AddBaseNews(MarsColony colony, TickReport report)
    {
        string ModuleName(string id) => colony.ModuleById(id)?.Definition.DisplayName ?? id;

        foreach (string death in report.Deaths) Add("death", death);
        foreach (string id in report.ModulesFailed) Add("fail", ModuleName(id) + " has broken down");
        foreach (string id in report.ModulesRepaired) Add("good", ModuleName(id) + " is running again");
        foreach (string change in report.CrewStatusChanges) Add("crew", change);
        if (report.ConstructionCompleted != null) Add("built", report.ConstructionCompleted + " finished");
    }

    private void AddArrivals(MarsColony colony, TickReport report)
    {
        if (report.ContactEstablished) Add("contact", "Earth is listening");
        if (report.SupplyDropLanded != null) Add("drop", report.SupplyDropLanded + " is down on the surface");
        if (report.RivalClaimed != null) Add("claim", (report.ClaimedBy ?? "Someone else") + " claimed " + report.RivalClaimed);
        if (report.DustDevilCleaned) Add("good", "A dust devil swept the panels clean");
    }

    private void AddNewsAndPromotions(TickReport report)
    {
        foreach (News news in report.News) Add(news.Kind, news.Text);
        foreach (Promotion promotion in report.Promotions) AddPromotion(promotion);
    }

    private void AddPromotion(Promotion promotion)
    {
        string field = promotion.Field.ToString().ToLowerInvariant();
        Add("level", promotion.Name + " is now level " + promotion.Level + " in " + field);
    }

    private void Add(string kind, string text)
    {
        _events.Add((kind, text));
    }
}
