using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Shelter.Logic.Colony;
using Shelter.Logic.Modules;

/// <summary>What the laboratory is studying and what it already understands.</summary>
internal static class ScienceWriter
{
    private static readonly IReadOnlyList<Science> AllSciences =
        Enumerable.Range(0, MarsColony.Sciences).Select(index => (Science)index).ToList();

    public static void Write(Utf8JsonWriter json, MarsColony colony)
    {
        json.WriteStartObject("science");
        json.WriteNumber("sols", colony.StudySols);
        json.WriteNumber("done", Math.Round(colony.Studied / MarsColony.StudyWork, 3));
        json.WriteBoolean("lab", colony.BestTier(ModuleType.Laboratory) > 0);
        json.WriteNumbers("finds", colony.Finds.Select(science => (int)science));
        json.WriteNumbers("known", colony.Breakthroughs.Select(science => (int)science));
        json.WriteStrings("names", AllSciences.Select(MarsColony.ScienceName));
        json.WriteStrings("things", AllSciences.Select(MarsColony.FindName));
        json.WriteBoolean("shield", colony.Shielded);
        json.WriteEndObject();
    }
}
