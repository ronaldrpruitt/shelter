using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Map;
using Shelter.Logic.Presentation;

/// <summary>The drone being flown by hand, and the ground under it.</summary>
internal static class FlightWriter
{
    /// <summary>The drone's state and anything that came into view. No flight reads as a drone that is down.</summary>
    public static void WriteFlight(Utf8JsonWriter json, MarsColony colony, IEnumerable<News> seen)
    {
        Flight flight = colony.Flying;
        json.WriteStartObject();
        json.WriteNumber("battery", flight == null ? 0 : flight.Battery / flight.Full);
        json.WriteNumber("left", flight?.Battery ?? 0);
        json.WriteNumber("hull", flight?.Hull ?? 0);
        json.WriteBoolean("down", flight == null || flight.Down);
        json.WriteBoolean("home", colony.CanLand);
        json.WriteBoolean("armed", colony.DronesArmed);
        json.WriteNumber("missiles", flight?.Missiles ?? 0);
        if (flight?.Why != null) json.WriteString("why", flight.Why);
        json.WriteStartArray("seen");
        foreach (News sighting in seen)
        {
            json.WriteStartObject();
            json.WriteString("id", sighting.Kind);
            json.WriteString("text", sighting.Text);
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteEndObject();
    }

    /// <summary>Everything out there, found or not. Only for drawing it under a flying drone.</summary>
    public static void WriteGround(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartArray();
        foreach (MapMarker marker in MapPresenter.Layout(colony)) WriteSite(json, colony, marker);
        foreach (Rival rival in colony.Rivals)
        {
            if (!rival.Beaten || HasOutpostAt(colony, rival.Id)) WriteRivalBase(json, colony, rival);
        }
        json.WriteEndArray();
    }

    private static void WriteSite(Utf8JsonWriter json, MarsColony colony, MapMarker marker)
    {
        MapSite site = colony.Map.ById(marker.SiteId);
        string kind = marker.Kind == MapMarkerKind.Unknown ? site.Kind.ToString() : marker.Kind.ToString();
        WriteLandmark(json, marker.SiteId, kind, marker.X, marker.Y, site.IsKnown, HasOutpostAt(colony, marker.SiteId));
    }

    private static void WriteRivalBase(Utf8JsonWriter json, MarsColony colony, Rival rival)
    {
        double x = Math.Cos(rival.Angle) * rival.Distance;
        double y = Math.Sin(rival.Angle) * rival.Distance;
        WriteLandmark(json, rival.Id, "Rival", x, y, known: true, own: rival.Beaten, colony, rival);
    }

    private static void WriteLandmark(
        Utf8JsonWriter json, string id, string kind, double x, double y, bool known, bool own,
        MarsColony colony = null, Rival rival = null)
    {
        json.WriteStartObject();
        json.WriteString("id", id);
        json.WriteString("kind", kind);
        json.WriteNumber("x", x);
        json.WriteNumber("y", y);
        json.WriteBoolean("known", known);
        json.WriteBoolean("own", own);
        if (rival != null)
        {
            json.WriteBoolean("ready", colony.IsReadyForDrones(rival));
            json.WriteBoolean("shielded", colony.HasShield(rival));
            RivalWriter.WriteBaseFromAbove(json, "base", colony, rival);
        }
        json.WriteEndObject();
    }

    private static bool HasOutpostAt(MarsColony colony, string siteId)
    {
        return colony.Outposts.Any(outpost => outpost.SiteId == siteId);
    }
}
