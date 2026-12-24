using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Security, sent against a rival. A quiet job is one person of your choice; a rescue or a fight is a team.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double MissionFuel = 30.0;
        public const int MissionSols = 5;
        public const int ScoutSols = 3;

        public static bool IsFight(MissionKind kind) { return kind == MissionKind.Assault || kind == MissionKind.Relief; }

        /// <summary>Quiet work is for one. A fight, or breaking somebody out, is for as many as you have.</summary>
        public static int LargestTeam(MissionKind kind) { return IsFight(kind) || kind == MissionKind.Rescue ? MostGuards : 1; }

        /// <summary>One vehicle for every four people.</summary>
        public static double FuelFor(int people, MissionKind kind = MissionKind.Assault)
        {
            bool isLight = kind == MissionKind.Scout || kind == MissionKind.Talks;
            return isLight ? MissionFuel / 2 : MissionFuel * Math.Max(1, (people + 3) / 4);
        }

        private static double BaseOdds(MissionKind kind)
        {
            switch (kind)
            {
                case MissionKind.Scout: return .90;      // watching from the hills: how a beginner learns (played, 2026-12-22)
                case MissionKind.Steal: return .30;
                case MissionKind.Rob: return .50;
                case MissionKind.Sabotage: return .18;
                case MissionKind.Accident: return .05;
                case MissionKind.Rescue: return .25;
                case MissionKind.Incite: return .25;
                default: return .50;
            }
        }

        // ---------------------------------------------------------- forecast ---

        /// <summary>
        /// The odds the player is shown are the odds that are rolled.
        ///
        /// A quiet job depends on training: somebody who never learned it will probably be caught breaking in,
        /// and scouting first helps everybody (asked for, 2026-12-23). An assault is numbers, skill and gear.
        /// </summary>
        public MissionForecast Forecast(string rivalId, MissionKind kind, IList<string> crewIds, string building = null)
        {
            Rival target = RivalById(rivalId);
            if (target == null || target.Beaten) return new MissionForecast { Refusal = "they are gone" };

            List<CrewMember> team = KnownAmong(crewIds);
            MissionForecast forecast = OddsFor(kind, target, team, building);
            forecast.Refusal = WhyNotTarget(target, building) ?? WhyNotSend(kind, target, team);
            return forecast;
        }

        private string WhyNotSend(MissionKind kind, Rival target, List<CrewMember> team)
        {
            bool isFight = IsFight(kind);
            if (team.Count == 0) return Guards.Any() ? "pick someone" : "you have nobody in security";
            CrewMember busy = team.FirstOrDefault(c => !CanGoOnMission(c));
            if (busy != null) return busy.Name + " cannot go right now";
            if (team.Any(c => RoleOf(c) != StandingOrder.Guard)) return "only security does that";
            if (kind == MissionKind.Relief && target.DistressUntilSol == 0) return "they do not need help";
            if (team.Count > LargestTeam(kind)) return LargestTeam(kind) + " people at most";
            if (kind == MissionKind.Assault && team.Count < 3) return "an attack needs at least three people";
            if (kind == MissionKind.Rescue && CaptiveOf(target) == null) return "nobody is being held";
            if (PendingRaid != null) return "the base is under attack";
            double fuel = FuelFor(team.Count, kind);
            return Resources.Has(ResourceKind.Fuel, fuel) ? null : "needs " + fuel.ToString("F0") + " fuel";
        }

        private static bool CanGoOnMission(CrewMember member)
        {
            return member.CanEva && member.IsAvailable && !IsAway(member) && !IsOutThere(member);
        }

        private CrewMember CaptiveOf(Rival rival)
        {
            return LivingCrew.FirstOrDefault(c => HeldBy(c.Id) == rival.Id);
        }

        private MissionForecast OddsFor(MissionKind kind, Rival target, List<CrewMember> team, string building)
        {
            double knowledge = (Sol < target.KnownUntilSol ? .08 : 0.0) + target.Intel * .05;
            switch (kind)
            {
                case MissionKind.Relief:
                    return new MissionForecast { Odds = ReliefOdds(target, team) };
                case MissionKind.Assault:
                    return new MissionForecast { Odds = AssaultOdds(target, team, knowledge), Traced = 1.0 };
                default:
                    return QuietOdds(kind, target, team, knowledge + OddsAt(target, building));
            }
        }

        private const double HelpPerExtraPerson = .1;

        private double ReliefOdds(Rival friend, List<CrewMember> team)
        {
            bool byHopper = _missions.Any(m => m.ByHopper && m.RivalId == friend.Id) || CanDropOff(team.Select(c => c.Id).ToList());
            return Clamp(.3 + (byHopper ? ThereInTime : 0.0) + friend.BesiegersDown * HelpFromLastTime + team.Sum(c => .12 + LevelBeside(c, Field.Combat, team) * .05) + (WeaponTier + ArmourTier) * .04);
        }

        private double AssaultOdds(Rival target, List<CrewMember> team, double knowledge)
        {
            double ours = team.Sum(c => 1.0 + LevelBeside(c, Field.Combat, team) * .6 + (FirepowerOf(c) + c.Armour) * .25)
                + (WeaponTier + ArmourTier) * .5
                + FriendlyFighters(target);
            if (IsDown(target, RivalBase.Turret)) knowledge += HelpWithoutTurret;
            return Clamp(.5 + (ours - target.Strength * .9) * .09 + knowledge);
        }

        private static MissionForecast QuietOdds(MissionKind kind, Rival target, List<CrewMember> team, double knowledge)
        {
            int skill = BestSpying(team);
            double odds = Clamp(BaseOdds(kind)
                + skill * .11
                + (team.Count - 1) * HelpPerExtraPerson
                + SkillsHelp(kind, team)
                + (kind == MissionKind.Scout ? 0.0 : knowledge)
                - (target.Strength - 6) * .03
                - target.Alert * .002
                + (kind == MissionKind.Incite ? target.Unrest * .002 : 0.0));
            double caught = Clamp((1.0 - odds) * (.75 - skill * .08));
            if (kind == MissionKind.Scout) caught *= .2;
            if (AnyKnows(team, Talent.Evasion)) caught *= 1.0 - SlipsAway;
            // They only know it was you if they catch somebody (played, 2026-12-22).
            return new MissionForecast { Odds = odds, Caught = caught, Traced = caught };
        }

        private static int BestSpying(IEnumerable<CrewMember> team)
        {
            return team.Select(c => c.LevelIn(Field.Spying)).DefaultIfEmpty(0).Max();
        }

        // ----------------------------------------------------- there and back ---

        /// <summary>Sends them. Returns null, or why not.</summary>
        public string SendMission(string rivalId, MissionKind kind, IList<string> crewIds, string building = null)
        {
            MissionForecast forecast = Forecast(rivalId, kind, crewIds, building);
            if (forecast.Refusal != null) return forecast.Refusal;

            Depart(rivalId, kind, crewIds, building);
            return null;
        }

        private void Depart(string rivalId, MissionKind kind, IList<string> crewIds, string building = null)
        {
            Resources.Consume(ResourceKind.Fuel, FuelFor(crewIds.Count, kind));
            foreach (string id in crewIds) LeavePostFor(CrewById(id), AssignmentKind.Mission);
            int sols = kind == MissionKind.Scout || kind == MissionKind.Talks ? ScoutSols : MissionSols;
            bool byHopper = kind == MissionKind.Relief && CanDropOff(crewIds);
            if (byHopper) sols = HopperDropSols;
            else if (CanAllFly(crewIds)) sols -= SolsSavedByAir;
            if (Testing && !byHopper) sols = 1;
            if (byHopper) VehicleReadySol = Sol + sols;
            _missions.Add(new Operation
            {
                RivalId = rivalId, Kind = kind, CrewIds = crewIds.ToList(), ReturnSol = Sol + sols, Target = building, ByHopper = byHopper,
            });
        }

        private void FinishMission(Operation mission, TickReport report)
        {
            Rival target = RivalById(mission.RivalId);
            List<CrewMember> team = AliveAmong(mission.CrewIds);
            string who = NamesOf(team);
            foreach (CrewMember member in team) member.AssignTo(AssignmentKind.Idle);
            if (!NeedsJudging(mission.Kind))
            {
                foreach (CrewMember member in team) member.SetStandingOrder(member.OrderBeforeDeployment);
                bool canTalk = mission.Kind == MissionKind.Talks && team.Count > 0 && !target.Beaten;
                if (canTalk) FinishTalks(target, team[0], report);
                else if (team.Count == 0) target.TalksAreAboutSale = false;
                else if (team.Count > 0) report.AddNews("good", who + " came home from " + target.Name);
                return;
            }

            // Judged on how things stand when they act, by the same sum the player was shown.
            MissionForecast forecast = Forecast(mission.RivalId, mission.Kind, mission.CrewIds, mission.Target);
            bool targetStands = target != null && !target.Beaten;
            bool succeeded = targetStands && team.Count > 0 && _rng.NextDouble() < forecast.Odds;
            LearnFromMission(mission.Kind, team, succeeded, report);
            if (!targetStands)
            {
                report.AddNews("spy", who + " came back. Nobody was there");
                return;
            }

            if (mission.Kind == MissionKind.Relief) FinishRelief(target, team, succeeded, report);
            else if (mission.Kind == MissionKind.Assault) FinishAssault(target, team, succeeded, report);
            else if (succeeded) FinishQuietJob(mission.Kind, target, team, mission.Target, report);
            else FailQuietJob(mission.Kind, target, team, forecast, report);
            if (target.Beaten) Fall(target, report);
        }

        /// <summary>Whether it can go wrong. Talking, and the postings of old saves, cannot.</summary>
        private static bool NeedsJudging(MissionKind kind)
        {
            return kind != MissionKind.Station && kind != MissionKind.Night && kind != MissionKind.Talks;
        }

        private void LearnFromMission(MissionKind kind, List<CrewMember> team, bool succeeded, TickReport report)
        {
            Field field = IsFight(kind) ? Field.Combat : Field.Spying;
            double experience = succeeded ? Experience.PerMission : Experience.PerFailedMission;
            foreach (CrewMember member in team)
            {
                member.SetStandingOrder(member.OrderBeforeDeployment);
                Teach(member, field, experience * Lesson(member, field, team), report);
            }
        }

        private void FinishRelief(Rival friend, List<CrewMember> team, bool succeeded, TickReport report)
        {
            string who = NamesOf(team);
            double risk = team.Count > 1 ? RiskWhenBeaten : RiskWhenBeatenAlone;
            RollForWounds(team, succeeded ? .15 : risk, succeeded ? 7 : 10, report);
            string losses = LossesAmong(team);
            if (succeeded)
            {
                Relieve(friend, who, report, losses);
                return;
            }
            // They saw you try, and they still need you.
            string foe = AttackerOf(friend)?.Name ?? "the attackers";
            friend.BesiegersDown++;
            friend.DistressUntilSol = Sol + DistressSols;
            StandBeside(friend);
            Warm(friend, 8.0);
            report.AddNews("morehelp", who + " could not drive off " + foe + "." + losses + " " + friend.Name + " asks for more help");
        }

        private const double RiskWhenBeaten = .4, RiskWhenBeatenAlone = .65, HelpFromLastTime = .08;

        /// <summary>" Ana was killed. Ben is wounded.", or nothing when everybody is fine.</summary>
        private static string LossesAmong(List<CrewMember> team)
        {
            string text = "";
            foreach (CrewMember member in team)
            {
                if (member.Status == CrewStatus.Dead) text += " " + member.Name + " was killed.";
                else if (member.IsInjured) text += " " + member.Name + (member.IsHumanoid ? " is damaged." : " is wounded.");
            }
            return text;
        }

        private void FinishAssault(Rival target, List<CrewMember> team, bool succeeded, TickReport report)
        {
            target.Alert = Math.Min(100.0, target.Alert + 25.0);
            Betray(target, -40.0, report);
            RollForWounds(team, succeeded ? .2 : .55, succeeded ? 6 : 10, report);
            if (!succeeded)
            {
                report.AddNews("fail", target.Name + " drove off " + NamesOf(team));
                return;
            }
            Stir(target, 10.0);
            target.Strength = Math.Max(0, target.Strength - 2);
            Resources.Add(ResourceKind.Materials, 60.0);
            target.NextRaidSol = Math.Max(target.NextRaidSol, Sol + 40);
            report.AddNews("good", NamesOf(team) + " beat " + target.Name + " and took 60 materials");
        }

        private void RollForWounds(List<CrewMember> team, double odds, int sols, TickReport report)
        {
            foreach (CrewMember member in team)
            {
                if (_rng.NextDouble() < odds) Wound(member, sols, report);
            }
        }

        // -------------------------------------------------------- quiet jobs ---

        private void FinishQuietJob(
            MissionKind kind, Rival target, List<CrewMember> team, string building, TickReport report)
        {
            string who = NamesOf(team);
            switch (kind)
            {
                case MissionKind.Scout:
                    report.AddNews("spy", who + " watched " + target.Name + ": " + ObserveWith(team, target));
                    break;
                case MissionKind.Steal:
                    report.AddNews("spy", who + " stole " + StealFromStores(target, team).ToString("F0")
                        + " materials from " + target.Name + CopyNotes());
                    break;
                case MissionKind.Rob:
                    report.AddNews("spy", who + " took " + RobMine(target, team).ToString("F0")
                        + " materials from " + WithArticle(target.Name) + " mine");
                    break;
                case MissionKind.Sabotage:
                    report.AddNews("spy", who + " wrecked " + Wreck(target, building));
                    break;
                case MissionKind.Accident:
                    KillCommander(target);
                    report.AddNews("spy", "The " + target.Name + " commander is dead. It looks like an accident");
                    break;
                case MissionKind.Incite:
                    Stir(target, UnrestFrom(team.Max(c => c.LevelIn(Field.Spying))));
                    report.AddNews("spy", who + " stirred up the people of " + target.Name
                        + ". They are " + Tempers[TemperOf(target)]);
                    break;
                case MissionKind.Rescue:
                    CrewMember held = CaptiveOf(target);
                    if (held == null) break;
                    BringBack(held);
                    report.AddNews("good", who + " brought " + held.Name + " home");
                    break;
            }
        }

        private string ObserveWith(List<CrewMember> team, Rival target)
        {
            string seen = Observe(target);
            bool seesMore = AnyKnows(team, Talent.Surveillance) && target.Intel < Rival.FullIntel;
            return seesMore ? seen + ", " + Observe(target) : seen;
        }

        /// <summary>The one new thing this visit told you, or how things stand when there is nothing left to learn.</summary>
        private string Observe(Rival target)
        {
            target.KnownUntilSol = Sol + 40;
            if (target.Intel >= Rival.FullIntel) return target.Strength + " soldiers, " + Plans(target);
            target.Intel++;
            switch (target.Intel)
            {
                case 1: return target.People + " people live there";
                case 2: return target.Strength + " soldiers";
                case 3: return string.Join(", ", target.Buildings).ToLowerInvariant();
                default: return "a weak spot, and " + Plans(target);
            }
        }

        /// <summary>30 materials for a beginner, 90 for the best spy there is.</summary>
        private static double MostStolenBy(IEnumerable<CrewMember> team) { return 30.0 + 12.0 * BestSpying(team); }

        /// <summary>Answers with what fitted in the stores at home.</summary>
        private double StealFromStores(Rival target, List<CrewMember> team)
        {
            double haul = Math.Round(MostStolenBy(team) * Math.Max(.15, target.Stores / 100.0));
            double lost = Resources.Add(ResourceKind.Materials, haul);
            target.Stores = Math.Max(0.0, target.Stores - Shipment);
            Stir(target, 6.0);
            return haul - lost;
        }

        /// <summary>Answers with what fitted in the stores at home.</summary>
        private double RobMine(Rival target, List<CrewMember> team)
        {
            double haul = Math.Round(MostStolenBy(team) * .5);
            double lost = Resources.Add(ResourceKind.Materials, haul);
            target.Stores = Math.Max(0.0, target.Stores - haul / 2);
            Stir(target, 2.0);
            return haul - lost;
        }

        private void WreckWeapons(Rival target)
        {
            Stir(target, 6.0);
            target.Disarmed = true;
            target.NextRaidSol = Math.Max(target.NextRaidSol, Sol) + 20;
        }

        private void KillCommander(Rival target)
        {
            Stir(target, 12.0);
            NewLeader(target, _rng);
            target.Strength = Math.Max(1, target.Strength - 1);
            target.NextRaidSol = Math.Max(target.NextRaidSol, Sol) + 40;
        }

        private void FailQuietJob(
            MissionKind kind, Rival target, List<CrewMember> team, MissionForecast forecast, TickReport report)
        {
            bool isCaught = _rng.NextDouble() * (1.0 - forecast.Odds) < forecast.Caught;
            if (!isCaught)
            {
                report.AddNews("fail", NamesOf(team) + " got nowhere with " + target.Name);
                return;
            }
            CrewMember caught = team[_rng.NextInt(0, team.Count)];
            Capture(caught, target);
            Embarrass(target, kind, report);
            report.AddNews("fail", target.Name + " caught " + caught.Name);
        }

        /// <summary>
        /// They caught one of yours. It costs trust, as it would between any two countries, and can end a treaty
        /// that was already thin. It never starts a war by itself.
        /// </summary>
        private static void Embarrass(Rival target, MissionKind kind, TickReport report)
        {
            double relationBefore = target.Relation;
            target.Alert = Math.Min(100.0, target.Alert + 30.0);
            Warm(target, TrustLostWhenCaught(kind));
            target.Blame += CaughtWrong;
            if (relationBefore > WarAt) target.Relation = Math.Max(WarAt + 3.0, target.Relation);
            if (target.Treaty == Treaty.None || target.Relation >= 0.0) return;
            BreakOff(target);
            report.AddNews("raid", target.Name + " has torn up your deal");
        }

        private static double TrustLostWhenCaught(MissionKind kind)
        {
            switch (kind)
            {
                case MissionKind.Accident: return -30.0;
                case MissionKind.Scout: return -8.0;
                case MissionKind.Rob: return -12.0;
                default: return -18.0;
            }
        }
    }
}
