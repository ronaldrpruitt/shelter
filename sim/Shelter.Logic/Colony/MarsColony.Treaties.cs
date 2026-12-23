using System;
using System.Linq;
using Shelter.Logic.Conflict;

namespace Shelter.Logic.Colony
{
    /// <summary>Trade, then peace, then an alliance, and in the end one colony: how each is signed, and how it ends.</summary>
    public sealed partial class MarsColony
    {
        /// <summary>Deals to keep before they trade with you regularly. A friendly colony needs only one.</summary>
        public const int DealsForTrade = 2;
        public const int TradesForPeace = 2;

        /// <summary>Sols of peace before an alliance. Half of it once you have helped them in trouble.</summary>
        public const int PeaceForAlliance = 30;

        /// <summary>Trade counts as kept up while the last convoy is no older than this.</summary>
        public const int TradeStaysFresh = 20;
        private const double FriendlyAt = 18.0;

        public static LadderStep NextStep(Rival rival)
        {
            if (rival.Treaty == Treaty.Allied) return LadderStep.Union;
            if (!rival.Trading) return LadderStep.Trade;
            return rival.Treaty == Treaty.None ? LadderStep.Peace : LadderStep.Alliance;
        }

        /// <summary>What is missing before they sign the next thing, or null.</summary>
        public string WhyNotPropose(Rival rival)
        {
            if (rival == null || rival.Beaten) return "they are gone";
            LadderStep step = NextStep(rival);
            if (rival.AtWar) return "end the war first";
            if (YouOweThem(rival)) return "make up for what you did first";
            if (rival.Relation < PeaceAt) return "they do not like you enough";
            switch (step)
            {
                case LadderStep.Trade: return Missing(DealsNeeded(rival) - rival.Deals, "keep", "deal", " with them first");
                case LadderStep.Peace: return Missing(TradesForPeace - rival.Trades, "trade", "time", " first");
                case LadderStep.Alliance: return WhyNotAlly(rival);
                default: return WhyNotUnite(rival);
            }
        }

        private static int DealsNeeded(Rival rival) { return rival.Relation >= FriendlyAt ? 1 : DealsForTrade; }

        private static string Missing(int count, string verb, string noun, string rest)
        {
            return count <= 0 ? null : verb + " " + count + " more " + noun + (count > 1 ? "s" : "") + rest;
        }

        private string WhyNotAlly(Rival rival)
        {
            int solsAtPeace = Sol - (rival.TreatyEndSol - PeaceSols);
            int needed = rival.Stood ? PeaceForAlliance / 2 : PeaceForAlliance;
            if (Sol - rival.LastTradeSol > TradeStaysFresh) return "keep trading with them";
            if (solsAtPeace < needed) return Missing(needed - solsAtPeace, "keep the peace", "sol", "");
            return rival.Relation < AllyAt ? "they need to trust you more" : null;
        }

        /// <summary>Signs whatever comes next with them. Null when they said yes, or why not.</summary>
        public string Propose(string rivalId)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNotPropose(rival);
            if (refusal != null) return refusal;
            switch (NextStep(rival))
            {
                case LadderStep.Trade: rival.Trading = true; break;
                case LadderStep.Peace: MakePeace(rival); break;
                case LadderStep.Alliance: MakeAlliance(rival); break;
                default: return AskToUnite(rival);
            }
            return null;
        }

        private void MakeAlliance(Rival rival)
        {
            rival.Treaty = Treaty.Allied;
            foreach (Rival other in _rivals)
            {
                if (other != rival && !other.Beaten && other.Treaty != Treaty.Allied) Warm(other, -15.0);
            }
        }

        /// <summary>Whatever you had built up with them is gone.</summary>
        private static void BreakOff(Rival rival)
        {
            rival.Treaty = Treaty.None;
            rival.Trading = false;
            rival.Terms = null;
            rival.Deals = 0;
            rival.Trades = 0;
        }

        private void MakePeace(Rival rival)
        {
            rival.Treaty = Treaty.Peace;
            rival.TreatyEndSol = Sol + PeaceSols;
        }

        /// <summary>
        /// How much they would rather stop than fight on. Somebody who hates you would not, until the war
        /// has cost them enough (asked for, 2026-12-23).
        /// </summary>
        private static double Willingness(Rival rival)
        {
            return .8 + (rival.Relation - PeaceAt) * .0175 + rival.Losses * 2.4 + (TemperOf(rival) > 1 ? .15 : 0.0);
        }

        /// <summary>Somebody who has lost enough lets it be known, once in a while.</summary>
        private void AdvanceWeariness(Rival rival, TickReport report)
        {
            rival.Peak = Math.Max(rival.Peak, rival.Strength);
            bool isLosing = rival.Treaty == Treaty.None && rival.Relation < 0.0 && rival.Losses >= .3;
            if (!isLosing || TalksOdds(rival) < .6 || Sol < rival.WearySol) return;
            rival.WearySol = Sol + 40;
            report.AddNews("talk", rival.Name + " has lost enough. They would talk about peace");
        }

        /// <summary>They found out, or you marched on them. Any deal is off.</summary>
        private void Betray(Rival rival, double trustLost, TickReport report)
        {
            bool hadDeal = rival.Treaty != Treaty.None;
            BreakOff(rival);
            // between enemies at war, an attack is no new wrong
            if (!rival.AtWar)
            {
                if (!HasGoodReason(rival)) Shock(rival, SurpriseShocks);
                rival.Blame += AttackWrong;
            }
            Warm(rival, hadDeal ? trustLost - 25.0 : trustLost);
            if (hadDeal) report.AddNews("raid", rival.Name + " has torn up your deal");
        }

        private void AdvanceTreaties(TickReport report)
        {
            AdvanceDistress(report);
            AdvanceLentSoldiers(report);
            foreach (Rival rival in _rivals)
            {
                if (rival.Beaten || rival.Treaty == Treaty.None) continue;
                rival.NextRaidSol = Math.Max(rival.NextRaidSol, Sol + 14);
                if (rival.Treaty != Treaty.Peace) continue;
                if (rival.TreatyEndSol - Sol == 10) report.AddNews("talk", "Peace with " + rival.Name + " ends in 10 sols");
                if (Sol < rival.TreatyEndSol) continue;
                rival.Treaty = Treaty.None;
                report.AddNews("talk", "Peace with " + rival.Name + " has run out");
            }
        }
    }
}
