using System.Linq;
using NUnit.Framework;
using Shelter.Logic.Colony;
using Shelter.Logic.Content;
using Shelter.Logic.Crew;
using Shelter.Logic.Map;
using Shelter.Logic.Modules;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Tests
{
    /// <summary>
    /// Getting hurt, and getting better. Crew are the one thing the colony cannot
    /// manufacture, so time out of action is expensive in a way materials never are.
    /// </summary>
    [TestFixture]
    public class InjuryTests
    {
        private static MarsColony Colony(bool withInfirmary, bool staffed = true)
        {
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(5), LandingSites.UtopiaPlanitia));
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            if (withInfirmary)
            {
                c.AddModule(new ModuleInstance("med", ModuleCatalog.InfirmaryT1));
            }
            for (int i = 0; i < 4; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            if (withInfirmary && staffed) c.AssignCrewToModule("c3", "med");
            c.Resources.Add(ResourceKind.LifeSupport, 800);
            c.Resources.Add(ResourceKind.Food, 800);
            return c;
        }

        [Test]
        public void AnInjuredCrewMemberIsOffDuty()
        {
            MarsColony c = Colony(withInfirmary: false);
            CrewMember hurt = c.CrewById("c0");
            hurt.Injure(6);

            Assert.That(hurt.IsInjured, Is.True);
            Assert.That(hurt.IsAvailable, Is.False, "Still eating, still breathing, doing no work.");
            Assert.That(hurt.CanEva, Is.False);
            Assert.That(c.InjuredCrewCount, Is.EqualTo(1));
        }

        [Test]
        public void AnInfirmaryHalvesTheTimeLost()
        {
            // THE INFIRMARY'S WHOLE JOB, and it was previously a module that did nothing.
            MarsColony without = Colony(withInfirmary: false);
            MarsColony with = Colony(withInfirmary: true);
            without.CrewById("c0").Injure(10);
            with.CrewById("c0").Injure(10);

            for (int i = 0; i < 5; i++) { without.Tick(); with.Tick(); }

            Assert.That(with.CrewById("c0").SolsInfirm,
                Is.LessThan(without.CrewById("c0").SolsInfirm));
        }

        [Test]
        public void AStaffedInfirmaryBeatsAnEmptyOne()
        {
            MarsColony empty = Colony(withInfirmary: true, staffed: false);
            MarsColony staffed = Colony(withInfirmary: true, staffed: true);

            Assert.That(staffed.HealingRate, Is.GreaterThan(empty.HealingRate));
            Assert.That(empty.HealingRate, Is.GreaterThan(1.0),
                "Even an unattended infirmary beats a bunk.");
        }

        [Test]
        public void HealingCarriesFractions_SoRatesActuallyMatter()
        {
            // A rate of 1.5 should genuinely halve a long recovery rather than
            // rounding away every sol.
            CrewMember c = new CrewMember("x", "Subject", 3);
            c.Injure(10);
            for (int i = 0; i < 4; i++) c.HealOneSol(1.5);

            Assert.That(c.SolsInfirm, Is.EqualTo(4), "6 sols of healing in 4 ticks.");
        }

        [Test]
        public void UntreatedSevereInjuriesLeaveSomethingBehind()
        {
            // Permanent, and deliberately NOT fatal: the colony does not lose a person,
            // it loses some of what that person could do.
            MarsColony c = new MarsColony(new FixedRandom(0.0),   // complication always rolls
                MapGenerator.Generate(new SeededRandom(5)));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddCrew(new CrewMember("c0", "Unlucky", 4));
            c.Resources.Add(ResourceKind.LifeSupport, 800);
            c.Resources.Add(ResourceKind.Food, 800);
            c.CrewById("c0").Injure(12);

            c.Tick();

            Assert.That(c.CrewById("c0").Skill, Is.LessThan(4),
                "No infirmary and a bad injury costs a specialist part of what they were.");
        }

        [Test]
        public void ATreatedInjuryDoesNotComplicate()
        {
            MarsColony c = Colony(withInfirmary: true);
            c.CrewById("c0").Injure(12);
            int skillBefore = c.CrewById("c0").Skill;

            for (int i = 0; i < 6; i++) c.Tick();

            Assert.That(c.CrewById("c0").Skill, Is.EqualTo(skillBefore),
                "Treatment is what stops an injury becoming permanent.");
        }

        [Test]
        public void PermanentInjuryNeverDropsBelowTheFloor()
        {
            CrewMember c = new CrewMember("x", "Subject", CrewMember.MinSkill);
            Assert.That(c.TakePermanentInjury(), Is.False, "There is a bottom to it.");
            Assert.That(c.Skill, Is.EqualTo(CrewMember.MinSkill));
        }

        [Test]
        public void AStormInjuresTheCrewWhoAreOUTSIDE()
        {
            // Outpost duty during a dust storm is genuinely dangerous — visibility
            // drops to nothing and the temperature goes with it.
            MarsColony c = new MarsColony(new FixedRandom(0.0),   // injury roll always hits
                MapGenerator.Generate(new SeededRandom(5), LandingSites.HellasPlanitia));
            c.AddModule(new ModuleInstance("gen", ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("hab", ModuleCatalog.HabitatT1));
            c.AddCrew(new CrewMember("inside", "Indoors", 3));
            c.AddCrew(new CrewMember("outside", "Exposed", 3));
            c.Resources.Add(ResourceKind.LifeSupport, 800);
            c.Resources.Add(ResourceKind.Food, 800);
            c.AddOutpost(new OutpostInstance("ice1", OutpostCatalog.IceMine));
            c.AssignCrewToOutpost("outside", "ice1");

            // ONLY A PLAYER OVERRIDE PUTS SOMEBODY OUTSIDE IN A STORM. Left to itself the
            // autopilot recalls them, so this crew member is on Manual — the player chose
            // to keep the mine running through the weather. That is the whole design:
            // every injury traces back to a decision somebody made.
            c.CrewById("outside").SetStandingOrder(StandingOrder.Manual);

            c.Weather.ForceStorm(intensity: 0.9, durationSols: 10, warningSols: 1);
            for (int i = 0; i < 4; i++) c.Tick();

            Assert.That(c.Weather.IsStorming, Is.True);
            Assert.That(c.CrewById("outside").IsInjured, Is.True);
            Assert.That(c.CrewById("inside").IsInjured, Is.False,
                "The people indoors are fine. That is the point of being indoors.");
        }
    }
}
