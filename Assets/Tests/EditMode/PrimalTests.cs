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
    /// <summary>The PHB2 barbarian and warden (PHB2 pp. 48-65, 152-169; Docs/RulesCorpus .../05_classes_primal_psionic_shadow).</summary>
    public class PrimalTests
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
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, params Combatant[] targets)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            var outcome = PowerResolver.Resolve(g, user, p, targets, random, new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        [Test]
        public void BarbarianAgility_AddsToACAndReflexOutOfHeavyArmor()
        {
            var g = new BattleGrid(12, 12);
            var b = Hero(g, "example-barbarian", "B", 5, 5);
            var sheet = CharacterSheet.Compute(Lib.Hero("example-barbarian"), Lib);
            int best = Math.Max(sheet.Modifier(Ability.Dexterity), sheet.Modifier(Ability.Intelligence));
            Assert.AreEqual(10 + sheet.Armor.Bonus + best + 1, sheet.Defenses[DefenseKind.AC].Total, "10 + armor + Dex or Int + Agility 1");
            Assert.IsTrue(b.Has(ClassFeature.BarbarianAgility));
            Assert.IsTrue(b.Has(ClassFeature.RagebloodVigor));
        }

        [Test]
        public void EarthstrengthWarden_UsesConstitutionForAC()
        {
            var sheet = CharacterSheet.Compute(Lib.Hero("example-warden"), Lib);
            Assert.IsTrue(sheet.Features.Contains(ClassFeature.Earthstrength));
            Assert.AreEqual(10 + sheet.Armor.Bonus + sheet.Shield.Bonus + sheet.Modifier(Ability.Constitution), sheet.Defenses[DefenseKind.AC].Total);
        }

        [Test]
        public void ARagePower_StartsTheRageOnAHit()
        {
            var g = new BattleGrid(12, 12);
            var b = Hero(g, "example-barbarian", "B", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Assert.IsFalse(PrimalFeatures.Raging(b));
            Use(g, b, "barbarian-bloodhunt-rage", new SameRoll(15), k);
            Assert.IsTrue(PrimalFeatures.Raging(b));
        }

        [Test]
        public void TheOtherRageEndsWhenANewOneStarts()
        {
            var g = new BattleGrid(12, 12);
            var b = Hero(g, "example-barbarian", "B", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            PrimalFeatures.Start(b, new PrimalDefinition { Trick = PrimalTrick.Speed, Rage = true, Amount = 2 }, "one", "One", DurationKind.EndOfEncounter, b.Id);
            PrimalFeatures.Start(b, new PrimalDefinition { Trick = PrimalTrick.Damage, Rage = true, Amount = 3 }, "two", "Two", DurationKind.EndOfEncounter, b.Id);
            Assert.AreEqual(0, PrimalFeatures.Total(b, PrimalTrick.Speed));
            Assert.AreEqual(3, PrimalFeatures.Total(b, PrimalTrick.Damage));
            Assert.IsNotNull(k);
        }

        [Test]
        public void ThePrimalTrickDamageBonus_AddsToAMeleeHit()
        {
            var g = new BattleGrid(12, 12);
            var b = Hero(g, "example-barbarian", "B", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            int before = k.HitPoints.Current;
            PrimalFeatures.Start(b, new PrimalDefinition { Trick = PrimalTrick.Damage, Rage = true, Amount = 7 }, "x", "Test Rage", DurationKind.EndOfEncounter, b.Id);
            var o = Use(g, b, "barbarian-devastating-strike", new SameRoll(15), k);
            Assert.IsTrue(o.Targets[0].Hit);
            Assert.IsTrue(before - k.HitPoints.Current >= 7 + 1, "the 7 from the rage is part of the damage");
        }

        [Test]
        public void RageStrike_NeedsARageAndAnUnusedRagePower()
        {
            var g = new BattleGrid(12, 12);
            var b = Hero(g, "example-barbarian", "B", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            var p = Lib.Power("barbarian-rage-strike");
            Assert.IsNotNull(PowerResolver.CheckUse(g, b, p, new[] { k }), "not raging yet");
        }

        [Test]
        public void AGuardianForm_GrantsItsAttackOnlyWhileInTheForm()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warden", "W", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            var granted = Lib.Power("warden-form-of-the-fearsome-ram-granted");
            Assert.IsFalse(PowerResolver.CanOffer(w, granted), "not in the form");
            Use(g, w, "warden-form-of-the-fearsome-ram", new SameRoll(15));
            Assert.IsTrue(w.Effects.Any(e => e.Name == "Form of the Fearsome Ram (form)"));
            Assert.IsTrue(PowerResolver.CanOffer(w, granted), "in the form");
        }

        [Test]
        public void EveryBarbarianAndWardenEntry_CitesPhb2()
        {
            foreach (var owner in new[] { "barbarian", "warden" })
                Assert.IsTrue(Lib.Powers.Where(p => p.Owner == owner).All(p => p.Source.Book == "PHB2"), owner);
        }
    }
}
