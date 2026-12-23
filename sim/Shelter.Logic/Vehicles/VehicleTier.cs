namespace Shelter.Logic.Vehicles
{
    /// <summary>
    /// Transport capability. GATES MAP RANGE, which is the game's pacing spine —
    /// every upgrade visibly enlarges the world. See GAME-PLAN.md §3.
    ///
    /// Separate from survey capability: "the drone reveals, the rover reaches."
    /// </summary>
    public enum VehicleTier
    {
        /// <summary>On foot. Suit oxygen is the limit; the nearest ring only.</summary>
        Eva = 0,

        /// <summary>Pressurised rover. The middle region.</summary>
        Rover = 1,

        /// <summary>Lander / hopper. Distant terrain.</summary>
        Lander = 2
    }
}
