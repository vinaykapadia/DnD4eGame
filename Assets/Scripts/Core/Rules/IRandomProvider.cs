using System;

namespace DnD4e.Core.Rules
{
    /// <summary>
    /// Source of random integers for every roll in the rules engine.
    /// Injected so rules can be tested deterministically (CLAUDE.md §4).
    /// </summary>
    public interface IRandomProvider
    {
        /// <summary>Returns a uniformly distributed integer in [minInclusive, maxInclusive].</summary>
        int NextInclusive(int minInclusive, int maxInclusive);
    }

    /// <summary>
    /// Default provider backed by <see cref="System.Random"/>. A fixed seed reproduces a sequence.
    /// Results are never altered after rolling.
    /// Ref: Docs/RulesCorpus/10_runtime/01_gm_procedure.md §3 Dice, "Rolling Dice" (fair source, no fudging).
    /// </summary>
    public sealed class SeededRandomProvider : IRandomProvider
    {
        private readonly Random _random;

        public SeededRandomProvider(int seed)
        {
            _random = new Random(seed);
        }

        public SeededRandomProvider()
        {
            _random = new Random();
        }

        public int NextInclusive(int minInclusive, int maxInclusive)
        {
            if (maxInclusive < minInclusive)
                throw new ArgumentOutOfRangeException(nameof(maxInclusive), "max must be >= min.");
            if (maxInclusive == int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(maxInclusive), "max must be below int.MaxValue.");
            return _random.Next(minInclusive, maxInclusive + 1);
        }
    }
}
