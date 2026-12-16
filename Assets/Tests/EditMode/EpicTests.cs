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
    /// <summary>The epic tier: levels 21-30, the four PHB epic destinies and the PHB epic feats.</summary>
    public class EpicTests
    {
        private static ContentLibrary Library => ContentLoadingTests.Library;

        private static readonly string[] Examples =
        {
            "example-fighter", "example-cleric", "example-paladin", "example-ranger",
            "example-rogue", "example-warlock", "example-warlord", "example-wizard",
        };

        /// <summary>Every d20 shows the same number; other dice show 4 or their maximum if lower.</summary>
        private sealed class Flat : IRandomProvider
        {
            private readonly int _d20;
            public Flat(int d20) => _d20 = d20;
            public int NextInclusive(int min, int max) => max == 20 ? _d20 : Math.Max(min, Math.Min(max, 4));
        }

        [Test]
        public void EveryExampleLevelsToThirtyLegally()
        {
            foreach (var id in Examples)
            {
                var build = Library.Hero(id);
                for (int level = 2; level <= 30; level++)
                {
                    build = build.With(LevelRules.AutoPick(build, Library));
                    Assert.That(CharacterRules.Validate(build, Library), Is.Empty, $"{id} at level {level}");
                }
                Assert.That(HeroFactory.Create(build, Library).Level, Is.EqualTo(30), id);
            }
        }

        [Test]
        public void EveryEpicClassPowerIsSupported()
        {
            var epic = Library.Powers.Where(p => p.Level >= 22 && p.Source.Book == "PHB").ToList();
            Assert.That(epic.Count, Is.GreaterThan(100));
            Assert.That(epic.Where(p => p.Unsupported != null).Select(p => p.Id), Is.Empty);
        }

        [TestCase(20)]
        [TestCase(11)]
        [TestCase(1)]
        public void EveryEpicPowerResolvesWithoutError(int d20)
        {
            var failures = new List<string>();
            foreach (var id in Examples)
            {
                var build = LevelRules.AutoLevel(Library.Hero(id), 30, Library);
                var owner = build.Class;
                foreach (var power in Library.Powers.Where(p => p.Owner == owner && p.Level >= 22 && p.Unsupported == null))
                {
                    var g = new BattleGrid(20, 20);
                    var hero = HeroFactory.Create(build, Library, Scenario.PartySide, "H");
                    var friend = HeroFactory.Create(Library.Hero("example-fighter"), Library, Scenario.PartySide, "F");
                    g.Place(hero, new GridPos(5, 5));
                    g.Place(friend, new GridPos(5, 6));
                    var foes = new[] { new GridPos(6, 5), new GridPos(6, 6), new GridPos(7, 5) }.Select((pos, i) =>
                    {
                        var k = MonsterFactory.Create(Library.Monster("kobold-dragonshield"), "K" + i, Scenario.MonsterSide);
                        g.Place(k, pos);
                        return k;
                    }).ToList();
                    bool friendly = power.Target.Kind == TargetKind.Ally || power.Target.Kind == TargetKind.EachAlly
                                    || power.Target.Kind == TargetKind.SelfOrAlly || power.Target.Kind == TargetKind.SelfAndAllies;
                    var targets = power.Target.Kind == TargetKind.Self ? new Combatant[] { hero }
                        : friendly ? new[] { friend }
                        : foes.Take(Math.Max(1, power.Target.Count)).ToArray();
                    if (!hero.Powers.IsRegistered(power.Id)) hero.Powers.Register(power.Id, power.Usage);
                    try
                    {
                        PowerResolver.Resolve(g, hero, power, targets, new Flat(d20), new ScriptedDecisions(), hero.Id);
                    }
                    catch (Exception e)
                    {
                        failures.Add($"{power.Id}: {e.GetType().Name}: {e.Message}");
                    }
                }
            }
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        [Test]
        public void TheSeventeenPhbEpicFeatsNeedTwentyFirstLevel()
        {
            var epic = Library.Feats.Where(f => f.Prerequisites.MinLevel == 21 && f.Source.Book == "PHB").ToList();
            Assert.That(epic.Count, Is.EqualTo(17));
            Assert.That(epic.All(FeatRules.Supported), Is.True);
        }

        [Test]
        public void DivineRecoveryRaisesTheHeroOnceADay()
        {
            var hero = HeroFactory.Create(Library.Hero("example-fighter"), Library, Scenario.PartySide, "F");
            hero.Features.Add(ClassFeature.DivineRecovery);
            DestinyFeatures.Register(hero);
            hero.TakeDamage(new DamageInstance(hero.HitPoints.Current));
            Assert.That(hero.HitPoints.State, Is.EqualTo(LifeState.Conscious));
            Assert.That(hero.HitPoints.Current, Is.EqualTo(hero.HitPoints.Maximum / 2));
            hero.TakeDamage(new DamageInstance(hero.HitPoints.Current));
            Assert.That(hero.HitPoints.State, Is.EqualTo(LifeState.Dying));
        }

        [Test]
        public void HealingWordReachesFartherAtHigherLevels()
        {
            var word = Library.Powers.First(p => p.Id == "cleric-healing-word");
            Assert.That(word.ForLevel(10).Range.Size, Is.EqualTo(5));
            Assert.That(word.ForLevel(11).Range.Size, Is.EqualTo(10));
            Assert.That(word.ForLevel(21).Range.Size, Is.EqualTo(15));
        }
    }
}
