using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// The systems talking to each other. Individually the colony, the map and
    /// deployments are all provable; the GAME is whether the loop between them
    /// produces interesting pressure.
    /// </summary>
    [TestFixture]
    public class IntegrationTests
    {
        private static MarsColony Colony(int seed = 1)
        {
            IRandomSource rng = new SeededRandom(seed);
            // Hellas: an impact basin, so ice is reliably present near the colony —
            // these tests are about the build pipeline, not about prospecting luck.
            MarsColony c = new MarsColony(rng,
                MapGenerator.Generate(new SeededRandom(seed), LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            c.AddModule(new ModuleInstance("fuel", ModuleCatalog.FuelPlantT1));
            // NO BAY, NO ROVER. The bay is what lets anything above EVA leave the colony,
            // so a fixture that drives one must have built it.
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            for (int i = 0; i < 6; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.AssignCrewToModule("c0", "gen1");
            c.AssignCrewToModule("c1", "ls1");
            c.AssignCrewToModule("c2", "gh1");
            c.Resources.Add(ResourceKind.Materials, 200);
            c.Resources.Add(ResourceKind.LifeSupport, 1000);
            c.Resources.Add(ResourceKind.Fuel, 200);
            c.SetVehicle(VehicleTier.Rover);
            return c;
        }

        private static string FirstReachable(MarsColony c, MapSiteKind? kind = null)
        {
            c.Map.Sweep(maxRing: c.Vehicle.MaxRange, count: 30);
            // Must respect flight-only terrain, not just range — a rover cannot drive
            // into a canyon floor however close it is.
            return c.Map.Candidates
                .Where(s => c.Vehicle.CanReachSite(s.Ring, s.RequiresFlight)
                            && (kind == null || s.Kind == kind))
                .OrderBy(s => s.Ring).First().Id;
        }

        [Test]
        public void DeployingPullsCrewOffTheirPosts_SoProductionDrops()
        {
            // THE COST THAT MAKES EXPLORATION A DECISION. The autopilot backfills the
            // vacated post, but it cannot conjure hands — the shortfall lands somewhere.
            // It lands at the BOTTOM of the staffing priority, which is the fuel plant.
            // A/B ON THE SAME SEED. Comparing one colony across two sols would be
            // confounded by weather — solar output varies sol to sol, and on the first
            // run of this test that variance read as "deploying INCREASED production".
            // Two identical colonies on the same sol is the only clean comparison.
            MarsColony stayed = Colony();
            MarsColony went = Colony();
            string site = FirstReachable(went);

            // A FULL ROVER, deliberately. The fixture has 4 staffable posts and 6 crew,
            // so a two-person trip is absorbed entirely by the slack — which is itself
            // correct, and was why the first version of this test read as "no cost".
            // The cost only shows once you commit more than you can spare.
            Deployment d = went.LaunchDeployment(site, new List<string> { "c0", "c1", "c2" });
            Assert.That(d, Is.Not.Null);

            stayed.Tick();
            went.Tick();

            // NOT a comparison of total production. Counter-intuitively, the colony with
            // MORE posts staffed can report LOWER gross output: staffing the fuel plant
            // adds power demand, which cuts power satisfaction, which scales down what
            // every other module makes. Summed production is therefore not a measure of
            // how well-staffed a colony is. Posts filled is.
            int postsStaffed(MarsColony c) =>
                c.LivingCrew.Count(m => m.Assignment == AssignmentKind.Module);

            Assert.That(postsStaffed(went), Is.LessThan(postsStaffed(stayed)),
                "Three people are outside. The autopilot reshuffles, but cannot conjure hands.");
        }

        [Test]
        public void TheAutopilotBackfillsTheCriticalPostsFirst()
        {
            // WHY AUTOPILOT IS SAFE BUT SLOW. Air and power are always covered; the
            // things that compound — fuel, research, fabrication — are what starve.
            MarsColony c = Colony();
            string site = FirstReachable(c);
            c.LaunchDeployment(site, new List<string> { "c0", "c1" });

            TickReport during = c.Tick();

            Assert.That(during.Produced.ContainsKey(ResourceKind.Power), Is.True);
            Assert.That(during.Produced[ResourceKind.Power], Is.GreaterThan(0),
                "The generator got backfilled without being asked.");
            Assert.That(c.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Deployment),
                "And the player's manual choice was not quietly reverted.");
        }

        /// <summary>Too far to walk, so it takes the rover.</summary>
        private static string FarPlace(MarsColony c)
        {
            return FarSite.AddTo(c, "far");
        }

        [Test]
        public void NearPlacesAreWalkedTo_WithoutFuelOrTheRover()
        {
            MarsColony c = Colony();
            string near = c.Map.Candidates.First(MarsColony.IsWalk).Id;
            c.Resources.Consume(ResourceKind.Fuel, 1000);
            c.VehicleReadySol = c.Sol + 5;

            Deployment walk = c.LaunchDeployment(near, new List<string> { "c3" });
            Assert.That(walk, Is.Not.Null);
            walk.Abort();
            c.RecoverDeployment(walk);
            Assert.That(c.VehicleReadySol, Is.EqualTo(c.Sol + 5), "the rover never left");
        }

        /// <summary>Two robots, a hopper and enough fuel: everybody gets the best way that is left.</summary>
        [Test]
        public void ManyTeams_AreOutAtOnce()
        {
            MarsColony c = Colony();
            c.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Lander);
            c.Resources.SetCap(ResourceKind.Fuel, 900);
            c.Resources.Add(ResourceKind.Fuel, 900);
            for (int i = 0; i < 4; i++)
            {
                c.Map.Add(new MapSite("two" + i, "two", 2, MapSiteKind.OreDeposit, 1.0, 40 + i * 20, 3) { });
                c.Map.ById("two" + i).Detect();
                c.AddCrew(new CrewMember("m" + i, "M" + i, 3));
            }
            for (int i = 0; i < 4; i++) Assert.That(c.SendExpedition("two" + i, new[] { "m" + i }), Is.True, c.PlanTrip("two" + i, new[] { "m" + i }).Refusal);
            Assert.That(c.Expeditions.Select(e => e.Way), Is.EqualTo(new[] { TripWay.Hopper, TripWay.Rover, TripWay.Walk, TripWay.Walk }));
            Assert.That(c.Expeditions[2].LegSols, Is.EqualTo(2), "it takes longer on foot");

            MapSite far = new MapSite("far", "far", 3, MapSiteKind.OreDeposit, 1.0, 200, 3);
            c.Map.Add(far);
            far.Detect();
            Assert.That(c.PlanTrip("far", new[] { "c0" }).Refusal, Does.Contain("is ready in"));
            MarsColony back = Shelter.Logic.Persistence.ColonySerializer.Restore(
                Shelter.Logic.Persistence.ColonySerializer.Capture(c, new SeededRandom(1)), out _);
            Assert.That(back.Expeditions.Select(e => e.Way), Is.EqualTo(c.Expeditions.Select(e => e.Way)));
        }

        [Test]
        public void LaunchingCostsFuel_TyingTheIceChainToMobility()
        {
            MarsColony c = Colony();
            string site = FarPlace(c);
            double before = c.Resources.AmountOf(ResourceKind.Fuel);

            c.LaunchDeployment(site, new List<string> { "c3" });

            Assert.That(c.Resources.AmountOf(ResourceKind.Fuel), Is.LessThan(before));
        }

        [Test]
        public void NoFuel_MeansNoExploration()
        {
            // The failure mode the ice chain exists to prevent: stranded at home.
            MarsColony c = Colony();
            string site = FarPlace(c);
            c.Resources.Consume(ResourceKind.Fuel, 1000);

            Assert.That(c.LaunchDeployment(site, new List<string> { "c3" }), Is.Null);
        }

        [Test]
        public void EvaRestrictedCrew_CannotBeSentOut()
        {
            MarsColony c = Colony();
            string site = FirstReachable(c);
            c.CrewById("c3").AccrueDose(DoseModel.EvaRestrictedMSv);

            Assert.That(c.LaunchDeployment(site, new List<string> { "c3" }), Is.Null,
                "The dose ceiling is enforced at the colony boundary, not left to the UI.");
        }

        [Test]
        public void ARoundTrip_BanksTheHaulAndSurveysTheSite()
        {
            MarsColony c = Colony(seed: 12);
            string siteId = FirstReachable(c);
            Deployment d = c.LaunchDeployment(siteId, new List<string> { "c3", "c4" });
            while (d.Current != null && d.State == DeploymentState.InProgress)
                d.Choose(d.Current.Choices.Count - 1, crewSkill: 4);   // play it safe

            DeploymentOutcome outcome = c.RecoverDeployment(d);

            Assert.That(outcome.Surveyed, Is.True);
            Assert.That(c.Map.ById(siteId).State, Is.EqualTo(MapSiteState.Surveyed));
            Assert.That(c.CrewById("c3").Assignment, Is.Not.EqualTo(AssignmentKind.Deployment),
                "Survivors come home and are available again.");
        }

        [Test]
        public void ALostDeployment_CostsPeopleNotJustCargo()
        {
            MarsColony c = Colony(seed: 8);
            string siteId = FirstReachable(c);
            Deployment d = c.LaunchDeployment(siteId, new List<string> { "c3", "c4" });
            // Burn oxygen recklessly until it is gone.
            while (d.Current != null && d.State == DeploymentState.InProgress)
                d.Choose(0, crewSkill: 1);

            if (d.State != DeploymentState.Lost) Assert.Ignore("Seed did not produce a loss; covered by DeploymentTests.");

            DeploymentOutcome outcome = c.RecoverDeployment(d);
            Assert.That(outcome.Lost, Is.True);
            Assert.That(outcome.Banked.Values.Sum(), Is.EqualTo(0.0));
            Assert.That(outcome.Injured, Is.Not.Empty);
            Assert.That(c.CrewById("c3").IsInjured, Is.True, "Injured crew are off duty — the colony pays too.");
        }

        [Test]
        public void SurveyedDeposit_BecomesAnOutpost_WhichLiftsACap()
        {
            // The full arc: detect -> survey -> build -> the constraint lifts.
            MarsColony c = Colony(seed: 4);
            c.Map.Sweep(maxRing: 3, count: 40);
            MapSite ice = c.Map.Candidates.First(s => s.Kind == MapSiteKind.IceDeposit && s.Ring <= 3);
            ice.Survey();

            double capBefore = c.Resources.CapOf(ResourceKind.LifeSupport);
            OutpostInstance mine = c.BuildOutpost(ice.Id, OutpostCatalog.IceMine, "ice1");

            Assert.That(mine, Is.Not.Null);
            Assert.That(ice.State, Is.EqualTo(MapSiteState.Exploited));
            Assert.That(c.Resources.CapOf(ResourceKind.LifeSupport), Is.GreaterThan(capBefore),
                "Discoveries raise CAPS, not income.");
        }

        [Test]
        public void YouCannotBuildOnAPlaceNobodyHasVisited()
        {
            MarsColony c = Colony(seed: 4);
            c.Map.Sweep(maxRing: 3, count: 40);
            MapSite ice = c.Map.Candidates.First(s => s.Kind == MapSiteKind.IceDeposit);

            Assert.That(c.BuildOutpost(ice.Id, OutpostCatalog.IceMine, "ice1"), Is.Null,
                "Detected is a guess. You build on facts.");
        }

        [Test]
        public void TheRivalTakesGroundAsSolsPass()
        {
            MarsColony c = Colony(seed: 21);
            c.RivalClaimIntervalSols = 10;
            c.RivalReach = 3;

            for (int i = 0; i < 50; i++) c.Tick();

            Assert.That(c.Map.RivalClaimedCount, Is.GreaterThan(0),
                "The map must SHRINK as the game goes on.");
        }

        [Test]
        public void AClaimedSite_CannotBeDeployedTo()
        {
            MarsColony c = Colony(seed: 30);
            string siteId = FirstReachable(c);
            c.Map.ById(siteId).RivalClaim();

            Assert.That(c.LaunchDeployment(siteId, new List<string> { "c3" }), Is.Null,
                "Hesitation costs you the site outright.");
        }
        [Test]
        public void AddingAModule_DoesNotDestroyStoredResources()
        {
            // REGRESSION. RecomputeCapacities used to zero every cap before rebuilding,
            // and SetCap clamps stored amounts down to the cap — so adding anything
            // wiped the colony's stores. It presented as a mysterious death spiral five
            // sols after building an ice mine.
            MarsColony c = Colony(seed: 77);
            double waterBefore = c.Resources.AmountOf(ResourceKind.LifeSupport);
            double matsBefore = c.Resources.AmountOf(ResourceKind.Materials);
            Assert.That(waterBefore, Is.GreaterThan(0.0));

            c.AddModule(new ModuleInstance("hab9", ModuleCatalog.HabitatT1));

            Assert.That(c.Resources.AmountOf(ResourceKind.LifeSupport), Is.EqualTo(waterBefore),
                "Building a habitat must not empty the water tanks.");
            Assert.That(c.Resources.AmountOf(ResourceKind.Materials), Is.EqualTo(matsBefore));
        }

        [Test]
        public void BuildingAnOutpost_DoesNotDestroyStoredResources()
        {
            MarsColony c = Colony(seed: 78);
            c.Map.Sweep(maxRing: 3, count: 40);
            MapSite ice = c.Map.Candidates.First(s => s.Kind == MapSiteKind.IceDeposit && s.Ring <= 3);
            ice.Survey();
            double waterBefore = c.Resources.AmountOf(ResourceKind.LifeSupport);

            c.BuildOutpost(ice.Id, OutpostCatalog.IceMine, "ice1");

            Assert.That(c.Resources.AmountOf(ResourceKind.LifeSupport), Is.EqualTo(waterBefore),
                "The ice mine should RAISE the cap, not empty the tanks.");
    }
}
}
