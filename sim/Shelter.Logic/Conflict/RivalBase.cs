using System;
using System.Collections.Generic;
using System.Linq;

namespace Shelter.Logic.Conflict
{
    /// <summary>One building of another colony, and where it stands. The dome is at 0, 0.</summary>
    public sealed class RivalBuilding
    {
        public string Name;
        public double X, Y;

        /// <summary>How many turrets and barracks keep an eye on it.</summary>
        public int Watchers;
    }

    /// <summary>What stands at another colony. It follows from how strong they are, so it changes as they do.</summary>
    public static class RivalBase
    {
        public const string Dome = "Dome", Greenhouse = "Greenhouse", Reactor = "Reactor", Institute = "Institute",
            Barracks = "Barracks", Turret = "Gun turret", HopperPad = "Hopper pad";

        /// <summary>A guard sees this far.</summary>
        private const double Sight = 2.1;

        private static readonly double[][] Plots =
        {
            new[] { -1.7, -.9 }, new[] { 1.7, -1.0 }, new[] { -1.6, 1.1 },
            new[] { 1.8, 1.0 }, new[] { .1, -2.0 }, new[] { 0.0, 2.0 },
        };

        public static IEnumerable<string> BuildingsWith(int strength)
        {
            yield return Dome;
            yield return Greenhouse;
            yield return Reactor;
            yield return Institute;
            if (strength >= 3) yield return Barracks;
            if (strength >= 5) yield return Turret;
            if (strength >= 6) yield return HopperPad;
        }

        /// <summary>The same colony is always laid out the same way, and no two are alike.</summary>
        public static List<RivalBuilding> LayOut(string rivalId, int strength, Func<string, bool> isDown)
        {
            int shift = rivalId.Sum(letter => letter);
            int step = shift % 2 == 0 ? 1 : 5; // both visit every one of the six plots
            var buildings = new List<RivalBuilding>();
            foreach (string name in BuildingsWith(strength))
            {
                double[] plot = name == Dome ? new[] { 0.0, 0.0 } : Plots[(shift + step * buildings.Count) % Plots.Length];
                buildings.Add(new RivalBuilding { Name = name, X = plot[0], Y = plot[1] });
            }
            List<RivalBuilding> guards = buildings.Where(b => Guards(b.Name) && !isDown(b.Name)).ToList();
            foreach (RivalBuilding building in buildings)
                building.Watchers = guards.Count(g => Math.Sqrt(Square(g.X - building.X) + Square(g.Y - building.Y)) <= Sight);
            return buildings;
        }

        private static bool Guards(string name) { return name == Barracks || name == Turret; }

        private static double Square(double x) { return x * x; }
    }
}
