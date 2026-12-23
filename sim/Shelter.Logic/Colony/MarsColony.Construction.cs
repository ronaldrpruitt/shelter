using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Colony
{
    /// The workshop: what is being built, how fast, and what it becomes.
    public sealed partial class MarsColony
    {
        /// <summary>
        /// Puts a saved project back on the build queue, work already done included.
        ///
        /// FOR PERSISTENCE ONLY — it deliberately bypasses the cost and eligibility checks
        /// in QueueBuild, because the materials were spent when the project was first
        /// queued and charging for them again on every load would be theft.
        /// </summary>
        public void RestoreConstruction(ConstructionProject project,
            ModuleDefinition moduleDefinition, OutpostDefinition outpostDefinition)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));

            _building.Add(project);
            if (outpostDefinition != null) _pendingOutposts[project.Id] = outpostDefinition;
            else if (moduleDefinition != null) _pending[project.Id] = moduleDefinition;
        }

        /// <summary>Projects under construction, in order.</summary>
        public IReadOnlyList<ConstructionProject> UnderConstruction { get { return _building; } }

        /// <summary>
        /// The rigs work. Every project moves. Half the hands go to whatever is nearest done
        /// and the rest share: split evenly, six jobs all crawled and a lab took 80 sols
        /// (played, 2026-12-23). It used to go to the first in line only, and the second sat
        /// at 0% with people standing in it, which read as broken (played, 2026-12-22).
        /// </summary>
        private void AdvanceConstruction(TickReport report)
        {
            if (_building.Count == 0) return;
            foreach (ConstructionProject rushed in _building.Where(p => p.IsRushed).ToList())
            {
                rushed.ApplyWork(RushedWork(rushed));
                if (rushed.IsComplete) FinishProject(rushed, report);
            }
            double rate = FabricationRate;
            if (rate <= 0.0) return;

            List<ConstructionProject> projects = _building.Where(p => !p.IsRushed).ToList();
            double[] shares = SharesOf(projects.Select(WorkLeft).ToList());
            for (int i = 0; i < projects.Count; i++)
            {
                projects[i].ApplyWork(rate * shares[i]);
                if (projects[i].IsComplete) FinishProject(projects[i], report);
            }
        }

        private void FinishProject(ConstructionProject project, TickReport report)
        {
            _building.Remove(project);
            string finishedEarlier = report.ConstructionCompleted;
            CompleteProject(project, report);
            if (finishedEarlier != null)
                report.ConstructionCompleted = finishedEarlier + " and " + report.ConstructionCompleted;
        }

        private static double WorkLeft(ConstructionProject project) { return project.WorkRequired - project.WorkDone; }

        /// <summary>How the builders divide themselves: half to the job with least left, everyone else evenly.</summary>
        private static double[] SharesOf(IList<double> workLeft)
        {
            double[] shares = new double[workLeft.Count];
            if (workLeft.Count == 0) return shares;

            int nearestDone = 0;
            for (int i = 0; i < workLeft.Count; i++)
            {
                shares[i] = .5 / workLeft.Count;
                if (workLeft[i] < workLeft[nearestDone] - WorkTolerance) nearestDone = i;
            }
            shares[nearestDone] += .5;
            return shares;
        }

        /// <summary>Less work than this is rounding, not work.</summary>
        private const double WorkTolerance = 1e-9;

        /// <summary>Past this many sols a forecast says nothing.</summary>
        private const int LongestForecastSols = 2000;

        /// <summary>Sols until this is finished, if nothing else is started. Large when nobody is building.</summary>
        public int SolsToFinish(ConstructionProject project)
        {
            if (project.IsRushed) return (int)Math.Ceiling(WorkLeft(project) / RushedWork(project) - WorkTolerance);
            double rate = FabricationRate;
            List<ConstructionProject> projects = _building.Where(p => !p.IsRushed).ToList();
            if (rate <= 0.0 || !projects.Contains(project)) return int.MaxValue;

            List<double> workLeft = projects.Select(WorkLeft).ToList();
            for (int sol = 1; sol < LongestForecastSols; sol++)
            {
                double[] shares = SharesOf(workLeft);
                for (int i = projects.Count - 1; i >= 0; i--)
                {
                    workLeft[i] -= rate * shares[i];
                    if (workLeft[i] > WorkTolerance) continue;
                    if (projects[i] == project) return sol;
                    projects.RemoveAt(i);
                    workLeft.RemoveAt(i);
                }
            }
            return int.MaxValue;
        }

        /// <summary>
        /// Fabrication-hours available per sol, from operational workshops. THE build
        /// rate — not headcount. Without a workshop the colony can repair but never grow.
        /// </summary>
        public double FabricationRate
        {
            get
            {
                double rate = 0.0;
                foreach (ModuleInstance module in _modules)
                {
                    if (!module.IsOperational) continue;
                    rate += module.Definition.FabricationOutput * module.StaffingFraction * WorkBonus(module);
                }
                return rate;
            }
        }

        /// <summary>Power drawn per unit of fabrication. Sintering regolith is not cheap.</summary>
        public const double PowerPerFabricationUnit = 1.6;

        /// <summary>
        /// Whether a build can be STARTED. An empty workshop used to refuse, and the autopilot
        /// only sends somebody there once there is work — so nothing could ever be queued.
        /// </summary>
        public bool CanQueueBuilds
        {
            get
            {
                if (Testing || FabricationRate > 0.0) return true;
                return AutopilotEnabled
                    && LivingCrew.Any(member => member.IsAvailable)
                    && _modules.Any(m => m.Definition.Type == ModuleType.Workshop && m.IsOperational);
            }
        }

        /// <summary>
        /// Power the construction rigs draw while a project is running.
        ///
        /// BUILDING COMPETES WITH LIFE SUPPORT FOR POWER. Sintering regolith and
        /// running autonomous rigs is energy-intensive, so you cannot expand through
        /// a dust storm without browning out the colony — which is exactly the kind
        /// of decision the power economy exists to create.
        /// </summary>
        public double ConstructionPowerDraw
        {
            get { return _building.Count > 0 ? FabricationRate * PowerPerFabricationUnit : 0.0; }
        }

        /// <summary>
        /// Queues a module for construction. Materials are consumed UP FRONT — the
        /// rigs need the stock before they start — and the structure appears only when
        /// the fabrication work is done. Returns null if unaffordable or unbuildable.
        /// </summary>
        public ConstructionProject QueueBuild(ModuleDefinition definition, string moduleId)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (ModuleById(moduleId) != null || _pending.ContainsKey(moduleId)) return null;
            // One set of tunnels joins everything up. A second would join nothing.
            if (OnlyOne(definition.Type) && HasOrBuilds(definition.Type)) return null;
            if (!CanQueueBuilds) return null;          // nothing to build WITH
            if (!CanMake(definition)) return null;             // nobody knows how yet
            if (!Affords(PriceOf(definition)) || !HasStone(definition.BuildCostStone)) return null;

            Resources.Consume(ResourceKind.Materials, PriceOf(definition));
            Resources.Consume(ResourceKind.Stone, definition.BuildCostStone);
            double work = definition.BuildWork * (Map.Site?.BuildEffort ?? 1.0);
            ConstructionProject project = new ConstructionProject(moduleId, definition.DisplayName, work);
            _building.Add(project);
            _pending[moduleId] = definition;
            return project;
        }

        private bool HasOrBuilds(ModuleType type)
        {
            return _modules.Any(module => module.Definition.Type == type)
                || _pending.Values.Any(definition => definition.Type == type);
        }

        private static bool OnlyOne(ModuleType type)
        {
            return type == ModuleType.Tunnels || type == ModuleType.Wall || type == ModuleType.RobotBay
                || type == ModuleType.Shield || type == ModuleType.HeatWell;
        }

        private bool HasStone(double amount)
        {
            return amount <= 0.0 || Testing || Resources.Has(ResourceKind.Stone, amount);
        }

        /// <summary>
        /// Rebuilds an existing module to a higher tier.
        ///
        /// The old one keeps running until the new one is ready. It used to go dark for
        /// the whole job, and upgrading the only water recycler killed the colony that
        /// followed the game's own advice (played, 2026-12-22).
        /// Costs the difference in materials, not the full price.
        /// </summary>
        public ConstructionProject QueueUpgrade(string moduleId, ModuleDefinition higherTier)
        {
            ModuleInstance existing = ModuleById(moduleId);
            if (existing == null || higherTier == null) return null;
            if (higherTier.Type != existing.Definition.Type) return null;
            if (higherTier.Tier <= existing.Definition.Tier) return null;
            if (_pending.ContainsKey(moduleId)) return null;
            if (!CanQueueBuilds || !CanMake(higherTier)) return null;

            double cost = PriceOf(existing.Definition, higherTier);
            double stone = Math.Max(0.0, higherTier.BuildCostStone - existing.Definition.BuildCostStone);
            if (!Affords(cost) || !HasStone(stone)) return null;
            Resources.Consume(ResourceKind.Materials, cost);
            Resources.Consume(ResourceKind.Stone, stone);

            ConstructionProject project = new ConstructionProject(
                moduleId, higherTier.DisplayName, higherTier.BuildWork * 0.7, ProjectKind.Upgrade);
            _building.Add(project);
            _pending[moduleId] = higherTier;
            return project;
        }

        /// <summary>
        /// Queues an outpost at a surveyed deposit. Goes through the SAME pipeline as
        /// everything else — an outpost is a structure, and structures take time.
        /// </summary>
        public ConstructionProject QueueOutpost(string siteId, OutpostDefinition definition, string outpostId)
        {
            MapSite site = Map.ById(siteId);
            if (site == null || definition == null || !Suits(definition, site)) return null;
            if (OutpostById(outpostId) != null || _pendingOutposts.ContainsKey(outpostId)) return null;
            if (!CanQueueBuilds) return null;
            if (!Affords(PriceOf(definition))) return null;

            Resources.Consume(ResourceKind.Materials, PriceOf(definition));
            site.Exploit();
            bool easyGround = site.Kind == MapSiteKind.BaseSpot && site.Terrain == TerrainKind.Plain;
            double work = definition.BuildCostMaterials * (easyGround ? 0.55 : 0.9);
            ConstructionProject project = new ConstructionProject(
                outpostId, definition.DisplayName, work, ProjectKind.Outpost) { SiteId = siteId };
            _building.Add(project);
            _pendingOutposts[outpostId] = definition;
            return project;
        }

        /// <summary>
        /// Builds an outpost on a surveyed deposit. This is how the colony stops
        /// depending on hauled resupply — and it permanently commits crew to
        /// standing outside.
        /// </summary>
        public OutpostInstance BuildOutpost(string siteId, OutpostDefinition definition, string outpostId)
        {
            MapSite site = Map.ById(siteId);
            if (site == null || site.State != MapSiteState.Surveyed || !site.IsDeposit) return null;
            if (!Affords(definition.BuildCostMaterials)) return null;

            Resources.Consume(ResourceKind.Materials, definition.BuildCostMaterials);
            site.Exploit();
            OutpostInstance outpost = new OutpostInstance(outpostId, definition);
            AddOutpost(outpost);
            return outpost;
        }

        /// <summary>Puts the finished thing where it belongs. Does nothing for a project nobody remembers.</summary>
        private void CompleteProject(ConstructionProject project, TickReport report)
        {
            bool completed;
            switch (project.Kind)
            {
                case ProjectKind.Vehicle:
                    Vehicle = VehicleCatalog.For(Vehicle.Tier + 1);
                    completed = true;
                    break;
                case ProjectKind.Outpost:
                    completed = CompleteOutpost(project);
                    break;
                case ProjectKind.Humanoid:
                    AddHumanoid(project.Id);
                    completed = true;
                    break;
                default:
                    completed = CompleteModule(project);
                    break;
            }
            if (completed) report.ConstructionCompleted = project.What;
        }

        private bool CompleteOutpost(ConstructionProject project)
        {
            if (!_pendingOutposts.TryGetValue(project.Id, out OutpostDefinition definition)) return false;
            _pendingOutposts.Remove(project.Id);
            AddOutpost(new OutpostInstance(project.Id, definition) { SiteId = project.SiteId });
            return true;
        }

        private bool CompleteModule(ConstructionProject project)
        {
            if (!_pending.TryGetValue(project.Id, out ModuleDefinition definition)) return false;
            _pending.Remove(project.Id);
            if (project.Kind == ProjectKind.Upgrade) SwapDefinition(project.Id, definition);
            else AddModule(new ModuleInstance(project.Id, definition));
            return true;
        }

        /// <summary>
        /// Swaps the definition in place and brings it back up. Crew assignments
        /// survive — it is the same room, rebuilt.
        /// </summary>
        private void SwapDefinition(string moduleId, ModuleDefinition definition)
        {
            ModuleInstance old = ModuleById(moduleId);
            if (old == null) return;

            ModuleInstance replacement = new ModuleInstance(moduleId, definition);
            foreach (string crewId in old.AssignedCrewIds) replacement.AssignCrew(crewId);
            _modules.Remove(old);
            _modules.Add(replacement);
            RecomputeCapacities();
        }
    }
}
