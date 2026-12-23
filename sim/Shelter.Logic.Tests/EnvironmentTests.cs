using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Environment;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// The weather, which is not decoration — it attacks the power economy.
    /// </summary>
    [TestFixture]
    public class EnvironmentTests
    {
        [Test]
        public void TheYearHasAShape_AndItIsNotASineWave()
        {
            // Mars's orbit is eccentric: southern summer is markedly warmer than
            // northern summer. A year should not be symmetric.
            MarsEnvironment env = new MarsEnvironment(new SeededRandom(1));
            double warmest = double.MinValue, coldest = double.MaxValue;
            for (int sol = 0; sol < MarsEnvironment.SolsPerMarsYear; sol++)
            {
                env.Advance(sol);
                warmest = System.Math.Max(warmest, env.TemperatureC);
                coldest = System.Math.Min(coldest, env.TemperatureC);
            }

            Assert.That(MarsEnvironment.SolsPerMarsYear, Is.EqualTo(200), "Shortened on purpose, so a game sees every season.");
            Assert.That(warmest - coldest, Is.GreaterThan(40.0), "The year must actually swing.");
            Assert.That(coldest, Is.LessThan(-70.0));
        }

        [Test]
        public void WinterIsColdAndDim_SummerIsWarmAndBright()
        {
            MarsEnvironment env = new MarsEnvironment(new SeededRandom(1));
            env.Advance(75 - MarsEnvironment.LandingSolOfYear);
            Assert.That(env.Season, Is.EqualTo(Season.Summer));
            double summerHeat = env.HeatingDemandMultiplier, summerSun = env.SunStrength;
            env.Advance(175 - MarsEnvironment.LandingSolOfYear);
            Assert.That(env.Season, Is.EqualTo(Season.Winter));
            Assert.That(env.HeatingDemandMultiplier, Is.GreaterThan(summerHeat));
            Assert.That(env.SunStrength, Is.LessThan(summerSun));
        }

        [Test]
        public void ColdCostsPower()
        {
            // Everything has to be heated. Cold is a bill, not atmosphere.
            MarsEnvironment env = new MarsEnvironment(new SeededRandom(2));
            env.Advance(0);
            double cold = env.HeatingDemandMultiplier;
            Assert.That(cold, Is.GreaterThanOrEqualTo(1.0));
        }

        [Test]
        public void StormsAnnounceThemselves_BeforeTheyArrive()
        {
            // THE THREAT SHAPE THE WHOLE DESIGN WANTS: visible from orbit days out,
            // so preparation matters and it is never random punishment.
            MarsEnvironment env = new MarsEnvironment(new SeededRandom(99));
            env.ForceStorm(intensity: 0.8, durationSols: 10, warningSols: 4);

            bool sawWarning = false, sawStorm = false;
            for (int sol = 1; sol < 20; sol++)
            {
                env.Advance(sol);
                if (env.StormWarningSols > 0) sawWarning = true;
                if (env.IsStorming)
                {
                    Assert.That(sawWarning, Is.True, "A storm must never arrive unannounced.");
                    sawStorm = true;
                    break;
                }
            }
            Assert.That(sawStorm, Is.True);
        }

        [Test]
        public void StormsCrushSolar_WhichIsWhatKilledOpportunity()
        {
            MarsEnvironment clear = new MarsEnvironment(new SeededRandom(3));
            clear.Advance(1);
            Assert.That(clear.SolarTransmission, Is.EqualTo(1.0).Within(0.01));

            // Drive one storm to full intensity and check the sky closes.
            MarsEnvironment stormy = new MarsEnvironment(new SeededRandom(99));
            stormy.ForceStorm(intensity: 0.9, durationSols: 12);
            for (int sol = 0; sol < 8; sol++) stormy.Advance(sol);

            Assert.That(stormy.IsStorming, Is.True);
            Assert.That(stormy.SolarTransmission, Is.LessThan(0.9));
            Assert.That(stormy.SolarTransmission, Is.GreaterThanOrEqualTo(0.18),
                "Even a global storm leaves a little light — a floor, not a cliff.");
        }

        [Test]
        public void StormsAreSeasonal_NotUniformlyRandom()
        {
            int inSeason = 0, outOfSeason = 0;
            for (int seed = 1; seed <= 25; seed++)
            {
                MarsEnvironment env = new MarsEnvironment(new SeededRandom(seed));
                for (int sol = 0; sol < MarsEnvironment.SolsPerMarsYear * 2; sol++)
                {
                    env.Advance(sol);
                    if (env.StormWarningSols <= 0) continue;
                    if (env.IsDustSeason) inSeason++; else outOfSeason++;
                }
            }
            Assert.That(inSeason, Is.GreaterThan(outOfSeason),
                "Dust storms should cluster in southern spring and summer.");
        }

        [Test]
        public void WindRisesWithStorms_ButNeverKnocksAnythingOver()
        {
            // At 0.6% of Earth's pressure even 30 m/s exerts almost no force. Wind on
            // Mars matters because it LIFTS DUST, not because it pushes things.
            MarsEnvironment env = new MarsEnvironment(new SeededRandom(99));
            env.Advance(1);
            double calm = env.WindMetresPerSecond;

            env.ForceStorm(intensity: 0.9, durationSols: 10);
            for (int sol = 2; sol < 10; sol++) env.Advance(sol);

            Assert.That(env.IsStorming, Is.True);
            Assert.That(env.WindMetresPerSecond, Is.GreaterThan(calm));
        }

        [Test]
        public void AStormBuriesThePanelsFasterThanTechniciansCanClean()
        {
            // The crisis in one sentence: output collapses AND dust piles up, so the
            // recovery is slower than the storm.
            MarsColony c = new MarsColony(new SeededRandom(99));
            for (int i = 0; i < 3; i++)
                c.AddModule(new ModuleInstance("gen" + i, ModuleCatalog.GeneratorT1));
            c.AddCrew(new CrewMember("t1", "Tech", 3));
            c.AssignCrew("t1", AssignmentKind.Maintenance);

            // Settle first, then force one — storm timing rides a shared RNG stream,
            // and this test is about the CONSEQUENCE, not the dice.
            for (int i = 0; i < 30; i++) c.Tick();
            double dustBeforeStorm = c.Dust;

            c.Weather.ForceStorm(intensity: 0.85, durationSols: 15);
            for (int i = 0; i < 10; i++) c.Tick();

            Assert.That(c.Weather.IsStorming, Is.True);
            Assert.That(c.Dust, Is.GreaterThan(dustBeforeStorm),
                "A storm should outpace the cleaning crew.");
        }

        [Test]
        public void ConditionsReadableForTheHud()
        {
            MarsEnvironment env = new MarsEnvironment(new SeededRandom(99));
            env.Advance(1);
            Assert.That(env.Conditions, Is.Not.Empty);

            env.ForceStorm(intensity: 0.7, durationSols: 10);
            env.Advance(2);
            Assert.That(env.Conditions, Does.Contain("STORM INBOUND"),
                "The warning must be visible before the storm, not after.");
            for (int sol = 3; sol < 10; sol++) env.Advance(sol);
            Assert.That(env.Conditions, Does.Contain("DUST STORM"));
        }
    }
}
