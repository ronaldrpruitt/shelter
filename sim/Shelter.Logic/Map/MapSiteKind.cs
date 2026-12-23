namespace Shelter.Logic.Map
{
    /// <summary>
    /// What is at a site. Kinds split into two families that behave differently:
    ///
    ///   DEPOSITS are exploited by building an outpost — ongoing income, and each
    ///   one LIFTS A CAP (GAME-PLAN.md §3, "Discoveries raise CAPS, not income").
    ///
    ///   FINDS are exploited once — salvage, a blueprint, a story fragment. They
    ///   change what you CAN do rather than what you produce.
    /// </summary>
    public enum MapSiteKind
    {
        /// <summary>Subsurface ice. Confirmed on Mars by MARSIS/SHARAD and Phoenix.</summary>
        IceDeposit = 0,

        /// <summary>Iron oxide. Abundant — it is why the planet is red — and smeltable.</summary>
        OreDeposit = 1,

        /// <summary>Scarcer alloying metals. Feeds the reliability upgrades.</summary>
        RareMetals = 2,

        /// <summary>A dead lander, rover, or supply drop. Salvage and logs.</summary>
        Wreck = 3,

        /// <summary>
        /// Natural void offering radiation shielding and thermal stability. A genuine
        /// proposed Mars habitat strategy, not a game-ism.
        /// </summary>
        LavaTube = 4,

        /// <summary>Something that should not be there. The fenced speculative premise.</summary>
        Anomaly = 5,

        /// <summary>The origin of the transmission. Resolves at the goal.</summary>
        SignalSource = 6,

        /// <summary>
        /// An unmanned pod from Earth, down somewhere near the colony.
        ///
        /// "Near" is doing work: Mars landing ellipses are tens of kilometres wide,
        /// so aid arrives on the map rather than at your door and has to be FETCHED.
        /// That makes Earth's help cost fuel, crew time and risk instead of being
        /// free — and it means the rival can reach an unclaimed pod before you do.
        /// </summary>
        SupplyDrop = 7,

        /// <summary>
        /// Cargo Earth landed BEFORE the crew arrived.
        ///
        /// This is how Mars missions are actually planned: cargo goes on an earlier
        /// transfer window, often years ahead, so the consumables are already on the
        /// ground when people get there. Mars Direct and NASA's reference architecture
        /// both work this way, and The Martian's ascent vehicle was landed years early
        /// for the same reason.
        ///
        /// Mission control gave you the coordinates, so these are already DETECTED —
        /// but landing is hard, some came down off-target, and some did not come down
        /// well. They are the prologue's reason to go outside.
        /// </summary>
        PreDeployedCache = 8,

        /// <summary>
        /// A ridge, crater rim, or mesa with clear sky — somewhere a dish can actually
        /// see Earth.
        ///
        /// YOU CANNOT PUT THE ANTENNA NEXT TO THE HAB. It needs elevation and an
        /// unobstructed horizon, which means finding one and going there. That makes
        /// the prologue's last objective the first one that requires leaving, and it
        /// varies enormously by where you landed: trivial on the northern plains,
        /// genuinely hard at the bottom of a canyon.
        /// </summary>
        HighGround = 9,

        /// <summary>Somebody's sealed container. Only a drone finds these.</summary>
        Box = 10,

        /// <summary>A failed colony with people still in it. Only a drone finds these.</summary>
        Settlement = 11,

        /// <summary>
        /// Ground the player marked from the air for a second base. Its X and Y are hundredths of a map position.
        /// </summary>
        BaseSpot = 12
    }
}
