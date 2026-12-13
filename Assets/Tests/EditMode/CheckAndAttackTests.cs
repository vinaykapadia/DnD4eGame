using System;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Making Checks (RC pp. 22–26)"; §3 "Opposed Checks (RC pp. 127–128)".
    public class CheckTests
    {
        [TestCase(10, 5, 15, true)]
        [TestCase(9, 5, 15, false)]
        [TestCase(20, 0, 25, false)] // no natural-20 rule on checks
        [TestCase(1, 20, 15, true)]  // no natural-1 rule on checks
        public void Check_EqualOrHigherSucceeds(int natural, int mod, int target, bool success)
        {
            Assert.AreEqual(success, Checks.Resolve(natural, mod, target).Success);
        }

        [Test]
        public void Check_RejectsImpossibleNatural()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Checks.Resolve(0, 0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => Checks.Resolve(21, 0, 10));
        }

        [Test]
        public void Opposed_HigherTotalWins()
        {
            var r = Checks.RollOpposed(new ScriptedRandomProvider(12, 15), 5, 1);
            Assert.AreEqual(OpposedWinner.A, r.Winner);
            Assert.AreEqual(0, r.Rerolls);
        }

        [Test]
        public void Opposed_TieGoesToHigherModifier()
        {
            var r = Checks.RollOpposed(new ScriptedRandomProvider(14, 10), 2, 6);
            Assert.AreEqual(16, r.TotalA);
            Assert.AreEqual(16, r.TotalB);
            Assert.AreEqual(OpposedWinner.B, r.Winner);
        }

        [Test]
        public void Opposed_FullTieRerolls()
        {
            var rng = new ScriptedRandomProvider(10, 10, 7, 12);
            var r = Checks.RollOpposed(rng, 3, 3);
            Assert.AreEqual(1, r.Rerolls);
            Assert.AreEqual(OpposedWinner.B, r.Winner);
            Assert.AreEqual(0, rng.Remaining);
        }
    }

    // Ref: Docs/RulesCorpus/02_combat_and_conditions.md §6 "Making Attacks (RC pp. 214–217)"; Brief 01 §4 D2, D3.
    public class AttackRollTests
    {
        [Test]
        public void TotalEqualToDefense_Hits()
        {
            var r = AttackRolls.Resolve(10, 6, 16);
            Assert.AreEqual(AttackOutcome.Hit, r.Outcome);
            Assert.AreEqual(16, r.Total);
        }

        [Test]
        public void TotalBelowDefense_Misses()
        {
            Assert.AreEqual(AttackOutcome.Miss, AttackRolls.Resolve(9, 6, 16).Outcome);
        }

        [Test]
        public void Natural20_ThatWouldHit_IsCritical()
        {
            var r = AttackRolls.Resolve(20, 5, 25);
            Assert.AreEqual(AttackOutcome.CriticalHit, r.Outcome);
            Assert.IsTrue(r.AutomaticHit);
        }

        [Test]
        public void Natural20_ThatWouldMiss_IsNormalHit()
        {
            var r = AttackRolls.Resolve(20, 2, 30);
            Assert.AreEqual(AttackOutcome.Hit, r.Outcome);
            Assert.IsTrue(r.IsHit);
        }

        [Test]
        public void Natural1_AlwaysMisses_EvenIfTotalWouldHit()
        {
            var r = AttackRolls.Resolve(1, 30, 15);
            Assert.AreEqual(AttackOutcome.Miss, r.Outcome);
            Assert.IsTrue(r.AutomaticMiss);
        }

        [Test]
        public void ExpandedCritRange_19ThatHits_IsCritical()
        {
            Assert.AreEqual(AttackOutcome.CriticalHit, AttackRolls.Resolve(19, 5, 20, criticalRangeMin: 19).Outcome);
        }

        [Test]
        public void ExpandedCritRange_19ThatMisses_IsMiss()
        {
            var r = AttackRolls.Resolve(19, 0, 25, criticalRangeMin: 19);
            Assert.AreEqual(AttackOutcome.Miss, r.Outcome);
            Assert.IsFalse(r.AutomaticHit);
        }

        [Test]
        public void Natural19_WithoutExpandedRange_IsNormalHit()
        {
            Assert.AreEqual(AttackOutcome.Hit, AttackRolls.Resolve(19, 5, 20).Outcome);
        }

        [Test]
        public void Roll_UsesOneD20()
        {
            var rng = new ScriptedRandomProvider(20);
            var r = AttackRolls.Roll(rng, 4, 18);
            Assert.AreEqual(AttackOutcome.CriticalHit, r.Outcome);
            Assert.AreEqual(0, rng.Remaining);
        }

        [Test]
        public void InvalidInputs_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AttackRolls.Resolve(0, 0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => AttackRolls.Resolve(10, 0, 10, criticalRangeMin: 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => AttackRolls.Resolve(10, 0, 10, criticalRangeMin: 21));
        }

        [Test]
        public void AdventurerAttackModifier_HalfLevelPlusAbilityPlusStackedBonuses()
        {
            // Level 5 fighter, Str 18 (+4), longsword proficiency +3, +1 magic weapon enhancement.
            var other = new ModifierSet()
                .Add(3, BonusType.Proficiency, "Longsword")
                .Add(1, BonusType.Enhancement, "+1 longsword");
            Assert.AreEqual(2 + 4 + 3 + 1, AttackRolls.AdventurerAttackModifier(5, RulesMath.AbilityModifier(18), other));
        }

        [Test]
        public void SituationalModifiers_FeedAttackTotal()
        {
            // +8 attack, combat advantage, target in partial cover: net +8, roll 9 vs AC 17 hits.
            var mods = new ModifierSet()
                .Add(AttackRolls.Situational.CombatAdvantage, BonusType.Untyped, "Combat advantage")
                .Add(Modifier.Penalty(-AttackRolls.Situational.PartialCover, "Partial cover"));
            var r = AttackRolls.Resolve(9, 8 + mods.Total, 17);
            Assert.AreEqual(AttackOutcome.Hit, r.Outcome);
        }

        [Test]
        public void CriticalDamage_IsDiceMaximum()
        {
            // 2[W] longsword (d8) + 4: maximum 20.
            Assert.AreEqual(20, new DiceExpression(2, 8, 4).Maximum);
        }
    }
}
