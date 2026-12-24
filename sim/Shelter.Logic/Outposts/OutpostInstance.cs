using System;
using System.Collections.Generic;

namespace Shelter.Logic.Outposts
{
    /// <summary>One built outpost. Single class, driven by definition data.</summary>
    public sealed class OutpostInstance
    {
        private readonly List<string> _assignedCrewIds = new List<string>();

        public OutpostInstance(string id, OutpostDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Id required.", nameof(id));
            Id = id;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        public string Id { get; }

        /// <summary>The place it stands on. Null in saves from before this was kept.</summary>
        public string SiteId { get; internal set; }

        /// <summary>No word from it. Nothing arrives from it either, until somebody finds out why.</summary>
        public bool Silent { get; internal set; }
        public int SilentSol { get; internal set; }

        /// <summary>Their guards sitting in it. THE PLAYER MUST NOT SEE THIS until <see cref="Seen"/>.</summary>
        public int Raiders { get; internal set; }

        /// <summary>One of them works there. Without a worker they hold it, but get nothing out of it.</summary>
        public bool TheirWorker { get; internal set; }
        public bool IsTaken { get { return Raiders > 0 || TheirWorker; } }
        public string RaidedBy { get; internal set; }

        /// <summary>Somebody or something has been to look.</summary>
        public bool Seen { get; internal set; }
        public OutpostDefinition Definition { get; }

        /// <summary>How strong the colony was that lived here, which says what they built. Zero for anything of our own.</summary>
        public int Size { get; internal set; }

        /// <summary>People of that colony who stayed, and go on working where they always did.</summary>
        public int Locals { get; internal set; }

        /// <summary>What we built there ourselves, on top of what they left us. See WonWorks.</summary>
        public List<string> Added { get; } = new List<string>();

        /// <summary>What is being built there now, or null, and when it is done.</summary>
        public string Work { get; internal set; }
        public int WorkDueSol { get; internal set; }

        /// <summary>Places for people of ours.</summary>
        public int OpenSlots { get { return Math.Max(_assignedCrewIds.Count, Definition.CrewSlots - Locals); } }

        /// <summary>Everybody at work, theirs and ours.</summary>
        public int Workers { get { return Silent ? 0 : Math.Min(Definition.CrewSlots, _assignedCrewIds.Count + Locals); } }

        public IReadOnlyList<string> AssignedCrewIds { get { return _assignedCrewIds; } }

        /// <summary>Staffing level, 0..1. Output scales linearly.</summary>
        public double StaffingFraction
        {
            get
            {
                if (Silent) return 0.0;
                // An unmanned installation is always "fully staffed" — there is nobody
                // to be missing. A mine with no crew produces nothing; a relay works.
                if (Definition.CrewSlots <= 0) return 1.0;
                double ratio = (double)Workers / Definition.CrewSlots;
                return ratio > 1.0 ? 1.0 : ratio;
            }
        }

        public bool AssignCrew(string crewId)
        {
            if (_assignedCrewIds.Count >= OpenSlots) return false;
            if (_assignedCrewIds.Contains(crewId)) return false;
            _assignedCrewIds.Add(crewId);
            return true;
        }

        public bool UnassignCrew(string crewId) { return _assignedCrewIds.Remove(crewId); }

        public override string ToString()
        {
            return Definition.DisplayName + " [" + Id + "] crew " +
                   _assignedCrewIds.Count + "/" + Definition.CrewSlots;
        }
    }
}
