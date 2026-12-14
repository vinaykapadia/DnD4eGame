using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// Playtest feedback (Brief 10): monster defenses hidden and learned from attack rolls, the attack roll's parts in the
    /// log, two-target powers, and the new hero's starting scores.
    /// </summary>
    public class FeedbackTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class D20 : IRandomProvider
        {
            private readonly Queue<int> _d20;
            public D20(params int[] d20) => _d20 = new Queue<int>(d20);
            public int NextInclusive(int min, int max) => max == 20 && _d20.Count > 0 ? _d20.Dequeue() : Math.Max(min, Math.Min(max, 3));
        }

        private static Combatant Hero(BattleGrid g, string build, string id, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.PartySide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Monster(BattleGrid g, string def, string name, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster(def), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            k.HasActed = true;
            return k;
        }

        private static PowerOutcome Attack(BattleGrid g, Combatant user, Combatant target, params int[] d20) =>
            PowerResolver.Resolve(g, user, user.MeleeBasicAttack, new[] { target }, new D20(d20), null, user.Id);

        [Test]
        public void Log_HidesAMonstersDefense_ButShowsAHeros()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 2, 2);
            var k = Monster(g, "kobold-dragonshield", "K", 3, 2);
            var o = Attack(g, f, k, 10);
            string line = o.Log.ToString().Split('\n').First(l => l.StartsWith("F attacks K"));
            StringAssert.DoesNotContain(" vs ", line);
            StringAssert.Contains("d20 10 + ", line);
            var back = Attack(g, k, f, 10);
            StringAssert.Contains($" vs {f.Defense(DefenseKind.AC)}", back.Log.ToString());
        }

        [Test]
        public void Knowledge_NarrowsWithHitsAndMisses_AndIsSharedByTheSameMonsters()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 2, 2);
            var k = Monster(g, "kobold-dragonshield", "K", 3, 2);
            var k2 = Monster(g, "kobold-dragonshield", "K2", 3, 3);
            int ac = k.Defense(DefenseKind.AC);
            int bonus = PowerResolver.AttackBonus(f, f.MeleeBasicAttack);
            Assert.AreEqual("??", g.Knowledge.Describe(k, DefenseKind.AC));
            Attack(g, f, k, ac - bonus - 2);                    // misses by 2: the defense is above that total
            Assert.AreEqual($">{ac - 2}", g.Knowledge.Describe(k2, DefenseKind.AC), "shared by the same stat block");
            Attack(g, f, k2, ac - bonus + 3);                    // hits: at most that total
            Assert.AreEqual($"{ac - 1}–{ac + 3}", g.Knowledge.Describe(k, DefenseKind.AC));
            Attack(g, f, k, ac - bonus - 1);                     // misses by 1: at least the defense
            Attack(g, f, k, ac - bonus);                         // hits exactly: at most the defense
            Assert.AreEqual(ac.ToString(), g.Knowledge.Describe(k, DefenseKind.AC));
            Assert.AreEqual("??", g.Knowledge.Describe(k, DefenseKind.Reflex));
        }

        [Test]
        public void Knowledge_Natural1TeachesNothing_Natural20OnlyWhatItsTotalShows()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 2, 2);
            var k = Monster(g, "kobold-dragonshield", "K", 3, 2);
            Attack(g, f, k, 1);
            Assert.AreEqual("??", g.Knowledge.Describe(k, DefenseKind.AC));
            Attack(g, f, k, 20); // a critical hit: the total hits
            int total = 20 + PowerResolver.AttackBonus(f, f.MeleeBasicAttack);
            Assert.AreEqual($"<{total + 1}", g.Knowledge.Describe(k, DefenseKind.AC));
        }

        [Test]
        public void Knowledge_MonstersAttackingHeroesTeachNothing()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 2, 2);
            var k = Monster(g, "kobold-dragonshield", "K", 3, 2);
            Attack(g, k, f, 12);
            Assert.AreEqual("??", g.Knowledge.Describe(f, DefenseKind.AC));
        }

        [Test]
        public void TwinStrike_OneAttackEachOnTwoCreatures()
        {
            var g = new BattleGrid(10, 10);
            var r = Hero(g, "example-ranger", "R", 2, 2);
            var a = Monster(g, "kobold-dragonshield", "A", 3, 2);
            var b = Monster(g, "kobold-dragonshield", "B", 3, 3);
            var power = Lib.Power("ranger-twin-strike");
            Assert.IsNull(PowerResolver.CheckUse(g, r, power, new[] { a, b }));
            var o = PowerResolver.Resolve(g, r, power, new[] { a, b }, new D20(15, 15), null, r.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(1, o.Targets.Count(t => t.Target == a));
            Assert.AreEqual(1, o.Targets.Count(t => t.Target == b));
        }

        [Test]
        public void SplitTheTree_NeedsTwoTargetsWithinThreeSquares()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            if (r.PowerDefinitions.All(p => p.Id != "ranger-split-the-tree")) Assert.Ignore("the example ranger doesn't have Split the Tree");
            var a = Monster(g, "kobold-dragonshield", "A", 5, 1);
            var b = Monster(g, "kobold-dragonshield", "B", 7, 1);
            var far = Monster(g, "kobold-dragonshield", "C", 5, 9);
            var power = Lib.Power("ranger-split-the-tree");
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, power, new[] { a }), "one target isn't enough");
            Assert.IsNull(PowerResolver.CheckUse(g, r, power, new[] { a, b }));
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, power, new[] { a, far }));
        }

        [Test]
        public void NewHero_StartsAtTensWithConstitutionEight()
        {
            var s = PointBuy.Start();
            Assert.AreEqual(8, s[Ability.Constitution]);
            Assert.IsTrue(s.Where(kv => kv.Key != Ability.Constitution).All(kv => kv.Value == 10));
            Assert.AreEqual(0, PointBuy.Spent(s));
        }
    }
}
