using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>The bar: rumours, people who want work, and the card table.</summary>
    public sealed partial class MarsColony
    {
        public const double RumourPrice = 15.0, TableLimit = 600.0;
        public static readonly IReadOnlyList<double> Bets = new[] { 10.0, 20.0, 50.0, 100.0 };
        private const int SolsBetweenRumours = 4, SolsBetweenRecruits = 14, RumourLastsSols = 12, RoundsToOverhear = 3;
        private const double RecruitPrice = 60.0, PerLevel = 45.0, SeatIsTaken = .55;

        private static readonly (string Kind, string Name)[] Regulars =
        {
            ("miner", "Dutch"), ("hunter", "Calla"), ("miner", "Big Anselm"), ("hunter", "Vance"), ("miner", "Pilar"), ("hunter", "Juno"),
        };

        /// <summary>The table you sit at, or null. It is not saved: a hand never lasts longer than a visit.</summary>
        public Blackjack Table { get; private set; }

        private void AdvanceBar(TickReport report)
        {
            Table = null;
            if (!CityHas(CityPlace.Bar) || Sol < City.NextRecruitSol) return;
            FindRecruit();
        }

        private void FindRecruit()
        {
            City.NextRecruitSol = Sol + SolsBetweenRecruits;
            int level = 2 + (_rng.NextDouble() < .4 ? 1 : 0);
            City.Recruit = new CityRecruit
            {
                Name = UnusedName(), Field = _rng.NextInt(0, Experience.Fields), Level = level, Price = RecruitPrice + PerLevel * level,
            };
        }

        public string WhyNotHire()
        {
            if (!CityHas(CityPlace.Bar)) return "there is no bar yet";
            if (City.Recruit == null) return "nobody is looking for work";
            if (FreeBunks <= Waiting) return "needs a free bed at your base";
            return Credits >= City.Recruit.Price || Testing ? null : "needs " + City.Recruit.Price.ToString("F0") + " credits";
        }

        public string Hire()
        {
            string refusal = WhyNotHire();
            if (refusal != null) return refusal;
            CityRecruit recruit = City.Recruit;
            PayCredits(recruit.Price);
            City.Recruit = null;
            string name = LivingCrew.Any(c => c.Name == recruit.Name) ? UnusedName() : recruit.Name;
            _arrivals++;
            CrewMember newcomer = new CrewMember("a" + _arrivals, name, 3) { From = City.Name };
            newcomer.Learn((Field)recruit.Field, Experience.NeededFor(recruit.Level));
            AddCrew(newcomer);
            PutIdleHandsToWork();
            return null;
        }

        // --------------------------------------------------------------- rumours ---

        public string WhyNoRumour()
        {
            if (!CityHas(CityPlace.Bar)) return "there is no bar yet";
            if (Sol < City.NextRumourSol) return "nothing new. Come back in " + (City.NextRumourSol - Sol) + " sols";
            return Credits >= RumourPrice || Testing ? null : "needs " + RumourPrice.ToString("F0") + " credits";
        }

        /// <summary>A round of drinks, and somebody talks. What you heard is in City.Heard. It is always true.</summary>
        public string BuyRumour()
        {
            string refusal = WhyNoRumour();
            if (refusal != null) return refusal;
            PayCredits(RumourPrice);
            City.NextRumourSol = Sol + SolsBetweenRumours;
            City.Heard = Overhear();
            return null;
        }

        private string Overhear()
        {
            Gang hidden = Gangs.Where(g => !g.IsKnown).OrderByDescending(g => g.Reward + g.CostYou).FirstOrDefault();
            if (hidden != null) return TellWhere(hidden);
            Rival enemy = _rivals.Where(r => r.AtWar && !r.Beaten && !IsWatching(r)).OrderBy(r => r.NextRaidSol).FirstOrDefault();
            if (enemy != null)
            {
                enemy.KnownUntilSol = Sol + RumourLastsSols;
                return "A driver told you what " + enemy.Name + " is up to. You will see their next raid coming";
            }
            Rival unhappy = _rivals.Where(r => !r.Beaten && Sol >= r.MeetSol).OrderBy(r => r.Stores).FirstOrDefault();
            if (unhappy == null) return "Everybody complained about the dust. Nothing you did not know";
            return unhappy.Stores < 40.0
                ? unhappy.Name + " is running out of everything. A gift would mean a lot to them now"
                : "All quiet. Even " + unhappy.Name + ", the poorest of them, has enough in store";
        }

        private static string TellWhere(Gang gang)
        {
            gang.IsKnown = true;
            return "Somebody sold supplies to " + gang.Called() + ". Their camp is on your map now";
        }

        // ------------------------------------------------------------ the card table ---

        /// <summary>You never know who is there.</summary>
        public string SitDown()
        {
            if (!CityHas(CityPlace.Bar)) return "there is no bar yet";
            Table = new Blackjack(new SeededRandom(_rng.NextInt(1, int.MaxValue)), Stake, won => Credits += won, WhoIsThere());
            return null;
        }

        private List<TableGuest> WhoIsThere()
        {
            List<TableGuest> about = Regulars.Select(r => new TableGuest { Kind = r.Kind, Name = r.Name }).ToList();
            about.AddRange(CityFriends.Select(r => new TableGuest { Kind = "leader", Name = r.Name, Id = r.Id }));
            about.AddRange(Gangs.Select(g => new TableGuest { Kind = "outlaw", Name = g.Leader, Id = g.Id }));
            return about.OrderBy(_ => _rng.NextDouble()).Take(3).Where(_ => _rng.NextDouble() < SeatIsTaken).ToList();
        }

        /// <summary>What you can still put on the table this sol. Nobody loses a colony here.</summary>
        public double LeftToStake { get { return TableLimit - (City.StakedSol == Sol ? City.Staked : 0.0); } }

        private bool Stake(double amount)
        {
            if (amount > LeftToStake || Credits < amount) return false;
            City.Staked = TableLimit - LeftToStake + amount;
            City.StakedSol = Sol;
            Credits -= amount;
            return true;
        }

        public string DealCards(double bet)
        {
            if (Table == null) return "sit down first";
            if (!Bets.Contains(bet)) return "that is not a bet they take";
            if (bet > LeftToStake) return "that is enough for one night";
            string refusal = Table.Deal(bet);
            if (refusal == null) ListenAtTheTable();
            return refusal;
        }

        public string PlayCards(string move)
        {
            if (Table == null) return "sit down first";
            return move switch
            {
                "hit" => Table.Hit(),
                "stand" => Table.Stand(),
                "double" => Table.Double(),
                "split" => Table.Split(),
                "insure" => Table.Insure(true),
                "decline" => Table.Insure(false),
                _ => "nobody knows that move",
            };
        }

        /// <summary>An outlaw who stays for a few rounds lets something slip.</summary>
        private void ListenAtTheTable()
        {
            if (Table.Rounds != RoundsToOverhear) return;
            Gang careless = Table.Guests.Where(g => g.Kind == "outlaw").Select(g => GangById(g.Id)).FirstOrDefault(g => g != null && !g.IsKnown);
            if (careless == null) return;
            careless.IsKnown = true;
            City.Heard = careless.Leader + " talks too much with cards in hand. The camp is on your map now";
        }
    }
}
