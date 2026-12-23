using System;
using System.Linq;

namespace Shelter.Logic.Conflict
{
    /// <summary>WHERE EVERYBODY GOES when no screen is moving them, and what the raiders are after.</summary>
    public sealed partial class Skirmish
    {
        private const double MetresPerSecond = 1.5;

        /// <summary>This far from the middle of the base, a raider has got away.</summary>
        private const double EdgeOfTheField = 66.0;

        /// <summary>Somewhere past the edge, to run towards.</summary>
        private const double FarAway = 90.0;

        /// <summary>How close a raider walks up to a building's edge.</summary>
        private const double StandOff = 1.5;

        /// <summary>How close counts as standing in the hole in the wall: walking there, then going through.</summary>
        private const double InTheHole = 1.0, ThroughTheHole = 1.6;

        /// <summary>Straight-line movement for tests, balance runs and anyone who skips the fight.</summary>
        public void AutoMove(double dt)
        {
            foreach (Fighter fighter in Fighters.Where(f => f.Active && !f.Turret))
            {
                bool standsAndFights = !Retreating && NearestVisibleFoe(fighter) != null;
                if (standsAndFights) continue;
                if (fighter.Friendly) MeetTheRaiders(fighter, dt);
                else MoveRaider(fighter, dt);
            }
        }

        private void MeetTheRaiders(Fighter defender, double dt)
        {
            if (Retreating) return;
            Fighter nearest = Fighters
                .Where(f => !f.Friendly && f.Active)
                .OrderBy(f => Distance(defender, f))
                .FirstOrDefault();
            if (nearest != null) Walk(defender, nearest.X, nearest.Z, dt);
        }

        private void MoveRaider(Fighter raider, double dt)
        {
            Structure goal = StructureById(raider.GoalId);
            if (goal == null) RunAway(raider, dt);
            else WalkUpTo(raider, goal, dt);
        }

        private static void WalkUpTo(Fighter raider, Structure goal, double dt)
        {
            double closeEnough = goal.Wall && goal.Wrecked ? InTheHole : goal.Radius + StandOff;
            if (Distance(raider, goal) >= closeEnough) Walk(raider, goal.X, goal.Z, dt);
        }

        private static void RunAway(Fighter raider, double dt)
        {
            double fromMiddle = Math.Max(1.0, Distance(0, 0, raider.X, raider.Z));
            if (fromMiddle > EdgeOfTheField)
            {
                raider.Gone = true;
                return;
            }
            Walk(raider, raider.X / fromMiddle * FarAway, raider.Z / fromMiddle * FarAway, dt);
        }

        private static void Walk(Fighter fighter, double x, double z, double dt)
        {
            double distance = Math.Max(0.01, Distance(fighter.X, fighter.Z, x, z));
            double step = Math.Min(distance, MetresPerSecond * dt);
            fighter.X += (x - fighter.X) / distance * step;
            fighter.Z += (z - fighter.Z) / distance * step;
        }

        /// <summary>The wall first, and through somebody else's hole if there is one.</summary>
        private string NextGoal(Fighter raider)
        {
            if (raider.Inside) return NearestTarget(raider);
            Structure wall = Structures
                .Where(s => s.Wall)
                .OrderBy(s => s.Wrecked ? 0 : 1)
                .ThenBy(s => Distance(raider, s))
                .FirstOrDefault();
            return wall != null ? wall.Id : NearestTarget(raider);
        }

        private void FindTheGap(Fighter raider)
        {
            if (Retreating) return;
            Structure hole = Structures
                .Where(s => s.Wall && s.Wrecked)
                .OrderBy(s => Distance(raider, s))
                .FirstOrDefault();
            if (hole == null) return;

            raider.GoalId = hole.Id;
            if (Distance(raider, hole) > ThroughTheHole) return;
            raider.Inside = true;
            raider.GoalId = NearestTarget(raider);
        }

        private string NearestTarget(Fighter raider)
        {
            return Structures
                .Where(s => s.Target && !s.Wrecked)
                .OrderBy(s => Distance(raider, s))
                .FirstOrDefault()?.Id;
        }
    }
}
