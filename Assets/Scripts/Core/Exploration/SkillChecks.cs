using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Exploration
{
    /// <summary>
    /// Skill numbers for exploration. Ref: 01_core_mechanics_and_skills.md §3 "Skill Check Modifier (RC pp. 123–125)",
    /// "Difficulty Class by Level (RC p. 126)", "Opposed Checks, Taking 10, Passive Checks (RC pp. 127–128)".
    /// </summary>
    public static class SkillChecks
    {
        private static readonly int[,] DcTable =
        {
            { 8, 12, 19 }, { 9, 13, 20 }, { 9, 13, 21 }, { 10, 14, 21 }, { 10, 15, 22 }, { 11, 15, 23 }, { 11, 16, 23 },
            { 12, 16, 24 }, { 12, 17, 25 }, { 13, 18, 26 }, { 13, 19, 27 }, { 14, 20, 28 }, { 14, 20, 29 }, { 15, 21, 29 },
            { 15, 22, 30 }, { 16, 22, 31 }, { 16, 23, 31 }, { 17, 23, 32 }, { 17, 24, 33 }, { 18, 25, 34 }, { 19, 26, 35 },
            { 20, 27, 36 }, { 20, 27, 37 }, { 21, 28, 37 }, { 21, 29, 38 }, { 22, 29, 39 }, { 22, 30, 39 }, { 23, 30, 40 },
            { 23, 31, 41 }, { 24, 32, 42 },
        };

        private static int Row(int level) => Math.Max(1, Math.Min(30, level)) - 1;
        public static int EasyDc(int level) => DcTable[Row(level), 0];
        public static int ModerateDc(int level) => DcTable[Row(level), 1];
        public static int HardDc(int level) => DcTable[Row(level), 2];

        /// <summary>A hero's skill check modifier from its sheet (skill ids as in rules/skills.json).</summary>
        public static int HeroSkill(CharacterSheet sheet, string skillId) =>
            sheet.Skills.FirstOrDefault(s => string.Equals(s.Skill.Id, skillId, StringComparison.OrdinalIgnoreCase))?.Value.Total ?? 0;

        /// <summary>A hero's ability check modifier: ability modifier + one-half level (RC p. 26).</summary>
        public static int HeroAbilityCheck(CharacterSheet sheet, int level, Ability a) => sheet.Modifier(a) + level / 2;

        /// <summary>
        /// A monster's skill check modifier: as listed, or else its ability modifier plus one-half its level (the number a
        /// stat block prints beside each ability score) for the skill's key ability. Perception is always listed.
        /// </summary>
        public static int MonsterSkill(MonsterDefinition m, string skillName, Ability keyAbility)
        {
            if (string.Equals(skillName, "Perception", StringComparison.OrdinalIgnoreCase)) return m.Perception;
            foreach (var kv in m.Skills)
                if (string.Equals(kv.Key, skillName, StringComparison.OrdinalIgnoreCase)) return kv.Value;
            int score = m.AbilityScores.TryGetValue(keyAbility, out var v) ? v : 10;
            return RulesMath.AbilityModifier(score) + m.Level / 2;
        }

        public static int MonsterStealth(MonsterDefinition m) => MonsterSkill(m, "Stealth", Ability.Dexterity);

        /// <summary>Passive check: 10 + the skill modifier (taking 10).</summary>
        public static int Passive(int modifier) => 10 + modifier;

        /// <summary>
        /// Whether a Stealth result stays hidden from a passive Perception: it must beat it; a tie notices the creature only
        /// if the Perception modifier is higher than the Stealth modifier (RC p. 128).
        /// </summary>
        public static bool StaysHidden(int stealthResult, int stealthModifier, int passivePerception, int perceptionModifier)
        {
            if (stealthResult != passivePerception) return stealthResult > passivePerception;
            return perceptionModifier <= stealthModifier;
        }

        /// <summary>Perception modifier for monster readiness (02 §1 "Monster Readiness (DMG p. 36)").</summary>
        public static int ReadinessModifier(Readiness r) => r == Readiness.Asleep ? -5 : r == Readiness.Distracted ? -2 : 0;

        public static int D20(IRandomProvider random) => Dice.RollD20(random);
    }
}
