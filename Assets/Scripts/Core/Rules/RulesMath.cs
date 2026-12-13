using System;

namespace DnD4e.Core.Rules
{
    /// <summary>
    /// Shared arithmetic. "Always round down", even for one-half or more, unless told otherwise.
    /// Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Core Principles (RC p. 29)".
    /// Round down is floor: C# integer division truncates toward zero, so it is not used directly.
    /// </summary>
    public static class RulesMath
    {
        /// <summary>Floor of value / divisor for a positive divisor.</summary>
        public static int FloorDiv(int value, int divisor)
        {
            if (divisor <= 0) throw new ArgumentOutOfRangeException(nameof(divisor), "Divisor must be positive.");
            int q = value / divisor;
            if (value % divisor != 0 && value < 0) q--;
            return q;
        }

        /// <summary>One-half level, rounded down.
        /// Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Making Checks (RC pp. 22–26)".</summary>
        public static int HalfLevel(int level)
        {
            if (level < 0) throw new ArgumentOutOfRangeException(nameof(level), "Level can't be negative.");
            return FloorDiv(level, 2);
        }

        /// <summary>Ability modifier = (score − 10) ÷ 2, rounded down; continues past the printed table.
        /// Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §2 "Ability Scores (RC pp. 62–65)".</summary>
        public static int AbilityModifier(int score) => FloorDiv(score - 10, 2);
    }
}
