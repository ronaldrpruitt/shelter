namespace Shelter.Logic.Crew
{
    /// <summary>
    /// A crew member's fitness for duty.
    ///
    /// The progression Active -> EvaRestricted -> Grounded is the game's primary
    /// loss mechanic: radiation ends CAREERS before it ends lives. Losing your best
    /// explorer to a dose limit is a real loss without being cruel, and it forces
    /// the crew rotation that makes training matter. See GAME-PLAN.md §3.
    /// </summary>
    public enum CrewStatus
    {
        /// <summary>Fit for all duties including EVA.</summary>
        Active = 0,

        /// <summary>Dose too high for surface work. Interior duties only.</summary>
        EvaRestricted = 1,

        /// <summary>Medically grounded. Still lives here, still eats, cannot work.</summary>
        Grounded = 2,

        /// <summary>Dead. Remains on the memorial, not on the roster.</summary>
        Dead = 3
    }
}
