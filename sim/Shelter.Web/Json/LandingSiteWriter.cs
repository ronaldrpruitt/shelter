using System.Text.Json;
using Shelter.Logic.Map;

/// <summary>The places a new game can start.</summary>
internal static class LandingSiteWriter
{
    public static void WriteAll(Utf8JsonWriter json)
    {
        json.WriteStartArray();
        foreach (LandingSite site in LandingSites.All) WriteSite(json, site);
        json.WriteEndArray();
    }

    private static void WriteSite(Utf8JsonWriter json, LandingSite site)
    {
        json.WriteStartObject();
        json.WriteString("id", site.Id);
        json.WriteString("name", site.Name);
        json.WriteString("blurb", site.Blurb);
        json.WriteString("landmark", site.Landmark);
        json.WriteString("advantage", site.Advantage);
        json.WriteString("cost", site.Cost);
        json.WriteNumber("defence", site.Defence);
        json.WriteNumber("effort", site.BuildEffort);
        json.WriteStartArray("lines");
        foreach (BriefingLine line in SiteBriefing.For(site))
        {
            json.WriteStartObject();
            json.WriteString("label", line.Label);
            json.WriteNumber("rating", line.Rating);
            json.WriteString("verdict", line.Verdict);
            json.WriteBoolean("good", line.HigherIsBetter);
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteEndObject();
    }
}
