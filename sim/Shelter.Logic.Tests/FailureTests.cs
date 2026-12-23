using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    [TestFixture]
    public class FailureTests
    {
        [Test]
        public void HigherTier_FailsLessOften()
        {
            // GAME-PLAN.md §3: reliability is not a bonus — it is the mechanism that
            // buys back your crew's attention.
            Assert.That(ModuleCatalog.GeneratorT2.FailureChancePerSol,
                Is.LessThan(ModuleCatalog.GeneratorT1.FailureChancePerSol));
            Assert.That(ModuleCatalog.LifeSupportT2.FailureChancePerSol,
                Is.LessThan(ModuleCatalog.LifeSupportT1.FailureChancePerSol));
        }

        [Test]
        public void FailuresAreAcute_NotGradual()
        {
            // A module is either working or broken. There is no decay bar to top up:
            // fifty small maintenance taps is a chore, one breakdown is a game.
            MarsColony colony = new MarsColony(new FixedRandom(0.0));  // always fails
            ModuleInstance gen = new ModuleInstance("gen", ModuleCatalog.GeneratorT1);
            colony.AddModule(gen);

            Assert.That(gen.IsOperational, Is.True);
            TickReport report = colony.Tick();

            Assert.That(gen.IsOperational, Is.False, "Binary state — no partial degradation.");
            Assert.That(report.ModulesFailed, Contains.Item("gen"));
        }

        [Test]
        public void MaintenanceCrew_SuppressFailures_ButNeverGrantImmunity()
        {
            // A roll that would fail with no technicians should survive with several.
            double bareChance = ModuleCatalog.GeneratorT1.FailureChancePerSol;

            MarsColony bare = new MarsColony(new FixedRandom(bareChance * 0.9));
            bare.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            Assert.That(bare.Tick().ModulesFailed, Is.Not.Empty);

            MarsColony staffed = new MarsColony(new FixedRandom(bareChance * 0.9));
            staffed.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            for (int i = 0; i < 4; i++)
            {
                staffed.AddCrew(new CrewMember("t" + i, "Tech" + i, 3));
                staffed.AssignCrew("t" + i, AssignmentKind.Maintenance);
            }
            Assert.That(staffed.Tick().ModulesFailed, Is.Empty);

            // ...but suppression saturates. Even a large crew cannot reach zero risk.
            MarsColony many = new MarsColony(new FixedRandom(0.0));
            many.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            for (int i = 0; i < 20; i++)
            {
                many.AddCrew(new CrewMember("t" + i, "Tech" + i, 3));
                many.AssignCrew("t" + i, AssignmentKind.Maintenance);
            }
            Assert.That(many.Tick().ModulesFailed, Is.Not.Empty,
                "No amount of staffing buys immunity — that would remove the tension.");
        }

        [Test]
        public void Repair_RequiresBothATechnicianAndMaterials()
        {
            MarsColony colony = new MarsColony(new FixedRandom(1.0));
            ModuleInstance gen = new ModuleInstance("gen", ModuleCatalog.GeneratorT1);
            colony.AddModule(gen);
            colony.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));  // materials storage
            gen.Fail();

            Assert.That(colony.TryRepair("gen"), Is.False, "No technician assigned.");

            colony.AddCrew(new CrewMember("t1", "Tech", 3));
            colony.AssignCrew("t1", AssignmentKind.Maintenance);
            Assert.That(colony.TryRepair("gen"), Is.False, "No materials in store.");

            colony.Resources.Add(Shelter.Logic.Resources.ResourceKind.Materials, 50);
            Assert.That(colony.TryRepair("gen"), Is.True);
            Assert.That(gen.IsOperational, Is.True);
        }

        [TestCase(1, 2)]
        [TestCase(2, 1)]
        public void MorePeople_FixItSooner(int people, int sols)
        {
            MarsColony colony = new MarsColony(new FixedRandom(1.0));
            ModuleInstance gen = new ModuleInstance("gen", ModuleCatalog.GeneratorT1);
            colony.AddModule(gen);
            colony.AddModule(new ModuleInstance("shop", ModuleCatalog.WorkshopT1));
            colony.Resources.Add(Shelter.Logic.Resources.ResourceKind.Materials, 50);
            for (int i = 0; i < people; i++)
            {
                colony.AddCrew(new CrewMember("t" + i, "Tech" + i, 3));
                colony.CrewById("t" + i).SetStandingOrder(StandingOrder.Maintenance);
                colony.AssignCrew("t" + i, AssignmentKind.Maintenance);
            }
            gen.Fail();
            Assert.That(colony.SolsToRepair(gen), Is.EqualTo(sols));
            for (int i = 0; i < sols; i++)
            {
                Assert.That(gen.IsOperational, Is.False);
                colony.Tick();
            }
            Assert.That(gen.IsOperational, Is.True);
        }

        [Test]
        public void NoModule_ManufacturesMaterialsAtScale()
        {
            // THE RULE THAT KEEPS EXPLORATION MANDATORY.
            //
            // Materials come from outside — deployments early, mining outposts later.
            // A tier-2 greenhouse yields a small fibre/bio-composite trickle, which is
            // a reward for investment, not a substitute for going out. The cap below
            // is what stops that trickle quietly becoming self-sufficiency.
            const double trickleCeiling = 1.0;

            foreach (ModuleDefinition def in ModuleCatalog.All)
            {
                double made;
                if (!def.ProductionPerSol.TryGetValue(Shelter.Logic.Resources.ResourceKind.Materials, out made))
                    continue;
                // The quarry is the exception, on purpose: exploring alone could not feed the building (played,
                // 2026-12-22). It must still be slower than going out: a trip brings home 40 to 90,
                // and an ore mine with everybody in it makes more.
                double staffedMine = Shelter.Logic.Outposts.OutpostCatalog.OreMine.ProductionPerSol[Shelter.Logic.Resources.ResourceKind.Materials] - 1.0;
                if (def.Type == Shelter.Logic.Modules.ModuleType.Quarry) { Assert.That(made, Is.LessThanOrEqualTo(staffedMine)); continue; }

                Assert.That(def.Tier, Is.GreaterThan(1),
                    def.DisplayName + ": a STARTING module must never make materials.");
                Assert.That(made, Is.LessThanOrEqualTo(trickleCeiling),
                    def.DisplayName + ": materials output must stay a trickle, or exploration becomes optional.");
            }
        }

    }
}
