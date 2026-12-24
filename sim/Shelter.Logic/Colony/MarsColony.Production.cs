using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// What one sol makes and what it uses up.
    public sealed partial class MarsColony
    {
        /// <summary>
        /// Generators first: they run on sunlight, not grid power, so there is no
        /// circularity. Output is scaled by how dirty the panels are.
        ///
        /// Panels can only harvest what the sky lets through. A global storm cuts
        /// insolation to a fifth — which is what killed Opportunity. The site matters too:
        /// altitude means less air to scatter the light, high latitude means a lower sun
        /// angle, canyon walls take hours out of the day.
        /// </summary>
        private void ProducePower(List<ModuleInstance> working, TickReport report)
        {
            double siteSolar = Map.Site?.SolarMultiplier ?? 1.0;
            double solarYield = SolarEfficiency * Weather.SolarTransmission * Weather.SunStrength * siteSolar;
            report.SolarEfficiency = solarYield;
            foreach (ModuleInstance module in working.Where(m => m.Definition.Type == ModuleType.Generator))
                ProduceFrom(module, solarYield, report);
            Store(ResourceKind.Power, _outposts.Sum(o => WonSolar(o)) * solarYield, report);
            foreach (ModuleInstance module in working.Where(m => IsSteadyPower(m.Definition.Type)))
                ProduceFrom(module, 1.0, report);
        }

        private static bool MakesPower(ModuleType type) { return type == ModuleType.Generator || IsSteadyPower(type); }

        /// <summary>
        /// The share of the power everything asks for that is there to give.
        /// Cold is a bill, not atmosphere: everything has to be kept warm.
        /// </summary>
        private double PowerSatisfactionFor(List<ModuleInstance> consumers)
        {
            double demand = consumers.Sum(m => Upkeep(m, ResourceKind.Power)) + HeatingPower
                + ConstructionPowerDraw + HumanoidDemand + ClunkerDemand + WonBasePower;
            double available = Resources.AmountOf(ResourceKind.Power);
            return demand <= 0.0 ? 1.0 : Math.Min(1.0, available / demand);
        }

        /// <summary>Everything that needs power produces, degraded when there is too little of it.</summary>
        private void ProduceGoods(List<ModuleInstance> consumers, TickReport report)
        {
            double fuelEfficiency = Map.Site?.IsruEfficiency ?? 1.0;
            foreach (ModuleInstance module in consumers)
            {
                // The Sabatier reactor scales with ambient pressure — cheap fuel down
                // in the basin, expensive fuel up the mountain.
                double scale = module.Definition.Type == ModuleType.FuelPlant
                    ? report.PowerSatisfaction * fuelEfficiency
                    : report.PowerSatisfaction;
                ProduceFrom(module, scale, report);
            }
        }

        /// <summary>
        /// Outposts run on their own power, so base brownouts do not stop them — but they
        /// need crew standing in the radiation. A colony you took over is on your grid.
        /// </summary>
        private void ProduceAtOutposts(TickReport report)
        {
            foreach (OutpostInstance outpost in _outposts)
            {
                if (outpost.StaffingFraction <= 0.0) continue;
                foreach (ResourceKind kind in outpost.Definition.ProductionPerSol.Keys)
                    Store(kind, MakesNow(outpost, kind) * (IsWonBase(outpost) ? report.PowerSatisfaction : HaulingHelps), report);
            }
        }

        private void DrawUpkeep(List<ModuleInstance> consumers, TickReport report)
        {
            foreach (ModuleInstance module in consumers)
            {
                foreach (KeyValuePair<ResourceKind, double> entry in module.Definition.UpkeepPerSol)
                {
                    double satisfaction = entry.Key == ResourceKind.Power ? report.PowerSatisfaction : 1.0;
                    Draw(entry.Key, entry.Value * satisfaction, report);
                }
            }
            Draw(ResourceKind.Power, (HumanoidDemand + ClunkerDemand + HeatingPower + WonBasePower) * report.PowerSatisfaction, report);
        }

        /// <summary>What it takes to keep every building warm, on top of what it runs on.</summary>
        public double HeatingPower
        {
            get
            {
                return (HeatingDemand - 1.0)
                    * _modules.Where(m => m.IsOperational).Sum(m => Upkeep(m, ResourceKind.Power));
            }
        }

        private void FeedCrew(TickReport report)
        {
            Draw(ResourceKind.Food, (People.Count() + LocalsToFeed) * CrewNeeds.FoodPerSol, report);
        }

        /// <summary>
        /// Water is a recirculated STOCK, not a flow. Nothing "uses up" water; the loop
        /// leaks. Loss scales with how much water the colony has committed, so every module
        /// you build costs you water forever — which is what punishes growing too fast.
        /// </summary>
        private void AdvanceWaterLoop(TickReport report)
        {
            double footprint = TotalWaterFootprint;
            report.WaterFootprint = footprint;
            Draw(ResourceKind.LifeSupport, WaterLossPerSol, report);

            double held = Resources.AmountOf(ResourceKind.LifeSupport);
            report.WaterSatisfaction = footprint <= 0.0 ? 1.0 : Math.Min(1.0, held / footprint);
        }

        private static double Upkeep(ModuleInstance module, ResourceKind kind)
        {
            return module.Definition.UpkeepPerSol.TryGetValue(kind, out double amount) ? amount : 0.0;
        }

        private void ProduceFrom(ModuleInstance module, double powerFactor, TickReport report)
        {
            double scale = module.StaffingFraction * powerFactor;
            if (scale <= 0.0) return;

            foreach (KeyValuePair<ResourceKind, double> entry in module.Definition.ProductionPerSol)
            {
                // Good farmers grow more food. Nobody is good enough to make water.
                double amount = entry.Value * scale * YieldOf(module, entry.Key);
                if (amount <= 0.0) continue;
                Store(entry.Key, amount, report);
            }
        }

        /// <summary>Puts it in the stores and writes down what fitted and what did not.</summary>
        private void Store(ResourceKind kind, double amount, TickReport report)
        {
            double wasted = Resources.Add(kind, amount);
            Accumulate(report.Produced, kind, amount - wasted);
            if (wasted > 0.0) Accumulate(report.Wasted, kind, wasted);
        }
    }
}
