using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Map;
using Shelter.Logic.Resources;
using Shelter.Logic.Rng;
using Shelter.Logic.Vehicles;

namespace Shelter.Logic.Deployments
{
    /// <summary>
    /// A crewed mission to a map site, resolved as a SHORT SEQUENCE OF DECISIONS —
    /// never a timer.
    ///
    /// This is deliberate and load-bearing. The most common complaint about the
    /// reference game's expeditions is real-time waiting with no agency ("they take
    /// hoursssss"). A deployment here resolves in a minute of actual play: you
    /// choose, you learn, you choose again.
    ///
    /// The core tension is PRESS-YOUR-LUCK against suit oxygen. Push deeper for more,
    /// or turn back and bank what you have. Borrowed from Darkest Dungeon and FTL,
    /// where the same shape reliably produces "one more room".
    /// </summary>
    public sealed class Deployment
    {
        private readonly IRandomSource _rng;
        private readonly List<Encounter> _queue;
        private readonly Dictionary<ResourceKind, double> _haul = new Dictionary<ResourceKind, double>();
        private int _index;

        public Deployment(
            MapSite target,
            VehicleDefinition vehicle,
            IList<string> crewIds,
            IList<Encounter> encounters,
            IRandomSource rng,
            double startingOxygen = 100.0,
            int effectiveReach = -1,
            double daylightHours = 100.0,
            ShelterQuality shelterQuality = ShelterQuality.None)
        {
            Target = target ?? throw new ArgumentNullException(nameof(target));
            Vehicle = vehicle ?? throw new ArgumentNullException(nameof(vehicle));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            CheckTrip(target, vehicle, crewIds, effectiveReach);

            CrewIds = new List<string>(crewIds);
            _queue = new List<Encounter>(encounters ?? new List<Encounter>());
            Oxygen = startingOxygen;
            Daylight = daylightHours;
            Shelter = shelterQuality;
            State = DeploymentState.InProgress;
        }

        private static void CheckTrip(MapSite target, VehicleDefinition vehicle, IList<string> crewIds, int effectiveReach)
        {
            if (crewIds == null || crewIds.Count == 0)
                throw new ArgumentException("A deployment needs crew.", nameof(crewIds));
            if (crewIds.Count > vehicle.CrewCapacity)
                throw new ArgumentException("Too many crew for " + vehicle.DisplayName + ".", nameof(crewIds));
            if (target.RequiresFlight && !vehicle.CanFly)
            {
                throw new ArgumentException(
                    target.Name + " can only be reached by air — no wheel gets down there.", nameof(target));
            }
            // Reach may be EXTENDED BY THE NETWORK — a fuel depot out there means the
            // rover does not have to carry a round trip. The deployment does not need
            // to know how that works, only how far it may go; the colony computes it.
            int reach = effectiveReach >= 0 ? effectiveReach : vehicle.MaxRange;
            if (target.Ring > reach)
            {
                throw new ArgumentException(vehicle.DisplayName + " cannot reach ring "
                    + target.Ring + " (reach " + reach + ").", nameof(target));
            }
        }

        public MapSite Target { get; }
        public VehicleDefinition Vehicle { get; }
        public IReadOnlyList<string> CrewIds { get; }

        /// <summary>Suit oxygen remaining. The clock — and a countdown that creates DECISIONS.</summary>
        public double Oxygen { get; private set; }

        public DeploymentState State { get; private set; }

        /// <summary>
        /// Daylight left before dark.
        ///
        /// MARS SWINGS ROUGHLY 100 DEGREES between noon and midnight — the air is far
        /// too thin to hold any heat. Being caught out is not atmosphere, it is
        /// batteries draining into suit heaters and hands that stop working.
        /// </summary>
        public double Daylight { get; private set; }

        /// <summary>What the team can get inside of after dark.</summary>
        public ShelterQuality Shelter { get; }

        /// <summary>Anything at all to shut a door on. A rover counts.</summary>
        public bool ShelterAvailable { get { return Shelter != ShelterQuality.None; } }

        /// <summary>True once the team is working after dark without shelter.</summary>
        public bool IsBenighted { get { return Daylight <= 0.0 && Shelter == ShelterQuality.None; } }

        /// <summary>Dose accrued per crew member, applied when the team gets home.</summary>
        public double AccruedDose { get; private set; }

        /// <summary>Crew hurt out there. Applied on return.</summary>
        public List<string> Injured { get; } = new List<string>();

        /// <summary>What the team is carrying. LOST ENTIRELY if they run out of oxygen.</summary>
        public IReadOnlyDictionary<ResourceKind, double> Haul { get { return _haul; } }

        /// <summary>The situation awaiting a decision, or null when there is nothing left.</summary>
        public Encounter Current
        {
            get { return State == DeploymentState.InProgress && _index < _queue.Count ? _queue[_index] : null; }
        }

        /// <summary>Encounters not yet faced — how much further the team could push.</summary>
        public int Remaining { get { return Math.Max(0, _queue.Count - _index); } }

        /// <summary>Extra haul and better odds for each person beyond the first.</summary>
        public const double CarryPerExtraPerson = 0.25;
        public const double OddsPerExtraPerson = 0.10;
        public const double OddsPerScoutLevel = 0.04;

        private bool _teamKnown;
        private double _edge;

        /// <summary>How much more a bigger team brings home. 1.0 for somebody alone.</summary>
        public double CarryFactor { get; private set; } = 1.0;

        /// <summary>What it is worth to have filmed the place first.</summary>
        public const double OddsWhenCharted = 0.10;

        /// <summary>
        /// WHO GOES HAS TO MATTER. Odds ran from 60 to 95 percent whoever went, so sending
        /// two people was the same as sending one. Now the listed odds are for a pair of
        /// steady hands, one person alone does worse the riskier it is, and every extra
        /// person or level of scouting wins some of that back.
        /// </summary>
        public void SetTeam(int people, int scouting, double knowledge = 0.0)
        {
            _teamKnown = true;
            CarryFactor = 1.0 + CarryPerExtraPerson * Math.Max(0, people - 1);
            _edge = OddsPerExtraPerson * Math.Max(0, people - 1) + OddsPerScoutLevel * scouting + knowledge;
        }

        /// <summary>The odds that will actually be rolled if this is chosen now.</summary>
        public double OddsOf(EncounterChoice choice, int crewSkill)
        {
            bool willBeDark = Daylight - choice.HoursCost <= 0.0;
            return Odds(choice, crewSkill, willBeDark ? ColdPenalty : 0.0);
        }

        private double Odds(EncounterChoice choice, int crewSkill, double coldPenalty)
        {
            double odds = choice.SuccessChance;
            if (_teamKnown && odds < 1.0) odds = odds - (1.0 - odds) * 0.6 + _edge;
            return Math.Max(0.05, Math.Min(0.95, odds + (crewSkill - 3) * 0.06 - coldPenalty));
        }

        // AFTER DARK, EVERYTHING IS HARDER. Cold stiffens hands and drains the packs that are
        // keeping people warm, so the odds worsen and the air goes faster. A waystation removes
        // both — which is what waystations are FOR. A heated cabin is most of the problem solved,
        // but you are working in shifts out of a cramped airlock, and the heat is coming out of
        // the same reserves that have to get you home.
        private double ColdPenalty { get { return ByShelter(inTheOpen: 0.22, inTheRover: 0.08); } }
        private double ColdOxygenCost { get { return ByShelter(inTheOpen: 6.0, inTheRover: 2.5); } }
        private double ColdInjuryChance { get { return ByShelter(inTheOpen: 0.30, inTheRover: 0.09); } }

        private double ByShelter(double inTheOpen, double inTheRover)
        {
            switch (Shelter)
            {
                case ShelterQuality.Installation: return 0.0;
                case ShelterQuality.Vehicle: return inTheRover;
                default: return inTheOpen;
            }
        }

        /// <summary>
        /// Commits to a choice and resolves it.
        ///
        /// <paramref name="crewSkill"/> is the team's best rating, 1..5. It nudges the
        /// odds without ever guaranteeing anything — skill should feel like an edge,
        /// not a bypass.
        /// </summary>
        public EncounterResult Choose(int choiceIndex, int crewSkill)
        {
            EncounterChoice choice = ChoiceAt(choiceIndex);
            EncounterResult result = new EncounterResult { ChoiceText = choice.Text };

            Oxygen -= choice.OxygenCost;
            Daylight -= choice.HoursCost;
            bool isInTheCold = Daylight <= 0.0 && Shelter != ShelterQuality.Installation;
            if (isInTheCold)
            {
                Oxygen -= ColdOxygenCost;
                result.WorkedAfterDark = true;
            }

            double odds = Odds(choice, crewSkill, isInTheCold ? ColdPenalty : 0.0);
            result.Succeeded = _rng.NextDouble() < odds;

            // Cold injures people whether or not the task went well.
            if (isInTheCold && _rng.NextDouble() < ColdInjuryChance) InjureSomebody(result);
            if (result.Succeeded) CollectReward(choice, result);
            else SufferFailure(choice, result);

            _index++;
            EndIfDone(choice, result);
            result.OxygenRemaining = Oxygen;
            result.DaylightRemaining = Daylight;
            return result;
        }

        private EncounterChoice ChoiceAt(int choiceIndex)
        {
            if (State != DeploymentState.InProgress)
                throw new InvalidOperationException("This deployment is over.");
            Encounter encounter = Current;
            if (encounter == null) throw new InvalidOperationException("Nothing left to decide.");
            if (choiceIndex < 0 || choiceIndex >= encounter.Choices.Count)
                throw new ArgumentOutOfRangeException(nameof(choiceIndex));
            return encounter.Choices[choiceIndex];
        }

        private void CollectReward(EncounterChoice choice, EncounterResult result)
        {
            foreach (KeyValuePair<ResourceKind, double> entry in choice.RewardOnSuccess)
            {
                double amount = Math.Round(entry.Value * CarryFactor);
                _haul[entry.Key] = _haul.TryGetValue(entry.Key, out double carried) ? carried + amount : amount;
                result.Gained[entry.Key] = amount;
            }
        }

        private void SufferFailure(EncounterChoice choice, EncounterResult result)
        {
            AccruedDose += choice.DoseOnFailure;
            result.DoseTaken = choice.DoseOnFailure;
            if (choice.InjuresOnFailure) InjureSomebody(result);
        }

        private void InjureSomebody(EncounterResult result)
        {
            string unlucky = CrewIds[_rng.NextInt(0, CrewIds.Count)];
            if (!Injured.Contains(unlucky)) Injured.Add(unlucky);
            result.InjuredCrewId = unlucky;
        }

        private void EndIfDone(EncounterChoice choice, EncounterResult result)
        {
            // OUT OF OXYGEN IS THE REAL FAILURE. The haul is lost — press-your-luck
            // has to have teeth or every player simply always pushes.
            if (Oxygen <= 0.0)
            {
                State = DeploymentState.Lost;
                _haul.Clear();
            }
            else if (choice.EndsDeployment || _index >= _queue.Count)
            {
                State = DeploymentState.Returned;
            }
            result.EndedDeployment = State != DeploymentState.InProgress;
        }

        /// <summary>Turns back immediately, banking the haul. Always available, always safe.</summary>
        public void Abort()
        {
            if (State != DeploymentState.InProgress) return;
            State = DeploymentState.Returned;
        }

        /// <summary>
        /// A deployment that reaches its target surveys it — that is what makes the
        /// trip worth taking even when the haul is thin.
        /// </summary>
        public bool SurveyTarget()
        {
            if (State == DeploymentState.Lost) return false;
            return Target.Survey();
        }
    }

    public enum DeploymentState
    {
        InProgress = 0,

        /// <summary>Home safe with whatever they were carrying.</summary>
        Returned = 1,

        /// <summary>Out of oxygen. The haul is gone and the crew are in danger.</summary>
        Lost = 2
    }

    /// <summary>What one decision produced. Returned rather than logged, so it is testable.</summary>
    public sealed class EncounterResult
    {
        public string ChoiceText { get; internal set; }
        public bool Succeeded { get; internal set; }
        public Dictionary<ResourceKind, double> Gained { get; } = new Dictionary<ResourceKind, double>();
        public double DoseTaken { get; internal set; }
        public string InjuredCrewId { get; internal set; }
        public double OxygenRemaining { get; internal set; }

        /// <summary>Daylight left after this decision. Negative means working in the dark.</summary>
        public double DaylightRemaining { get; internal set; }

        /// <summary>True when this was done after sunset with nowhere to shelter.</summary>
        public bool WorkedAfterDark { get; internal set; }
        public bool EndedDeployment { get; internal set; }
    }
}
