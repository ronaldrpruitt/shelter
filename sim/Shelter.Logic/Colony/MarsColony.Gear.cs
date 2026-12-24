using System;
using System.Linq;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>Weapons, armour and the lessons that go with them.</summary>
    public sealed partial class MarsColony
    {
        public const int MaxGear = 3;
        public const double TrainingMaterials = 20.0, TrainingXp = 15.0;
        public const int SolsBetweenLessons = 3;

        public int WeaponTier { get; internal set; }
        public int ArmourTier { get; internal set; }

        public static double KitCost(int tier) { return 30.0 + tier * 20.0; }

        /// <summary>
        /// The next set of gear for one person: rifle and suit together. The first is made in the workshop; the
        /// better ones need a barracks. Null, or why not.
        /// </summary>
        public string BuyKit(string crewId)
        {
            CrewMember member = CrewById(crewId);
            if (member == null || member.Status == CrewStatus.Dead) return "they are not here";
            if (member.Assignment == AssignmentKind.Captive) return "they are being held";
            int tier = Math.Min(member.Armour, member.Weapon);
            if (tier >= CrewMember.MaxKit) return "nothing better exists";
            if (tier > 0 && !Testing && BestTier(ModuleType.Barracks) == 0) return "needs a barracks";
            if (!Affords(KitCost(tier))) return "needs " + KitCost(tier).ToString("F0") + " materials";

            Resources.Consume(ResourceKind.Materials, KitCost(tier));
            member.Armour = Math.Max(member.Armour, tier + 1);
            member.Weapon = Math.Max(member.Weapon, tier + 1);
            return null;
        }

        /// <summary>
        /// Lessons work anywhere among our own people: at home, in a mine, in a base that joined us (asked for,
        /// 2026-12-23). Not for somebody on the road or in a cell. Null, or why not.
        /// </summary>
        public string WhyNoLesson(CrewMember member)
        {
            if (member == null || member.Status == CrewStatus.Dead) return "they are not here";
            if (member.Assignment == AssignmentKind.Captive) return "they are being held";
            if (IsAway(member)) return "they are away. Teach them when they are back";
            if (member.IsInjured || !member.IsAvailable) return member.IsHumanoid ? "in repair" : "they are hurt";
            string place = member.Watching;
            if (_outposts.Any(o => o.Silent && (o.Id == place || o.AssignedCrewIds.Contains(member.Id)))) return "nobody can reach them";
            if (Sol < member.TrainedSol) return "their next lesson is in " + (member.TrainedSol - Sol) + " sols";
            return Affords(TrainingMaterials) ? null : "needs " + TrainingMaterials.ToString("F0") + " materials";
        }

        /// <summary>Live rounds and hard days. Null, or why not.</summary>
        public string TrainPerson(string crewId, Field field = Field.Combat)
        {
            CrewMember member = CrewById(crewId);
            string refusal = WhyNoLesson(member);
            if (refusal != null) return refusal;
            if (member.LevelIn(field) >= Experience.MaxLevel) return "nobody can teach them more";

            Resources.Consume(ResourceKind.Materials, TrainingMaterials);
            member.Learn(field, TrainingXp);
            member.TrainedSol = Testing ? Sol : Sol + SolsBetweenLessons;
            return null;
        }
    }
}
