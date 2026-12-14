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
    /// Weapon-mode powers (Brief 08 step 1): melee-or-ranged weapon powers, two attacks with two weapons, off-hand attacks,
    /// rolling twice, attack bonuses per adjacent enemy, movement before or after the attack, switching places and
    /// "grants combat advantage to you".
    /// Ref: ranger.md and rogue.md power entries (PHB pp. 105–106, 118–119); paladin.md "Valiant Strike" (PHB p. 92);
    /// 02_combat_and_conditions.md "Forced Movement" (slide: swapping places).
    /// </summary>
    public class PowerWeaponTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class SameRoll : IRandomProvider
        {
            private readonly int _value;
            public SameRoll(int value) => _value = value;
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _value));
        }

        private static Combatant Hero(BattleGrid g, string build, string id, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.PartySide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, string name, int x, int y)
        {
            // A sturdy kobold, so that a hit doesn't end the test (the tunneler is a minion).
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, TestChoices choices,
            params Combatant[] targets)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, random, choices ?? new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static int Mod(Combatant c, Ability a) => c.AbilityModifier(a);

        /// <summary>Puts weapons in the hero's hands, as if drawn.</summary>
        private static void Hold(Combatant c, string main, string off = null)
        {
            c.MainWeapon = main == null ? null : Lib.Weapon(main);
            c.OffHandWeapon = off == null ? null : Lib.Weapon(off);
            Hands.Regrip(c);
        }

        [Test]
        public void ExampleRanger_StartsHoldingItsLongbow()
        {
            var g = new BattleGrid(10, 10);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            Assert.AreEqual("longbow", r.MainWeapon?.Id);
            Assert.IsTrue(r.WieldingTwoHanded);
            Assert.AreEqual(new[] { "short-sword" }, r.Stowed.Select(w => w.Id).ToArray());
            Assert.AreEqual("longbow", PowerResolver.RangedWeaponOf(r).Id);
        }

        [Test]
        public void CarefulAttack_UsesTheBowAtRangeAndTheSwordInMelee()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var far = Kobold(g, "Far", 7, 1);
            var o = Use(g, r, "ranger-careful-attack", new SameRoll(3), null, far);
            // Ranged: Dexterity + 2 (power) + 2 (longbow proficiency) + 1 (Prime Shot: no ally nearer the target).
            Assert.AreEqual(Mod(r, Ability.Dexterity) + 2 + 2 + 1, o.Targets[0].AttackBonus);

            var near = Kobold(g, "Near", 2, 1);
            // With the bow in hand the ranger shoots even an adjacent enemy; with two swords it fights in melee.
            Assert.AreEqual(true, PowerResolver.RangedMode(g, r, Lib.Power("ranger-careful-attack"), new[] { near }));
            Hold(r, "short-sword", "short-sword");
            Assert.AreEqual(false, PowerResolver.RangedMode(g, r, Lib.Power("ranger-careful-attack"), new[] { near }));
            o = Use(g, r, "ranger-careful-attack", new SameRoll(3), null, near);
            // Melee: Strength + 2 (power) + 3 (short sword proficiency).
            Assert.AreEqual(Mod(r, Ability.Strength) + 2 + 3, o.Targets[0].AttackBonus);
            Assert.IsEmpty(o.ProvokedOpportunityAttacks, "a melee attack doesn't provoke");
        }

        [Test]
        public void CarefulAttack_RangedDamageUsesDexterityAndTheBowsDie()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 6, 1);
            var o = Use(g, r, "ranger-careful-attack", new SameRoll(19), null, k);
            Assert.IsTrue(o.Targets[0].Hit);
            Assert.AreEqual(10 + Mod(r, Ability.Dexterity), o.Targets[0].Damage.Sum(d => d.Final), "d10 rolls 10, + Dexterity");
        }

        [Test]
        public void TwinStrike_AtRange_TwoAttacksWithTheBow()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 6, 1);
            var b = Kobold(g, "B", 6, 4);
            var o = Use(g, r, "ranger-twin-strike", new SameRoll(19), null, a, b);
            Assert.AreEqual(2, o.Targets.Count);
            Assert.AreEqual(new[] { a, b }, o.Targets.Select(t => t.Target).ToArray());
            foreach (var t in o.Targets)
            {
                Assert.AreEqual(Mod(r, Ability.Dexterity) + 2 + 1, t.AttackBonus, "longbow proficiency, Prime Shot");
                Assert.AreEqual(10, t.Damage.Sum(d => d.Final), "1[W] per attack, no modifier: a longbow d10");
            }
        }

        [Test]
        public void TwinStrike_OneTarget_IsAttackedTwice()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 6, 1);
            var o = Use(g, r, "ranger-twin-strike", new SameRoll(3), null, a);
            Assert.AreEqual(2, o.Targets.Count);
            Assert.IsTrue(o.Targets.All(t => t.Target == a));

            // A minion dropped by the first attack isn't attacked again.
            var m = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "M", Scenario.MonsterSide);
            g.Place(m, new GridPos(6, 6));
            o = Use(g, r, "ranger-twin-strike", new SameRoll(19), null, m);
            Assert.AreEqual(1, o.Targets.Count);
        }

        [Test]
        public void TwinStrike_InMelee_UsesMainThenOffHandWeapon()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            Hold(r, "longsword", "short-sword");
            var a = Kobold(g, "A", 2, 1);
            var o = Use(g, r, "ranger-twin-strike", new SameRoll(19), null, a);
            Assert.AreEqual(2, o.Targets.Count);
            Assert.AreEqual(Mod(r, Ability.Strength) + Lib.Weapon("longsword").ProficiencyBonus, o.Targets[0].AttackBonus);
            Assert.AreEqual(Mod(r, Ability.Strength) + 3, o.Targets[1].AttackBonus);
            Assert.AreEqual(8, o.Targets[0].Damage.Sum(d => d.Final), "longsword d8");
            Assert.AreEqual(6, o.Targets[1].Damage.Sum(d => d.Final), "short sword d6");
            Assert.IsEmpty(o.ProvokedOpportunityAttacks);
        }

        [Test]
        public void TwinStrike_WithTheBowInHand_ShootsEvenAnAdjacentEnemyAndProvokes()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 2, 1);
            var p = Lib.Power("ranger-twin-strike");
            Assert.AreEqual(true, PowerResolver.RangedMode(g, r, p, new[] { a }));
            var o = Use(g, r, "ranger-twin-strike", new SameRoll(3), null, a);
            Assert.That(o.ProvokedOpportunityAttacks, Does.Contain(a));
        }

        [Test]
        public void TwinStrike_NeedsTwoMeleeWeaponsOrARangedWeapon()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            Hold(r, "short-sword");
            var a = Kobold(g, "A", 2, 1);
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, Lib.Power("ranger-twin-strike"), new[] { a }));
            Hold(r, "short-sword", "short-sword");
            Assert.IsNull(PowerResolver.CheckUse(g, r, Lib.Power("ranger-twin-strike"), new[] { a }));
        }

        [Test]
        public void TwoFangedStrike_BothHit_AddsWisdomToTheSecond()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 6, 1);
            var o = Use(g, r, "ranger-two-fanged-strike", new SameRoll(19), null, a);
            Assert.AreEqual(2, o.Targets.Count);
            int dex = Mod(r, Ability.Dexterity), wis = Mod(r, Ability.Wisdom);
            Assert.AreEqual(10 + dex, o.Targets[0].Damage.Sum(d => d.Final));
            Assert.AreEqual(10 + dex + wis, o.Targets[1].Damage.Sum(d => d.Final));
        }

        [Test]
        public void TwoFangedStrike_FirstMisses_NoExtraDamage()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 6, 1);
            // First attack: natural 1 (misses), d10 not rolled; second: natural 19, d10 = 10.
            // The elf ranger keeps its elven accuracy for later.
            var o = Use(g, r, "ranger-two-fanged-strike", new ScriptedRandomProvider(1, 19, 10), new TestChoices { UseFeatures = false }, a);
            Assert.IsFalse(o.Targets[0].Hit);
            Assert.IsTrue(o.Targets[1].Hit);
            Assert.AreEqual(10 + Mod(r, Ability.Dexterity), o.Targets[1].Damage.Sum(d => d.Final));
        }

        [Test]
        public void HuntersBearTrap_SlowsWithOngoingDamage_SaveEndsBoth()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 6, 1);
            Use(g, r, "ranger-hunters-bear-trap", new SameRoll(19), null, a);
            var e = a.Effects.Single(x => x.Conditions.Contains(Condition.Slowed));
            Assert.AreEqual(DurationKind.SaveEnds, e.Duration);
            Assert.AreEqual(5, e.Ongoing.Single().Amount, "one effect: one save ends both");
        }

        [Test]
        public void SplitTheTree_RollsTwiceAndUsesTheHigherAgainstBoth()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 6, 1);
            var b = Kobold(g, "B", 6, 3);
            var o = Use(g, r, "ranger-split-the-tree", new ScriptedRandomProvider(4, 17, 5, 5, 5, 5), null, a, b);
            Assert.AreEqual(new[] { 17, 17 }, o.Targets.Select(t => t.Roll.Value.Natural).ToArray());
        }

        [Test]
        public void SplitTheTree_NeedsTwoTargetsWithinThreeSquaresOfEachOther()
        {
            var g = new BattleGrid(14, 14);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var a = Kobold(g, "A", 6, 1);
            var far = Kobold(g, "Far", 6, 8);
            var p = Lib.Power("ranger-split-the-tree");
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, p, new[] { a }), "two targets");
            Assert.IsNotNull(PowerResolver.CheckUse(g, r, p, new[] { a, far }), "too far apart");
        }

        [Test]
        public void SuddenStrike_OffHandThenShiftAndMainWeaponSecondary()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 3, 3);
            Hold(r, "longsword", "short-sword");
            var a = Kobold(g, "A", 4, 3);
            var choices = new TestChoices { Shift = (m, d) => new[] { new GridPos(3, 4) } };
            var o = Use(g, r, "ranger-sudden-strike", new SameRoll(19), choices, a);
            Assert.AreEqual(new GridPos(3, 4), g.PositionOf(r));
            Assert.AreEqual(2, o.Targets.Count, "primary and secondary attack: " + string.Join(" | ", o.Log));
            Assert.AreEqual(6, o.Targets[0].Damage.Sum(d => d.Final), "1[W] with the short sword (off hand)");
            Assert.AreEqual(16 + Mod(r, Ability.Strength), o.Targets[1].Damage.Sum(d => d.Final), "2[W] longsword + Strength");
            Assert.IsTrue(a.Conditions.Has(Condition.Weakened));
        }

        [Test]
        public void ValiantStrike_PlusOnePerAdjacentEnemy()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 3, 3);
            var a = Kobold(g, "A", 4, 3);
            var one = Use(g, p, "paladin-valiant-strike", new SameRoll(3), null, a).Targets[0].AttackBonus;
            Kobold(g, "B", 2, 3);
            Kobold(g, "C", 3, 2);
            var three = Use(g, p, "paladin-valiant-strike", new SameRoll(3), null, a).Targets[0].AttackBonus;
            Assert.AreEqual(one + 2, three);
        }

        [Test]
        public void EasyTarget_GrantsCombatAdvantageToTheRogueOnly()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var other = Hero(g, "example-fighter", "F", 1, 5);
            var a = Kobold(g, "A", 2, 1);
            Use(g, rogue, "rogue-easy-target", new SameRoll(19), null, a);
            Assert.IsTrue(a.Conditions.Has(Condition.Slowed));
            Assert.IsTrue(a.GrantsCombatAdvantage(true, rogue));
            Assert.IsFalse(a.GrantsCombatAdvantage(true, other));
        }

        [Test]
        public void KingsCastle_SwitchesPlacesWithAnAdjacentAlly()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 3, 3);
            var ally = Hero(g, "example-cleric", "Ally", 3, 4);
            var a = Kobold(g, "A", 4, 3);
            // A halfling and a human: the swap needs creatures of the same size.
            ally.Size = rogue.Size;
            Use(g, rogue, "rogue-kings-castle", new SameRoll(3), null, a);
            Assert.AreEqual(new GridPos(3, 4), g.PositionOf(rogue));
            Assert.AreEqual(new GridPos(3, 3), g.PositionOf(ally));
        }

        [Test]
        public void DeftStrike_MovesTwoSquaresBeforeTheAttack()
        {
            var g = new BattleGrid(10, 10);
            var rogue = HeroFactory.Create(Lib.Hero("example-rogue"), Lib, Scenario.PartySide, "Rogue");
            rogue.PowerDefinitions.Add(Lib.Power("rogue-deft-strike"));
            rogue.Powers.Register("rogue-deft-strike", PowerUsage.AtWill);
            var k = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "K", Scenario.MonsterSide);
            g.Place(rogue, new GridPos(2, 3));
            g.Place(k, new GridPos(5, 3));
            var party = new ScriptedDecisions();
            var monsters = new ScriptedDecisions();
            var s = new CombatSession(g, new[] { rogue, k }, new ScriptedRandomProvider(20, 1, 19, 4, 4, 4, 4), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });
            s.Start();
            party.Maneuver = (m, d, before) => before ? new[] { new GridPos(3, 3), new GridPos(4, 3) } : Array.Empty<GridPos>();
            party.Commands.Enqueue(CombatCommand.Power("rogue-deft-strike", k));
            int hp = k.HitPoints.Current;
            s.RunTurn();
            Assert.IsEmpty(party.Refusals, string.Join("\n", party.Refusals));
            Assert.AreEqual(new GridPos(4, 3), g.PositionOf(rogue), string.Join("\n", s.Log));
            Assert.Less(k.HitPoints.Current, hp, string.Join("\n", s.Log));
        }

        [Test]
        public void NimbleStrike_CanShiftAfterTheAttack()
        {
            var g = new BattleGrid(10, 10);
            var r = HeroFactory.Create(Lib.Hero("example-ranger"), Lib, Scenario.PartySide, "R");
            var k = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "K", Scenario.MonsterSide);
            g.Place(r, new GridPos(1, 3));
            g.Place(k, new GridPos(6, 3));
            var party = new ScriptedDecisions();
            var monsters = new ScriptedDecisions();
            var s = new CombatSession(g, new[] { r, k }, new ScriptedRandomProvider(20, 1, 19, 4, 4, 4, 4), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });
            s.Start();
            party.Maneuver = (m, d, before) => before ? Array.Empty<GridPos>() : new[] { new GridPos(0, 3) };
            party.Commands.Enqueue(CombatCommand.Power("ranger-nimble-strike", k));
            s.RunTurn();
            Assert.IsEmpty(party.Refusals, string.Join("\n", party.Refusals));
            Assert.AreEqual(new GridPos(0, 3), g.PositionOf(r), string.Join("\n", s.Log));
        }
    }
}
