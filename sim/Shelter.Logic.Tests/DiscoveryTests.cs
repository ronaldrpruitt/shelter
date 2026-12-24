using System;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Persistence;
using Shelter.Logic.Presentation;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>Finds, the lab that studies them, and what each breakthrough changes.</summary>
    public class DiscoveryTests
    {
        private SeededRandom _rng;
        private MarsColony Colony(int seed = 5, bool lab = true)
        {
            _rng = new SeededRandom(seed); MarsColony c = new MarsColony(_rng, MapGenerator.Generate(new SeededRandom(6), LandingSites.UtopiaPlanitia));
            foreach ((string id, ModuleDefinition d) in new[] { ("hab1", ModuleCatalog.HabitatT1), ("ls1", ModuleCatalog.LifeSupportT1), ("gen1", ModuleCatalog.GeneratorT2), ("store", ModuleCatalog.StorageDepotT2), ("fuel", ModuleCatalog.FuelPlantT1), ("shop", ModuleCatalog.WorkshopT1), ("gh", ModuleCatalog.GreenhouseT1) }) c.AddModule(new ModuleInstance(id, d));
            if (lab) c.AddModule(new ModuleInstance("lab", ModuleCatalog.LaboratoryT1));
            c.AddLandingParty(); c.StartConflict(new SeededRandom(5)); c.MeetEverybody(); foreach (Rival r in c.Rivals) r.NextRaidSol = 99999; c.NextSaboteurSol = c.NextFlareSol = c.NextStrikeSol = c.NextQuakeSol = 99999; Fill(c); return c;
        }
        private static void Fill(MarsColony c) { foreach (ResourceKind k in ResourcePool.AllKinds) c.Resources.Add(k, 9000); }
        private static void Know(MarsColony c, params Science[] s) { c.RestoreScience(null, s.Select(q => (int)q)); }

        [Test] public void Trips_BringFindsHome_AndAStrangeBoxAlwaysHoldsOne()
        {
            int ice = 0; for (int s = 1; s <= 24; s++)
            {
                foreach (MapSiteKind kind in new[] { MapSiteKind.IceDeposit, MapSiteKind.Box })
                {
                    MarsColony c = Colony(s); c.SetVehicle(Shelter.Logic.Vehicles.VehicleTier.Rover); MapSite at = c.Map.Sites.Where(q => q.Kind == kind).OrderBy(q => q.Ring).FirstOrDefault(); if (at == null) continue;
                    c.SetTesting(true); at.Detect(); c.AddExpedition(new Expedition { SiteId = at.Id, CrewIds = new System.Collections.Generic.List<string> { "c4" }, GuardIds = new System.Collections.Generic.List<string>(), Phase = ExpeditionPhase.Homebound, DueSol = c.Sol, LegSols = 1, Haul = new System.Collections.Generic.Dictionary<ResourceKind, double>(), Injured = new System.Collections.Generic.List<string>() });
                    TickReport r = c.Tick(); int got = c.Finds.Count + c.Breakthroughs.Count; Assert.That(got, Is.LessThanOrEqualTo(1));
                    if (kind == MapSiteKind.Box) { Assert.That(got, Is.EqualTo(1)); Assert.That(c.Knows(Science.Unknown)); }
                    else if (got == 1) { ice++; Assert.That(r.TripsHome[0].Found.Any(f => f.Contains("brought back"))); Assert.That(c.Breakthroughs.Concat(c.Finds).All(q => q == Science.Fusion || q == Science.Salts || q == Science.Biology)); }
                }
            }
            Assert.That(ice, Is.InRange(3, 22));
        }

        [Test] public void TheLab_StudiesByItself_AndPeopleMakeItFaster()
        {
            int Sols(bool lab, bool people) { MarsColony c = Colony(5, lab); c.RestoreScience(new[] { 0 }, null); c.AutopilotEnabled = false; if (people) foreach (string id in new[] { "c4", "c5" }) c.AssignCrewToModule(id, "lab"); for (int i = 1; i <= 40; i++) { Fill(c); if (c.Tick().News.Any(n => n.Kind == "science")) return i; } return 99; }
            int alone = Sols(true, false), staffed = Sols(true, true); Assert.That(Sols(false, false), Is.EqualTo(99)); Assert.That(alone, Is.InRange(14, 18)); Assert.That(staffed, Is.LessThan(alone / 2 + 1));
        }

        [Test] public void NothingNew_CanBeBuilt_BeforeItIsUnderstood()
        {
            foreach ((ModuleDefinition d, Science s) in new[] { (ModuleCatalog.ReactorT1, Science.Fusion), (ModuleCatalog.HeatWellT1, Science.Heat), (ModuleCatalog.ShieldT1, Science.Unknown) })
            {
                MarsColony c = Colony(); c.Tick(); Fill(c); Assert.That(c.QueueBuild(d, "x"), Is.Null); Know(c, s); Assert.That(c.QueueBuild(d, "x"), Is.Not.Null, d.DisplayName);
            }
            MarsColony g = Colony(); g.AddModule(new ModuleInstance("gun", ModuleCatalog.TurretT2)); g.AddModule(new ModuleInstance("pit", ModuleCatalog.QuarryT1)); g.Tick(); Fill(g); Assert.That(g.QueueUpgrade("gun", ModuleCatalog.TurretT3), Is.Null); Know(g, Science.Magnets); Assert.That(g.QueueUpgrade("gun", ModuleCatalog.TurretT3), Is.Not.Null);
        }

        [Test] public void AReactor_KeepsRunning_WhenThePanelsAreBuried()
        {
            double Made(bool reactor) { MarsColony c = Colony(); if (reactor) c.AddModule(new ModuleInstance("r", ModuleCatalog.ReactorT1)); c.Resources.Consume(ResourceKind.Power, 9000); for (int i = 0; i < 3; i++) { c.RestoreColonyState(Shelter.Logic.Mission.MissionPhase.Established, 1.0, 0, 0, 0, 0); c.Resources.Consume(ResourceKind.Power, 9000); c.Tick(); } return c.Tick().Produced.TryGetValue(ResourceKind.Power, out double p) ? p : 0; }
            Assert.That(Made(true) - Made(false), Is.EqualTo(85).Within(12));
        }

        [Test] public void EachBreakthrough_ChangesSomething()
        {
            MarsColony c = Colony(), k = Colony(); Know(k, Enumerable.Range(0, MarsColony.Sciences).Select(i => (Science)i).ToArray());
            Assert.That(k.PriceOf(ModuleCatalog.HabitatT3), Is.LessThan(c.PriceOf(ModuleCatalog.HabitatT3)));
            Assert.That(k.HealingRate, Is.EqualTo(c.HealingRate * 1.5)); Assert.That(k.SafeFromFlares); Assert.That(c.SafeFromFlares, Is.False); Assert.That(k.WaterLossPerSol, Is.LessThan(c.WaterLossPerSol)); Assert.That(k.DroneReach, Is.EqualTo(c.DroneReach + 2)); Assert.That(k.RaidWarning(k.Rivals[0]), Is.EqualTo(c.RaidWarning(c.Rivals[0]) + 4));
            Assert.That(k.YieldOf(k.ModuleById("gh"), ResourceKind.Food), Is.GreaterThan(c.YieldOf(c.ModuleById("gh"), ResourceKind.Food))); Assert.That(k.YieldOf(k.ModuleById("fuel"), ResourceKind.Fuel), Is.EqualTo(1.5));
            c.RestoreScience(new[] { (int)Science.Steel }, null); c.SetTesting(true); c.Tick(); Assert.That(c.ArmourTier, Is.EqualTo(MarsColony.MaxGear));
            Assert.That(k.Shielded, Is.False); k.AddModule(new ModuleInstance("sh", ModuleCatalog.ShieldT1)); Assert.That(k.Shielded); k.NextFlareSol = 99999; k.NextStrikeSol = k.Sol; Assert.That(k.Tick().News.Any(n => n.Text.Contains("burned up")));
        }

        [Test] public void Finds_SurviveSaving()
        {
            MarsColony c = Colony(); c.RestoreScience(new[] { 0, 5 }, new[] { 3 }); c.EmptyTrips = 1; Fill(c); c.Tick(); MarsColony d = ColonySerializer.Restore(ColonySerializer.Capture(c, _rng), out SeededRandom _);
            Assert.That(d.Finds, Is.EqualTo(c.Finds)); Assert.That(d.Knows(Science.Glass)); Assert.That(d.Studied, Is.EqualTo(c.Studied).And.GreaterThan(0)); Assert.That(d.EmptyTrips, Is.EqualTo(1));
        }

        [Test] public void TheLedger_AddsUp_WithNewScience()
        {
            MarsColony c = Colony(); Know(c, Science.Salts, Science.Fusion); c.AddModule(new ModuleInstance("r", ModuleCatalog.ReactorT1)); c.Tick();
            Assert.That(ResourceLedger.For(c, ResourceKind.Power).Single(l => l.Label == "Fusion Reactor").PerSol, Is.EqualTo(85)); Assert.That(ResourceLedger.For(c, ResourceKind.Fuel).First(l => l.PerSol > 0).PerSol, Is.GreaterThan(0));
        }
    }
}
