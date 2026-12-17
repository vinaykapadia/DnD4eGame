using System;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>The PHB2 invoker (PHB2 pp. 100-117; Docs/RulesCorpus .../04_classes_divine/invoker.md).</summary>
    public class InvokerTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>The d20 is the given number; every other die rolls 4.</summary>
        private sealed class Flat : IRandomProvider
        {
            private readonly int _d20;
            public Flat(int d20) => _d20 = d20;
            public int NextInclusive(int min, int max) => max == 20 ? _d20 : Math.Max(min, Math.Min(max, 4));
        }

        private static Combatant Invoker(BattleGrid g, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-invoker"), Lib, Scenario.PartySide, "I");
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, string name, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string id, params Combatant[] targets)
        {
            var p = Lib.Power(id);
            Assert.IsNull(p.Unsupported, $"{id}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, new Flat(15), new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        [Test]
        public void TheClass_LoadsWithItsCovenantsAndChannelDivinity()
        {
            var cls = Lib.Class("invoker");
            Assert.AreEqual("Controller", cls.Role.ToString());
            var c = HeroFactory.Create(Lib.Hero("example-invoker"), Lib);
            Assert.IsTrue(c.Has(ClassFeature.CovenantOfWrath));
            Assert.IsFalse(c.Has(ClassFeature.CovenantOfPreservation));
            Assert.IsTrue(c.Powers.IsRegistered("invoker-armor-of-wrath"));
            Assert.IsTrue(c.Powers.IsRegistered("invoker-rebuke-undead"));
        }

        [Test]
        public void EveryInvokerEntry_CitesPhb2()
        {
            Assert.IsTrue(Lib.Powers.Where(p => p.Owner == "invoker").All(p => p.Source.Book == "PHB2"));
            Assert.AreEqual(86, Lib.Powers.Count(p => p.Owner == "invoker"));
            Assert.AreEqual(4, Lib.ParagonPaths.Count(p => p.Class == "invoker"));
        }

        [Test]
        public void ArmorOfWrath_IsAnImmediateReactionToAnEnemyHittingYou()
        {
            var p = Lib.Power("invoker-armor-of-wrath");
            Assert.IsNull(p.Unsupported);
            Assert.AreEqual(TriggerKind.EnemyHitsYouWithin, p.Trigger);
            Assert.AreEqual(5, p.Range.Size);
        }

        [Test]
        public void CovenantOfWrath_AddsOneToDamageForEachEnemyAttacked()
        {
            var g = new BattleGrid(12, 12);
            var user = Invoker(g, 5, 5);
            var a = Kobold(g, "A", 8, 5);
            var b = Kobold(g, "B", 8, 6);
            int wis = user.AbilityModifier(Ability.Wisdom);
            // Thunder of judgment against one creature: 2d6 + Wisdom (dice roll 4), plus 1 for the one enemy.
            var one = Use(g, user, "invoker-thunder-of-judgment", a);
            Assert.IsTrue(one.Targets[0].Hit);
            Assert.AreEqual(4 + 4 + wis + 1, one.Targets[0].Damage.Sum(d => d.Final));
            // Against two: 1d6 + Wisdom each, plus 2.
            user.Powers.Recharge("invoker-thunder-of-judgment");
            var two = Use(g, user, "invoker-thunder-of-judgment", a, b);
            Assert.AreEqual(4 + wis + 2, two.Targets[0].Damage.Sum(d => d.Final));
        }

        [Test]
        public void AvengingLight_AddsConstitutionNextToABloodiedAlly()
        {
            var g = new BattleGrid(12, 12);
            var user = Invoker(g, 5, 5);
            var foe = Kobold(g, "A", 8, 5);
            var plain = Use(g, user, "invoker-avenging-light", foe).Targets[0].Damage.Sum(d => d.Final);
            var friend = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, "F");
            g.Place(friend, new GridPos(9, 5));
            friend.TakeDamage(new DamageInstance(friend.HitPoints.Maximum / 2 + 1, DamageTypes.None, DamageSource.Other));
            Assert.IsTrue(friend.HitPoints.IsBloodied);
            var boosted = Use(g, user, "invoker-avenging-light", foe).Targets[0].Damage.Sum(d => d.Final);
            Assert.AreEqual(user.AbilityModifier(Ability.Constitution), boosted - plain);
        }
    }
}
