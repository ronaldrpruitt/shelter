using System;
using System.Text.Json;
using Shelter.Logic.Colony;

/// <summary>Dust, storms and flares.</summary>
internal static class WeatherWriter
{
    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteNumber("dust", colony.Dust);
        json.WriteStartObject("weather");
        json.WriteBoolean("storm", colony.Weather.IsStorming);
        json.WriteNumber("intensity", colony.Weather.StormIntensity);
        json.WriteNumber("flare", colony.FlareLeft);
        json.WriteNumber("flareIn", colony.FlareWarning);
        json.WriteBoolean("flareSafe", colony.SafeFromFlares);
        json.WriteNumber("left", colony.Weather.StormSolsRemaining);
        json.WriteNumber("warning", colony.Weather.StormWarningSols);
        json.WriteNumber("temp", Math.Round(colony.Weather.TemperatureC));
        json.WriteString("season", colony.Weather.Season.ToString());
        json.WriteNumber("seasonLeft", colony.Weather.SolsLeftInSeason);
        json.WriteBoolean("costsHeat", colony.HeatingDemand > 1.05);
        json.WriteString("text", colony.Weather.Conditions);
        json.WriteEndObject();
    }
}
