using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shelter.Logic.Conflict;

/// <summary>Reads the flat strings the browser sends.</summary>
internal static class Arguments
{
    public static List<string> Ids(string csv)
    {
        return csv.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    /// <summary>
    /// Buildings as id,x,z,radius joined by semicolons.
    /// A turret adds how far it sees each way, split by bars.
    /// </summary>
    public static List<Structure> Structures(string ground)
    {
        return ground.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(ParseStructure).ToList();
    }

    /// <summary>Moves the fighters to id,x,z joined by semicolons. An x of "gone" means they got away.</summary>
    public static void MoveFighters(Skirmish fight, string positions)
    {
        foreach (string position in positions.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = position.Split(',');
            Fighter fighter = fight.Fighters.FirstOrDefault(candidate => candidate.Id == parts[0]);
            if (fighter == null) continue;
            if (parts[1] == "gone")
            {
                fighter.Gone = true;
                continue;
            }
            fighter.X = Number(parts[1]);
            fighter.Z = Number(parts[2]);
        }
    }

    private static Structure ParseStructure(string text)
    {
        string[] parts = text.Split(',');
        return new Structure
        {
            Id = parts[0],
            X = Number(parts[1]),
            Z = Number(parts[2]),
            Radius = Number(parts[3]),
            Sight = parts.Length > 4 ? parts[4].Split('|').Select(Number).ToArray() : null,
        };
    }

    private static double Number(string text)
    {
        return double.Parse(text, CultureInfo.InvariantCulture);
    }
}
