using System;
using Shelter.Logic.Colony;

namespace Shelter.Logic.Mission
{
    /// <summary>
    /// One thing that must be true before the colony can move on.
    ///
    /// Objectives are PREDICATES OVER COLONY STATE, not scripted flags. That matters:
    /// the game never has to remember that you did something, it just looks at
    /// whether the lights are on. A generator that fails after you "completed" the
    /// power objective un-completes it, which is correct — the objective was never
    /// "build a generator", it was "have power".
    /// </summary>
    public sealed class Objective
    {
        private readonly Func<MarsColony, bool> _isMet;

        public Objective(string id, string title, string detail, Func<MarsColony, bool> isMet, string screen = null)
        {
            Id = id;
            Title = title;
            Detail = detail;
            Screen = screen;
            _isMet = isMet ?? throw new ArgumentNullException(nameof(isMet));
        }

        public string Id { get; }

        /// <summary>Short imperative — "Raise the array".</summary>
        public string Title { get; }

        /// <summary>Why it matters, in the voice of someone who has just landed.</summary>
        public string Detail { get; }

        /// <summary>Where this gets done: "map", "build", "crew" or null. The UI offers a way there.</summary>
        public string Screen { get; }

        public bool IsMet(MarsColony colony) { return colony != null && _isMet(colony); }
    }
}
