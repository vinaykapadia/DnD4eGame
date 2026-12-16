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
    /// <summary>How computer-run monsters move around damaging walls and zones (TacticalAI.Hazards.cs).</summary>
    public class HazardAiTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class Tens : IRandomProvider
        {
            private bool _first = true;
            public int NextInclusive(int min, int max)
            {
                int roll = _first ? 20 : 10; // the monster acts first
                _first = false;
                return Math.Max(min, Math.Min(max, roll));
            }
        }

        private static Combatant Monster(BattleGrid g, string monster, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster(monster), "K", Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            return k;
        }

        private static Combatant Fighter(BattleGrid g, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, "F");
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static void Zone(BattleGrid g, string power, GridRect area)
        {
            var wizard = HeroFactory.Create(Lib.Hero("example-wizard"), Lib, Scenario.PartySide, "W");
            var p = Lib.Power(power);
            Zones.Create(g, wizard, p, PowerResolver.AreaZoneOf(p), area, ownersTurn: false);
        }

        private static string MonsterTurn(BattleGrid g, Combatant monster, Combatant hero)
        {
            var s = new CombatSession(g, new[] { monster, hero }, new Tens(), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = new ScriptedDecisions(),
                [Scenario.MonsterSide] = new TacticalAI(),
            });
            s.Start();
            s.RunTurn();
            return string.Join("\n", s.Log);
        }

        [Test]
        public void Monster_GoesAroundAWallWithAnOpenEnd()
        {
            var g = new BattleGrid(12, 9);
            var k = Monster(g, "kobold-dragonshield", 2, 3);
            var f = Fighter(g, 6, 3);
            var wall = new GridRect(4, 1, 1, 5);
            Zone(g, "wizard-wall-of-fire", wall);
            var log = MonsterTurn(g, k, f);
            StringAssert.DoesNotContain("wall of fire", log);
            Assert.AreNotEqual(new GridPos(2, 3), g.PositionOf(k), log);
        }

        [Test]
        public void Monster_GoesThroughAWallWhenThereIsNoOtherWay()
        {
            var g = new BattleGrid(12, 7);
            var k = Monster(g, "kobold-dragonshield", 3, 3);
            var f = Fighter(g, 6, 3);
            Zone(g, "wizard-wall-of-fire", new GridRect(4, 0, 1, 7));
            var log = MonsterTurn(g, k, f);
            StringAssert.Contains("K takes", log);
            Assert.Greater(g.PositionOf(k).X, 4, log);
            StringAssert.Contains("K uses", log);
        }

        [Test]
        public void Minion_NeverWalksIntoAWall()
        {
            var g = new BattleGrid(12, 7);
            var k = Monster(g, "kobold-tunneler", 2, 3);
            var f = Fighter(g, 6, 3);
            Zone(g, "wizard-wall-of-fire", new GridRect(4, 0, 1, 7));
            var log = MonsterTurn(g, k, f);
            StringAssert.DoesNotContain("K takes", log);
            Assert.Less(g.PositionOf(k).X, 4, log);
        }

        [Test]
        public void Monster_StepsOutOfADamagingZoneAndStillAttacks()
        {
            var g = new BattleGrid(12, 7);
            var k = Monster(g, "kobold-dragonshield", 5, 3);
            var f = Fighter(g, 6, 3);
            var cloud = new GridRect(5, 3, 1, 1);
            Zone(g, "wizard-cloud-of-daggers", cloud);
            var log = MonsterTurn(g, k, f);
            Assert.IsFalse(g.SpaceOf(k).Overlaps(cloud), log);
            Assert.IsTrue(GridGeometry.Adjacent(g.SpaceOf(k), g.SpaceOf(f)), log);
            StringAssert.Contains("K uses", log);
        }
    }
}
