using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// Stores, the water loop, and how long everything lasts.
    public sealed partial class MarsColony
    {
        /// <summary>
        /// Storage capacity is the sum of what standing modules provide. A module that
        /// has FAILED still holds its volume — a broken tank is still a tank.
        /// </summary>
        public void RecomputeCapacities()
        {
            // TOTAL FIRST, THEN APPLY. Do NOT zero the caps and build back up:
            // SetCap clamps the stored amount down to the new cap, so a momentary cap
            // of zero DESTROYS everything in storage. That bug wiped the colony's
            // water, food and materials every time a module or outpost was added, and
            // it presented as a mysterious death spiral five sols after building an
            // ice mine. Found by Shelter.Sim.Diag, 2026-09-09.
            Dictionary<ResourceKind, double> totals = new Dictionary<ResourceKind, double>();
            for (int i = 0; i < ResourcePool.AllKinds.Length; i++)
                totals[ResourcePool.AllKinds[i]] = 0.0;

            foreach (ModuleInstance module in _modules)
                foreach (KeyValuePair<ResourceKind, double> entry in module.Definition.CapacityAdded)
                    totals[entry.Key] += entry.Value;

            // Outposts raise caps too — that IS the progression beat.
            foreach (OutpostInstance outpost in _outposts)
                foreach (KeyValuePair<ResourceKind, double> entry in outpost.Definition.CapacityAdded)
                    totals[entry.Key] += entry.Value;

            foreach (KeyValuePair<ResourceKind, double> entry in totals)
                Resources.SetCap(entry.Key, entry.Value);
        }

        private void Draw(ResourceKind kind, double amount, TickReport report)
        {
            if (amount <= 0.0) return;
            double shortfall = Resources.Consume(kind, amount);
            Accumulate(report.Consumed, kind, amount - shortfall);
            if (shortfall > 0.0) Accumulate(report.Shortfalls, kind, shortfall);
        }

        private static void Accumulate(Dictionary<ResourceKind, double> into, ResourceKind kind, double amount)
        {
            if (amount <= 0.0) return;
            double existing;
            into[kind] = into.TryGetValue(kind, out existing) ? existing + amount : amount;
        }

        /// <summary>Held-water fraction below which life support begins to fail.</summary>
        public const double WaterCriticalFraction = 0.1;

        /// <summary>
        /// Total water the colony has committed to circulation: every module that
        /// stands, plus every person aboard. A FAILED module still holds its water —
        /// it is in the pipes either way.
        /// </summary>
        public double TotalWaterFootprint
        {
            get
            {
                double sum = People.Count() * CrewNeeds.WaterFootprint;
                foreach (ModuleInstance module in _modules) sum += module.Definition.WaterFootprint;
                return sum;
            }
        }

        /// <summary>
        /// Water the loop loses each sol: a share of everything in circulation, more where the
        /// air outside is thin enough to pull it through every seal.
        /// </summary>
        public double WaterLossPerSol
        {
            get
            {
                return TotalWaterFootprint * (1.0 - WaterRecoveryRate) * (Knows(Science.Salts) ? .8 : 1.0)
                    * (Map.Site?.WaterLossMultiplier ?? 1.0);
            }
        }

        /// <summary>Recovery fraction, set by the best life-support module standing.</summary>
        public double WaterRecoveryRate
        {
            get
            {
                double best = WaterRecovery.NoLifeSupport;
                foreach (ModuleInstance module in _modules)
                {
                    if (module.Definition.Type != ModuleType.LifeSupport || !module.IsOperational) continue;
                    double rate = module.Definition.Tier >= 2 ? WaterRecovery.Tier2 : WaterRecovery.Tier1;
                    if (rate > best) best = rate;
                }
                return best;
            }
        }

        /// <summary>
        /// Sols of food left at the current headcount, or int.MaxValue if production
        /// already covers consumption.
        ///
        /// THE RUNWAY. What you landed with is a buffer, and a buffer is only
        /// meaningful if the player can see it draining. "Rations: 34 sols" is a
        /// countdown you can act on; a food bar is decoration.
        /// </summary>
        public int SolsOfFoodRemaining
        {
            get
            {
                int mouths = People.Count();
                if (mouths == 0) return int.MaxValue;

                double net = mouths * CrewNeeds.FoodPerSol - FoodProducedPerSol();
                if (net <= 0.0) return int.MaxValue;
                return (int)Math.Floor(Resources.AmountOf(ResourceKind.Food) / net);
            }
        }

        /// <summary>Sols before the water loop drops below the critical fraction.</summary>
        public int SolsOfWaterRemaining
        {
            get
            {
                double footprint = TotalWaterFootprint;
                if (footprint <= 0.0) return int.MaxValue;

                double net = WaterLossPerSol - WaterProducedPerSol();
                if (net <= 0.0) return int.MaxValue;

                double floor = footprint * WaterCriticalFraction;
                double usable = Resources.AmountOf(ResourceKind.LifeSupport) - floor;
                return usable <= 0.0 ? 0 : (int)Math.Floor(usable / net);
            }
        }

        /// <summary>Food from every working greenhouse with the hands it has now.</summary>
        private double FoodProducedPerSol()
        {
            double produced = 0.0;
            foreach (ModuleInstance module in _modules)
            {
                if (!module.IsOperational) continue;
                if (module.Definition.ProductionPerSol.TryGetValue(ResourceKind.Food, out double food))
                    produced += food * module.StaffingFraction * WorkBonus(module);
            }
            return produced;
        }

        private double WaterProducedPerSol()
        {
            double produced = 0.0;
            foreach (ModuleInstance module in _modules)
            {
                if (!module.IsOperational) continue;
                if (module.Definition.ProductionPerSol.TryGetValue(ResourceKind.LifeSupport, out double water))
                    produced += water * module.StaffingFraction;
            }
            foreach (OutpostInstance outpost in _outposts)
            {
                if (outpost.Definition.ProductionPerSol.TryGetValue(ResourceKind.LifeSupport, out double water))
                    produced += water * outpost.StaffingFraction;
            }
            return produced;
        }
    }
}
