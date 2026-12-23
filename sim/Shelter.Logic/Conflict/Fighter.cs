namespace Shelter.Logic.Conflict
{
    /// <summary>One fighter or turret. <see cref="Skirmish"/> decides everything except where it stands.</summary>
    public sealed class Fighter
    {
        public string Id;
        public bool Friendly;
        public bool Turret;
        public bool Down;
        public bool Gone;

        /// <summary>
        /// Metres it can see in each direction, starting at +x and turning towards +z. Null when nothing is in the way.
        /// </summary>
        public double[] Sight;

        /// <summary>Already past the wall, or there never was one.</summary>
        public bool Inside;
        public int Level;
        public double X;
        public double Z;
        public double Hp;
        public double MaxHp;
        public double Aim;
        public double Range;
        public double Damage;

        /// <summary>Seconds between shots, give or take.</summary>
        public double Reload;

        /// <summary>Seconds until it can shoot again.</summary>
        public double Wait;

        /// <summary>Building this raider is after, or null when leaving.</summary>
        public string GoalId;

        /// <summary>Who they shot at this step, or null. Cleared every step.</summary>
        public string ShotAt;

        /// <summary>Whether that shot hit. Cleared every step.</summary>
        public bool Hit;

        /// <summary>Who they can see and are fighting right now, or null.</summary>
        public string FoeId;

        public bool Active { get { return !Down && !Gone; } }
    }
}
