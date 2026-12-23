namespace Shelter.Logic.Colony
{
    /// <summary>Per-person needs. Tuning values, not physiology.</summary>
    public static class CrewNeeds
    {
        /// <summary>
        /// Water each person locks into circulation — drinking, hygiene, humidity,
        /// what is in the pipes. NOT consumed per sol: recirculated. See
        /// <see cref="Shelter.Logic.Modules.ModuleDefinition.WaterFootprint"/>.
        /// </summary>
        public const double WaterFootprint = 3.0;

        /// <summary>Food IS consumed. You cannot recycle a calorie.</summary>
        public const double FoodPerSol = 1.0;
    }
}
