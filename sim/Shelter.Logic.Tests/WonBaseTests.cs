using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Content;
using Shelter.Logic.Outposts;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>What becomes of a colony you took over, extra neighbours, and who works where.</summary>
    public class WonBaseTests
    {
        private static MarsColony WithNeighbours(int seed = 1)
        {
            MarsColony colony = new MarsColony(new SeededRandom(seed));
            colony.AddModule(new ModuleInstance("depot", ModuleCatalog.Find(ModuleType.StorageDepot, 1)));
            colony.AddLandingParty();
            colony.StartConflict(new SeededRandom(seed + 1));
            colony.SettleRegion(new SeededRandom(seed + 3));
            colony.MeetEverybody();
            return colony;
        }

        private static OutpostInstance Joined(MarsColony colony, string id)
        {
            Rival rival = colony.RivalById(id);
            rival.Peak = 6;
            rival.PleaUntilSol = colony.Sol + 5;
            Assert.That(colony.LetThemJoin(id), Is.Null);
            return colony.Outposts.Single(o => o.SiteId == id);
        }

        [Test]
        public void AJoinedBase_KeepsItsBuildings_AndEachMakesSomething()
        {
            MarsColony colony = WithNeighbours();
            string[] before = RivalBase.BuildingsWith(6).ToArray();
            OutpostInstance home = Joined(colony, "aurora");
            Assert.That(colony.BuildingsAt(home).Select(b => b.Place.Name), Is.EquivalentTo(before));
            Assert.That(colony.BuildingsAt(home).All(b => b.Works), Is.True, "their people stayed");
            Assert.That(home.OpenSlots, Is.EqualTo(0));
            foreach (ResourceKind kind in new[] { ResourceKind.Food, ResourceKind.Fuel, ResourceKind.Materials })
                Assert.That(colony.MakesNow(home, kind), Is.GreaterThan(0.0));
        }

        [Test]
        public void SavedAndLoaded_ItIsTheSameBase_AndAnOldSaveGetsOne()
        {
            MarsColony colony = WithNeighbours();
            OutpostInstance home = Joined(colony, "aurora");
            ColonySnapshot snap = ColonySerializer.Capture(colony, new SeededRandom(1));
            OutpostInstance loaded = ColonySerializer.Restore(snap, out _).Outposts.Single();
            Assert.That(loaded.Size, Is.EqualTo(home.Size));
            Assert.That(loaded.Locals, Is.EqualTo(home.Locals));
            snap.Outposts[0].Size = snap.Outposts[0].Locals = 0;
            MarsColony old = ColonySerializer.Restore(snap, out _);
            Assert.That(old.BuildingsAt(old.Outposts.Single()).Count(b => b.NeedsWorker && b.Works), Is.EqualTo(4));
        }

        [Test]
        public void AfterAWar_TheirPeopleComeBackOneByOne()
        {
            MarsColony colony = WithNeighbours();
            OutpostInstance home = Joined(colony, "aurora");
            home.Locals = 1;
            Assert.That(colony.BuildingsAt(home).Count(b => b.NeedsWorker && b.Works), Is.EqualTo(1));
            for (int sol = 0; sol < 60 && !home.Silent; sol++) colony.Tick();
            Assert.That(home.Locals, Is.GreaterThan(1));
        }

        private static void Finish(MarsColony colony, OutpostInstance home, string what)
        {
            colony.Resources.Add(ResourceKind.Materials, 1000);
            Assert.That(colony.BuildAt(home.Id, what), Is.Null, what);
            for (int sol = 0; sol < 40 && home.Work != null; sol++)
            {
                home.Silent = false;
                colony.Resources.Add(ResourceKind.Food, 100);
                colony.Resources.Add(ResourceKind.LifeSupport, 100);
                colony.Tick();
            }
            Assert.That(home.Added, Does.Contain(what));
        }

        private static MarsColony WithRoom()
        {
            MarsColony colony = WithNeighbours();
            for (int i = 0; i < 3; i++) colony.AddModule(new ModuleInstance("big" + i, ModuleCatalog.Find(ModuleType.StorageDepot, 3)));
            return colony;
        }

        [Test]
        public void AtACapturedColony_YouCanBuild_AndItIsKept()
        {
            MarsColony colony = WithRoom();
            OutpostInstance home = Joined(colony, "aurora");
            int beds = colony.CrewCapacity;
            foreach (string what in colony.OffersAt(home).Select(w => w.Name).ToList()) Finish(colony, home, what);
            Assert.That(colony.OffersAt(home), Is.Empty);
            Assert.That(colony.HasRail(home), Is.True);
            Assert.That(colony.CrewCapacity, Is.EqualTo(beds + 4));
            Assert.That(colony.BuildingsAt(home).Any(b => b.Place.Name == RivalBase.Wall && b.Works), Is.True);
            OutpostInstance loaded = ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(1)), out _).Outposts.Single();
            Assert.That(loaded.Added, Is.EqualTo(home.Added));
        }

        [Test]
        public void ACapturedColony_IsPaidForFromYourStores()
        {
            MarsColony colony = WithRoom();
            OutpostInstance home = Joined(colony, "aurora");
            Assert.That(colony.UsedAt(home, ResourceKind.Power), Is.GreaterThan(5.0));
            Assert.That(colony.UsedAt(home, ResourceKind.Food), Is.EqualTo(4.0));
            var lines = Shelter.Logic.Presentation.ResourceLedger.For(colony, ResourceKind.Power);
            Assert.That(lines.Any(l => l.PerSol < 0 && l.Label.Contains("uses")), Is.True);
        }

        [Test]
        public void ByRail_GuardsAtBothEndsHelpEachOther()
        {
            MarsColony colony = WithRoom();
            OutpostInstance home = Joined(colony, "aurora");
            CrewMember guard = colony.LivingCrew.First();
            colony.GiveOrder(guard.Id, StandingOrder.Guard);
            Assert.That(colony.SendGuard(guard.Id, home.Id), Is.Null);
            Assert.That(colony.Defenders(), Does.Not.Contain(guard), "too far to get back");
            home.Added.Add(RivalBase.Rail);
            Assert.That(colony.Defenders(), Does.Contain(guard));
        }

        [Test]
        public void FromACapturedColony_YouReachFurther_AndByRailWithoutFuel()
        {
            MarsColony colony = WithRoom();
            Assert.That(colony.Map.Sites.Any(s => colony.IsNearWonBase(s)), Is.False);
            OutpostInstance home = Joined(colony, "aurora");
            var near = colony.Map.Sites.Where(s => colony.IsNearWonBase(s) && !s.RequiresFlight && !MarsColony.IsWalk(s)).ToList();
            Assert.That(near, Is.Not.Empty);
            near[0].Detect();
            string[] team = { colony.LivingCrew.First().Id };
            Finish(colony, home, RivalBase.Rail);
            TripPlan plan = colony.PlanTrip(near[0].Id, team);
            Assert.That(plan.Refusal, Is.Null);
            Assert.That(plan.Way, Is.EqualTo(TripWay.Rail));
            Assert.That(plan.Fuel, Is.EqualTo(0.0));
        }

        [Test]
        public void MoreColonies_CanJoinAGameUnderWay()
        {
            MarsColony colony = WithNeighbours();
            int invited = 0;
            while (colony.InviteColony() == null) invited++;
            Assert.That(colony.Neighbours, Is.EqualTo(MarsColony.MostNeighbours));
            Assert.That(invited, Is.GreaterThan(0));
            int known = colony.Rivals.Count;
            for (int sol = 0; sol < 4; sol++) colony.Tick();
            Assert.That(colony.Rivals.Count, Is.GreaterThanOrEqualTo(known + invited));
            Assert.That(colony.Rivals.Select(r => r.Id), Is.Unique);
            Assert.That(colony.Rivals.All(r => r.Cellar.Count > 0), Is.True);
        }

        [Test]
        public void SparePeople_LeaveUpkeep_WhenAPostOpens()
        {
            MarsColony colony = new MarsColony(new SeededRandom(4));
            for (int i = 0; i < 9; i++)
            {
                CrewMember member = new CrewMember("p" + i, "P" + i, 3);
                colony.AddCrew(member);
                member.AssignTo(AssignmentKind.Maintenance);
            }
            colony.AddModule(new ModuleInstance("clinic", ModuleCatalog.Find(ModuleType.Infirmary, 1)));
            colony.AddModule(new ModuleInstance("green", ModuleCatalog.Find(ModuleType.Greenhouse, 1)));
            colony.AddModule(new ModuleInstance("shop", ModuleCatalog.Find(ModuleType.Workshop, 1)));
            colony.Tick();
            foreach (ModuleInstance module in colony.Modules)
                Assert.That(module.AssignedCrewIds.Count, Is.EqualTo(module.Definition.CrewSlots), module.Id);
        }

        [Test]
        public void SomebodyAtAMine_CanBeBroughtHome()
        {
            MarsColony colony = new MarsColony(new SeededRandom(4));
            for (int i = 0; i < 4; i++) colony.AddCrew(new CrewMember("p" + i, "P" + i, 3));
            colony.AddOutpost(new OutpostInstance("mine", OutpostCatalog.OreMine));
            colony.AssignCrewToOutpost("p0", "mine");
            Assert.That(colony.BringHome("p0"), Is.Null);
            Assert.That(colony.Outposts[0].AssignedCrewIds, Is.Empty);
            colony.Tick();
            Assert.That(colony.CrewById("p0").Assignment, Is.Not.EqualTo(AssignmentKind.Outpost));
            Assert.That(colony.BringHome("p0"), Is.Not.Null);
        }

        [Test]
        public void SomebodyPostedByHand_WhoLostTheirPost_IsPutToWork()
        {
            MarsColony colony = new MarsColony(new SeededRandom(4));
            for (int i = 0; i < 4; i++) colony.AddCrew(new CrewMember("p" + i, "P" + i, 3));
            colony.AddModule(new ModuleInstance("green", ModuleCatalog.Find(ModuleType.Greenhouse, 1)));
            CrewMember lost = colony.CrewById("p0");
            lost.SetStandingOrder(StandingOrder.Manual);
            colony.Tick();
            Assert.That(lost.Assignment, Is.Not.EqualTo(AssignmentKind.Idle));
        }
    }
}
