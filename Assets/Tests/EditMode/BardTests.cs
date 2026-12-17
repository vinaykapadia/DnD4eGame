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
    /// <summary>The PHB2 bard (PHB2 pp. 66-99; Docs/RulesCorpus .../03_classes_arcane/bard.md).</summary>
    public class BardTests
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

        private static Combatant Bard(BattleGrid g, int x, int y) =>
            Place(g, HeroFactory.Create(Lib.Hero("example-bard"), Lib, Scenario.PartySide, "B"), x, y);

        private static Combatant Fighter(BattleGrid g, int x, int y) =>
            Place(g, HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, "F"), x, y);

        [Test]
        public void TheClass_LoadsWithItsVirtueAndTwoFeaturePowers()
        {
            Assert.AreEqual("Leader", Lib.Class("bard").Role.ToString());
            var c = HeroFactory.Create(Lib.Hero("example-bard"), Lib);
            Assert.IsTrue(c.Has(ClassFeature.VirtueOfCunning));
            Assert.IsFalse(c.Has(ClassFeature.VirtueOfValor));
            Assert.IsTrue(c.Powers.IsRegistered("bard-majestic-word"));
            Assert.IsTrue(c.Powers.IsRegistered("bard-words-of-friendship"));
        }

        [Test]
        public void EveryBardEntry_CitesPhb2()
        {
            Assert.IsTrue(Lib.Powers.Where(p => p.Owner == "bard").All(p => p.Source.Book == "PHB2"));
            Assert.AreEqual(4, Lib.ParagonPaths.Count(p => p.Class == "bard"));
            Assert.AreEqual(4, Lib.ParagonPaths.Count(p => p.Class == "sorcerer"));
            Assert.IsNotNull(Lib.EpicDestinies.FirstOrDefault(d => d.Id == "fatesinger"));
        }

        [Test]
        public void MajesticWord_TheTargetSpendsASurgeAndRegainsTheCharismaModifierMore()
        {
            var g = new BattleGrid(12, 12);
            var bard = Bard(g, 5, 5);
            var friend = Fighter(g, 7, 5);
            friend.TakeDamage(new DamageInstance(friend.HitPoints.Maximum / 2 + 1, DamageTypes.None, DamageSource.Other));
            int hp = friend.HitPoints.Current, surges = friend.HitPoints.SurgesRemaining;
            Use(g, bard, "bard-majestic-word", 10, friend);
            Assert.AreEqual(surges - 1, friend.HitPoints.SurgesRemaining);
            Assert.AreEqual(hp + friend.HitPoints.SurgeValue + bard.AbilityModifier(Ability.Charisma), friend.HitPoints.Current);
        }

        [Test]
        public void MisdirectedMark_AnAllyMarksTheTarget()
        {
            var g = new BattleGrid(12, 12);
            var bard = Bard(g, 5, 5);
            Fighter(g, 6, 6);
            var foe = Kobold(g, "A", 9, 5);
            var o = Use(g, bard, "bard-misdirected-mark", 20, foe);
            Assert.IsTrue(o.Log.Lines.Any(l => l.Contains("marks")), string.Join(" / ", o.Log.Lines));
        }

        [Test]
        public void StirringShout_AnAllyWhoHitsTheTargetRegainsTheCharismaModifier()
        {
            var g = new BattleGrid(12, 12);
            var bard = Bard(g, 5, 5);
            var friend = Fighter(g, 8, 5);
            var foe = Kobold(g, "A", 9, 5);
            Use(g, bard, "bard-stirring-shout", 20, foe);
            friend.TakeDamage(new DamageInstance(friend.HitPoints.Maximum / 2 + 1, DamageTypes.None, DamageSource.Other));
            int hp = friend.HitPoints.Current;
            var o = Use(g, friend, "melee-basic-attack", 20, foe);
            Assert.IsTrue(o.Targets[0].Hit);
            Assert.AreEqual(hp + bard.AbilityModifier(Ability.Charisma), friend.HitPoints.Current);
        }

        [Test]
        public void WarSongStrike_AnAllyWhoHitsTheTargetGainsTemporaryHitPoints()
        {
            var g = new BattleGrid(12, 12);
            var bard = Bard(g, 8, 6);
            var friend = Fighter(g, 8, 5);
            var foe = Kobold(g, "A", 9, 5);
            Use(g, bard, "bard-war-song-strike", 20, foe);
            Use(g, friend, "melee-basic-attack", 20, foe);
            Assert.AreEqual(Math.Max(0, bard.AbilityModifier(Ability.Constitution)), friend.HitPoints.Temporary);
        }

        [Test]
        public void VerseOfTriumphAndBlunder_AreBuilt_AndTheHardOnesAreHidden()
        {
            Assert.IsNull(Lib.Power("bard-blunder").Unsupported);
            Assert.IsNull(Lib.Power("bard-verse-of-triumph").Unsupported);
            Assert.IsNotNull(Lib.Power("bard-echoes-of-the-guardian").Unsupported);
            Assert.IsNotNull(Lib.Power("bard-slayer-s-song").Unsupported);
        }
    }
}
