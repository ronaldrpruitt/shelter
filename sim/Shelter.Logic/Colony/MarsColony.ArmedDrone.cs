using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// MISSILES for the drones (asked for, 2026-12-23). The player flies one over a friend under attack and shoots at
    /// the attackers. The screen knows what stood where a missile came down; what that means is decided here.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double DroneArmsCost = 60.0;
        public const int MissilesPerFlight = 6;

        private const int FewestBesiegers = 3, MostBesiegers = 6;
        private const double MissileBattery = 5.0, StrikeRange = .3, NerveLost = .5;
        private const double TrustPerBuilding = -20.0, TrustPerDefender = -8.0, FireFromEachBesieger = .02;

        /// <summary>Every drone of ours carries missiles.</summary>
        public bool DronesArmed { get; internal set; }

        /// <summary>Null, or why the drones cannot get missiles.</summary>
        public string WhyNoDroneArms()
        {
            if (DronesArmed) return "they are armed";
            if (!WorkingModules(ModuleType.DronePad).Any()) return "needs a drone pad";
            return Affords(DroneArmsCost) ? null : "needs " + DroneArmsCost.ToString("F0") + " materials";
        }

        public string ArmDrones()
        {
            string refusal = WhyNoDroneArms();
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, DroneArmsCost);
            DronesArmed = true;
            return null;
        }

        /// <summary>How many are attacking a friend right now.</summary>
        public int BesiegersOf(Rival friend)
        {
            Rival foe = AttackerOf(friend);
            if (foe == null) return 0;
            int all = Math.Max(FewestBesiegers, Math.Min(MostBesiegers, foe.Strength));
            return Math.Max(1, all - friend.BesiegersDown);
        }

        /// <summary>A missile came down: on so many attackers and defenders, and perhaps on a building.</summary>
        public List<News> Strike(string friendId, int attackers, int defenders, string building)
        {
            List<News> news = new List<News>();
            Rival friend = RivalById(friendId);
            if (!CanStrike(friend)) return news;
            Flying.Missiles--;
            Flying.HasFired = true;
            Flying.Battery -= MissileBattery;
            HurtTheFriend(friend, defenders, building, news);
            if (attackers > 0) HurtTheBesiegers(friend, attackers, news);
            return news;
        }

        private bool CanStrike(Rival friend)
        {
            return DronesArmed && Flying != null && !Flying.Down && Flying.Missiles > 0
                && friend != null && friend.DistressUntilSol > 0 && DistanceTo(friend, Flying) <= StrikeRange;
        }

        private void HurtTheFriend(Rival friend, int defenders, string building, List<News> news)
        {
            if (defenders > 0)
            {
                Warm(friend, TrustPerDefender * defenders);
                news.Add(new News("fail", "You hit " + friend.Name + "'s own people"));
            }
            if (string.IsNullOrEmpty(building)) return;
            Warm(friend, TrustPerBuilding);
            if (building != RivalBase.Dome) friend.Down[building] = Sol + SolsWrecked;
            news.Add(new News("fail", "You hit the " + building.ToLowerInvariant() + " of " + friend.Name));
        }

        /// <summary>Whoever is left may lose their nerve, and the last one always does.</summary>
        private void HurtTheBesiegers(Rival friend, int hit, List<News> news)
        {
            int before = BesiegersOf(friend), left = before - hit;
            friend.BesiegersDown += hit;
            bool areScared = left <= 1 || (left * 2 <= before + friend.BesiegersDown - hit && _rng.NextDouble() < NerveLost);
            if (!areScared)
            {
                news.Add(new News("raid", hit + " down, " + left + " left"));
                return;
            }
            TickReport report = new TickReport();
            Relieve(friend, "Your drone", report);
            news.AddRange(report.News);
        }

        /// <summary>They only shoot at a drone that shot at them.</summary>
        private void DodgeBesiegers(Rival rival, Flight flight, double dt)
        {
            if (flight.HasFired && rival.DistressUntilSol > 0 && DistanceTo(rival, flight) < StrikeRange)
                flight.Hull -= dt * FireFromEachBesieger * BesiegersOf(rival);
        }

        private static double DistanceTo(Rival rival, Flight flight)
        {
            return Distance(Math.Cos(rival.Angle) * rival.Distance, Math.Sin(rival.Angle) * rival.Distance, flight.X, flight.Y);
        }
    }
}
