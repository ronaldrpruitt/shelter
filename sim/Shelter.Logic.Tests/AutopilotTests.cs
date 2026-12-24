using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// STANDING ORDERS, NOT MICROMANAGEMENT. The player says what somebody is for; the
    /// autopilot works out what that means today. The load-bearing property is that the
    /// autopilot is a COWARD — it keeps a colony alive indefinitely and advances it
    /// slowly, so every real gain traces back to a moment the player overrode it.
    /// </summary>
    [TestFixture]
    public class AutopilotTests
    {
        private static MarsColony Colony(IRandomSource rng = null)
        {
            MarsColony c = new MarsColony(rng ?? new SeededRandom(7),
                MapGenerator.Generate(new SeededRandom(7), LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("gh", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            for (int i = 0; i < 6; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.Resources.Add(ResourceKind.LifeSupport, 1000);
            c.Resources.Add(ResourceKind.Food, 1000);
            c.Resources.Add(ResourceKind.Materials, 200);
            return c;
        }

        [Test]
        public void NobodyStandsAroundUnasked()
        {
            // The whole point: you should not have to post six people every sol.
            MarsColony c = Colony();
            c.Tick();

            Assert.That(c.LivingCrew.All(m => m.Assignment != AssignmentKind.Idle), Is.True,
                "Every crew member found something to do without being told.");
        }

        [Test]
        public void AirAndPowerAreStaffedBeforeAnythingThatCompounds()
        {
            // WHY AUTOPILOT IS SAFE BUT SLOW. With too few hands, the things that make the
            // colony bigger are what starve — never the things that keep it breathing.
            MarsColony c = new MarsColony(new SeededRandom(7),
                MapGenerator.Generate(new SeededRandom(7), LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gh", ModuleCatalog.GreenhouseT1));     // priority 2
            c.AddModule(new ModuleInstance("lab", ModuleCatalog.LaboratoryT1));    // priority 7
            c.AddCrew(new CrewMember("only", "Solo", 3));
            c.Resources.Add(ResourceKind.LifeSupport, 500);
            c.Resources.Add(ResourceKind.Food, 500);

            c.Tick();

            Assert.That(c.CrewById("only").AssignedModuleId, Is.EqualTo("gh"),
                "One pair of hands goes to food, not to research.");
        }

        [Test]
        public void ANewHigherPriorityPostPullsSomebodyOffALowerOne()
        {
            // THE AUTOPILOT REBALANCES, it does not only fill vacancies. Without this, a
            // greenhouse built to fix a food shortage stood empty beside a fully staffed
            // workshop — and because a bay still draws water and power while producing
            // nothing, building it was strictly worse than not building it.
            MarsColony c = Colony();
            c.Tick();
            Assert.That(c.LivingCrew.Count(m =>
                c.ModuleById(m.AssignedModuleId)?.Definition.Type == ModuleType.Workshop),
                Is.GreaterThan(0), "precondition: the workshop is staffed");

            c.AddModule(new ModuleInstance("gh9", ModuleCatalog.GreenhouseT1));
            c.Tick();

            Assert.That(c.ModuleById("gh9").AssignedCrewIds.Count, Is.GreaterThan(0),
                "Food outranks fabrication, so somebody moved to the new bay.");
        }

        [Test]
        public void RebalancingDoesNotChurnPeopleBetweenEqualPosts()
        {
            // A move happens only when the open post genuinely OUTRANKS the current one.
            // Otherwise crew would shuffle between equivalent posts every single sol.
            MarsColony c = Colony();
            c.AddModule(new ModuleInstance("gh9", ModuleCatalog.GreenhouseT1));
            c.Tick();

            Dictionary<string, string> before = c.LivingCrew
                .Where(m => m.Assignment == AssignmentKind.Module)
                .ToDictionary(m => m.Id, m => m.AssignedModuleId);
            for (int i = 0; i < 5; i++) c.Tick();

            foreach (KeyValuePair<string, string> was in before)
                Assert.That(c.CrewById(was.Key).AssignedModuleId, Is.EqualTo(was.Value),
                    was.Key + " was shuffled between equivalent posts");
        }

        private static int In(MarsColony c, string moduleId) { return c.ModuleById(moduleId).AssignedCrewIds.Count; }

        [Test]
        public void WithPlentyOfFood_EveryBuildingGetsOneBeforeAnyGetsTwo()
        {
            MarsColony c = Colony();
            c.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("radio", ModuleCatalog.CommsArrayT1));
            foreach (string id in new[] { "c0", "c1" }) c.AssignCrewToModule(id, "gh", fromAutopilot: true);
            foreach (string id in new[] { "c2", "c3" }) c.AssignCrewToModule(id, "gh2", fromAutopilot: true);
            for (int i = 6; i < 8; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            for (int i = 0; i < 6; i++) c.Tick();

            Assert.That(c.Modules.Where(m => m.Definition.CrewSlots > 0 && m.AssignedCrewIds.Count == 0), Is.Empty);
        }

        [Test]
        public void SomebodyPutOnRepairsCountsTowardsTheRepairCrew()
        {
            MarsColony c = Colony();
            c.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("radio", ModuleCatalog.CommsArrayT1));
            c.AddCrew(new CrewMember("c6", "Crew6", 3));
            c.CrewById("c6").SetStandingOrder(StandingOrder.Maintenance);
            for (int i = 0; i < 4; i++) c.Tick();

            Assert.That(c.Crew.Count(m => m.Assignment == AssignmentKind.Maintenance), Is.LessThanOrEqualTo(2),
                "whoever the player picked, and nobody on top of what is needed");
        }

        [Test]
        public void NoBuildingStandsEmptyWhileAnotherHasTwo()
        {
            MarsColony c = Colony();
            c.AddModule(new ModuleInstance("biosphere", ModuleCatalog.GreenhouseT3));
            c.Resources.Add(ResourceKind.Power, 1000);
            c.Resources.Add(ResourceKind.Food, 300);
            for (int i = 0; i < 6; i++)
            {
                c.Tick();
                bool isAnyEmpty = c.Modules.Any(m => m.Definition.CrewSlots > 0 && m.AssignedCrewIds.Count == 0);
                bool hasAnySpare = c.Modules.Any(m => m.AssignedCrewIds.Count > 1);
                Assert.That(isAnyEmpty && hasAnySpare, Is.False, "sol " + c.Sol);
            }
        }

        [Test]
        public void ABuildingFinishedThisSolIsNotEmptyAtTheEndOfIt()
        {
            MarsColony c = Colony();
            c.Resources.Add(ResourceKind.Power, 1000);
            c.Resources.Add(ResourceKind.Food, 1000);
            c.Tick();
            c.AddCrew(new CrewMember("new", "Newcomer", 3));
            c.Tick();
            Assert.That(c.Crew.Any(m => m.Assignment == AssignmentKind.Idle), Is.False);
        }

        [Test]
        public void SomebodyWithNothingToDoGoesToAnEmptyMine()
        {
            MarsColony c = Colony();
            c.AddModule(new ModuleInstance("biosphere", ModuleCatalog.GreenhouseT3));
            for (int i = 0; i < 2; i++) c.AddModule(new ModuleInstance("store" + i, ModuleCatalog.StorageDepotT1));
            for (int i = 0; i < 4; i++) c.AddModule(new ModuleInstance("sun" + i, ModuleCatalog.GeneratorT1));
            c.Resources.Add(ResourceKind.Power, 1000);
            c.Resources.Add(ResourceKind.Food, 1000);
            c.AddOutpost(new OutpostInstance("ice", OutpostCatalog.IceMine));
            for (int i = 6; i < 12; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            for (int i = 0; i < 3; i++) c.Tick();

            Assert.That(c.Outposts[0].AssignedCrewIds, Is.Not.Empty);
            Assert.That(c.CrewById(c.Outposts[0].AssignedCrewIds[0]).StandingOrder, Is.EqualTo(StandingOrder.OutpostDuty), "they stay with it");
        }

        [Test]
        public void FillEveryPlace_MovesWhoeverWasPlacedByHand()
        {
            MarsColony c = Colony();
            c.AssignCrewToModule("c0", "shop");
            c.AssignCrewToModule("c1", "shop");
            c.CrewById("c2").SetStandingOrder(StandingOrder.Guard);

            Assert.That(c.FillEveryPlace(), Is.Null);
            Assert.That(c.CrewById("c0").StandingOrder, Is.EqualTo(StandingOrder.Operations));
            Assert.That(c.CrewById("c2").Assignment, Is.EqualTo(AssignmentKind.Security), "guards keep their job");
            Assert.That(In(c, "gh"), Is.GreaterThan(0));
            Assert.That(c.FillEveryPlace(), Is.Not.Null, "a second time there is nothing to do, and it says so");
        }

        [Test]
        public void AnExplicitPostingIsNeverQuietlyUndone()
        {
            // THE TRUST PROPERTY. If the autopilot can reverse a decision the player made,
            // the player stops making decisions.
            MarsColony c = Colony();
            c.AssignCrewToModule("c0", "shop");

            for (int i = 0; i < 10; i++) c.Tick();

            Assert.That(c.CrewById("c0").StandingOrder, Is.EqualTo(StandingOrder.Manual));
            Assert.That(c.CrewById("c0").AssignedModuleId, Is.EqualTo("shop"));
        }

        [Test]
        public void TheAutopilotWillNotSendAnyoneOutIntoAStorm()
        {
            MarsColony c = Colony();
            c.AddOutpost(new OutpostInstance("ice", OutpostCatalog.IceMine));
            c.CrewById("c0").SetStandingOrder(StandingOrder.OutpostDuty);
            c.Tick();
            Assert.That(c.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Outpost),
                "Fine weather: the posting happens.");

            c.Weather.ForceStorm(intensity: 0.9, durationSols: 6, warningSols: 0);
            c.Tick();

            Assert.That(c.CrewById("c0").Assignment, Is.Not.EqualTo(AssignmentKind.Outpost));
            Assert.That(c.CrewById("c0").HeldBackReason, Is.EqualTo("dust storm"));
        }

        [Test]
        public void PressingPostureWorksAMildStormThatStandardWillNot()
        {
            // THE ONE LEVER that changes how much the autopilot will risk, without
            // making the player re-post anybody.
            MarsColony standard = Colony();
            MarsColony pressing = Colony();
            foreach (MarsColony c in new[] { standard, pressing })
            {
                c.AddOutpost(new OutpostInstance("ice", OutpostCatalog.IceMine));
                c.CrewById("c0").SetStandingOrder(StandingOrder.OutpostDuty);
                c.Weather.ForceStorm(intensity: 0.4, durationSols: 6, warningSols: 0);
            }
            pressing.Posture = RiskPosture.Press;

            standard.Tick();
            pressing.Tick();

            Assert.That(standard.CrewById("c0").Assignment, Is.Not.EqualTo(AssignmentKind.Outpost));
            Assert.That(pressing.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Outpost),
                "Pressing accepts a mild storm. It is still the player's call.");
        }

        [Test]
        public void EvenPressingComesInFromASevereStorm()
        {
            MarsColony c = Colony();
            c.Posture = RiskPosture.Press;
            c.AddOutpost(new OutpostInstance("ice", OutpostCatalog.IceMine));
            c.CrewById("c0").SetStandingOrder(StandingOrder.OutpostDuty);
            c.Weather.ForceStorm(intensity: 0.95, durationSols: 6, warningSols: 0);

            c.Tick();

            Assert.That(c.CrewById("c0").Assignment, Is.Not.EqualTo(AssignmentKind.Outpost),
                "There is no posture that walks into a whiteout.");
        }

        [Test]
        public void HeldBackCrewAreStillPutToWorkIndoors()
        {
            // Refusing to go outside is not an excuse to do nothing.
            MarsColony c = Colony();
            c.AddOutpost(new OutpostInstance("ice", OutpostCatalog.IceMine));
            c.CrewById("c0").SetStandingOrder(StandingOrder.OutpostDuty);
            c.Weather.ForceStorm(intensity: 0.9, durationSols: 6, warningSols: 0);

            c.Tick();

            Assert.That(c.CrewById("c0").Assignment, Is.Not.EqualTo(AssignmentKind.Idle));
            Assert.That(c.CrewById("c0").HeldBackReason, Is.Not.Null,
                "And it always says WHY — an unexplained idle colonist reads as a bug.");
        }

        [Test]
        public void RecallAllBringsEverybodyHomeInOneAction()
        {
            // For the moment a storm warning lands and you do not want to think about
            // who is where.
            MarsColony c = Colony();
            c.AddOutpost(new OutpostInstance("ice", OutpostCatalog.IceMine));
            c.AddOutpost(new OutpostInstance("ore", OutpostCatalog.OreMine));
            c.AssignCrewToOutpost("c0", "ice");
            c.AssignCrewToOutpost("c1", "ore");

            c.RecallAll();

            Assert.That(c.LivingCrew.Any(m => m.Assignment == AssignmentKind.Outpost), Is.False);
            Assert.That(c.CrewById("c0").StandingOrder, Is.EqualTo(StandingOrder.Operations),
                "Recall also clears Manual, or they would never go back out.");
        }

        [Test]
        public void InjuredCrewAreLeftAloneToHeal()
        {
            MarsColony c = Colony();
            c.CrewById("c0").Injure(5);

            c.Tick();

            Assert.That(c.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Idle),
                "The autopilot does not post somebody who is laid up.");
        }

        [Test]
        public void FabricatorsWorkTheQueueAndOtherwiseMakeThemselvesUseful()
        {
            MarsColony idleQueue = Colony();
            idleQueue.CrewById("c0").SetStandingOrder(StandingOrder.Fabrication);
            idleQueue.Tick();
            Assert.That(idleQueue.CrewById("c0").Assignment, Is.Not.EqualTo(AssignmentKind.Idle),
                "Nothing queued is not a reason to stand still.");

            MarsColony busy = Colony();
            busy.CrewById("c0").SetStandingOrder(StandingOrder.Fabrication);
            // Tick first: QueueBuild refuses when FabricationRate is zero, and the rate is
            // zero until somebody is actually at the bench. You cannot queue a job in a
            // workshop nobody is standing in.
            busy.Tick();
            Assert.That(busy.QueueBuild(ModuleCatalog.StorageDepotT1, "depot"), Is.Not.Null);
            busy.Tick();

            Assert.That(busy.CrewById("c0").AssignedModuleId, Is.EqualTo("shop"),
                "With a job on the board, the fabricator is at the bench.");
        }

        [Test]
        public void TurningTheAutopilotOffLeavesTheColonyExactlyAsPosted()
        {
            // Full manual control stays available — and is what lets the other unit tests
            // construct a deliberately understaffed colony.
            MarsColony c = Colony();
            c.AutopilotEnabled = false;

            c.Tick();

            Assert.That(c.LivingCrew.All(m => m.Assignment == AssignmentKind.Idle), Is.True);
        }

        /// <summary>
        /// A colony whose supply chains are actually closed: surplus power, one greenhouse
        /// per crew load, ice for water, ore for the materials that repairs eat.
        ///
        /// Tuning this fixture is what exposed the two worst autopilot bugs — see
        /// <see cref="TheAutopilotHoldsAClosedColonyForAMartianYear"/>.
        /// </summary>
        private static MarsColony SelfSufficientColony()
        {
            MarsColony c = new MarsColony(new SeededRandom(7),
                MapGenerator.Generate(new SeededRandom(7), LandingSites.HellasPlanitia));
            foreach (string id in new[] { "gen1", "gen2", "gen3", "gen4" })
                c.AddModule(new ModuleInstance(id, ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("ls2", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            c.AddModule(new ModuleInstance("depot1", ModuleCatalog.StorageDepotT1));
            c.AddModule(new ModuleInstance("depot2", ModuleCatalog.StorageDepotT1));
            for (int i = 0; i < 8; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));

            c.AddOutpost(new OutpostInstance("ice", OutpostCatalog.IceMine));
            c.AddOutpost(new OutpostInstance("ore", OutpostCatalog.OreMine));
            c.CrewById("c5").SetStandingOrder(StandingOrder.OutpostDuty);
            c.CrewById("c6").SetStandingOrder(StandingOrder.OutpostDuty);

            c.Resources.Add(ResourceKind.LifeSupport, 1000);
            c.Resources.Add(ResourceKind.Food, 1000);
            c.Resources.Add(ResourceKind.Materials, 200);
            return c;
        }

        [Test]
        public void TheAutopilotHoldsAClosedColonyForAMartianYear()
        {
            // THE EQUILIBRIUM CLAIM. Set standing orders, walk away, come back to a colony
            // that is alive and has not advanced. That is an honest idle design: it does
            // not reward absence, it just does not punish it.
            //
            // This test found the two worst autopilot bugs. First it posted every hand to a
            // module, left nobody sweeping the arrays, and starved at sol 100 with full
            // water tanks. Then, with maintainers reserved, it rotted anyway — five modules
            // down by sol 167 beside a full materials store, because TryRepair was never
            // called from inside the tick at all. Neither was visible in the source.
            MarsColony c = SelfSufficientColony();
            for (int i = 0; i < 668; i++) c.Tick();

            Assert.That(c.LivingCrew.Count(), Is.EqualTo(8), "Nobody died on autopilot.");
            Assert.That(c.Modules.Count(m => !m.IsOperational), Is.EqualTo(0),
                "And nothing was left broken.");
        }

        [Test]
        public void UpkeepNeverOutranksFood_EvenWhenThePanelsAreFilthy()
        {
            // Scaling cleaners with dust is right; doing it uncapped is not. Uncapped, a
            // storm at Hellas sent four of eight crew sweeping, left the greenhouses running
            // on two, and starved somebody at sol 658 of a 668-sol run. Cleaning is
            // insurance. Food is not optional.
            MarsColony c = SelfSufficientColony();
            c.Tick();
            int greenhousePosts = c.Modules
                .Where(m => m.Definition.Type == ModuleType.Greenhouse)
                .Sum(m => m.Definition.CrewSlots);

            // Force filthy panels, then let the autopilot re-decide.
            c.Weather.ForceStorm(intensity: 1.0, durationSols: 40, warningSols: 0);
            for (int i = 0; i < 40; i++) c.Tick();

            int inGreenhouses = c.LivingCrew.Count(m =>
                m.Assignment == AssignmentKind.Module
                && c.ModuleById(m.AssignedModuleId)?.Definition.Type == ModuleType.Greenhouse);

            Assert.That(c.Dust, Is.GreaterThan(0.25), "The panels really are filthy.");
            Assert.That(inGreenhouses, Is.EqualTo(greenhousePosts),
                "Every food post is still staffed. Cleaners come out of the SLACK, not the bays.");
        }

        [Test]
        public void MaintainersAreAlwaysReserved_BecauseNobodyWouldAssignThemByHand()
        {
            // The panels silt up whether or not anyone thought about it.
            MarsColony c = Colony();
            c.Tick();

            Assert.That(c.LivingCrew.Any(m => m.Assignment == AssignmentKind.Maintenance), Is.True);
        }

        [Test]
        public void TheMaintenanceCrewPutThingsBackOnline()
        {
            MarsColony c = SelfSufficientColony();
            c.Tick();
            ModuleInstance victim = c.Modules.First(m => m.Id == "gh1");
            victim.Fail();

            TickReport r = c.Tick();

            Assert.That(victim.IsOperational, Is.True);
            Assert.That(r.ModulesRepaired, Is.Not.Empty,
                "A technician standing next to a broken greenhouse fixes the greenhouse.");
        }

        [Test]
        public void WithNoMaterialsNothingGetsFixed()
        {
            // Which is how an ore outpost stops being a nice-to-have and becomes life support.
            MarsColony c = SelfSufficientColony();
            c.Tick();
            c.Resources.Consume(ResourceKind.Materials,
                c.Resources.AmountOf(ResourceKind.Materials));
            ModuleInstance victim = c.Modules.First(m => m.Id == "gh1");
            victim.Fail();

            TickReport r = c.Tick();

            Assert.That(r.ModulesRepaired, Is.Empty);
            Assert.That(victim.IsOperational, Is.False);
        }
    }
}
