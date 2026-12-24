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

namespace Shelter.Logic.Tests
{
    /// <summary>A city several colonies pay for, with money of its own.</summary>
    [TestFixture]
    public sealed class CityTests
    {
        private const int NeverSol = 99999;

        private static MarsColony Colony(int seed = 5, int friends = 2)
        {
            MarsColony colony = new MarsColony(
                new SeededRandom(seed), MapGenerator.Generate(new SeededRandom(6), LandingSites.UtopiaPlanitia));
            ModuleDefinition[] buildings =
            {
                ModuleCatalog.HabitatT1, ModuleCatalog.HabitatT1, ModuleCatalog.LifeSupportT1, ModuleCatalog.GeneratorT2,
                ModuleCatalog.StorageDepotT1, ModuleCatalog.GreenhouseT1, ModuleCatalog.WorkshopT1, ModuleCatalog.QuarryT1, ModuleCatalog.FuelPlantT1,
            };
            for (int i = 0; i < buildings.Length; i++) colony.AddModule(new ModuleInstance("m" + i, buildings[i]));
            colony.AddLandingParty();
            colony.StartConflict(new SeededRandom(5));
            colony.MeetEverybody();
            foreach (Rival rival in colony.Rivals) rival.NextRaidSol = NeverSol;
            foreach (Rival rival in colony.Rivals.Take(friends))
            {
                rival.Trading = true;
                rival.AtWar = rival.Grudge = false;
                rival.Relation = 20.0;
            }
            colony.NextSaboteurSol = colony.NextFlareSol = colony.NextStrikeSol = colony.NextQuakeSol = colony.NextGangSol = NeverSol;
            colony.SetSol(MarsColony.FirstCitySol);
            Fill(colony);
            return colony;
        }

        private static void Fill(MarsColony colony)
        {
            foreach (ResourceKind kind in ResourcePool.AllKinds) colony.Resources.Add(kind, 9000);
        }

        private static void Wait(MarsColony colony, int sols)
        {
            for (int i = 0; i < sols; i++)
            {
                Fill(colony);
                colony.Tick();
            }
        }

        private static MarsColony WithCity(params string[] places)
        {
            MarsColony colony = Colony();
            Assert.That(colony.FoundCity(true, .5), Is.Null);
            Wait(colony, 21);
            colony.City.Places.AddRange(places);
            Wait(colony, 1);
            colony.Credits = 5000.0;
            return colony;
        }

        // ------------------------------------------------------------ founding ---

        [Test]
        public void ACity_NeedsTwoFriends_AndTime()
        {
            Assert.That(Colony(friends: 0).WhyNoCity(), Does.Contain("two colonies"));
            Assert.That(Colony(friends: 1).WhyNoCity(), Does.Contain("one more"));
            MarsColony early = Colony();
            early.SetSol(40);
            Assert.That(early.WhyNoCity(), Does.Contain("before sol"));
            Assert.That(Colony().WhyNoCity(), Is.Null);
        }

        [TestCase(.25)]
        [TestCase(.5)]
        [TestCase(.75)]
        public void Shares_AddUp_AndYouPayYours(double share)
        {
            MarsColony colony = Colony();
            double before = colony.Resources.AmountOf(ResourceKind.Materials);
            Assert.That(colony.FoundCity(false, share), Is.Null);
            Assert.That(before - colony.Resources.AmountOf(ResourceKind.Materials), Is.EqualTo(MarsColony.CityMaterials * share).Within(.01));
            Assert.That(colony.City.Share + colony.City.Partners.Sum(p => p.Share), Is.EqualTo(1.0).Within(.0001));
            Assert.That(colony.IsCityOpen, Is.False);
            Assert.That(colony.WhyNoCity(), Is.Not.Null);
        }

        [Test]
        public void ItOpens_Grows_AndEarns()
        {
            MarsColony colony = WithCity();
            Assert.That(colony.IsCityOpen);
            Assert.That(colony.BuildInCity(CityPlace.Market), Is.Null);
            Assert.That(colony.BuildInCity(CityPlace.Bar), Does.Contain("still building"));
            Wait(colony, 11);
            Assert.That(colony.CityHas(CityPlace.Market));
            double people = colony.City.People, credits = colony.Credits;
            Wait(colony, 10);
            Assert.That(colony.City.People, Is.GreaterThan(people));
            Assert.That(colony.Credits, Is.GreaterThan(credits));
        }

        [Test]
        public void WhenNobodyPays_TheLightsGoOut_ButItNeverDies()
        {
            MarsColony colony = WithCity(CityPlace.Market);
            double income = colony.CityIncome;
            for (int i = 0; i < 30; i++)
            {
                colony.Resources.Consume(ResourceKind.Materials, 9000);
                colony.Tick();
            }
            Assert.That(colony.City.IsRunDown);
            Assert.That(colony.CityIncome, Is.LessThan(income));
            Assert.That(colony.City.People, Is.GreaterThan(5.0));
            Wait(colony, 40);
            Assert.That(colony.City.IsRunDown, Is.False);
        }

        [Test]
        public void ACity_SurvivesSaving()
        {
            MarsColony colony = WithCity(CityPlace.Market, CityPlace.Bar);
            colony.City.Yard[0].Price = 10.0;
            Assert.That(colony.BuyClunker(colony.City.Yard[0].Id), Is.Null);
            ColonySnapshot saved = ColonySerializer.Capture(colony, new SeededRandom(1));
            MarsColony back = ColonySerializer.Restore(saved, out _);
            Assert.That(back.City.Name, Is.EqualTo(colony.City.Name));
            Assert.That(back.Credits, Is.EqualTo(colony.Credits));
            Assert.That(back.Clunkers.Count, Is.EqualTo(1));
            Assert.That(back.CityHas(CityPlace.Bar));
        }

        // -------------------------------------------------------------- market ---

        [Test]
        public void SellingALot_PaysLessAndLess_UntilTheyForget()
        {
            MarsColony colony = WithCity(CityPlace.Market);
            double first = colony.CityPaysForLoad(ResourceKind.Food);
            for (int i = 0; i < 6; i++) Assert.That(colony.SellLoad(ResourceKind.Food), Is.Null);
            double last = colony.CityPaysForLoad(ResourceKind.Food);
            Assert.That(last, Is.LessThan(first * .6));
            Wait(colony, 30);
            Assert.That(colony.CityPaysForLoad(ResourceKind.Food), Is.EqualTo(first));
        }

        [Test]
        public void WhatYouBuy_CannotBeSoldForMore()
        {
            MarsColony colony = WithCity(CityPlace.Market);
            for (int round = 0; round < 12; round++)
            {
                foreach (CityWare ware in colony.City.Wares.ToList())
                {
                    Assert.That(colony.BuyInCity(ware.Item), Is.Null);
                    Assert.That(colony.CityPays(ware.Item), Is.LessThanOrEqualTo(ware.Price), ware.Item);
                    Assert.That(colony.SellInCity(ware.Item), Is.Null);
                    colony.City.Glut = 0.0;
                }
                Wait(colony, 7);
            }
        }

        [Test]
        public void ARewardIsPaidInCredits_OnceThereIsACity()
        {
            MarsColony colony = WithCity();
            string paid = null;
            for (int tries = 0; tries < 12 && paid == null; tries++)
            {
                Gang gang = new Gang { Id = "g" + tries, Name = "Jackals", Leader = "Sable", From = "Vostok", Men = 1, Reward = 90.0, IsKnown = true, NextMoveSol = NeverSol };
                colony.RestoreGang(gang);
                List<CrewMember> team = colony.LivingCrew.Where(c => c.IsAvailable && c.CanEva).Take(3).ToList();
                foreach (CrewMember member in team) member.Learn(Field.Combat, 500);
                Assert.That(colony.HuntGang(gang.Id, team.Select(c => c.Id).ToList()), Is.Null);
                for (int i = 0; i < 8; i++)
                {
                    Fill(colony);
                    paid ??= colony.Tick().News.Select(n => n.Text).FirstOrDefault(t => t.Contains("reward of 90 credits"));
                }
                gang.Men = 0;
            }
            Assert.That(paid, Is.Not.Null);
        }

        // ------------------------------------------------------------ clunkers ---

        [Test]
        public void ThreeClunkersAreEnough_AndTwoBrokenUpMakeAKit()
        {
            MarsColony colony = WithCity(CityPlace.Market);
            for (int i = 0; i < 3; i++) Assert.That(colony.BuyClunker(colony.City.Yard[0].Id), Is.Null);
            Wait(colony, 10);
            Assert.That(colony.BuyClunker(colony.City.Yard[0].Id), Does.Contain("three"));
            int parts = colony.RobotParts;
            colony.BreakUpClunker(colony.Clunkers[0].Id);
            Assert.That(colony.RobotParts, Is.EqualTo(parts));
            colony.BreakUpClunker(colony.Clunkers[0].Id);
            Assert.That(colony.RobotParts, Is.EqualTo(parts + 1));
        }

        [Test]
        public void AClunker_BreaksDown_AndGetsGoingAgain()
        {
            MarsColony colony = WithCity(CityPlace.Market);
            colony.City.Yard[0].Quality = 1;
            colony.BuyClunker(colony.City.Yard[0].Id);
            Clunker clunker = colony.Clunkers[0];
            int broken = 0, working = 0;
            for (int i = 0; i < 80; i++)
            {
                Wait(colony, 1);
                if (colony.IsWorking(clunker)) working++;
                else broken++;
            }
            Assert.That(broken, Is.InRange(5, 50));
            Assert.That(working, Is.GreaterThan(broken));
        }

        [Test]
        public void ADustSweeper_KeepsPanelsCleaner()
        {
            double DustAfter(bool hasSweeper)
            {
                MarsColony colony = WithCity();
                colony.AutopilotEnabled = false;
                foreach (CrewMember member in colony.LivingCrew) member.SetStandingOrder(StandingOrder.Manual);
                if (hasSweeper)
                    colony.RestoreClunkers(new[] { new Clunker { Id = "x", Quality = 3, IsDependable = true } }, 1);
                for (int i = 0; i < 8; i++) colony.AddModule(new ModuleInstance("field" + i, ModuleCatalog.GeneratorT2));
                Wait(colony, 12);
                return colony.Dust;
            }
            Assert.That(DustAfter(true), Is.LessThan(DustAfter(false)));
        }

        // ----------------------------------------------------------------- bar ---

        [Test]
        public void SomebodyInTheBar_CanBeHired()
        {
            MarsColony colony = WithCity(CityPlace.Bar);
            CityRecruit recruit = colony.City.Recruit;
            int people = colony.LivingCrew.Count();
            if (colony.WhyNotHire() != null) colony.AddModule(new ModuleInstance("more", ModuleCatalog.HabitatT1));
            Assert.That(colony.Hire(), Is.Null);
            Assert.That(colony.LivingCrew.Count(), Is.EqualTo(people + 1));
            Assert.That(colony.LivingCrew.Last().LevelIn((Field)recruit.Field), Is.GreaterThanOrEqualTo(recruit.Level));
            Assert.That(colony.City.Recruit, Is.Null);
        }

        [Test]
        public void ARumour_IsTrue()
        {
            MarsColony colony = WithCity(CityPlace.Bar);
            Gang gang = new Gang { Id = "gang0", Name = "Dust Jackals", Leader = "Sable", From = "Vostok", Men = 2, NextMoveSol = NeverSol };
            colony.RestoreGang(gang);
            Assert.That(colony.BuyRumour(), Is.Null);
            Assert.That(gang.IsKnown);
            Assert.That(colony.BuyRumour(), Does.Contain("nothing new"));
        }

        [Test]
        public void TheTable_StopsYouForTheNight()
        {
            MarsColony colony = WithCity(CityPlace.Bar);
            colony.SitDown();
            string refusal = null;
            for (int i = 0; i < 40 && refusal == null; i++)
            {
                refusal = colony.DealCards(100.0);
                while (colony.Table.Phase == TablePhase.Insurance) colony.PlayCards("decline");
                while (colony.Table.Phase == TablePhase.Playing) colony.PlayCards("stand");
            }
            Assert.That(refusal, Does.Contain("enough for one night"));
            Assert.That(colony.City.Staked, Is.EqualTo(MarsColony.TableLimit));
        }
    }

    /// <summary>The real rules, card by card.</summary>
    [TestFixture]
    public sealed class BlackjackTests
    {
        private const int Ace = 0, Two = 1, Five = 4, Six = 5, Seven = 6, Eight = 7, Nine = 8, Ten = 9, Jack = 10, King = 12;
        private double _money;

        /// <summary>Cards in the order they are dealt: you, dealer, you, dealer, and then on.</summary>
        private Blackjack Table(params int[] ranks)
        {
            _money = 1000.0;
            Blackjack table = new Blackjack(new SeededRandom(3), Pay, won => _money += won);
            Dictionary<int, int> seen = new Dictionary<int, int>();
            table.Stack(ranks.Select(rank =>
            {
                seen[rank] = seen.TryGetValue(rank, out int used) ? used + 1 : 0;
                return rank + 13 * seen[rank];
            }).ToArray());
            return table;
        }

        private bool Pay(double amount)
        {
            if (amount > _money) return false;
            _money -= amount;
            return true;
        }

        [Test]
        public void Blackjack_PaysThreeToTwo()
        {
            Blackjack table = Table(Ace, Nine, King, Seven);
            table.Deal(100);
            Assert.That(table.Phase, Is.EqualTo(TablePhase.Over));
            Assert.That(_money, Is.EqualTo(1150.0));
        }

        [Test]
        public void ATie_GivesTheBetBack()
        {
            Blackjack table = Table(Ten, King, Jack, Ten);
            table.Deal(100);
            table.Stand();
            Assert.That(table.Hands[0].Result, Is.EqualTo(HandResult.Tie));
            Assert.That(_money, Is.EqualTo(1000.0));
        }

        [Test]
        public void TheDealer_DrawsToSixteen_AndStandsOnASoftSeventeen()
        {
            Blackjack draws = Table(Ten, Ten, Nine, Six, Five);
            draws.Deal(10);
            draws.Stand();
            Assert.That(draws.Dealer.Total, Is.EqualTo(21));

            Blackjack stands = Table(Ten, Six, Nine, Ace, Five);
            stands.Deal(10);
            stands.Stand();
            Assert.That(stands.Dealer.Cards.Count, Is.EqualTo(2));
            Assert.That(stands.Hands[0].Result, Is.EqualTo(HandResult.Won));
        }

        [Test]
        public void Double_TakesOneCard_ForTwiceTheBet()
        {
            Blackjack table = Table(Six, Ten, Five, Seven, Ten);
            table.Deal(100);
            Assert.That(table.Double(), Is.Null);
            Assert.That(table.Phase, Is.EqualTo(TablePhase.Over));
            Assert.That(_money, Is.EqualTo(1200.0));
        }

        [Test]
        public void SplitAces_GetOneCardEach_AndTwentyOneIsNoBlackjack()
        {
            Blackjack table = Table(Ace, Nine, Ace, Ten, King, Five);
            table.Deal(100);
            Assert.That(table.Split(), Is.Null);
            Assert.That(table.Phase, Is.EqualTo(TablePhase.Over));
            Assert.That(table.Hands.Select(h => h.Result), Is.EqualTo(new[] { HandResult.Won, HandResult.Lost }));
            Assert.That(_money, Is.EqualTo(1000.0));
        }

        [Test]
        public void Insurance_PaysTwoToOne()
        {
            Blackjack table = Table(Ten, Ace, Nine, King);
            table.Deal(100);
            Assert.That(table.Phase, Is.EqualTo(TablePhase.Insurance));
            Assert.That(table.Hit(), Is.Not.Null);
            table.Insure(true);
            Assert.That(table.Phase, Is.EqualTo(TablePhase.Over));
            Assert.That(_money, Is.EqualTo(1000.0));
        }

        [Test]
        public void ADealersBlackjack_EndsItBeforeAnybodyBetsMore()
        {
            Blackjack table = Table(Six, King, Five, Ace);
            table.Deal(100);
            Assert.That(table.Phase, Is.EqualTo(TablePhase.Over));
            Assert.That(_money, Is.EqualTo(900.0));
        }

        [Test]
        public void WithoutTheMoney_NothingHappens()
        {
            Blackjack table = Table(Eight, Ten, Eight, Seven);
            _money = 100.0;
            table.Deal(100);
            Assert.That(table.Double(), Is.Not.Null);
            Assert.That(table.Split(), Is.Not.Null);
            Assert.That(table.Hands.Count, Is.EqualTo(1));
            Assert.That(table.Hand.Cards.Count, Is.EqualTo(2));
        }

        /// <summary>Stand on 17 and never do anything clever: that loses about a twentieth of every bet, and no more.</summary>
        [Test]
        public void TheTable_IsFair()
        {
            _money = 1e9;
            Blackjack table = new Blackjack(new SeededRandom(11), Pay, won => _money += won);
            const int Rounds = 60000;
            for (int i = 0; i < Rounds; i++)
            {
                table.Deal(10);
                if (table.Phase == TablePhase.Insurance) table.Insure(false);
                while (table.Phase == TablePhase.Playing)
                {
                    if (table.Hand.Total < 17) table.Hit();
                    else table.Stand();
                }
            }
            double edge = (_money - 1e9) / (Rounds * 10.0);
            Assert.That(edge, Is.InRange(-.075, -.03));
        }
    }
}
