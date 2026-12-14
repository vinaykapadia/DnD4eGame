using System;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// The power riders of the second power batch: bonuses and penalties against a target, ally recipients, healing
    /// surges, usage limits, "cannot shift", sleep's failed-save chain and secondary attacks.
    /// Ref: the class files' power entries; 01 §1 "Bonuses and Penalties (RC pp. 27–28)"; 02 §7 Durations;
    /// 10_runtime/01_gm_procedure.md §9 R1 (failed-save chains).
    /// </summary>
    public class PowerRiderTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Every roll comes up the same number, capped to the die (19 on a d20, the maximum on smaller dice).</summary>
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
            var k = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, params Combatant[] targets) =>
            Use(g, user, power, new TestChoices(), targets);

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, TestChoices choices, params Combatant[] targets)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, new SameRoll(19), choices, user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        [Test]
        public void VillainsMenace_BonusesApplyOnlyAgainstTheTarget()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            var a = Kobold(g, "A", 4, 3);
            var b = Kobold(g, "B", 2, 3);
            Use(g, f, "fighter-villains-menace", a);
            Assert.AreEqual(2, f.AttackRollModifier(false, a, melee: true));
            Assert.AreEqual(0, f.AttackRollModifier(false, b, melee: true));
            Assert.AreEqual(4, f.DamageRollModifier(a));
            Assert.AreEqual(0, f.DamageRollModifier(b));
        }

        [Test]
        public void RighteousBrand_GivesAnAllyWithinFiveSquaresAMeleeBonus()
        {
            var g = new BattleGrid(12, 12);
            var cleric = Hero(g, "example-cleric", "Cleric", 3, 3);
            var ally = Hero(g, "example-fighter", "Ally", 5, 3);
            var far = Hero(g, "example-rogue", "Far", 11, 11);
            var a = Kobold(g, "A", 4, 3);
            Use(g, cleric, "cleric-righteous-brand", a);
            Assert.AreEqual(3, ally.AttackRollModifier(false, a, melee: true));
            Assert.AreEqual(0, ally.AttackRollModifier(false, a, melee: false), "melee attack rolls only");
            Assert.AreEqual(0, far.AttackRollModifier(false, a, melee: true), "not within 5 squares");
            Assert.AreEqual(0, cleric.AttackRollModifier(false, a, melee: true), "an ally, not you");
        }

        [Test]
        public void LanceOfFaith_BonusEndsAfterTheAllysNextAttackRoll()
        {
            var g = new BattleGrid(12, 12);
            var cleric = Hero(g, "example-cleric", "Cleric", 3, 3);
            var ally = Hero(g, "example-fighter", "Ally", 6, 3);
            var a = Kobold(g, "A", 7, 3);
            Use(g, cleric, "cleric-lance-of-faith", a);
            Assert.AreEqual(2, ally.AttackRollModifier(false, a, melee: true));
            ally.AttackRollMade(a, melee: true);
            Assert.AreEqual(0, ally.AttackRollModifier(false, a, melee: true));
        }

        [Test]
        public void PowerBonusesToTheSameDefense_DontStack()
        {
            var g = new BattleGrid(12, 12);
            var cleric = Hero(g, "example-cleric", "Cleric", 3, 3);
            var paladin = Hero(g, "example-paladin", "Paladin", 3, 4);
            var a = Kobold(g, "A", 4, 3);
            int ac = paladin.Defense(DefenseKind.AC);
            int clericAc = cleric.Defense(DefenseKind.AC);
            Use(g, cleric, "cleric-priests-shield", a); // you and one adjacent ally: +1 power bonus to AC
            Assert.AreEqual(clericAc + 1, cleric.Defense(DefenseKind.AC));
            Assert.AreEqual(ac + 1, paladin.Defense(DefenseKind.AC));
            var b = Kobold(g, "B", 2, 3);
            Use(g, cleric, "cleric-priests-shield", b); // the same power again: still +1
            Assert.AreEqual(ac + 1, paladin.Defense(DefenseKind.AC));
        }

        [Test]
        public void FearsomeSmite_PenaltyEqualsTheWisdomModifier()
        {
            var g = new BattleGrid(10, 10);
            var paladin = Hero(g, "example-paladin", "Paladin", 3, 3);
            var a = Kobold(g, "A", 4, 3);
            Use(g, paladin, "paladin-fearsome-smite", a);
            Assert.AreEqual(-paladin.AbilityModifier(Ability.Wisdom), a.AttackRollModifier());
        }

        [Test]
        public void EnfeeblingStrike_PenaltyOnlyIfYouMarkedTheTarget()
        {
            var g = new BattleGrid(10, 10);
            var paladin = Hero(g, "example-paladin", "Paladin", 3, 3);
            var a = Kobold(g, "A", 4, 3);
            var b = Kobold(g, "B", 2, 3);
            b.AddEffect(new Effect("mark", paladin.Id, DurationKind.UntilRemoved, null) { MarkerId = paladin.Id }.With(Condition.Marked), null);
            Use(g, paladin, "paladin-enfeebling-strike", a);
            Use(g, paladin, "paladin-enfeebling-strike", b);
            Assert.AreEqual(0, a.AttackRollModifier(), "not marked");
            Assert.AreEqual(-2, b.AttackRollModifier(attackIncludesMarker: true), "marked by the paladin (attacking the paladin: no mark penalty)");
        }

        [Test]
        public void SteelSerpentStrike_TargetCantShift()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            var a = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "A", Scenario.MonsterSide);
            a.HitPoints.GainTemporary(100); // survives the hit
            g.Place(a, new GridPos(4, 3));
            Use(g, f, "fighter-steel-serpent-strike", a);
            Assert.IsFalse(a.CanShift);
            Assert.IsTrue(a.Conditions.Has(Condition.Slowed));
            Assert.IsFalse(Movement.Validate(g, a, new[] { new GridPos(5, 3) }, MoveMode.Shift).Legal);
        }

        [Test]
        public void HealingWord_TwicePerEncounter_OncePerRound()
        {
            var cleric = HeroFactory.Create(Lib.Hero("example-cleric"), Lib);
            var word = Lib.Power("cleric-healing-word");
            Assert.AreEqual(2, word.UsesPerEncounter);
            Assert.IsTrue(word.OncePerRound);
            Assert.IsTrue(cleric.Powers.TryUse(word.Id));
            Assert.IsFalse(cleric.Powers.IsAvailable(word.Id), "once per round");
            cleric.Powers.NewRound();
            Assert.IsTrue(cleric.Powers.TryUse(word.Id));
            cleric.Powers.NewRound();
            Assert.IsFalse(cleric.Powers.IsAvailable(word.Id), "twice per encounter");
            cleric.ShortRest();
            Assert.IsTrue(cleric.Powers.IsAvailable(word.Id));
        }

        [Test]
        public void HealingWord_SpendsASurgeAndAddsTheDice()
        {
            var g = new BattleGrid(10, 10);
            var cleric = Hero(g, "example-cleric", "Cleric", 3, 3);
            cleric.TakeDamage(new DamageInstance(15, DamageTypes.None));
            int hp = cleric.HitPoints.Current, surges = cleric.HitPoints.SurgesRemaining;
            Use(g, cleric, "cleric-healing-word", cleric);
            Assert.AreEqual(surges - 1, cleric.HitPoints.SurgesRemaining);
            Assert.AreEqual(Math.Min(cleric.HitPoints.Maximum, hp + cleric.HitPoints.SurgeValue + 6 + cleric.AbilityModifier(Ability.Wisdom)), cleric.HitPoints.Current,
                "surge value + 1d6 + Wisdom (Healer's Lore)");
        }

        [Test]
        public void ComebackStrike_SpendsASurgeOnlyWhenHurt()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            var a = Kobold(g, "A", 4, 3);
            int surges = f.HitPoints.SurgesRemaining;
            Use(g, f, "fighter-comeback-strike", a);
            Assert.AreEqual(surges, f.HitPoints.SurgesRemaining, "unhurt: the surge is kept");
            f.TakeDamage(new DamageInstance(10, DamageTypes.None));
            var b = Kobold(g, "B", 2, 3);
            Use(g, f, "fighter-comeback-strike", b);
            Assert.AreEqual(surges - 1, f.HitPoints.SurgesRemaining);
        }

        [Test]
        public void Sleep_FirstFailedSaveMakesTheTargetUnconscious()
        {
            var g = new BattleGrid(12, 12);
            var wiz = Hero(g, "example-wizard", "W", 1, 1);
            var a = Kobold(g, "A", 6, 6);
            var sleep = Lib.Power("wizard-sleep");
            var area = Targeting.AreaBurst(new GridPos(6, 6), 2);
            var outcome = PowerResolver.Resolve(g, wiz, sleep, new[] { a }, new SameRoll(19), new TestChoices(), wiz.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(outcome.Used, outcome.Reason);
            Assert.IsTrue(a.Conditions.Has(Condition.Slowed));
            var effect = a.Effects.Single(e => e.Conditions.Contains(Condition.Slowed));
            TurnBoundaries.MakeSavingThrow(a, effect, natural: 4);
            Assert.IsTrue(a.Conditions.Has(Condition.Unconscious), "fails the first save");
            Assert.IsFalse(a.Conditions.Has(Condition.Slowed), "R1: the new line replaces the conditions");
            TurnBoundaries.MakeSavingThrow(a, effect, natural: 15);
            Assert.IsFalse(a.Conditions.Has(Condition.Unconscious), "a successful save ends it");
        }

        [Test]
        public void PassingAttack_SecondaryAttackHitsAnotherCreature_WithItsOwnBonus()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            var a = Kobold(g, "A", 4, 3);
            var b = Kobold(g, "B", 2, 3);
            var outcome = Use(g, f, "fighter-passing-attack", a);
            Assert.AreEqual(2, outcome.Targets.Count, outcome.ToString());
            Assert.AreSame(b, outcome.Targets[1].Target, "one creature other than the primary target");
            Assert.AreEqual(outcome.Targets[0].AttackBonus + 2, outcome.Targets[1].AttackBonus, "Strength + 2 vs. AC");
        }

        [Test]
        public void ForceOrb_SecondaryAttackHitsEnemiesAroundThePrimaryTarget()
        {
            var g = new BattleGrid(12, 12);
            var wiz = Hero(g, "example-wizard", "W", 1, 1);
            var a = Kobold(g, "A", 6, 6);
            var b = Kobold(g, "B", 7, 7);
            Kobold(g, "C", 9, 9);
            var outcome = Use(g, wiz, "wizard-force-orb", a);
            CollectionAssert.AreEqual(new[] { a, b }, outcome.Targets.Select(t => t.Target).ToArray(), outcome.ToString());
        }

        [Test]
        public void BastionOfDefense_AlliesGainDefensesAndTemporaryHitPoints()
        {
            var g = new BattleGrid(12, 12);
            var warlord = Hero(g, "example-warlord", "Warlord", 3, 3);
            var ally = Hero(g, "example-fighter", "Ally", 5, 5);
            var a = Kobold(g, "A", 4, 3);
            int fort = ally.Defense(DefenseKind.Fortitude), own = warlord.Defense(DefenseKind.Fortitude);
            Use(g, warlord, "warlord-bastion-of-defense", a);
            Assert.AreEqual(fort + 1, ally.Defense(DefenseKind.Fortitude));
            Assert.AreEqual(own, warlord.Defense(DefenseKind.Fortitude), "allies, not you");
            Assert.AreEqual(5 + warlord.AbilityModifier(Ability.Charisma), ally.HitPoints.Temporary);
        }
    }
}
