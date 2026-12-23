using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Sim.Diag
{
    /// <summary>
    /// Plays the whole arc with a heuristic operator: land, survive, sweep, deploy,
    /// find ice, build the mine, stop dying.
    ///
    /// This is the real question the sim exists to answer — not "does each system
    /// work" but "does the LOOP BETWEEN THEM produce a story worth playing".
    /// </summary>
    public static class Campaign
    {
        public static void Run(int seed, int sols, LandingSite site = null)
        {
            CampaignOutcome outcome = Play(seed, sols, site, verbose: true);
            Console.WriteLine();
            Console.WriteLine("deployments: " + outcome.Deployments
                + "   outposts: " + outcome.Outposts
                + "   map explored: " + outcome.ExploredPercent.ToString("F0") + "%"
                + "   lost to rival: " + outcome.LostToRival);
        }

        /// <summary>
        /// Plays one campaign and returns what happened, so several landing sites can be
        /// compared without reading four hundred lines of log.
        /// </summary>
        public static CampaignOutcome Play(int seed, int sols, LandingSite site, bool verbose)
        {
            IRandomSource rng = new SeededRandom(seed);
            _verbose = verbose;
            LandingSite landing = site ?? LandingSites.UtopiaPlanitia;
            MarsColony c = new MarsColony(rng, MapGenerator.Generate(new SeededRandom(seed + 1), landing));

            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            // THREE generators, not two. With two, supply exactly equalled demand and
            // any single failure browned out the greenhouses, dropped water production
            // and spiralled — every run became a coin flip. An opening with no margin
            // is not tense, it is arbitrary.
            c.AddModule(new ModuleInstance("gen3", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            c.AddModule(new ModuleInstance("fuel", ModuleCatalog.FuelPlantT1));

            c.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT1));
            c.AddLandingParty();
            // NO HAND ASSIGNMENTS. Posting people by hand flips them to Manual and switches
            // the autopilot off for them, which would mean this harness stopped testing the
            // way the game is actually played. Everyone starts on Operations and the
            // autopilot sorts out who stands where — including reserving its own maintainers.
            // THE EXPEDITION BRINGS FOOD WITH IT. Omitting this was the single cause of
            // 0/5 survival at all four landing sites: the colony woke on sol 1 with a food
            // runway of ONE SOL, the operator read that as an emergency and queued three
            // hydroponics bays, each bay added water footprint (74 -> 134), and the water
            // loop collapsed by sol 78. Every "balance problem" chased through four rounds
            // of trials was this one missing line.
            c.Resources.Add(ResourceKind.Food, 600);
            c.Resources.Add(ResourceKind.Materials, 220);
            c.Resources.Add(ResourceKind.LifeSupport, 2000);
            c.Resources.Add(ResourceKind.Fuel, 140);
            c.SetVehicle(VehicleTier.Rover);
            c.RivalClaimIntervalSols = 40;
            c.RivalReach = 3;

            if (verbose)
            {
                Console.WriteLine("MARS COLONY — " + landing.Name + ", sol 0.");
                Console.WriteLine(landing.Blurb);
                Console.WriteLine("  advantage: " + landing.Advantage);
                Console.WriteLine("  cost:      " + landing.Cost + "\n");
            }

            int deployments = 0, outposts = 0, deploymentsLost = 0;
            int greenhouses = 0, generators = 0, depots = 0, reclaimers = 0, habitats = 0;
            int deaths = 0, injuries = 0, stormSols = 0, failures = 0;
            int lostAtSol = 0, contactSol = 0;
            bool warned = false, stormLogged = false;
            for (int sol = 1; sol <= sols; sol++)
            {
                TickReport r = c.Tick();

                deaths += r.Deaths.Count;
                failures += r.ModulesFailed.Count;
                if (c.Weather.IsStorming) stormSols++;
                if (contactSol == 0 && r.ContactEstablished) { contactSol = sol; Say(sol, "CONTACT  Earth is listening"); }
                foreach (string d in r.Deaths) Say(sol, "DEATH   " + d);
                if (r.RivalClaimed != null) Say(sol, "RIVAL   they have taken " + r.RivalClaimed);
                if (c.Weather.StormWarningSols > 0 && !warned)
                { Say(sol, "WEATHER " + r.Conditions + "   temp " + r.TemperatureC.ToString("F0") + "C"); warned = true; }
                if (c.Weather.IsStorming && !stormLogged)
                { Say(sol, "WEATHER " + r.Conditions + "  solar at " + (c.Weather.SolarTransmission * 100).ToString("F0") + "%"); stormLogged = true; }
                if (!c.Weather.IsStorming && stormLogged && c.Weather.StormWarningSols == 0)
                { Say(sol, "WEATHER  storm cleared. dust at " + (c.Dust * 100).ToString("F0") + "%"); stormLogged = false; warned = false; }
                foreach (string m in r.ModulesFailed) Say(sol, "FAILURE " + m + " is down");

                // The maintenance crew fix things inside the tick. This harness used to do
                // it from out here, which hid the fact that no unattended colony ever did.
                foreach (string m in r.ModulesRepaired) Say(sol, "REPAIR  " + m + " back online");

                // Sweep whenever the shortlist runs thin.
                if (sol % 20 == 0 && c.Map.Candidates.Count() < 4)
                {
                    var found = c.Map.Sweep(c.Vehicle.MaxRange, 4);
                    if (found.Count > 0)
                        Say(sol, "SWEEP   detected " + string.Join(", ", found.Select(s => s.Name)));
                }

                // Build on any surveyed ice we can afford — the priority.
                // ONE ice mine is enough to reverse the water countdown. The previous
                // heuristic built every mine it could find, put six of eight crew
                // outside, emptied the greenhouses and starved everyone at sol 136 —
                // with 504 water in the tanks. Solving one constraint by abandoning
                // another is the failure this game is actually about.
                // ICE FIRST, THEN ORE. Water has no substitute, so the first mine is always
                // ice — but a colony with only an ice mine still dies, just later and of a
                // different cause: materials hit zero around sol 120, repairs stop, broken
                // modules stay broken, and the survivors starve beside a full water tank.
                // This harness used to cap itself at ONE outpost, which made the plan's own
                // central claim — nothing in-base makes Materials — unsurvivable by design.
                // OutpostRole does not distinguish ice from ore — both are Extraction — so
                // identify them by what they actually produce.
                bool haveIce = c.Outposts.Any(o =>
                    o.Definition.ProductionPerSol.ContainsKey(ResourceKind.LifeSupport));
                bool haveOre = c.Outposts.Any(o =>
                    o.Definition.ProductionPerSol.ContainsKey(ResourceKind.Materials));

                OutpostDefinition wanted = null;
                MapSiteKind wantedKind = MapSiteKind.IceDeposit;
                if (!haveIce) { wanted = OutpostCatalog.IceMine; wantedKind = MapSiteKind.IceDeposit; }
                else if (!haveOre) { wanted = OutpostCatalog.OreMine; wantedKind = MapSiteKind.OreDeposit; }

                MapSite readyIce = wanted == null ? null
                    : c.Map.ReadyToExploit.FirstOrDefault(s => s.Kind == wantedKind);
                if (readyIce != null && c.Resources.Has(ResourceKind.Materials, wanted.BuildCostMaterials))
                {
                    // INVESTMENT BEATS PRODUCTION. Pull people off a module if that is
                    // what it takes — an ice mine is permanent, a sol of output is not.
                    // The first draft of this harness only used IDLE crew, and since
                    // Restaff() assigns every idle body to production, it never built a
                    // single outpost and bled out at sol 211. That is the whole lesson
                    // of the game, learned by a heuristic that was too greedy.
                    var spare = c.LivingCrew.Where(m => m.IsAvailable && m.CanEva
                        && m.Assignment != AssignmentKind.Outpost
                        && m.Assignment != AssignmentKind.Deployment
                        && m.AssignedModuleId != "gh1" && m.AssignedModuleId != "gh2")
                        .Take(2).ToList();
                    // Count SUCCESSES only. Incrementing to build the id inflated the
                    // reported outpost count on every refused build — 13.8 outposts per
                    // run at Utopia, which is not a number the map can even support.
                    string outpostId = "op" + (outposts + 1);
                    if (spare.Count == 2 && c.BuildOutpost(readyIce.Id, wanted, outpostId) != null)
                    {
                        outposts++;
                        foreach (CrewMember m in spare) c.AssignCrewToOutpost(m.Id, outpostId);
                        Say(sol, "OUTPOST " + wanted.DisplayName + " online at " + readyIce.Name +
                                 " — " + spare[0].Name + " and " + spare[1].Name + " stationed outside");
                    }
                }

                // --- BUY A HOPPER WHEN THE GROUND DEMANDS ONE.
                //
                // VALLES MARINERIS WAS 0/5 BECAUSE OF THIS. Its good ground is canyon floor
                // — the richest yields on any map and unreachable to a rover — so an
                // operator that never upgrades its transport is playing a map with almost
                // nothing on it, and dies with 40 water and 3 materials while standing next
                // to the best deposits in the game. The site's stated cost is "you need to
                // fly"; somebody has to actually decide to.
                //
                // Gated on it being WORTH it: at least a few known sites we cannot reach.
                // --- DECIDE WHAT TO BUILD, THEN WORK OUT WHETHER WE CAN. ---
                //
                // Deciding and acting used to be one if/else chain, which meant intent was
                // invisible: the operator could WANT a vehicle bay and be silently refused
                // because the workshop was empty, with nothing anywhere able to notice.
                BuildIntent intent = c.UnderConstruction.Count > 0 ? null : WhatToBuildNext(c, outposts);

                // SOMEBODY HAS TO BE AT THE BENCH — but only while there is a job for them.
                //
                // THIS IS WHY VALLES MARINERIS WAS 0/5. By sol 120 it was thriving: eight
                // crew, 273 water, 200 materials, an ice mine AND an ore mine. Then it
                // stalled dead for 160 sols and died. Four crew were committed to outposts
                // and two to upkeep, leaving two for the greenhouses, so the autopilot —
                // which puts food above fabrication, correctly — never staffed the workshop.
                // Fabrication rate zero refuses EVERY build, including the vehicle bay that
                // was the colony's only way out of a canyon it could not drive across.
                //
                // The autopilot cannot fix this for you: declining to starve people to man a
                // bench is the right call, and trading a food dip for a build is a judgement
                // about priorities. That is the player's job, and it is exactly what was
                // done by hand on the run that survived to sol 302.
                //
                // A first attempt assigned a fabricator whenever the rate was zero. Because
                // a standing order is STICKY that permanently stole a greenhouse hand even
                // with nothing to build, and Hellas fell from 4/5 to 2/5. Man the bench for
                // a job; send them back when it is done.
                // AND ONLY IF THE PANTRY CAN TAKE IT. Manning the bench costs a greenhouse
                // hand, and at a site already marginal on food that is fatal: an unconditional
                // version of this rule dropped Hellas Planitia from 4/5 to 2/5, because a
                // colony living hand to mouth would still pull somebody off the crop to go
                // and build a solar array. Coasting beats starving.
                double benchRunway = c.LivingCrew.Count() > 0
                    ? c.Resources.AmountOf(ResourceKind.Food) / c.LivingCrew.Count() : 0.0;

                if (intent != null && c.FabricationRate <= 0.0 && benchRunway >= 25.0)
                {
                    CrewMember bench = c.LivingCrew.FirstOrDefault(m =>
                        m.IsAvailable
                        && m.StandingOrder == StandingOrder.Operations
                        && m.Assignment != AssignmentKind.Outpost);
                    if (bench != null)
                    {
                        bench.SetStandingOrder(StandingOrder.Fabrication);
                        Say(sol, "ORDER   " + bench.Name + " to the workshop — " + intent.Why);
                    }
                }
                else if ((intent == null || benchRunway < 25.0) && c.UnderConstruction.Count == 0)
                {
                    // Nothing to build: hand the fabricators back to the food supply.
                    foreach (CrewMember idleHand in c.LivingCrew
                                 .Where(m => m.StandingOrder == StandingOrder.Fabrication).ToList())
                        idleHand.SetStandingOrder(StandingOrder.Operations);
                }

                if (intent != null && c.FabricationRate > 0.0
                    && c.QueueBuild(intent.Definition, intent.Id) != null)
                {
                    Say(sol, "BUILD   " + intent.Definition.DisplayName + " — " + intent.Why);
                }

                // A hopper is assembled IN the bay, once there is one and the materials are
                // there. This is the second half of the Valles wager.
                if (!c.Vehicle.CanFly && c.HasOperationalVehicleBay
                    && c.TryUpgradeVehicle(VehicleTier.Lander, out string _))
                {
                    Say(sol, "VEHICLE suborbital hopper assembled — the canyon is open");
                }

                if (r.ConstructionCompleted != null) Say(sol, "DONE    " + r.ConstructionCompleted);

                // GROW. Seven people and one robot cannot run two mining outposts, the greenhouses
                // and the upkeep at the same time. More robots are the game's own answer to that.
                if (sol % 10 == 0 && c.BuildHumanoid() == null) Say(sol, "QUEUED  another humanoid");

                // Deploy when we have fuel, a target, and people to spare.
                //
                // AND WHEN THE LARDER CAN TAKE IT. A deployment removes two people from the
                // greenhouses for a sol and can injure them for six more, so deploying on a
                // thin pantry is how a colony starves while its water tanks stay full —
                // which is exactly what every landing site did until this guard existed
                // (food 88 at sol 60, food 8 at sol 120, first starvation at sol 132).
                // This is the operator being sensible, not the sim being made kinder.
                double foodRunwaySols = c.LivingCrew.Count() > 0
                    ? c.Resources.AmountOf(ResourceKind.Food) / c.LivingCrew.Count()
                    : 0.0;
                int laidUp = c.LivingCrew.Count(m => m.IsInjured);
                bool canAffordATrip = foodRunwaySols >= 10.0 && laidUp <= 2;

                // EVERY EIGHT SOLS, NOT TWELVE. Water is a hard ~300-sol clock and the only
                // way off it is an ice mine, which needs a site SURVEYED by a deployment
                // first. At twelve-sol intervals the operator averaged half a mine per run
                // and died of thirst with a full pantry. Exploration is not optional here;
                // it is the water supply.
                if (sol % 8 == 0 && canAffordATrip)
                {
                    // PICK SOMETHING WE CAN ACTUALLY GET TO.
                    //
                    // This filtered by RANGE and forgot terrain, so it happily chose a
                    // canyon-floor site a rover cannot reach. LaunchDeployment then refused
                    // — silently, returning null — and the operator picked the same
                    // unreachable site again the next sol, and the next, forever.
                    //
                    // THIS IS WHAT KILLED VALLES MARINERIS. Its nearest ice is canyon floor,
                    // so from the moment that site was detected every single deployment was
                    // refused. The colony sat at sol 120 with eight crew, 273 water, 200
                    // materials, an ice mine and an ore mine, and did nothing at all for the
                    // next 160 sols before dying of thirst. Nothing errored; it simply
                    // stopped playing. The site with the most flight-only terrain was
                    // guaranteed to hit this first, which is exactly why it looked like a
                    // map balance problem and was not one.
                    MapSite target = c.Map.Candidates
                        .Where(s => s.Ring <= c.EffectiveReach
                                    && (!s.RequiresFlight || c.Vehicle.CanFly))
                        .OrderByDescending(s => s.Kind == MapSiteKind.IceDeposit)
                        .ThenBy(s => s.Ring).FirstOrDefault();
                    var team = c.LivingCrew.Where(m => m.CanEva && m.IsAvailable
                        && m.Assignment != AssignmentKind.Outpost).Take(2).Select(m => m.Id).ToList();

                    if (target != null && team.Count == 2)
                    {
                        Deployment d = c.LaunchDeployment(target.Id, team);
                        if (d != null)
                        {
                            deployments++;
                            while (d.Current != null && d.State == DeploymentState.InProgress)
                                d.Choose(d.Oxygen > 55 ? 0 : Math.Min(1, d.Current.Choices.Count - 1), 3);
                            DeploymentOutcome o = c.RecoverDeployment(d);
                            string haul = o.Banked.Count == 0 ? "nothing"
                                : string.Join(", ", o.Banked.Select(b => b.Value.ToString("F0") + " " + b.Key));
                            if (o.Lost) deploymentsLost++;
                            injuries += o.Injured.Count;
                            Say(sol, "DEPLOY  " + target.Name + " -> " + (o.Lost ? "LOST, " : "") + haul
                                     + (o.Injured.Count > 0 ? "  (injured: " + string.Join(", ", o.Injured) + ")" : ""));
                        }
                    }
                }

                if (sol % 60 == 0) Status(sol, c);
                if (!c.LivingCrew.Any())
                {
                    if (verbose) Console.WriteLine("\n*** COLONY LOST at sol " + sol + " ***");
                    lostAtSol = sol;
                    break;
                }
            }

            if (verbose) Console.WriteLine();
            Status(sols, c);

            return new CampaignOutcome
            {
                Site = landing,
                Seed = seed,
                SolsPlayed = lostAtSol > 0 ? lostAtSol : sols,
                LostAtSol = lostAtSol,
                CrewAlive = c.LivingCrew.Count(),
                CrewLost = deaths,
                Injuries = injuries,
                Deployments = deployments,
                DeploymentsLost = deploymentsLost,
                Outposts = outposts,
                ExploredPercent = c.Map.ExploredFraction * 100.0,
                LostToRival = c.Map.RivalClaimedCount,
                Water = c.Resources.AmountOf(ResourceKind.LifeSupport),
                Food = c.Resources.AmountOf(ResourceKind.Food),
                Materials = c.Resources.AmountOf(ResourceKind.Materials),
                Dust = c.Dust,
                StormSols = stormSols,
                ModuleFailures = failures,
                ContactSol = contactSol,
                MeanDoseMSv = c.LivingCrew.Any() ? c.LivingCrew.Average(m => m.CumulativeDoseMSv) : 0.0
            };
        }


        /// <summary>What the operator wants built next, and why. Decides only; acts on nothing.</summary>
        private sealed class BuildIntent
        {
            public ModuleDefinition Definition;
            public string Id;
            public string Why;
        }

        /// <summary>
        /// The operator's build priorities, in order. Each was learned the hard way and the
        /// comments record which failure produced it.
        /// </summary>
        private static BuildIntent WhatToBuildNext(MarsColony c, int outposts)
        {
            // HOLD BACK THE PRICE OF AN ICE MINE until one is built. Without this the
            // operator spent its materials on greenhouses, never had enough for the mine,
            // and every colony died of thirst with a full pantry. Water has no substitute.
            double iceReserve = outposts == 0 ? OutpostCatalog.IceMine.BuildCostMaterials : 0.0;
            double spendable = c.Resources.AmountOf(ResourceKind.Materials) - iceReserve;
            double runway = c.LivingCrew.Count() > 0
                ? c.Resources.AmountOf(ResourceKind.Food) / c.LivingCrew.Count() : 99.0;

            // THE DISH FIRST OF ALL. Skipping this left every colony cut off for 300 sols —
            // no supply drops, no crew, ever — and most "balance problems" traced back to it.
            if (c.Phase == MissionPhase.Blackout
                && !c.Modules.Any(m => m.Definition.Type == ModuleType.CommsArray)
                && spendable >= ModuleCatalog.CommsArrayT1.BuildCostMaterials)
                return new BuildIntent { Definition = ModuleCatalog.CommsArrayT1, Id = "comms",
                    Why = "nobody on Earth can hear us" };

            // WATER NEXT. Every greenhouse makes water worse, so a growing colony needs
            // reclaimers at least as often as it needs bays.
            if (c.SolsOfWaterRemaining < 60
                && spendable >= ModuleCatalog.LifeSupportT1.BuildCostMaterials)
                return new BuildIntent { Definition = ModuleCatalog.LifeSupportT1,
                    Id = "ls" + (c.Modules.Count(m => m.Definition.Type == ModuleType.LifeSupport) + 1),
                    Why = c.SolsOfWaterRemaining + " sols of water left" };

            // A WAY OUT OF THE CANYON. Only worth it where the ground actually demands it.
            // Triggered by the reachable map RUNNING OUT, not by a count of flight-only
            // sites. The operator can only sweep within its own range, and at Valles the
            // canyon rim sits just past it — so it never saw enough flight-only ground to
            // justify the hopper, and stalled with a fully explored pocket and nowhere to
            // go. "Nothing left I can drive to" is the signal it can actually observe.
            bool nowhereLeftToDrive = !c.Map.Candidates.Any(s =>
                s.Ring <= c.EffectiveReach && !s.RequiresFlight);
            if (!c.Vehicle.CanFly && nowhereLeftToDrive && !c.HasOperationalVehicleBay
                && spendable >= ModuleCatalog.VehicleBayT1.BuildCostMaterials
                             + VehicleCatalog.Lander.UpgradeCostMaterials)
                return new BuildIntent { Definition = ModuleCatalog.VehicleBayT1, Id = "bay",
                    Why = "nothing left within driving range" };

            // Then food — BUT ONLY IF THERE ARE HANDS TO WORK IT. A bay nobody stands in
            // adds water footprint and power draw and produces nothing, which is strictly
            // worse than not building it.
            if (runway < 30.0 && c.StaffingDeficit == 0
                && spendable >= ModuleCatalog.GreenhouseT1.BuildCostMaterials)
                return new BuildIntent { Definition = ModuleCatalog.GreenhouseT1,
                    Id = "gh" + (c.Modules.Count(m => m.Definition.Type == ModuleType.Greenhouse) + 1),
                    Why = "food runway " + runway.ToString("F0") + " sols" };

            // Then power, because every production number is scaled by it.
            if (c.Dust > 0.35 && spendable >= ModuleCatalog.GeneratorT1.BuildCostMaterials)
                return new BuildIntent { Definition = ModuleCatalog.GeneratorT1,
                    Id = "gen" + (c.Modules.Count(m => m.Definition.Type == ModuleType.Generator) + 1),
                    Why = "arrays at " + (c.Dust * 100).ToString("F0") + "% dust" };

            // Then somewhere to put what the deployments drag home.
            if (spendable > 180)
                return new BuildIntent { Definition = ModuleCatalog.StorageDepotT1,
                    Id = "depot" + (c.Modules.Count(m => m.Definition.Type == ModuleType.StorageDepot) + 1),
                    Why = "stores are full" };

            return null;
        }

        private static bool _verbose = true;

        private static void Say(int sol, string text)
        {
            if (!_verbose) return;
            Console.WriteLine("  sol " + sol.ToString().PadLeft(3) + "  " + text);
        }

        private static void Status(int sol, MarsColony c)
        {
            if (!_verbose) return;
            Console.WriteLine("  ---- sol " + sol + " ---- crew " + c.LivingCrew.Count()
                + " | water " + c.Resources.AmountOf(ResourceKind.LifeSupport).ToString("F0")
                + " | food " + c.Resources.AmountOf(ResourceKind.Food).ToString("F0")
                + " | mats " + c.Resources.AmountOf(ResourceKind.Materials).ToString("F0")
                + " | fuel " + c.Resources.AmountOf(ResourceKind.Fuel).ToString("F0")
                + " | footprint " + c.TotalWaterFootprint.ToString("F0")
                + " | dust " + (c.Dust * 100).ToString("F0") + "%");
        }
    }
}
