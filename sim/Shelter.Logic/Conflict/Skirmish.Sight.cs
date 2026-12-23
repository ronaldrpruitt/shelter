using System;
using System.Linq;

namespace Shelter.Logic.Conflict
{
    /// <summary>WHO CAN SEE WHOM, and from how far.</summary>
    public sealed partial class Skirmish
    {
        /// <summary>The share of a building's radius that blocks the view.</summary>
        private const double SolidShare = 0.8;

        /// <summary>Nearest enemy in range with no building in the way.</summary>
        private Fighter NearestVisibleFoe(Fighter fighter)
        {
            Fighter nearest = null;
            double nearestDistance = ReachOf(fighter);
            foreach (Fighter other in Fighters)
            {
                if (other.Friendly == fighter.Friendly || !other.Active) continue;
                double distance = Distance(fighter, other);
                if (distance > nearestDistance || IsBlocked(fighter, other)) continue;
                nearestDistance = distance;
                nearest = other;
            }
            return nearest;
        }

        private double ReachOf(Fighter fighter)
        {
            bool isGuided = fighter.Friendly
                && Structures.Any(s => s.Tower && !s.Wrecked && Distance(fighter, s) < s.Sensor);
            return fighter.Range + (isGuided ? TowerRange : 0.0);
        }

        /// <summary>At a barricade or the wall. A turret cannot duck.</summary>
        private bool IsBehindCover(Fighter fighter)
        {
            return !fighter.Turret
                && Structures.Any(s => (s.Cover || s.Wall) && !s.Wrecked && Distance(fighter, s) < s.Radius + PostRange);
        }

        private bool IsBlocked(Fighter from, Fighter to)
        {
            return IsBehindRidge(from, to) || IsBehindRidge(to, from) || Structures.Any(s => StandsBetween(s, from, to));
        }

        /// <summary>A ridge in the way hides both ends from each other.</summary>
        private static bool IsBehindRidge(Fighter from, Fighter to)
        {
            if (from.Sight == null || from.Sight.Length == 0) return false;
            double turn = Math.Atan2(to.Z - from.Z, to.X - from.X) / (2 * Math.PI);
            if (turn < 0) turn += 1.0;
            int direction = (int)Math.Round(turn * from.Sight.Length) % from.Sight.Length;
            return Distance(from, to) > from.Sight[direction];
        }

        private static bool StandsBetween(Structure building, Fighter from, Fighter to)
        {
            if (building.Cover || building.Tower || building.Wall) return false;
            bool isOneOfThem = building.Id == from.Id || building.Id == to.Id;
            if (isOneOfThem) return false;          // a turret does not block itself

            double radius = building.Radius * SolidShare;
            // Someone working right against a wall is in the open on that side.
            if (Distance(from, building) < radius || Distance(to, building) < radius) return false;
            return DistanceToLine(building, from, to) < radius;
        }

        /// <summary>From the middle of the building to the nearest point on the straight line between two fighters.</summary>
        private static double DistanceToLine(Structure building, Fighter from, Fighter to)
        {
            double dx = to.X - from.X;
            double dz = to.Z - from.Z;
            double lengthSquared = dx * dx + dz * dz;
            double along = lengthSquared <= 0.0
                ? 0.0
                : ((building.X - from.X) * dx + (building.Z - from.Z) * dz) / lengthSquared;
            double share = Math.Max(0.0, Math.Min(1.0, along));
            return Distance(from.X + dx * share, from.Z + dz * share, building.X, building.Z);
        }

        private static double Distance(Fighter from, Fighter to) { return Distance(from.X, from.Z, to.X, to.Z); }

        private static double Distance(Fighter from, Structure to) { return Distance(from.X, from.Z, to.X, to.Z); }

        private static double Distance(double fromX, double fromZ, double toX, double toZ)
        {
            return Math.Sqrt((fromX - toX) * (fromX - toX) + (fromZ - toZ) * (fromZ - toZ));
        }
    }
}
