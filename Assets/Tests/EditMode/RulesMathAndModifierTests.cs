using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    public class RulesMathTests
    {
        // Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §2 "Ability Scores (RC pp. 62–65)"; §1 "Core Principles".
        [TestCase(10, 0)]
        [TestCase(11, 0)]
        [TestCase(12, 1)]
        [TestCase(18, 4)]
        [TestCase(19, 4)]
        [TestCase(35, 12)]
        [TestCase(40, 15)]
        [TestCase(9, -1)]
        [TestCase(8, -1)]
        [TestCase(7, -2)]
        [TestCase(1, -5)]
        public void AbilityModifier_RoundsDown(int score, int expected)
        {
            Assert.AreEqual(expected, RulesMath.AbilityModifier(score));
        }

        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 1)]
        [TestCase(30, 15)]
        public void HalfLevel_RoundsDown(int level, int expected)
        {
            Assert.AreEqual(expected, RulesMath.HalfLevel(level));
        }

        [TestCase(-3, 2, -2)]
        [TestCase(3, 2, 1)]
        [TestCase(-4, 2, -2)]
        public void FloorDiv(int v, int d, int expected) => Assert.AreEqual(expected, RulesMath.FloorDiv(v, d));
    }

    // Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Bonuses and Penalties (RC pp. 27–28)".
    public class ModifierSetTests
    {
        [Test]
        public void SameTypeBonuses_OnlyHighestApplies()
        {
            var s = new ModifierSet()
                .Add(2, BonusType.Power, "Aid")
                .Add(1, BonusType.Power, "Inspiring Word");
            Assert.AreEqual(2, s.Total);
        }

        [Test]
        public void DifferentTypes_Stack()
        {
            var s = new ModifierSet()
                .Add(2, BonusType.Power)
                .Add(1, BonusType.Feat)
                .Add(3, BonusType.Proficiency);
            Assert.AreEqual(6, s.Total);
        }

        [Test]
        public void UntypedBonuses_Stack_ExceptSameSource()
        {
            var s = new ModifierSet()
                .Add(2, BonusType.Untyped, "Combat advantage")
                .Add(1, BonusType.Untyped, "Charge")
                .Add(1, BonusType.Untyped, "Combat advantage");
            Assert.AreEqual(3, s.Total);
        }

        [Test]
        public void Penalties_Add_ExceptSameSource_WorstApplies()
        {
            var s = new ModifierSet()
                .Add(Modifier.Penalty(2, "Prone"))
                .Add(Modifier.Penalty(2, "Partial cover"))
                .Add(Modifier.Penalty(5, "Curse"))
                .Add(Modifier.Penalty(3, "Curse"));
            Assert.AreEqual(-9, s.Total);
            Assert.AreEqual(-9, s.TotalPenalty);
            Assert.AreEqual(0, s.TotalBonus);
        }

        [Test]
        public void PenaltiesHaveNoType()
        {
            // Two typed "penalties" of the same type still add: penalties ignore type.
            var s = new ModifierSet()
                .Add(-2, BonusType.Power, "A")
                .Add(-2, BonusType.Power, "B");
            Assert.AreEqual(-4, s.Total);
        }

        [Test]
        public void BonusesAndPenaltiesOffset()
        {
            var s = new ModifierSet()
                .Add(2, BonusType.Untyped, "Combat advantage")
                .Add(Modifier.Penalty(5, "Superior cover"));
            Assert.AreEqual(-3, s.Total);
        }

        [Test]
        public void Empty_IsZero() => Assert.AreEqual(0, new ModifierSet().Total);
    }

    // Ref: Docs/RulesCorpus/04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md "Filling in the Numbers (RC pp. 79–80)".
    public class DefenseTests
    {
        [Test]
        public void ArmorClass_LightArmorAddsHigherOfDexInt()
        {
            // Level 1, leather +2, no shield, Dex +3, Int +1.
            Assert.AreEqual(15, Defenses.ArmorClass(1, 2, 0, 3, 1, lightOrNoArmor: true));
        }

        [Test]
        public void ArmorClass_HeavyArmorIgnoresDexInt()
        {
            // Level 4, plate +8, heavy shield +2, Dex +1.
            Assert.AreEqual(22, Defenses.ArmorClass(4, 8, 2, 1, 0, lightOrNoArmor: false));
        }

        [Test]
        public void Fortitude_Reflex_Will()
        {
            Assert.AreEqual(14, Defenses.Fortitude(3, 3, 2));
            Assert.AreEqual(14, Defenses.Reflex(3, 1, 2, 1));
            Assert.AreEqual(12, Defenses.Will(3, 0, 1));
        }

        [Test]
        public void OtherModifiers_UseStackingRules()
        {
            var other = new ModifierSet()
                .Add(1, BonusType.Racial)
                .Add(2, BonusType.Enhancement)
                .Add(1, BonusType.Enhancement);
            Assert.AreEqual(10 + 0 + 2 + 3, Defenses.Will(1, 2, 0, other));
        }
    }
}
