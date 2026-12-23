using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class BanditTests
    {
        private static MarsColony Colony(int seed = 5, int guards = 0, bool isBusy = true)
        {
            MarsColony colony = new MarsColony(
                new SeededRandom(seed), MapGenerator.Generate(new SeededRandom(seed + 1), LandingSites.UtopiaPlanitia));
            colony.AddModule(new ModuleInstance("hab1", ModuleCatalog.HabitatT1));
            colony.AddModule(new ModuleInstance("hab2", ModuleCatalog.HabitatT1));
            colony.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            colony.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            colony.AddModule(new ModuleInstance("gh2", ModuleCatalog.GreenhouseT1));
            colony.AddModule(new ModuleInstance("gen1", ModuleCatalog.GeneratorT1));
            colony.AddModule(new ModuleInstance("gen2", ModuleCatalog.GeneratorT1));
            colony.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            colony.AddModule(new ModuleInstance("fuel", ModuleCatalog.FuelPlantT1));
            for (int i = 0; i < 8; i++) colony.AddCrew(new CrewMember("c" + i, "P" + i, 3));
            for (int i = 0; i < guards; i++) colony.GiveOrder("c" + i, StandingOrder.Guard);
            colony.Resources.Add(ResourceKind.Food, 600);
            colony.Resources.Add(ResourceKind.Materials, 200);
            colony.Resources.Add(ResourceKind.LifeSupport, 2000);
            colony.Resources.Add(ResourceKind.Fuel, 100);
            if (isBusy) colony.StartConflict(new SeededRandom(seed));
            return colony;
        }

        private static Gang AddGang(MarsColony colony, int men = 1, int skill = 1)
        {
            Gang gang = new Gang { Id = "gang0", Name = "Dust Jackals", Leader = "Sable", From = "Vostok", Men = men, Skill = skill, NextMoveSol = 9999 };
            colony.RestoreGang(gang);
            return gang;
        }

        [Test]
        public void Gangs_TurnUpAndRobSomebody_ButNeverTooMany()
        {
            int heard = 0;
            for (int seed = 1; seed < 9; seed++)
            {
                MarsColony colony = Colony(seed, 2);
                for (int i = 0; i < 160; i++)
                {
                    heard += colony.Tick().News.Count(n => n.Kind == "theft" || n.Kind == "kidnap" || n.Kind == "bandits");
                    Assert.That(colony.Gangs.Count(), Is.LessThanOrEqualTo(MarsColony.MostGangs));
                    Assert.That(colony.Gangs.All(g => g.Men <= MarsColony.LargestGang), Is.True);
                }
            }
            Assert.That(heard, Is.GreaterThan(16));
        }

        [Test]
        public void QuietColonies_HaveNoGangs()
        {
            MarsColony colony = Colony(isBusy: false);
            for (int i = 0; i < 80; i++) colony.Tick();
            Assert.That(colony.Gangs, Is.Empty);
        }

        [Test]
        public void Guards_MakeThemThinkTwice()
        {
            MarsColony open = Colony(), guarded = Colony(guards: 5);
            Assert.That(guarded.SneakOdds(AddGang(guarded)), Is.LessThan(open.SneakOdds(AddGang(open)) - .3));
        }

        [Test]
        public void ATeam_BreaksThemUp_AndFreesWhoeverTheyHold()
        {
            MarsColony colony = Colony(guards: 4, isBusy: false);
            Gang gang = AddGang(colony);
            gang.Loot = 10;
            string[] team = { "c0", "c1", "c2", "c3" };
            Assert.That(colony.HuntOdds(gang, team), Is.GreaterThan(colony.HuntOdds(gang, new[] { "c0" })));
            CrewMember held = colony.CrewById("c7");
            held.OrderBeforeDeployment = StandingOrder.Operations;
            held.SetStandingOrder(StandingOrder.Manual);
            held.AssignTo(AssignmentKind.Captive);
            colony.RestoreHeld("c7", gang.Id);
            gang.CaptiveJoinsSol = 999;
            for (int tries = 0; tries < 8 && gang.IsAround(); tries++)
            {
                colony.Resources.Add(ResourceKind.Fuel, 50);
                colony.HuntGang(gang.Id, team.Where(id => colony.CrewById(id).IsAvailable).ToList());
                for (int i = 0; i < 3; i++) colony.Tick();
            }
            Assert.That(gang.IsAround(), Is.False);
            Assert.That(held.Assignment, Is.Not.EqualTo(AssignmentKind.Captive));
        }

        [Test]
        public void AShootout_DecidesTheHunt()
        {
            foreach (bool wins in new[] { true, false })
            {
                MarsColony colony = Colony(guards: 3);
                Gang gang = AddGang(colony, 3);
                Assert.That(colony.HuntGang(gang.Id, new[] { "c0", "c1" }), Is.Null);
                Assert.That(colony.FinishShootout(gang.Id, "c0", 3, false), Is.Not.Null, "they are not there yet");
                Assert.That(colony.Tick().News.Any(n => n.Kind == "camp"), Is.True);
                Assert.That(colony.FinishShootout(gang.Id, "c0", wins ? 3 : 1, !wins), Is.Null);
                colony.Tick();
                Assert.That(gang.Men, Is.EqualTo(wins ? 0 : 2));
            }
        }

        [Test]
        public void PayingFreesThem_AndWaitingLosesThem()
        {
            MarsColony colony = Colony(isBusy: true);
            Gang gang = AddGang(colony, 2);
            foreach (string id in new[] { "c6", "c7" })
            {
                CrewMember held = colony.CrewById(id);
                held.OrderBeforeDeployment = StandingOrder.Operations;
                held.SetStandingOrder(StandingOrder.Manual);
                held.AssignTo(AssignmentKind.Captive);
            }
            colony.RestoreHeld("c6", gang.Id);
            gang.CaptiveJoinsSol = 999;
            Assert.That(colony.PayGang(gang.Id), Is.Null);
            Assert.That(colony.CrewById("c6").Assignment, Is.Not.EqualTo(AssignmentKind.Captive));
            colony.RestoreHeld("c7", gang.Id);
            gang.CaptiveJoinsSol = 1;
            colony.Tick();
            Assert.That(colony.CrewById("c7"), Is.Null);
            Assert.That(gang.Men, Is.EqualTo(3));
        }

        [Test]
        public void ABounty_BringsHunters_AndPaysWhoeverGetsThem()
        {
            int caught = 0;
            for (int seed = 1; seed < 7; seed++)
            {
                MarsColony colony = Colony(seed);
                Gang gang = AddGang(colony);
                Assert.That(colony.PostBounty(gang.Id), Is.Null);
                Assert.That(gang.Reward, Is.EqualTo(MarsColony.BountyStep));
                gang.Reward = MarsColony.HighestReward;
                Assert.That(colony.PostBounty(gang.Id), Is.Not.Null);
                for (int i = 0; i < 60 && gang.IsAround(); i++) colony.Tick();
                if (!gang.IsAround()) caught++;
            }
            Assert.That(caught, Is.GreaterThan(2));
        }

        [Test]
        public void Lessons_MakeSpecialists_NotPeopleWhoKnowEverything()
        {
            MarsColony colony = Colony(guards: 2, isBusy: false);
            CrewMember guard = colony.CrewById("c0");
            foreach (Talent talent in new[] { Talent.Tracking, Talent.Evasion, Talent.JiuJitsu })
            {
                guard.TrainedSol = 0;
                Assert.That(colony.TeachTalent("c0", talent), Is.Null);
            }
            guard.TrainedSol = 0;
            Assert.That(colony.TeachTalent("c0", Talent.Surveillance), Does.Contain("three"));
            MarsColony loaded = ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(1)), out _);
            Assert.That(loaded.CrewById("c0").Talents, Is.EquivalentTo(guard.Talents));
        }

        [Test]
        public void ATracker_FindsHiddenCamps_AndHelpsOnTheHunt()
        {
            MarsColony colony = Colony(guards: 3);
            Gang gang = AddGang(colony, 2);
            double without = colony.HuntOdds(gang, new[] { "c1" });
            colony.CrewById("c1").Master(Talent.Tracking);
            Assert.That(colony.HuntOdds(gang, new[] { "c1" }), Is.GreaterThan(without));
            for (int i = 0; i < 120 && gang.IsAround() && !gang.IsKnown; i++) colony.Tick();
            Assert.That(gang.IsKnown || !gang.IsAround(), Is.True);
        }

        [Test]
        public void ASmallGang_CanComeAndLiveWithYou()
        {
            MarsColony colony = Colony(isBusy: false);
            Gang gang = AddGang(colony, 2);
            int waiting = colony.Waiting;
            string refusal = colony.OfferHome(gang.Id);
            if (colony.FreeBunks - waiting < 2)
            {
                Assert.That(refusal, Does.Contain("beds"));
                return;
            }
            Assert.That(refusal, Is.Null);
            Assert.That(colony.Waiting, Is.EqualTo(waiting + 2));
            Assert.That(gang.IsAround(), Is.False);
        }

        [Test]
        public void ABigGang_IsFoughtLikeAnyRaid_AndLosesPeople()
        {
            MarsColony colony = Colony(guards: 3);
            Gang gang = AddGang(colony, 6, 0);
            colony.PendingRaid = new Raid { RivalId = gang.Id, Count = 6, Quality = 0 };
            Assert.DoesNotThrow(() => colony.Tick());
            Assert.That(colony.PendingRaid, Is.Null);
            Assert.That(gang.Men, Is.LessThanOrEqualTo(6));
        }

        [Test]
        public void Gangs_SurviveSavingAndLoading()
        {
            SeededRandom rng = new SeededRandom(3);
            MarsColony colony = Colony();
            Gang gang = AddGang(colony, 3);
            gang.IsKnown = true;
            MarsColony loaded = ColonySerializer.Restore(ColonySerializer.Capture(colony, rng), out _);
            Assert.That(loaded.Gangs.Single(g => g.Id == gang.Id).Men, Is.EqualTo(3));
            Assert.That(loaded.NextGangSol, Is.EqualTo(colony.NextGangSol));
        }
    
        [Test]
        public void NewcomersBringSkillsAndSayWhereTheyCameFrom()
        {
            MarsColony colony = Colony();
            colony.Welcome(2, "Vostok");
            colony.Tick();
            List<CrewMember> arrived = colony.Crew.Where(c => c.From == "Vostok").ToList();
            Assert.That(arrived.Count, Is.EqualTo(2));
            Assert.That(arrived.All(c => c.OverallExperience > 0), Is.True);
        }
    }
}
