using System;

namespace DnD4e.Core.Rules
{
    /// <summary>
    /// Adventurer defenses: each is 10 + one-half level plus the listed parts, plus class, racial, feat,
    /// enhancement and other modifiers (passed in as a <see cref="ModifierSet"/>).
    /// Ref: Docs/RulesCorpus/04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md
    /// "Filling in the Numbers (RC pp. 79–80)".
    /// </summary>
    public static class Defenses
    {
        public static int Base(int level) => 10 + RulesMath.HalfLevel(level);

        /// <summary>AC: armor bonus + shield bonus; plus the higher of Dex or Int modifier in light or no armor.</summary>
        public static int ArmorClass(int level, int armorBonus, int shieldBonus, int dexModifier, int intModifier,
            bool lightOrNoArmor, ModifierSet other = null) =>
            Base(level) + armorBonus + shieldBonus + (lightOrNoArmor ? Math.Max(dexModifier, intModifier) : 0)
            + (other?.Total ?? 0);

        /// <summary>Fortitude: the higher of Str or Con modifier.</summary>
        public static int Fortitude(int level, int strModifier, int conModifier, ModifierSet other = null) =>
            Base(level) + Math.Max(strModifier, conModifier) + (other?.Total ?? 0);

        /// <summary>Reflex: the higher of Dex or Int modifier, plus shield bonus.</summary>
        public static int Reflex(int level, int dexModifier, int intModifier, int shieldBonus, ModifierSet other = null) =>
            Base(level) + Math.Max(dexModifier, intModifier) + shieldBonus + (other?.Total ?? 0);

        /// <summary>Will: the higher of Wis or Cha modifier.</summary>
        public static int Will(int level, int wisModifier, int chaModifier, ModifierSet other = null) =>
            Base(level) + Math.Max(wisModifier, chaModifier) + (other?.Total ?? 0);
    }
}
