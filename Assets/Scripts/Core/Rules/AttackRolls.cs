using System;

namespace DnD4e.Core.Rules
{
    public enum AttackOutcome
    {
        Miss,
        Hit,
        CriticalHit,
    }

    /// <summary>One resolved attack roll against one target, with the full breakdown for the combat log.</summary>
    public readonly struct AttackRollResult
    {
        public int Natural { get; }
        public int Modifier { get; }
        public int Total => Natural + Modifier;
        public int Defense { get; }
        public int CriticalRangeMin { get; }
        public AttackOutcome Outcome { get; }
        /// <summary>Natural 20: hits regardless of the total.</summary>
        public bool AutomaticHit => Natural == 20;
        /// <summary>Natural 1: misses regardless of the total.</summary>
        public bool AutomaticMiss => Natural == 1;
        public bool IsHit => Outcome != AttackOutcome.Miss;

        internal AttackRollResult(int natural, int modifier, int defense, int criticalRangeMin, AttackOutcome outcome)
        {
            Natural = natural;
            Modifier = modifier;
            Defense = defense;
            CriticalRangeMin = criticalRangeMin;
            Outcome = outcome;
        }

        public override string ToString() =>
            $"d20 {Natural} {(Modifier >= 0 ? "+" : "-")} {Math.Abs(Modifier)} = {Total} vs {Defense}: {Outcome}";
    }

    /// <summary>
    /// Resolves an attack roll into miss, hit or critical hit.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §6 "Making Attacks (RC pp. 214–217)":
    /// - equal to or higher than the defense hits;
    /// - natural 1: automatic miss;
    /// - natural 20: automatic hit, and a critical hit only if the total would hit;
    /// - other natural rolls can score critical hits when an ability allows it, but only a natural 20 hits automatically.
    /// Expanded range: a roll inside it is a critical hit only if its total hits, otherwise a miss
    /// (Docs/Briefs/01_dice_and_attack_rolls.md §4 D2). Fumbles are not implemented (§4 D3).
    /// Roll once per target (Ref: Docs/RulesCorpus/10_runtime/01_gm_procedure.md "Resolving an Attack", step 4).
    /// </summary>
    public static class AttackRolls
    {
        public const int DefaultCriticalRangeMin = 20;

        /// <param name="natural">The natural d20 result, 1–20.</param>
        /// <param name="attackModifier">Net attack modifier including situational bonuses and penalties.</param>
        /// <param name="defense">The target's defense value.</param>
        /// <param name="criticalRangeMin">Lowest natural roll that can be a critical hit (20 normally; 19 for 19–20).</param>
        public static AttackRollResult Resolve(int natural, int attackModifier, int defense,
            int criticalRangeMin = DefaultCriticalRangeMin)
        {
            Checks.ValidateNatural(natural);
            if (criticalRangeMin < 2 || criticalRangeMin > 20)
                throw new ArgumentOutOfRangeException(nameof(criticalRangeMin), "Critical range must start between 2 and 20.");

            bool totalHits = natural + attackModifier >= defense;
            AttackOutcome outcome;

            if (natural == 1)
                outcome = AttackOutcome.Miss;
            else if (natural == 20)
                outcome = totalHits ? AttackOutcome.CriticalHit : AttackOutcome.Hit;
            else if (!totalHits)
                outcome = AttackOutcome.Miss;
            else
                outcome = natural >= criticalRangeMin ? AttackOutcome.CriticalHit : AttackOutcome.Hit;

            return new AttackRollResult(natural, attackModifier, defense, criticalRangeMin, outcome);
        }

        public static AttackRollResult Roll(IRandomProvider random, int attackModifier, int defense,
            int criticalRangeMin = DefaultCriticalRangeMin) =>
            Resolve(Dice.RollD20(random), attackModifier, defense, criticalRangeMin);

        /// <summary>
        /// Adventurer base attack modifier: one-half level + the power's ability modifier + other modifiers
        /// (racial, feat, enhancement, proficiency with a weapon power, and so on), stacked by the bonus rules.
        /// Monsters use the bonus printed in the stat block instead.
        /// Ref: Docs/RulesCorpus/04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md
        /// "Filling in the Numbers (RC pp. 79–80)".
        /// </summary>
        public static int AdventurerAttackModifier(int level, int abilityModifier, ModifierSet otherModifiers = null) =>
            RulesMath.HalfLevel(level) + abilityModifier + (otherModifiers?.Total ?? 0);

        /// <summary>Situational attack roll modifiers.
        /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §6 "Attack Roll Modifiers (RC pp. 217–221)".
        /// Deciding when each applies belongs to later systems.</summary>
        public static class Situational
        {
            public const int CombatAdvantage = 2;
            public const int AttackerProne = -2;
            public const int AttackerRestrained = -2;
            public const int PartialCover = -2;
            public const int SuperiorCover = -5;
            public const int PartialConcealment = -2;
            public const int TotalConcealment = -5;
            public const int LongRange = -2;
        }
    }
}
