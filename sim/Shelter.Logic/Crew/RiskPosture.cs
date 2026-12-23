namespace Shelter.Logic.Crew
{
    /// <summary>
    /// How much danger the autopilot will accept on the player's behalf.
    ///
    /// THE AUTOPILOT IS DELIBERATELY A COWARD. On <see cref="Cautious"/> and
    /// <see cref="Standard"/> it will not get anybody killed — and it will not find
    /// anything either. Every real gain in this game comes from a moment the player
    /// chose to override it, which is what keeps the governing rule true: a death is
    /// always traceable to a decision somebody made.
    /// </summary>
    public enum RiskPosture
    {
        /// <summary>Inside at the first hint of trouble. Nobody is ever outside at dusk.</summary>
        Cautious = 0,

        /// <summary>Work through a forecast, come in before dark and before a storm lands.</summary>
        Standard = 1,

        /// <summary>Stay out after dark when shelter is in reach, and work a mild storm.</summary>
        Press = 2
    }
}
