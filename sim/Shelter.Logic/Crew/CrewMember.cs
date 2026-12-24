using System;
using System.Collections.Generic;
using System.Linq;

namespace Shelter.Logic.Crew
{
    /// <summary>
    /// One person. Named, skilled, and accumulating a dose they cannot shed.
    ///
    /// Pillar 3 says crew are people, not stats — mechanically that means a crew
    /// member is IDENTIFIED (a name you recognise), INVESTED IN (skill you raised),
    /// and IRREPLACEABLE (dose only ever goes up). See GAME-PLAN.md §1.
    /// </summary>
    public sealed class CrewMember
    {
        /// <summary>Lowest and highest skill rating.</summary>
        public const int MinSkill = 1;
        public const int MaxSkill = 5;

        public CrewMember(string id, string name, int skill, bool isHumanoid = false)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Id required.", nameof(id));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required.", nameof(name));
            if (skill < MinSkill || skill > MaxSkill)
                throw new ArgumentOutOfRangeException(nameof(skill), "Skill must be " + MinSkill + ".." + MaxSkill + ".");

            Id = id;
            Name = name;
            Skill = skill;
            IsHumanoid = isHumanoid;
            Assignment = AssignmentKind.Idle;
            AssignedModuleId = null;
            CumulativeDoseMSv = 0.0;
            Status = CrewStatus.Active;
            SolsInfirm = 0;
        }

        public string Id { get; }
        public string Name { get; }

        /// <summary>The colony, gang or place they came from. Empty for whoever landed with you.</summary>
        public string From { get; internal set; } = "";

        /// <summary>A gun from the collection that they carry, or null for whatever the barracks gave them.</summary>
        public string Gun { get; internal set; }

        /// <summary>A robot in the shape of a person. It learns like one, and lives on power alone.</summary>
        public bool IsHumanoid { get; }

        /// <summary>1..5. Scales output and mission odds.</summary>
        public int Skill { get; private set; }

        public AssignmentKind Assignment { get; private set; }

        private readonly double[] _xp = new double[Experience.Fields];
        public double ExperienceIn(Field field) { return _xp[(int)field]; }
        public int LevelIn(Field field) { return Experience.LevelFor(_xp[(int)field]); }

        /// <summary>Everything they have learned, whatever it was in: the sum of their levels.</summary>
        public int OverallExperience { get { return Enumerable.Range(0, Experience.Fields).Sum(field => LevelIn((Field)field)); } }

        /// <summary>Adds experience. True when it was enough to go up a level.</summary>
        public bool Learn(Field field, double amount)
        {
            int before = LevelIn(field);
            if (amount > 0.0) _xp[(int)field] += amount;
            return LevelIn(field) > before;
        }

        /// <summary>
        /// Their own gear, on top of what every guard is issued. 0 to <see cref="MaxKit"/>.
        /// A humanoid is issued nothing: at 0 it has no gun at all.
        /// </summary>
        public int Weapon { get; internal set; }
        public int Armour { get; internal set; }
        public const int MaxKit = 3;

        /// <summary>A robot that flies to where it is needed.</summary>
        public bool HasJetpack { get; internal set; }

        public const int MostTalents = 3;
        private readonly List<Talent> _talents = new List<Talent>();
        public IReadOnlyList<Talent> Talents { get { return _talents; } }
        public bool Knows(Talent talent) { return _talents.Contains(talent); }
        internal void Master(Talent talent) { if (!Knows(talent)) _talents.Add(talent); }

        /// <summary>Sol they can take another training course.</summary>
        public int TrainedSol { get; internal set; }

        /// <summary>The outpost this guard watches over, or null for the main base.</summary>
        public string Watching { get; internal set; }

        /// <summary>
        /// What this person is FOR. The autopilot reads this every sol and works out
        /// what it means today; the player sets it and then leaves it alone.
        ///
        /// <see cref="Crew.StandingOrder.Manual"/> means hands off — the player is
        /// driving this one, and the autopilot must not quietly reassign them.
        /// </summary>
        public StandingOrder StandingOrder { get; private set; } = StandingOrder.Operations;

        /// <summary>
        /// Why the autopilot is not doing the obvious thing with this person right now
        /// ("dust storm", "radiation dose"). Null when they are working normally.
        ///
        /// Surfaced so a crew member standing idle always says WHY. An unexplained idle
        /// colonist reads as a bug; an explained one reads as judgement.
        /// </summary>
        public string HeldBackReason { get; internal set; }

        /// <summary>
        /// The standing order to restore when a deployment ends.
        ///
        /// WITHOUT THIS, A TRIP IS A ONE-WAY TRIP. Picking somebody for a deployment flips
        /// them to Manual so the autopilot cannot reel them back in mid-mission — but if
        /// that stuck, every returning crew member was permanently outside the autopilot's
        /// care and simply stood in the airlock for the rest of the game. Four hundred
        /// sols of colonies starved at every landing site before this was found, because
        /// by sol 100 most of the crew had been on a trip.
        /// </summary>
        public StandingOrder OrderBeforeDeployment { get; internal set; } = StandingOrder.Operations;

        /// <summary>Sets the standing order. Clears any hold, which is re-decided next sol.</summary>
        public void SetStandingOrder(StandingOrder order)
        {
            StandingOrder = order;
            HeldBackReason = null;
        }

        /// <summary>Set only when <see cref="Assignment"/> is <see cref="AssignmentKind.Module"/>.</summary>
        public string AssignedModuleId { get; private set; }

        /// <summary>Lifetime radiation dose in mSv. MONOTONIC — it never decreases.</summary>
        public double CumulativeDoseMSv { get; private set; }

        public CrewStatus Status { get; private set; }

        /// <summary>
        /// Sols left recovering from an injury. An injured person still eats, still
        /// breathes, and does no work — which is what makes a bad deployment hurt the
        /// colony rather than just costing a die roll.
        /// </summary>
        public int SolsInfirm { get; private set; }

        public bool IsInjured { get { return SolsInfirm > 0; } }

        /// <summary>True when this person can still do useful work.</summary>
        public bool IsAvailable
        {
            get
            {
                return !IsInjured && Assignment != AssignmentKind.Captive
                    && (Status == CrewStatus.Active || Status == CrewStatus.EvaRestricted);
            }
        }

        /// <summary>True when this person may go outside.</summary>
        public bool CanEva { get { return Status == CrewStatus.Active && !IsInjured && Assignment != AssignmentKind.Captive; } }

        /// <summary>Hurt on a deployment. Sidelines them and pulls them off their post.</summary>
        public void Injure(int sols)
        {
            if (sols < 0) throw new ArgumentOutOfRangeException(nameof(sols));
            if (Status == CrewStatus.Dead) return;
            if (sols > SolsInfirm) SolsInfirm = sols;
            Assignment = AssignmentKind.Idle;
            AssignedModuleId = null;
        }

        /// <summary>
        /// Advances recovery. <paramref name="rate"/> is sols of healing per sol —
        /// 1.0 is bed rest in a habitat, higher means a staffed infirmary.
        ///
        /// Fractional progress is carried, so a rate of 1.5 genuinely halves a long
        /// recovery rather than rounding away.
        /// </summary>
        public void HealOneSol(double rate = 1.0)
        {
            if (SolsInfirm <= 0) return;
            _healingCarry += rate <= 0.0 ? 1.0 : rate;
            while (_healingCarry >= 1.0 && SolsInfirm > 0)
            {
                _healingCarry -= 1.0;
                SolsInfirm--;
            }
            if (SolsInfirm == 0) _healingCarry = 0.0;
        }

        private double _healingCarry;

        /// <summary>
        /// An injury that was never properly treated leaves something behind.
        ///
        /// Permanent, and deliberately not fatal: the colony does not lose a person,
        /// it loses some of what that person could do. Given how scarce crew are — you
        /// cannot make more, and the next ship may be 200 sols out — a degraded
        /// specialist is a real loss without being a death spiral.
        /// </summary>
        public bool TakePermanentInjury()
        {
            if (IsHumanoid || Skill <= MinSkill) return false;
            Skill--;
            return true;
        }

        /// <summary>
        /// Assigns work. Refuses to send an EVA-restricted or grounded person outside —
        /// the dose ceiling is a hard rule, not a suggestion the UI has to remember.
        /// </summary>
        public void AssignTo(AssignmentKind assignment, string moduleId = null)
        {
            if (Status == CrewStatus.Dead || Status == CrewStatus.Grounded)
                throw new InvalidOperationException(Name + " is not available for duty.");

            bool isOutside = assignment == AssignmentKind.Deployment || assignment == AssignmentKind.Outpost;
            if (isOutside && !CanEva)
                throw new InvalidOperationException(Name + " is EVA-restricted (dose " +
                    CumulativeDoseMSv.ToString("F0") + " mSv) and cannot be sent outside.");

            if (assignment == AssignmentKind.Module && string.IsNullOrWhiteSpace(moduleId))
                throw new ArgumentException("A module assignment requires a module id.", nameof(moduleId));

            Assignment = assignment;
            AssignedModuleId = assignment == AssignmentKind.Module ? moduleId : null;
        }

        /// <summary>
        /// Accrues dose for one sol and re-evaluates status.
        /// Status only ever worsens; a lower computed status never revives someone.
        /// </summary>
        public void AccrueDose(double mSv)
        {
            if (mSv < 0.0) throw new ArgumentOutOfRangeException(nameof(mSv), "Dose cannot decrease.");
            if (Status == CrewStatus.Dead || IsHumanoid) return;

            CumulativeDoseMSv += mSv;
            CrewStatus fromDose = DoseModel.StatusFor(CumulativeDoseMSv);
            if (fromDose > Status)
            {
                Status = fromDose;
                // A newly restricted person is pulled off outside work immediately.
                if (Assignment == AssignmentKind.Deployment || Assignment == AssignmentKind.Outpost)
                {
                    Assignment = AssignmentKind.Idle;
                    AssignedModuleId = null;
                }
            }
        }

        /// <summary>Raises skill by one, to the cap. Returns true if it actually rose.</summary>
        public bool Promote()
        {
            if (Skill >= MaxSkill) return false;
            Skill++;
            return true;
        }

        /// <summary>
        /// Kills this crew member. Deliberately explicit rather than a status setter,
        /// because per GAME-PLAN.md §3 every death must trace to a decision — so every
        /// call site should be somewhere a player choice led.
        /// </summary>
        public void Kill()
        {
            Status = CrewStatus.Dead;
            Assignment = AssignmentKind.Idle;
            AssignedModuleId = null;
        }

        public override string ToString()
        {
            return Name + " (skill " + Skill + ", " + CumulativeDoseMSv.ToString("F0") + " mSv, " + Status + ")";
        }
    }
}
