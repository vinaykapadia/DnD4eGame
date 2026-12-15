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
    /// The computer's play of hero utility powers (TacticalAI.Utilities.cs): party buffs, cures, dispel magic on a hostile conjuration,
    /// the warlord's knight's move, and moving a stinking cloud. Ref: cleric.md, wizard_part1of2.md, warlord.md (PHB power entries).
    /// </summary>
    public class HeroUtilityAiTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class Rolls : IRandomProvider
        {
            private readonly Queue<int> _first;
            private readonly int _rest;
            public Rolls(int rest, params int[] first) { _rest = rest; _first = new Queue<int>(first); }
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _first.Count > 0 ? _first.Dequeue() : _rest));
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

        private static PowerDefinition Learn(Combatant c, string power)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, p.Unsupported);
            if (!c.PowerDefinitions.Contains(p)) c.PowerDefinitions.Add(p);
            if (!c.Powers.IsRegistered(p.Id)) c.Powers.Register(p.Id, p.Usage);
            return p;
        }

        /// <summary>The first creature listed acts first; the computer plays the party, nobody plays the monsters.</summary>
        private static string FirstTurn(BattleGrid g, params Combatant[] combatants)
        {
            var s = new CombatSession(g, combatants, new Rolls(10, 20), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = new TacticalAI(),
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            s.RunTurn();
            return string.Join("\n", s.Log);
        }

        [Test]
        public void Bless_IsCastWhenTwoEnemiesCloseWithAnAllyInTheBurst()
        {
            var g = new BattleGrid(14, 14);
            var c = Hero(g, "example-cleric", "C", 3, 3);
            var f = Hero(g, "example-fighter", "F", 4, 3);
            var k1 = Kobold(g, "K1", 5, 3);
            var k2 = Kobold(g, "K2", 5, 4);
            Learn(c, "cleric-bless");
            StringAssert.Contains("C uses Bless", FirstTurn(g, c, f, k1, k2));
        }

        [Test]
        public void Bless_IsKeptWhenNoEnemyIsNearOrAloneInTheFight()
        {
            var g = new BattleGrid(14, 14);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 1);
            var k = Kobold(g, "K1", 12, 12);
            Learn(c, "cleric-bless");
            StringAssert.DoesNotContain("uses Bless", FirstTurn(g, c, f, k));
        }

        [Test]
        public void CureLightWounds_GoesToAnAllyAtAQuarterOfItsHitPoints()
        {
            var g = new BattleGrid(14, 14);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            var r = Hero(g, "example-rogue", "R", 4, 3);
            var k = Kobold(g, "K1", 5, 3);
            r.HitPoints.TakeDamage(r.HitPoints.Current - r.HitPoints.Maximum / 4);
            Learn(f, "cleric-cure-light-wounds");
            var log = FirstTurn(g, f, r, k);
            StringAssert.Contains("F uses Cure Light Wounds on R", log);
        }

        [Test]
        public void KnightsMove_WalksAFarAllyNextToAnEnemy()
        {
            var g = new BattleGrid(20, 14);
            var w = Hero(g, "example-fighter", "W", 1, 1);
            var f = Hero(g, "example-fighter", "F", 1, 3);
            var k = Kobold(g, "K1", 12, 3);
            Learn(w, "warlord-knights-move");
            var log = FirstTurn(g, w, f, k);
            StringAssert.Contains("W uses Knight's Move on F", log);
            Assert.LessOrEqual(Targeting.Range(g, g.SpaceOf(f), g.SpaceOf(k)), 6, "F is brought up to the kobold:\n" + log);
        }

        [Test]
        public void DispelMagic_BreaksAnEnemyConjurationNextToAnAlly()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-wizard", "W", 1, 3);
            var f = Hero(g, "example-fighter", "F", 5, 3);
            var k = Kobold(g, "K1", 9, 5);
            var gp = Learn(k, "cleric-guardian-of-faith");
            var o = PowerResolver.Resolve(g, k, gp, Array.Empty<Combatant>(), new Rolls(10), new TestChoices(), k.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Learn(w, "wizard-dispel-magic");
            var zone = g.Zones.Single();
            // Put the guardian next to the fighter.
            Zones.Move(g, zone, new GridPos(6, 3));
            Assert.IsNotNull(zone);
            var log = FirstTurn(g, w, f, k);
            StringAssert.Contains("W uses Dispel Magic", log);
        }

        [Test]
        public void StinkingCloud_IsMovedOntoTheEnemies()
        {
            var g = new BattleGrid(20, 20);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            var k1 = Kobold(g, "K1", 9, 6);
            var k2 = Kobold(g, "K2", 10, 6);
            var p = Learn(w, "wizard-stinking-cloud");
            var area = PowerResolver.AreaChoices(g, w, p).First(a => a.X == 2 && a.Y == 6);
            var o = PowerResolver.Resolve(g, w, p, PowerResolver.AreaTargets(g, w, p, area), new Rolls(10), new TestChoices(), w.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            var cloud = g.Zones.Single();
            var before = cloud.Area.Origin;
            var log = FirstTurn(g, w, k1, k2);
            StringAssert.Contains("W moves the stinking cloud", log);
            Assert.AreNotEqual(before, cloud.Area.Origin);
        }
    }
}
