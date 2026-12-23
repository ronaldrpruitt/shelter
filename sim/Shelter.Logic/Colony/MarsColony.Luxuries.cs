using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// LUXURIES (asked for, 2026-12-23): old bottles, tobacco, sweets and keepsakes. No use to a colony, but there
    /// are only so many left, and the right one says more to a leader than a load of steel.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double EngravingCost = 15.0;

        private const char Engraved = '*';
        private const int CellarSize = 3, SolsBetweenFinds = 20, LuxuriesOnLanding = 3;
        private const double OddsOfAKeepsake = .15, PeacePipeWarms = 22.0, EngravingWarms = 4.0;
        private const double LovedWarms = 14.0, WineWarms = 9.0, OtherWarms = 5.0, TheirOwnWarms = 3.0;
        private const string PeacePipe = "peacepipe";

        /// <summary>By rarity, from 1.</summary>
        private static readonly double[] Prices = { 0, 20, 45, 90 }, MakingCosts = { 0, 25, 60, 180 }, RarityWorth = { 0, 1.0, 1.4, 1.9 };

        /// <summary>What everybody at a colony likes, whoever leads it.</summary>
        private static readonly Dictionary<string, LuxuryKind> Customs = new Dictionary<string, LuxuryKind>
        {
            ["vostok"] = LuxuryKind.Brandy, ["tianlong"] = LuxuryKind.Treats, ["aurora"] = LuxuryKind.Treats,
            ["meridian"] = LuxuryKind.Tobacco, ["baikal"] = LuxuryKind.Spirits, ["solace"] = LuxuryKind.Wine,
            ["kestrel"] = LuxuryKind.Whisky, ["halcyon"] = LuxuryKind.Whisky, ["ironwood"] = LuxuryKind.Tobacco,
            ["cassini"] = LuxuryKind.Brandy,
        };

        /// <summary>What a leader likes, in the order of Character.</summary>
        private static readonly LuxuryKind[] Favourites =
        {
            LuxuryKind.Keepsakes, LuxuryKind.Whisky, LuxuryKind.Tobacco, LuxuryKind.Treats, LuxuryKind.Spirits, LuxuryKind.Keepsakes,
        };

        private readonly List<string> _luxuries = new List<string>();
        private readonly HashSet<string> _everOwned = new HashSet<string>();

        /// <summary>What you own, by id. An engraved one ends in a star.</summary>
        public IReadOnlyList<string> Luxuries { get { return _luxuries; } }

        /// <summary>Everything you ever had, kept or given away.</summary>
        public IReadOnlyCollection<string> EverOwned { get { return _everOwned; } }

        /// <summary>Medals and titles other colonies gave you.</summary>
        public int Awards { get; internal set; }

        public static bool IsEngraved(string item) { return item.Length > 0 && item[item.Length - 1] == Engraved; }

        public static Luxury LuxuryOf(string item) { return LuxuryCatalog.Find(item.TrimEnd(Engraved)); }

        public static double PriceOf(Luxury luxury) { return Prices[luxury.Rarity]; }

        public static double CostToMake(Luxury luxury) { return MakingCosts[luxury.Rarity]; }

        internal void Keep(string item)
        {
            if (LuxuryOf(item) == null) return;
            _luxuries.Add(item);
            _everOwned.Add(item.TrimEnd(Engraved));
        }

        internal void RestoreLuxuries(IEnumerable<string> owned, IEnumerable<string> ever)
        {
            foreach (string item in owned ?? Enumerable.Empty<string>()) Keep(item);
            foreach (string id in ever ?? Enumerable.Empty<string>()) _everOwned.Add(id);
        }

        // ------------------------------------------------------- where they come from ---

        /// <summary>The few bottles that came down with you, and what each colony has. Old saves get theirs now.</summary>
        private void StockCellars(IRandomSource rng)
        {
            foreach (Rival rival in _rivals.Concat(_strangers).Where(r => r.NextCellarSol == 0))
            {
                for (int i = 0; i < CellarSize; i++) FindOneMore(rival, rng);
                rival.NextCellarSol = Sol + SolsBetweenFinds;
            }
            if (_everOwned.Count > 0) return;
            List<Luxury> modest = LuxuryCatalog.All.Where(l => l.Rarity == 1 && Customs.ContainsKey(l.Home)).ToList();
            foreach (Luxury luxury in modest.OrderBy(_ => rng.NextDouble()).Take(LuxuriesOnLanding).ToList()) Keep(luxury.Id);
        }

        /// <summary>The rarer, the less often. Never two of the same.</summary>
        private static void FindOneMore(Rival rival, IRandomSource rng)
        {
            Luxury next = LuxuryCatalog.From(rival.Id)
                .Where(l => !rival.Cellar.Contains(l.Id))
                .OrderByDescending(l => rng.NextDouble() / l.Rarity)
                .FirstOrDefault();
            if (next != null) rival.Cellar.Add(next.Id);
        }

        private void AdvanceCellar(Rival rival)
        {
            if (Sol < rival.NextCellarSol) return;
            rival.NextCellarSol = Sol + SolsBetweenFinds;
            if (rival.Cellar.Count < CellarSize) FindOneMore(rival, _rng);
        }

        /// <summary>Now and then somebody on a trip picks up a thing too pretty for the lab.</summary>
        private void PickUpKeepsake(TickReport report)
        {
            if (_rng.NextDouble() >= OddsOfAKeepsake) return;
            List<Luxury> unseen = LuxuryCatalog.From(LuxuryCatalog.Mars).Where(l => !_everOwned.Contains(l.Id)).ToList();
            if (unseen.Count == 0) return;
            Luxury find = unseen.OrderByDescending(l => _rng.NextDouble() / l.Rarity).First();
            Keep(find.Id);
            report.AddNews("treasure", "Your team found something: " + find.Name);
        }

        // --------------------------------------------------------------- trading ---

        /// <summary>Null, or why they part with nothing.</summary>
        public static string WhyNoLuxuries(Rival rival)
        {
            if (rival == null || rival.Beaten) return "they are gone";
            return rival.Trading ? null : "needs a trade agreement";
        }

        public string BuyLuxury(string rivalId, string id)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoLuxuries(rival);
            if (refusal != null) return refusal;
            if (!rival.Cellar.Contains(id)) return "they no longer have it";
            double price = PriceOf(LuxuryOf(id));
            if (!Affords(price)) return "needs " + price.ToString("F0") + " materials";
            Resources.Consume(ResourceKind.Materials, price);
            TakeFrom(rival, id);
            return null;
        }

        /// <summary>Whether they would give one for the other: at least as rare, and not something they make.</summary>
        public static bool WouldSwap(Rival rival, Luxury yours, Luxury theirs)
        {
            return yours.Rarity >= theirs.Rarity && yours.Home != rival.Id;
        }

        public string SwapLuxury(string rivalId, string yours, string theirs)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoLuxuries(rival);
            if (refusal != null) return refusal;
            if (!_luxuries.Contains(yours) || !rival.Cellar.Contains(theirs)) return "it is gone";
            if (!WouldSwap(rival, LuxuryOf(yours), LuxuryOf(theirs))) return "they want something rarer for it";
            _luxuries.Remove(yours);
            TakeFrom(rival, theirs);
            return null;
        }

        /// <summary>What they pay, in materials. More for what they like, little for what they make themselves.</summary>
        public static double SellingPrice(Rival rival, string item)
        {
            Luxury luxury = LuxuryOf(item);
            double engraved = IsEngraved(item) ? EngravingCost / 2.0 : 0.0;
            return Math.Round(PriceOf(luxury) * PayByDelight[Delight(rival, luxury)] + engraved);
        }

        private static readonly double[] PayByDelight = { .3, .7, .8, 1.1 };

        public string SellLuxury(string rivalId, string item)
        {
            Rival rival = RivalById(rivalId);
            string refusal = WhyNoLuxuries(rival);
            if (refusal != null) return refusal;
            if (rival.AtWar) return "you are at war";
            if (!_luxuries.Remove(item)) return "you do not have it";
            Resources.Add(ResourceKind.Materials, SellingPrice(rival, item));
            return null;
        }

        private void TakeFrom(Rival rival, string id)
        {
            rival.Cellar.Remove(id);
            Keep(id);
            Warm(rival, 1.0);
        }

        // --------------------------------------------------------------- sending ---

        /// <summary>From 0, not theirs to like, to 3, exactly right.</summary>
        public static int Delight(Rival rival, Luxury luxury)
        {
            if (luxury.Home == rival.Id) return 0;
            bool isLoved = Favourites[(int)rival.Character] == luxury.Kind
                || (Customs.TryGetValue(rival.Id, out LuxuryKind custom) && custom == luxury.Kind);
            if (isLoved) return 3;
            return luxury.Kind == LuxuryKind.Wine ? 2 : 1;
        }

        public string WhyNotSend(Rival rival, Luxury luxury)
        {
            if (rival == null || rival.Beaten) return "they are gone";
            if (rival.AtWar && luxury?.Id != PeacePipe) return "you are at war. Only a peace pipe would do";
            return Sol < rival.NextGiftSol ? "they just had something. Again in " + (rival.NextGiftSol - Sol) + " sols" : null;
        }

        public string SendLuxury(string rivalId, string item)
        {
            Rival rival = RivalById(rivalId);
            Luxury luxury = LuxuryOf(item);
            string refusal = WhyNotSend(rival, luxury);
            if (refusal != null) return refusal;
            if (!_luxuries.Remove(item)) return "you do not have it";

            Warm(rival, WarmthOf(rival, luxury) + (IsEngraved(item) ? EngravingWarms : 0.0));
            if (luxury.Id == PeacePipe) Listen(rival, Reaction.WillListen);
            rival.Tasted |= 1 << (int)luxury.Kind;
            RestFromGifts(rival);
            return null;
        }

        private static double WarmthOf(Rival rival, Luxury luxury)
        {
            if (luxury.Id == PeacePipe && (rival.AtWar || rival.Relation < 0.0)) return PeacePipeWarms;
            double[] byDelight = { TheirOwnWarms, OtherWarms, WineWarms, LovedWarms };
            return byDelight[Delight(rival, luxury)] * RarityWorth[luxury.Rarity];
        }

        private void RestFromGifts(Rival rival) { rival.NextGiftSol = Sol + (Testing ? 0 : GiftEverySols); }

        /// <summary>Whether you know how they feel about this kind, from having sent it before.</summary>
        public static bool HasTasted(Rival rival, LuxuryKind kind) { return (rival.Tasted & (1 << (int)kind)) != 0; }

        // -------------------------------------------------------------- your own hands ---

        /// <summary>Null, or why your workshop cannot do fine work now.</summary>
        public string WhyNoFineWork(double cost)
        {
            if (BestTier(ModuleType.Workshop) == 0) return "needs a working workshop";
            return Affords(cost) ? null : "needs " + cost.ToString("F0") + " materials";
        }

        /// <summary>Your name on it. There is no other like it now.</summary>
        public string Engrave(string item)
        {
            if (!_luxuries.Contains(item)) return "you do not have it";
            if (IsEngraved(item)) return "it is engraved already";
            string refusal = WhyNoFineWork(EngravingCost);
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, EngravingCost);
            _luxuries[_luxuries.IndexOf(item)] = item + Engraved;
            return null;
        }

        public string MakeKeepsake(string id)
        {
            Luxury keepsake = LuxuryCatalog.Find(id);
            if (keepsake?.Home != LuxuryCatalog.Workshop) return "nobody here can make that";
            string refusal = WhyNoFineWork(CostToMake(keepsake));
            if (refusal != null) return refusal;
            Resources.Consume(ResourceKind.Materials, CostToMake(keepsake));
            Keep(id);
            return null;
        }
    }
}
