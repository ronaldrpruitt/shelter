using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;

/// <summary>What the team that just came home brought, in words the player reads.</summary>
internal sealed class TripReport
{
    /// <summary>Less than this is not worth telling.</summary>
    private const double WorthTelling = 0.5;

    public TripReport(DeploymentOutcome outcome)
    {
        Outcome = outcome;
        Survey = outcome.Surveyed ? DescribeSurvey(outcome.Site.Kind) : "";
    }

    public DeploymentOutcome Outcome { get; }

    /// <summary>What the survey turned up, without a full stop. Empty when it was nothing special.</summary>
    public string Survey { get; }

    public string Headline
    {
        get
        {
            string survey = Survey == "" ? "" : ". " + Survey;
            return "The team is home" + DescribeReturn() + survey;
        }
    }

    public IEnumerable<KeyValuePair<ResourceKind, double>> Haul
    {
        get { return Outcome.Banked.Where(banked => banked.Value > WorthTelling); }
    }

    private string DescribeReturn()
    {
        if (Outcome.Lost) return ", hurt and empty-handed";
        List<string> haul = Haul
            .Select(banked => "+" + banked.Value.ToString("F0") + " " + Phrases.NameOf(banked.Key).ToLowerInvariant())
            .ToList();
        if (Outcome.Cargo) haul.Add("the supplies");
        return haul.Count == 0 ? "" : ": " + string.Join(", ", haul);
    }

    private static string DescribeSurvey(MapSiteKind kind)
    {
        return kind switch
        {
            MapSiteKind.IceDeposit => "They found ice you can mine",
            MapSiteKind.OreDeposit => "They found ore you can mine",
            MapSiteKind.HighGround => "The ridge has a clear view of Earth",
            MapSiteKind.SignalSource => "Somebody lived there",
            MapSiteKind.Anomaly => "Nobody can explain what they saw",
            _ => "",
        };
    }
}
