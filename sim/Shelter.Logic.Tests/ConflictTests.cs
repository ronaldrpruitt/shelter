using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Deployments;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class ConflictTests
    {
        private static MarsColony Colony(int seed = 5, int crew = 8)
        {
            SeededRandom rng = new SeededRandom(seed);
            MarsColony c = new MarsColony(rng, MapGenerator.Generate(new SeededRandom(seed + 1), LandingSites.UtopiaPlanitia));
            foreach ((string id, ModuleDefinition d) in new[] { ("hab1", ModuleCatalog.HabitatT1), ("ls1", ModuleCatalog.LifeSupportT1), ("gh1", ModuleCatalog.GreenhouseT1),
                ("gh2", ModuleCatalog.GreenhouseT1), ("shop", ModuleCatalog.WorkshopT1), ("fuel", ModuleCatalog.FuelPlantT1), ("gen1", ModuleCatalog.GeneratorT1), ("gen2", ModuleCatalog.GeneratorT1), ("gen3", ModuleCatalog.GeneratorT1) })
                c.AddModule(new ModuleInstance(id, d));
            for (int i = 0; i < crew; i++) c.AddCrew(new CrewMember("c" + i, "P" + i, 3));
            c.Resources.Add(ResourceKind.Food, 600); c.Resources.Add(ResourceKind.Materials, 220);
            c.Resources.Add(ResourceKind.LifeSupport, 2000); c.Resources.Add(ResourceKind.Fuel, 140);
            return c;
        }
        private static readonly string[] One = { "c0" }, Two = { "c0", "c1" }, Three = { "c0", "c1", "c2" };
        private static MarsColony Guard(MarsColony c, params string[] ids) { foreach (string id in ids) Assert.That(c.GiveOrder(id, StandingOrder.Guard), Is.Null); return c; }

        [Test] public void NoRivals_UntilConflictStarts()
        {
            MarsColony c = Colony(); for (int i = 0; i < 100; i++) c.Tick();
            Assert.That(c.Rivals, Is.Empty); Assert.That(c.PendingRaid, Is.Null);
        }

        [Test] public void RaidsArrive_WithWarning_AndAreFoughtEvenIfIgnored()
        {
            MarsColony c = Colony(); c.StartConflict(new SeededRandom(1)); c.MeetEverybody(); int warned = 0, raids = 0, fought = 0;
            for (int i = 0; i < 200; i++)
            {
                bool pending = c.PendingRaid != null; TickReport r = c.Tick();
                warned += r.News.Count(n => n.Text.Contains("are coming")); if (c.PendingRaid != null) raids++;
                if (pending) { fought++; Assert.That(r.News.Any(n => n.Text.Contains("raid") || n.Text.Contains("broke")), Is.True); }
            }
            Assert.That(raids, Is.GreaterThanOrEqualTo(1)); Assert.That(warned, Is.GreaterThanOrEqualTo(raids)); Assert.That(fought, Is.GreaterThan(0));
        }

        [Test] public void TrainedDefenders_DoBetterThanNone()
        {
            int Broken(int level)
            {
                int n = 0;
                for (int s = 0; s < 40; s++)
                {
                    MarsColony c = Colony(s); c.StartConflict(new SeededRandom(s)); c.MeetEverybody();
                    for (int i = 0; i < 3 && level > 0; i++) { Guard(c, "c" + i); c.CrewById("c" + i).Learn(Field.Combat, Experience.NeededFor(level)); }
                    c.PendingRaid = new Raid { RivalId = "vostok", Count = 3 };
                    TickReport r = new TickReport(); int k = 0;
                    Skirmish f = c.BeginRaid(c.Modules.Select(m => new Structure { Id = m.Id, X = k++ * 6 - 24, Z = 0, Radius = 2.5 }).ToList());
                    f.RunToEnd(); c.ResolveRaid(f, r); n += f.Structures.Count(q => q.Wrecked);
                }
                return n;
            }
            int none = Broken(0), some = Broken(1), good = Broken(4);
            Assert.That(some, Is.LessThan(none)); Assert.That(good, Is.LessThanOrEqualTo(some)); Assert.That(none, Is.GreaterThan(20));
        }

        [Test] public void ABuildingBetweenThem_StopsTheShot()
        {
            Skirmish s = new Skirmish(new SeededRandom(1), new[] { Skirmish.Defender("a", 5, 0, 0), Skirmish.Raider("r", 0, 8, 0) },
                new[] { new Structure { Id = "wall", X = 4, Z = 0, Radius = 2 } });
            for (int i = 0; i < 40; i++) s.Step(.25);
            Assert.That(s.Fighters.All(f => f.Hp == f.MaxHp), Is.True);
        }

        [Test] public void QuietWork_GetsBetterWithPractice_AndIsTracedLess()
        {
            MarsColony c = Guard(Colony(), Two); c.StartConflict(new SeededRandom(1)); c.MeetEverybody(); MissionForecast a = c.Forecast("vostok", MissionKind.Sabotage, One);
            Assert.That(c.Forecast("vostok", MissionKind.Sabotage, Two).Refusal, Is.Not.Null, "quiet work is for one");
            c.CrewById("c0").Learn(Field.Spying, 60); MissionForecast b = c.Forecast("vostok", MissionKind.Sabotage, One);
            Assert.That(b.Odds, Is.GreaterThan(a.Odds + .2)); Assert.That(b.Traced, Is.LessThan(a.Traced));
        }

        [Test] public void SixInSecurity_IsAllThereIs()
        {
            MarsColony c = Colony(crew: 10); Guard(c, "c0", "c1", "c2", "c3", "c4", "c5"); Assert.That(c.GiveOrder("c6", StandingOrder.Guard), Does.Contain("6 in security")); Assert.That(c.GiveOrder("c5", StandingOrder.Guard), Is.Null, "already in it");
            c.StartConflict(new SeededRandom(1)); c.MeetEverybody();
            for (int i = 0; i < 400; i++) { c.Tick(); Assert.That(c.Rivals.All(r => r.Strength <= 6)); Assert.That(c.PendingRaid == null || c.PendingRaid.Count <= 6); if (!c.LivingCrew.Any()) break; }
        }

        [Test] public void BreakingIn_IsDangerousForABeginner_AndScoutingFirstHelps()
        {
            MarsColony colony = Guard(Colony(), One);
            colony.StartConflict(new SeededRandom(1));
            colony.MeetEverybody();
            Rival target = colony.RivalById("vostok");
            MissionForecast beginner = colony.Forecast(target.Id, MissionKind.Sabotage, One);
            Assert.That(beginner.Odds, Is.LessThan(.3));
            Assert.That(beginner.Caught, Is.GreaterThan(.4));

            target.Intel = Rival.FullIntel;
            target.KnownUntilSol = colony.Sol + 10;
            MissionForecast informed = colony.Forecast(target.Id, MissionKind.Sabotage, One);
            Assert.That(informed.Odds, Is.GreaterThan(beginner.Odds + .1));

            colony.CrewById("c0").Learn(Field.Spying, Experience.NeededFor(4));
            MissionForecast expert = colony.Forecast(target.Id, MissionKind.Sabotage, One);
            Assert.That(expert.Odds, Is.GreaterThan(.7));
            Assert.That(expert.Caught, Is.LessThan(.15));
        }

        [Test] public void AnOldSave_WithTooManyGuardsSpiesAndSoldiersAbroad_ComesOutRight()
        {
            SeededRandom rng = new SeededRandom(5); MarsColony c = Colony(crew: 14); c.StartConflict(new SeededRandom(1)); c.MeetEverybody();
            for (int i = 0; i < 9; i++) { c.CrewById("c" + i).SetStandingOrder(StandingOrder.Guard); c.CrewById("c" + i).Learn(Field.Combat, i * 10); }
            for (int i = 9; i < 12; i++) { c.CrewById("c" + i).Learn(Field.Spying, i * 10); }
            ColonySnapshot s = ColonySerializer.Capture(c, rng); s.Rivals[0].Strength = 14;
            const int oldSpyOrder = 5; foreach (ColonySnapshot.CrewEntry e in s.Crew.Where(q => q.Id == "c9" || q.Id == "c10" || q.Id == "c11")) e.StandingOrder = oldSpyOrder;
            foreach (ColonySnapshot.CrewEntry e in s.Crew.Where(q => q.Id == "c12" || q.Id == "c13")) { e.Assignment = (int)AssignmentKind.Mission; e.StandingOrder = (int)StandingOrder.Manual; }
            s.Missions.Add(new ColonySnapshot.MissionEntry { RivalId = "aurora", Kind = (int)MissionKind.Station, ReturnSol = int.MaxValue, CrewIds = new List<string> { "c12" } });
            s.Night = new ColonySnapshot.MissionEntry { RivalId = "vostok", Kind = (int)MissionKind.Night, ReturnSol = s.Sol, CrewIds = new List<string> { "c13" } };
            MarsColony d = ColonySerializer.Restore(s, out _); Assert.That(d.Rivals.All(r => r.Strength <= 6)); d.Tick(); d.Tick();
            Assert.That(d.Missions, Is.Empty); Assert.That(d.LivingCrew.Any(m => m.Assignment == AssignmentKind.Mission), Is.False, "everybody is home");
            Assert.That(d.Guards.Count(), Is.LessThanOrEqualTo(6)); Assert.That(d.CrewById("c11").StandingOrder, Is.EqualTo(StandingOrder.Guard), "the best stay, whatever they are best at"); Assert.That(d.CrewById("c0").StandingOrder, Is.EqualTo(StandingOrder.Operations));
        }

        [Test] public void SpiesLeaveAloneWhatPeopleNeedToLive()
        {
            int hit = 0; for (int seed = 1; seed <= 40; seed++)
            {
                MarsColony c = Colony(seed); c.StartConflict(new SeededRandom(seed)); c.MeetEverybody(); c.NextSaboteurSol = 2; c.Tick(); TickReport r = c.Tick();
                foreach (var n in r.News.Where(q => q.Kind == "raid")) { hit++; Assert.That(n.Text, Does.Not.Contain("Greenhouse").And.Not.Contain("Generator").And.Not.Contain("Life Support").And.Not.Contain("Habitat").And.Not.Contain("Solar")); }
            }
            Assert.That(hit, Is.GreaterThan(5));
            foreach (ModuleType t in new[] { ModuleType.LifeSupport, ModuleType.Greenhouse, ModuleType.Generator, ModuleType.Reactor, ModuleType.HeatWell, ModuleType.Habitat }) Assert.That(MarsColony.KeepsPeopleAlive(t));
        }

        [Test] public void AMission_TakesPeopleAway_ThenBringsThemBackWiser()
        {
            MarsColony c = Colony(); c.StartConflict(new SeededRandom(1)); c.MeetEverybody(); c.Tick();
            Assert.That(c.SendMission("vostok", MissionKind.Scout, One), Does.Contain("only security")); Guard(c, One);
            Assert.That(c.SendMission("vostok", MissionKind.Scout, One), Is.Null);
            Assert.That(c.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Mission));
            c.Tick(); Assert.That(c.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Mission), "the autopilot must not reel them in");
            for (int i = 0; i < 6; i++) c.Tick();
            Assert.That(c.Missions, Is.Empty); Assert.That(c.CrewById("c0").ExperienceIn(Field.Spying), Is.GreaterThan(0));
            Assert.That(c.CrewById("c0").StandingOrder == StandingOrder.Guard || c.CrewById("c0").Assignment == AssignmentKind.Captive, Is.True);
        }

        [Test] public void ACaptive_DoesNothing_UntilRansomed()
        {
            MarsColony c = Colony(); c.StartConflict(new SeededRandom(1)); c.MeetEverybody(); c.Tick(); CrewMember p = c.CrewById("c0");
            foreach (ModuleInstance m in c.Modules) m.UnassignCrew("c0");
            p.SetStandingOrder(StandingOrder.Manual); p.AssignTo(AssignmentKind.Captive); c.Tick();
            Assert.That(p.IsAvailable, Is.False); Assert.That(c.Ransom(), Is.Null); c.Tick(); Assert.That(p.IsAvailable, Is.True);
        }

        [Test] public void BeatingARival_EndsItsRaids()
        {
            MarsColony c = Colony(); c.StartConflict(new SeededRandom(1)); c.MeetEverybody();
            foreach (Rival r in c.Rivals) r.Strength = 0;
            for (int i = 0; i < 150; i++) { c.Tick(); Assert.That(c.PendingRaid, Is.Null); }
        }

        [Test] public void SaveAndLoad_KeepsRivalsMissionsRaidsAndExperience()
        {
            SeededRandom rng = new SeededRandom(5); MarsColony c = Colony(); c.StartConflict(new SeededRandom(1)); c.MeetEverybody(); c.Tick();
            Guard(c, One); Assert.That(c.SendMission("tianlong", MissionKind.Steal, One), Is.Null); c.CrewById("c3").Learn(Field.Farming, 33); c.PendingRaid = new Raid { RivalId = "vostok", Count = 4, Quality = 1 };
            MarsColony d = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _);
            Assert.That(d.Rivals.Count, Is.EqualTo(3)); Assert.That(d.Rivals[1].NextRaidSol, Is.EqualTo(c.Rivals[1].NextRaidSol));
            Assert.That(d.Missions[0].CrewIds, Is.EqualTo(One)); Assert.That(d.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Mission));
            Assert.That(d.PendingRaid.Count, Is.EqualTo(4)); Assert.That(d.CrewById("c3").LevelIn(Field.Farming), Is.EqualTo(2));
        }

        [Test] public void PeopleLearnTheirJob_AndWorkBetterForIt()
        {
            MarsColony c = Colony(); for (int i = 0; i < 40; i++) c.Tick();
            ModuleInstance g = c.ModuleById("gh1");
            Assert.That(c.LivingCrew.Any(p => p.LevelIn(Field.Farming) > 0), Is.True); Assert.That(c.WorkBonus(g), Is.GreaterThan(1.0));
        }

        [Test] public void ATrip_RunsItself_AndSurvivesASave()
        {
            SeededRandom rng = new SeededRandom(5); MarsColony c = Colony(); c.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Rover); c.Tick();
            MapSite s = c.Map.Sites.First(q => q.Ring == 1 && !q.RequiresFlight && q.IsAvailable); s.Detect();
            Assert.That(c.SendExpedition(s.Id, Two), Is.True); Assert.That(c.SendExpedition(s.Id, Three), Is.False);
            c.Tick(); Assert.That(c.Expeditions[0].Phase, Is.EqualTo(ExpeditionPhase.Homebound), "nobody has to be asked"); Assert.That(c.CrewById("c0").Assignment, Is.EqualTo(AssignmentKind.Deployment));
            double haul = c.Expeditions[0].Haul.Values.Sum(); c = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _); Assert.That(c.Expeditions[0].Haul.Values.Sum(), Is.EqualTo(haul));
            TickReport r = c.Tick(); Assert.That(r.TripsHome, Is.Not.Empty); Assert.That(c.Expeditions, Is.Empty); Assert.That(c.CrewById("c0").Assignment, Is.Not.EqualTo(AssignmentKind.Deployment));
        }

        [Test] public void Barricades_SaveLives_AndTowersReachFurther()
        {
            double Left(bool cover)
            {
                double hp = 0;
                for (int seed = 1; seed <= 60; seed++)
                {
                    Skirmish s = new Skirmish(new SeededRandom(seed), new[] { Skirmish.Defender("a", 1, 0, 0), Skirmish.Raider("r0", 1, 8, 0), Skirmish.Raider("r1", 1, 8, 2) },
                        new[] { new Structure { Id = "b", X = cover ? 1.5 : 30, Radius = 1, Cover = cover } });
                    for (int i = 0; i < 40; i++) s.Step(.2);
                    hp += s.Fighters[0].Hp;
                }
                return hp / 60;
            }
            Assert.That(Left(true), Is.GreaterThan(Left(false) + 8));
            bool Fires(bool tower)
            {
                Skirmish s = new Skirmish(new SeededRandom(1), new[] { Skirmish.Defender("a", 1, 0, 0), Skirmish.Raider("r0", 1, 13, 0) }, new[] { new Structure { Id = "t", X = 1, Radius = 1, Tower = tower } });
                s.Step(.2); return s.Fighters[0].ShotAt != null;
            }
            Assert.That(Fires(true), Is.True); Assert.That(Fires(false), Is.False);
        }

        [Test] public void AGuardedOutpost_IsRobbedAndTakenLess_AndTheGuardIsNotAtHome()
        {
            int Lost(bool guarded)
            {
                int n = 0; for (int seed = 1; seed <= 40; seed++)
                {
                    MarsColony c = Colony(seed); c.StartConflict(new SeededRandom(seed)); c.MeetEverybody(); c.AddOutpost(new OutpostInstance("mine", OutpostCatalog.IceMine)); Guard(c, "c0", "c1"); c.Tick(); int home = c.Defenders().Count();
                    if (guarded) { Assert.That(c.GuardOutpost("mine"), Is.Null); Assert.That(c.GuardOutpost("mine"), Is.Null); Assert.That(c.GuardOutpost("mine"), Does.Contain("plenty")); c = ColonySerializer.Restore(ColonySerializer.Capture(c, new SeededRandom(seed)), out _); c.Tick(); Assert.That(c.Defenders().Count(), Is.EqualTo(home - 2)); Assert.That(c.GuardsOnDuty, Is.Zero); }
                    c.NextAmbushSol = c.Sol + 1; c.Tick(); if (c.OutpostById("mine").Silent) n++;
                }
                return n;
            }
            int alone = Lost(false), watched = Lost(true); Assert.That(alone, Is.GreaterThan(35)); Assert.That(watched, Is.LessThan(alone - 12));
            MarsColony d = Colony(); d.AddOutpost(new OutpostInstance("mine", OutpostCatalog.IceMine)); Assert.That(d.GuardOutpost("mine"), Does.Contain("no guards")); Guard(d, "c0"); d.Tick(); d.GuardOutpost("mine"); Assert.That(d.LeaveOutpost("mine"), Is.Null); d.Tick(); Assert.That(d.GuardsOnDuty, Is.EqualTo(1));
        }

        private static MarsColony WithTwoMines()
        {
            MarsColony colony = Colony();
            colony.AddOutpost(new OutpostInstance("mine", OutpostCatalog.IceMine));
            colony.AddOutpost(new OutpostInstance("other", OutpostCatalog.OreMine));
            return colony;
        }

        [Test] public void SendGuard_SendsThatGuard_AndMovesThemStraightAcross()
        {
            MarsColony colony = Guard(WithTwoMines(), "c0", "c1", "c2");
            Assert.That(colony.SendGuard("c3", "mine"), Is.EqualTo("only guards do that"));
            Assert.That(colony.SendGuard("c1", "nowhere"), Is.EqualTo("nothing stands there"));

            Assert.That(colony.SendGuard("c1", "mine"), Is.Null);
            Assert.That(colony.GuardsAt(colony.OutpostById("mine")).Select(c => c.Id), Is.EqualTo(new[] { "c1" }));
            Assert.That(colony.SendGuard("c1", "mine"), Is.EqualTo("they are already there"));

            Assert.That(colony.SendGuard("c2", "mine"), Is.Null);
            Assert.That(colony.SendGuard("c0", "mine"), Is.EqualTo("two guards is plenty there"));
            Assert.That(colony.SendGuard("c1", "other"), Is.Null, "straight from one to the other");
            Assert.That(colony.SendGuard("c0", "mine"), Is.Null, "which left room for one");

            colony.CrewById("c2").Injure(5);
            Assert.That(colony.SendGuard("c2", "other"), Is.EqualTo("they are hurt"));
        }

        [Test] public void CallGuardHome_BringsThemBack_StillAGuard()
        {
            MarsColony colony = Guard(WithTwoMines(), "c0");
            Assert.That(colony.CallGuardHome("c0"), Is.EqualTo("they are not guarding an outpost"));
            Assert.That(colony.SendGuard("c0", "mine"), Is.Null);
            Assert.That(colony.Defenders(), Is.Empty);

            Assert.That(colony.CallGuardHome("c0"), Is.Null);
            colony.Tick();
            Assert.That(colony.Defenders().Select(c => c.Id), Is.EqualTo(new[] { "c0" }));
            Assert.That(MarsColony.RoleOf(colony.CrewById("c0")), Is.EqualTo(StandingOrder.Guard));
        }

        [Test] public void RobbingAMine_IsEasier_AndPaysLess()
        {
            MarsColony c = Guard(Colony(), One); c.StartConflict(new SeededRandom(1)); c.MeetEverybody(); Assert.That(c.Forecast("vostok", MissionKind.Rob, One).Odds, Is.GreaterThan(c.Forecast("vostok", MissionKind.Steal, One).Odds + .1));
        }

        [Test] public void Guards_NeedNoPost()
        {
            MarsColony c = Colony(); c.AddModule(new ModuleInstance("wall", ModuleCatalog.BarricadeT1)); c.AddModule(new ModuleInstance("bar", ModuleCatalog.BarracksT1)); c.Tick(); double none = c.CatchOdds; Guard(c, Three); c.Tick();
            Assert.That(c.Modules.Where(m => m.Id == "wall" || m.Id == "bar").SelectMany(m => m.AssignedCrewIds), Is.Empty); Assert.That(c.GuardsOnDuty, Is.EqualTo(3)); Assert.That(c.CatchOdds, Is.GreaterThan(none + .4));
        }

        [Test] public void Saboteurs_BreakThings_OrAreCaught_AndPrisonersAreWorthSomething()
        {
            int caught = 0, broke = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                MarsColony c = Colony(seed); c.StartConflict(new SeededRandom(seed)); c.MeetEverybody(); c.NextSaboteurSol = 2; foreach (string id in Two) c.CrewById(id).SetStandingOrder(StandingOrder.Guard);
                c.Tick(); TickReport r = c.Tick(); if (c.PrisonerOf == null) { if (r.News.Any(n => n.Kind == "raid")) broke++; continue; }
                caught++; Rival v = c.RivalById(c.PrisonerOf); Assert.That(ColonySerializer.Restore(ColonySerializer.Capture(c, new SeededRandom(1)), out _).PrisonerOf, Is.EqualTo(v.Id));
                Assert.That(c.DecidePrisoner(PrisonerFate.Interrogate), Does.Contain(v.Name)); Assert.That(v.KnownUntilSol, Is.GreaterThan(c.Sol)); Assert.That(c.PrisonerTalked, Is.True); Assert.That(c.DecidePrisoner(PrisonerFate.Trade), Is.Not.Null); Assert.That(c.PrisonerOf, Is.Null); Assert.That(c.DecidePrisoner(PrisonerFate.Trade), Is.Null);
            }
            Assert.That(caught, Is.GreaterThan(5)); Assert.That(broke, Is.GreaterThan(5));
        }

        [Test] public void ADrone_SaysWhatIsThere_WithoutUsingItUp()
        {
            SeededRandom rng = new SeededRandom(5); MarsColony c = Colony(); c.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Rover); c.Tick(); MapSite s = c.Map.Sites.First(q => q.Ring == 1 && !q.RequiresFlight && q.IsAvailable); s.Detect();
            Assert.That(c.SendDrone(s.Id), Does.Contain("drone pad")); c.AddModule(new ModuleInstance("pad", ModuleCatalog.DronePadT1)); c.Resources.Add(ResourceKind.Power, 50);
            Assert.That(c.SendDrone(s.Id), Is.Null); Assert.That(c.DronesReady, Is.EqualTo(0)); c = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _); c.Tick(); Assert.That(c.Tick().DroneFound?.Id, Is.EqualTo(s.Id));
            s = c.Map.ById(s.Id); Assert.That(s.Charted, Is.True); Assert.That(s.State, Is.EqualTo(MapSiteState.Detected)); Assert.That(c.SendDrone(s.Id), Is.Not.Null);
        }

        [Test] public void ATrade_NeverSellsTheWaterPeopleNeedToLive()
        {
            MarsColony colony = Colony();
            colony.StartConflict(new SeededRandom(1)); colony.MeetEverybody();
            Rival aurora = colony.RivalById("aurora"); aurora.Trading = true;
            double spare = colony.Resources.AmountOf(ResourceKind.LifeSupport) - 100.0;
            colony.Resources.Consume(ResourceKind.LifeSupport, spare);

            Assert.That(colony.Trade(aurora.Id, 0), Does.Contain("your own people need it"));
            Assert.That(colony.Resources.AmountOf(ResourceKind.LifeSupport), Is.EqualTo(100.0).Within(0.001), "nothing left the base");
        }

        [Test] public void TradeBuildsTrust_TrustBuysPeace_AndAnAllyFightsForYou()
        {
            SeededRandom rng = new SeededRandom(5); MarsColony c = Colony(); c.StartConflict(new SeededRandom(1)); c.MeetEverybody(); Rival t = c.RivalById("tianlong"), v = c.RivalById("vostok");
            t.Trading = true; double materials = c.Resources.AmountOf(ResourceKind.Materials);
            Assert.That(c.Trade(t.Id, 1), Is.Null); Assert.That(c.Resources.AmountOf(ResourceKind.Materials), Is.EqualTo(materials - 40)); Assert.That(c.Trade(t.Id, 1), Is.Not.Null, "one convoy at a time");
            t.Trades = MarsColony.TradesForPeace; Assert.That(c.Propose(t.Id), Is.Null); Assert.That(t.Treaty, Is.EqualTo(Treaty.Peace)); t.NextRaidSol = c.Sol + 1;
            for (int i = 0; i < 5; i++) { c.Tick(); Assert.That(c.PendingRaid, Is.Null); }
            t.Relation = 70; Assert.That(c.Propose(t.Id), Does.Contain("keep the peace")); t.TreatyEndSol = c.Sol + MarsColony.PeaceSols - MarsColony.PeaceForAlliance; Assert.That(c.Propose(t.Id), Is.Null); c = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _); Assert.That(c.RivalById("tianlong").Treaty, Is.EqualTo(Treaty.Allied));
            c.PendingRaid = new Raid { RivalId = "vostok", Count = 2 }; Assert.That(c.BeginRaid(new List<Structure>()).Fighters.Count(f => f.Id.StartsWith("ally")), Is.EqualTo(MarsColony.AllyFighters));
            Assert.That(c.MarsIsSettled, Is.False); c.RivalById("vostok").Strength = 0; c.RivalById("aurora").Treaty = Treaty.Allied; Assert.That(c.MarsIsSettled, Is.True);
        }

        [Test] public void ARelay_CanGoOnAnyVisitedPlace_AndExtendsReachFromThere()
        {
            SeededRandom rng = new SeededRandom(5); MarsColony c = Colony(); c.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Rover); c.CrewById("c0").SetStandingOrder(StandingOrder.Fabrication); c.Tick();
            MapSite s = c.Map.Sites.First(q => q.Ring == 2 && !q.IsDeposit && q.Kind != MapSiteKind.SupplyDrop && q.Kind != MapSiteKind.SignalSource && q.Kind != MapSiteKind.PreDeployedCache);
            Assert.That(c.QueueOutpost(s.Id, Shelter.Logic.Outposts.OutpostCatalog.RelayStation, "r"), Is.Null, "nobody has been"); s.Detect(); s.Survey(); int before = c.EffectiveReach;
            Assert.That(c.QueueOutpost(s.Id, Shelter.Logic.Outposts.OutpostCatalog.IceMine, "r"), Is.Null); Assert.That(c.QueueOutpost(s.Id, Shelter.Logic.Outposts.OutpostCatalog.RelayStation, "r"), Is.Not.Null);
            c = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _); for (int i = 0; i < 60 && c.Outposts.Count == 0; i++) c.Tick(); Assert.That(c.EffectiveReach, Is.EqualTo(s.Ring + 2)); Assert.That(c.EffectiveReach, Is.GreaterThan(before));
        }

        [Test] public void HelpingAFriend_IsRemembered_AndSoIsNotHelping()
        {
            int saved = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                MarsColony c = Colony(seed); c.StartConflict(new SeededRandom(seed)); c.MeetEverybody(); Rival t = c.RivalById("tianlong"); t.Treaty = Treaty.Allied; t.Relation = 60; t.DistressUntilSol = 9; Guard(c, Three);
                Assert.That(c.SendMission("tianlong", MissionKind.Relief, Three), Is.Null); for (int i = 0; i < 6; i++) c.Tick();
                bool won = t.DistressUntilSol == 0; Assert.That(t.Relation, Is.GreaterThan(60)); Assert.That(won, Is.EqualTo(t.Relation >= 85), "a failed try is asked for again"); if (won) saved++;
                t.DistressUntilSol = c.Sol + 1; double was = t.Relation; c.Tick(); Assert.That(t.Relation, Is.LessThan(was));
            }
            Assert.That(saved, Is.InRange(8, 19));
        }


        [Test] public void EveryBuilding_CanBeUpgraded_AndTheUpgradeIsBetter()
        {
            foreach (ModuleType t in ModuleCatalog.All.Select(d => d.Type).Distinct())
            {
                List<ModuleDefinition> tiers = ModuleCatalog.All.Where(d => d.Type == t).OrderBy(d => d.Tier).ToList();
                if (MarsColony.NeededFor(tiers[0]) != null) continue;          // breakthroughs start at the top
                Assert.That(tiers.Count, Is.GreaterThan(1), t.ToString());
                for (int i = 1; i < tiers.Count; i++)
                {
                    Assert.That(tiers[i].Tier, Is.EqualTo(i + 1)); Assert.That(tiers[i].BuildCostMaterials, Is.GreaterThan(tiers[i - 1].BuildCostMaterials));
                    Assert.That(tiers[i].CrewCapacity, Is.GreaterThanOrEqualTo(tiers[i - 1].CrewCapacity)); Assert.That(tiers[i].MeanSolsBetweenFailures, Is.GreaterThanOrEqualTo(tiers[i - 1].MeanSolsBetweenFailures));
                }
            }
        }

        [Test] public void WithNoMaterials_PeopleStillPatchThings_Slowly()
        {
            MarsColony c = Colony(); c.Resources.Consume(ResourceKind.Materials, c.Resources.AmountOf(ResourceKind.Materials));
            c.CrewById("c0").SetStandingOrder(StandingOrder.Maintenance); ModuleInstance m = c.Modules.First(); m.Fail(); c.Scrap = 1;
            for (int i = 0; i < MarsColony.SolsToPatchWithScrap + 1; i++) c.Tick(); Assert.That(m.IsOperational, Is.True);
        }

        [Test] public void AMinerWhoComesIndoors_IsOffTheMinesRoster()
        {
            MarsColony c = Colony(); var o = new OutpostInstance("mine", OutpostCatalog.IceMine); c.AddOutpost(o);
            Assert.That(c.AssignCrewToOutpost("c0", o.Id), Is.True);
            c.AssignCrew("c0", AssignmentKind.Maintenance);
            Assert.That(o.AssignedCrewIds, Is.Empty);
        }

        [Test] public void Gear_IsPerPerson_AndTheBestNeedsABarracks()
        {
            SeededRandom rng = new SeededRandom(5); MarsColony c = Colony(); double before = c.Resources.AmountOf(ResourceKind.Materials);
            Assert.That(c.BuyKit("c0"), Is.Null); Assert.That(c.Resources.AmountOf(ResourceKind.Materials), Is.EqualTo(before - MarsColony.KitCost(0))); Assert.That(c.BuyKit("c0"), Does.Contain("barracks"));
            c.AddModule(new ModuleInstance("bar", ModuleCatalog.BarracksT1)); Assert.That(c.BuyKit("c0"), Is.Null);
            CrewMember m = ColonySerializer.Restore(ColonySerializer.Capture(c, rng), out _).CrewById("c0"); Assert.That(m.Weapon, Is.EqualTo(2)); Assert.That(m.Armour, Is.EqualTo(2));
        }

        [Test] public void ABiggerTeam_CarriesMore_AndSucceedsMoreOften()
        {
            MarsColony c = Colony(); c.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Rover); MapSite s = c.Map.Sites.First(q => q.Ring == 1 && !q.RequiresFlight && q.IsAvailable); s.Detect();
            Deployment a = c.LaunchDeployment(s.Id, One); EncounterChoice risky = a.Current.Choices.OrderBy(q => q.SuccessChance).First(); double alone = a.OddsOf(risky, 3);
            a.Abort(); c.RecoverDeployment(a); c.VehicleReadySol = 0;
            c.Resources.Add(ResourceKind.Fuel, 100); Deployment b = c.LaunchDeployment(s.Id, new[] { "c1", "c2" });
            Assert.That(b, Is.Not.Null); Assert.That(b.CarryFactor, Is.EqualTo(1.25)); Assert.That(b.OddsOf(risky, 3), Is.GreaterThan(alone + .05));
            b.Abort(); c.RecoverDeployment(b); Assert.That(c.CrewById("c1").ExperienceIn(Field.Scouting), Is.EqualTo(c.CrewById("c2").ExperienceIn(Field.Scouting)).And.GreaterThan(0));
        }
    }
}
