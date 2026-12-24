using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Conflict;
using Shelter.Logic.Outposts;
using Shelter.Logic.Resources;

namespace Shelter.Logic.Colony
{
    /// <summary>One building of a base that used to be theirs, and what it does for you.</summary>
    public sealed class WonBuilding
    {
        public RivalBuilding Place;

        /// <summary>What it makes. Null for the ones that help in another way.</summary>
        public ResourceKind? Kind;
        public double PerSol;

        /// <summary>Somebody has to work in it.</summary>
        public bool NeedsWorker;
        public bool Works;
    }

    /// <summary>
    /// A COLONY YOU TOOK OVER STAYS WHAT IT WAS (asked for, 2026-12-23: "Am I taking over their production from each
    /// individual buildings?"). The buildings stand where they stood, and each does something for you. Their own
    /// people go on running them: all of them after a deal, and after a war they come back one by one.
    /// </summary>
    public sealed partial class MarsColony
    {
        private const int StayAfterWar = 1, SolsUntilAnotherReturns = 12;
        private const int UsualSize = 5; // for saves from before this was kept
        private const double InstituteHelps = .75, BarracksHolds = 1.5, TurretHolds = 2.0, WallHolds = 3.0;

        public bool IsWonBase(OutpostInstance outpost) { return outpost.Definition == OutpostCatalog.CapturedBase; }

        private void MoveIn(Rival rival, bool inPeace)
        {
            AddOutpost(new OutpostInstance("won-" + rival.Id, OutpostCatalog.CapturedBase)
            {
                SiteId = rival.Id,
                Size = Math.Max(1, rival.Peak),
                Locals = inPeace ? OutpostCatalog.CapturedBase.CrewSlots : StayAfterWar,
            });
        }

        /// <summary>Saves from when a base was one lump: it gets its buildings, and people to run them.</summary>
        internal void SettleOldBases()
        {
            foreach (OutpostInstance home in _outposts.Where(o => IsWonBase(o) && o.Size == 0))
            {
                home.Size = Math.Max(UsualSize, RivalById(home.SiteId)?.Peak ?? 0);
                home.Locals = Math.Max(0, home.Definition.CrewSlots - home.AssignedCrewIds.Count);
            }
        }

        /// <summary>Everything that stands there. Empty for a place you built yourself.</summary>
        public List<WonBuilding> BuildingsAt(OutpostInstance outpost)
        {
            var found = new List<WonBuilding>();
            if (!IsWonBase(outpost)) return found;
            Rival rival = RivalById(outpost.SiteId);
            Func<string, bool> isDown = name => rival != null && IsDown(rival, name);
            List<RivalBuilding> places = RivalBase.LayOut(outpost.SiteId, outpost.Size, isDown);
            int workers = outpost.Workers;
            foreach (KeyValuePair<string, ResourceKind?> job in RivalBase.Works)
            {
                bool works = !isDown(job.Key) && workers-- > 0;
                double rated = 0.0;
                if (job.Value.HasValue) outpost.Definition.ProductionPerSol.TryGetValue(job.Value.Value, out rated);
                RivalBuilding place = places.First(p => p.Name == job.Key);
                found.Add(new WonBuilding { Place = place, Kind = job.Value, PerSol = rated, NeedsWorker = true, Works = works });
            }
            foreach (RivalBuilding place in places.Where(p => found.All(f => f.Place != p)))
                found.Add(new WonBuilding { Place = place, Works = !outpost.Silent && !isDown(place.Name) });
            foreach (RivalBuilding place in RivalBase.LayOutAdded(outpost.Added))
            {
                WonWork work = WonWork.Find(place.Name);
                found.Add(new WonBuilding { Place = place, Kind = work.Kind, PerSol = work.PerSol, Works = !outpost.Silent });
            }
            return found;
        }

        /// <summary>What a place of ours brings in this sol.</summary>
        public double MakesNow(OutpostInstance outpost, ResourceKind kind)
        {
            if (IsWonBase(outpost))
                return BuildingsAt(outpost).Where(b => b.Works && b.Kind == kind).Sum(b => b.PerSol);
            return outpost.Definition.ProductionPerSol.TryGetValue(kind, out double rated) ? rated * outpost.StaffingFraction : 0.0;
        }

        private bool HasWorking(OutpostInstance outpost, string building)
        {
            return BuildingsAt(outpost).Any(b => b.Works && b.Place.Name == building);
        }

        /// <summary>What their institutes add to your research.</summary>
        private double StudyElsewhere
        {
            get { return InstituteHelps * _outposts.Count(o => HasWorking(o, RivalBase.Institute)); }
        }

        /// <summary>Their old barracks and turret keep raiders away, with or without guards of yours.</summary>
        private double WallsOf(OutpostInstance outpost)
        {
            return (HasWorking(outpost, RivalBase.Barracks) ? BarracksHolds : 0.0)
                + (HasWorking(outpost, RivalBase.Turret) ? TurretHolds : 0.0)
                + (HasWorking(outpost, RivalBase.Wall) ? WallHolds : 0.0);
        }

        private void AdvanceWonBases(TickReport report)
        {
            foreach (OutpostInstance home in _outposts.Where(o => o.Work != null)) AdvanceWork(home, report);
            foreach (OutpostInstance home in _outposts.Where(o => IsWonBase(o) && !o.Silent))
            {
                if (home.Locals + home.AssignedCrewIds.Count >= home.Definition.CrewSlots) continue;
                if (Sol % SolsUntilAnotherReturns == 0) home.Locals++;
            }
        }
    }
}
