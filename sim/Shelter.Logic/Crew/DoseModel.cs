namespace Shelter.Logic.Crew
{
    /// <summary>
    /// Radiation exposure rates and career thresholds.
    ///
    /// GROUNDED IN REAL MEASUREMENTS: Curiosity's RAD instrument measured roughly
    /// 0.7 mSv/day on the Martian surface, against about 6.2 mSv per YEAR on Earth.
    /// Mars has no magnetosphere and only a thin atmosphere, so shielding is
    /// structural — which is exactly why lava tubes are a real proposed habitat
    /// strategy and not a game-ism. See GAME-PLAN.md §1.
    ///
    /// Thresholds are game-tuned, not medical: real career limits vary by age and
    /// sex and are set against a 3% excess-cancer-risk standard.
    /// </summary>
    public static class DoseModel
    {
        /// <summary>Unshielded surface exposure, mSv per sol. Curiosity RAD.</summary>
        public const double SurfaceMSvPerSol = 0.70;

        /// <summary>Inside a pressurised, shielded module. Most of the dose is stopped.</summary>
        public const double ShieldedMSvPerSol = 0.06;

        /// <summary>An outpost is habitable but lightly built — partial shielding only.</summary>
        public const double OutpostMSvPerSol = 0.30;

        /// <summary>Cumulative dose at which surface work is prohibited.</summary>
        public const double EvaRestrictedMSv = 500.0;

        /// <summary>Cumulative dose at which a crew member is medically grounded.</summary>
        public const double GroundedMSv = 1000.0;

        /// <summary>Dose per sol for a given assignment.</summary>
        public static double RateFor(AssignmentKind assignment)
        {
            switch (assignment)
            {
                case AssignmentKind.Deployment:
                    return SurfaceMSvPerSol;
                case AssignmentKind.Outpost:
                    return OutpostMSvPerSol;
                default:
                    return ShieldedMSvPerSol;
            }
        }

        /// <summary>
        /// Status implied by a cumulative dose. Never downgrades a status that was
        /// reached some other way (death, injury) — the caller keeps the worse of the two.
        /// </summary>
        public static CrewStatus StatusFor(double cumulativeMSv)
        {
            if (cumulativeMSv >= GroundedMSv) return CrewStatus.Grounded;
            if (cumulativeMSv >= EvaRestrictedMSv) return CrewStatus.EvaRestricted;
            return CrewStatus.Active;
        }
    }
}
