namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Closed-loop water recovery, by best available life-support tier.
    ///
    /// Real systems recover most of their water — ISS ECLSS runs around 93%. The
    /// remainder is lost to leaks, airlock cycling, and chemistry that consumes it.
    /// So water is a STOCK you top up, not a flow you burn.
    ///
    /// WATER GATES GROWTH, NOT SURVIVAL. The landed reserve lasts a long time at
    /// the starting footprint — but every module you build claims more water, which
    /// accelerates the leak. So water does not kill you for existing; it kills you
    /// for EXPANDING without securing a source. That is a constraint you can play
    /// against, rather than a timer you race.
    ///
    /// EFFICIENCY IS THE REAL UPGRADE AXIS (GAME-PLAN.md §3): moving from 90% to 95%
    /// recovery HALVES the loss rate, which halves how much ice you must haul. That
    /// is more valuable than any production increase, and it is the concrete form of
    /// "engineer your way out of a constraint."
    /// </summary>
    public static class WaterRecovery
    {
        /// <summary>No reclaimer. You are bleeding water fast and will not last.</summary>
        public const double NoLifeSupport = 0.70;

        /// <summary>
        /// Roughly ISS-class. Leaves a slow net drain that ~90 sols of reserve can
        /// absorb — long enough to go and find ice, short enough that you must.
        /// </summary>
        public const double Tier1 = 0.92;

        /// <summary>
        /// Tips the loop to break-even WITHOUT an ice supply. This upgrade is worth
        /// more than any production increase in the game — the payoff for
        /// engineering your way out of a constraint rather than hauling harder.
        /// </summary>
        public const double Tier2 = 0.96;
    }
}
