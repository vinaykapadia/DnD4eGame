using System;

namespace DnD4e.Core.Rules
{
    /// <summary>A single d20 check against a target number.</summary>
    public readonly struct CheckResult
    {
        public int Natural { get; }
        public int Modifier { get; }
        public int Total => Natural + Modifier;
        public int Target { get; }
        public bool Success => Total >= Target;

        public CheckResult(int natural, int modifier, int target)
        {
            Natural = natural;
            Modifier = modifier;
            Target = target;
        }

        public override string ToString() =>
            $"d20 {Natural} {(Modifier >= 0 ? "+" : "-")} {Math.Abs(Modifier)} = {Total} vs {Target}: {(Success ? "success" : "failure")}";
    }

    public enum OpposedWinner
    {
        A,
        B,
    }

    /// <summary>Result of an opposed check, including any rerolls made to break a full tie.</summary>
    public sealed class OpposedCheckResult
    {
        public int NaturalA { get; }
        public int ModifierA { get; }
        public int NaturalB { get; }
        public int ModifierB { get; }
        public int TotalA => NaturalA + ModifierA;
        public int TotalB => NaturalB + ModifierB;
        public OpposedWinner Winner { get; }
        /// <summary>Number of rerolls made because both the totals and the modifiers were tied.</summary>
        public int Rerolls { get; }

        internal OpposedCheckResult(int naturalA, int modA, int naturalB, int modB, OpposedWinner winner, int rerolls)
        {
            NaturalA = naturalA;
            ModifierA = modA;
            NaturalB = naturalB;
            ModifierB = modB;
            Winner = winner;
            Rerolls = rerolls;
        }
    }

    /// <summary>
    /// d20 checks. Roll a d20, add modifiers, compare: equal or higher succeeds.
    /// Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Making Checks (RC pp. 22–26)".
    /// Natural 20 and natural 1 have no special effect on checks
    /// (Ref: Docs/RulesCorpus/10_runtime/01_gm_procedure.md §3 Dice; optional DMG p. 189 rule not implemented,
    /// Docs/Briefs/01_dice_and_attack_rolls.md §4 D3).
    /// </summary>
    public static class Checks
    {
        public static CheckResult Resolve(int natural, int modifier, int target)
        {
            ValidateNatural(natural);
            return new CheckResult(natural, modifier, target);
        }

        public static CheckResult Roll(IRandomProvider random, int modifier, int target) =>
            Resolve(Dice.RollD20(random), modifier, target);

        /// <summary>
        /// Opposed check: higher result wins; a tie goes to the higher modifier; if still tied, reroll.
        /// Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §3 "Opposed Checks, Taking 10, Passive Checks (RC pp. 127–128)".
        /// </summary>
        public static OpposedCheckResult RollOpposed(IRandomProvider random, int modifierA, int modifierB, int maxRerolls = 1000)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            for (int rerolls = 0; rerolls <= maxRerolls; rerolls++)
            {
                int a = Dice.RollD20(random);
                int b = Dice.RollD20(random);
                int totalA = a + modifierA;
                int totalB = b + modifierB;

                OpposedWinner? winner = null;
                if (totalA != totalB) winner = totalA > totalB ? OpposedWinner.A : OpposedWinner.B;
                else if (modifierA != modifierB) winner = modifierA > modifierB ? OpposedWinner.A : OpposedWinner.B;

                if (winner.HasValue)
                    return new OpposedCheckResult(a, modifierA, b, modifierB, winner.Value, rerolls);
            }
            throw new InvalidOperationException("Opposed check stayed tied after the maximum number of rerolls.");
        }

        internal static void ValidateNatural(int natural)
        {
            if (natural < 1 || natural > 20)
                throw new ArgumentOutOfRangeException(nameof(natural), "A natural d20 roll must be 1–20.");
        }
    }
}
