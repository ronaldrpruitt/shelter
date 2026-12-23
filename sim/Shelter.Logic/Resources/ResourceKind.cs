namespace Shelter.Logic.Resources
{
    /// <summary>
    /// The colony's tracked resources.
    ///
    /// Deliberately small — every extra resource multiplies the balancing surface.
    /// See GAME-PLAN.md §2.
    /// </summary>
    public enum ResourceKind
    {
        /// <summary>Electrical power. Produced by generators, drawn by every powered module.</summary>
        Power = 0,

        /// <summary>Breathable air and potable water, tracked as one pool.</summary>
        LifeSupport = 1,

        /// <summary>Edible food. Produced by greenhouses, consumed by crew.</summary>
        Food = 2,

        /// <summary>Alloys, components, spares. CANNOT be made in-base — only recovered outside.</summary>
        Materials = 3,

        /// <summary>
        /// Methane, via Sabatier (CO2 + H2 -> CH4). The mechanism behind the ice chain:
        /// ice -> water -> electrolysis -> H2 -> Sabatier -> fuel -> vehicle range.
        /// This is what makes "an ice mine lifts your range cap" a mechanic rather
        /// than an assertion. See GAME-PLAN.md §3.
        /// </summary>
        Fuel = 4,

        /// <summary>Blocks cut from Martian rock. Only a quarry makes it, and walls are what it is for.</summary>
        Stone = 5
    }
}
