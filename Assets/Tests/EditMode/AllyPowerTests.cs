using System;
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
    /// Powers that let allies attack or move, and powers that help allies (Brief 08 step 3). Ref: warlord.md PHB pp. 145–146
    /// (commander's strike, furious smash, guarding attack, hammer and anvil, leaf on the wind, white raven onslaught, wolf
    /// pack tactics); fighter.md "Covering Attack"; paladin.md "Piercing Smite"; cleric.md "Sacred Flame", "Divine Glow".
    /// </summary>
    public class AllyPowerTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Every d20 rolls 19 (a hit, not a critical); every other die rolls <c>value</c>.</summary>
        private sealed class HitWith : IRandomProvider
        {
            private readonly int _value;
            public HitWith(int value) => _value = value;
            public int NextInclusive(int min, int max) => max == 20 ? 19 : Math.Max(min, Math.Min(max, _value));
        }

        private static Combatant Hero(BattleGrid g, string build, string id, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.PartySide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, string name, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            k.HasActed = true;
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, Combatant target, TestChoices choices = null,
            ResolveOptions options = null, int dice = 3)
        {
            var outcome = PowerResolver.Resolve(g, user, Lib.Power(power), target == null ? null : new[] { target }, new HitWith(dice),
                choices ?? new TestChoices(), user.Id, options);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static int Dealt(PowerOutcome o) => o.Targets.Sum(t => t.Damage.Sum(d => d.Final));

        private static int PlainBasicAttackDamage(string build)
        {
            var g = new BattleGrid(6, 6);
            var copy = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.PartySide, "copy");
            g.Place(copy, new GridPos(1, 1));
            var k = Kobold(g, "Dummy", 2, 1);
            return Dealt(Use(g, copy, "melee-basic-attack", k));
        }

        [Test]
        public void CommandersStrike_AnAllyAttacksWithTheWarlordsIntelligenceAsExtraDamage()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            var o = Use(g, w, "warlord-commanders-strike", k);
            Assert.AreEqual(1, o.FollowUps.Count, o.ToString());
            Assert.AreSame(f, o.FollowUps[0].User);
            Assert.AreEqual(PlainBasicAttackDamage("example-fighter") + w.AbilityModifier(Ability.Intelligence), Dealt(o.FollowUps[0].Outcome));
        }

        [Test]
        public void CommandersStrike_NoAllyWithinReachMeansNoAttack()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Hero(g, "example-fighter", "F", 7, 7);
            var o = Use(g, w, "warlord-commanders-strike", k);
            Assert.IsEmpty(o.FollowUps);
        }

        [Test]
        public void HammerAndAnvil_AnAdjacentAllyAttacksWithTheWarlordsCharisma()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            var o = Use(g, w, "warlord-hammer-and-anvil", k);
            Assert.AreEqual(1, o.FollowUps.Count, o.ToString());
            Assert.AreEqual(PlainBasicAttackDamage("example-fighter") + w.AbilityModifier(Ability.Charisma), Dealt(o.FollowUps[0].Outcome));
        }

        [Test]
        public void CoveringAttack_AnAllyAdjacentToTheTargetShifts()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var c = Hero(g, "example-cleric", "C", 3, 1);
            var choices = new TestChoices { Shift = (m, d) => m == c ? new[] { new GridPos(4, 1), new GridPos(5, 1) } : Array.Empty<GridPos>() };
            Use(g, f, "fighter-covering-attack", k, choices);
            Assert.AreEqual(new GridPos(5, 1), g.PositionOf(c));
        }

        [Test]
        public void WolfPackTactics_AnAllyShiftsBeforeTheAttack()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var f = Hero(g, "example-fighter", "F", 1, 2);
            var choices = new TestChoices { Shift = (m, d) => m == f ? new[] { new GridPos(2, 2) } : Array.Empty<GridPos>() };
            var o = Use(g, w, "warlord-wolf-pack-tactics", k, choices);
            Assert.AreEqual(new GridPos(2, 2), g.PositionOf(f));
            Assert.Less(o.Log.Lines.ToList().FindIndex(l => l.Contains("F shifts")), o.Log.Lines.ToList().FindIndex(l => l.Contains("attacks K")));
        }

        [Test]
        public void LeafOnTheWind_TheWarlordSwapsPlacesWithTheTarget()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Use(g, w, "warlord-leaf-on-the-wind", k);
            Assert.AreEqual(new GridPos(2, 1), g.PositionOf(w));
            Assert.AreEqual(new GridPos(1, 1), g.PositionOf(k));
        }

        [Test]
        public void WhiteRavenOnslaught_SlidesAnAllyNowAndAfterEverySuccessfulAttack()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var f = Hero(g, "example-fighter", "F", 1, 2);
            var c = Hero(g, "example-cleric", "C", 5, 5);
            var choices = new TestChoices
            {
                Forced = (t, kind, d) => t == f ? new[] { new GridPos(1, 3) } : t == c ? new[] { new GridPos(5, 6) } : Array.Empty<GridPos>(),
            };
            Use(g, w, "warlord-white-raven-onslaught", k, choices);
            Assert.AreEqual(new GridPos(1, 3), g.PositionOf(f), "slide an adjacent ally 1 square");
            // An ally within 10 squares of the warlord hits: it slides an ally adjacent to it.
            g.Place(f, new GridPos(5, 4));
            var log = ClassFeatures.AfterSuccessfulAttack(g, f, choices, new HitWith(1));
            Assert.AreEqual(new GridPos(5, 6), g.PositionOf(c), string.Join(" | ", log));
            // Out of the aura: nothing happens.
            g.Place(f, new GridPos(9, 9));
            g.Place(c, new GridPos(9, 8));
            Assert.IsEmpty(ClassFeatures.AfterSuccessfulAttack(g, f, choices, new HitWith(1)));
        }

        [Test]
        public void GuardingAttack_AnAdjacentAllyGainsACAgainstTheTargetOnly()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var other = Kobold(g, "Other", 8, 8);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            int ac = f.Defense(DefenseKind.AC);
            Use(g, w, "warlord-guarding-attack", k);
            int expected = w.Has(ClassFeature.InspiringPresence) ? 1 + w.AbilityModifier(Ability.Charisma) : 2;
            Assert.AreEqual(expected, f.DefenseModifierAgainst(k, DefenseKind.AC));
            Assert.AreEqual(0, f.DefenseModifierAgainst(other, DefenseKind.AC));
            Assert.AreEqual(ac, f.Defense(DefenseKind.AC), "no bonus against everyone else");
        }

        [Test]
        public void FuriousSmash_TheAllysNextAttackAgainstTheTargetGainsCharisma()
        {
            var g = new BattleGrid(10, 10);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            int cha = w.AbilityModifier(Ability.Charisma);
            var before = Use(g, f, "melee-basic-attack", k);
            Use(g, w, "warlord-furious-smash", k);
            var boosted = Use(g, f, "melee-basic-attack", k);
            Assert.AreEqual(before.Targets[0].AttackBonus + cha, boosted.Targets[0].AttackBonus);
            Assert.AreEqual(Dealt(before) + cha, Dealt(boosted));
            Assert.AreEqual(before.Targets[0].AttackBonus, Use(g, f, "melee-basic-attack", k).Targets[0].AttackBonus, "used up");
        }

        [Test]
        public void PiercingSmite_MarksTheTargetAndAdjacentEnemiesUpToWisdom()
        {
            var g = new BattleGrid(10, 10);
            var p = Hero(g, "example-paladin", "P", 2, 2);
            var k = Kobold(g, "K", 3, 2);
            var a = Kobold(g, "A", 1, 2);
            var b = Kobold(g, "B", 2, 3);
            var c = Kobold(g, "C", 2, 1);
            Use(g, p, "paladin-piercing-smite", k);
            int wis = Math.Max(0, p.AbilityModifier(Ability.Wisdom));
            Assert.AreEqual(p.Id, k.MarkedBy);
            Assert.AreEqual(Math.Min(3, wis), new[] { a, b, c }.Count(x => x.MarkedBy == p.Id));
        }

        [Test]
        public void SacredFlame_AnAllySavesWhenItHasSomethingToSaveAgainst()
        {
            var g = new BattleGrid(10, 10);
            var cl = Hero(g, "example-cleric", "C", 1, 1);
            var k = Kobold(g, "K", 4, 1);
            var f = Hero(g, "example-fighter", "F", 1, 2);
            f.AddEffect(new Effect("Test (dazed)", "X", DurationKind.SaveEnds).With(Condition.Dazed), "X");
            Use(g, cl, "cleric-sacred-flame", k);
            Assert.IsFalse(f.Conditions.Has(Condition.Dazed));
            Assert.AreEqual(0, f.HitPoints.Temporary);
        }

        [Test]
        public void SacredFlame_OtherwiseTheAllyGainsTemporaryHitPoints()
        {
            var g = new BattleGrid(10, 10);
            var cl = Hero(g, "example-cleric", "C", 1, 1);
            var k = Kobold(g, "K", 4, 1);
            var f = Hero(g, "example-fighter", "F", 1, 2);
            Use(g, cl, "cleric-sacred-flame", k);
            Assert.AreEqual(Math.Max(0, cl.AbilityModifier(Ability.Charisma) + cl.Level / 2), f.HitPoints.Temporary);
        }

        [Test]
        public void DivineGlow_AlliesInTheBlastGainPlusTwoToAttackRollsOnce()
        {
            var g = new BattleGrid(12, 12);
            var cl = Hero(g, "example-cleric", "C", 5, 5);
            var k1 = Kobold(g, "K1", 6, 5);
            var k2 = Kobold(g, "K2", 6, 6);
            var f = Hero(g, "example-fighter", "F", 7, 5);
            var power = Lib.Power("cleric-divine-glow");
            var area = PowerResolver.AreaChoices(g, cl, power).First(a => a.Overlaps(g.SpaceOf(k1)) && a.Overlaps(g.SpaceOf(k2)) && a.Overlaps(g.SpaceOf(f)));
            var targets = PowerResolver.AreaTargets(g, cl, power, area);
            CollectionAssert.AreEquivalent(new[] { k1, k2 }, targets);
            var o = PowerResolver.Resolve(g, cl, power, targets, new HitWith(1), new TestChoices(), cl.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            var bonus = f.Effects.Where(e => e.AttackModifier > 0).ToList();
            Assert.AreEqual(1, bonus.Count, "once, not once per target");
            Assert.AreEqual(2, bonus[0].AttackModifier);
            Assert.IsFalse(cl.Effects.Any(e => e.AttackModifier > 0), "allies, not the cleric");
        }
    }
}
