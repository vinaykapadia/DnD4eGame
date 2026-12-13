using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DnD4e.Core.Rules
{
    /// <summary>
    /// A dice expression of the form XdY + Z.
    /// Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Dice Notation (PHB p. 8)".
    /// Any die size of 2 or more is a uniform roll from 1 to N (Docs/Briefs/01_dice_and_attack_rolls.md §4 D4).
    /// </summary>
    public readonly struct DiceExpression : IEquatable<DiceExpression>
    {
        private static readonly Regex Pattern = new Regex(
            @"^\s*(?<count>\d*)\s*[dD]\s*(?<sides>\d+)\s*(?:(?<sign>[+-])\s*(?<mod>\d+))?\s*$",
            RegexOptions.CultureInvariant);

        public int Count { get; }
        public int Sides { get; }
        public int Modifier { get; }

        public DiceExpression(int count, int sides, int modifier = 0)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Dice count can't be negative.");
            if (sides < 2) throw new ArgumentOutOfRangeException(nameof(sides), "A die needs at least 2 sides.");
            Count = count;
            Sides = sides;
            Modifier = modifier;
        }

        /// <summary>Parses "3d8 + 5", "d20", "1d4-1". A missing count means 1.</summary>
        public static DiceExpression Parse(string text)
        {
            if (!TryParse(text, out var result))
                throw new FormatException($"Not a dice expression: '{text}'.");
            return result;
        }

        public static bool TryParse(string text, out DiceExpression result)
        {
            result = default;
            if (text == null) return false;
            var m = Pattern.Match(text);
            if (!m.Success) return false;

            int count = m.Groups["count"].Value.Length == 0
                ? 1
                : int.Parse(m.Groups["count"].Value, CultureInfo.InvariantCulture);
            int sides = int.Parse(m.Groups["sides"].Value, CultureInfo.InvariantCulture);
            int mod = 0;
            if (m.Groups["mod"].Success)
            {
                mod = int.Parse(m.Groups["mod"].Value, CultureInfo.InvariantCulture);
                if (m.Groups["sign"].Value == "-") mod = -mod;
            }
            if (sides < 2) return false;
            result = new DiceExpression(count, sides, mod);
            return true;
        }

        /// <summary>Smallest possible total.</summary>
        public int Minimum => Count + Modifier;

        /// <summary>
        /// Largest possible total, used for critical hit damage ("maximum damage, no damage roll").
        /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §6 "Making Attacks (RC pp. 214–217)".
        /// </summary>
        public int Maximum => Count * Sides + Modifier;

        public DiceRoll Roll(IRandomProvider random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var dice = new int[Count];
            int sum = 0;
            for (int i = 0; i < Count; i++)
            {
                dice[i] = random.NextInclusive(1, Sides);
                sum += dice[i];
            }
            return new DiceRoll(this, dice, sum + Modifier);
        }

        public override string ToString()
        {
            string core = $"{Count}d{Sides}";
            if (Modifier > 0) return $"{core} + {Modifier}";
            if (Modifier < 0) return $"{core} - {-Modifier}";
            return core;
        }

        public bool Equals(DiceExpression other) =>
            Count == other.Count && Sides == other.Sides && Modifier == other.Modifier;

        public override bool Equals(object obj) => obj is DiceExpression other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Count;
                h = h * 397 ^ Sides;
                h = h * 397 ^ Modifier;
                return h;
            }
        }
    }

    /// <summary>The result of rolling a <see cref="DiceExpression"/>: each die, plus the total.</summary>
    public sealed class DiceRoll
    {
        public DiceExpression Expression { get; }
        public IReadOnlyList<int> Dice { get; }
        public int Total { get; }

        internal DiceRoll(DiceExpression expression, IReadOnlyList<int> dice, int total)
        {
            Expression = expression;
            Dice = dice;
            Total = total;
        }

        public override string ToString() =>
            $"{Expression}: [{string.Join(", ", Dice)}] = {Total}";
    }

    /// <summary>Common single rolls.</summary>
    public static class Dice
    {
        public static readonly DiceExpression D20 = new DiceExpression(1, 20);

        /// <summary>Rolls one d20 and returns the natural result.</summary>
        public static int RollD20(IRandomProvider random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return random.NextInclusive(1, 20);
        }

        /// <summary>
        /// Percentile roll: one d10 for tens, one for ones, giving 1–100.
        /// Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Dice Notation (PHB p. 8)":
        /// two 10s = 100; otherwise a 10 on the tens die counts as 0.
        /// The rule doesn't state the ones die separately; a 10 on it is read as 0, the only reading
        /// that keeps "two 10s = 100" and the stated 1–100 range (e.g. tens 3, ones 10 = 30).
        /// </summary>
        public static int RollPercentile(IRandomProvider random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            int tens = random.NextInclusive(1, 10);
            int ones = random.NextInclusive(1, 10);
            return PercentileFromDice(tens, ones);
        }

        /// <summary>Combines two natural d10 results into a percentile value (see <see cref="RollPercentile"/>).</summary>
        public static int PercentileFromDice(int tensDie, int onesDie)
        {
            if (tensDie < 1 || tensDie > 10) throw new ArgumentOutOfRangeException(nameof(tensDie));
            if (onesDie < 1 || onesDie > 10) throw new ArgumentOutOfRangeException(nameof(onesDie));
            if (tensDie == 10 && onesDie == 10) return 100;
            int t = tensDie == 10 ? 0 : tensDie;
            int o = onesDie == 10 ? 0 : onesDie;
            return t * 10 + o;
        }
    }
}
