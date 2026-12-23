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
    /// Crew growth. Deliberately hard: on Mars you cannot make more people, so the
    /// colony's real growth is automation and efficiency, not headcount.
    /// </summary>
    [TestFixture]
    public class HousingTests
    {
        private static MarsColony Colony(int habitats = 1, int crew = 4, int greenhouses = 1)
        {
            // A real map, or there is no high ground to put a dish on and the colony
            // can never make contact.
            MarsColony c = new MarsColony(new FixedRandom(1.0),
                MapGenerator.Generate(new SeededRandom(8), LandingSites.UtopiaPlanitia));
            // Power the place properly. Each greenhouse draws 9, the reclaimer 7, each
            // habitat 3 — one array (22) cannot carry three greenhouses, and a
            // brown-out starves the colony long before any window opens.
            for (int g = 0; g < 1 + greenhouses; g++)
                c.AddModule(new ModuleInstance("gen" + g, ModuleCatalog.GeneratorT1));
            c.AddModule(new ModuleInstance("ls1", ModuleCatalog.LifeSupportT1));
            c.AddModule(new ModuleInstance("gh1", ModuleCatalog.GreenhouseT1));
            // A dish, or Earth never learns the landing was survived and no request
            // can be made at all.
            c.AddModule(new ModuleInstance("comms", ModuleCatalog.CommsArrayT1));
            for (int i = 1; i < greenhouses; i++)
                c.AddModule(new ModuleInstance("ghx" + i, ModuleCatalog.GreenhouseT1));
            for (int i = 0; i < habitats; i++)
                c.AddModule(new ModuleInstance("hab" + i, ModuleCatalog.HabitatT1));
            for (int i = 0; i < crew; i++) c.AddCrew(new CrewMember("c" + i, "Crew" + i, 3));
            // Staff the greenhouse — an unstaffed one grows nothing and the fixture
            // starves long before any transit window opens.
            c.AssignCrewToModule("c0", "gh1");
            if (crew > 1) c.AssignCrewToModule("c1", "gh1");
            // A technician, or dust silts the array to the floor over 220 sols and the
            // colony starves in the dark long before any window opens.
            if (crew > 2) c.AssignCrew("c2", AssignmentKind.Maintenance);
            int next = 3;
            for (int i = 1; i < greenhouses; i++)
                for (int slot = 0; slot < 2 && next < crew; slot++, next++)
                    c.AssignCrewToModule("c" + next, "ghx" + i);
            c.Resources.Add(ResourceKind.LifeSupport, 4000);
            c.Resources.Add(ResourceKind.Food, 400);
            return c;
        }

        private static void RunTo(MarsColony c, int sol)
        {
            while (c.Sol < sol)
            {
                c.Tick();
                foreach (ModuleInstance broken in c.Modules.Where(m => !m.IsOperational).ToList())
                    c.TryRepair(broken.Id);
            }
        }

        [Test]
        public void HabitatsHouseCrew_AndThatIsTheCeiling()
        {
            MarsColony c = Colony(habitats: 1, crew: 4);
            Assert.That(c.CrewCapacity, Is.EqualTo(6));
            Assert.That(c.FreeBunks, Is.EqualTo(2));

            c.AddModule(new ModuleInstance("hab9", ModuleCatalog.HabitatT1));
            Assert.That(c.CrewCapacity, Is.EqualTo(12), "Building housing raises the ceiling.");
        }

        [Test]
        public void EmployingAndHousing_AreDifferentThings()
        {
            // A habitat employs nobody and houses six. A greenhouse is the reverse.
            Assert.That(ModuleCatalog.HabitatT1.CrewSlots, Is.EqualTo(0));
            Assert.That(ModuleCatalog.HabitatT1.CrewCapacity, Is.GreaterThan(0));
            Assert.That(ModuleCatalog.GreenhouseT1.CrewSlots, Is.GreaterThan(0));
            Assert.That(ModuleCatalog.GreenhouseT1.CrewCapacity, Is.EqualTo(0));
        }

        [Test]
        public void LosingCrew_HaltsExpansionBeforeItThreatensSurvival()
        {
            // What a death actually does, and it needs no special rule: the colony
            // still has to be staffed, so somebody comes off the ore mine and the
            // deployments stop. You make do with who is left.
            MarsColony c = Colony(habitats: 2, crew: 8, greenhouses: 3);
            c.AddModule(new ModuleInstance("shopX", ModuleCatalog.WorkshopT1));
            c.AddOutpost(new OutpostInstance("ore1", OutpostCatalog.OreMine));
            RunTo(c, 40);
            int deficitBefore = c.StaffingDeficit;

            c.CrewById("c7").Kill();
            c.CrewById("c6").Kill();
            c.CrewById("c5").Kill();

            Assert.That(c.StaffingDeficit, Is.EqualTo(deficitBefore + 3),
                "Every person lost is a post that goes unmanned — and it will be the " +
                "mine that goes quiet, because the greenhouse cannot be what you drop.");
            Assert.That(c.CrewSlotsRequired, Is.GreaterThan(c.LivingCrew.Count()),
                "The colony now demands more hands than it has.");
        }
    }
}
