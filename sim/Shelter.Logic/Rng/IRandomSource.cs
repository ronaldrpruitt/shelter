namespace Shelter.Logic.Rng
{
    /// <summary>
    /// Randomness is INJECTED, never taken from a global.
    ///
    /// Two reasons: tests must be deterministic (a failure model you cannot
    /// reproduce is a failure model you cannot balance), and a seeded run can be
    /// replayed exactly — which is how you debug "my colony died at sol 340".
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Uniform double in [0, 1).</summary>
        double NextDouble();

        /// <summary>Uniform integer in [minInclusive, maxExclusive).</summary>
        int NextInt(int minInclusive, int maxExclusive);
    }
}
