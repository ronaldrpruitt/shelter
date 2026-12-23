using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Resources;

/// <summary>The few JSON shapes that every writer needs.</summary>
internal static class JsonText
{
    /// <summary>Runs the writer and answers with the JSON it wrote.</summary>
    public static string Build(Action<Utf8JsonWriter> write)
    {
        using MemoryStream buffer = new MemoryStream();
        using (Utf8JsonWriter json = new Utf8JsonWriter(buffer)) write(json);
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    public static void WriteStrings(this Utf8JsonWriter json, string key, IEnumerable<string> values)
    {
        json.WriteStartArray(key);
        foreach (string value in values) json.WriteStringValue(value);
        json.WriteEndArray();
    }

    public static void WriteNumbers(this Utf8JsonWriter json, string key, IEnumerable<int> values)
    {
        json.WriteStartArray(key);
        foreach (int value in values) json.WriteNumberValue(value);
        json.WriteEndArray();
    }

    public static void WriteNumbers(this Utf8JsonWriter json, string key, IEnumerable<double> values)
    {
        json.WriteStartArray(key);
        foreach (double value in values) json.WriteNumberValue(value);
        json.WriteEndArray();
    }

    /// <summary>The people behind the ids. An id nobody answers to is written as it is.</summary>
    public static void WriteCrewNames(
        this Utf8JsonWriter json, string key, IEnumerable<string> crewIds, MarsColony colony)
    {
        json.WriteStrings(key, crewIds.Select(id => colony.CrewById(id)?.Name ?? id));
    }

    public static void WriteResources(
        this Utf8JsonWriter json, string key, IEnumerable<KeyValuePair<ResourceKind, double>> amounts)
    {
        json.WriteStartObject(key);
        foreach (KeyValuePair<ResourceKind, double> entry in amounts)
        {
            json.WriteNumber(Phrases.NameOf(entry.Key), Math.Round(entry.Value, 1));
        }
        json.WriteEndObject();
    }
}
