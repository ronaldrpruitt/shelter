using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Conflict;
using Shelter.Logic.Content;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Persistence;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>Being nice to everybody does not keep everybody away.</summary>
    [TestFixture]
    public sealed class EnemyTests
    {
        private static MarsColony Colony(int seed)
        {
            SeededRandom dice = new SeededRandom(seed * 7919);
            MarsColony colony = new MarsColony(new SeededRandom(seed * 7919 + 1), MapGenerator.Generate(new SeededRandom(6), LandingSites.UtopiaPlanitia));
            ModuleDefinition[] buildings =
            {
                ModuleCatalog.HabitatT1, ModuleCatalog.HabitatT1, ModuleCatalog.LifeSupportT1,
                ModuleCatalog.GeneratorT2, ModuleCatalog.StorageDepotT1, ModuleCatalog.WorkshopT1,
            };
            for (int i = 0; i < buildings.Length; i++) colony.AddModule(new ModuleInstance("m" + i, buildings[i]));
            colony.AddLandingParty();
            colony.StartConflict(dice);
            colony.SettleRegion(dice);
            return colony;
        }

        private static TickReport Sol(MarsColony colony)
        {
            foreach (ResourceKind kind in ResourcePool.AllKinds) colony.Resources.Add(kind, 9000);
            return colony.Tick();
        }

        private static Rival Enemy(MarsColony colony)
        {
            colony.MeetEverybody();
            colony.NextEnemySol = colony.Sol + 1;
            foreach (Rival rival in colony.Rivals.Where(r => r.Grudge).ToList()) rival.Grudge = false;
            for (int i = 0; i < 3 && !colony.Rivals.Any(r => r.Grudge); i++)
            {
                foreach (Rival rival in colony.Rivals) rival.AtWar = false;
                colony.NextEnemySol = colony.Sol + 1;
                Sol(colony);
            }
            return colony.Rivals.First(r => r.Grudge);
        }

        [Test]
        public void SomebodyAlwaysAttacks_HoweverFriendlyYouAre()
        {
            List<int> firsts = new List<int>(), counts = new List<int>();
            for (int seed = 1; seed <= 16; seed++)
            {
                MarsColony colony = Colony(seed);
                int first = 0, raids = 0;
                for (int sol = 1; sol <= 240; sol++)
                {
                    // whoever can be talked to is kept content
                    foreach (Rival rival in colony.Rivals.Where(r => !r.Grudge && r.Relation < 10.0)) rival.Relation = 10.0;
                    Sol(colony);
                    if (colony.RivalById(colony.PendingRaid?.RivalId) == null) continue;
                    raids++;
                    if (first == 0) first = sol;
                }
                firsts.Add(first);
                counts.Add(raids);
            }
            TestContext.WriteLine("first " + string.Join(" ", firsts) + ", raids " + string.Join(" ", counts));
            Assert.That(firsts.Min(), Is.GreaterThan(55), "time to settle in first");
            Assert.That(firsts.Max(), Is.LessThan(150));
            Assert.That(counts.Min(), Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void WhoeverHatesYou_WantsNoDeals_UntilTheyHaveLostEnough()
        {
            MarsColony colony = Colony(3);
            Rival enemy = Enemy(colony);
            Assert.That(enemy.AtWar, Is.True);
            Assert.That(colony.WhyNoDiplomat(enemy), Does.Contain("nothing to do with you"));
            Assert.That(colony.Gift(enemy.Id), Does.Contain("nothing to do with you"));
            Assert.That(colony.WhyNotPropose(enemy), Does.Contain("nothing to do with you"));

            MarsColony saved = ColonySerializer.Restore(ColonySerializer.Capture(colony, new SeededRandom(1)), out _);
            Assert.That(saved.RivalById(enemy.Id).Grudge, Is.True);
            Assert.That(saved.NextEnemySol, Is.EqualTo(colony.NextEnemySol));

            enemy.Strength -= 1 + (int)(enemy.Peak * MarsColony.EnoughLost);
            Assert.That(Sol(colony).News.Any(n => n.Text.Contains("they would listen")), Is.True);
            Assert.That(enemy.Grudge, Is.False);
            Assert.That(colony.WhyNoDiplomat(enemy) ?? "", Does.Not.Contain("nothing to do with you"));
        }

        [Test]
        public void WhenEverybodyIsYourFriend_AnEnemyLands()
        {
            MarsColony colony = Colony(4);
            colony.MeetEverybody();
            foreach (Rival rival in colony.Rivals)
            {
                rival.Grudge = rival.AtWar = false;
                rival.Relation = 60.0;
                rival.Trading = true;
            }
            colony.NextEnemySol = colony.Sol + 1;
            bool hasLanded = false;
            for (int i = 0; i < 5; i++) hasLanded |= Sol(colony).News.Any(n => n.Kind == "hello" && n.Text.Contains("hate you already"));
            Assert.That(hasLanded, Is.True);
        }
    }
}
