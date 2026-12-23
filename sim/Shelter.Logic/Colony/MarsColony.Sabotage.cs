using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// WHAT TO SABOTAGE (asked for, 2026-12-23). Once a scout has seen their buildings you pick one. Each hurts them
    /// in its own way, and one that a turret or a barracks looks out on is harder to get near. Without a target it is
    /// whatever weapons they come across.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>How much a spy has to know before there is a choice.</summary>
        public const int IntelForTargets = 3;
        public const int SolsWrecked = 30;
        private const double PerWatcher = .12, HelpInTheDark = .1, HelpWithoutTurret = .12;
        private const double FoodLost = 50.0, Hunger = 14.0;
        private const int ResearchLost = 80, DarkSols = 15, GroundedSols = 40;

        public bool IsDown(Rival rival, string building)
        {
            return rival.Down.TryGetValue(building, out int until) && Sol < until;
        }

        public List<RivalBuilding> BaseOf(Rival rival)
        {
            return RivalBase.LayOut(rival.Id, StrengthAsKnown(rival), name => IsDown(rival, name));
        }

        /// <summary>The same, as it is this very moment: what a drone overhead sees.</summary>
        public List<RivalBuilding> BaseSeenFromAbove(Rival rival)
        {
            return RivalBase.LayOut(rival.Id, rival.Strength, name => IsDown(rival, name));
        }

        /// <summary>Null, or why nobody can go for that.</summary>
        private string WhyNotTarget(Rival rival, string building)
        {
            if (string.IsNullOrEmpty(building)) return null;
            if (rival.Intel < IntelForTargets) return "scout them first";
            if (building == RivalBase.Dome || BaseOf(rival).All(b => b.Name != building)) return "that is not there";
            return IsDown(rival, building) ? "it is wrecked already" : null;
        }

        /// <summary>What the place itself adds to the odds, or takes away.</summary>
        private double OddsAt(Rival rival, string building)
        {
            double dark = IsDown(rival, RivalBase.Reactor) ? HelpInTheDark : 0.0;
            RivalBuilding target = BaseOf(rival).FirstOrDefault(b => b.Name == building);
            return target == null ? dark : dark - target.Watchers * PerWatcher;
        }

        /// <summary>Does the damage. Answers with what it means for them.</summary>
        private string Wreck(Rival rival, string building)
        {
            if (string.IsNullOrEmpty(building) || building == RivalBase.Barracks) WreckWeapons(rival);
            else Stir(rival, 6.0);
            if (string.IsNullOrEmpty(building)) return "weapons at " + rival.Name + ". Their next raid is late, and weaker";
            rival.Down[building] = Sol + SolsWrecked;
            return "the " + building.ToLowerInvariant() + " at " + rival.Name + ". " + Damage(rival, building);
        }

        private string Damage(Rival rival, string building)
        {
            switch (building)
            {
                case RivalBase.Greenhouse:
                    rival.Stores = Math.Max(0.0, rival.Stores - FoodLost);
                    Stir(rival, Hunger);
                    return "They are short of food, and angry about it";
                case RivalBase.Reactor:
                    rival.NextRaidSol = Math.Max(rival.NextRaidSol, Sol) + DarkSols;
                    return "They sit in the dark. It is easier to sneak in";
                case RivalBase.Institute:
                    rival.ResearchLost += ResearchLost;
                    return "Their research is gone, and their weapons fall behind";
                case RivalBase.Turret:
                    return "An attack is easier now";
                case RivalBase.HopperPad:
                    rival.NextRaidSol = Math.Max(rival.NextRaidSol, Sol) + GroundedSols;
                    return "They cannot fly raiders out for a long time";
                default:
                    return "No new soldiers for now, and their next raid is weaker";
            }
        }

        /// <summary>Hungry, or with nowhere to train, they get no stronger.</summary>
        private bool CanGrow(Rival rival)
        {
            return !IsDown(rival, RivalBase.Barracks) && !IsDown(rival, RivalBase.Greenhouse);
        }
    }
}
