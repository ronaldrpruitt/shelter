using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Mission;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class PersistenceTests
    {
        /// <summary>
        /// A colony that actually SURVIVES the run, so these tests exercise
        /// persistence rather than accidentally testing death. The greenhouse is
        /// fully staffed (2 slots) — an earlier draft left it half-crewed, producing
        /// 3.5 food against 6 mouths, and quietly starved everyone before the save.
        /// </summary>
        private static MarsColony Played(out SeededRandom rng, int sols = 40)
        {
            rng = new SeededRandom(4242);
            MarsColony c = new MarsColony(rng, MapGenerator.Generate(new SeededRandom(99)));
            c.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            for (int i = 0; i < 6; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            c.AddModule(new ModuleInstance("lab", ModuleCatalog.LaboratoryT1));
            c.AssignCrewToModule("c0", "lab");
            c.AssignCrewToModule("c1", "lab");
            c.AssignCrewToModule("c2", "gh1");
            c.AssignCrewToModule("c3", "gh1");        // both slots — otherwise they starve
            c.AssignCrew("c5", AssignmentKind.Maintenance);
            c.Resources.Add(ResourceKind.Materials, 150);
            c.Resources.Add(ResourceKind.LifeSupport, 1000);
            c.Resources.Add(ResourceKind.Food, 60);
            c.SetVehicle(VehicleTier.Rover);
            c.RivalClaimIntervalSols = 15;

            c.Map.Sweep(3, 6);
            MapSite ice = c.Map.Candidates.FirstOrDefault(s => s.Kind == MapSiteKind.IceDeposit);
            if (ice != null)
            {
                ice.Survey();
                c.BuildOutpost(ice.Id, OutpostCatalog.IceMine, "ice1");
                c.AssignCrewToOutpost("c4", "ice1");
            }
            // A real player repairs what breaks. Without this the greenhouse failed
            // around sol 20 and stayed broken, and the fixture starved before the save
            // was ever taken — which is correct colony behaviour and a useless test.
            for (int i = 0; i < sols; i++)
            {
                c.Tick();
                foreach (ModuleInstance broken in c.Modules.Where(m => !m.IsOperational).ToList())
                    c.TryRepair(broken.Id);
            }
            return c;
        }

        [Test]
        public void DeadCrew_AreRemovedFromTheirPosts()
        {
            // REGRESSION. KillMostVulnerable used to call Kill() before detaching, and
            // Kill() nulls AssignedModuleId — which is the field the detach keys off.
            // The corpse stayed on the module roster forever, inflating staffing and
            // producing output from dead people.
            SeededRandom rng = new SeededRandom(3);
            MarsColony c = new MarsColony(rng);
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            c.AddCrew(new CrewMember("c0", "Doomed", 3));
            c.AssignCrewToModule("c0", "gh1");
            Assert.That(c.ModuleById("gh1").AssignedCrewIds, Contains.Item("c0"));

            // No life support at all: they suffocate.
            for (int i = 0; i < MarsColony.SolsOfAsphyxiationBeforeDeath + 1; i++) c.Tick();

            Assert.That(c.CrewById("c0").Status, Is.EqualTo(CrewStatus.Dead));
            Assert.That(c.ModuleById("gh1").AssignedCrewIds, Does.Not.Contain("c0"),
                "A dead crew member must not still be staffing a module.");
            Assert.That(c.ModuleById("gh1").StaffingFraction, Is.EqualTo(0.0));
        }

        [Test]
        public void RoundTrip_PreservesTheGround()
        {
            SeededRandom rng = new SeededRandom(5);
            MarsColony c = new MarsColony(rng,
                MapGenerator.Generate(new SeededRandom(6), LandingSites.VallesMarineris));
            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.Map.Site.Id, Is.EqualTo("valles"));
            Assert.That(back.Map.Regions.Count, Is.EqualTo(c.Map.Regions.Count));
            Assert.That(c.Map.Sites.Any(s => s.RequiresFlight), Is.True, "Valles is flying country.");
            foreach (MapSite site in c.Map.Sites)
            {
                MapSite again = back.Map.ById(site.Id);
                Assert.That(again.X, Is.EqualTo(site.X));
                Assert.That(again.Y, Is.EqualTo(site.Y));
                Assert.That(again.Terrain, Is.EqualTo(site.Terrain));
                Assert.That(again.RequiresFlight, Is.EqualTo(site.RequiresFlight));
            }
        }

        [Test]
        public void RoundTrip_PreservesTheColony()
        {
            SeededRandom rng;
            MarsColony before = Played(out rng);
            ColonySnapshot snap = ColonySerializer.Capture(before, rng);

            SeededRandom rng2;
            MarsColony after = ColonySerializer.Restore(snap, out rng2);

            Assert.That(after.Sol, Is.EqualTo(before.Sol));
            Assert.That(after.Vehicle.Tier, Is.EqualTo(before.Vehicle.Tier));
            Assert.That(after.Modules.Count, Is.EqualTo(before.Modules.Count));
            Assert.That(after.Outposts.Count, Is.EqualTo(before.Outposts.Count));
            Assert.That(after.Crew.Count, Is.EqualTo(before.Crew.Count));
            Assert.That(after.Map.Sites.Count, Is.EqualTo(before.Map.Sites.Count));
            foreach (ResourceKind kind in ResourcePool.AllKinds)
                Assert.That(after.Resources.AmountOf(kind), Is.EqualTo(before.Resources.AmountOf(kind)).Within(0.001),
                    kind + " did not survive the round trip.");
        }

        [Test]
        public void CrewCarryTheirHistory_NotJustTheirNames()
        {
            // Dose IS the character. A save that loses it loses the person.
            SeededRandom rng;
            MarsColony before = Played(out rng, sols: 120);
            CrewMember outsideBefore = before.CrewById("c4");

            SeededRandom rng2;
            MarsColony after = ColonySerializer.Restore(ColonySerializer.Capture(before, rng), out rng2);
            CrewMember outsideAfter = after.CrewById("c4");

            Assert.That(outsideAfter.CumulativeDoseMSv, Is.EqualTo(outsideBefore.CumulativeDoseMSv).Within(0.001));
            Assert.That(outsideAfter.Skill, Is.EqualTo(outsideBefore.Skill));
            Assert.That(outsideAfter.Status, Is.EqualTo(outsideBefore.Status));
        }

        [Test]
        public void Assignments_AreRestoredOnBothSides()
        {
            SeededRandom rng;
            MarsColony before = Played(out rng);
            SeededRandom rng2;
            MarsColony after = ColonySerializer.Restore(ColonySerializer.Capture(before, rng), out rng2);

            Assert.That(after.CrewById("c0").AssignedModuleId, Is.EqualTo("lab"));
            Assert.That(after.ModuleById("lab").AssignedCrewIds, Contains.Item("c0"));
            Assert.That(after.CrewById("c5").Assignment, Is.EqualTo(AssignmentKind.Maintenance));
            Assert.That(after.LivingCrew.Count(), Is.EqualTo(6), "The fixture must survive its own run.");
            if (after.Outposts.Count > 0)
                Assert.That(after.OutpostById("ice1").AssignedCrewIds, Contains.Item("c4"));
        }

        [Test]
        public void FogOfWar_IsRemembered()
        {
            SeededRandom rng;
            MarsColony before = Played(out rng);
            var knownBefore = before.Map.Known.Select(s => s.Id + ":" + s.State).OrderBy(x => x).ToList();

            SeededRandom rng2;
            MarsColony after = ColonySerializer.Restore(ColonySerializer.Capture(before, rng), out rng2);
            var knownAfter = after.Map.Known.Select(s => s.Id + ":" + s.State).OrderBy(x => x).ToList();

            Assert.That(knownAfter, Is.EqualTo(knownBefore), "Reloading must not re-fog the map.");
        }

        [Test]
        public void LoadingContinuesTheSameTimeline_NotAForkedOne()
        {
            // THE SUBTLE ONE. Restoring the seed but not the PRNG POSITION means the
            // loaded colony suffers different failures from the one you saved — and
            // "my colony died at sol 340" stops being reproducible.
            SeededRandom rng;
            MarsColony saved = Played(out rng);
            ColonySnapshot snap = ColonySerializer.Capture(saved, rng);

            List<string> keptGoing = new List<string>();
            for (int i = 0; i < 60; i++) keptGoing.AddRange(saved.Tick().ModulesFailed);

            SeededRandom rng2;
            MarsColony loaded = ColonySerializer.Restore(snap, out rng2);
            List<string> afterLoad = new List<string>();
            for (int i = 0; i < 60; i++) afterLoad.AddRange(loaded.Tick().ModulesFailed);

            Assert.That(afterLoad, Is.EqualTo(keptGoing),
                "A loaded game must play out exactly as the saved one would have.");
        }

        [Test]
        public void RebalancingTheCatalog_DoesNotInvalidateSaves()
        {
            // Saves reference definitions by type and tier, never by copying their
            // numbers. That is what lets balance keep moving while saves survive.
            SeededRandom rng;
            ColonySnapshot snap = ColonySerializer.Capture(Played(out rng), rng);

            foreach (ColonySnapshot.ModuleEntry m in snap.Modules)
            {
                Assert.That(ModuleCatalog.Find((ModuleType)m.Type, m.Tier), Is.Not.Null);
                Assert.That(m.GetType().GetFields().Any(f => f.Name.Contains("Production")), Is.False,
                    "A save must not embed balance values.");
            }
        }

        [Test]
        public void AnUnknownSchema_IsRejectedRatherThanMisread()
        {
            ColonySnapshot snap = new ColonySnapshot { SchemaVersion = 99 };
            SeededRandom rng;
            Assert.Throws<System.NotSupportedException>(() => ColonySerializer.Restore(snap, out rng));
        }
    
        [Test]
        public void TheLoopReclaimsWhatPassesThroughIt()
        {
            // Not macabre — the colony is closed-loop, and a closed loop that made an
            // exception would not be closed. Stated plainly, the way the people living
            // here would record it.
            SeededRandom rng = new SeededRandom(3);
            MarsColony c = new MarsColony(rng);
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddCrew(new CrewMember("c0", "Bren Haddad", 3));

            // Capture the tick the death actually lands on — later ticks report
            // nothing, because by then there is nobody left to lose.
            TickReport died = null;
            for (int i = 0; i < 12 && died == null; i++)
            {
                TickReport r = c.Tick();
                if (r.Deaths.Count > 0) died = r;
            }

            Assert.That(died, Is.Not.Null);
            Assert.That(died.Reclaimed, Is.Not.Empty);
            Assert.That(died.Reclaimed[0], Does.Contain("Bren Haddad"));
            Assert.That(died.Reclaimed[0], Does.Contain("litres"));
        }

        [Test]
        public void LoadingAGameDoesNotSwitchTheAutopilotOff()
        {
            // THE WORST KIND OF SAVE BUG: nothing errors, nothing looks wrong, and the
            // colony quietly stops managing itself. Restore replays assignments through the
            // player-facing methods, which mark a crew member Manual so the autopilot cannot
            // undo a deliberate posting. On a load that rewrote EVERY colonist to Manual,
            // permanently — they stood idle for the rest of the game.
            MarsColony c = Played(out SeededRandom rng, sols: 5);
            // The fixture posts several crew by hand, which legitimately marks them Manual.
            // Reset first so this test measures the LOAD, not the fixture.
            foreach (CrewMember m in c.LivingCrew) m.SetStandingOrder(StandingOrder.Operations);
            c.CrewById("c0").SetStandingOrder(StandingOrder.OutpostDuty);
            c.CrewById("c1").SetStandingOrder(StandingOrder.Fabrication);
            c.CrewById("c2").SetStandingOrder(StandingOrder.Maintenance);
            c.AssignCrewToModule("c3", "gh1");            // a genuine player posting
            c.Tick();

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.CrewById("c0").StandingOrder, Is.EqualTo(StandingOrder.OutpostDuty));
            Assert.That(back.CrewById("c1").StandingOrder, Is.EqualTo(StandingOrder.Fabrication));
            Assert.That(back.CrewById("c2").StandingOrder, Is.EqualTo(StandingOrder.Maintenance));
            Assert.That(back.CrewById("c3").StandingOrder, Is.EqualTo(StandingOrder.Manual),
                "A real player posting must still survive as Manual.");

            foreach (CrewMember m in back.LivingCrew)
                if (m.Id != "c3")
                    Assert.That(m.StandingOrder, Is.Not.EqualTo(StandingOrder.Manual),
                        m.Name + " came back Manual — the autopilot is off for them");
        }

        [Test]
        public void ASaveMidDeploymentRemembersWhatTheCrewWereDoing()
        {
            // Deploying flips crew to Manual and stores what they were on. If that stored
            // order does not survive a save, recovering the deployment hands them back to
            // an order they never had.
            MarsColony c = Played(out SeededRandom rng, sols: 5);
            // A vehicle bay FIRST: it is what grants fuel capacity, and Resources.Add
            // clamps to capacity, so adding fuel without one silently stores nothing and
            // the deployment is refused for a reason that looks nothing like the cause.
            c.AddModule(new ModuleInstance("bay", ModuleCatalog.VehicleBayT1));
            c.Resources.Add(ResourceKind.Fuel, 200);
            Assert.That(c.Resources.AmountOf(ResourceKind.Fuel), Is.GreaterThan(0));
            c.Map.Sweep(c.Vehicle.MaxRange, 12);

            CrewMember traveller = c.LivingCrew.First(m => m.CanEva && m.IsAvailable
                && m.Assignment != AssignmentKind.Outpost);
            traveller.SetStandingOrder(StandingOrder.Fabrication);
            MapSite target = c.Map.Candidates
                .First(s => !s.RequiresFlight && s.Ring <= c.EffectiveReach);
            Assert.That(c.LaunchDeployment(target.Id, new List<string> { traveller.Id }), Is.Not.Null);

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.CrewById(traveller.Id).OrderBeforeDeployment,
                Is.EqualTo(StandingOrder.Fabrication));
        }

        [Test]
        public void AnInProgressBuildSurvivesASave()
        {
            // Queueing a build spends the materials IMMEDIATELY. Losing the queue on save
            // therefore destroyed the project and everything it cost, with no error — on a
            // phone, simply backgrounding the app was enough. Found by playing, not reading.
            MarsColony c = StaffedForBuilding(out SeededRandom rng);
            ConstructionProject queued = c.QueueBuild(ModuleCatalog.StorageDepotT1, "depot9");
            Assert.That(queued, Is.Not.Null, "precondition: the build was accepted");
            c.Tick();
            double workDone = c.UnderConstruction[0].WorkDone;
            Assert.That(workDone, Is.GreaterThan(0.0));

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.UnderConstruction.Count, Is.EqualTo(1));
            Assert.That(back.UnderConstruction[0].Id, Is.EqualTo("depot9"));
            Assert.That(back.UnderConstruction[0].WorkDone, Is.EqualTo(workDone).Within(1e-9),
                "Progress is kept — reloading must not restart the build.");
        }

        [Test]
        public void ARestoredBuildStillFinishesIntoARealModule()
        {
            // Persisting the queue is worth nothing if the definition behind it is lost:
            // the project would tick to 100% and then complete into nothing.
            MarsColony c = StaffedForBuilding(out SeededRandom rng);
            Assert.That(c.QueueBuild(ModuleCatalog.StorageDepotT1, "depot9"), Is.Not.Null);

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);
            for (int i = 0; i < 40 && back.UnderConstruction.Count > 0; i++) back.Tick();

            Assert.That(back.ModuleById("depot9"), Is.Not.Null,
                "The restored project completed into an actual module.");
            Assert.That(back.ModuleById("depot9").Definition.Type,
                Is.EqualTo(ModuleType.StorageDepot));
        }

        [Test]
        public void ARestoredBuildIsNotChargedForTwice()
        {
            // Restoring must bypass QueueBuild's cost check, or every load would re-spend
            // the materials the project was already paid for.
            MarsColony c = StaffedForBuilding(out SeededRandom rng);
            Assert.That(c.QueueBuild(ModuleCatalog.StorageDepotT1, "depot9"), Is.Not.Null);
            double materials = c.Resources.AmountOf(ResourceKind.Materials);

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.Resources.AmountOf(ResourceKind.Materials),
                Is.EqualTo(materials).Within(1e-9));
        }

        /// <summary>
        /// <see cref="Played"/> posts every crew member by hand, which marks them all
        /// Manual — so the autopilot never staffs the workshop, FabricationRate stays zero
        /// and QueueBuild refuses everything. You cannot queue a job in a workshop nobody
        /// is standing in.
        /// </summary>
        private static MarsColony StaffedForBuilding(out SeededRandom rng)
        {
            MarsColony c = Played(out rng, sols: 5);
            c.CrewById("c0").SetStandingOrder(StandingOrder.Fabrication);
            c.CrewById("c1").SetStandingOrder(StandingOrder.Fabrication);
            c.Tick();
            return c;
        }

        [Test]
        public void ContactWithEarthSurvivesASave()
        {
            // Losing the phase meant the colony forgot it had ever raised a dish. Being
            // Blackout again permanently re-blocks supply drops and crew requests, so a
            // save quietly ended the game's whole mid-section.
            // Set the phase directly rather than replaying the whole prologue — contact
            // needs every blackout objective met, and this test is about the FIELD
            // surviving a round trip, not about how it comes to be set.
            MarsColony c = Played(out SeededRandom rng, sols: 5);
            c.RestoreColonyState(MissionPhase.Established, c.Dust,
                c.ConsecutiveLifeSupportShortfalls, c.ConsecutiveFoodShortfalls,
                c.ArrivalsSoFar, c.DropsSoFar);
            Assert.That(c.Phase, Is.Not.EqualTo(MissionPhase.Blackout), "precondition");

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.Phase, Is.EqualTo(c.Phase));
            Assert.That(back.IsCutOff, Is.False);
        }

        [Test]
        public void ReloadingDoesNotCleanTheSolarPanels()
        {
            // Dust defaulted to zero on load, so every reload was a free full clean. On a
            // phone, which backgrounds constantly, that removes the dust mechanic entirely.
            MarsColony c = Played(out SeededRandom rng, sols: 5);
            c.Weather.ForceStorm(intensity: 1.0, durationSols: 30, warningSols: 0);
            for (int i = 0; i < 30; i++) c.Tick();
            Assert.That(c.Dust, Is.GreaterThan(0.05), "precondition: the panels are dirty");

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.Dust, Is.EqualTo(c.Dust).Within(1e-9));
        }

        [Test]
        public void ReloadingDoesNotResetTheDeathClock()
        {
            // The shortfall counters ARE the death clock. Defaulting them on load let a
            // player one sol from starvation reload and be safe again.
            MarsColony c = Played(out SeededRandom rng, sols: 5);
            c.Resources.Consume(ResourceKind.Food, c.Resources.AmountOf(ResourceKind.Food));
            foreach (var m in c.Modules) m.Fail();
            for (int i = 0; i < 2; i++) { c.Resources.Consume(ResourceKind.LifeSupport, c.Resources.AmountOf(ResourceKind.LifeSupport)); c.Tick(); }
            Assert.That(c.ConsecutiveFoodShortfalls + c.ConsecutiveLifeSupportShortfalls,
                Is.GreaterThan(0), "precondition: the clock is running");

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.ConsecutiveFoodShortfalls, Is.EqualTo(c.ConsecutiveFoodShortfalls));
            Assert.That(back.ConsecutiveLifeSupportShortfalls,
                Is.EqualTo(c.ConsecutiveLifeSupportShortfalls));
        }

        [Test]
        public void AStormInProgressSurvivesASave()
        {
            // Otherwise reloading dodges every storm in the game.
            MarsColony c = Played(out SeededRandom rng, sols: 5);
            c.Weather.ForceStorm(intensity: 0.8, durationSols: 12, warningSols: 0);
            c.Tick();
            Assert.That(c.Weather.IsStorming, Is.True, "precondition");

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.Weather.IsStorming, Is.True);
            Assert.That(back.Weather.StormSolsRemaining, Is.EqualTo(c.Weather.StormSolsRemaining));
            Assert.That(back.Weather.StormIntensity, Is.EqualTo(c.Weather.StormIntensity).Within(1e-9));
        }

        [Test]
        public void PlayerSettingsSurviveASave()
        {
            MarsColony c = Played(out SeededRandom rng, sols: 5);
            c.Posture = RiskPosture.Press;
            c.AutopilotEnabled = false;

            MarsColony back = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);

            Assert.That(back.Posture, Is.EqualTo(RiskPosture.Press));
            Assert.That(back.AutopilotEnabled, Is.False);
        }
    }
}
