using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;

namespace Shelter.Logic.Colony
{
    /// <summary>People get better at the job they are doing, and faster beside somebody who knows it.</summary>
    public sealed partial class MarsColony
    {
        /// <summary>Good enough to lead: somebody a beginner is safer beside, and learns from.</summary>
        public const int VeteranLevel = 3;
        public const double BesideVeteran = 2.0;

        /// <summary>What a second barracks tier does for the people learning in it.</summary>
        private const double BetterTeaching = 1.6;

        /// <summary>
        /// How good somebody is in this company. Beside a veteran a beginner does what they are told and
        /// comes out one level better than they are.
        /// </summary>
        public static int LevelBeside(CrewMember member, Field field, IEnumerable<CrewMember> with)
        {
            int own = LevelOnDuty(member, field);
            return Veteran(member, field, with) == null ? own : own + 1;
        }

        /// <summary>The best of the others, when they are good enough to lead and better than this one.</summary>
        public static CrewMember Veteran(CrewMember member, Field field, IEnumerable<CrewMember> with)
        {
            CrewMember best = with
                .Where(other => other != null && other != member && other.Status != CrewStatus.Dead)
                .OrderByDescending(other => other.LevelIn(field))
                .FirstOrDefault();
            if (best == null) return null;
            int level = best.LevelIn(field);
            return level >= VeteranLevel && level > member.LevelIn(field) ? best : null;
        }

        /// <summary>How fast they learn in this company.</summary>
        private static double Lesson(CrewMember member, Field field, IEnumerable<CrewMember> with)
        {
            return Veteran(member, field, with) == null ? 1.0 : BesideVeteran;
        }

        private static void Teach(CrewMember member, Field field, double experience, TickReport report)
        {
            if (member.Status == CrewStatus.Dead) return;              // nobody is promoted after they die (played, 2026-12-22)
            if (member.Learn(field, experience) && report != null)
                report.Promotions.Add(new Promotion(member.Name, field, member.LevelIn(field)));
        }

        /// <summary>People learn the job they are doing.</summary>
        private void LearnFromWork(TickReport report)
        {
            List<CrewMember> watch = LivingCrew.Where(IsOnGuard).ToList();
            foreach (CrewMember member in LivingCrew.ToList())
            {
                if (!member.IsAvailable) continue;
                switch (member.Assignment)
                {
                    case AssignmentKind.Maintenance:
                        Teach(member, Field.Building, Experience.PerSolAtWork, report);
                        break;
                    case AssignmentKind.Outpost:
                        Teach(member, Field.Scouting, Experience.PerSolAtWork, report);
                        break;
                    case AssignmentKind.Security:
                        Teach(member, Field.Combat, DrillOf(member, watch), report);
                        break;
                    case AssignmentKind.Module:
                        LearnInModule(member, report);
                        break;
                }
            }
        }

        /// <summary>What a sol on guard teaches. Those at home learn from each other; the ones at an outpost do not.</summary>
        private double DrillOf(CrewMember guard, List<CrewMember> watch)
        {
            int barracks = BestTier(ModuleType.Barracks);
            double lesson = IsOnGuard(guard) ? Lesson(guard, Field.Combat, watch) : 1.0;
            return (barracks > 0 ? Experience.PerSolInBarracks : Experience.PerSolOnWatch)
                * lesson
                * (barracks > 1 ? BetterTeaching : 1.0);
        }

        private void LearnInModule(CrewMember member, TickReport report)
        {
            switch (ModuleById(member.AssignedModuleId)?.Definition.Type)
            {
                case ModuleType.Greenhouse:
                    Teach(member, Field.Farming, Experience.PerSolAtWork, report);
                    break;
                default:
                    Teach(member, Field.Building, Experience.PerSolAtWork, report);
                    break;
            }
        }

        /// <summary>1.0 for beginners, more when the people inside know what they are doing.</summary>
        public double WorkBonus(ModuleInstance module)
        {
            Field field;
            if (module.Definition.Type == ModuleType.Greenhouse) field = Field.Farming;
            else if (module.Definition.Type == ModuleType.Workshop) field = Field.Building;
            else return WorkSpirit;

            double averageLevel = module.AssignedCrewIds
                .Select(CrewById)
                .Where(member => member != null)
                .Select(member => (double)LevelOnDuty(member, field))
                .DefaultIfEmpty(0.0)
                .Average();
            return (1.0 + Experience.OutputPerLevel * averageLevel) * WorkSpirit;
        }
    }
}
