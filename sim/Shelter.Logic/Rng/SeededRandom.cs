using System;

namespace Shelter.Logic.Rng
{
    /// <summary>
    /// Deterministic <see cref="IRandomSource"/> backed by a seeded PRNG.
    ///
    /// Counts its draws so a save can restore the generator's POSITION, not just its
    /// seed. Without that, loading a game silently forks the timeline — the same
    /// colony would suffer different failures, and "my colony died at sol 340" would
    /// stop being reproducible.
    /// </summary>
    public sealed class SeededRandom : IRandomSource
    {
        private Random _random;

        public SeededRandom(int seed)
        {
            Seed = seed;
            _random = new Random(seed);
            Draws = 0;
        }

        public int Seed { get; }

        /// <summary>Values taken so far. Persisted, and replayed on load.</summary>
        public int Draws { get; private set; }

        public double NextDouble() { Draws++; return _random.NextDouble(); }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            Draws++;
            return _random.Next(minInclusive, maxExclusive);
        }

        /// <summary>
        /// Winds the generator forward to a recorded position. O(n) in the draw count,
        /// which is irrelevant at save-file scale and far simpler than serialising
        /// System.Random's internal state.
        /// </summary>
        public void FastForwardTo(int draws)
        {
            _random = new Random(Seed);
            Draws = 0;
            for (int i = 0; i < draws; i++) NextDouble();
        }
    }

    /// <summary>
    /// Always returns a fixed value. Lets a test force a failure roll to succeed or
    /// fail without probing the PRNG's internals.
    /// </summary>
    public sealed class FixedRandom : IRandomSource
    {
        private readonly double _value;

        public FixedRandom(double value) { _value = value; }

        public double NextDouble() { return _value; }

        public int NextInt(int minInclusive, int maxExclusive) { return minInclusive; }
    }
}
