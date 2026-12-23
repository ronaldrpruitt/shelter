using System;
using System.Linq;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>Pay more and it is done in two sols: every machine you have, day and night (asked for, 2026-12-23).</summary>
    public sealed partial class MarsColony
    {
        /// <summary>The share of the whole job a rushed project gets done in one sol.</summary>
        private const double RushedShare = 0.5;
        private const double RushCostPerWork = 0.75;
        private const double LeastRushCost = 10.0;

        /// <summary>The more there is left to do, the more it costs.</summary>
        public static double RushCost(ConstructionProject project)
        {
            return Math.Max(LeastRushCost, Math.Ceiling(WorkLeft(project) * RushCostPerWork));
        }

        /// <summary>Null, or why not.</summary>
        public string Rush(string projectId)
        {
            ConstructionProject project = _building.FirstOrDefault(p => p.Id == projectId);
            if (project == null) return "it is finished already";
            if (project.IsRushed) return "they are going as fast as they can";
            double cost = RushCost(project);
            if (!Affords(cost)) return "needs " + cost.ToString("F0") + " materials";

            Resources.Consume(ResourceKind.Materials, cost);
            project.IsRushed = true;
            return null;
        }

        private static double RushedWork(ConstructionProject project) { return project.WorkRequired * RushedShare; }
    }
}
