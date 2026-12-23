namespace Shelter.Logic.Map
{
    /// <summary>
    /// How much the colony knows about a site.
    ///
    /// The Hidden -> Detected -> Surveyed progression IS the two-stage discovery
    /// funnel from GAME-PLAN.md §3: cheap remote sensing generates CHOICES, then an
    /// expensive crewed commitment is made on incomplete information.
    /// </summary>
    public enum MapSiteState
    {
        /// <summary>Not on the map. The player does not know it exists.</summary>
        Hidden = 0,

        /// <summary>
        /// Sensed remotely — by comms array, probe, or drone. You know roughly WHAT
        /// and WHERE, not what it is worth. This is the state you commit from.
        /// </summary>
        Detected = 1,

        /// <summary>Crew have been there. Exact yield known; it can now be exploited.</summary>
        Surveyed = 2,

        /// <summary>Outpost built, or salvage taken. Done.</summary>
        Exploited = 3,

        /// <summary>
        /// The rival got there first. Permanently unavailable — this is the claim race
        /// that makes the map SHRINK as the game goes on (GAME-PLAN.md §1).
        /// </summary>
        RivalClaimed = 4
    }
}
