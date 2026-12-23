using System;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

// Headless balance harness. This is the payoff of a logic layer with no screen in it:
// run hundreds of sols and watch the economy, without opening the game.
class Program
{
    /// <summary>
    /// Headless harness. `dotnet run -- deploy` plays a single deployment;
    /// no argument runs the colony economy sol by sol.
    /// </summary>
    static string Wrap(string text, int width, string indent)
    {
        var words = text.Split(' ');
        var sb = new System.Text.StringBuilder();
        int len = 0;
        foreach (var w in words)
        {
            if (len + w.Length > width) { sb.Append("\n").Append(indent); len = 0; }
            sb.Append(w).Append(' ');
            len += w.Length + 1;
        }
        return sb.ToString().TrimEnd();
    }

    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "tiers")
        {
            Console.WriteLine("WHAT AN UPGRADE ACTUALLY CHANGES\n");
            var pairs = new[]
            {
                new[]{ (object)ModuleCatalog.GeneratorT1, ModuleCatalog.GeneratorT2 },
                new[]{ (object)ModuleCatalog.LifeSupportT1, ModuleCatalog.LifeSupportT2 },
                new[]{ (object)ModuleCatalog.GreenhouseT1, ModuleCatalog.GreenhouseT2 },
            };
            foreach (var pair in pairs)
            {
                var a = (Shelter.Logic.Modules.ModuleDefinition)pair[0];
                var b = (Shelter.Logic.Modules.ModuleDefinition)pair[1];
                Console.WriteLine("  " + a.Type.ToString().ToUpper());
                Console.WriteLine("                        T1        T2");
                foreach (var kind in new[]{ ResourceKind.Power, ResourceKind.Food, ResourceKind.LifeSupport })
                {
                    double pa, pb;
                    a.ProductionPerSol.TryGetValue(kind, out pa);
                    b.ProductionPerSol.TryGetValue(kind, out pb);
                    if (pa > 0 || pb > 0)
                        Console.WriteLine("    produces " + kind.ToString().PadRight(12)
                            + pa.ToString("F1").PadLeft(6) + pb.ToString("F1").PadLeft(10));
                }
                double ua, ub;
                a.UpkeepPerSol.TryGetValue(ResourceKind.Power, out ua);
                b.UpkeepPerSol.TryGetValue(ResourceKind.Power, out ub);
                if (ua > 0 || ub > 0)
                    Console.WriteLine("    draws power         " + ua.ToString("F1").PadLeft(6) + ub.ToString("F1").PadLeft(10));
                Console.WriteLine("    mean sols to fail   " + a.MeanSolsBetweenFailures.ToString("F0").PadLeft(6)
                    + b.MeanSolsBetweenFailures.ToString("F0").PadLeft(10));
                Console.WriteLine("    crew needed         " + a.CrewSlots.ToString().PadLeft(6) + b.CrewSlots.ToString().PadLeft(10));
                Console.WriteLine("    water claimed       " + a.WaterFootprint.ToString("F0").PadLeft(6) + b.WaterFootprint.ToString("F0").PadLeft(10));
                foreach (var kind in new[]{ ResourceKind.Power, ResourceKind.Food, ResourceKind.LifeSupport })
                {
                    double ca, cb;
                    a.CapacityAdded.TryGetValue(kind, out ca);
                    b.CapacityAdded.TryGetValue(kind, out cb);
                    if (ca > 0 || cb > 0)
                        Console.WriteLine("    stores " + kind.ToString().PadRight(14)
                            + ca.ToString("F0").PadLeft(6) + cb.ToString("F0").PadLeft(10));
                }
                Console.WriteLine();
            }
            Console.WriteLine("  WATER RECOVERY (life support tier sets it colony-wide)");
            Console.WriteLine("    none " + (Shelter.Logic.Colony.WaterRecovery.NoLifeSupport*100).ToString("F0")
                + "%    T1 " + (Shelter.Logic.Colony.WaterRecovery.Tier1*100).ToString("F0")
                + "%    T2 " + (Shelter.Logic.Colony.WaterRecovery.Tier2*100).ToString("F0") + "%");
            return;
        }
        if (args.Length > 0 && args[0] == "builddbg")
        {
            var map = Shelter.Logic.Map.MapGenerator.Generate(
                new Shelter.Logic.Rng.SeededRandom(3), Shelter.Logic.Map.LandingSites.HellasPlanitia);
            var col = new MarsColony(new Shelter.Logic.Rng.FixedRandom(1.0), map);
            col.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            col.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            col.AddCrew(new CrewMember("t1", "T1", 3));
            col.AddCrew(new CrewMember("t2", "T2", 3));
            col.AssignCrewToModule("t1", "shop");
            col.AssignCrewToModule("t2", "shop");
            col.Resources.Add(ResourceKind.Materials, 400);
            Console.WriteLine("fabrication rate = " + col.FabricationRate);

            col.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            var up = col.QueueUpgrade("gh1", ModuleCatalog.GreenhouseT2);
            Console.WriteLine("upgrade queued? " + (up != null) + "  building=" + col.UnderConstruction.Count);
            if (up != null) Console.WriteLine("  work needed " + up.WorkRequired);
            for (int i = 0; i < 40; i++) col.Tick();
            Console.WriteLine("after 40 ticks: tier=" + col.ModuleById("gh1").Definition.Tier
                + " operational=" + col.ModuleById("gh1").IsOperational
                + " stillBuilding=" + col.UnderConstruction.Count);

            map.Sweep(3, 40);
            var ice = map.Candidates.FirstOrDefault(s => s.Kind == Shelter.Logic.Map.MapSiteKind.IceDeposit);
            Console.WriteLine("ice found? " + (ice != null) + (ice != null ? "  state=" + ice.State + " ring=" + ice.Ring : ""));
            if (ice != null)
            {
                ice.Survey();
                var op = col.QueueOutpost(ice.Id, OutpostCatalog.IceMine, "ice1");
                Console.WriteLine("outpost queued? " + (op != null)
                    + "  mats=" + col.Resources.AmountOf(ResourceKind.Materials).ToString("F0")
                    + "  fab=" + col.FabricationRate);
            }
            return;
        }
        if (args.Length > 0 && args[0] == "build")
        {
            Console.WriteLine("WHAT CAN BE BUILT  (workshop fabricates 6.0/sol fully staffed)\n");
            Console.WriteLine("  module                 materials   work   sols   power draw");
            Console.WriteLine("  ---------------------------------------------------------");
            foreach (var d in ModuleCatalog.All)
            {
                double up = 0;
                d.UpkeepPerSol.TryGetValue(ResourceKind.Power, out up);
                Console.WriteLine("  " + (d.DisplayName + " T" + d.Tier).PadRight(24)
                    + d.BuildCostMaterials.ToString("F0").PadLeft(6)
                    + d.BuildWork.ToString("F0").PadLeft(8)
                    + Math.Ceiling(d.BuildWork / 6.0).ToString("F0").PadLeft(7)
                    + up.ToString("F0").PadLeft(10));
            }
            Console.WriteLine("\n  outposts");
            foreach (var o in OutpostCatalog.All)
                Console.WriteLine("  " + o.DisplayName.PadRight(24)
                    + o.BuildCostMaterials.ToString("F0").PadLeft(6) + "     (instant — see below)");
            return;
        }
        if (args.Length > 0 && args[0] == "sites")
        {
            foreach (var s in Shelter.Logic.Map.LandingSites.All)
            {
                Console.WriteLine("\n" + s.Name.ToUpper());
                Console.WriteLine("  " + Wrap(s.Blurb, 74, "  "));
                Console.WriteLine("  horizon: " + s.Landmark);
                Console.WriteLine();
                foreach (var line in Shelter.Logic.Map.SiteBriefing.For(s))
                    Console.WriteLine("    " + line.Label.PadRight(18) + line.Bar + "  " + line.Verdict);
                Console.WriteLine("\n    + " + Wrap(s.Advantage, 70, "      "));
                Console.WriteLine("    - " + Wrap(s.Cost, 70, "      "));
            }
            return;
        }
        if (args.Length > 0 && args[0] == "world")
        {
            string which = args.Length > 1 ? args[1] : "utopia";
            var site = Shelter.Logic.Map.LandingSites.ById(which);
            var m = Shelter.Logic.Map.MapGenerator.Generate(new Shelter.Logic.Rng.SeededRandom(20260909), site);
            Console.WriteLine("=== " + site.Name.ToUpper() + " ===");
            Console.WriteLine("  " + site.Blurb);
            Console.WriteLine("  elevation " + site.ElevationKm.ToString("F1") + " km   descent risk "
                + (site.DescentRisk * 100).ToString("F0") + "%");
            Console.WriteLine("  on the horizon: " + site.Landmark + "\n");
            Console.WriteLine("SURVEY — " + m.Regions.Count + " regions, " + m.Sites.Count + " sites\n");
            foreach (var reg in m.Regions.OrderBy(r => r.Ring))
            {
                Console.WriteLine("  ring " + reg.Ring + "  " + reg.Name.PadRight(24)
                    + Shelter.Logic.Map.TerrainInfo.NameOf(reg.Terrain).PadRight(20)
                    + "(" + reg.X.ToString("F0").PadLeft(5) + "," + reg.Y.ToString("F0").PadLeft(5) + ")");
                foreach (var s in m.SitesIn(reg.Id))
                    Console.WriteLine("           - " + s.Name.PadRight(28) + "yield " + s.Yield.ToString("F2"));
            }
            Console.WriteLine("\n  " + Shelter.Logic.Map.TerrainInfo.DescriptionOf(m.Regions[0].Terrain));
            return;
        }
        if (args.Length > 0 && args[0] == "savedbg")
        {
            var rng = new Shelter.Logic.Rng.SeededRandom(4242);
            var col = new MarsColony(rng, Shelter.Logic.Map.MapGenerator.Generate(new Shelter.Logic.Rng.SeededRandom(99)));
            col.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            col.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            col.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            col.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            col.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            col.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            col.AddModule(new ModuleInstance("lab", ModuleCatalog.LaboratoryT1));
            for (int i = 0; i < 6; i++) col.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            col.AssignCrewToModule("c0", "lab");
            col.AssignCrewToModule("c1", "lab");
            col.AssignCrewToModule("c2", "gh1");
            col.AssignCrewToModule("c3", "gh1");
            col.AssignCrew("c5", AssignmentKind.Maintenance);
            col.Resources.Add(ResourceKind.Materials, 150);
            col.Resources.Add(ResourceKind.LifeSupport, 1000);
            col.Resources.Add(ResourceKind.Food, 60);
            for (int i = 1; i <= 40; i++)
            {
                var r = col.Tick();
                if (r.Deaths.Count > 0 || r.Shortfalls.Count > 0)
                    Console.WriteLine("sol " + i + "  short=[" + string.Join(",", r.Shortfalls.Keys)
                        + "] deaths=[" + string.Join(";", r.Deaths) + "]  pwr="
                        + col.Resources.AmountOf(ResourceKind.Power).ToString("F0")
                        + " food=" + col.Resources.AmountOf(ResourceKind.Food).ToString("F0")
                        + " water=" + col.Resources.AmountOf(ResourceKind.LifeSupport).ToString("F0")
                        + " psat=" + r.PowerSatisfaction.ToString("F2"));
            }
            Console.WriteLine("survivors: " + col.LivingCrew.Count());
            return;
        }
        if (args.Length > 0 && args[0] == "campaign")
        {
            // Optional second arg names a landing site: utopia | hellas | valles | tharsis
            Shelter.Logic.Map.LandingSite landing = args.Length > 1 ? SiteByKey(args[1]) : null;
            Shelter.Sim.Diag.Campaign.Run(seed: 20260909, sols: 300, site: landing);
            return;
        }
        if (args.Length > 0 && args[0] == "play")
        {
            Shelter.Sim.Diag.PlaySession.Run(args);
            return;
        }
        if (args.Length > 0 && args[0] == "playermap")
        {
            // What the PLAYER sees, through MapPresenter — fog of war and all.
            var ls = SiteByKey(args.Length > 1 ? args[1] : "hellas");
            MarsColony pc = new MarsColony(new SeededRandom(11),
                Shelter.Logic.Map.MapGenerator.Generate(new SeededRandom(11), ls));
            pc.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            pc.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            pc.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            pc.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            for (int i = 0; i < 4; i++) pc.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            pc.Resources.Add(ResourceKind.LifeSupport, 800);
            pc.Resources.Add(ResourceKind.Food, 800);

            Console.WriteLine();
            Console.WriteLine("==== " + ls.Name + " — SOL 1, on foot, nothing swept ====");
            Shelter.Sim.Diag.PlayerMapRender.Draw(
                Shelter.Logic.Presentation.MapPresenter.Markers(pc),
                Shelter.Logic.Presentation.MapPresenter.Rings(pc));
            Shelter.Sim.Diag.PlayerMapRender.ListReachable(
                Shelter.Logic.Presentation.MapPresenter.Markers(pc));

            pc.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Rover);
            pc.Map.Sweep(maxRing: 3, count: 12);
            Console.WriteLine();
            Console.WriteLine("==== after a rover and one sweep to ring 3 ====");
            Shelter.Sim.Diag.PlayerMapRender.Draw(
                Shelter.Logic.Presentation.MapPresenter.Markers(pc),
                Shelter.Logic.Presentation.MapPresenter.Rings(pc));
            Shelter.Sim.Diag.PlayerMapRender.ListReachable(
                Shelter.Logic.Presentation.MapPresenter.Markers(pc));
            return;
        }
        if (args.Length > 0 && args[0] == "map")
        {
            // `map` draws one site; `map all` draws all four for comparison.
            var toDraw = args.Length > 1 && args[1] == "all"
                ? Shelter.Logic.Map.LandingSites.All
                : new[] { SiteByKey(args.Length > 1 ? args[1] : "utopia") };
            foreach (var ls in toDraw)
            {
                Console.WriteLine();
                Console.WriteLine("==== " + ls.Name + " ====");
                Console.WriteLine(ls.Blurb);
                var m = Shelter.Logic.Map.MapGenerator.Generate(new SeededRandom(4242), ls);
                Shelter.Sim.Diag.MapRender.Draw(m, revealAll: true);
                Shelter.Sim.Diag.MapRender.Summarise(m);
            }
            return;
        }
        if (args.Length > 0 && args[0] == "trials")
        {
            int seeds = args.Length > 1 && int.TryParse(args[1], out int n) ? n : 5;
            Shelter.Sim.Diag.SiteTrials.Run(seeds: seeds, sols: 300);
            return;
        }
        if (args.Length > 0 && args[0] == "deploy")
        {
            Shelter.Sim.Diag.DeploymentDemo.Run(20260909);
            return;
        }

        MarsColony c = new MarsColony(new SeededRandom(12345));
        c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
        c.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
        c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
        c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
        c.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
        c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
        string[] names = { "Okonkwo", "Vasquez", "Bren", "Haddad", "Sorensen", "Ito" };
        for (int i = 0; i < names.Length; i++) c.AddCrew(new CrewMember("c" + i, names[i], 3));
        c.AssignCrewToModule("c0", "gen1");
        c.AssignCrewToModule("c1", "gen2");
        c.AssignCrewToModule("c2", "ls1");
        c.AssignCrewToModule("c3", "gh1");
        c.AssignCrewToModule("c4", "gh1");
        c.AssignCrew("c5", AssignmentKind.Maintenance);
        c.Resources.Add(ResourceKind.Materials, 100);
        c.Resources.Add(ResourceKind.LifeSupport, 500);  // fills to whatever the tanks hold   // landed with a water reserve

        Console.WriteLine("sol |  pwr  water   food   mats | fprint wsat | crew | notes");
        Console.WriteLine("----+---------------------------+-------------+------+------");
        int failures = 0;
        for (int sol = 1; sol <= 200; sol++)
        {
            // THE RELIEF MOMENT: an ice mine comes online at sol 70, and two crew
            // are stationed outside to run it. Watch the countdown reverse.
            if (false)
            {
                c.AddCrew(new CrewMember("c6", "Nakamura", 3));
                c.AddCrew(new CrewMember("c7", "Adeyemi", 3));
                c.AddOutpost(new OutpostInstance("ice1", OutpostCatalog.IceMine));
                c.AssignCrewToOutpost("c6", "ice1");
                c.AssignCrewToOutpost("c7", "ice1");
                Console.WriteLine("  -- sol 70: ICE MINE ONLINE, 2 crew stationed outside --");
            }

            TickReport r = c.Tick();
            failures += r.ModulesFailed.Count;
            // A deployment brings alloys home every 25 sols.
            if (sol % 25 == 0) c.Resources.Add(ResourceKind.Materials, 30);
            // The maintenance crew repair things INSIDE the tick now. This harness used to
            // do it from out here, which quietly masked the fact that the colony itself
            // never did — every unattended colony rotted. Report, do not repair.

            int broken = c.Modules.Count(m => !m.IsOperational);
            bool interesting = r.Deaths.Count > 0 || sol % 25 == 0 || sol <= 5;
            if (interesting)
            {
                string notes = "";
                if (r.ModulesFailed.Count > 0) notes += "FAIL:" + string.Join(",", r.ModulesFailed) + " ";
                if (r.ModulesRepaired.Count > 0) notes += "FIXED:" + string.Join(",", r.ModulesRepaired) + " ";
                if (r.Deaths.Count > 0) notes += "DEATH:" + string.Join("; ", r.Deaths);
                if (r.Shortfalls.Count > 0) notes += "short:" + string.Join(",", r.Shortfalls.Keys) + " ";
                Console.WriteLine("{0,4}| {1,5:F0} {2,6:F0} {3,6:F0} {4,6:F0} | {5,6:F0} {6,4:F2} | {7,4} | {8}",
                    sol,
                    c.Resources.AmountOf(ResourceKind.Power),
                    c.Resources.AmountOf(ResourceKind.LifeSupport),
                    c.Resources.AmountOf(ResourceKind.Food),
                    c.Resources.AmountOf(ResourceKind.Materials),
                    r.WaterFootprint, r.WaterSatisfaction,
                    c.LivingCrew.Count(), notes);
            }
            if (!c.LivingCrew.Any()) { Console.WriteLine("\n*** COLONY LOST at sol " + sol + " ***"); break; }
        }
        Console.WriteLine("\ntotal module failures: " + failures);
        Console.WriteLine("materials remaining:   " + c.Resources.AmountOf(ResourceKind.Materials).ToString("F0"));
    }

    /// <summary>Maps a short CLI key to a landing site. Unknown keys fall back to Utopia.</summary>
    private static Shelter.Logic.Map.LandingSite SiteByKey(string key)
    {
        switch ((key ?? "").ToLowerInvariant())
        {
            case "hellas":  return Shelter.Logic.Map.LandingSites.HellasPlanitia;
            case "valles":  return Shelter.Logic.Map.LandingSites.VallesMarineris;
            case "tharsis": return Shelter.Logic.Map.LandingSites.TharsisMontes;
            default:        return Shelter.Logic.Map.LandingSites.UtopiaPlanitia;
        }
    }
}
