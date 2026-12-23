namespace Shelter.Logic.Conflict
{
    /// <summary>WHO FIGHTS, and how good each kind is at it.</summary>
    public sealed partial class Skirmish
    {
        private const int TurretLevel = 2;

        public static Fighter Defender(string crewId, int combat, double x, double z)
        {
            double health = 60 + combat * 12;
            return new Fighter
            {
                Id = crewId,
                Friendly = true,
                Level = combat,
                X = x,
                Z = z,
                Hp = health,
                MaxHp = health,
                Range = 11,
                Damage = 11 + combat * 2,
                Reload = 1.1,
            };
        }

        public static Fighter Raider(string id, int quality, double x, double z)
        {
            double health = 45 + quality * 8;
            return new Fighter
            {
                Id = id,
                Level = quality,
                X = x,
                Z = z,
                Hp = health,
                MaxHp = health,
                Range = 10,
                Damage = 9 + quality,
                Reload = 1.4,
            };
        }

        /// <summary>Tougher than a person. Without a gun it throws rocks, and has to get close.</summary>
        public static Fighter Humanoid(string id, int combat, int weapon, bool hasStrongMagnets, double x, double z)
        {
            double strength = hasStrongMagnets ? 1.5 : 1.0;
            double health = (95 + combat * 12) * strength;
            bool isArmed = weapon > 0;
            return new Fighter
            {
                Id = id,
                Friendly = true,
                Level = combat,
                X = x,
                Z = z,
                Hp = health,
                MaxHp = health,
                Range = isArmed ? 12 : 6,
                Damage = (isArmed ? 10 + combat * 2 : 7 + combat) * strength,
                Reload = isArmed ? 1.0 : 1.3,
            };
        }

        public static Fighter TurretAt(string moduleId, double x, double z, int tier = 1)
        {
            double health = 60 + tier * 60;
            return new Fighter
            {
                Id = moduleId,
                Friendly = true,
                Turret = true,
                Level = TurretLevel,
                X = x,
                Z = z,
                Hp = health,
                MaxHp = health,
                Range = 13 + tier * 5,
                Damage = TurretDamage(tier),
                Reload = TurretReload(tier),
            };
        }

        /// <summary>Bigger guns hit harder and fire slower.</summary>
        private static double TurretDamage(int tier)
        {
            if (tier > 2) return 85;
            return tier > 1 ? 34 : 15;
        }

        private static double TurretReload(int tier)
        {
            if (tier > 2) return 2.4;
            return tier > 1 ? 1.5 : 0.9;
        }
    }
}
