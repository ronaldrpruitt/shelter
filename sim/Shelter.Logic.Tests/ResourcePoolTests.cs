using NUnit.Framework;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class ResourcePoolTests
    {
        [Test]
        public void Add_ClampsToCapacity_AndReportsWaste()
        {
            ResourcePool pool = new ResourcePool();
            pool.SetCap(ResourceKind.Power, 10.0);

            double wasted = pool.Add(ResourceKind.Power, 25.0);

            Assert.That(pool.AmountOf(ResourceKind.Power), Is.EqualTo(10.0));
            Assert.That(wasted, Is.EqualTo(15.0), "Over-production must be reported, not silently dropped.");
        }

        [Test]
        public void Consume_NeverGoesNegative_AndReturnsShortfall()
        {
            ResourcePool pool = new ResourcePool();
            pool.SetCap(ResourceKind.Food, 100.0);
            pool.Add(ResourceKind.Food, 4.0);

            double shortfall = pool.Consume(ResourceKind.Food, 10.0);

            Assert.That(pool.AmountOf(ResourceKind.Food), Is.EqualTo(0.0),
                "Stores clamp at zero; unmet demand is a consequence, not a negative balance.");
            Assert.That(shortfall, Is.EqualTo(6.0));
        }

        [Test]
        public void LoweringCap_SpillsExcess()
        {
            ResourcePool pool = new ResourcePool();
            pool.SetCap(ResourceKind.Materials, 100.0);
            pool.Add(ResourceKind.Materials, 90.0);

            pool.SetCap(ResourceKind.Materials, 50.0);

            Assert.That(pool.AmountOf(ResourceKind.Materials), Is.EqualTo(50.0));
        }

        [Test]
        public void RaisingACap_IsTheProgressionBeat()
        {
            // GAME-PLAN.md §3: "Discoveries raise CAPS, not income."
            ResourcePool pool = new ResourcePool();
            pool.SetCap(ResourceKind.LifeSupport, 40.0);
            pool.Add(ResourceKind.LifeSupport, 40.0);
            Assert.That(pool.FractionOf(ResourceKind.LifeSupport), Is.EqualTo(1.0));

            pool.RaiseCap(ResourceKind.LifeSupport, 60.0);   // an ice mine comes online

            Assert.That(pool.CapOf(ResourceKind.LifeSupport), Is.EqualTo(100.0));
            Assert.That(pool.FractionOf(ResourceKind.LifeSupport), Is.EqualTo(0.4),
                "The colony stops being cramped the moment capacity opens up.");
        }
    }
}
