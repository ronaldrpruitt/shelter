namespace Shelter.Logic.Colony
{
    /// <summary>
    /// Earth's help, once it can hear you. A pod is unmanned, comes every so often, and lands somewhere on the map
    /// because Mars landing ellipses are tens of kilometres across. You have to go and get it, and if you dawdle
    /// somebody else will.
    /// </summary>
    public static class SupplyDrops
    {
        /// <summary>Sols between pods. Frequent enough to matter, rare enough to notice.</summary>
        public const int IntervalSols = 40;

        /// <summary>Furthest ring a pod can come down in. Aim is imprecise, not random.</summary>
        public const int MaxLandingRing = 3;

        /// <summary>What is in one, besides a kit of robot parts.</summary>
        public const double MaterialsPerDrop = 55.0;
        public const double FoodPerDrop = 40.0;

        public static bool IsDropDue(int currentSol)
        {
            return currentSol > 0 && currentSol % IntervalSols == 0;
        }
    }
}
