namespace Shelter.Logic.Mission
{
    /// <summary>
    /// Where the colony is in its life.
    ///
    /// The opening is a PROLOGUE with one goal: get a signal to Earth. It works as a
    /// tutorial that never announces itself — you learn power, then life support,
    /// then food, then comms, because you need them in exactly that order to
    /// survive. And it gives the map a legitimate reason to be closed at the start
    /// rather than an arbitrary gate.
    /// </summary>
    public enum MissionPhase
    {
        /// <summary>
        /// Landed and CUT OFF. No supply drops, no crew requests, no help. Whatever
        /// came down with you is all there is until the dish is up.
        /// </summary>
        Blackout = 0,

        /// <summary>
        /// Contact established. Earth starts sending pods, transit windows open, and
        /// the colony stops being an expedition and becomes a settlement.
        /// </summary>
        Established = 1,

        /// <summary>Self-sufficient and pushing outward.</summary>
        Expanding = 2
    }
}
