namespace Shelter.Logic.Crew
{
    /// <summary>What a person can get better at. They improve by doing it, never by spending points.</summary>
    public enum Field { Building = 0, Farming = 1, Scouting = 2, Combat = 3, Spying = 4 }

    /// <summary>Somebody got better at something.</summary>
    public sealed class Promotion
    {
        public Promotion(string name, Field field, int level) { Name = name; Field = field; Level = level; }
        public string Name { get; }
        public Field Field { get; }
        public int Level { get; }
    }

    /// <summary>How experience turns into levels, and what each kind of work teaches.</summary>
    public static class Experience
    {
        public const int Fields = 5;
        public const int MaxLevel = 5;
        private static readonly double[] Needed = { 12, 30, 60, 100, 160 };

        public const double PerSolAtWork = 0.5;
        public const double PerSolOnWatch = 0.7;
        public const double PerSolInBarracks = 1.5;
        public const double PerSolAbroad = 2.0;
        public const double PerTrip = 12.0;
        public const double PerLostTrip = 4.0;
        public const double PerFight = 10.0;
        public const double PerMission = 15.0;
        public const double PerFailedMission = 6.0;

        /// <summary>Extra output for each level of the people doing the work.</summary>
        public const double OutputPerLevel = 0.05;

        public static int LevelFor(double xp)
        {
            int level = 0;
            while (level < MaxLevel && xp >= Needed[level]) level++;
            return level;
        }

        /// <summary>Experience at which a level is reached.</summary>
        public static double NeededFor(int level) { return level <= 0 ? 0.0 : Needed[(level > MaxLevel ? MaxLevel : level) - 1]; }
    }
}
