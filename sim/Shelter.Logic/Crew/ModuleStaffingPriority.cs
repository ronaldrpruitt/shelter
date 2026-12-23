using Shelter.Logic.Modules;

namespace Shelter.Logic.Crew
{
    /// <summary>
    /// The order the autopilot fills empty posts in. Lower number is staffed first.
    ///
    /// This encodes one judgement: KEEP PEOPLE ALIVE BEFORE MAKING PROGRESS. Air,
    /// then the power that makes air, then water, then food, then everything that is
    /// merely useful. It is why an autopiloted colony survives indefinitely and
    /// advances slowly — the things that compound are always last in the queue.
    /// </summary>
    public static class ModuleStaffingPriority
    {
        /// <summary>Sort key for a module type. Lower is staffed sooner.</summary>
        public static int For(ModuleType type)
        {
            switch (type)
            {
                case ModuleType.LifeSupport:     return 0;   // air first, always
                case ModuleType.Generator:       return 1;   // the power that makes air
                case ModuleType.Greenhouse:      return 2;   // food is a slow emergency
                case ModuleType.Infirmary:       return 3;   // somebody hurt needs treating
                case ModuleType.CommsArray:      return 4;   // being heard is how you get resupply
                case ModuleType.Workshop:        return 5;   // the build queue
                case ModuleType.FuelPlant:       return 6;
                case ModuleType.Laboratory:      return 7;
                default:                         return 8;   // storage, shelters, bays
            }
        }
    }
}
