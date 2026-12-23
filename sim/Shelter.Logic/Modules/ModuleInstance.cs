using System;
using System.Collections.Generic;

namespace Shelter.Logic.Modules
{
    /// <summary>
    /// One built module. The ONLY module class — behaviour comes from
    /// <see cref="ModuleDefinition"/> data, never from subclassing.
    /// </summary>
    public sealed class ModuleInstance
    {
        private readonly List<string> _assignedCrewIds = new List<string>();

        public ModuleInstance(string id, ModuleDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Id required.", nameof(id));
            Id = id;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            IsOperational = true;
            SolsSinceFailure = 0;
        }

        public string Id { get; }
        public ModuleDefinition Definition { get; }

        /// <summary>False once it has broken and before it has been repaired.</summary>
        public bool IsOperational { get; private set; }

        /// <summary>Sols of work done on a broken one so far, for one person.</summary>
        public double RepairDone { get; internal set; }

        /// <summary>Sols elapsed since this module failed. Zero while operational.</summary>
        public int SolsSinceFailure { get; private set; }

        public IReadOnlyList<string> AssignedCrewIds { get { return _assignedCrewIds; } }

        /// <summary>
        /// Staffing level, 0..1. Output scales linearly — a half-crewed module produces
        /// half. Extra bodies beyond the slot count do nothing.
        /// </summary>
        public double StaffingFraction
        {
            get
            {
                if (Definition.CrewSlots <= 0) return 1.0;
                double ratio = (double)_assignedCrewIds.Count / Definition.CrewSlots;
                return ratio > 1.0 ? 1.0 : ratio;
            }
        }

        public bool AssignCrew(string crewId)
        {
            if (_assignedCrewIds.Count >= Definition.CrewSlots) return false;
            if (_assignedCrewIds.Contains(crewId)) return false;
            _assignedCrewIds.Add(crewId);
            return true;
        }

        public bool UnassignCrew(string crewId) { return _assignedCrewIds.Remove(crewId); }

        public void ClearCrew() { _assignedCrewIds.Clear(); }

        /// <summary>Breaks the module. Output stops immediately; upkeep does not.</summary>
        public void Fail()
        {
            IsOperational = false;
            RepairDone = 0.0;
            SolsSinceFailure = 0;
        }

        /// <summary>Restores the module to service.</summary>
        public void Repair()
        {
            IsOperational = true;
            SolsSinceFailure = 0;
        }

        internal void AdvanceOutageClock()
        {
            if (!IsOperational) SolsSinceFailure++;
        }

        public override string ToString()
        {
            return Definition.DisplayName + " T" + Definition.Tier + " [" + Id + "] " +
                   (IsOperational ? "ok" : "FAILED " + SolsSinceFailure + " sols") +
                   " crew " + _assignedCrewIds.Count + "/" + Definition.CrewSlots;
        }
    }
}
