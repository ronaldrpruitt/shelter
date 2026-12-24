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
    /// <summary>Terms first, then regular trade, then peace, then an alliance. Whoever started it pays.</summary>
    [TestFixture]
    public sealed class DiplomacyTests
    {
        private const int NeverSol = 99999;

        private static MarsColony Colony(int seed = 5)
        {
            MarsColony colony = new MarsColony(
                new SeededRandom(seed), MapGenerator.Generate(new SeededRandom(6), LandingSites.UtopiaPlanitia));
            ModuleDefinition[] buildings =
            {
                ModuleCatalog.HabitatT1, ModuleCatalog.HabitatT1, ModuleCatalog.LifeSupportT1,
                ModuleCatalog.GeneratorT2, ModuleCatalog.StorageDepotT1, ModuleCatalog.FuelPlantT1,
            };
            for (int i = 0; i < buildings.Length; i++) colony.AddModule(new ModuleInstance("m" + i, buildings[i]));
            colony.AddLandingParty();
            colony.StartConflict(new SeededRandom(5));
            colony.MeetEverybody();
            foreach (Rival rival in colony.Rivals) rival.NextRaidSol = NeverSol;
            colony.NextSaboteurSol = colony.NextFlareSol = colony.NextStrikeSol = colony.NextQuakeSol = NeverSol;
            Fill(colony);
            return colony;
        }

        private static void Fill(MarsColony colony)
        {
            foreach (ResourceKind kind in ResourcePool.AllKinds) colony.Resources.Add(kind, 9000);
        }

        [Test]
        public void AnExperiencedDiplomat_GetsACheaperDeal()
        {
            double PriceWith(double experience)
            {
                MarsColony colony = Colony();
                foreach (CrewMember member in colony.LivingCrew) member.Learn(Field.Farming, experience);
                Rival rival = colony.Rivals.First();
                rival.Blame = 2.0;
                Talk(colony, rival);
                return rival.Terms.GiveAmount;
            }
            Assert.That(PriceWith(160), Is.LessThan(PriceWith(0)));
        }

        /// <summary>Sends somebody over and waits for them to come home.</summary>
        private static TickReport Talk(MarsColony colony, Rival rival)
        {
            Assert.That(colony.SendDiplomat(rival.Id), Is.Null);
            for (int sol = 1; sol < MarsColony.ScoutSols; sol++) colony.Tick();
            return colony.Tick();
        }

        private static void KeepADeal(MarsColony colony, Rival rival)
        {
            Talk(colony, rival);
            Fill(colony);
            Assert.That(colony.AcceptTerms(rival.Id), Is.Null);
        }

        [Test]
        public void ADiplomat_BringsHomeASwap_AndNothingChangesUntilYouAccept()
        {
            MarsColony colony = Colony();
            Rival tianlong = colony.RivalById(RivalIds.Tianlong);
            CrewMember diplomat = colony.Diplomat;
            Assert.That(diplomat.IsHumanoid, Is.False);

            double before = tianlong.Relation;
            Assert.That(Talk(colony, tianlong).News.Any(n => n.Kind == "terms"));
            Assert.That(diplomat.IsAvailable, "and is back at work");
            Assert.That(tianlong.Relation, Is.EqualTo(before), "talk alone is worth nothing");
            Assert.That(tianlong.Terms.GiveAmount, Is.GreaterThan(0));
            Assert.That(tianlong.Terms.GetAmount, Is.GreaterThan(0));

            Assert.That(colony.AcceptTerms(tianlong.Id), Is.Null);
            Assert.That(tianlong.Relation, Is.GreaterThan(before));
            Assert.That(colony.AcceptTerms(tianlong.Id), Is.Not.Null, "once");
        }

        [Test]
        public void TheLadder_IsTrade_ThenPeace_ThenAnAlliance()
        {
            MarsColony colony = Colony();
            Rival tianlong = colony.RivalById(RivalIds.Tianlong);
            Assert.That(colony.Propose(tianlong.Id), Does.Contain("keep 2 more deals"));
            KeepADeal(colony, tianlong);
            KeepADeal(colony, tianlong);
            Assert.That(MarsColony.NextStep(tianlong), Is.EqualTo(LadderStep.Trade));
            Assert.That(colony.Propose(tianlong.Id), Is.Null);

            Assert.That(colony.Propose(tianlong.Id), Does.Contain("trade 2 more times"));
            for (int i = 0; i < MarsColony.TradesForPeace; i++) Trade(colony, tianlong);
            Assert.That(colony.Propose(tianlong.Id), Is.Null);
            Assert.That(tianlong.Treaty, Is.EqualTo(Treaty.Peace));

            tianlong.Relation = 44;
            Assert.That(colony.Propose(tianlong.Id), Does.Contain("keep the peace"));
            tianlong.TreatyEndSol -= MarsColony.PeaceForAlliance;
            tianlong.LastTradeSol = colony.Sol - MarsColony.TradeStaysFresh - 1;
            Assert.That(colony.Propose(tianlong.Id), Does.Contain("keep trading"));
            Trade(colony, tianlong);
            Assert.That(colony.Propose(tianlong.Id), Is.Null);
            Assert.That(tianlong.Treaty, Is.EqualTo(Treaty.Allied));
        }

        private static void Trade(MarsColony colony, Rival rival)
        {
            Fill(colony);
            rival.NextTradeSol = 0;
            colony.Resources.Consume(ResourceKind.Food, 1);
            Assert.That(colony.Trade(rival.Id, 0), Is.Null);
        }

        [Test]
        public void WhoeverStartedIt_Pays()
        {
            MarsColony colony = Colony();
            Rival aurora = colony.RivalById(RivalIds.Aurora);
            aurora.Blame = 2;
            Assert.That(colony.Propose(aurora.Id), Does.Contain("make up for what you did"));
            Talk(colony, aurora);
            Assert.That(aurora.Terms.GiveAmount, Is.GreaterThan(0));
            Assert.That(aurora.Terms.GetAmount, Is.Zero, "you attacked them: you get nothing");
            Fill(colony);
            Assert.That(colony.AcceptTerms(aurora.Id), Is.Null);
            Assert.That(aurora.Blame, Is.Zero);

            aurora.Blame = -1.5;
            aurora.Relation = -20;
            aurora.Peak = 10;
            aurora.Strength = 4;
            for (int i = 0; i < 20 && aurora.Terms == null; i++)
            {
                aurora.NextOfferSol = 0;
                Fill(colony);
                Talk(colony, aurora);
            }
            Assert.That(aurora.Terms.GiveAmount, Is.Zero, "they attacked you: they pay");
            Assert.That(aurora.Terms.GetAmount, Is.GreaterThan(0));
        }

        [Test]
        public void EndingAWar_TakesTerms_AndTheOnesWhoAreWinningSayNo()
        {
            Assert.That(OffersAtWar(relation: -80, strength: 6, peak: 6, blame: -1.5), Is.Zero, "furious and unbeaten");
            Assert.That(OffersAtWar(relation: -80, strength: 2, peak: 8, blame: -1.5), Is.GreaterThan(8), "furious, but beaten");
            Assert.That(OffersAtWar(relation: -52, strength: 6, peak: 6, blame: 2), Is.InRange(1, 19), "you offer to pay");
        }

        private static int OffersAtWar(double relation, int strength, int peak, double blame)
        {
            int accepted = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                MarsColony colony = Colony(seed);
                Rival vostok = colony.RivalById(RivalIds.Vostok);
                vostok.Relation = relation;
                vostok.Strength = strength;
                vostok.Peak = peak;
                vostok.Blame = blame;
                vostok.AtWar = true;
                vostok.NextRaidSol = colony.Sol + 30;
                TickReport report = Talk(colony, vostok);
                if (vostok.Terms == null)
                {
                    Assert.That(report.News.Any(n => n.Kind == "fail"));
                    Assert.That(vostok.AtWar, "it goes on");
                    Assert.That(colony.SendDiplomat(vostok.Id), Does.Contain("will not talk for"));
                    continue;
                }
                accepted++;
                Fill(colony);
                Assert.That(colony.AcceptTerms(vostok.Id), Is.Null);
                Assert.That(vostok.AtWar, Is.False);
                Assert.That(vostok.Treaty, Is.EqualTo(Treaty.Peace));
            }
            return accepted;
        }

        [Test]
        public void SomebodyLosing_LetsItBeKnown()
        {
            MarsColony colony = Colony();
            Rival vostok = colony.RivalById(RivalIds.Vostok);
            vostok.Relation = -80;
            vostok.AtWar = true;
            vostok.Peak = 8;
            vostok.Strength = 2;
            Assert.That(colony.Tick().News.Any(n => n.Text.Contains("talk about peace")));
        }

        [Test]
        public void AnAttack_ThrowsAwayEverythingYouBuiltUp()
        {
            MarsColony colony = Colony();
            Rival aurora = colony.RivalById(RivalIds.Aurora);
            aurora.Trading = true;
            aurora.Trades = 5;
            foreach (string id in new[] { "c0", "c1", "c2" }) colony.GiveOrder(id, StandingOrder.Guard);
            Assert.That(colony.SendMission(aurora.Id, MissionKind.Assault, new[] { "c0", "c1", "c2" }), Is.Null);
            for (int sol = 0; sol < MarsColony.MissionSols; sol++) colony.Tick();
            Assert.That(aurora.Trading, Is.False);
            Assert.That(aurora.Trades, Is.Zero);
            Assert.That(MarsColony.YouOweThem(aurora));
        }

        [TestCase(0.0, 1.0)]
        [TestCase(-1.5, 0.0)]
        public void DeclaringWar_EndsEverything_AndTheOthersMindUnlessTheyStartedIt(double blame, double mind)
        {
            MarsColony colony = Colony();
            Rival vostok = colony.RivalById(RivalIds.Vostok), aurora = colony.RivalById(RivalIds.Aurora);
            vostok.Trading = true;
            vostok.Treaty = Treaty.Peace;
            vostok.Blame = blame;
            double before = aurora.Relation;
            Assert.That(colony.DeclareWar(vostok.Id), Is.Null);
            Assert.That(vostok.AtWar);
            Assert.That(vostok.Trading, Is.False);
            Assert.That(vostok.Treaty, Is.EqualTo(Treaty.None));
            Assert.That(aurora.Relation < before, Is.EqualTo(mind > 0.0));
            Assert.That(vostok.NextRaidSol, Is.GreaterThan(colony.Sol + 10), "there is time to get ready");
            colony.Tick();
            Assert.That(vostok.AtWar, "it does not blow over by itself");
            Assert.That(colony.DeclareWar(vostok.Id), Is.Not.Null);
        }

        [Test]
        public void TheRegion_HasThreeToEightColonies_AndTwoMoreLandLater()
        {
            int[] counts = Enumerable.Range(0, 60).Select(seed => Region(seed).Strangers.Count(r => !r.Lands)).ToArray();
            Assert.That(counts.Min(), Is.EqualTo(3));
            Assert.That(counts.Max(), Is.EqualTo(8));
            foreach (int seed in Enumerable.Range(0, 60))
            {
                Rival[] all = Region(seed).Strangers.ToArray();
                Assert.That(all.Count(r => r.Lands), Is.EqualTo(2));
                Assert.That(all.Select(r => r.Id), Is.Unique);
                for (int i = 0; i < all.Length; i++)
                    for (int j = 0; j < i; j++) Assert.That(Apart(all[i], all[j]), Is.GreaterThan(.2), "room for both on the map");
            }
        }

        private static double Apart(Rival a, Rival b)
        {
            double x = System.Math.Cos(a.Angle) * a.Distance - System.Math.Cos(b.Angle) * b.Distance;
            double y = System.Math.Sin(a.Angle) * a.Distance - System.Math.Sin(b.Angle) * b.Distance;
            return System.Math.Sqrt(x * x + y * y);
        }

        private static MarsColony Region(int seed)
        {
            MarsColony colony = new MarsColony(
                new SeededRandom(seed), MapGenerator.Generate(new SeededRandom(6), LandingSites.UtopiaPlanitia));
            colony.StartConflict(new SeededRandom(seed + 2));
            colony.SettleRegion(new SeededRandom(seed + 3));
            return colony;
        }

        [Test]
        public void ALanding_SurvivesASave_AndIsNews()
        {
            MarsColony colony = Region(4);
            int waiting = colony.Strangers.Count;
            colony = ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(3)), out _);
            colony.SettleRegion(new SeededRandom(9));
            Assert.That(colony.Strangers.Count, Is.EqualTo(waiting), "nobody is sent twice");
            Rival ship = colony.Strangers.First(r => r.Lands);
            ship.MeetSol = colony.Sol + 1;
            Assert.That(colony.Tick().News.Any(n => n.Kind == "hello" && n.Text.StartsWith(ship.Name + " has landed")));
            Assert.That(colony.Rivals.Contains(ship));
        }

        [Test]
        public void ACloseAlly_CanJoinYou_WithEverythingTheyHave()
        {
            MarsColony colony = Colony();
            Rival ally = colony.RivalById("aurora");
            ally.Trading = true;
            ally.Treaty = Treaty.Allied;
            ally.Relation = 95.0;
            Assert.That(colony.WhyNotPropose(ally), Does.Contain("in need"), "presents are not enough");
            ally.Stood = true;
            int beds = colony.CrewCapacity, waiting = colony.Waiting, refusals = 0;
            while (!ally.Beaten && refusals < 50)
            {
                colony.Resources.Add(ResourceKind.Materials, 9000);
                double before = colony.Resources.AmountOf(ResourceKind.Materials);
                if (colony.Propose(ally.Id) == null) break;
                refusals++;
                Assert.That(colony.Resources.AmountOf(ResourceKind.Materials), Is.EqualTo(before), "a no is free");
                Assert.That(colony.WhyNotPropose(ally), Does.Contain("said no"));
                ally.NextUnionSol = 0;
            }
            Assert.That(ally.Beaten, Is.True);
            Assert.That(colony.CrewCapacity, Is.GreaterThan(beds));
            Assert.That(colony.Waiting, Is.EqualTo(waiting + 4));
            Assert.That(colony.Outposts.Any(o => o.SiteId == ally.Id), Is.True);
        }

        [Test]
        public void AColonyWithoutLeaders_MayAskToJoinYou()
        {
            MarsColony colony = Colony();
            Rival rival = colony.RivalById("tianlong");
            Assert.That(colony.LetThemJoin(rival.Id), Is.Not.Null, "nobody asked");
            for (int i = 0; i < 400 && !colony.WantsToJoin(rival); i++)
            {
                foreach (ResourceKind kind in ResourcePool.AllKinds) colony.Resources.Add(kind, 9000);
                rival.Relation = 35.0;
                rival.RevoltUntilSol = colony.Sol;
                colony.Tick();
            }
            Assert.That(colony.WantsToJoin(rival), Is.True);
            Assert.That(colony.LetThemJoin(rival.Id), Is.Null);
            Assert.That(rival.Beaten, Is.True);
            Assert.That(colony.Outposts.Any(o => o.SiteId == rival.Id), Is.True);
        }

        [Test]
        public void ADesperateColony_GoesToTheBestOffer()
        {
            int won = 0, lost = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                MarsColony colony = Region(seed);
                colony.MeetEverybody();
                colony.Resources.SetCap(ResourceKind.Materials, 500);
                colony.Resources.Add(ResourceKind.Materials, 500);
                Rival rival = colony.RivalById("tianlong");
                Assert.That(colony.Bid(rival.Id, 0), Is.Not.Null, "they are not looking yet");
                rival.BidsUntilSol = colony.Sol + 1;
                Assert.That(colony.Bid(rival.Id, 0), Is.Null);
                Assert.That(colony.Resources.AmountOf(ResourceKind.Materials), Is.LessThan(500));
                Assert.That(colony.Bid(rival.Id, 1), Is.Not.Null, "one offer each");
                colony.Tick();
                Assert.That(rival.Beaten, Is.True);
                if (colony.Outposts.Any(o => o.SiteId == rival.Id)) won++;
                else lost++;
            }
            Assert.That(won, Is.GreaterThan(0));
            Assert.That(lost, Is.GreaterThan(0));
        }

        [Test]
        public void AColony_IsBoughtByNegotiating()
        {
            int refused = 0, cameDown = 0, walkedAway = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                MarsColony colony = Region(seed * 7919);
                colony.MeetEverybody();
                Rival rival = colony.RivalById("aurora");
                rival.Relation = 30.0;
                Assert.That(colony.AskToSell(rival.Id), Is.Not.Null, "they do not trade with you yet");
                rival.Trading = true;
                Assert.That(colony.Buy(rival.Id), Is.Not.Null, "nobody has named a price");
                TalkAboutSale(colony, rival);
                if (!colony.HasPrice(rival))
                {
                    refused++;
                    Assert.That(colony.WhyNotAskToSell(rival), Is.Not.Null, "not again at once");
                    continue;
                }
                double asked = rival.AskingPrice;
                Assert.That(asked, Is.GreaterThan(300.0));
                TalkAboutSale(colony, rival);
                if (!colony.HasPrice(rival)) { walkedAway++; continue; }
                if (rival.AskingPrice < asked) cameDown++;
                Assert.That(colony.WhyNotAskToSell(rival), Is.Not.Null, asked + " " + rival.HasHaggled + " " + colony.LivingCrew.Count() + " alive on sol " + colony.Sol);
                colony.Resources.SetCap(ResourceKind.Materials, 2000);
                colony.Resources.Add(ResourceKind.Materials, 2000);
                double before = colony.Resources.AmountOf(ResourceKind.Materials), price = rival.AskingPrice;
                Assert.That(colony.Buy(rival.Id), Is.Null);
                Assert.That(rival.Beaten, Is.True);
                Assert.That(before - price, Is.LessThan(before));
            }
            Assert.That(refused, Is.GreaterThan(5));
            TestContext.WriteLine(refused + " refused, " + cameDown + " came down, " + walkedAway + " walked away");
            Assert.That(cameDown, Is.GreaterThan(5));
            Assert.That(walkedAway, Is.GreaterThan(0));
        }

        private static void TalkAboutSale(MarsColony colony, Rival rival)
        {
            colony.Resources.SetCap(ResourceKind.Fuel, 200);
            colony.Resources.Add(ResourceKind.Fuel, 50);
            colony.AddCrew(new CrewMember("envoy" + colony.Sol, "Envoy", 3));
            string refusal = colony.AskToSell(rival.Id);
            Assert.That(refusal, Is.Null, refusal);
            for (int sol = 0; sol < 12 && rival.TalksAreAboutSale; sol++)
            {
                rival.Relation = 30.0;
                foreach (ResourceKind kind in new[] { ResourceKind.LifeSupport, ResourceKind.Food, ResourceKind.Power })
                {
                    colony.Resources.SetCap(kind, 2000);
                    colony.Resources.Add(kind, 2000);
                }
                colony.Tick();
            }
        }

        [Test]
        public void WhoeverRobsAMine_OwesYou_AndFriendsNeverDo()
        {
            int robbed = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                MarsColony colony = Region(seed);
                colony.MeetEverybody();
                foreach (Rival rival in colony.Rivals) rival.Relation = rival.Id == "vostok" ? 0.0 : 20.0;
                colony.Map.Add(new MapSite("ore", "ore", 1, MapSiteKind.OreDeposit, 1.0, 80, 3));
                colony.AddOutpost(new Shelter.Logic.Outposts.OutpostInstance(
                    "mine", Shelter.Logic.Outposts.OutpostCatalog.OreMine) { SiteId = "ore" });
                for (int sol = 0; sol < 120 && !colony.Outposts[0].IsTaken; sol++)
                {
                    foreach (Rival rival in colony.Rivals) rival.Relation = rival.Id == "vostok" ? 0.0 : 20.0;
                    colony.Tick();
                }
                if (!colony.Outposts[0].IsTaken) continue;
                robbed++;
                Assert.That(colony.Outposts[0].RaidedBy, Is.EqualTo("vostok"));
                Assert.That(MarsColony.TheyOweYou(colony.RivalById("vostok")), Is.True);
            }
            Assert.That(robbed, Is.GreaterThan(0));
        }

        [Test]
        public void SabotageTargets_NeedAScout_AndGuardedOnesAreHarder()
        {
            MarsColony colony = Region(2);
            colony.MeetEverybody();
            colony.AddCrew(new CrewMember("spy", "Ana", 4));
            colony.GiveOrder("spy", StandingOrder.Guard);
            Rival rival = colony.RivalById("vostok");
            rival.Strength = 6;
            string[] spy = { "spy" };
            Assert.That(colony.Forecast(rival.Id, MissionKind.Sabotage, spy, RivalBase.Institute).Refusal, Is.EqualTo("scout them first"));
            rival.Intel = MarsColony.IntelForTargets;
            rival.KnownUntilSol = 99;
            List<RivalBuilding> buildings = colony.BaseOf(rival).Where(b => b.Name != RivalBase.Dome).ToList();
            RivalBuilding easy = buildings.OrderBy(b => b.Watchers).First(), hard = buildings.OrderBy(b => b.Watchers).Last();
            Assert.That(hard.Watchers, Is.GreaterThan(easy.Watchers));
            Assert.That(colony.Forecast(rival.Id, MissionKind.Sabotage, spy, easy.Name).Odds,
                Is.GreaterThan(colony.Forecast(rival.Id, MissionKind.Sabotage, spy, hard.Name).Odds));
            Assert.That(buildings.Select(b => (b.X, b.Y)).Distinct().Count(), Is.EqualTo(buildings.Count), "one to a plot");
        }

        [Test]
        public void Gifts_OnlyGoSoFar()
        {
            MarsColony colony = Colony();
            Rival tianlong = colony.RivalById(RivalIds.Tianlong);
            for (int i = 0; i < 60; i++)
            {
                Fill(colony);
                tianlong.NextGiftSol = 0;
                colony.Gift(tianlong.Id);
            }
            Assert.That(tianlong.Relation, Is.EqualTo(MarsColony.BoughtLimit).Within(.01));
            Assert.That(colony.Propose(tianlong.Id), Is.Not.Null, "presents are not deals");
        }

        [Test]
        public void ARescue_CanBeATeam_AndMorePeopleHelp()
        {
            MarsColony colony = Colony();
            foreach (string id in new[] { "c1", "c2", "c3" }) colony.GiveOrder(id, StandingOrder.Guard);
            MissionForecast alone = colony.Forecast(RivalIds.Vostok, MissionKind.Rescue, new[] { "c1" });
            MissionForecast together = colony.Forecast(RivalIds.Vostok, MissionKind.Rescue, new[] { "c1", "c2", "c3" });
            Assert.That(together.Odds, Is.GreaterThan(alone.Odds + .1));
            Assert.That(together.Refusal, Is.EqualTo("nobody is being held"));
        }

        [Test]
        public void AnArmedDrone_DrivesOffAttackers_AndAStrayMissileCostsTrust()
        {
            MarsColony colony = Colony();
            colony.MeetEverybody();
            colony.AddModule(new ModuleInstance("pad", ModuleCatalog.DronePadT1));
            colony.Resources.Add(ResourceKind.Power, 50);
            colony.Resources.Add(ResourceKind.Materials, 200);
            Rival friend = colony.RivalById(RivalIds.Tianlong), foe = colony.RivalById(RivalIds.Vostok);
            friend.Relation = 50;
            friend.DistressUntilSol = colony.Sol + 9;
            friend.AttackedBy = foe.Id;
            foe.Strength = 5;
            Assert.That(colony.AttackerOf(friend), Is.SameAs(foe));
            Assert.That(colony.BesiegersOf(friend), Is.EqualTo(5));
            Assert.That(colony.DronesArmed, Is.False, "nobody has a weapon");
            Assert.That(colony.BuyKit("c1"), Is.Null);
            Assert.That(colony.DronesArmed, Is.True, "weapons go on the drones by themselves");
            Assert.That(colony.TakeOff(), Is.Null);
            colony.Fly(.1, System.Math.Cos(friend.Angle) * friend.Distance, System.Math.Sin(friend.Angle) * friend.Distance, 0);
            colony.Strike(friend.Id, 0, 0, RivalBase.Greenhouse);
            Assert.That(colony.IsDown(friend, RivalBase.Greenhouse), Is.True);
            Assert.That(friend.Relation, Is.EqualTo(30).Within(.1));
            colony.Strike(friend.Id, 4, 0, null);
            Assert.That(friend.DistressUntilSol, Is.EqualTo(0));
            Assert.That(friend.Relation, Is.GreaterThan(50));
            Assert.That(colony.Flying.Missiles, Is.EqualTo(MarsColony.MissilesPerFlight - 2));
            Assert.That(ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(1)), out _).DronesArmed, Is.True);
        }

        [Test]
        public void ShootingAtAColonyFromADrone_IsAnAttack_AndAMissileIsSpentWhereverItLands()
        {
            MarsColony colony = Colony();
            colony.MeetEverybody();
            colony.AddModule(new ModuleInstance("pad", ModuleCatalog.DronePadT1));
            colony.Resources.Add(ResourceKind.Power, 50);
            colony.Resources.Add(ResourceKind.Materials, 200);
            Assert.That(colony.BuyKit("c1"), Is.Null);
            Rival target = colony.RivalById(RivalIds.Tianlong), other = colony.RivalById(RivalIds.Aurora);
            target.Relation = 40;
            target.Trading = true;
            target.Strength = 3;
            double trust = other.Relation;
            Assert.That(colony.TakeOff(), Is.Null);
            colony.Strike(null, 0, 0, null);
            Assert.That(colony.Flying.Missiles, Is.EqualTo(MarsColony.MissilesPerFlight - 1));
            colony.Strike(target.Id, 0, 1, RivalBase.Greenhouse);
            Assert.That(target.Trading, Is.True, "too far away to hit");
            colony.Fly(.1, System.Math.Cos(target.Angle) * target.Distance, System.Math.Sin(target.Angle) * target.Distance, 0);
            colony.Strike(target.Id, 0, 1, RivalBase.Greenhouse);
            Assert.That(colony.IsDown(target, RivalBase.Greenhouse), Is.True);
            Assert.That(target.Trading, Is.False);
            Assert.That(target.Strength, Is.EqualTo(2));
            Assert.That(target.Blame, Is.GreaterThan(0));
            Assert.That(other.Relation, Is.LessThan(trust), "the others hear of it");
            int left = colony.Flying.Missiles;
            colony.Strike(target.Id, 0, 5, null, isMissile: false);
            Assert.That(colony.Flying.Missiles, Is.EqualTo(left), "the gun uses none");
            Assert.That(target.Strength, Is.EqualTo(2), "the rest are in cover");
        }

        [Test]
        public void ASecondAttackFromTheAir_FindsThemReady()
        {
            MarsColony colony = Colony();
            colony.MeetEverybody();
            colony.AddModule(new ModuleInstance("pad", ModuleCatalog.DronePadT1));
            colony.AddModule(new ModuleInstance("pad2", ModuleCatalog.DronePadT1));
            colony.Resources.Add(ResourceKind.Power, 50);
            colony.Resources.Add(ResourceKind.Materials, 200);
            Assert.That(colony.BuyKit("c1"), Is.Null);
            Rival target = colony.RivalById(RivalIds.Tianlong);
            target.Strength = 5;
            double x = System.Math.Cos(target.Angle) * target.Distance, y = System.Math.Sin(target.Angle) * target.Distance;

            Assert.That(colony.TakeOff(), Is.Null);
            colony.Fly(.1, x, y, 0);
            colony.Strike(target.Id, 0, 8, RivalBase.Greenhouse);
            Assert.That(target.Strength, Is.EqualTo(4), "a quarter at most");
            Assert.That(colony.IsDown(target, RivalBase.Greenhouse), Is.True);
            target.Strength = 5;
            for (int i = 0; i < 80; i++) colony.Fly(.1, x, y, 0);
            Assert.That(colony.Flying.Down, Is.True, "staying over a turret costs the drone");
            colony.Land();

            Assert.That(colony.TakeOff(), Is.Null);
            colony.Fly(.1, x, y, 0);
            colony.Strike(target.Id, 0, 3, RivalBase.Reactor);
            Assert.That(target.Strength, Is.EqualTo(5));
            Assert.That(colony.IsDown(target, RivalBase.Reactor), Is.False, "they were ready");
            MarsColony restored = ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(1)), out _);
            Assert.That(restored.IsReadyForDrones(restored.RivalById(target.Id)), Is.True);
            Assert.That(restored.IsDown(restored.RivalById(target.Id), RivalBase.Greenhouse), Is.True);
        }

        [Test]
        public void AShieldStopsADrone_UntilTheReactorIsDown()
        {
            MarsColony colony = Colony();
            colony.MeetEverybody();
            colony.AddModule(new ModuleInstance("pad", ModuleCatalog.DronePadT1));
            colony.Resources.Add(ResourceKind.Power, 50);
            colony.Resources.Add(ResourceKind.Materials, 200);
            Assert.That(colony.BuyKit("c1"), Is.Null);
            Rival target = colony.RivalById(RivalIds.Tianlong);
            target.Strength = 6;
            Assert.That(colony.TakeOff(), Is.Null);
            colony.Fly(.1, System.Math.Cos(target.Angle) * target.Distance, System.Math.Sin(target.Angle) * target.Distance, 0);
            colony.Strike(target.Id, 0, 2, RivalBase.Greenhouse);
            Assert.That(target.Strength, Is.EqualTo(6));
            Assert.That(colony.IsDown(target, RivalBase.Greenhouse), Is.False);
            target.Down[RivalBase.Reactor] = MarsColony.WreckRepairSols;
            Assert.That(colony.HasShield(target), Is.False);
        }

        [Test]
        public void WreckedBuildings_StayDownUntilTheyAreRepaired_OneAtATime()
        {
            MarsColony colony = Colony();
            colony.MeetEverybody();
            Rival target = colony.RivalById(RivalIds.Tianlong);
            target.Down[RivalBase.Greenhouse] = 2;
            target.Down[RivalBase.Institute] = 2;
            Assert.That(colony.RepairedIn(target, RivalBase.Institute), Is.EqualTo(4));
            target.RevoltUntilSol = colony.Sol + 3;
            colony.Tick();
            Assert.That(target.Down[RivalBase.Greenhouse], Is.EqualTo(2), "nobody repairs in a revolt");
            target.RevoltUntilSol = 0;
            colony.Tick();
            colony.Tick();
            Assert.That(colony.IsDown(target, RivalBase.Greenhouse), Is.False);
            Assert.That(colony.IsDown(target, RivalBase.Institute), Is.True);
        }

        [Test]
        public void WhoeverYouHelp_SendsSomethingBack_OrCanBeAskedTo()
        {
            MarsColony colony = Colony();
            colony.MeetEverybody();
            Rival friend = colony.RivalById(RivalIds.Tianlong);
            friend.Relation = 30;
            friend.Character = Character.Shrewd;
            int thanked = 0;
            for (int i = 0; i < 30; i++)
            {
                friend.Unreturned = friend.ThanksSol = 0;
                friend.NeedKind = (int)ResourceKind.Food;
                friend.NeedAmount = 1;
                friend.NeedUntilSol = colony.Sol + 5;
                colony.Resources.Add(ResourceKind.Food, 5);
                Assert.That(colony.SendWhatTheyNeed(friend.Id), Is.Null);
                if (friend.ThanksSol > 0) thanked++;
            }
            Assert.That(thanked, Is.InRange(3, 20), "a shrewd one rarely gives");
            friend.ThanksSol = colony.Sol + 1;
            Assert.That(colony.Tick().News.Any(n => n.Kind == "thanks"), Is.True);
            Assert.That(friend.Unreturned, Is.EqualTo(0));
            friend.Unreturned = MarsColony.EnoughFavours - 1;
            friend.ThanksSol = 0;
            friend.NeedAmount = 1;
            friend.NeedUntilSol = colony.Sol + 5;
            colony.Resources.Add(ResourceKind.Food, 5);
            Assert.That(colony.SendWhatTheyNeed(friend.Id), Is.Null);
            Assert.That(friend.ThanksSol, Is.GreaterThan(0), "nobody takes for ever");
        }

        [Test]
        public void PeopleJudgeYou_ByHowTheyLive_AndLikeATreat()
        {
            MarsColony colony = Colony();
            for (int i = 0; i < 4; i++) colony.AddCrew(new CrewMember("p" + i, "P" + i, 3));
            colony.Resources.Consume(ResourceKind.Food, 9999);
            double before = colony.Approval;
            for (int i = 0; i < 5; i++) colony.Tick();
            Assert.That(colony.Approval, Is.LessThan(before));
            Assert.That(colony.Complaints.Select(c => c.Key), Has.Some.Contains("food"));
            before = colony.Approval;
            colony.Keep("champagne");
            colony.Keep("fireopal");
            Assert.That(colony.ShareWithPeople("fireopal"), Is.Not.Null);
            Assert.That(colony.ShareWithPeople("champagne"), Is.Null);
            Assert.That(colony.Approval, Is.GreaterThan(before));
        }

        [Test]
        public void ALuxury_SellsForMore_WhereTheyLoveIt()
        {
            MarsColony colony = ColonyWithFriend(out Rival friend);
            colony.Keep("habano");
            double loved = MarsColony.SellingPrice(friend, "habano");
            Assert.That(loved, Is.GreaterThan(MarsColony.SellingPrice(friend, "sherry25")));
            Assert.That(colony.SellLuxury(friend.Id, "habano"), Is.Null);
            Assert.That(colony.Luxuries, Is.Empty);
        }

        [Test]
        public void ATrade_NeverLeavesThemPoorer_AndTheyKeepWhatTheyNeed()
        {
            MarsColony colony = ColonyWithFriend(out Rival friend);
            friend.Stores = 50;
            Assert.That(colony.Trade(friend.Id, 0), Is.Null);
            Assert.That(friend.Stores, Is.GreaterThanOrEqualTo(50));
            friend.Stores = 20;
            friend.NextTradeSol = 0;
            Assert.That(colony.Trade(friend.Id, 0), Does.Contain("none to spare"));
        }

        [Test]
        public void TheHopper_BringsGuardsToAFriend_InTwoSols()
        {
            MarsColony colony = ColonyWithFriend(out Rival friend);
            colony.SetVehicle(VehicleTier.Lander);
            colony.Resources.Add(ResourceKind.Fuel, 100);
            CrewMember guard = new CrewMember("g1", "Guard", 3);
            colony.AddCrew(guard);
            guard.SetStandingOrder(StandingOrder.Guard);
            friend.DistressUntilSol = colony.Sol + 9;
            Assert.That(colony.SendMission(friend.Id, MissionKind.Relief, new[] { "g1" }), Is.Null);
            Assert.That(colony.Missions[0].ByHopper, Is.True);
            Assert.That(colony.Missions[0].ReturnSol, Is.EqualTo(colony.Sol + 2));
            Assert.That(colony.CanDropOff(new[] { "g1" }), Is.False, "it is away");
        }

        private static MarsColony ColonyWithFriend(out Rival friend)
        {
            MarsColony colony = Colony();
            colony.MeetEverybody();
            colony.Resources.Add(ResourceKind.Materials, 200);
            friend = colony.RivalById(RivalIds.Tianlong);
            friend.Relation = 10;
            friend.Stood = friend.Trading = true;
            friend.Character = Character.Honest;
            return colony;
        }

        private static double WarmthOfSending(MarsColony colony, Rival friend, string item)
        {
            colony.Keep(item);
            friend.NextGiftSol = 0;
            friend.Relation = 10;
            Assert.That(colony.SendLuxury(friend.Id, item), Is.Null);
            return friend.Relation - 10;
        }

        [Test]
        public void TheRightLuxury_MeansMoreThanTheWrongOne()
        {
            MarsColony colony = ColonyWithFriend(out Rival friend);
            double loved = WarmthOfSending(colony, friend, "habano");
            double wine = WarmthOfSending(colony, friend, "brunello");
            double other = WarmthOfSending(colony, friend, "sherry25");
            double theirOwn = WarmthOfSending(colony, friend, "bigred");
            Assert.That(loved, Is.GreaterThan(wine));
            Assert.That(wine, Is.GreaterThan(other));
            Assert.That(other, Is.GreaterThan(theirOwn));
            Assert.That(WarmthOfSending(colony, friend, "habano*"), Is.GreaterThan(loved), "engraved");
        }

        [Test]
        public void Luxuries_AreFew_AndCanBeBoughtSwappedMadeAndSaved()
        {
            MarsColony colony = ColonyWithFriend(out Rival friend);
            colony.SettleRegion(new SeededRandom(5));
            Assert.That(colony.Luxuries.Count, Is.EqualTo(3), "a few came down with you");
            Assert.That(friend.Cellar.Count, Is.EqualTo(3));
            string theirs = friend.Cellar[0];
            Assert.That(colony.BuyLuxury(friend.Id, theirs), Is.Null);
            Assert.That(friend.Cellar.Count, Is.EqualTo(2));
            Assert.That(colony.BuyLuxury(friend.Id, theirs), Is.Not.Null, "there was only the one");
            colony.Keep("horsdage");
            Assert.That(colony.SwapLuxury(friend.Id, "horsdage", friend.Cellar[0]), Is.Null);

            MarsColony saved = ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(1)), out _);
            Assert.That(saved.Luxuries, Is.EqualTo(colony.Luxuries));
            Assert.That(saved.EverOwned, Does.Contain("horsdage"));
            Assert.That(saved.RivalById(friend.Id).Cellar, Is.EqualTo(friend.Cellar));
        }

        [Test]
        public void APeacePipe_GetsThrough_WhenNothingElseDoes()
        {
            MarsColony colony = ColonyWithFriend(out Rival foe);
            foe.Relation = -70;
            foe.AtWar = true;
            colony.Keep("barolo");
            colony.Keep("peacepipe");
            Assert.That(colony.SendLuxury(foe.Id, "barolo"), Does.Contain("war"));
            Assert.That(colony.SendLuxury(foe.Id, "peacepipe"), Is.Null);
            Assert.That(foe.Relation, Is.GreaterThan(-50));
            Assert.That(foe.ListensUntilSol, Is.GreaterThan(colony.Sol));
        }

        [Test]
        public void ADiscovery_OrAPerson_IsAGreatGift()
        {
            MarsColony colony = ColonyWithFriend(out Rival friend);
            Assert.That(colony.ShareDiscovery(friend.Id, Science.Glass), Is.Not.Null, "nothing to teach yet");
            colony.RestoreScience(null, new[] { (int)Science.Steel });
            Assert.That(colony.ShareDiscovery(friend.Id, colony.CanTeach(friend).First()), Is.Null);
            Assert.That(colony.CanTeach(friend), Is.Empty);
            friend.NextGiftSol = 0;
            for (int i = 0; i < 6; i++) colony.AddCrew(new CrewMember("spare" + i, "Spare " + i, 3));
            int people = colony.People.Count();
            Assert.That(colony.SendPerson(friend.Id), Is.Null);
            Assert.That(colony.People.Count(), Is.EqualTo(people - 1));
            Assert.That(friend.Relation, Is.GreaterThan(45));
        }

        [Test]
        public void Lessons_ReachPeopleAtOurOutposts_ButNotPrisoners()
        {
            MarsColony colony = Region(3);
            colony.Resources.SetCap(ResourceKind.Materials, 900);
            colony.Resources.Add(ResourceKind.Materials, 900);
            foreach (string id in new[] { "miner", "taken" }) colony.AddCrew(new CrewMember(id, id, 3));
            CrewMember member = colony.CrewById("miner");
            member.AssignTo(AssignmentKind.Outpost);
            Assert.That(colony.TeachTalent(member.Id, Talent.Tracking), Is.Null);
            CrewMember prisoner = colony.CrewById("taken");
            prisoner.AssignTo(AssignmentKind.Captive);
            Assert.That(colony.WhyNoLesson(prisoner), Is.Not.Null);
        }

        [Test]
        public void WhoTalks_IsUpToYou()
        {
            MarsColony colony = Region(3);
            colony.MeetEverybody();
            colony.Resources.SetCap(ResourceKind.Fuel, 200);
            colony.Resources.Add(ResourceKind.Fuel, 100);
            colony.AddCrew(new CrewMember("best", "Best", 5));
            CrewMember picked = new CrewMember("picked", "Picked", 1);
            colony.AddCrew(picked);
            Assert.That(colony.Diplomat.Id, Is.Not.EqualTo("picked"));
            Assert.That(colony.SendDiplomat("aurora", "picked"), Is.Null);
            Assert.That(picked.Assignment, Is.EqualTo(AssignmentKind.Mission));
        }

        [Test]
        public void Dealings_AreSaved()
        {
            MarsColony colony = Colony();
            Rival tianlong = colony.RivalById(RivalIds.Tianlong);
            KeepADeal(colony, tianlong);
            Talk(colony, tianlong);
            tianlong.Blame = 1.5;
            SeededRandom rng = new SeededRandom(1);
            Rival saved = ColonySerializer.Restore(ColonySerializer.Capture(colony, rng), out _).RivalById(tianlong.Id);
            Assert.That(saved.Deals, Is.EqualTo(1));
            Assert.That(saved.Blame, Is.EqualTo(1.5));
            Assert.That(saved.Terms.GiveAmount, Is.EqualTo(tianlong.Terms.GiveAmount));
            Assert.That(saved.Terms.UntilSol, Is.EqualTo(tianlong.Terms.UntilSol));
        }
    }
}
