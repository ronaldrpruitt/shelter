using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// FINDS BECOME BREAKTHROUGHS (asked for, 2026-12-22). Teams bring home something odd, the lab
    /// studies it, and the colony can do something new. Nobody picks from a tree: where you go
    /// decides what you learn, and the lab gets on with it by itself.
    /// </summary>
    public sealed partial class MarsColony
    {
        public const double StudyWork = 16.0;
        public const int Sciences = 10;

        /// <summary>A thief with time to look around takes notes too.</summary>
        public const double NotesOdds = .35;

        /// <summary>Chance each sol that a quarry cuts into something worth keeping.</summary>
        public const double QuarryOdds = 1.0 / 45.0;

        private readonly List<Science> _finds = new List<Science>();
        private readonly List<Science> _known = new List<Science>();

        /// <summary>Brought home and not understood yet, in the order the lab takes them.</summary>
        public IReadOnlyList<Science> Finds { get { return _finds; } }
        public IReadOnlyList<Science> Breakthroughs { get { return _known; } }

        /// <summary>Work done on the first of the finds.</summary>
        public double Studied { get; internal set; }

        /// <summary>Trips in a row that turned up nothing. Bad luck is not allowed to last.</summary>
        public int EmptyTrips { get; internal set; }

        public bool Knows(Science science) { return _known.Contains(science); }

        internal void RestoreScience(IEnumerable<int> finds, IEnumerable<int> known)
        {
            _finds.AddRange((finds ?? Enumerable.Empty<int>()).Select(number => (Science)number));
            _known.AddRange((known ?? Enumerable.Empty<int>()).Select(number => (Science)number));
        }

        private static IEnumerable<Science> EveryScience()
        {
            return Enumerable.Range(0, Sciences).Select(number => (Science)number);
        }

        private bool IsMissing(Science science) { return !_known.Contains(science) && !_finds.Contains(science); }

        /// <summary>What it looked like when they picked it up.</summary>
        public static string FindName(Science science)
        {
            switch (science)
            {
                case Science.Fusion: return "heavy water in old ice";
                case Science.Magnets: return "rare metals";
                case Science.Salts: return "strange salts";
                case Science.Glass: return "glassy cave rock";
                case Science.Steel: return "meteorite iron";
                case Science.Biology: return "signs of ancient life";
                case Science.Heat: return "warm rock deep down";
                case Science.Concrete: return "a bed of clay";
                case Science.LostTech: return "parts of an old probe";
                default: return "something nobody can explain";
            }
        }

        public static string ScienceName(Science science)
        {
            switch (science)
            {
                case Science.Fusion: return "Fusion";
                case Science.Magnets: return "Strong magnets";
                case Science.Salts: return "Salt chemistry";
                case Science.Glass: return "Radiation glass";
                case Science.Steel: return "Mars steel";
                case Science.Biology: return "Mars biology";
                case Science.Heat: return "Heat wells";
                case Science.Concrete: return "Mars concrete";
                case Science.LostTech: return "Lost technology";
                default: return "Unknown science";
            }
        }

        // ------------------------------------------------------------- finding ---

        /// <summary>What a kind of place can hold. The place has to make sense: heavy water comes out of ice.</summary>
        private static Science[] ScienceAt(MapSiteKind kind)
        {
            switch (kind)
            {
                case MapSiteKind.IceDeposit: return new[] { Science.Fusion, Science.Salts, Science.Biology };
                case MapSiteKind.OreDeposit: return new[] { Science.Steel, Science.Magnets, Science.Concrete };
                case MapSiteKind.RareMetals: return new[] { Science.Magnets };
                case MapSiteKind.LavaTube: return new[] { Science.Glass, Science.Biology, Science.Heat };
                case MapSiteKind.Wreck:
                case MapSiteKind.Settlement:
                case MapSiteKind.SignalSource: return new[] { Science.LostTech };
                case MapSiteKind.Box:
                case MapSiteKind.Anomaly: return new[] { Science.Unknown };
                default: return new Science[0];
            }
        }

        /// <summary>Whether this trip turned something up. The first look at a place is the one that counts.</summary>
        private void Unearth(MapSite site, DeploymentOutcome outcome)
        {
            if (!outcome.Surveyed) return;
            List<Science> here = ScienceAt(site.Kind).Where(IsMissing).ToList();
            if (here.Count == 0) return;
            if (!IsSureToHoldSomething(site) && _rng.NextDouble() >= .3 + site.Ring * .1)
            {
                EmptyTrips++;
                return;
            }
            EmptyTrips = 0;
            Science find = PickUpOneOf(here);
            outcome.Found.Add("They brought back " + FindName(find)
                + (BestTier(ModuleType.Laboratory) > 0 ? " for the lab" : ". A lab could study it"));
        }

        private bool IsSureToHoldSomething(MapSite site)
        {
            return site.Kind == MapSiteKind.RareMetals
                || site.Kind == MapSiteKind.Box
                || site.Kind == MapSiteKind.Anomaly
                || EmptyTrips >= 2;
        }

        private Science PickUpOneOf(List<Science> choices)
        {
            Science find = choices[_rng.NextInt(0, choices.Count)];
            _finds.Add(find);
            return find;
        }

        /// <summary>The end of a sentence about a theft: what else they learned there, or nothing.</summary>
        private string CopyNotes()
        {
            List<Science> theirs = EveryScience().Where(s => s != Science.Unknown && IsMissing(s)).ToList();
            if (theirs.Count == 0 || _rng.NextDouble() >= NotesOdds) return "";
            return ", and their research on " + ScienceName(PickUpOneOf(theirs)).ToLowerInvariant();
        }

        private void DigInQuarry(TickReport report)
        {
            if (BestTier(ModuleType.Quarry) == 0) return;
            List<Science> buried = new[] { Science.Concrete, Science.Steel, Science.Heat }.Where(IsMissing).ToList();
            if (buried.Count == 0 || _rng.NextDouble() >= QuarryOdds) return;
            report.AddNews("found", "The quarry dug up " + FindName(PickUpOneOf(buried)));
        }

        // ------------------------------------------------------------- the lab ---

        /// <summary>Work the lab does each sol. The machines run by themselves; people make them much faster.</summary>
        public double StudyRate
        {
            get
            {
                if (Testing) return StudyWork;
                int tier = BestTier(ModuleType.Laboratory);
                if (tier == 0 || Resources.AmountOf(ResourceKind.Power) <= 0.0) return StudyElsewhere;
                int people = WorkingModules(ModuleType.Laboratory).Sum(m => m.AssignedCrewIds.Count);
                return (1.0 + .75 * Math.Min(4, people)) * (tier > 1 ? 1.5 : 1.0) + StudyElsewhere;
            }
        }

        /// <summary>Sols until the find on the bench is understood, or -1 when nobody is working on it.</summary>
        public int StudySols
        {
            get
            {
                if (_finds.Count == 0 || StudyRate <= 0.0) return -1;
                return Math.Max(1, (int)Math.Ceiling((StudyWork - Studied) / StudyRate));
            }
        }

        private void AdvanceDiscovery(TickReport report)
        {
            DigInQuarry(report);
            if (_finds.Count == 0) return;
            Studied += StudyRate;
            if (Studied + 1e-9 < StudyWork) return;

            Science understood = _finds[0];
            Studied = 0.0;
            Learn(understood);
            report.AddNews("science", "Breakthrough: " + ScienceName(understood).ToLowerInvariant());
        }

        private void Learn(Science science)
        {
            _finds.Remove(science);
            if (!_known.Contains(science)) _known.Add(science);
            if (science == Science.Steel) ArmourTier = MaxGear;                    // powered armour for everyone who fights
        }

        // ---------------------------------------------------- what it is good for ---

        /// <summary>What has to be understood before this can be built, or null.</summary>
        public static Science? NeededFor(ModuleDefinition definition)
        {
            if (definition.Type == ModuleType.Reactor) return Science.Fusion;
            if (definition.Type == ModuleType.HeatWell) return Science.Heat;
            if (definition.Type == ModuleType.Shield) return Science.Unknown;
            if (definition.Type == ModuleType.Turret && definition.Tier > 2) return Science.Magnets;
            return null;
        }

        public bool CanMake(ModuleDefinition definition)
        {
            Science? needed = NeededFor(definition);
            return Testing || needed == null || Knows(needed.Value);
        }

        /// <summary>Power that does not care about the sky.</summary>
        private static bool IsSteadyPower(ModuleType type) { return type == ModuleType.Reactor || type == ModuleType.HeatWell; }

        private double PriceFactor { get { return Knows(Science.Concrete) ? .75 : 1.0; } }

        public double PriceOf(ModuleDefinition module) { return Math.Round(module.BuildCostMaterials * PriceFactor); }

        public double PriceOf(OutpostDefinition outpost) { return Math.Round(outpost.BuildCostMaterials * PriceFactor); }

        /// <summary>The price of an upgrade: only what the better one costs extra.</summary>
        public double PriceOf(ModuleDefinition from, ModuleDefinition to)
        {
            return Math.Round(Math.Max(0.0, to.BuildCostMaterials - from.BuildCostMaterials) * PriceFactor);
        }

        /// <summary>How much more than the plate says a building makes: good farmers, and what the lab found out.</summary>
        public double YieldOf(ModuleInstance module, ResourceKind kind)
        {
            if (kind == ResourceKind.Food) return WorkBonus(module) * (Knows(Science.Biology) ? 1.25 : 1.0);
            if (kind == ResourceKind.Power || kind == ResourceKind.LifeSupport) return 1.0;
            return (kind == ResourceKind.Fuel && Knows(Science.Salts) ? 1.5 : 1.0) * WorkSpirit;
        }

        /// <summary>What the cold costs. With warm rock under the floor it costs nothing.</summary>
        public double HeatingDemand
        {
            get { return BestTier(ModuleType.HeatWell) > 0 ? 1.0 : Weather.HeatingDemandMultiplier; }
        }

        /// <summary>The strange thing in the yard, switched on.</summary>
        public bool Shielded
        {
            get
            {
                return BestTier(ModuleType.Shield) > 0
                    && (Testing || Resources.AmountOf(ResourceKind.Power) > 0.0);
            }
        }
    }
}
