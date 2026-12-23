namespace Shelter.Logic.Crew
{
    /// <summary>
    /// Where a crew member's time goes. Exactly one at a time — this scarcity IS
    /// the game (pillar 1). Every entry below that produces nothing is a
    /// deliberate cost. See GAME-PLAN.md §3, "The allocation puzzle".
    /// </summary>
    public enum AssignmentKind
    {
        /// <summary>Unassigned. Consumes resources, produces nothing.</summary>
        Idle = 0,

        /// <summary>Operating a module — the only source of production.</summary>
        Module = 1,

        /// <summary>Repairs and preventative work. Lowers failure rates; produces nothing.</summary>
        Maintenance = 2,

        /// <summary>Counter-espionage. Produces nothing, and also tells you WHY things failed.</summary>
        Security = 3,

        /// <summary>Off-site harvesting. Earns income, but exposed and far from help.</summary>
        Outpost = 4,

        /// <summary>Outside the base. Accrues full surface radiation dose.</summary>
        Deployment = 5,

        // 6 was training to be a spy. Old saves may still have it.

        /// <summary>Away on a job against a rival.</summary>
        Mission = 7,

        /// <summary>Held by a rival. Alive, and no use to anybody until they are brought home.</summary>
        Captive = 8
    }
}
