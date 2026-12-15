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
    /// <summary>
    /// Smoke tests for the level 2-10 class powers that the engine now runs: each one must resolve against
    /// adjacent kobolds without throwing, and the importer's gap list must stay in step with the engine.
    /// </summary>
    public class HigherLevelPowerTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class SameRoll : IRandomProvider
        {
            private readonly int _value;
            public SameRoll(int value) => _value = value;
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _value));
        }

        private static IEnumerable<PowerDefinition> Runnable() =>
            Lib.Powers.Where(p => p.Level >= 2 && p.Level <= 10 && p.Unsupported == null
                                  && p.Trigger == TriggerKind.None
                                  && (p.Kind == PowerKind.Attack || p.Kind == PowerKind.Utility));

        [Test]
        public void ManyHigherLevelPowersAreRunnable()
        {
            var all = Lib.Powers.Where(p => p.Level >= 2 && p.Level <= 10
                                            && (p.Kind == PowerKind.Attack || p.Kind == PowerKind.Utility)).ToList();
            var ok = all.Count(p => p.Unsupported == null);
            Assert.GreaterOrEqual(ok, 100, $"{ok} of {all.Count} run");
        }

        [Test]
        public void EveryRunnableHigherLevelPower_ResolvesWithoutThrowing()
        {
            var failures = new List<string>();
            foreach (var p in Runnable())
            {
                var build = "example-" + p.Owner;
                try
                {
                    var g = new BattleGrid(12, 12);
                    var user = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.PartySide, "U");
                    g.Place(user, new GridPos(5, 5));
                    var a = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "A", Scenario.MonsterSide);
                    var b = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "B", Scenario.MonsterSide);
                    g.Place(a, new GridPos(6, 5));
                    g.Place(b, new GridPos(6, 6));
                    PowerResolver.Resolve(g, user, p, new[] { a, b }, new SameRoll(19), new TestChoices(), user.Id);
                }
                catch (Exception e)
                {
                    failures.Add($"{p.Id}: {e.GetType().Name} {e.Message}");
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
