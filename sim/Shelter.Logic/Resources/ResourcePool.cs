using System;
using System.Collections.Generic;

namespace Shelter.Logic.Resources
{
    /// <summary>
    /// The colony's resource stores and their caps.
    ///
    /// Caps matter as much as amounts: a discovery that raises a cap (an ice mine,
    /// a new habitat) is the game's primary progression beat. See GAME-PLAN.md §3,
    /// "Discoveries raise CAPS, not income".
    /// </summary>
    public sealed class ResourcePool
    {
        /// <summary>Every value of <see cref="ResourceKind"/>, cached to avoid repeated reflection.</summary>
        public static readonly ResourceKind[] AllKinds =
            (ResourceKind[])Enum.GetValues(typeof(ResourceKind));

        private readonly Dictionary<ResourceKind, double> _amounts =
            new Dictionary<ResourceKind, double>();
        private readonly Dictionary<ResourceKind, double> _caps =
            new Dictionary<ResourceKind, double>();

        public ResourcePool()
        {
            for (int i = 0; i < AllKinds.Length; i++)
            {
                _amounts[AllKinds[i]] = 0.0;
                _caps[AllKinds[i]] = 0.0;
            }
        }

        /// <summary>Current stored amount. Never negative.</summary>
        public double AmountOf(ResourceKind kind) { return _amounts[kind]; }

        /// <summary>Maximum storable amount. Raised by building storage or by discoveries.</summary>
        public double CapOf(ResourceKind kind) { return _caps[kind]; }

        /// <summary>Fraction of capacity filled, 0..1. Zero when the cap is zero.</summary>
        public double FractionOf(ResourceKind kind)
        {
            return _caps[kind] <= 0.0 ? 0.0 : _amounts[kind] / _caps[kind];
        }

        public void SetCap(ResourceKind kind, double cap)
        {
            if (cap < 0.0) throw new ArgumentOutOfRangeException(nameof(cap), "Cap cannot be negative.");
            _caps[kind] = cap;
            // Lowering a cap spills the excess rather than leaving an over-full store.
            if (_amounts[kind] > cap) _amounts[kind] = cap;
        }

        public void RaiseCap(ResourceKind kind, double delta) { SetCap(kind, _caps[kind] + delta); }

        /// <summary>
        /// Adds resource, clamped to the cap. Returns the amount that did NOT fit, so
        /// callers can surface waste from over-production.
        /// </summary>
        public double Add(ResourceKind kind, double amount)
        {
            if (amount < 0.0) throw new ArgumentOutOfRangeException(nameof(amount), "Use Consume for negative deltas.");
            double space = Math.Max(0.0, _caps[kind] - _amounts[kind]);
            double stored = Math.Min(space, amount);
            _amounts[kind] += stored;
            return amount - stored;
        }

        /// <summary>
        /// Removes up to <paramref name="amount"/>. Returns the SHORTFALL — how much could
        /// not be met; zero means fully satisfied. The store never goes negative: unmet
        /// demand is a consequence for the caller to apply, not a negative balance.
        /// </summary>
        public double Consume(ResourceKind kind, double amount)
        {
            if (amount < 0.0) throw new ArgumentOutOfRangeException(nameof(amount), "Use Add for positive deltas.");
            double taken = Math.Min(_amounts[kind], amount);
            _amounts[kind] -= taken;
            return amount - taken;
        }

        /// <summary>True when the store holds at least <paramref name="amount"/>.</summary>
        public bool Has(ResourceKind kind, double amount) { return _amounts[kind] >= amount; }

        /// <summary>Immutable copy of current amounts, for reporting and tests.</summary>
        public Dictionary<ResourceKind, double> Snapshot()
        {
            return new Dictionary<ResourceKind, double>(_amounts);
        }
    }
}
