using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>Walls, robots, masts, escorts, personal gear, prisoners at work, big colonies and test mode.</summary>
    [TestFixture]
    public class DefenceTests
    {
        private SeededRandom _rng;
        private MarsColony Colony(int seed = 5)
        {
            _rng = new SeededRandom(seed);
            MarsColony c = new MarsColony(_rng, MapGenerator.Generate(new SeededRandom(seed + 1), LandingSites.UtopiaPlanitia));
            foreach ((string id, ModuleDefinition d) in new[] { ("hab1", ModuleCatalog.HabitatT1), ("ls1", ModuleCatalog.LifeSupportT1), ("gh1", ModuleCatalog.GreenhouseT1), ("gh2", ModuleCatalog.GreenhouseT1),
                ("shop", ModuleCatalog.WorkshopT1), ("store", ModuleCatalog.StorageDepotT1), ("gen1", ModuleCatalog.GeneratorT2), ("gen2", ModuleCatalog.GeneratorT2), ("fuel", ModuleCatalog.FuelPlantT1) }) c.AddModule(new ModuleInstance(id, d));
            for (int i = 0; i < 8; i++) c.AddCrew(new CrewMember("c" + i, "P" + i, 3));
            Fill(c); c.SetVehicle(VehicleTier.Rover); c.StartConflict(new SeededRandom(seed)); c.MeetEverybody(); Quiet(c);
            return c;
        }
        private static void Quiet(MarsColony c) { c.NextFlareSol = c.NextStrikeSol = c.NextQuakeSol = c.NextAmbushSol = c.NextSaboteurSol = 99999; foreach (Rival r in c.Rivals) r.NextRaidSol = 99999; }
        private static void Fill(MarsColony c) { foreach (ResourceKind k in ResourcePool.AllKinds) c.Resources.Add(k, 9000); }
        private static void Add(MarsColony c, string id, ModuleDefinition d) { c.AddModule(new ModuleInstance(id, d)); Fill(c); }

        [Test] public void AWall_CostsStone_AndThereIsOnlyOne()
        {
            MarsColony c = Colony(); c.CrewById("c0").SetStandingOrder(StandingOrder.Fabrication); c.Tick();
            Assert.That(c.QueueBuild(ModuleCatalog.WallT1, "wall"), Is.Null, "no stone yet"); Add(c, "q", ModuleCatalog.QuarryT1);
            double was = c.Resources.AmountOf(ResourceKind.Stone); Assert.That(c.QueueBuild(ModuleCatalog.WallT1, "wall"), Is.Not.Null);
            Assert.That(c.Resources.AmountOf(ResourceKind.Stone), Is.EqualTo(was - 120)); Fill(c); Assert.That(c.QueueBuild(ModuleCatalog.WallT1, "wall2"), Is.Null);
        }

        private static List<Structure> Ring() { return Enumerable.Range(0, 32).Select(k => new Structure { Id = "wall#" + k, X = Math.Cos(k * Math.PI / 16) * 32, Z = Math.Sin(k * Math.PI / 16) * 32, Radius = 3 }).ToList(); }

        [Test] public void Raiders_MustCutThroughTheWall_BeforeTheyReachAnything()
        {
            double Reached(ModuleDefinition wall)
            {
                MarsColony c = Colony(); if (wall != null) Add(c, "wall", wall); foreach (CrewMember m in c.LivingCrew) m.Injure(5);
                c.PendingRaid = new Raid { RivalId = "vostok", Count = 3 }; List<Structure> g = Ring(); g.Add(new Structure { Id = "shop", X = 0, Z = 8, Radius = 2.5 });
                Skirmish s = c.BeginRaid(g); while (!s.Over && !s.Structures.Any(b => !b.Wall && b.Wear > 0)) { s.AutoMove(.25); s.Step(.25); }
                Assert.That(s.Structures.Any(b => b.Wall && b.Wrecked), Is.EqualTo(wall != null)); return s.Clock;
            }
            double open = Reached(null), stone = Reached(ModuleCatalog.WallT1), fort = Reached(ModuleCatalog.WallT2);
            Assert.That(stone, Is.GreaterThan(open + 3)); Assert.That(fort, Is.GreaterThan(stone + 3));
        }

        [Test] public void AHoleInTheWall_IsNotABrokenBuilding_ButNeedsMending()
        {
            MarsColony c = Colony(); Add(c, "wall", ModuleCatalog.WallT1); c.PendingRaid = new Raid { RivalId = "vostok", Count = 1 }; List<Structure> g = Ring();
            Skirmish s = c.BeginRaid(g); s.Structures.First(q => q.Wall).Wrecked = true; foreach (Fighter f in s.Fighters.Where(f => !f.Friendly)) f.Down = true;
            TickReport r = new TickReport(); s.Step(.1); c.ResolveRaid(s, r); Assert.That(c.ModuleById("wall").IsOperational, Is.False); Assert.That(r.News.Any(n => n.Text.Contains("beat")), Is.True);
        }

        [Test] public void MachinesCatchSaboteurs_WithoutUsingUpPeople()
        {
            MarsColony c = Colony(); double none = c.CatchOdds; c.AddHumanoid("h1"); c.AddHumanoid("h2"); Assert.That(c.HumanoidsOnWatch, Is.EqualTo(2)); double bots = c.CatchOdds; Assert.That(bots, Is.GreaterThan(none + .1));
            Add(c, "mast", ModuleCatalog.WatchtowerT2); double mast = c.CatchOdds; Assert.That(mast, Is.GreaterThan(bots + .2)); Add(c, "wall", ModuleCatalog.WallT2); Assert.That(c.CatchOdds, Is.GreaterThan(.6)); Assert.That(c.GuardsOnDuty, Is.EqualTo(0));
            c.PendingRaid = new Raid { RivalId = "vostok", Count = 2 }; Assert.That(c.BeginRaid(new List<Structure>()).Fighters.Count(f => f.Id == "h1" || f.Id == "h2"), Is.EqualTo(2));
        }

        [Test] public void ARidge_HidesRaidersFromATurret()
        {
            bool Fires(double seen)
            {
                Fighter gun = Skirmish.TurretAt("t", 0, 0, 1); gun.Sight = Enumerable.Repeat(seen, 8).ToArray();
                Skirmish s = new Skirmish(new SeededRandom(1), new[] { gun, Skirmish.Raider("r0", 1, 0, 12) }, new Structure[0]); s.Step(.2); return s.Fighters[0].ShotAt != null;
            }
            Assert.That(Fires(18), Is.True); Assert.That(Fires(8), Is.False);
        }

        [Test] public void Escorts_LearnToFight_AndKeepTheTeamSafer()
        {
            int Hurt(string[] guards)
            {
                int hurt = 0;
                for (int seed = 1; seed <= 160; seed++)
                {
                    MarsColony c = Colony(seed); MapSite s = new MapSite("w", "Test", 2, MapSiteKind.Wreck, 1.0, 80, 3); c.Map.Add(s); s.Detect();
                    Assert.That(c.SendExpedition(s.Id, new[] { "c0", "c1" }, guards), Is.True); DeploymentOutcome home = null; for (int i = 0; i < 10 && home == null; i++) home = c.Tick().TripsHome.FirstOrDefault();
                    hurt += home.Injured.Count; foreach (string g in guards) { Assert.That(c.CrewById(g).ExperienceIn(Field.Combat), Is.GreaterThan(0)); Assert.That(c.CrewById(g).ExperienceIn(Field.Scouting), Is.EqualTo(0)); }
                }
                return hurt;
            }
            int alone = Hurt(new string[0]), watched = Hurt(new[] { "c6", "c7" }); Assert.That(alone, Is.GreaterThan(3)); Assert.That(watched, Is.LessThan(alone * .75));
        }

        [Test] public void EscortsSitApart_ThereIsNoRoomForAThird()
        {
            MarsColony c = Colony(); MapSite s = c.Map.Sites.First(q => q.Ring <= 2 && q.IsAvailable && !q.RequiresFlight); s.Detect();
            Assert.That(c.SendExpedition(s.Id, new[] { "c0" }, new[] { "c1", "c2", "c3" }), Is.False); Assert.That(c.SendExpedition(s.Id, new[] { "c0", "c4", "c5" }, new[] { "c1", "c2" }), Is.True);
            Assert.That(ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out _).Expeditions[0].GuardIds.Count, Is.EqualTo(2));
        }

        [Test] public void OnePerson_CanBeArmedAndTrained()
        {
            MarsColony c = Colony(); CrewMember who = c.CrewById("c0"); double hp = c.FighterFor(who, 0, 0).MaxHp, hit = c.FighterFor(who, 0, 0).Damage;
            Assert.That(c.BuyKit("c0"), Is.Null); Assert.That(c.FighterFor(who, 0, 0).MaxHp, Is.GreaterThan(hp)); Assert.That(c.FighterFor(who, 0, 0).Damage, Is.GreaterThan(hit)); Assert.That(c.FighterFor(c.CrewById("c1"), 0, 0).MaxHp, Is.EqualTo(hp));
            Assert.That(c.TrainPerson("c0"), Is.Null); Assert.That(who.LevelIn(Field.Combat), Is.EqualTo(1)); Assert.That(c.TrainPerson("c0"), Is.Not.Null, "not twice in a row");
            who = ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out _).CrewById("c0"); Assert.That(who.Armour + who.Weapon, Is.EqualTo(2));
        }

        [Test] public void PrisonersDigMaterials_QuarryOrNot()
        {
            MarsColony c = Colony(); c.PrisonerOf = "vostok"; c.DecidePrisoner(PrisonerFate.Imprison); Assert.That(c.PrisonersDig, Is.EqualTo(ResourceKind.Materials)); c.AddModule(new ModuleInstance("q", ModuleCatalog.QuarryT1)); Assert.That(c.PrisonersDig, Is.EqualTo(ResourceKind.Materials));
        }

        [Test] public void NobodyIsPromotedAfterTheyDie()
        {
            int died = 0;
            for (int seed = 1; seed <= 80; seed++)
            {
                MarsColony c = Colony(seed); foreach (CrewMember m in c.LivingCrew) m.Learn(Field.Combat, Experience.NeededFor(1) - 1.0);
                c.PendingRaid = new Raid { RivalId = "vostok", Count = 1 }; c.CrewById("c0").SetStandingOrder(StandingOrder.Guard); Skirmish s = c.BeginRaid(new List<Structure>());
                foreach (Fighter f in s.Fighters) f.Down = true; TickReport r = new TickReport(); s.Step(.1); c.ResolveRaid(s, r);
                foreach (CrewMember m in c.Crew.Where(m => m.Status == CrewStatus.Dead)) { died++; Assert.That(r.Promotions.Any(p => p.Name == m.Name), Is.False); }
            }
            Assert.That(died, Is.GreaterThan(3), "or this proves nothing");
        }

        [Test] public void AColonyOfFifty_LivesOn_AndSendsARaidingParty()
        {
            MarsColony c = Colony(); for (int i = 0; i < 4; i++) { Add(c, "h" + i, ModuleCatalog.HabitatT3); Add(c, "g" + i, ModuleCatalog.GreenhouseT3); Add(c, "p" + i, ModuleCatalog.GeneratorT2); Add(c, "l" + i, ModuleCatalog.LifeSupportT2); Add(c, "f" + i, ModuleCatalog.FuelPlantT2); }
            c.SetTesting(true); while (c.LivingCrew.Count() < 50) c.Cheat("people"); c.SetTesting(false); Assert.That(c.LivingCrew.Select(m => m.Name).Distinct().Count(), Is.EqualTo(c.LivingCrew.Count()));
            for (int i = 0; i < 40; i++) c.Tick(); Assert.That(c.LivingCrew.Count(), Is.GreaterThanOrEqualTo(50)); Fill(c);
            string[] team = c.LivingCrew.Where(m => m.CanEva).Take(6).Select(m => m.Id).ToArray(); c.KeepTheBest(); foreach (CrewMember m in c.Guards.ToList()) c.GiveOrder(m.Id, StandingOrder.Operations); foreach (string id in team) Assert.That(c.GiveOrder(id, StandingOrder.Guard), Is.Null); Assert.That(c.SendMission("vostok", MissionKind.Assault, team), Is.Null);
        }

        [Test] public void TestMode_BuildsAtOnce_AndSurvivesASave()
        {
            MarsColony c = Colony(); Assert.That(c.Cheat("people"), Is.Null, "not in a real game"); c.SetTesting(true);
            Assert.That(c.QueueBuild(ModuleCatalog.WallT2, "wall"), Is.Not.Null); c.FinishBuilding(); Assert.That(c.ModuleById("wall"), Is.Not.Null); Assert.That(c.UnderConstruction, Is.Empty);
            foreach (string k in new[] { "people", "skills", "map", "earth", "robots", "raid", "prisoner", "war", "caught", "flare", "meteor", "quake", "quiet" }) Assert.That(c.Cheat(k), Is.Not.Null, k); for (int i = 0; i < 30; i++) c.Tick();
            Assert.That(ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out _).Testing, Is.True);
        }

        [Test] public void OnlySomebodyWhoHatesYou_GoesToWar()
        {
            MarsColony c = Colony(); bool raided = false;
            foreach (Rival r in c.Rivals) r.Relation = 0;
            c.NextEnemySol = 99999;
            for (int i = 0; i < 160 && !raided; i++) { foreach (Rival r in c.Rivals) if (r.Relation < -20) r.Relation = 0; c.Tick(); raided = c.RivalById(c.PendingRaid?.RivalId) != null; }
            Assert.That(raided, Is.False, "neutral neighbours never attack");
            Rival v = c.RivalById("vostok"); v.Relation = -55; TickReport t = c.Tick(); Assert.That(v.AtWar, Is.True); Assert.That(t.News.Any(n => n.Text.Contains("ready for war")), Is.True);
            v.Relation = -20; c.Tick(); Assert.That(v.AtWar, Is.False, "and it can be talked down");
            v.Relation = -60; for (int i = 0; i < 40 && !raided; i++) { c.Tick(); raided = c.PendingRaid?.RivalId == "vostok"; } Assert.That(raided, Is.True);
        }

        [Test] public void ScoutingIsEasy_AndAddsUp()
        {
            MarsColony c = Colony(); Rival v = c.RivalById("vostok"); string who = c.LivingCrew.First(m => m.CanEva).Id; string[] one = { who }; c.GiveOrder(who, StandingOrder.Guard);
            Assert.That(c.Forecast("vostok", MissionKind.Scout, one).Odds, Is.GreaterThan(.85), "a beginner has to be able to do it");
            double steal = c.Forecast("vostok", MissionKind.Steal, one).Odds; v.Intel = Rival.FullIntel; Assert.That(c.Forecast("vostok", MissionKind.Steal, one).Odds, Is.GreaterThan(steal + .1)); v.Intel = 0;
            for (int k = 0; k < 12 && v.Intel < 2; k++) { if (c.CrewById(who).IsAvailable) c.SendMission("vostok", MissionKind.Scout, one); for (int i = 0; i < 5; i++) c.Tick(); }
            Assert.That(v.Intel, Is.GreaterThanOrEqualTo(2)); Assert.That(c.CrewById(who).LevelIn(Field.Spying), Is.GreaterThanOrEqualTo(1));
            v.AtWar = true; Assert.That(ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out _).RivalById("vostok"), Has.Property("Intel").EqualTo(v.Intel).And.Property("AtWar").True);
        }

        [Test] public void Neighbours_DifferInTemper_AndNobodyTradesWithStrangers()
        {
            MarsColony c = Colony(); Rival a = c.RivalById("aurora"), v = c.RivalById("vostok"); Assert.That(a.Relation, Is.GreaterThan(c.RivalById("tianlong").Relation)); Assert.That(v.Relation, Is.LessThan(0));
            Assert.That(c.Trade("aurora", 0), Does.Contain("no trade agreement"), "nobody trades with strangers");
        }

        [Test] public void AnAlly_SendsSoldiersOrSupplies_WhenAsked()
        {
            MarsColony c = Colony(); Rival a = c.RivalById("aurora"); Assert.That(c.AskForHelp("aurora", true), Is.Not.Null, "friends only");
            a.Treaty = Treaty.Allied; a.Strength = 8; double odds = c.CatchOdds; Assert.That(c.AskForHelp("aurora", true), Is.Null); Assert.That(a.Strength, Is.EqualTo(5), "they are not at home meanwhile"); Assert.That(c.Guests, Is.EqualTo(MarsColony.LentSoldiers)); Assert.That(c.CatchOdds, Is.GreaterThan(odds));
            c.PendingRaid = new Raid { RivalId = "vostok", Count = 3 }; Assert.That(c.BeginRaid(new List<Structure>()).Fighters.Count(f => f.Id.StartsWith("ally")), Is.EqualTo(MarsColony.LentSoldiers + MarsColony.AllyFighters)); c.PendingRaid = null;
            Assert.That(c.AskForHelp("aurora", false), Is.Not.Null, "not twice in a row"); a.NextHelpSol = 0; c.Resources.Consume(ResourceKind.Food, c.Resources.AmountOf(ResourceKind.Food)); Assert.That(c.AskForHelp("aurora", false), Is.Null); Assert.That(c.Resources.AmountOf(ResourceKind.Food), Is.GreaterThan(0));
        }

        [Test] public void AnAlly_CannotBeDrained()
        {
            MarsColony c = Colony(); Rival a = c.RivalById("aurora"); a.Treaty = Treaty.Allied; a.Stood = true; a.Relation = 90; a.Strength = 4;
            Assert.That(c.AskForHelp("aurora", true), Is.Null); Assert.That(a.LentMen, Is.EqualTo(2), "somebody stays at home"); double first = a.Relation;
            a.NextHelpSol = 0; Assert.That(c.AskForHelp("aurora", true), Is.Not.Null, "not twice at once"); Assert.That(c.AskForHelp("aurora", false), Is.Null); Assert.That(first - a.Relation, Is.GreaterThan(90 - first), "each favour costs more");
            a.NextHelpSol = 0; Assert.That(c.AskForHelp("aurora", false), Is.Not.Null, "they want one back"); c.Resources.Add(ResourceKind.Materials, 200); Assert.That(c.Gift("aurora"), Is.Null); Assert.That(c.AskForHelp("aurora", false), Is.Null);
            a.Owed = 0; a.NextHelpSol = 0; Assert.That(a.Stores, Is.LessThan(MarsColony.Shipment)); Assert.That(c.AskForHelp("aurora", false), Is.Not.Null, "an empty store is empty");
            a.Relation = 20; a.LentUntilSol = c.Sol + 99; c.Tick(); Assert.That(a.Treaty, Is.EqualTo(Treaty.Peace), "nobody stays allied to somebody they do not trust"); c.Tick(); Assert.That(a.Strength, Is.EqualTo(4), "their soldiers went home");
        }
    }
}
