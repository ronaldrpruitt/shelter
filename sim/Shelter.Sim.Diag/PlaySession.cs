using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Sim.Diag
{
    /// <summary>
    /// A stateful CLI for playing the game one decision at a time, persisting between
    /// invocations.
    ///
    /// WHY THIS EXISTS AND THE CAMPAIGN HARNESS DOES NOT SUFFICE: `campaign` and `trials`
    /// play with a fixed heuristic, so what they measure is that heuristic, not the game.
    /// Every time the heuristic lost, the honest question was "is the economy broken, or is
    /// the operator just bad?" — and a heuristic cannot answer that about itself. This lets
    /// a real player look at the actual state and decide, which is the only way to find out
    /// whether the game is winnable by judgement.
    ///
    /// State round-trips through ColonySerializer, so it also exercises save/load harder
    /// than any test does.
    /// </summary>
    public static class PlaySession
    {
        private const string StatePath = ".play/state.json";

        public static void Run(string[] args)
        {
            string verb = args.Length > 1 ? args[1].ToLowerInvariant() : "status";
            switch (verb)
            {
                case "new":      New(args); return;
                case "status":   Status(); return;
                case "map":      ShowMap(); return;
                case "build":    Build(args); return;
                case "upgrade":  Upgrade(args); return;
                case "outpost":  BuildOutpost(args); return;
                case "deploy":   Deploy(args); return;
                case "order":    Order(args); return;
                case "sweep":    Sweep(args); return;
                case "advance":  Advance(args); return;
                default:
                    Console.WriteLine("verbs: new status map build upgrade outpost deploy order crew sweep advance");
                    return;
            }
        }

        // --- persistence ---

        private static MarsColony Load(out SeededRandom rng)
        {
            if (!File.Exists(StatePath))
            {
                Console.WriteLine("no game in progress — run: play new [site]");
                rng = null;
                return null;
            }
            ColonySnapshot snap = System.Text.Json.JsonSerializer
                .Deserialize<ColonySnapshot>(File.ReadAllText(StatePath),
                    new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
            return ColonySerializer.Restore(snap, out rng);
        }

        private static void Save(MarsColony colony, SeededRandom rng)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatePath));
            // System.Text.Json only because this is the HARNESS. ColonySnapshot stays
            // format-agnostic on purpose, so the game itself can choose how to write it.
            File.WriteAllText(StatePath, System.Text.Json.JsonSerializer.Serialize(
                ColonySerializer.Capture(colony, rng),
                new System.Text.Json.JsonSerializerOptions { IncludeFields = true }));
        }

        // --- verbs ---

        private static void New(string[] args)
        {
            string siteKey = args.Length > 2 ? args[2] : "utopia";
            int seed = args.Length > 3 ? int.Parse(args[3]) : 20260910;
            LandingSite site = SiteByKey(siteKey);

            SeededRandom rng = new SeededRandom(seed);
            MarsColony c = new MarsColony(rng, MapGenerator.Generate(new SeededRandom(seed + 1), site));

            // The same landing loadout the campaign harness uses, so results are comparable.
            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("gen3", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            c.AddModule(new ModuleInstance("fuel", ModuleCatalog.FuelPlantT1));

            c.AddLandingParty();

            c.Resources.Add(ResourceKind.Food, 600);
            c.Resources.Add(ResourceKind.Materials, 220);
            c.Resources.Add(ResourceKind.LifeSupport, 2000);
            c.Resources.Add(ResourceKind.Fuel, 140);
            c.SetVehicle(VehicleTier.Rover);
            c.RivalClaimIntervalSols = 40;
            c.RivalReach = 3;

            Save(c, rng);
            Console.WriteLine("NEW GAME — " + site.Name + " (seed " + seed + ")");
            Console.WriteLine(site.Blurb);
            Console.WriteLine("  advantage: " + site.Advantage);
            Console.WriteLine("  cost:      " + site.Cost);
            Console.WriteLine();
            Status();
        }

        private static void Status()
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;

            Console.WriteLine("SOL " + c.Sol + "   phase " + c.Phase
                + "   crew " + c.LivingCrew.Count() + "   reach " + c.EffectiveReach
                + "   vehicle " + c.Vehicle.DisplayName);
            Console.WriteLine("  water " + c.Resources.AmountOf(ResourceKind.LifeSupport).ToString("F0")
                + " (" + c.SolsOfWaterRemaining + " sols)"
                + "   food " + c.Resources.AmountOf(ResourceKind.Food).ToString("F0")
                + " (" + c.SolsOfFoodRemaining + " sols)"
                + "   materials " + c.Resources.AmountOf(ResourceKind.Materials).ToString("F0")
                + "   fuel " + c.Resources.AmountOf(ResourceKind.Fuel).ToString("F0"));
            Console.WriteLine("  water footprint " + c.TotalWaterFootprint.ToString("F0")
                + "   dust " + (c.Dust * 100).ToString("F0") + "%"
                + "   staffing deficit " + c.StaffingDeficit
                + "   free bunks " + c.FreeBunks
                + "   weather " + c.Weather.Conditions);

            Console.WriteLine("  MODULES:");
            foreach (IGrouping<string, ModuleInstance> g in c.Modules.GroupBy(m => m.Definition.DisplayName))
                Console.WriteLine("    " + g.Count() + "x " + g.Key.PadRight(20)
                    + (g.Count(m => !m.IsOperational) > 0 ? g.Count(m => !m.IsOperational) + " DOWN  " : "      ")
                    + "staffed " + g.Sum(m => m.AssignedCrewIds.Count) + "/" + g.Sum(m => m.Definition.CrewSlots));

            if (c.Outposts.Any())
            {
                Console.WriteLine("  OUTPOSTS:");
                foreach (OutpostInstance o in c.Outposts)
                    Console.WriteLine("    " + o.Definition.DisplayName.PadRight(20)
                        + "crew " + o.AssignedCrewIds.Count + "/" + o.Definition.CrewSlots);
            }

            if (c.UnderConstruction.Any())
            {
                Console.WriteLine("  BUILDING:");
                foreach (ConstructionProject p in c.UnderConstruction)
                    Console.WriteLine("    " + p.What + "  " + (p.Progress * 100).ToString("F0") + "%");
            }

            Console.WriteLine("  CREW:");
            foreach (CrewMember m in c.LivingCrew)
                Console.WriteLine("    " + m.Id.PadRight(4) + m.Name.PadRight(11)
                    + ("skill " + m.Skill).PadRight(9)
                    + m.StandingOrder.ToString().PadRight(13)
                    + m.Assignment.ToString().PadRight(13)
                    + (m.AssignedModuleId ?? "").PadRight(7)
                    + (m.IsInjured ? "INJURED " + m.SolsInfirm + " sols " : "")
                    + (m.CumulativeDoseMSv > 0 ? "dose " + m.CumulativeDoseMSv.ToString("F0") : ""));

            Console.WriteLine("  NEXT OBJECTIVE: " + (DescribeObjective(c)));
        }

        private static void ShowMap()
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            PlayerMapRender.Draw(
                Shelter.Logic.Presentation.MapPresenter.Markers(c),
                Shelter.Logic.Presentation.MapPresenter.Rings(c));
            Console.WriteLine();
            Console.WriteLine("  KNOWN SITES");
            foreach (MapSite s in c.Map.Sites.Where(s => s.IsKnown).OrderBy(s => s.Ring))
                Console.WriteLine("    " + s.Id.PadRight(9) + ("ring " + s.Ring).PadRight(8)
                    + s.State.ToString().PadRight(14)
                    + (s.State == MapSiteState.Detected ? "unsurveyed" : s.Kind.ToString()).PadRight(18)
                    + (s.RequiresFlight ? "FLIGHT-ONLY " : "")
                    + (s.State != MapSiteState.Detected ? "yield " + s.Yield.ToString("F2") : ""));
        }

        private static void Build(string[] args)
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            if (args.Length < 3) { Console.WriteLine("build <greenhouse|reclaimer|generator|habitat|depot|comms|workshop|lab|infirmary>"); return; }

            ModuleDefinition def = ModuleByKey(args[2]);
            if (def == null) { Console.WriteLine("unknown module: " + args[2]); return; }

            string id = args[2] + (c.Modules.Count(m => m.Definition.Type == def.Type) + 1);
            ConstructionProject p = c.QueueBuild(def, id);
            Console.WriteLine(p == null
                ? "REFUSED — need " + def.BuildCostMaterials + " materials (have "
                    + c.Resources.AmountOf(ResourceKind.Materials).ToString("F0")
                    + ") and a staffed workshop (fabrication rate " + c.FabricationRate.ToString("F1") + ")"
                : "QUEUED " + def.DisplayName + " as " + id + " — " + def.BuildWork + " work units");
            Save(c, rng);
        }

        /// <summary>
        /// Upgrades a module in place. THE ESCAPE FROM A CREW CEILING: a tier-2 bay yields
        /// more per pair of hands than a tier-1 does, which is the only way to grow output
        /// when you have run out of people and cannot get more until output rises.
        /// </summary>
        private static void Upgrade(string[] args)
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            if (args.Length < 3) { Console.WriteLine("upgrade <moduleId>"); return; }

            ModuleInstance existing = c.ModuleById(args[2]);
            if (existing == null) { Console.WriteLine("no such module: " + args[2]); return; }

            ModuleDefinition higher = ModuleCatalog.Find(existing.Definition.Type,
                existing.Definition.Tier + 1);
            if (higher == null) { Console.WriteLine("no higher tier exists for " + existing.Definition.DisplayName); return; }

            ConstructionProject p = c.QueueUpgrade(args[2], higher);
            Console.WriteLine(p == null
                ? "REFUSED — needs " + (higher.BuildCostMaterials * 0.7).ToString("F0")
                    + " materials (have " + c.Resources.AmountOf(ResourceKind.Materials).ToString("F0")
                    + ") and a staffed workshop (rate " + c.FabricationRate.ToString("F1") + ")"
                : "QUEUED upgrade to " + higher.DisplayName + " — " + p.WorkRequired.ToString("F0") + " work units");
            Save(c, rng);
        }

        private static void BuildOutpost(string[] args)
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            if (args.Length < 4) { Console.WriteLine("outpost <siteId> <ice|ore|depot|relay|waystation> [crewIds...]"); return; }

            OutpostDefinition def = OutpostByKey(args[3]);
            if (def == null) { Console.WriteLine("unknown outpost: " + args[3]); return; }

            string id = "op" + (c.Outposts.Count + 1);
            OutpostInstance made = c.BuildOutpost(args[2], def, id);
            if (made == null)
            {
                Console.WriteLine("REFUSED — site must be SURVEYED and you need "
                    + def.BuildCostMaterials + " materials (have "
                    + c.Resources.AmountOf(ResourceKind.Materials).ToString("F0") + ")");
                return;
            }
            Console.WriteLine("BUILT " + def.DisplayName + " at " + args[2] + " as " + id);
            for (int i = 4; i < args.Length; i++)
                Console.WriteLine(c.AssignCrewToOutpost(args[i], id)
                    ? "  stationed " + args[i] : "  could not station " + args[i]);
            Save(c, rng);
        }

        private static void Deploy(string[] args)
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            if (args.Length < 4) { Console.WriteLine("deploy <siteId> <crewId> [crewId...]"); return; }

            List<string> team = args.Skip(3).ToList();
            Deployment d = c.LaunchDeployment(args[2], team);
            if (d == null) { Console.WriteLine("REFUSED — check reach, flight capability, fuel, and that the crew can EVA"); return; }

            // Play it with a simple rule: push while there is oxygen, then take the safe
            // option. The interesting decision is WHERE to go and WHO to send.
            while (d.Current != null && d.State == DeploymentState.InProgress)
                d.Choose(d.Oxygen > 55 ? 0 : Math.Min(1, d.Current.Choices.Count - 1), 3);

            DeploymentOutcome o = c.RecoverDeployment(d);
            Console.WriteLine("DEPLOY " + args[2] + " -> " + (o.Lost ? "LOST. " : "")
                + (o.Banked.Count == 0 ? "nothing"
                    : string.Join(", ", o.Banked.Select(b => b.Value.ToString("F0") + " " + b.Key)))
                + (o.Surveyed ? "   SURVEYED the target" : "")
                + (o.Injured.Count > 0 ? "   injured: " + string.Join(", ", o.Injured) : ""));
            Save(c, rng);
        }

        private static void Order(string[] args)
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            if (args.Length < 4) { Console.WriteLine("order <crewId|all> <operations|maintenance|fabrication|outpost|training|rest>"); return; }

            StandingOrder order = OrderByKey(args[3]);
            IEnumerable<CrewMember> targets = args[2] == "all"
                ? c.LivingCrew : c.LivingCrew.Where(m => m.Id == args[2]);
            foreach (CrewMember m in targets.ToList())
            {
                m.SetStandingOrder(order);
                Console.WriteLine(m.Name + " -> " + order);
            }
            Save(c, rng);
        }

        /// <summary>
        /// Runs a survey sweep, which is how hidden sites become contacts. Free here; in
        /// the game proper this is what the comms array and relay masts are for.
        /// </summary>
        private static void Sweep(string[] args)
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            int ring = args.Length > 2 ? int.Parse(args[2]) : c.EffectiveReach;
            int count = args.Length > 3 ? int.Parse(args[3]) : 6;

            var found = c.Map.Sweep(ring, count);
            Console.WriteLine(found.Count == 0 ? "SWEEP found nothing new"
                : "SWEEP detected " + string.Join(", ", found.Select(s => s.Id + " (ring " + s.Ring + ")")));
            Save(c, rng);
        }

        private static void Advance(string[] args)
        {
            MarsColony c = Load(out SeededRandom rng);
            if (c == null) return;
            int sols = args.Length > 2 ? int.Parse(args[2]) : 10;

            for (int i = 0; i < sols; i++)
            {
                TickReport r = c.Tick();
                foreach (string d in r.Deaths) Say(c.Sol, "DEATH   " + d);
                foreach (string m in r.ModulesFailed) Say(c.Sol, "FAILURE " + m);
                foreach (string m in r.ModulesRepaired) Say(c.Sol, "REPAIR  " + m);
                foreach (string s in r.CrewStatusChanges) Say(c.Sol, "CREW    " + s);
                if (r.ConstructionCompleted != null) Say(c.Sol, "DONE    " + r.ConstructionCompleted);
                if (r.ContactEstablished) Say(c.Sol, "CONTACT Earth is listening");
                if (r.SupplyDropLanded != null) Say(c.Sol, "DROP    " + r.SupplyDropLanded);
                if (r.RivalClaimed != null) Say(c.Sol, "RIVAL   " + r.RivalClaimed);
                if (r.Shortfalls.Count > 0)
                    Say(c.Sol, "SHORT   " + string.Join(", ", r.Shortfalls.Keys));
                if (!c.LivingCrew.Any()) { Console.WriteLine("*** COLONY LOST at sol " + c.Sol + " ***"); break; }
            }
            Save(c, rng);
            Console.WriteLine();
            Status();
        }

        private static string DescribeObjective(MarsColony c)
        {
            Objective next = MissionControl.NextObjective(c);
            return next == null ? "none — the prologue is complete"
                : next.Title + " — " + next.Detail;
        }

        private static void Say(int sol, string text)
        {
            Console.WriteLine("  sol " + sol.ToString().PadLeft(3) + "  " + text);
        }

        // --- key lookups, so the CLI takes words rather than catalog field names ---

        private static ModuleDefinition ModuleByKey(string key)
        {
            switch (key.ToLowerInvariant())
            {
                case "greenhouse": return ModuleCatalog.GreenhouseT1;
                case "reclaimer":  return ModuleCatalog.LifeSupportT1;
                case "generator":  return ModuleCatalog.GeneratorT1;
                case "habitat":    return ModuleCatalog.HabitatT1;
                case "depot":      return ModuleCatalog.StorageDepotT1;
                case "comms":      return ModuleCatalog.CommsArrayT1;
                case "workshop":   return ModuleCatalog.WorkshopT1;
                case "lab":        return ModuleCatalog.LaboratoryT1;
                case "infirmary":  return ModuleCatalog.InfirmaryT1;
                default:           return null;
            }
        }

        private static OutpostDefinition OutpostByKey(string key)
        {
            switch (key.ToLowerInvariant())
            {
                case "ice":        return OutpostCatalog.IceMine;
                case "ore":        return OutpostCatalog.OreMine;
                default:           return null;
            }
        }

        private static StandingOrder OrderByKey(string key)
        {
            switch (key.ToLowerInvariant())
            {
                case "maintenance": return StandingOrder.Maintenance;
                case "fabrication": return StandingOrder.Fabrication;
                case "outpost":     return StandingOrder.OutpostDuty;
                default:            return StandingOrder.Operations;
            }
        }

        private static LandingSite SiteByKey(string key)
        {
            switch (key.ToLowerInvariant())
            {
                case "hellas":  return LandingSites.HellasPlanitia;
                case "valles":  return LandingSites.VallesMarineris;
                case "tharsis": return LandingSites.TharsisMontes;
                default:        return LandingSites.UtopiaPlanitia;
            }
        }
    }
}
