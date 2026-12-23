using Shelter.Logic.Conflict;

namespace Shelter.Logic.Colony
{
    /// <summary>
    /// What you know about a colony gets old: after a while you only have what your spy last saw, and it takes
    /// another visit to bring it up to date (asked for, 2026-12-23).
    /// </summary>
    public sealed partial class MarsColony
    {
        /// <summary>You see them as they are now: somebody looked lately, or they are your allies.</summary>
        public bool IsWatching(Rival rival) { return Sol < rival.KnownUntilSol || rival.Treaty == Treaty.Allied; }

        /// <summary>Their strength as far as you know.</summary>
        public int StrengthAsKnown(Rival rival) { return IsWatching(rival) || rival.Beaten ? rival.Strength : rival.SeenStrength; }

        private void WriteDownWhatWeSee()
        {
            // saves from before this was kept start with a fresh look
            foreach (Rival rival in _rivals)
            {
                if (IsWatching(rival) || rival.SeenSol <= 0) NoteDown(rival);
            }
        }

        private void NoteDown(Rival rival)
        {
            rival.SeenStrength = rival.Strength;
            rival.SeenSol = Sol;
        }
    }
}
