using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>What you can do about a gang: go after them, pay them, or give them a better life.</summary>
    public sealed partial class MarsColony
    {
        public const double HomeCost = 30.0;
        private const int HuntSols = 2, MostHunters = 4, FewEnoughToListen = 2;
        private const double Trusted = 50.0, GladToBeRid = 6.0;

        /// <summary>The chance that this team drives them out. Judged by the same sum when they get there.</summary>
        public double HuntOdds(Gang gang, IEnumerable<string> crewIds)
        {
            List<CrewMember> team = AliveAmong(crewIds);
            double ours = team.Sum(c => 1.0 + LevelBeside(c, Field.Combat, team) * .5 + (FirepowerOf(c) + c.Armour) * .3) + WeaponTier * .5;
            double theirs = gang.Men * (1.0 + gang.Skill * .3);
            return team.Count == 0 ? 0.0 : Clamp(.5 + (ours - theirs) * .13 + (AnyKnows(team, Talent.Tracking) ? TrackerHelps : 0.0));
        }

        /// <summary>Sends a team to their camp. Null, or why not.</summary>
        public string HuntGang(string gangId, IList<string> crewIds)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !gang.IsAround()) return "nobody is there any more";
            List<CrewMember> team = KnownAmong(crewIds);
            if (team.Count == 0) return "pick someone";
            if (team.Count > MostHunters) return "four people at most";
            if (!team.All(c => c.CanEva && CanDefend(c))) return "someone on that team cannot go";
            if (_missions.Any(m => m.RivalId == gangId)) return "a team is already on the way";
            if (PendingRaid != null) return "the base is under attack";
            if (!Resources.Has(ResourceKind.Fuel, DefendFuel)) return "needs " + DefendFuel.ToString("F0") + " fuel";

            Resources.Consume(ResourceKind.Fuel, DefendFuel);
            foreach (CrewMember member in team) LeavePostFor(member, AssignmentKind.Mission);
            _missions.Add(new Operation
            {
                RivalId = gangId,
                Kind = MissionKind.Hunt,
                CrewIds = crewIds.ToList(),
                ReturnSol = Sol + HuntSols,
            });
            return null;
        }

        private void FinishHunt(Operation mission, TickReport report)
        {
            Gang gang = GangById(mission.RivalId);
            List<CrewMember> team = AliveAmong(mission.CrewIds);
            double odds = gang == null ? 0.0 : HuntOdds(gang, mission.CrewIds);
            foreach (CrewMember member in team) Free(member);
            if (team.Count == 0) return;
            if (mission.Won != true && (gang == null || !gang.IsAround()))
            {
                report.AddNews("good", NamesOf(team) + " found an empty camp");
                return;
            }
            bool won = mission.Won ?? _rng.NextDouble() < odds;
            foreach (CrewMember member in team) Teach(member, Field.Combat, Experience.PerFight * Lesson(member, Field.Combat, team), report);
            double risk = AnyKnows(team, Talent.JiuJitsu) ? .6 : 1.0;
            RollForWounds(team, (won ? .15 : .45) * risk, won ? 6 : 9, report);
            if (mission.Won == true) report.AddNews("good", NamesOf(team) + " came home");
            else if (won)
            {
                bool isAlive = BringBackAlive(gang, team);
                BreakUp(gang, team, NamesOf(team) + " broke up " + gang.Called(), isAlive, report);
                if (isAlive) report.AddNews("prisoner", "They brought one of " + gang.Title().Replace("The ", "the ") + " back alive");
            }
            else
            {
                if (mission.Won == null) gang.Men = Math.Max(1, gang.Men - 1);
                report.AddNews("fail", UpperFirst(gang.Called()) + " drove off " + NamesOf(team) + "." + LossesAmong(team));
            }
        }

        /// <summary>That was the end of them. Whoever they held comes home, and what they had is yours.</summary>
        private void BreakUp(Gang gang, List<CrewMember> team, string how, bool isAlive, TickReport report)
        {
            string captives = NamesOf(HeldByGang(gang).ToList());
            double reward = CollectReward(gang);
            string haul = CollectHaul(gang, reward, isAlive);
            foreach (Rival rival in _rivals.Where(r => !r.Beaten && !r.AtWar)) Warm(rival, GladToBeRid);
            gang.Men = 0;
            SetFree(gang);
            report.AddNews("haul", how + "." + (captives.Length > 0 ? " " + captives + " is free." : "") + LossesAmong(team) + haul);
        }

        /// <summary>Pays for whoever they hold. Null, or why not.</summary>
        public string PayGang(string gangId)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !HoldsSomebody(gang)) return "they hold nobody";
            if (!Affords(RansomMaterials)) return "needs " + RansomMaterials.ToString("F0") + " materials";
            Resources.Consume(ResourceKind.Materials, RansomMaterials);
            gang.Loot += RansomMaterials;
            gang.CostYou += RansomMaterials;
            LetGo(gang);
            return null;
        }

        /// <summary>Gold is as good as steel to them. Null, or why not.</summary>
        public string PayGangInGold(string gangId, string item)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !HoldsSomebody(gang)) return "they hold nobody";
            if (LuxuryOf(item)?.Kind != LuxuryKind.Jewellery) return "they want gold";
            if (!_luxuries.Remove(item)) return "you do not have it";
            gang.Goods.Add(item);
            gang.CostYou += PriceOf(LuxuryOf(item));
            LetGo(gang);
            return null;
        }

        private void LetGo(Gang gang)
        {
            gang.NextMoveSol = Math.Max(gang.NextMoveSol, Sol + 10);
            SetFree(gang);
        }

        /// <summary>
        /// Only thieves nobody has a price on: hungry people, not outlaws with a name. Whoever is wanted gets
        /// hunted instead (asked, 2026-12-23: why would you give a wanted outlaw a home?).
        /// </summary>
        public bool AreOnlyHungry(Gang gang)
        {
            return gang.Reward <= 0.0 && gang.Rank <= 0 && !HoldsSomebody(gang) && _missions.All(m => m.RivalId != gang.Id);
        }

        /// <summary>Why they would not come and live with you, or null when they would.</summary>
        public string WhyNoHomeFor(Gang gang)
        {
            if (gang.Men > FewEnoughToListen) return "they are too many to listen";
            if (!AreOnlyHungry(gang)) return "they are wanted";
            if (Approval < Trusted) return "your own people are not happy enough";
            if (FreeBunks - Waiting < gang.Men) return "you have no free beds";
            return Affords(HomeCost * gang.Men) ? null : "needs " + (HomeCost * gang.Men).ToString("F0") + " materials";
        }

        /// <summary>A bed, a meal and a clean start. Null, or why not.</summary>
        public string OfferHome(string gangId)
        {
            Gang gang = GangById(gangId);
            if (gang == null || !gang.IsAround()) return "nobody is there any more";
            string refusal = WhyNoHomeFor(gang);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, HomeCost * gang.Men);
            Welcome(gang.Men, gang.Name);
            gang.Men = 0;
            return null;
        }

        private static string UpperFirst(string text) { return char.ToUpperInvariant(text[0]) + text.Substring(1); }
    }
}
