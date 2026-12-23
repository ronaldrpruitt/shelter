using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Map;
using Shelter.Logic.Outposts;
using Shelter.Logic.Presentation;

/// <summary>The map: how far we reach and what we know is out there.</summary>
internal static class MapWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        MapRings rings = MapPresenter.Rings(colony);
        json.WriteNumber("reach", colony.EffectiveReach);
        json.WriteNumber("reachRadius", rings.NetworkReachRadius);
        json.WriteNumbers("rings", rings.RingRadii);
        json.WriteStartArray("map");
        foreach (MapMarker marker in MapPresenter.Markers(colony)) WriteMarker(json, colony, marker);
        json.WriteEndArray();
    }

    private static void WriteMarker(Utf8JsonWriter json, MarsColony colony, MapMarker marker)
    {
        MapSite site = colony.Map.ById(marker.SiteId);
        json.WriteStartObject();
        json.WriteString("id", marker.SiteId);
        json.WriteString("name", marker.Label);
        json.WriteNumber("ring", marker.Ring);
        json.WriteNumber("x", marker.X);
        json.WriteNumber("y", marker.Y);
        json.WriteString("kind", marker.Kind.ToString());
        json.WriteString("state", marker.State.ToString());
        json.WriteBoolean("reachable", marker.Reachable);
        if (!string.IsNullOrEmpty(marker.Unreachable)) json.WriteString("why", Phrases.Sentence(marker.Unreachable));
        json.WriteString("terrain", marker.Terrain);
        if (site.Kind == MapSiteKind.BaseSpot) json.WriteBoolean("rough", site.Terrain == TerrainKind.Highland);
        json.WriteNumber("yield", marker.KnownYield);
        json.WriteBoolean("charted", site.Charted);
        json.WriteBoolean("deposit", site.State == MapSiteState.Surveyed && site.IsDeposit);
        json.WriteStrings("outposts", OutpostCatalog.All
            .Where(definition => MarsColony.Suits(definition, site))
            .Select(definition => definition.DisplayName));
        json.WriteNumber("fuel", colony.TripFuel(site));
        json.WriteBoolean("walk", MarsColony.IsWalk(site));
        json.WriteEndObject();
    }
}
