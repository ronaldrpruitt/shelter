using System;
using System.Collections.Generic;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Modules
{
    /// <summary>
    /// Immutable data describing one module type at one tier.
    ///
    /// THIS IS THE EXTENSION POINT. New modules and new tiers are new instances of
    /// this class — no new code paths (GAME-PLAN.md §5).
    /// </summary>
    public sealed class ModuleDefinition
    {
        public ModuleDefinition(
            ModuleType type,
            int tier,
            string displayName,
            IDictionary<ResourceKind, double> productionPerSol,
            IDictionary<ResourceKind, double> upkeepPerSol,
            int crewSlots,
            double meanSolsBetweenFailures,
            double buildCostMaterials,
            double repairCostMaterials,
            IDictionary<ResourceKind, double> capacityAdded = null,
            double waterFootprint = 0.0,
            int crewCapacity = 0,
            double fabricationOutput = 0.0,
            double buildWork = 0.0,
            double buildCostStone = 0.0)
        {
            if (tier < 1) throw new ArgumentOutOfRangeException(nameof(tier), "Tier starts at 1.");
            if (crewSlots < 0) throw new ArgumentOutOfRangeException(nameof(crewSlots));
            if (meanSolsBetweenFailures <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(meanSolsBetweenFailures), "MTBF must be positive.");

            Type = type;
            Tier = tier;
            DisplayName = displayName;
            ProductionPerSol = new Dictionary<ResourceKind, double>(
                productionPerSol ?? new Dictionary<ResourceKind, double>());
            UpkeepPerSol = new Dictionary<ResourceKind, double>(
                upkeepPerSol ?? new Dictionary<ResourceKind, double>());
            CapacityAdded = new Dictionary<ResourceKind, double>(
                capacityAdded ?? new Dictionary<ResourceKind, double>());
            CrewSlots = crewSlots;
            MeanSolsBetweenFailures = meanSolsBetweenFailures;
            BuildCostMaterials = buildCostMaterials;
            RepairCostMaterials = repairCostMaterials;
            BuildCostStone = buildCostStone;
            WaterFootprint = waterFootprint;
            CrewCapacity = crewCapacity;
            FabricationOutput = fabricationOutput;
            BuildWork = buildWork <= 0.0 ? buildCostMaterials * 0.8 : buildWork;
        }

        public ModuleType Type { get; }

        /// <summary>1..3. Higher tiers produce more AND fail less — see GAME-PLAN.md §3.</summary>
        public int Tier { get; }

        public string DisplayName { get; }

        /// <summary>Output at full staffing and full power.</summary>
        public Dictionary<ResourceKind, double> ProductionPerSol { get; }

        /// <summary>Continuous draw. Charged even when the module is idle but powered.</summary>
        public Dictionary<ResourceKind, double> UpkeepPerSol { get; }

        /// <summary>Storage capacity this module adds while it stands (built, even if failed).</summary>
        public Dictionary<ResourceKind, double> CapacityAdded { get; }

        /// <summary>Crew needed for full output. Partial staffing scales output linearly.</summary>
        public int CrewSlots { get; }

        /// <summary>
        /// Mean sols between failures. Drives an ACUTE failure roll each tick — this
        /// game has no decay bars to top up. Fifty small maintenance taps is a chore;
        /// one dramatic breakdown is a game. See GAME-PLAN.md §3.
        /// </summary>
        public double MeanSolsBetweenFailures { get; }

        public double BuildCostMaterials { get; }
        public double RepairCostMaterials { get; }

        /// <summary>Cut stone, on top of materials. Only walls ask for it.</summary>
        public double BuildCostStone { get; }

        /// <summary>
        /// Water this module locks into circulation while it stands.
        ///
        /// WATER IS RECIRCULATED, NOT CONSUMED — closed-loop life support recovers
        /// roughly 93% of it (ISS ECLSS). So water is a STOCK you must hold, not a
        /// flow you burn: a module does not drink water, it CLAIMS water.
        ///
        /// This is what punishes growing too fast. Build a greenhouse that claims 40
        /// units when you hold 50 and your reserve is gone, even though nothing is
        /// being used up. Only an ice mine actually raises the stock.
        /// </summary>
        public double WaterFootprint { get; }

        /// <summary>
        /// People this module can HOUSE — distinct from CrewSlots, which is people it
        /// can EMPLOY. A habitat employs nobody and houses many; a greenhouse is the
        /// reverse.
        ///
        /// This is the hard ceiling on colony size. You cannot accept crew you have
        /// nowhere to put, which is what makes an Earth transit something you prepare
        /// for rather than something that just happens to you.
        /// </summary>
        public int CrewCapacity { get; }

        /// <summary>
        /// Fabrication-hours this module contributes per sol. Workshops build things;
        /// greenhouses do not. This — not headcount — is what paces expansion.
        /// </summary>
        public double FabricationOutput { get; }

        /// <summary>Fabrication-hours required to build one. Defaults to a fraction of material cost.</summary>
        public double BuildWork { get; }

        /// <summary>Per-sol probability of failure, derived from MTBF.</summary>
        public double FailureChancePerSol { get { return 1.0 / MeanSolsBetweenFailures; } }
    }
}
