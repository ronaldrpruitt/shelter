using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Crew;
using Shelter.Logic.Modules;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>Lessons that teach somebody one thing nobody else on the team may know.</summary>
    public sealed partial class MarsColony
    {
        private const double FindsCamp = .05, SlipsAway = .6, TrackerHelps = .12, BlindsTurrets = .1, TakenAlive = .6;

        private static Field FieldOf(Talent talent) { return talent == Talent.JiuJitsu ? Field.Combat : Field.Spying; }

        /// <summary>Teaches it for good. Null, or why not.</summary>
        public string TeachTalent(string crewId, Talent talent)
        {
            CrewMember member = CrewById(crewId);
            if (member == null || !CanDefend(member)) return "they are not free";
            if (member.Knows(talent)) return "they know that already";
            if (member.Talents.Count >= CrewMember.MostTalents) return "they know three things, and that is enough";
            if (Sol < member.TrainedSol) return "their next lesson is in " + (member.TrainedSol - Sol) + " sols";
            if (!Affords(TrainingMaterials)) return "needs " + TrainingMaterials.ToString("F0") + " materials";

            Resources.Consume(ResourceKind.Materials, TrainingMaterials);
            member.Master(talent);
            member.Learn(FieldOf(talent), TrainingXp);
            member.TrainedSol = Testing ? Sol : Sol + SolsBetweenLessons;
            return null;
        }

        private static bool AnyKnows(IEnumerable<CrewMember> team, Talent talent) { return team.Any(c => c.Knows(talent)); }

        /// <summary>Somebody at home, awake and well, who knows it.</summary>
        private bool HomeKnows(Talent talent) { return LivingCrew.Any(c => CanDefend(c) && c.Knows(talent)); }

        private void LookForCamps(TickReport report)
        {
            CrewMember tracker = LivingCrew.FirstOrDefault(c => CanDefend(c) && c.Knows(Talent.Tracking));
            Gang hidden = tracker == null ? null : Gangs.FirstOrDefault(g => !g.IsKnown);
            if (hidden == null || _rng.NextDouble() >= FindsCamp) return;
            hidden.IsKnown = true;
            Teach(tracker, Field.Spying, Experience.PerSolAbroad, report);
            report.AddNews("bandits", tracker.Name + " tracked " + hidden.Called() + " to their camp");
        }

        /// <summary>What the team's skills add to a job nobody should notice.</summary>
        private static double SkillsHelp(MissionKind kind, IEnumerable<CrewMember> team)
        {
            bool turretsMatter = kind == MissionKind.Sabotage || kind == MissionKind.Steal || kind == MissionKind.Rescue;
            return turretsMatter && AnyKnows(team, Talent.ElectronicWarfare) ? BlindsTurrets : 0.0;
        }

        /// <summary>The last of a gang, brought home alive when there is a cell for them.</summary>
        private bool BringBackAlive(Gang gang, IEnumerable<CrewMember> team)
        {
            bool isAlive = PrisonerOf == null && AnyKnows(team, Talent.JiuJitsu) && _rng.NextDouble() < TakenAlive;
            if (isAlive) TakePrisoner(WhoIs(gang.Id));
            return isAlive;
        }
    }
}
