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

namespace Shelter.Logic.Tests
{
    /// <summary>Guards who came as guards, what beginners get from them, and revolts.</summary>
    public class VeteranTests
    {
        private SeededRandom _rng;
        private MarsColony Colony(int seed = 5)
        {
            _rng = new SeededRandom(seed); MarsColony c = new MarsColony(_rng, MapGenerator.Generate(new SeededRandom(6), LandingSites.UtopiaPlanitia));
            foreach ((string id, ModuleDefinition d) in new[] { ("hab1", ModuleCatalog.HabitatT1), ("hab2", ModuleCatalog.HabitatT1), ("ls1", ModuleCatalog.LifeSupportT1), ("gen1", ModuleCatalog.GeneratorT2), ("store", ModuleCatalog.StorageDepotT1), ("fuel", ModuleCatalog.FuelPlantT1) }) c.AddModule(new ModuleInstance(id, d));
            c.AddLandingParty(); c.StartConflict(new SeededRandom(5)); c.MeetEverybody(); foreach (Rival r in c.Rivals) r.NextRaidSol = 99999; c.NextSaboteurSol = c.NextFlareSol = c.NextStrikeSol = c.NextQuakeSol = 99999; Fill(c); return c;
        }
        private static void Fill(MarsColony c) { foreach (ResourceKind k in ResourcePool.AllKinds) c.Resources.Add(k, 9000); }

        [Test] public void SevenPeopleAndARobotLand_AndTwoOfThePeopleAreSecurity()
        {
            MarsColony c = Colony(); CrewMember[] g = c.LivingCrew.Where(m => m.StandingOrder == StandingOrder.Guard).ToArray();
            Assert.That(c.People.Count(), Is.EqualTo(7)); Assert.That(c.Humanoids.Single().Weapon, Is.Zero, "it lands unarmed"); Assert.That(c.CrewById("c1").LevelIn(Field.Spying), Is.EqualTo(2)); Assert.That(g.Length, Is.EqualTo(2)); Assert.That(g[0].LevelIn(Field.Combat), Is.GreaterThanOrEqualTo(MarsColony.VeteranLevel)); Assert.That(g[1].LevelIn(Field.Combat), Is.EqualTo(2));
            c.Tick(); Assert.That(c.GuardsOnDuty, Is.EqualTo(2));
        }

        [Test] public void ABeginner_FightsBetterAndLearnsFaster_BesideAVeteran()
        {
            MarsColony c = Colony(); CrewMember vet = c.CrewById("c0"), rook = c.CrewById("c4"), other = c.CrewById("c5");
            Assert.That(MarsColony.LevelBeside(rook, Field.Combat, new[] { rook, vet }), Is.EqualTo(1)); Assert.That(MarsColony.LevelBeside(rook, Field.Combat, new[] { rook, other }), Is.EqualTo(0)); Assert.That(MarsColony.LevelBeside(vet, Field.Combat, new[] { rook, vet }), Is.EqualTo(3));
            foreach (string id in new[] { "c4", "c5", "c6" }) c.GiveOrder(id, StandingOrder.Guard); double with = c.Forecast("vostok", MissionKind.Assault, new[] { "c0", "c4", "c5" }).Odds, without = c.Forecast("vostok", MissionKind.Assault, new[] { "c4", "c5", "c6" }).Odds; Assert.That(with, Is.GreaterThan(without + .1));
            double Learnt(bool led) { MarsColony d = Colony(); if (!led) foreach (string id in new[] { "c0", "c1" }) d.CrewById(id).SetStandingOrder(StandingOrder.Operations); d.CrewById("c4").SetStandingOrder(StandingOrder.Guard); for (int i = 0; i < 6; i++) d.Tick(); return d.CrewById("c4").ExperienceIn(Field.Combat); }
            Assert.That(Learnt(true), Is.EqualTo(2 * Learnt(false)).Within(.01));
        }

        [Test] public void NeighboursAskForThings_AndHelpingIsWorthMoreThanAGift()
        {
            MarsColony c = Colony(); c.SetTesting(true); c.Cheat("earth"); c.SetTesting(false); Rival r = c.RivalById("aurora"); r.Relation = 0; double gift = MarsColony.GiftWorth(r);
            for (int i = 0; i < 60 && !c.IsAsking(r); i++) { Fill(c); c.Tick(); }
            Assert.That(c.IsAsking(r)); Fill(c); double was = r.Relation; Assert.That(c.SendWhatTheyNeed(r.Id), Is.Null); Assert.That(r.Relation - was, Is.GreaterThan(gift)); Assert.That(c.IsAsking(r), Is.False); Assert.That(c.SendWhatTheyNeed(r.Id), Is.Not.Null);
        }

        [Test] public void StandingDown_WorksAtHome_AndFarAway()
        {
            MarsColony c = Colony(); c.Tick(); Assert.That(c.StandDown("c0"), Is.Null); Assert.That(c.CrewById("c0").StandingOrder, Is.EqualTo(StandingOrder.Operations)); c.Tick(); Assert.That(c.GuardsOnDuty, Is.EqualTo(1));
            c.GiveOrder("c4", StandingOrder.Guard); c.Tick(); Assert.That(c.SendMission("aurora", MissionKind.Scout, new[] { "c4" }), Is.Null); c.Tick(); c.GiveOrder("c4", StandingOrder.Maintenance); c.Tick();
            Assert.That(c.CrewById("c4").Assignment, Is.EqualTo(AssignmentKind.Mission), "a new job does not teleport anybody home"); for (int i = 0; i < 6; i++) { Fill(c); c.Tick(); }
            if (c.CrewById("c4").Assignment != AssignmentKind.Captive) Assert.That(c.CrewById("c4").StandingOrder, Is.EqualTo(StandingOrder.Maintenance));
        }

        [Test] public void Whispers_StirThemUp_ItFades_AndIsSaved()
        {
            bool worked = false, failed = false; for (int s = 1; s <= 30 && !(worked && failed); s++)
            {
                MarsColony c = Colony(s); Rival v = c.RivalById("vostok"); c.GiveOrder("c2", StandingOrder.Guard); c.CrewById("c2").Learn(Field.Spying, Experience.NeededFor(2)); Assert.That(c.SendMission("vostok", MissionKind.Incite, new[] { "c2" }), Is.Null); for (int i = 0; i < MarsColony.MissionSols; i++) c.Tick();
                if (v.Unrest <= 0) { failed = true; continue; }
                worked = true; Assert.That(v.Unrest, Is.EqualTo(MarsColony.UnrestFrom(2)).Within(1)); MarsColony d = ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out _); Assert.That(d.RivalById("vostok").Unrest, Is.EqualTo(v.Unrest));
                double was = v.Unrest; c.Tick(); Assert.That(v.Unrest, Is.LessThan(was));
            }
            Assert.That(worked && failed);
        }

        [Test] public void ARevolt_NeedsRealAnger_AndEndsOneOfTwoWays()
        {
            int won = 0, lost = 0; for (int s = 1; s <= 40; s++)
            {
                MarsColony c = Colony(s); Rival v = c.RivalById("vostok"); v.Relation = -70; v.AtWar = true; c.CrewById("c6").SetStandingOrder(StandingOrder.Manual); c.CrewById("c6").AssignTo(AssignmentKind.Captive); string at = c.HeldBy("c6");
                v.Unrest = 50; Assert.That(MarsColony.RevoltOdds(v), Is.Zero); v.Unrest = 100; int before = v.Strength, waiting = c.Waiting; for (int i = 0; i < 40 && v.RevoltUntilSol == 0; i++) { v.Unrest = 100; c.Tick(); } if (v.RevoltUntilSol == 0) continue;
                Assert.That(v.Strength, Is.LessThan(before)); if (v.Treaty == Treaty.Peace) { won++; Assert.That(v.AtWar, Is.False); Assert.That(v.Relation, Is.GreaterThan(0)); if (at == "vostok") Assert.That(c.CrewById("c6").Assignment, Is.Not.EqualTo(AssignmentKind.Captive)); } else lost++;
            }
            Assert.That(won, Is.GreaterThan(5)); Assert.That(lost, Is.GreaterThan(1)); Rival weak = new Rival("a", "A", 0) { Strength = 3, Unrest = 80 }, strong = new Rival("b", "B", 0) { Strength = 12, Unrest = 80 }; Assert.That(MarsColony.RevoltWins(weak), Is.GreaterThan(MarsColony.RevoltWins(strong) + .3), "soldiers hold a hated leader up");
        }
    }
}
