using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Map;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// The site-selection screen's data. This is the first real decision in the
    /// game, so it has to be legible AND honest — a comparison is only meaningful
    /// if the costs are as visible as the advantages.
    /// </summary>
    [TestFixture]
    public class SiteBriefingTests
    {
        [Test]
        public void EverySiteShowsARealWeakness()
        {
            // THE TEST THAT KEEPS IT A CHOICE. If a site ever reads well on every
            // line, it has stopped being an option and become the right answer.
            foreach (LandingSite site in LandingSites.All)
                Assert.That(SiteBriefing.ShowsARealCost(site), Is.True,
                    site.Name + " reads well on every line — that is not a choice.");
        }

        [Test]
        public void RatingsAreOrientedForThePlayer()
        {
            // Always "more is better", even for things where the underlying number
            // goes the other way. Dust and storms are inverted so a full bar always
            // means good news.
            var hellas = SiteBriefing.For(LandingSites.HellasPlanitia).ToList();
            var tharsis = SiteBriefing.For(LandingSites.TharsisMontes).ToList();

            int hellasAir = hellas.First(l => l.Label == "Clean air").Rating;
            int tharsisAir = tharsis.First(l => l.Label == "Clean air").Rating;
            Assert.That(tharsisAir, Is.GreaterThan(hellasAir),
                "The high dry flank should read BETTER on clean air than the dust trap.");
        }

        [Test]
        public void TheBriefingMatchesTheFiction()
        {
            var melas = SiteBriefing.For(LandingSites.VallesMarineris).ToList();
            Assert.That(melas.First(l => l.Label == "Ore richness").Verdict, Is.EqualTo("exceptional"));
            Assert.That(melas.First(l => l.Label == "Sunlight").Rating, Is.LessThanOrEqualTo(2),
                "Canyon walls shadow the panels.");
            Assert.That(melas.First(l => l.Label == "Resupply").Rating, Is.LessThanOrEqualTo(2),
                "Broken ground pushes the pods out.");

            var tharsis = SiteBriefing.For(LandingSites.TharsisMontes).ToList();
            Assert.That(tharsis.First(l => l.Label == "Sunlight").Verdict, Is.EqualTo("excellent"));
            Assert.That(tharsis.First(l => l.Label == "Water nearby").Rating, Is.LessThanOrEqualTo(2),
                "There is no ice up there.");
            Assert.That(tharsis.First(l => l.Label == "Landing safety").Rating, Is.LessThanOrEqualTo(2),
                "Thin air, hard landings.");
        }

        [Test]
        public void EverySiteIsBestAtSomething()
        {
            // The mirror of ShowsARealCost: a site nobody would ever pick is as bad
            // for the design as a site everybody picks.
            foreach (LandingSite site in LandingSites.All)
            {
                bool leads = SiteBriefing.For(site).Any(line =>
                    line.Rating == 4 && LandingSites.All
                        .Where(other => other.Id != site.Id)
                        .Any(other => SiteBriefing.For(other)
                            .First(l => l.Label == line.Label).Rating < 4));
                Assert.That(leads, Is.True,
                    site.Name + " leads on nothing — nobody would ever choose it.");
            }
        }

        [Test]
        public void LinesAreRenderable()
        {
            foreach (BriefingLine line in SiteBriefing.For(LandingSites.UtopiaPlanitia))
            {
                Assert.That(line.Label, Is.Not.Empty);
                Assert.That(line.Verdict, Is.Not.Empty);
                Assert.That(line.Bar.Length, Is.EqualTo(4));
                Assert.That(line.Rating, Is.InRange(1, 4));
            }
        }

        [Test]
        public void EverySiteCoversTheSameLines_SoTheyCompare()
        {
            var reference = SiteBriefing.For(LandingSites.UtopiaPlanitia).Select(l => l.Label).ToList();
            foreach (LandingSite site in LandingSites.All)
                Assert.That(SiteBriefing.For(site).Select(l => l.Label), Is.EqualTo(reference),
                    site.Name + " does not present the same lines — the columns would not line up.");
        }
    }
}
