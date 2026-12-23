using System;
using System.Collections.Generic;

namespace Shelter.Logic.Deployments
{
    /// <summary>
    /// One situation on a deployment, with choices. Content, not code — encounters
    /// are authored data, which is how the map grows without the systems growing.
    /// </summary>
    public sealed class Encounter
    {
        public Encounter(string id, string text, IList<EncounterChoice> choices)
        {
            if (choices == null || choices.Count < 2)
                throw new ArgumentException("An encounter with fewer than two choices is not a decision.", nameof(choices));
            Id = id;
            Text = text;
            Choices = new List<EncounterChoice>(choices);
        }

        public string Id { get; }
        public string Text { get; }
        public IReadOnlyList<EncounterChoice> Choices { get; }
    }
}
