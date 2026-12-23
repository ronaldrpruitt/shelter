using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// A colony that cannot go on, often because of what was done to it, looks for somebody to take it in. Everybody
    /// may bid once and the best offer wins. A friendly one can also simply be bought (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        public const int BiddingSols = 6;
        private const double DesperateOdds = .04, HalfGone = .5;
        private const double MostTrustCounts = 60.0, TrustPerShare = 150.0;
        private const double OthersBid = .6, LowestBid = .5, BidSpread = .8;
        private const double BuyingCosts = 2.5, CalmAfterBidding = 25.0;

        /// <summary>Small, fair and generous, as shares of what a colony is worth.</summary>
        private static readonly double[] BidSizes = { .6, 1.0, 1.4 };

        public static bool IsUpForBids(Rival rival) { return !rival.Beaten && rival.BidsUntilSol > 0; }

        /// <summary>Half their soldiers gone, or the people close to revolt.</summary>
        private static bool IsDesperate(Rival rival)
        {
            return rival.Losses >= HalfGone || rival.Unrest >= ReadyToRevolt;
        }

        private void AdvanceBidding(Rival rival, TickReport report)
        {
            if (IsUpForBids(rival))
            {
                if (Sol >= rival.BidsUntilSol && PendingRaid?.RivalId != rival.Id) CloseBidding(rival, report);
                return;
            }
            bool isSpokenFor = rival.Treaty == Treaty.Allied || WantsToJoin(rival);
            if (isSpokenFor || Sol < rival.NextUnionSol || Sol < rival.RevoltUntilSol || !IsDesperate(rival)) return;
            if (_rng.NextDouble() >= DesperateOdds) return;
            OpenBidding(rival);
            report.AddNews("bids", rival.Name + " cannot go on alone and looks for a colony to take it in");
        }

        private void OpenBidding(Rival rival)
        {
            rival.BidsUntilSol = Sol + BiddingSols;
            rival.YourBid = 0.0;
            rival.NextUnionSol = Sol + SolsBetweenPleas;
            rival.NextRaidSol = Math.Max(rival.NextRaidSol, rival.BidsUntilSol + 1);
        }

        /// <summary>What you could offer, smallest first.</summary>
        public static IEnumerable<double> BidsFor(Rival rival)
        {
            return BidSizes.Select(size => ToTens(UnionCost(rival) * size));
        }

        private static double ToTens(double amount) { return Math.Round(amount / 10.0) * 10.0; }

        /// <summary>One offer. It is set aside, and comes back if somebody else wins.</summary>
        public string Bid(string rivalId, int size)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || !IsUpForBids(rival)) return "they are not looking for anybody";
            if (rival.YourBid > 0.0) return "you have made your offer";
            if (size < 0 || size >= BidSizes.Length) return "no such offer";
            double amount = BidsFor(rival).ElementAt(size);
            if (!Resources.Has(ResourceKind.Materials, amount)) return "needs " + amount.ToString("F0") + " materials";
            Resources.Consume(ResourceKind.Materials, amount);
            rival.YourBid = amount;
            return null;
        }

        /// <summary>Trust counts too: somebody who likes you takes a little less from you.</summary>
        private void CloseBidding(Rival rival, TickReport report)
        {
            double yours = rival.YourBid;
            double trust = Math.Max(-MostTrustCounts, Math.Min(MostTrustCounts, rival.Relation));
            double best = yours * (1.0 + trust / TrustPerShare);
            Rival winner = null;
            foreach (Rival other in _rivals.Where(r => r != rival && !r.Beaten && !IsUpForBids(r)))
            {
                if (_rng.NextDouble() >= OthersBid) continue;
                double offer = UnionCost(rival) * (LowestBid + BidSpread * _rng.NextDouble());
                if (offer <= best) continue;
                best = offer;
                winner = other;
            }
            rival.BidsUntilSol = 0;
            rival.YourBid = 0.0;
            if (winner != null) JoinSomebodyElse(rival, winner, yours, report);
            else if (yours > 0.0) TakeYourOffer(rival, report);
            else CarryOnAlone(rival, report);
        }

        private void TakeYourOffer(Rival rival, TickReport report)
        {
            rival.Strength = 0;
            Absorb(rival, WorkersInPeace, LeftInTrouble);
            report.AddNews("absorb", rival.Name + " took your offer");
        }

        private void JoinSomebodyElse(Rival rival, Rival winner, double refund, TickReport report)
        {
            Resources.Add(ResourceKind.Materials, refund);
            rival.Strength = 0;
            LeaveTheMap(rival);
            winner.Strength = Math.Min(MostGuards, winner.Strength + 1);
            report.AddNews("sold", rival.Name + " joined " + winner.Name + ", who made the best offer"
                + (refund > 0.0 ? ". You have your materials back" : ""));
        }

        /// <summary>Nobody wanted them. They pull themselves together for a while.</summary>
        private static void CarryOnAlone(Rival rival, TickReport report)
        {
            rival.Unrest = Math.Min(rival.Unrest, CalmAfterBidding);
            report.AddNews("talk", "Nobody took " + rival.Name + " in. They carry on alone");
        }

        // -------------------------------------------------------------- buying ---

        /// <summary>Much more than an ally asks for, but they do not say no.</summary>
        public static double PriceOf(Rival rival) { return ToTens(UnionCost(rival) * BuyingCosts); }

        /// <summary>Whether they would think of selling at all.</summary>
        public static bool CanBeBought(Rival rival)
        {
            bool isFree = !rival.Beaten && !rival.AtWar && rival.Treaty != Treaty.Allied && !IsUpForBids(rival);
            return isFree && rival.Trading && rival.Relation >= FriendlyAt;
        }

        public string Buy(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            if (rival == null || !CanBeBought(rival)) return "they are not for sale";
            double price = PriceOf(rival);
            if (!Resources.Has(ResourceKind.Materials, price)) return "needs " + price.ToString("F0") + " materials";
            Resources.Consume(ResourceKind.Materials, price);
            rival.Strength = 0;
            Absorb(rival, WorkersInPeace, 1.0);
            return null;
        }
    }
}
