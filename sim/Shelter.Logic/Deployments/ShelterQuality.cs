namespace Shelter.Logic.Deployments
{
    /// <summary>
    /// What the team has to get inside of when the sun goes down.
    ///
    /// Deliberately a SCALE and not a boolean. Making a pressurised rover count as full
    /// shelter would delete the night clock — the second of the two clocks the whole
    /// press-your-luck loop runs on — because from the first vehicle upgrade onward
    /// darkness would stop mattering. A rover is real shelter and it is not enough.
    /// </summary>
    public enum ShelterQuality
    {
        /// <summary>Suits and a cold plain. The packs are keeping you alive.</summary>
        None = 0,

        /// <summary>
        /// A pressurised cabin: heated, but cramped, and the heat comes out of the same
        /// reserves that get you home. Blunts the night. Does not remove it.
        /// </summary>
        Vehicle = 1,

        /// <summary>A manned installation — a real airlock, real power, a bunk.</summary>
        Installation = 2
    }
}
