using System.Collections.Generic;
using System.Linq;

namespace Shelter.Logic.Conflict
{
    /// <summary>Proud ones want your ground, wary ones judge you by what you do, kind ones want to get on.</summary>
    public enum Nature { Proud, Wary, Kind }

    /// <summary>One of the colonies there can be, and how it starts out.</summary>
    public sealed class ColonyProfile
    {
        public string Id, Name;
        public Nature Nature;
        public int Strength;
        public double Relation;
    }

    /// <summary>Every colony there can be besides yours. The three in <see cref="RivalIds"/> are in every game.</summary>
    public static class ColonyRoster
    {
        /// <summary>The others: some games have a few of them from the start, and some land later.</summary>
        public static readonly IReadOnlyList<ColonyProfile> Others = new[]
        {
            Profile("Meridian", Nature.Wary, 3, 10.0),
            Profile("Baikal", Nature.Proud, 3, -24.0),
            Profile("Solace", Nature.Kind, 2, 20.0),
            Profile("Kestrel", Nature.Wary, 4, 0.0),
            Profile("Halcyon", Nature.Kind, 2, 26.0),
            Profile("Ironwood", Nature.Proud, 4, -18.0),
            Profile("Cassini", Nature.Wary, 3, 5.0),
        };

        private static ColonyProfile Profile(string name, Nature nature, int strength, double relation)
        {
            return new ColonyProfile
            {
                Id = name.ToLowerInvariant(), Name = name, Nature = nature, Strength = strength, Relation = relation,
            };
        }

        public static Nature NatureOf(string id)
        {
            if (id == RivalIds.Vostok) return Nature.Proud;
            if (id == RivalIds.Aurora) return Nature.Kind;
            return Others.FirstOrDefault(p => p.Id == id)?.Nature ?? Nature.Wary;
        }
    }
}
