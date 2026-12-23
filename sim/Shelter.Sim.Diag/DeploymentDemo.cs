using System;
using System.Linq;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Sim.Diag
{
    /// <summary>Plays a deployment start to finish, printing what a player would see.</summary>
    public static class DeploymentDemo
    {
        public static void Run(int seed)
        {
            IRandomSource rng = new SeededRandom(seed);
            ColonyMap map = MapGenerator.Generate(rng);

            Console.WriteLine("=== SWEEP: comms array scans the near map ===");
            foreach (MapSite s in map.Sweep(maxRing: 3, count: 5))
                Console.WriteLine("   DETECTED  " + s.Name + "  (ring " + s.Ring + ", " + s.Kind + ")");
            Console.WriteLine("   explored: " + (map.ExploredFraction * 100).ToString("F0") + "% of the map\n");

            MapSite target = map.Candidates.OrderBy(s => s.Ring).First();
            Console.WriteLine("=== DEPLOY to " + target.Name + " (ring " + target.Ring + ") ===");
            Console.WriteLine("   vehicle: Pressurised Rover   crew: Okonkwo(4), Vasquez(3)\n");

            Deployment d = new Deployment(target, VehicleCatalog.Rover,
                new[] { "c0", "c1" }, EncounterLibrary.For(target, rng), rng, startingOxygen: 100);

            int step = 1;
            while (d.Current != null && d.State == DeploymentState.InProgress)
            {
                Encounter e = d.Current;
                Console.WriteLine("  [" + step++ + "] " + e.Text);
                for (int i = 0; i < e.Choices.Count; i++)
                {
                    EncounterChoice c = e.Choices[i];
                    Console.WriteLine("       " + i + ") " + c.Text);
                    Console.WriteLine("          O2 -" + c.OxygenCost.ToString("F0") +
                                      "   odds " + (c.SuccessChance * 100).ToString("F0") + "%" +
                                      (c.EndsDeployment ? "   [turn back]" : ""));
                }

                // A cautious-but-not-timid operator: push while O2 is healthy.
                int pick = d.Oxygen > 55 ? 0 : Math.Min(1, e.Choices.Count - 1);
                EncounterResult r = d.Choose(pick, crewSkill: 4);

                Console.WriteLine("       -> chose " + pick + ": " + (r.Succeeded ? "SUCCESS" : "FAILED"));
                if (r.Gained.Count > 0)
                    Console.WriteLine("          gained " + string.Join(", ",
                        r.Gained.Select(g => g.Value.ToString("F0") + " " + g.Key)));
                if (r.DoseTaken > 0) Console.WriteLine("          dose +" + r.DoseTaken.ToString("F0") + " mSv");
                if (r.InjuredCrewId != null) Console.WriteLine("          INJURED: " + r.InjuredCrewId);
                Console.WriteLine("          O2 remaining: " + r.OxygenRemaining.ToString("F0") + "\n");
            }

            Console.WriteLine("=== " + d.State.ToString().ToUpper() + " ===");
            Console.WriteLine("   haul: " + (d.Haul.Count == 0 ? "NOTHING"
                : string.Join(", ", d.Haul.Select(h => h.Value.ToString("F0") + " " + h.Key))));
            Console.WriteLine("   dose accrued: " + d.AccruedDose.ToString("F0") + " mSv");
            Console.WriteLine("   surveyed target: " + d.SurveyTarget());
        }
    }
}
