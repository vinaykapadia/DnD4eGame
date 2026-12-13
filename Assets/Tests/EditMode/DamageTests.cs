using DnD4e.Core.Combat;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Docs/RulesCorpus/02_combat_and_conditions.md §7 "Damage (RC pp. 222–226)"; Brief 02 §4 D1–D4.
    public class DamageCalculatorTests
    {
        private static DamageResult Calc(DamageInstance d, DamageTraits t = null, bool minion = false, bool insub = false, int extraAll = 0) =>
            DamageCalculator.Calculate(d, t ?? new DamageTraits(), minion, insub, extraAll);

        [Test]
        public void PlainDamage_PassesThrough()
        {
            Assert.AreEqual(9, Calc(new DamageInstance(9)).Final);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void ZeroOrNegative_IsNoDamage_D1(int amount)
        {
            var r = Calc(new DamageInstance(amount, DamageTypes.Fire), new DamageTraits().Vulnerable(DamageTypes.Fire, 5));
            Assert.AreEqual(0, r.Final);
            Assert.IsFalse(r.DealtDamage);
            Assert.AreEqual(DamageOutcomeReason.NoDamage, r.Reason);
        }

        [Test]
        public void Resistance_ReducesToMinimumZero()
        {
            var t = new DamageTraits().Resist(DamageTypes.Fire, 10);
            Assert.AreEqual(0, Calc(new DamageInstance(7, DamageTypes.Fire), t).Final);
            Assert.AreEqual(5, Calc(new DamageInstance(15, DamageTypes.Fire), t).Final);
        }

        [Test]
        public void SameTypeResistances_DontAdd()
        {
            var t = new DamageTraits().Resist(DamageTypes.Cold, 5).Resist(DamageTypes.Cold, 10).Resist(DamageTypes.Cold, 3);
            Assert.AreEqual(10, t.ResistanceAgainst(DamageTypes.Cold));
        }

        [Test]
        public void ResistAll_DoesntAddToSpecific()
        {
            var t = new DamageTraits().Resist(DamageTypes.Fire, 5).ResistAllDamage(3);
            Assert.AreEqual(5, t.ResistanceAgainst(DamageTypes.Fire));
            Assert.AreEqual(3, t.ResistanceAgainst(DamageTypes.Cold));
            Assert.AreEqual(3, t.ResistanceAgainst(DamageTypes.None));
        }

        [Test]
        public void CombinedTypes_NeedEveryResistance_LowestApplies()
        {
            var t = new DamageTraits().Resist(DamageTypes.Fire, 10).Resist(DamageTypes.Radiant, 5);
            Assert.AreEqual(5, t.ResistanceAgainst(DamageTypes.Fire | DamageTypes.Radiant));
            Assert.AreEqual(0, t.ResistanceAgainst(DamageTypes.Fire | DamageTypes.Cold));
        }

        [Test]
        public void Vulnerability_AddsAndAppliesInCombinedDamage()
        {
            var t = new DamageTraits().Vulnerable(DamageTypes.Radiant, 5).Vulnerable(DamageTypes.Radiant, 3);
            Assert.AreEqual(15, Calc(new DamageInstance(10, DamageTypes.Fire | DamageTypes.Radiant), t).Final);
        }

        [Test]
        public void VulnerabilitiesToDifferentTypes_EachAdd_D4()
        {
            var t = new DamageTraits().Vulnerable(DamageTypes.Fire, 5).Vulnerable(DamageTypes.Cold, 5);
            Assert.AreEqual(20, Calc(new DamageInstance(10, DamageTypes.Fire | DamageTypes.Cold), t).Final);
        }

        [Test]
        public void ResistAndVulnerableSameType_Offset()
        {
            var t = new DamageTraits().Resist(DamageTypes.Fire, 5).Vulnerable(DamageTypes.Fire, 10);
            Assert.AreEqual(15, Calc(new DamageInstance(10, DamageTypes.Fire), t).Final);
        }

        [Test]
        public void Immunity_NegatesItsType()
        {
            var r = Calc(new DamageInstance(20, DamageTypes.Fire), new DamageTraits().Immune(DamageTypes.Fire));
            Assert.AreEqual(0, r.Final);
            Assert.AreEqual(DamageOutcomeReason.Immune, r.Reason);
        }

        [Test]
        public void ImmunityToOneOfCombinedTypes_DoesntReduce_D3()
        {
            var t = new DamageTraits().Immune(DamageTypes.Fire);
            Assert.AreEqual(20, Calc(new DamageInstance(20, DamageTypes.Fire | DamageTypes.Radiant), t).Final);
            t.Immune(DamageTypes.Radiant);
            Assert.AreEqual(0, Calc(new DamageInstance(20, DamageTypes.Fire | DamageTypes.Radiant), t).Final);
        }

        [Test]
        public void UntypedDamage_IsNeverNegatedByImmunity()
        {
            var t = new DamageTraits().Immune(DamageTypes.Fire | DamageTypes.Cold);
            Assert.AreEqual(8, Calc(new DamageInstance(8), t).Final);
        }

        [Test]
        public void HalfDamage_AppliesAfterResistAndVulnerable_RoundsDown()
        {
            // 15 + 5 vulnerable - 3 resist = 17, half = 8.
            var t = new DamageTraits().Vulnerable(DamageTypes.Fire, 5).ResistAllDamage(3);
            var d = new DamageInstance(15, DamageTypes.Fire) { HalfDamage = true };
            Assert.AreEqual(8, Calc(d, t).Final);
        }

        [Test]
        public void WeakenedAttacker_HalvesAttackDamageOnly()
        {
            Assert.AreEqual(5, Calc(new DamageInstance(11) { AttackerWeakened = true }).Final);
            Assert.AreEqual(11, Calc(new DamageInstance(11, DamageTypes.None, DamageSource.Ongoing) { AttackerWeakened = true }).Final);
            Assert.AreEqual(11, Calc(new DamageInstance(11, DamageTypes.None, DamageSource.Other) { AttackerWeakened = true }).Final);
        }

        [Test]
        public void Insubstantial_HalvesAttackAndOngoing()
        {
            Assert.AreEqual(5, Calc(new DamageInstance(10), insub: true).Final);
            Assert.AreEqual(5, Calc(new DamageInstance(10, DamageTypes.None, DamageSource.Ongoing), insub: true).Final);
        }

        [Test]
        public void TwoHalvings_GiveAQuarter_D2()
        {
            // 15 -> 7 -> 3.
            var d = new DamageInstance(15) { AttackerWeakened = true };
            var r = Calc(d, insub: true);
            Assert.AreEqual(2, r.Halvings);
            Assert.AreEqual(3, r.Final);
        }

        [Test]
        public void Minion_TakesNoDamageFromMiss()
        {
            var r = Calc(new DamageInstance(10) { FromMiss = true, HalfDamage = true }, minion: true);
            Assert.AreEqual(0, r.Final);
            Assert.AreEqual(DamageOutcomeReason.MinionMiss, r.Reason);
        }

        [Test]
        public void ExtraResistAll_FromConditions_Applies()
        {
            Assert.AreEqual(5, Calc(new DamageInstance(25, DamageTypes.Fire), extraAll: 20).Final);
        }
    }
}
