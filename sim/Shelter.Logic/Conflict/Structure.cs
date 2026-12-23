namespace Shelter.Logic.Conflict
{
    /// <summary>A building on the field: cover, and something to wreck.</summary>
    public sealed class Structure
    {
        public string Id;
        public double X;
        public double Z;
        public double Radius;

        /// <summary>How far raiders have got with breaking it: 1 is wrecked.</summary>
        public double Wear;
        public bool Wrecked;

        /// <summary>Something raiders come to break.</summary>
        public bool Target;

        /// <summary>Low enough to shoot over, solid enough to hide behind.</summary>
        public bool Cover;

        /// <summary>A mast. Everyone on your side within Sensor metres shoots further.</summary>
        public bool Tower;
        public double Sensor = 6.0;

        /// <summary>One piece of the wall round the base. Raiders must cut through before they can reach anything.</summary>
        public bool Wall;
        public double Strength = 1.0;

        /// <summary>For a turret: see <see cref="Fighter.Sight"/>.</summary>
        public double[] Sight;
    }
}
