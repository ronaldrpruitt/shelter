using System;
using Shelter.Logic.Colony;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Persistence
{
    /// <summary>
    /// Converts a live colony to a <see cref="ColonySnapshot"/> and back.
    ///
    /// DEFINITIONS ARE NOT SAVED, ONLY REFERENCED. A save records that module "gen1"
    /// is a Generator tier 1 — not what a Generator tier 1 costs or produces. That
    /// means rebalancing the catalog does not invalidate existing saves, which
    /// matters enormously when balance is still moving.
    /// </summary>
    public static class ColonySerializer
    {
        public static ColonySnapshot Capture(MarsColony colony, SeededRandom rng)
        {
            if (colony == null) throw new ArgumentNullException(nameof(colony));
            return SnapshotWriter.Write(colony, rng);
        }

        /// <summary>
        /// Rebuilds a colony from a snapshot. Returns the restored colony; the caller
        /// keeps the returned <paramref name="rng"/> so the timeline continues rather
        /// than forking.
        /// </summary>
        public static MarsColony Restore(ColonySnapshot snap, out SeededRandom rng)
        {
            if (snap == null) throw new ArgumentNullException(nameof(snap));
            if (snap.SchemaVersion != 1)
                throw new NotSupportedException("Save schema " + snap.SchemaVersion + " is not supported.");

            rng = new SeededRandom(snap.RandomSeed);
            rng.FastForwardTo(snap.RandomDraws);
            return SnapshotReader.Read(snap, rng);
        }
    }
}
