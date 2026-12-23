namespace Shelter.Logic.Crew
{
    /// <summary>
    /// A crew member's STANDING ORDER — what they are for, not what they are doing.
    ///
    /// You never puppet a colonist. You tell them what their job is, and every sol
    /// the autopilot works out what that means given the weather, the hour, the dose
    /// they have taken and which module is currently short-handed. They re-decide on
    /// their own; you re-decide only when their purpose changes.
    ///
    /// See GAME-PLAN.md §3, "Standing orders, not micromanagement".
    /// </summary>
    public enum StandingOrder
    {
        /// <summary>
        /// The autopilot does not touch this person — the player is hand-managing them.
        /// Set automatically when you pick someone for a deployment, so a manual choice
        /// is never quietly reverted on the next tick.
        /// </summary>
        Manual = 0,

        /// <summary>Staff whatever module most needs a pair of hands. The default.</summary>
        Operations = 1,

        /// <summary>Preventative work. Produces nothing; things break far less.</summary>
        Maintenance = 2,

        /// <summary>Work the build queue. Idles at a workshop when nothing is queued.</summary>
        Fabrication = 3,

        /// <summary>Work the off-site installations. Exposed, and the autopilot knows it.</summary>
        OutpostDuty = 4,

        // 5 was a separate spy and 6 was rest. Old saves may still have them; see SnapshotReader.

        /// <summary>The security team: stand watch, train, turn out for raids, and do the quiet work abroad.</summary>
        Guard = 7
    }
}
