using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>The PHB2 sorcerer (PHB2 pp. 134-165; Docs/RulesCorpus .../03_classes_arcane/sorcerer.md).</summary>
    public class SorcererTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>The d20 is the given number; every other die rolls 4.</summary>
        private sealed class Flat : IRandomProvider
        {
            private readonly int _d20;
            public Flat(int d20) => _d20 = d20;
            public int NextInclusive(int min, int max) => max == 20 ? _d20 : Math.Max(min, Math.Min(max, 4));
        }

        private static Combatant Place(BattleGrid g, Combatant c, int x, int y) { g.Place(c, new GridPos(x, y)); return c; }

        private static Combatant Kobold(BattleGrid g, string name, int x, int y) =>
            Place(g, MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), name, Scenario.MonsterSide), x, y);

        private static PowerOutcome Use(BattleGrid g, Combatant user, string id, int d20, params Combatant[] targets)
        {
            var p = Lib.Power(id);
            Assert.IsNull(p.Unsupported, $"{id}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, new Flat(d20), new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static Combatant Sorcerer(BattleGrid g, int x, int y) =>
            Place(g, HeroFactory.Create(Lib.Hero("example-sorcerer"), Lib, Scenario.PartySide, "S"), x, y);

        /// <summary>The example sorcerer with Wild Magic and the given powers.</summary>
        private static Combatant WildMage(BattleGrid g, int x, int y, params string[] powers)
        {
            var s = Lib.Hero("example-sorcerer");
            var build = new CharacterBuild
            {
                Id = "test-wild", Name = s.Name, Race = s.Race, Class = s.Class,
                AbilityScores = new Dictionary<Ability, int>(s.AbilityScores), RacialAbility = s.RacialAbility,
                RaceOption = s.RaceOption, ClassOptions = new Dictionary<string, string> { ["spell-source"] = "wild", ["soul"] = "cold" },
                Skills = s.Skills.ToList(), Feats = new List<FeatPick>(), PowerChoices = s.PowerChoices,
                Powers = powers.ToList(), Armor = s.Armor, MainWeapon = s.MainWeapon, Implement = s.Implement,
            };
            return Place(g, HeroFactory.Create(build, Lib, Scenario.PartySide, "W"), x, y);
        }

        [Test]
        public void TheClass_LoadsWithDragonMagicAndAFireDragonSoul()
        {
            Assert.AreEqual("Striker", Lib.Class("sorcerer").Role.ToString());
            var c = HeroFactory.Create(Lib.Hero("example-sorcerer"), Lib);
            Assert.IsTrue(c.Has(ClassFeature.SpellSource));
            Assert.IsTrue(c.Has(ClassFeature.DragonMagic));
            Assert.IsFalse(c.Has(ClassFeature.WildMagic));
            Assert.IsTrue(Lib.Powers.Where(p => p.Owner == "sorcerer").All(p => p.Source.Book == "PHB2"));
        }

        [Test]
        public void DragonSoul_ResistsTheChosenType_AndImprovedDragonSoulAddsTwo()
        {
            var g = new BattleGrid(12, 12);
            var s = Sorcerer(g, 5, 5);
            var fire = s.TakeDamage(new DamageInstance(10, DamageTypes.Fire, DamageSource.Other));
            Assert.AreEqual(3, fire.Final, "resist 5 plus 2 from Improved Dragon Soul");
            var cold = s.TakeDamage(new DamageInstance(10, DamageTypes.Cold, DamageSource.Other));
            Assert.AreEqual(10, cold.Final);
        }

        [Test]
        public void DraconicPower_AddsTheStrengthModifierToAnArcaneDamageRoll()
        {
            var g = new BattleGrid(12, 12);
            var s = Sorcerer(g, 5, 5);
            var foe = Kobold(g, "A", 9, 5);
            var o = Use(g, s, "sorcerer-acid-orb", 19, foe);
            Assert.IsTrue(o.Targets[0].Hit);
            Assert.AreEqual(4 + s.AbilityModifier(Ability.Charisma) + s.AbilityModifier(Ability.Strength), o.Targets[0].Damage.Sum(d => d.Final));
        }

        [Test]
        public void ChaosBolt_AnEvenAttackRollMakesASecondaryAttackOnAnotherCreature()
        {
            var g = new BattleGrid(12, 12);
            var w = WildMage(g, 5, 5, "sorcerer-chaos-bolt");
            var a = Kobold(g, "A", 9, 5);
            var b = Kobold(g, "B", 9, 7);
            int hp = b.HitPoints.Current;
            Use(g, w, "sorcerer-chaos-bolt", 20, a);
            Assert.Less(b.HitPoints.Current, hp);
        }

        [Test]
        public void ChaosBolt_AnOddAttackRollMakesNoSecondaryAttack()
        {
            var g = new BattleGrid(12, 12);
            var w = WildMage(g, 5, 5, "sorcerer-chaos-bolt");
            var a = Kobold(g, "A", 9, 5);
            var b = Kobold(g, "B", 9, 7);
            int hp = b.HitPoints.Current;
            Use(g, w, "sorcerer-chaos-bolt", 19, a);
            Assert.AreEqual(hp, b.HitPoints.Current);
        }

        [Test]
        public void TheHardPowers_AreHidden()
        {
            Assert.IsNotNull(Lib.Power("sorcerer-explosive-pyre").Unsupported);
            Assert.IsNotNull(Lib.Power("sorcerer-chromatic-orb").Unsupported);
            Assert.IsNull(Lib.Power("sorcerer-dazzling-ray").Unsupported);
        }
    }
}
