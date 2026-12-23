using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;

namespace Shelter.Sim.Diag
{
    /// <summary>
    /// Plays every landing site across several seeds and tabulates the results.
    ///
    /// THE QUESTION THIS ANSWERS: the plan's standing claim is that each site is a
    /// DIFFERENT GAME, not a better or worse one. That claim is unfalsifiable by reading
    /// the definitions — solar multipliers and dust multipliers interact through power
    /// satisfaction, storms and yield in ways nobody can hold in their head. The only
    /// honest check is to play all four many times and see whether one quietly dominates.
    ///
    /// Several seeds per site because a single run is mostly weather.
    /// </summary>
    public static class SiteTrials
    {
        public static void Run(int seeds, int sols)
        {
            List<CampaignOutcome> all = new List<CampaignOutcome>();
            foreach (LandingSite site in LandingSites.All)
                for (int s = 0; s < seeds; s++)
                    all.Add(Campaign.Play(seed: 100 + s * 17, sols: sols, site: site, verbose: false));

            Console.WriteLine();
            Console.WriteLine("LANDING SITE TRIALS — " + seeds + " seeds x " + sols + " sols each");
            Console.WriteLine();
            Console.WriteLine("{0,-18} {1,5} {2,7} {3,6} {4,6} {5,6} {6,6} {7,6} {8,6} {9,6}",
                "site", "lived", "crew", "outp", "depl", "expl%", "rival", "storm", "dust%", "dose");
            Console.WriteLine(new string('-', 86));

            foreach (IGrouping<string, CampaignOutcome> g in all.GroupBy(o => o.Site.Name))
            {
                List<CampaignOutcome> runs = g.ToList();
                Console.WriteLine("{0,-18} {1,5} {2,7:F1} {3,6:F1} {4,6:F1} {5,6:F0} {6,6:F1} {7,6:F0} {8,6:F0} {9,6:F0}",
                    Short(g.Key),
                    runs.Count(r => r.Survived) + "/" + runs.Count,
                    runs.Average(r => (double)r.CrewAlive),
                    runs.Average(r => (double)r.Outposts),
                    runs.Average(r => (double)r.Deployments),
                    runs.Average(r => r.ExploredPercent),
                    runs.Average(r => (double)r.LostToRival),
                    runs.Average(r => (double)r.StormSols),
                    runs.Average(r => r.Dust * 100.0),
                    runs.Average(r => r.MeanDoseMSv));
            }

            Console.WriteLine();
            Console.WriteLine("deaths / injuries / module failures, and how each site actually kills you:");
            Console.WriteLine();
            foreach (IGrouping<string, CampaignOutcome> g in all.GroupBy(o => o.Site.Name))
            {
                List<CampaignOutcome> runs = g.ToList();
                Console.WriteLine("  {0,-18} deaths {1,4:F1}   injuries {2,4:F1}   failures {3,5:F1}   water {4,6:F0}   food {5,5:F0}   mats {6,5:F0}",
                    Short(g.Key),
                    runs.Average(r => (double)r.CrewLost),
                    runs.Average(r => (double)r.Injuries),
                    runs.Average(r => (double)r.ModuleFailures),
                    runs.Average(r => r.Water),
                    runs.Average(r => r.Food),
                    runs.Average(r => r.Materials));
            }

            // A site that STRICTLY beats every other on every axis is a balance bug, not a
            // choice. Ties are not dominance — an earlier version of this check just took
            // the top of each sorted list and cried "one site wins everything" whenever
            // three sites were level on survival, which is the opposite of the problem.
            Console.WriteLine();
            var byName = all.GroupBy(o => Short(o.Site.Name)).ToList();

            string leader = null;
            bool dominates = false;
            foreach (var candidate in byName)
            {
                bool strictlyBest = true;
                foreach (var other in byName)
                {
                    if (ReferenceEquals(candidate, other)) continue;
                    if (candidate.Count(r => r.Survived) <= other.Count(r => r.Survived)
                        || candidate.Average(r => r.ExploredPercent) <= other.Average(r => r.ExploredPercent)
                        || candidate.Average(r => (double)r.Outposts) <= other.Average(r => (double)r.Outposts))
                    {
                        strictlyBest = false;
                        break;
                    }
                }
                if (!strictlyBest) continue;
                leader = candidate.Key;
                dominates = true;
                break;
            }

            Console.WriteLine("survival: " + string.Join("  ", byName
                .OrderByDescending(g => g.Count(r => r.Survived))
                .Select(g => g.Key.Split(' ')[0] + " " + g.Count(r => r.Survived) + "/" + g.Count())));
            Console.WriteLine(dominates
                ? "  *** " + leader + " STRICTLY WINS EVERY AXIS — that is a balance bug, not a choice. ***"
                : "  no site dominates: each is a different game.");
        }

        private static string Short(string name)
        {
            return name.Length <= 18 ? name : name.Substring(0, 18);
        }
    }
}
