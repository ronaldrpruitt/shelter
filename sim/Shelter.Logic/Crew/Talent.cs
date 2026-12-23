namespace Shelter.Logic.Crew
{
    /// <summary>
    /// Something a guard was taught that others cannot do. Nobody learns them all, so people become specialists
    /// (asked for, 2026-12-23). The numbers are in saved games.
    /// </summary>
    public enum Talent
    {
        /// <summary>Finds hidden camps, and people who do not want to be found.</summary>
        Tracking = 0,

        /// <summary>Gets away when somebody spots them.</summary>
        Evasion = 1,

        /// <summary>Sees twice as much on every visit.</summary>
        Surveillance = 2,

        /// <summary>Blinds turrets, and keeps hackers out of our robots.</summary>
        ElectronicWarfare = 3,

        /// <summary>Takes people alive, and gets hurt less in a brawl.</summary>
        JiuJitsu = 4,
    }
}
