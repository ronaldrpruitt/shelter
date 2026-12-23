namespace Shelter.Logic.Modules
{
    /// <summary>
    /// Kinds of module. NOTE THIS IS A TAG, NOT A TYPE HIERARCHY.
    ///
    /// There is exactly one <see cref="ModuleInstance"/> class, driven by
    /// <see cref="ModuleDefinition"/> data. Adding a module means authoring a
    /// definition, never writing a subclass or a switch — see GAME-PLAN.md §5,
    /// "Composition over inheritance".
    /// </summary>
    public enum ModuleType
    {
        Generator = 0,
        LifeSupport = 1,
        Habitat = 2,
        Greenhouse = 3,
        Workshop = 4,
        Laboratory = 5,
        FuelPlant = 6,

        /// <summary>Deep-space and orbital comms. Sets how far a sweep can detect.</summary>
        CommsArray = 7,

        /// <summary>Treats injuries. Without one, a bad deployment sidelines people for far longer.</summary>
        Infirmary = 8,

        /// <summary>Buried or tube-sited quarters. Cuts the dose crew take while inside.</summary>
        RadiationShelter = 9,

        /// <summary>Storage only. Unglamorous, and the thing that stops a good haul being wasted.</summary>
        StorageDepot = 10,

        /// <summary>Maintains and fuels vehicles. Required to operate anything above EVA.</summary>
        VehicleBay = 11,

        /// <summary>Shoots at raiders by itself while there is power.</summary>
        Turret = 12,

        /// <summary>Where soldiers train and stand watch.</summary>
        Barracks = 13,
        /// <summary>Cover for defenders.</summary>
        Barricade = 14,
        /// <summary>Early warning and longer range.</summary>
        Watchtower = 15,
        /// <summary>Home of a survey drone.</summary>
        DronePad = 16,

        /// <summary>Buried passages between the buildings.</summary>
        Tunnels = 17,

        /// <summary>Cuts stone. Prisoners work here.</summary>
        Quarry = 18,

        /// <summary>A stone wall right round the base.</summary>
        Wall = 19,

        /// <summary>Guard robots: they need power instead of people.</summary>
        RobotBay = 20,

        /// <summary>Fusion. Runs day and night, storm or no storm.</summary>
        Reactor = 21,

        /// <summary>A shaft down to warm rock.</summary>
        HeatWell = 22,

        /// <summary>What was in the box, bolted to a frame and switched on.</summary>
        Shield = 23,
    }
}
