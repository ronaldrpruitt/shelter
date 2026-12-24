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
using Shelter.Logic.Outposts;
using Shelter.Logic.Persistence;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Tests
{
    /// <summary>Trips that run themselves, new people, hazards, bases that go quiet, and flying the drone.</summary>
    [TestFixture]
    public class FrontierTests
    {
        private SeededRandom _rng;

        private MarsColony Colony(int seed = 5, LandingSite at = null)
        {
            _rng = new SeededRandom(seed);
            MarsColony c = new MarsColony(_rng, MapGenerator.Generate(new SeededRandom(seed + 1), at ?? LandingSites.UtopiaPlanitia));
            foreach ((string id, ModuleDefinition d) in new[] { ("hab1", ModuleCatalog.HabitatT1), ("ls1", ModuleCatalog.LifeSupportT1), ("gh1", ModuleCatalog.GreenhouseT1), ("gh2", ModuleCatalog.GreenhouseT1),
                ("shop", ModuleCatalog.WorkshopT1), ("store", ModuleCatalog.StorageDepotT1), ("fuel", ModuleCatalog.FuelPlantT1), ("gen1", ModuleCatalog.GeneratorT2), ("gen2", ModuleCatalog.GeneratorT2), ("gen3", ModuleCatalog.GeneratorT2), ("pad", ModuleCatalog.DronePadT1) })
                c.AddModule(new ModuleInstance(id, d));
            for (int i = 0; i < 8; i++) c.AddCrew(new CrewMember("c" + i, "P" + i, 3));
            foreach (ResourceKind k in ResourcePool.AllKinds) c.Resources.Add(k, 9000);
            c.SetVehicle(VehicleTier.Lander); c.StartConflict(new SeededRandom(seed)); c.MeetEverybody();
            c.NextFlareSol = c.NextStrikeSol = c.NextQuakeSol = c.NextAmbushSol = 9999; c.NextSaboteurSol = 9999;
            foreach (Rival r in c.Rivals) r.NextRaidSol = 9999;
            return c;
        }
        private static readonly string[] Two = { "c0", "c1" };

        private static MapSite Put(MarsColony c, MapSiteKind kind, int ring = 1)
        {
            MapSite s = new MapSite("x" + kind, "Test", ring, kind, 1.0, 40 * ring, 3); c.Map.Add(s); s.Detect(); return s;
        }
        private static DeploymentOutcome Trip(MarsColony c, MapSite s)
        {
            Assert.That(c.SendExpedition(s.Id, Two), Is.True);
            for (int i = 0; i < 6; i++) { TickReport r = c.Tick(); if (r.TripsHome.Count > 0) return r.TripsHome[0]; }
            return null;
        }
        private OutpostInstance Mine(MarsColony c, OutpostDefinition d = null)
        {
            MapSite s = Put(c, MapSiteKind.OreDeposit); s.Survey(); s.Exploit();
            OutpostInstance o = new OutpostInstance("mine", d ?? OutpostCatalog.OreMine) { SiteId = s.Id }; c.AddOutpost(o); c.AssignCrewToOutpost("c7", "mine"); return o;
        }

        // ------------------------------------------------------------- trips ---

        [Test] public void MostTrips_ComeHomeWithSomething_AndSomeComeHomeHurt()
        {
            int good = 0, hurt = 0, lost = 0;
            for (int seed = 0; seed < 80; seed++)
            {
                MarsColony c = Colony(seed); c.Resources.Consume(ResourceKind.Materials, 9000); c.Resources.Consume(ResourceKind.LifeSupport, 300);
                DeploymentOutcome o = Trip(c, Put(c, MapSiteKind.Wreck, 2));
                if (o.Banked.Values.Sum() > 0) good++; if (o.Injured.Count > 0) hurt++; if (o.Lost) lost++;
            }
            Assert.That(good, Is.GreaterThan(60)); Assert.That(hurt, Is.InRange(4, 24)); Assert.That(lost, Is.LessThan(4));
        }

        [Test] public void SeveralTeams_CanWalk_ButOnlyOneHasTheRover()
        {
            MarsColony c = Colony(); c.SetVehicle(VehicleTier.Rover); c.Resources.Add(ResourceKind.Fuel, 9000);
            MapSite Place(string id, int ring) { MapSite s = new MapSite(id, id, ring, MapSiteKind.Wreck, 1.0, 80, 3); c.Map.Add(s); s.Detect(); return s; }
            Place("near1", 1); Place("near2", 1); Place("far1", 3); Place("far2", 3);
            Assert.That(c.SendExpedition("near1", new[] { "c0" }), Is.True); Assert.That(c.SendExpedition("near2", new[] { "c1" }), Is.True);
            Assert.That(c.SendExpedition("far1", new[] { "c2" }), Is.True); Assert.That(c.SendExpedition("far2", new[] { "c3" }), Is.False, "the rover is out");
            Assert.That(c.SendExpedition("near1", new[] { "c3" }), Is.False, "somebody is there already");
            c = ColonySerializer.Restore(ColonySerializer.Capture(c, new SeededRandom(3)), out _);
            Assert.That(c.Expeditions.Count, Is.EqualTo(3));
            int home = 0; for (int i = 0; i < 6; i++) home += c.Tick().TripsHome.Count;
            Assert.That(home, Is.EqualTo(3)); Assert.That(c.Expeditions, Is.Empty);
        }

        [Test] public void NobodyIsOnTwoTeams()
        {
            MarsColony c = Colony(); foreach (string id in new[] { "a", "b" }) { MapSite s = new MapSite(id, id, 1, MapSiteKind.Wreck, 1.0, 80, 3); c.Map.Add(s); s.Detect(); }
            Assert.That(c.SendExpedition("a", new[] { "c0" }), Is.True); Assert.That(c.SendExpedition("b", new[] { "c0" }), Is.False);
        }

        [Test] public void ASecondWorker_DoublesAMine()
        {
            MarsColony c = Colony(); OutpostInstance o = Mine(c); double one = o.StaffingFraction;
            Assert.That(c.AssignCrewToOutpost("c6", "mine"), Is.True); Assert.That(o.StaffingFraction, Is.EqualTo(one * 2));
        }

        [Test] public void ACalledBackTeam_IsFreeAgain()
        {
            MarsColony c = Colony(); c.SetVehicle(VehicleTier.Rover); string to = Put(c, MapSiteKind.Wreck, 1).Id; c.SendExpedition(to, Two);
            Assert.That(c.RecallTrip(to), Is.Null); Assert.That(c.RecallTrip(to), Is.Not.Null);
            for (int i = 0; i < 3; i++) c.Tick();
            Assert.That(c.Expeditions, Is.Empty); Assert.That(c.CrewById("c0").Assignment, Is.Not.EqualTo(AssignmentKind.Deployment));
        }

        [Test] public void ALostColony_SendsPeopleHome_AndABoxIsNeverEmpty()
        {
            MarsColony c = Colony(); DeploymentOutcome o = Trip(c, Put(c, MapSiteKind.Settlement));
            Assert.That(o.Found.Count(f => f.Contains("alive")), Is.EqualTo(1)); Assert.That(c.LivingCrew.Count(), Is.EqualTo(8), "no beds yet"); Assert.That(c.Waiting, Is.EqualTo(3));
            c.AddModule(new ModuleInstance("hab2", ModuleCatalog.HabitatT1)); c.Tick(); Assert.That(c.LivingCrew.Count(), Is.EqualTo(11)); Assert.That(c.Waiting, Is.Zero);
            Assert.That(c.LivingCrew.Select(p => p.Name).Distinct().Count(), Is.EqualTo(11));
            for (int seed = 0; seed < 20; seed++) { c = Colony(seed); Assert.That(Trip(c, Put(c, MapSiteKind.Box)).Found, Is.Not.Empty); }
        }

        // ------------------------------------------------------------ people ---

        [Test] public void APrisoner_WorksAndMayChangeSides()
        {
            MarsColony c = Colony(); c.PrisonerOf = c.Rivals[0].Id; c.AddModule(new ModuleInstance("hab2", ModuleCatalog.HabitatT1));
            c.DecidePrisoner(PrisonerFate.Imprison); Assert.That(c.PrisonerOf, Is.Null); Assert.That(c.Prisoners.Count, Is.EqualTo(1)); Assert.That(ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out _).Prisoners.Count, Is.EqualTo(1));
            for (int i = 0; i < 600 && c.Prisoners.Count > 0; i++) { foreach (ResourceKind k in ResourcePool.AllKinds) c.Resources.Add(k, 9000); c.Tick(); } Assert.That(c.Prisoners, Is.Empty, "sooner or later they ask to stay");
        }

        [Test] public void ABeatenRival_LeavesItsBaseAndItsWorkers()
        {
            MarsColony c = null; Rival r = null; int beds = 0;
            for (int seed = 5; seed < 12 && r?.Beaten != true; seed++)
            {
                c = Colony(seed); foreach (string g in new[] { "c0", "c1", "c2", "c3" }) c.GiveOrder(g, StandingOrder.Guard); r = c.Rivals[0]; r.Strength = 1; beds = c.CrewCapacity;
                c.SendMission(r.Id, MissionKind.Assault, new[] { "c0", "c1", "c2", "c3" }); for (int k = 0; k < 8; k++) c.Tick();
            }
            Assert.That(r.Beaten, Is.True); Assert.That(c.Outposts.Any(o => o.SiteId == r.Id && o.Definition == OutpostCatalog.CapturedBase), Is.True);
            Assert.That(c.CrewCapacity, Is.GreaterThan(beds)); Assert.That(c.LivingCrew.Count(), Is.GreaterThan(8));
        }

        // ----------------------------------------------------------- hazards ---

        [Test] public void AFlare_IsForecast_BurnsPeopleOutside_AndNotPeopleUnderRock()
        {
            double Dose(Action<MarsColony> prepare, string who = "c0") { MarsColony c = Colony(); prepare(c); c.NextFlareSol = c.Sol + 4; TickReport r = c.Tick(); Assert.That(r.News.Any(n => n.Kind == "flare"), Is.True); double b = c.CrewById(who).CumulativeDoseMSv; for (int i = 0; i < 6; i++) c.Tick(); Assert.That(c.FlareLeft, Is.Zero); return c.CrewById(who).CumulativeDoseMSv - b; }
            double home = Dose(_ => { }), under = Dose(c => c.AddModule(new ModuleInstance("t", ModuleCatalog.TunnelsT1))), mine = Dose(c => Mine(c), "c7"), cave = Dose(c => Mine(c, OutpostCatalog.CaveColony), "c7");
            Assert.That(home, Is.GreaterThan(15)); Assert.That(under, Is.LessThan(5)); Assert.That(mine, Is.GreaterThan(home)); Assert.That(cave, Is.LessThan(mine / 3));
        }

        [Test] public void Meteors_EitherBreakSomething_OrOpenNewGround()
        {
            int broke = 0, dug = 0;
            for (int seed = 0; seed < 30; seed++) { MarsColony c = Colony(seed * 7919); int known = c.Map.Known.Count(); c.NextStrikeSol = 1; TickReport r = c.Tick(); Assert.That(r.News.Count(n => n.Kind == "meteor"), Is.EqualTo(1)); if (c.Map.Known.Count() > known) dug++; else broke++; }
            Assert.That(broke, Is.GreaterThan(4)); Assert.That(dug, Is.GreaterThan(8));
        }

        [Test] public void RoughCountry_IsHarderToBuildOn_AndHarderToAttack()
        {
            Assert.That(LandingSites.VallesMarineris.Defence, Is.GreaterThan(LandingSites.UtopiaPlanitia.Defence)); Assert.That(LandingSites.VallesMarineris.BuildEffort, Is.GreaterThan(1));
            int Wins(LandingSite at) { int won = 0; for (int seed = 0; seed < 60; seed++) { MarsColony c = Colony(seed, at); c.PendingRaid = new Raid { RivalId = c.Rivals[0].Id, Count = 4, Quality = 1 }; for (int i = 0; i < 3; i++) c.CrewById("c" + i).SetStandingOrder(StandingOrder.Guard); if (c.Tick().News.Any(n => n.Text.StartsWith("You beat"))) won++; } return won; }
            Assert.That(Wins(LandingSites.VallesMarineris), Is.GreaterThan(Wins(LandingSites.UtopiaPlanitia)));
        }

        [Test] public void TunnelsAreDugOnce()
        {
            MarsColony c = Colony(); Assert.That(c.QueueBuild(ModuleCatalog.TunnelsT1, "t1"), Is.Not.Null); c.Resources.Add(ResourceKind.Materials, 9000); Assert.That(c.QueueBuild(ModuleCatalog.TunnelsT1, "t2"), Is.Null);
        }

        // ------------------------------------------------------ going quiet ---

        [Test] public void AQuietBase_SendsNothing_AndDoesNotSayWhy()
        {
            MarsColony c = Colony(); OutpostInstance o = Mine(c); c.NextAmbushSol = 1; TickReport r = c.Tick();
            Assert.That(o.Silent, Is.True); Assert.That(o.TheirWorker, Is.True); Assert.That(o.Raiders, Is.Zero, "only a worker this early"); Assert.That(o.StaffingFraction, Is.Zero);
            Assert.That(r.News.Select(n => n.Text), Has.None.Contains("raider").IgnoreCase, "the player has to go and look");
            Assert.That(c.SendDrone(o.SiteId), Is.Null); c.Tick(); r = c.Tick(); Assert.That(o.Seen, Is.True); Assert.That(r.News.Any(n => n.Text.Contains("Send help")), Is.True);
        }

        [Test] public void Help_TakesABaseBack()
        {
            int back = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                MarsColony c = Colony(seed); OutpostInstance o = Mine(c); c.NextAmbushSol = 1; c.Tick();
                Assert.That(c.SendHelp("mine", new[] { "c0", "c1", "c2" }), Is.Null); for (int i = 0; i < 3; i++) c.Tick();
                Assert.That(c.Missions, Is.Empty); if (!o.Silent) back++;
            }
            Assert.That(back, Is.GreaterThan(13));
        }

        [Test] public void ATakenMine_StaysTaken_AndItsWorkerGetsHome()
        {
            MarsColony c = Colony(); OutpostInstance o = Mine(c); c.NextAmbushSol = 1;
            for (int i = 0; i < 40; i++) c.Tick();
            Assert.That(o.Silent, Is.True); Assert.That(o.Raiders, Is.InRange(1, 3)); Assert.That(o.Seen, Is.True);
            Assert.That(o.AssignedCrewIds, Is.Empty); Assert.That(c.CrewById("c7").Status, Is.Not.EqualTo(CrewStatus.Dead));
            Assert.That(c.AssignCrewToOutpost("c7", "mine"), Is.False, "nobody works under their guns");
        }

        [Test] public void APrisoner_CanBeAskedOnce_AndJoinsMoreOftenFromATroubledColony()
        {
            int Joined(bool struggling)
            {
                int yes = 0;
                for (int seed = 1; seed <= 60; seed++)
                {
                    MarsColony c = Colony(seed); c.AddModule(new ModuleInstance("spare", ModuleCatalog.HabitatT1)); c.AddModule(new ModuleInstance("spare2", ModuleCatalog.HabitatT1));
                    Rival from = c.Rivals[0]; if (struggling) from.Unrest = 60;
                    c.PrisonerOf = from.Id; c.DecidePrisoner(PrisonerFate.Recruit);
                    if (c.PrisonerOf == null) { yes++; Assert.That(c.Waiting, Is.EqualTo(1)); }
                    else Assert.That(c.DecidePrisoner(PrisonerFate.Recruit), Is.Null, "asked only once");
                }
                return yes;
            }
            Assert.That(Joined(true), Is.GreaterThan(Joined(false) + 10));
        }

        [Test] public void PeopleLeaveATroubledColony_OnlyWhenYouHaveABed()
        {
            int Came(bool struggling, bool beds)
            {
                int people = 0;
                for (int seed = 1; seed <= 12; seed++)
                {
                    MarsColony c = Colony(seed); if (beds) for (int i = 0; i < 3; i++) c.AddModule(new ModuleInstance("spare" + i, ModuleCatalog.HabitatT1));
                    int before = c.LivingCrew.Count();
                    for (int i = 0; i < 60; i++)
                    {
                        foreach (Rival r in c.Rivals) { r.Unrest = struggling ? 40 : 0; r.NextNeedSol = 99999; }
                        if (!beds) c.Waiting = c.FreeBunks;
                        foreach (ResourceKind k in new[] { ResourceKind.Food, ResourceKind.LifeSupport }) c.Resources.Add(k, 9000);
                        people += c.Tick().News.Count(n => n.Kind == "join" && n.Text.Contains("left"));
                    }
                }
                return people;
            }
            Assert.That(Came(true, true), Is.GreaterThan(6)); Assert.That(Came(false, true), Is.Zero); Assert.That(Came(true, false), Is.Zero);
        }

        [Test] public void WhatYouKnow_GetsOld_UntilSomebodyLooksAgain()
        {
            MarsColony c = Colony(); Rival r = c.Rivals[0]; r.KnownUntilSol = c.Sol + 2; c.Tick(); int seen = r.Strength;
            Assert.That(c.StrengthAsKnown(r), Is.EqualTo(seen)); r.KnownUntilSol = c.Sol; r.Strength = seen - 1;
            c = ColonySerializer.Restore(ColonySerializer.Capture(c, new SeededRandom(3)), out _); r = c.Rivals[0];
            Assert.That(c.StrengthAsKnown(r), Is.EqualTo(seen), "only what was last seen");
            r.KnownUntilSol = c.Sol + 5; Assert.That(c.StrengthAsKnown(r), Is.EqualTo(seen - 1));
        }

        [Test] public void ALoneWorker_IsTakenPrisoner_WithoutAFight()
        {
            MarsColony c = Colony(); OutpostInstance o = Mine(c); c.NextAmbushSol = 1; c.Tick();
            Assert.That(c.SendHelp("mine", Two), Is.Null); for (int i = 0; i < 3; i++) c.Tick();
            Assert.That(o.IsTaken, Is.False); Assert.That(o.Silent, Is.False); Assert.That(c.PrisonerOf, Is.Not.Null);
            Assert.That(Two.All(id => !c.CrewById(id).IsInjured), Is.True);
        }

        [Test] public void WithoutAWorker_TheyGetNothingOutOfIt()
        {
            MarsColony c = Colony(); OutpostInstance o = Mine(c); c.NextAmbushSol = 1; c.Tick();
            Rival holder = c.RivalById(o.RaidedBy);
            double Gain() { holder.Stores = 10; c.Tick(); return holder.Stores; }
            double withWorker = Gain(); o.Raiders = 2; o.TheirWorker = false;
            Assert.That(withWorker - Gain(), Is.EqualTo(6).Within(.01));
        }

        [Test] public void ATakenMine_ComesBack_WhenYouMakeATreaty()
        {
            MarsColony c = Colony(); OutpostInstance o = Mine(c); c.NextAmbushSol = 1;
            for (int i = 0; i < 10; i++) c.Tick();
            c.RivalById(o.RaidedBy).Trading = true; c.Tick();
            Assert.That(o.Silent, Is.False); Assert.That(o.Raiders, Is.Zero);
        }

        [Test] public void ACaveColony_IsNeverAmbushed_AndMakesPeopleTougher()
        {
            MarsColony c = Colony(); OutpostInstance o = Mine(c, OutpostCatalog.CaveColony); c.NextAmbushSol = 1; c.Tick(); Assert.That(o.Silent, Is.False);
            Assert.That(c.HasBasalt, Is.True); Assert.That(c.FighterFor(c.CrewById("c0"), 0, 0).MaxHp, Is.GreaterThan(Colony().FighterFor(c.CrewById("c0"), 0, 0).MaxHp)); Assert.That(c.WallFactor, Is.GreaterThan(1));
        }

        [Test] public void AllOfIt_SurvivesASave()
        {
            MarsColony c = Colony(); Mine(c); c.NextAmbushSol = 1; c.Tick(); c.Waiting = 2; c.FlareLeft = 1; c.SendHelp("mine", Two);
            MarsColony d = ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out _); OutpostInstance o = d.OutpostById("mine");
            Assert.That(o.Silent, Is.True); Assert.That(o.TheirWorker, Is.True); Assert.That(d.Waiting, Is.EqualTo(2)); Assert.That(d.FlareLeft, Is.EqualTo(1));
            Assert.That(d.NextAmbushSol, Is.EqualTo(c.NextAmbushSol)); Assert.That(d.Missions[0].Kind, Is.EqualTo(MissionKind.Defend)); Assert.That(d.Map.ById("find1").Kind, Is.EqualTo(MapSiteKind.Box));
        }

        // ------------------------------------------------------------ flying ---

        [Test] public void FlyingOverSomething_PutsItOnTheMap()
        {
            MarsColony c = Colony(); MapMarker m = MapPresenter.Layout(c).First(q => q.SiteId == "find4"); Assert.That(c.Map.ById("find4").IsKnown, Is.False);
            Assert.That(c.Map.Sweep(6, 99).Select(s => s.Id), Has.None.StartsWith("find"), "only a drone finds these");
            Assert.That(c.TakeOff(), Is.Null); Assert.That(c.Fly(.1, 0, 0, 1).Any(n => n.Kind == "find4"), Is.False);
            Assert.That(c.Fly(.1, m.X, m.Y, 1).Any(n => n.Kind == "find4" && n.Text.Contains("colony")), Is.True); Assert.That(c.Fly(.1, m.X, m.Y, 1), Is.Empty, "told once");
            MapMarker now = MapPresenter.Markers(c).First(q => q.SiteId == "find4"); Assert.That(now.X, Is.EqualTo(m.X).Within(1e-9));
        }

        [Test] public void TheBattery_IsTheLimit()
        {
            MarsColony c = Colony(); double power = c.Resources.AmountOf(ResourceKind.Power); c.TakeOff(); Assert.That(c.Resources.AmountOf(ResourceKind.Power), Is.LessThan(power));
            c.Fly(10, 0, 0, 1); Assert.That(c.Land(), Is.True); Assert.That(c.TakeOff(), Is.Not.Null, "charging"); c.Tick(); Assert.That(c.TakeOff(), Is.Null);
            for (int i = 0; i < 100; i++) c.Fly(1, .5, .1, 1); Assert.That(c.Flying.Down, Is.True); Assert.That(c.Land(), Is.False); c.Tick(); c.Tick(); Assert.That(c.TakeOff(), Is.Not.Null, "a new one takes time");
            for (int i = 0; i < 10; i++) c.Tick(); Assert.That(c.DronesReady, Is.EqualTo(1));
        }

        [Test] public void AHostileRival_ShootsBack()
        {
            MarsColony c = Colony(); Rival r = c.Rivals[0]; r.KnownUntilSol = 0; c.TakeOff(); double x = Math.Cos(r.Angle) * Rival.Near, y = Math.Sin(r.Angle) * Rival.Near;
            Assert.That(c.Fly(1, x, y, 1).Any(n => n.Kind == r.Id), Is.True); Assert.That(r.KnownUntilSol, Is.GreaterThan(c.Sol)); for (int i = 0; i < 12; i++) c.Fly(1, x, y, 1); Assert.That(c.Flying.Down, Is.True);
        }

        [Test] public void ATaggedSpot_StaysPut_AndBecomesASecondColony()
        {
            MarsColony c = Colony(); c.TakeOff(); (double x, double y) = (0, 0); string id = null;
            for (double a = 0; a < 6 && id == null; a += .3) { x = Math.Cos(a) * .37; y = Math.Sin(a) * .37; c.Fly(.1, x, y, 1); id = c.Tag(x, y, .1); }
            Assert.That(id, Is.Not.Null); Assert.That(c.Tag(x, y, .1), Is.Null, "one flag per place"); MapMarker m = MapPresenter.Markers(c).First(q => q.SiteId == id); Assert.That(m.X, Is.EqualTo(x).Within(.01)); Assert.That(m.Kind, Is.EqualTo(MapMarkerKind.Spot));
            c.Land(); MapSite s = c.Map.ById(id); Assert.That(c.QueueOutpost(id, OutpostCatalog.SecondColony, "two"), Is.Null, "somebody has to go there first");
            Trip(c, s); Assert.That(s.State, Is.EqualTo(MapSiteState.Surveyed)); int beds = c.CrewCapacity; Assert.That(c.QueueOutpost(id, OutpostCatalog.SecondColony, "two"), Is.Not.Null);
            for (int i = 0; i < 40; i++) c.Tick(); Assert.That(c.OutpostById("two"), Is.Not.Null); Assert.That(c.CrewCapacity, Is.EqualTo(beds + 6));
        }
    }
}
