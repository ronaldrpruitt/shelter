using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// Things break, and the maintenance crew fix them.
    public sealed partial class MarsColony
    {
        /// <summary>A building stops working, and the player hears about it.</summary>
        private static void BreakDown(ModuleInstance module, TickReport report)
        {
            module.Fail();
            report.ModulesFailed.Add(module.Id);
        }

        private void RollFailures(TickReport report)
        {
            // Maintenance crew suppress failures. Each body cuts the rate; the effect
            // saturates, so stacking ten technicians never buys immunity.
            double suppression = 1.0 / (1.0 + 0.5 * MaintenanceCrewCount);

            foreach (ModuleInstance module in _modules)
            {
                if (!module.IsOperational) continue;
                double chance = module.Definition.FailureChancePerSol * suppression;
                if (_rng.NextDouble() < chance) BreakDown(module, report);
            }
        }

        /// <summary>Sols of work, for one person.</summary>
        public const double RepairWork = 2.0;
        public const int SolsToPatchWithScrap = 4;
        public const int ScrapFromATrip = 6;

        /// <summary>Patches left in the scrap pile. Only going outside fills it, so staying home is still fatal.</summary>
        public int Scrap { get; internal set; }

        /// <summary>
        /// One person needs two sols to fix something, two need one, and whoever is left over starts on
        /// the next (asked for, 2026-12-23): worst first by staffing priority, for as long as the materials last. With nothing left in the stores they strip scrap and
        /// patch one thing every few sols: slow enough to hurt, but a colony with people in it
        /// can always climb back (one could not, played 2026-12-22).
        ///
        /// This is what assigning somebody to Maintenance MEANS, and for a long time it meant
        /// nothing: colonies in production rotted quietly — five modules down by sol 167 with a
        /// full materials store and two idle technicians standing next to them.
        /// </summary>
        private void RunMaintenanceRepairs(TickReport report)
        {
            int hands = MaintenanceCrewCount;
            if (hands > 0) hands += (int)ClunkersAt(ClunkerJob.Welder); // it holds things, and somebody has to show it which
            if (hands <= 0) return;

            List<ModuleInstance> broken = _modules
                .Where(m => !m.IsOperational)
                .OrderBy(m => ModuleStaffingPriority.For(m.Definition.Type))
                .ToList();

            foreach (ModuleInstance module in broken)
            {
                if (hands <= 0) break;
                if (!Affords(module.Definition.RepairCostMaterials)) continue;
                int working = Math.Min(hands, (int)Math.Ceiling(RepairWork - module.RepairDone));
                hands -= working;
                module.RepairDone += working;
                if (module.RepairDone < RepairWork || !TryRepair(module.Id)) continue;
                report.ModulesRepaired.Add(module.Definition.DisplayName);
            }
            if (hands > 0) PatchWithScrap(broken.FirstOrDefault(m => !m.IsOperational), report);
        }

        /// <summary>Sols until somebody has fixed it, or 0 when nobody is going to.</summary>
        public int SolsToRepair(ModuleInstance module)
        {
            if (module.IsOperational || MaintenanceCrewCount <= 0 || !Affords(module.Definition.RepairCostMaterials)) return 0;
            return Math.Max(1, (int)Math.Ceiling((RepairWork - module.RepairDone) / MaintenanceCrewCount));
        }

        private void PatchWithScrap(ModuleInstance worst, TickReport report)
        {
            if (worst == null || Scrap <= 0 || Sol % SolsToPatchWithScrap != 0) return;
            worst.Repair();
            Scrap--;
            report.ModulesRepaired.Add(worst.Definition.DisplayName);
        }

        /// <summary>Repairs a failed module, if materials and a technician are available.</summary>
        public bool TryRepair(string moduleId)
        {
            ModuleInstance module = ModuleById(moduleId);
            if (module == null || module.IsOperational) return false;
            if (MaintenanceCrewCount <= 0) return false;

            double cost = module.Definition.RepairCostMaterials;
            if (!Affords(cost)) return false;

            Resources.Consume(ResourceKind.Materials, cost);
            module.Repair();
            return true;
        }
    }
}
