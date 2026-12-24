using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// A BASE THAT STOPS ANSWERING COULD BE ANYTHING. Weather and an attack look the same from here, on
    /// purpose: nothing arrives from it, and somebody or something has to go and look.
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>After this many sols without a word, whoever worked there has walked home with the news.</summary>
        public const int SolsUntilNews = 3;
        public const int MostHolders = 3;
        /// <summary>The kind of news that answers what happened at an outpost. The player always hears it.</summary>
        private const string OutpostNews = "outpost";
        private const int SolsBetweenNewcomers = 20;
        public const double DefendFuel = 15.0;
        public const int DefendSols = 2;

        public int NextAmbushSol { get; internal set; }
        internal bool WasStorming;

        /// <summary>What people call an outpost.</summary>
        public string Called(OutpostInstance outpost)
        {
            if (IsWonBase(outpost)) return "The " + LowerFirst(TitleOf(outpost));
            return "The " + outpost.Definition.DisplayName.ToLowerInvariant();
        }

        /// <summary>The same on a sign: "Ice Mine", "Old Vostok base".</summary>
        public string TitleOf(OutpostInstance outpost)
        {
            if (!IsWonBase(outpost)) return outpost.Definition.DisplayName;
            return "Old " + (RivalById(outpost.SiteId)?.Name ?? "rival") + " base";
        }

        /// <summary>A Vostok, an Ironwood.</summary>
        private static string WithArticle(string name) { return ("AEIOU".Contains(name[0].ToString()) ? "an " : "a ") + name; }

        private static string LowerFirst(string text) { return char.ToLowerInvariant(text[0]) + text.Substring(1); }

        private void GoQuiet(OutpostInstance outpost)
        {
            outpost.Silent = true;
            outpost.SilentSol = Sol;
            outpost.Raiders = 0;
            outpost.TheirWorker = false;
            outpost.Seen = false;
        }

        private static void AnswerAgain(OutpostInstance outpost)
        {
            outpost.Silent = false;
            outpost.Raiders = 0;
            outpost.TheirWorker = false;
            outpost.Seen = false;
        }

        private void AdvanceContact(TickReport report)
        {
            LoseRadiosInStorm(report);
            if (NextAmbushSol > 0 && Sol >= NextAmbushSol)
            {
                NextAmbushSol = Sol + 80 + _rng.NextInt(0, 40);
                AttackAnOutpost(report);
            }
            foreach (OutpostInstance outpost in _outposts.Where(o => o.Silent).ToList())
            {
                if (!outpost.IsTaken) WaitForTheRadio(outpost, report);
                else HoldTheirMine(outpost, report);
            }
        }

        /// <summary>On the first sol of a storm, half of them drop off the air.</summary>
        private void LoseRadiosInStorm(TickReport report)
        {
            bool stormBegins = Weather.IsStorming && !WasStorming;
            WasStorming = Weather.IsStorming;
            if (!stormBegins) return;
            foreach (OutpostInstance outpost in _outposts.Where(o => !o.Silent).ToList())
            {
                if (_rng.NextDouble() >= .5) continue;
                GoQuiet(outpost);
                report.AddNews("quiet", Called(outpost) + " has stopped answering");
            }
        }

        private void AttackAnOutpost(TickReport report)
        {
            List<OutpostInstance> open = _outposts.Where(CanBeStormed).ToList();
            if (open.Count == 0) return;
            OutpostInstance target = LeastGuarded(open);
            Rival foe = NearestTo(Map.ById(target.SiteId ?? ""), WouldRob);
            if (foe == null) return;

            int raiders = Math.Min(MostHolders, 1 + Sol / 120);
            foe.Blame -= RobberyWrong;
            string guards = NamesOf(GuardsAt(target));
            if (HoldOutpost(target, raiders, report))
            {
                report.AddNews("good", (guards == "" ? "Their old guns" : guards) + " drove " + foe.Name + " raiders off from " + LowerFirst(Called(target)));
                return;
            }
            GoQuiet(target);
            target.Raiders = raiders - 1; // one of them stays to work it
            target.TheirWorker = true;
            target.RaidedBy = foe.Id;
            report.AddNews("quiet", Called(target) + " has stopped answering");
        }

        /// <summary>Caves cannot be seen from outside, and nobody storms a cliff.</summary>
        private bool CanBeStormed(OutpostInstance outpost)
        {
            return !outpost.Silent
                && outpost.Definition != OutpostCatalog.CaveColony
                && outpost.Definition.CrewSlots > 0
                && Map.ById(outpost.SiteId ?? "")?.Terrain != TerrainKind.Highland;
        }

        private void WaitForTheRadio(OutpostInstance outpost, TickReport report)
        {
            if (FlareLeft > 0 || Weather.IsStorming || Sol < outpost.SilentSol + SolsUntilNews) return;
            outpost.Silent = false;
            report.AddNews(OutpostNews, Called(outpost) + " is back on the radio. Everyone is fine");
        }

        /// <summary>
        /// They stay, and what it makes goes into their store, until you drive them out or settle
        /// things with them (asked for, 2026-12-23).
        /// </summary>
        private void HoldTheirMine(OutpostInstance outpost, TickReport report)
        {
            Rival holder = RivalById(outpost.RaidedBy);
            if (holder == null || holder.Beaten || holder.HasAgreement)
            {
                AnswerAgain(outpost);
                report.AddNews(OutpostNews, (holder?.Name ?? "The raiders") + " left. " + Called(outpost) + " is yours again");
                return;
            }
            if (outpost.TheirWorker)
                holder.Stores = Math.Min(100.0, holder.Stores + OneWorkersShare(outpost));
            if (Sol > outpost.SilentSol && (Sol - outpost.SilentSol) % SolsBetweenNewcomers == 0) SendNewcomer(outpost);
            if (Sol >= outpost.SilentSol + SolsUntilNews) DriveOutWorkers(outpost, holder, report);
        }

        private static double OneWorkersShare(OutpostInstance outpost)
        {
            return outpost.Definition.ProductionPerSol.Values.Sum() / Math.Max(1, outpost.Definition.CrewSlots);
        }

        /// <summary>A worker first, if they have none there, and then one guard after another.</summary>
        private static void SendNewcomer(OutpostInstance outpost)
        {
            if (!outpost.TheirWorker) outpost.TheirWorker = true;
            else outpost.Raiders = Math.Min(MostHolders, outpost.Raiders + 1);
        }

        /// <summary>Whoever worked there gets home hurt, and then you know who did it.</summary>
        private void DriveOutWorkers(OutpostInstance outpost, Rival holder, TickReport report)
        {
            List<CrewMember> workers = AliveAmong(outpost.AssignedCrewIds);
            foreach (CrewMember member in workers)
            {
                DetachFromCurrentOutpost(member);
                Wound(member, 8, report);
            }
            if (outpost.Seen && workers.Count == 0) return;
            outpost.Seen = true;
            report.AddNews(OutpostNews, holder.Name + " took over " + LowerFirst(Called(outpost))
                + (workers.Count > 0 ? ". " + NamesOf(workers) + " got home hurt" : ""));
        }

        /// <summary>A drone overhead: it relays the radio, or shows who is really there.</summary>
        private News Overfly(OutpostInstance outpost)
        {
            if (!outpost.Silent) return new News("good", Called(outpost) + " looks fine from the air");
            if (outpost.IsTaken)
            {
                outpost.Seen = true;
                return new News(OutpostNews, (RivalById(outpost.RaidedBy)?.Name ?? "Somebody") + " took over "
                    + LowerFirst(Called(outpost)) + ". Send help");
            }
            outpost.Silent = false;
            return new News(OutpostNews, Called(outpost) + " is fine. The drone fixed the radio link");
        }

        // -------------------------------------------------------- sending help ---

        private bool IsHelpOnItsWay(string outpostId)
        {
            return _missions.Any(m => m.Kind == MissionKind.Defend && m.RivalId == outpostId);
        }

        /// <summary>Sends people to an outpost that has gone quiet. Null, or why not.</summary>
        public string SendHelp(string outpostId, IList<string> crewIds)
        {
            OutpostInstance outpost = OutpostById(outpostId);
            if (outpost == null || !outpost.Silent) return "nothing is wrong there";
            List<CrewMember> team = KnownAmong(crewIds);
            if (team.Count == 0) return "pick someone";
            if (team.Count > 4) return "four people at most";
            if (!team.All(c => c.CanEva && CanDefend(c))) return "someone on that team cannot go";
            if (IsHelpOnItsWay(outpostId)) return "help is already on the way";
            if (PendingRaid != null) return "the base is under attack";
            if (!Resources.Has(ResourceKind.Fuel, DefendFuel)) return "needs " + DefendFuel.ToString("F0") + " fuel";

            Resources.Consume(ResourceKind.Fuel, DefendFuel);
            foreach (CrewMember member in team) LeavePostFor(member, AssignmentKind.Mission);
            _missions.Add(new Operation
            {
                RivalId = outpostId,
                Kind = MissionKind.Defend,
                CrewIds = crewIds.ToList(),
                ReturnSol = Sol + DefendSols,
            });
            return null;
        }

        private void FinishDefence(Operation mission, TickReport report)
        {
            OutpostInstance outpost = OutpostById(mission.RivalId);
            List<CrewMember> team = AliveAmong(mission.CrewIds);
            foreach (CrewMember member in team) Free(member);
            if (outpost == null || team.Count == 0) return;
            if (!outpost.Silent)
            {
                report.AddNews("good", NamesOf(team) + " are back from " + LowerFirst(Called(outpost)) + ". All was well");
                return;
            }
            if (!outpost.IsTaken)
            {
                outpost.Silent = false;
                report.AddNews(OutpostNews, NamesOf(team) + " reached " + LowerFirst(Called(outpost)) + ". It is fine, it was only the radio");
                return;
            }

            if (outpost.Raiders == 0)
            {
                TakeBack(outpost, team, report);
                return;
            }

            Skirmish fight = FightForOutpost(outpost, team, report);
            if (fight.Fighters.Any(f => f.Friendly && !f.Down))
            {
                TakeBack(outpost, team, report);
                return;
            }
            outpost.Raiders = Math.Max(1, outpost.Raiders - fight.RaidersDown);
            outpost.Seen = true;
            outpost.TheirWorker = false;
            report.AddNews(OutpostNews, NamesOf(team) + " were driven off. " + outpost.Raiders + " still hold "
                + LowerFirst(Called(outpost)) + ", but their worker ran");
        }

        /// <summary>Fought by the same rules as a raid on the base, so guns, armour and training count.</summary>
        private Skirmish FightForOutpost(OutpostInstance outpost, List<CrewMember> team, TickReport report)
        {
            List<Fighter> fighters = team.Select((member, i) => FighterFor(member, i * 1.5, 0)).ToList();
            for (int k = 0; k < outpost.Raiders; k++)
                fighters.Add(Skirmish.Raider("r" + k, Math.Min(3, Sol / 110), k * 1.5, 14));
            Structure post = new Structure { Id = "post", X = 0, Z = -4, Radius = 2, Target = true };

            Skirmish fight = new Skirmish(new SeededRandom(_rng.NextInt(1, 1000000)), fighters, new[] { post });
            fight.RunToEnd();
            foreach (Fighter fighter in fight.Fighters.Where(f => f.Friendly))
            {
                CrewMember member = CrewById(fighter.Id);
                Teach(member, Field.Combat, Experience.PerFight, report);
                if (fighter.Down) Wound(member, 7, report);
            }
            return fight;
        }

        private void TakeBack(OutpostInstance outpost, List<CrewMember> team, TickReport report)
        {
            Rival foe = RivalById(outpost.RaidedBy);
            bool caughtOne = PrisonerOf == null && foe != null && !foe.Beaten;
            if (caughtOne) TakePrisoner(foe);
            AnswerAgain(outpost);
            report.AddNews(OutpostNews, NamesOf(team) + " took back " + LowerFirst(Called(outpost))
                + (caughtOne ? " and caught one of them" : ""));
        }
    }
}
