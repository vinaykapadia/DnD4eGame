using DnD4e.Core.Combat;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Docs/RulesCorpus/02_combat_and_conditions.md §11 (RC pp. 256–261); 01 §8 (RU12 p. 49); Brief 02 §4 D5, D6.
    public class HitPointsTests
    {
        [Test]
        public void BloodiedAndSurgeValues_RoundDown()
        {
            var hp = new HitPoints(31, true, 8);
            Assert.AreEqual(15, hp.BloodiedValue);
            Assert.AreEqual(7, hp.SurgeValue);
            Assert.IsFalse(hp.IsBloodied);
            hp.TakeDamage(16);
            Assert.AreEqual(15, hp.Current);
            Assert.IsTrue(hp.IsBloodied);
        }

        [Test]
        public void TemporaryHitPoints_LostFirst_DontStack()
        {
            var hp = new HitPoints(30, true);
            hp.GainTemporary(5);
            hp.GainTemporary(8);
            hp.GainTemporary(3);
            Assert.AreEqual(8, hp.Temporary);
            var (absorbed, lost) = hp.TakeDamage(10);
            Assert.AreEqual(8, absorbed);
            Assert.AreEqual(2, lost);
            Assert.AreEqual(28, hp.Current);
            Assert.AreEqual(0, hp.Temporary);
        }

        [Test]
        public void TemporaryHitPoints_DontCountTowardBloodied()
        {
            var hp = new HitPoints(20, true);
            hp.TakeDamage(10);
            hp.GainTemporary(10);
            Assert.IsTrue(hp.IsBloodied);
        }

        [Test]
        public void Healing_CantExceedMaximum()
        {
            var hp = new HitPoints(20, true);
            hp.TakeDamage(5);
            Assert.AreEqual(5, hp.Heal(50));
            Assert.AreEqual(20, hp.Current);
        }

        [Test]
        public void Adventurer_AtZeroOrLess_IsDying()
        {
            var hp = new HitPoints(20, true, 5);
            hp.TakeDamage(23);
            Assert.AreEqual(-3, hp.Current);
            Assert.AreEqual(LifeState.Dying, hp.State);
        }

        [Test]
        public void Adventurer_DiesAtNegativeBloodiedValue()
        {
            var hp = new HitPoints(20, true, 5);
            hp.TakeDamage(29);
            Assert.AreEqual(LifeState.Dying, hp.State);
            hp.TakeDamage(1);
            Assert.AreEqual(-10, hp.Current);
            Assert.AreEqual(LifeState.Dead, hp.State);
        }

        [Test]
        public void HealingTheDying_CountsFromZero()
        {
            var hp = new HitPoints(20, true, 5);
            hp.TakeDamage(26);
            Assert.AreEqual(-6, hp.Current);
            hp.Heal(4);
            Assert.AreEqual(4, hp.Current);
            Assert.AreEqual(LifeState.Conscious, hp.State);
        }

        [Test]
        public void HealWithSurge_SpendsSurge()
        {
            var hp = new HitPoints(40, true, 2);
            hp.TakeDamage(30);
            Assert.IsTrue(hp.HealWithSurge(3));
            Assert.AreEqual(1, hp.SurgesRemaining);
            Assert.AreEqual(23, hp.Current);
        }

        [Test]
        public void HealWithSurge_NoSurgesWhileDying_RestoresToOne()
        {
            var hp = new HitPoints(20, true, 0);
            hp.TakeDamage(25);
            Assert.IsTrue(hp.HealWithSurge());
            Assert.AreEqual(1, hp.Current);
            Assert.AreEqual(LifeState.Conscious, hp.State);
        }

        [Test]
        public void HealWithSurge_NoSurgesWhileConscious_DoesNothing()
        {
            var hp = new HitPoints(20, true, 0);
            hp.TakeDamage(5);
            Assert.IsFalse(hp.HealWithSurge());
            Assert.AreEqual(15, hp.Current);
        }

        [Test]
        public void DeathSaves_ThreeFailuresKill()
        {
            var hp = new HitPoints(20, true, 5);
            hp.TakeDamage(20);
            Assert.AreEqual(DeathSaveOutcome.Failure, hp.MakeDeathSave(9));
            Assert.AreEqual(DeathSaveOutcome.NoChange, hp.MakeDeathSave(10));
            Assert.AreEqual(DeathSaveOutcome.NoChange, hp.MakeDeathSave(19));
            Assert.AreEqual(DeathSaveOutcome.Failure, hp.MakeDeathSave(1));
            Assert.AreEqual(DeathSaveOutcome.Died, hp.MakeDeathSave(5));
            Assert.IsTrue(hp.IsDead);
        }

        [Test]
        public void DeathSave_SaveBonusCounts()
        {
            var hp = new HitPoints(20, true, 5);
            hp.TakeDamage(20);
            Assert.AreEqual(DeathSaveOutcome.NoChange, hp.MakeDeathSave(8, 2));
            Assert.AreEqual(DeathSaveOutcome.Recovered, hp.MakeDeathSave(18, 2));
        }

        [Test]
        public void DeathSave_Twenty_SpendsSurgeFromZero()
        {
            var hp = new HitPoints(20, true, 2);
            hp.TakeDamage(26);
            Assert.AreEqual(DeathSaveOutcome.Recovered, hp.MakeDeathSave(20));
            Assert.AreEqual(5, hp.Current);
            Assert.AreEqual(1, hp.SurgesRemaining);
            Assert.AreEqual(LifeState.Conscious, hp.State);
        }

        [Test]
        public void DeathSave_TwentyWithNoSurges_RestoresToOne_D5()
        {
            var hp = new HitPoints(20, true, 0);
            hp.TakeDamage(26);
            Assert.AreEqual(DeathSaveOutcome.Recovered, hp.MakeDeathSave(20));
            Assert.AreEqual(1, hp.Current);
            Assert.AreEqual(LifeState.Conscious, hp.State);
        }

        [Test]
        public void Stabilized_StopsDeathSavesUntilDamaged()
        {
            var hp = new HitPoints(20, true, 2);
            hp.TakeDamage(22);
            hp.Stabilize();
            Assert.AreEqual(DeathSaveOutcome.NotRequired, hp.MakeDeathSave(1));
            Assert.AreEqual(-2, hp.Current);
            hp.TakeDamage(1);
            Assert.IsTrue(hp.NeedsDeathSave);
        }

        [Test]
        public void Regeneration_OnlyAtOneOrMore()
        {
            var hp = new HitPoints(20, true, 2);
            hp.TakeDamage(10);
            Assert.AreEqual(5, hp.Regenerate(5));
            hp.TakeDamage(20);
            Assert.AreEqual(0, hp.Regenerate(5));
        }

        [Test]
        public void Monster_DiesAtZero_D6()
        {
            var hp = new HitPoints(30, false);
            hp.TakeDamage(30);
            Assert.AreEqual(LifeState.Dead, hp.State);
            Assert.IsFalse(hp.IsBloodied);
        }

        [Test]
        public void Monster_CanBeKnockedOut_D6()
        {
            var hp = new HitPoints(30, false);
            hp.TakeDamage(35, knockOutIfDropped: true);
            Assert.AreEqual(LifeState.KnockedOut, hp.State);
            hp.Heal(3);
            Assert.AreEqual(3, hp.Current);
            Assert.AreEqual(LifeState.Conscious, hp.State);
        }

        [Test]
        public void Dead_CantBeHealed()
        {
            var hp = new HitPoints(10, false);
            hp.TakeDamage(10);
            Assert.AreEqual(0, hp.Heal(5));
            Assert.IsTrue(hp.IsDead);
        }
    }
}
