using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Conflict
{
    /// <summary>
    /// A raid, second by second.
    ///
    /// The screen moves people, because the player does and only the screen knows the walls;
    /// it reports where everyone is. Who can see whom, who hits, and what breaks is decided
    /// here. <see cref="AutoMove"/> stands in for the screen when nobody is watching.
    /// </summary>
    public sealed partial class Skirmish
    {
        public const double SecondsToWreck = 14.0;

        /// <summary>How much of a raider's aim survives a barricade.</summary>
        public const double CoverFactor = 0.55;
        public const double PostRange = 2.6;
        public const double TowerRange = 4.0;
        public const double LongestFight = 190.0;

        private const double BaseHitChance = 0.45;
        private const double HitChancePerLevel = 0.07;
        private const double HitChanceLostAtFullRange = 0.2;
        private const double HitChanceLostPerFoeLevel = 0.02;

        /// <summary>Nobody reloads like clockwork: each wait is 0.85 to 1.15 of the usual one.</summary>
        private const double QuickestReload = 0.85, ReloadSpread = 0.3;

        /// <summary>How close a raider must be to a building's edge to break it.</summary>
        private const double BreakingReach = 2.2;

        /// <summary>Raiders turn back after this share of the longest fight.</summary>
        private const double PatienceShare = 0.7;

        /// <summary>A bigger party than this wants to wreck two buildings before it leaves.</summary>
        private const int SmallParty = 4;

        private const double AutoStepSeconds = 0.25;

        private readonly SeededRandom _rng;
        private readonly int _raidersAtStart;

        public Skirmish(SeededRandom rng, IEnumerable<Fighter> fighters, IEnumerable<Structure> structures)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            Fighters = fighters.ToList();
            Structures = structures.ToList();
            _raidersAtStart = Fighters.Count(f => !f.Friendly);
            bool isWalled = Structures.Any(s => s.Wall);
            foreach (Fighter raider in Fighters.Where(f => !f.Friendly))
            {
                raider.Inside = !isWalled;
                raider.GoalId = NextGoal(raider);
            }
        }

        public List<Fighter> Fighters { get; }
        public List<Structure> Structures { get; }
        public double Clock { get; private set; }

        /// <summary>How much of a raider's aim is left on this ground. Cliffs and boulders favour whoever lives there.</summary>
        public double GroundCover = 1.0;

        /// <summary>How much longer than usual a building stands up to being broken into.</summary>
        public double WallFactor = 1.0;
        public bool Retreating { get; private set; }
        public bool Over { get; private set; }
        public int RaidersDown { get { return Fighters.Count(f => !f.Friendly && f.Down); } }

        public void Join(Fighter fighter)
        {
            if (!Over && Fighters.All(f => f.Id != fighter.Id)) Fighters.Add(fighter);
        }

        /// <summary>Plays the whole fight with nobody watching.</summary>
        public void RunToEnd()
        {
            while (!Over)
            {
                AutoMove(AutoStepSeconds);
                Step(AutoStepSeconds);
            }
        }

        public void Step(double dt)
        {
            if (Over || dt <= 0.0) return;
            Clock += dt;
            ForgetLastShots();
            foreach (Fighter fighter in Fighters.ToList())
            {
                if (fighter.Active) Act(fighter, dt);
            }

            List<Fighter> raiders = Fighters.Where(f => !f.Friendly && f.Active).ToList();
            if (!Retreating && HaveHadEnough(raiders.Count)) TurnBack(raiders);
            if (raiders.Count == 0 || Clock > LongestFight) Over = true;
        }

        private void ForgetLastShots()
        {
            foreach (Fighter fighter in Fighters)
            {
                fighter.ShotAt = null;
                fighter.Hit = false;
            }
        }

        /// <summary>Shoot whoever is in sight. A raider with nobody in sight breaks things.</summary>
        private void Act(Fighter fighter, double dt)
        {
            fighter.Wait -= dt;
            if (!fighter.Friendly && !fighter.Inside) FindTheGap(fighter);

            Fighter foe = NearestVisibleFoe(fighter);
            fighter.FoeId = foe?.Id;
            if (foe != null) ShootWhenReady(fighter, foe);
            else if (!fighter.Friendly) BreakThings(fighter, dt);
        }

        private void ShootWhenReady(Fighter shooter, Fighter foe)
        {
            if (shooter.Wait > 0.0) return;
            shooter.Wait = shooter.Reload * (QuickestReload + _rng.NextDouble() * ReloadSpread);
            shooter.ShotAt = foe.Id;
            shooter.Hit = _rng.NextDouble() < ChanceToHit(shooter, foe);
            if (!shooter.Hit) return;

            foe.Hp -= shooter.Damage;
            if (foe.Hp > 0.0) return;
            foe.Hp = 0.0;
            foe.Down = true;
        }

        private double ChanceToHit(Fighter shooter, Fighter foe)
        {
            double exposure = foe.Friendly ? (IsBehindCover(foe) ? CoverFactor : 1.0) * GroundCover : 1.0;
            double distance = Distance(shooter, foe);
            double skill = BaseHitChance
                + shooter.Level * HitChancePerLevel
                - distance / ReachOf(shooter) * HitChanceLostAtFullRange
                - foe.Level * HitChanceLostPerFoeLevel
                + shooter.Aim;
            return exposure * skill;
        }

        private void BreakThings(Fighter raider, double dt)
        {
            if (raider.GoalId == null) return;
            Structure goal = StructureById(raider.GoalId);
            bool isWalkingThroughTheHole = goal != null && goal.Wall && goal.Wrecked;
            if (isWalkingThroughTheHole) return;
            if (goal == null || goal.Wrecked)
            {
                raider.GoalId = Retreating ? null : NextGoal(raider);
                return;
            }
            if (Distance(raider, goal) > goal.Radius + BreakingReach) return;

            goal.Wear += dt / (SecondsToWreck * (goal.Wall ? goal.Strength : WallFactor));
            if (goal.Wear >= 1.0) goal.Wrecked = true;
        }

        /// <summary>Raiders are not fanatics: they came to do damage and go home.</summary>
        private bool HaveHadEnough(int raidersLeft)
        {
            bool hasLostMostOfThem = raidersLeft * 5 <= _raidersAtStart * 2;
            if (hasLostMostOfThem || Clock > LongestFight * PatienceShare) return true;

            int enoughDamage = _raidersAtStart > SmallParty ? 2 : 1;
            if (Structures.Count(s => s.Wrecked && !s.Wall) >= enoughDamage) return true;

            bool hasSomethingLeftToBreak = Structures.Any(s => s.Target && !s.Wrecked);
            return !hasSomethingLeftToBreak;
        }

        private void TurnBack(List<Fighter> raiders)
        {
            Retreating = true;
            foreach (Fighter raider in raiders) raider.GoalId = null;
        }

        private Structure StructureById(string id) { return Structures.FirstOrDefault(s => s.Id == id); }
    }
}
