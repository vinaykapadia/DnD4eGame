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
    /// The last warlock and warlord powers of levels 2-10 (Brief 13): shadow form, knight's move, villain's nightmare, guide the charge,
    /// iron dragon charge, knock them down. Ref: warlock.md PHB p. 136; warlord.md PHB pp. 146-148; 02_combat_and_conditions.md.
    /// </summary>
    public class WarlordWarlockLeftoverTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Scripted first rolls, then every die rolls <see cref="Rest"/>.</summary>
        private sealed class Dial : IRandomProvider
        {
            private readonly Queue<int> _first;
            private readonly int _rest;
            public Dial(int rest, params int[] first) { _rest = rest; _first = new Queue<int>(first); }
            public void Flush() => _first.Clear();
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

        private static void Learn(Combatant c, string power)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, $"{power}: {p.Unsupported}");
            c.PowerDefinitions.Add(p);
            c.Powers.Register(p.Id, p.Usage);
        }

        private static (CombatSession s, ScriptedDecisions party, ScriptedDecisions monsters) Session(BattleGrid g, IRandomProvider random, params Combatant[] combatants)
        {
            var party = new ScriptedDecisions();
            var monsters = new ScriptedDecisions();
            var s = new CombatSession(g, combatants, random, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });
            return (s, party, monsters);
        }

        private static IReadOnlyList<GridPos> Path(params (int x, int y)[] squares) => squares.Select(p => new GridPos(p.x, p.y)).ToList();

        [Test]
        public void AllSixImport()
        {
            foreach (var id in new[] { "warlock-shadow-form", "warlord-knights-move", "warlord-villains-nightmare", "warlord-guide-the-charge",
                         "warlord-iron-dragon-charge", "warlord-knock-them-down" })
                Assert.IsNull(Lib.Power(id).Unsupported, id);
        }

        // ---------------------------------------------------------------- Shadow form

        [Test]
        public void ShadowForm_MakesTheWarlockInsubstantialAndFlying_WithoutStandardActions_UntilItReverts()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-warlock", "W", 3, 3);
            var k = Kobold(g, "K", 12, 12);
            Learn(w, "warlock-shadow-form");
            Learn(w, "warlock-eldritch-blast");
            var dial = new Dial(15, 20, 1);
            var (s, party, _) = Session(g, dial, w, k);
            s.Start();
            dial.Flush();
            party.Commands.Enqueue(CombatCommand.Power("warlock-shadow-form"));
            party.Commands.Enqueue(CombatCommand.Power("warlock-eldritch-blast", k));
            s.RunTurn();
            Assert.IsTrue(w.IsInsubstantial);
            Assert.AreEqual(6, w.FlySpeed);
            Assert.IsTrue(w.NoStandardActions);
            Assert.IsTrue(party.Refusals.Any(r => r.Contains("standard")), string.Join("\n", party.Refusals) + "\n" + string.Join("\n", s.Log));
            Assert.IsTrue(w.PowerDefinitions.Any(p => p.Id == "warlock-shadow-form-revert"), "the way back is offered");
            // Still can't act on a standard on the next turn, until it reverts as a minor action.
            s.RunTurn(); // the kobold
            party.Commands.Enqueue(CombatCommand.Power("warlock-eldritch-blast", k));
            party.Commands.Enqueue(CombatCommand.Power("warlock-shadow-form-revert"));
            s.RunTurn();
            Assert.AreEqual(2, party.Refusals.Count(r => r.Contains("standard")), string.Join("\n", party.Refusals));
            Assert.IsFalse(w.IsInsubstantial);
            Assert.AreEqual(0, w.FlySpeed);
            Assert.IsFalse(w.PowerDefinitions.Any(p => p.Id == "warlock-shadow-form-revert"));
        }

        // ---------------------------------------------------------------- Knight's move

        [Test]
        public void KnightsMove_TheAllyMovesAsAFreeAction_AndProvokes()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            var k = Kobold(g, "K", 3, 2);
            Learn(w, "warlord-knights-move");
            var dial = new Dial(15, 20, 1, 1);
            var (s, party, _) = Session(g, dial, w, f, k);
            party.Shift = (m, d) => m == f ? Path((4, 1), (5, 1), (6, 1)) : Array.Empty<GridPos>();
            s.Start();
            dial.Flush();
            party.Commands.Enqueue(CombatCommand.Power("warlord-knights-move", f));
            s.RunTurn();
            Assert.AreEqual(new GridPos(6, 1), g.PositionOf(f), string.Join("\n", s.Log));
            Assert.IsTrue(s.Log.Any(l => l.Contains("opportunity attack")), "a move provokes: " + string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Knock them down

        [Test]
        public void KnockThemDown_EveryAllyMovesAndAttacksForNoDamage_AndKnocksTheTargetProne()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var f = Hero(g, "example-fighter", "F", 3, 6);
            var k = Kobold(g, "K", 6, 5);
            var a2 = Kobold(g, "A2", 3, 8);
            Learn(w, "warlord-knock-them-down");
            var dial = new Dial(20, 20, 1, 1, 1);
            var (s, party, _) = Session(g, dial, w, f, k, a2);
            party.Maneuver = (m, d, before) => m == f ? Path((3, 7)) : Array.Empty<GridPos>();
            s.Start();
            dial.Flush();
            party.Commands.Enqueue(CombatCommand.Power("warlord-knock-them-down", k));
            int hp = a2.HitPoints.Current;
            s.RunTurn();
            Assert.IsTrue(k.Conditions.Has(Condition.Prone), "the target is knocked prone: " + string.Join("\n", s.Log));
            Assert.AreEqual(new GridPos(3, 7), g.PositionOf(f), "the ally moved up to 3 squares");
            Assert.IsTrue(a2.Conditions.Has(Condition.Prone), "the ally's attack knocks its target prone: " + string.Join("\n", s.Log));
            Assert.AreEqual(hp, a2.HitPoints.Current, "and deals no damage");
        }

        // ---------------------------------------------------------------- Villain's nightmare

        [Test]
        public void VillainsNightmare_CancelsTheTargetsWalkingWhileTheWarlordIsAdjacent()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Learn(w, "warlord-villains-nightmare");
            var dial = new Dial(20, 20, 1);
            var (s, party, monsters) = Session(g, dial, w, k);
            s.Start();
            dial.Flush();
            party.Commands.Enqueue(CombatCommand.Power("warlord-villains-nightmare", k));
            s.RunTurn();
            Assert.IsTrue(w.Effects.Any(e => e.CancelMovesOfId == "K"), string.Join("\n", s.Log));
            monsters.Commands.Enqueue(CombatCommand.Move(Path((7, 5), (8, 5))));
            s.RunTurn();
            Assert.AreEqual(new GridPos(6, 5), g.PositionOf(k), "the move was cancelled: " + string.Join("\n", s.Log));
            Assert.IsTrue(s.Log.Any(l => l.Contains("cancels")), string.Join("\n", s.Log));
            Assert.IsFalse(w.ImmediateActionAvailable, "an immediate action was spent");
        }

        [Test]
        public void VillainsNightmare_DoesNothingWhenTheWarlordIsNotAdjacent()
        {
            var g = new BattleGrid(14, 14);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Learn(w, "warlord-villains-nightmare");
            var dial = new Dial(20, 20, 1);
            var (s, party, monsters) = Session(g, dial, w, k);
            s.Start();
            dial.Flush();
            party.Commands.Enqueue(CombatCommand.Power("warlord-villains-nightmare", k));
            party.Commands.Enqueue(CombatCommand.Move(Path((4, 5), (3, 5), (2, 5))));
            s.RunTurn();
            monsters.Commands.Enqueue(CombatCommand.Move(Path((7, 5), (8, 5))));
            s.RunTurn();
            Assert.AreEqual(new GridPos(8, 5), g.PositionOf(k), string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Guide the charge

        [Test]
        public void GuideTheCharge_AddsIntelligenceToTheDamage_PushesTheTargetAndLetsTheAllyShift()
        {
            var g = new BattleGrid(16, 16);
            var f = Hero(g, "example-fighter", "F", 3, 5);
            var w = Hero(g, "example-warlord", "W", 3, 3);
            var k = Kobold(g, "K", 8, 5);
            Learn(w, "warlord-guide-the-charge");
            var dial = new Dial(20, 20, 1, 1);
            var (s, party, _) = Session(g, dial, f, w, k);
            party.Forced = (t, kind, d) => Path((t.Id == "K" ? 9 : 0, 5), (10, 5));
            party.Shift = (m, d) => m == f ? Path((8, 5), (9, 5)) : Array.Empty<GridPos>();
            s.Start();
            dial.Flush();
            party.Commands.Enqueue(CombatCommand.Charge(Path((4, 5), (5, 5), (6, 5), (7, 5)), k));
            s.RunTurn();
            Assert.IsTrue(s.Log.Any(l => l.Contains("charge gets +")), string.Join("\n", s.Log));
            Assert.AreEqual(new GridPos(10, 5), g.PositionOf(k), "pushed 2: " + string.Join("\n", s.Log));
            Assert.AreEqual(new GridPos(9, 5), g.PositionOf(f), "the ally shifted to stay adjacent");
            Assert.IsFalse(w.ImmediateActionAvailable);
            Assert.IsFalse(f.Effects.Any(e => e.ChargePush > 0), "the effect ends with the charge");
        }

        // ---------------------------------------------------------------- Iron dragon charge

        [Test]
        public void IronDragonCharge_TheWarlordChargesAsPartOfTheAttack_AndAnAllyChargesTheSameTarget()
        {
            var g = new BattleGrid(16, 16);
            var w = Hero(g, "example-warlord", "W", 2, 5);
            var f = Hero(g, "example-fighter", "F", 3, 7);
            var k = Kobold(g, "K", 8, 5);
            Learn(w, "warlord-iron-dragon-charge");
            var dial = new Dial(20, 20, 1, 1);
            var (s, party, _) = Session(g, dial, w, f, k);
            party.Maneuver = (m, d, before) => m == w ? Path((3, 5), (4, 5), (5, 5), (6, 5), (7, 5)) : Path((4, 6), (5, 6), (6, 6), (7, 6));
            s.Start();
            dial.Flush();
            int hp = k.HitPoints.Current;
            party.Commands.Enqueue(CombatCommand.Power("warlord-iron-dragon-charge", k));
            s.RunTurn();
            Assert.AreEqual(new GridPos(7, 5), g.PositionOf(w), "the warlord charged: " + string.Join("\n", s.Log));
            Assert.Less(k.HitPoints.Current, hp);
            Assert.IsTrue(s.Log.Any(l => l.Contains("charges") && l.Contains("iron dragon charge")), string.Join("\n", s.Log));
            Assert.AreEqual(new GridPos(7, 6), g.PositionOf(f), "the ally charged the same target");
            Assert.IsFalse(f.ImmediateActionAvailable);
        }

        [Test]
        public void IronDragonCharge_NeedsAChargeThatReachesTheTarget()
        {
            var g = new BattleGrid(16, 16);
            var w = Hero(g, "example-warlord", "W", 2, 5);
            var k = Kobold(g, "K", 12, 5);
            Learn(w, "warlord-iron-dragon-charge");
            var dial = new Dial(20, 20, 1);
            var (s, party, _) = Session(g, dial, w, k);
            party.Maneuver = (m, d, before) => Array.Empty<GridPos>();
            s.Start();
            dial.Flush();
            int hp = k.HitPoints.Current;
            party.Commands.Enqueue(CombatCommand.Power("warlord-iron-dragon-charge", k));
            s.RunTurn();
            Assert.AreEqual(hp, k.HitPoints.Current, "no charge, no attack");
            Assert.IsTrue(w.Powers.IsAvailable("warlord-iron-dragon-charge"), "and the daily isn't spent");
        }
    }
}
