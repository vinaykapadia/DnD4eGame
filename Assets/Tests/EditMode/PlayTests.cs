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
    /// <summary>Plays a side from a script; anything not scripted falls back to the computer's choice.</summary>
    internal sealed class ScriptedDecisions : ICombatDecisions
    {
        public readonly Queue<CombatCommand> Commands = new Queue<CombatCommand>();
        public Func<TriggerOffer, bool> Trigger = _ => true;
        public Func<Combatant, Combatant, bool> Opportunity = (a, t) => true;
        public Func<Combatant, int, IReadOnlyList<GridPos>> Shift = (m, d) => Array.Empty<GridPos>();
        public Func<Combatant, ForcedMoveKind, int, IReadOnlyList<GridPos>> Forced = (t, k, d) => Array.Empty<GridPos>();
        public readonly List<string> Refusals = new List<string>();
        public readonly List<TriggerOffer> Offers = new List<TriggerOffer>();

        public CombatCommand ChooseCommand(CombatSession s, Combatant active) =>
            Commands.Count > 0 ? Commands.Dequeue() : CombatCommand.EndTurn();
        public bool UseTrigger(CombatSession s, TriggerOffer offer)
        {
            Offers.Add(offer);
            return Trigger(offer);
        }
        public bool TakeOpportunityAttack(CombatSession s, Combatant attacker, Combatant target) => Opportunity(attacker, target);
        public void CommandRefused(CombatSession s, Combatant active, CombatCommand command, string reason) => Refusals.Add($"{command}: {reason}");
        public IReadOnlyList<GridPos> ForcedMovePath(Combatant user, Combatant target, ForcedMoveKind kind, int distance) => Forced(target, kind, distance);
        public IReadOnlyList<GridPos> ShiftPath(Combatant mover, int distance) => Shift(mover, distance);
        public Combatant ChooseCreature(Combatant user, IReadOnlyList<Combatant> candidates) => candidates.FirstOrDefault();
        public bool TakeOptional(Combatant user, EffectStep step) => true;
        public Func<Combatant, int, bool, IReadOnlyList<GridPos>> Maneuver = (m, d, before) => Array.Empty<GridPos>();
        public bool UseFeatures { get; set; } = true;
        public bool UseFeature(Combatant user, string question) => UseFeatures;
        public Func<IReadOnlyList<string>, int> Option = o => 0;
        public int ChooseOption(Combatant user, string question, IReadOnlyList<string> options) => Option(options);
        public Func<IReadOnlyList<GridPos>, GridPos?> Square = s => s.Count > 0 ? s[0] : (GridPos?)null;
        public GridPos? ChooseSquare(Combatant user, PowerDefinition power, IReadOnlyList<GridPos> squares, string question) => Square(squares);
        public GridPos? Teleport { get; set; }
        public GridPos? TeleportDestination(Combatant mover, int distance, string why) => Teleport;
        public IReadOnlyList<GridPos> ManeuverPath(Combatant mover, PowerDefinition power, IReadOnlyList<Combatant> targets, int distance, bool beforeAttack) =>
            Maneuver(mover, distance, beforeAttack);
        /// <summary>Who acts first among consecutive allies (default: the order as rolled).</summary>
        public Func<IReadOnlyList<Combatant>, Combatant> Turn = c => c[0];
        public readonly List<IReadOnlyList<Combatant>> TurnChoices = new List<IReadOnlyList<Combatant>>();
        public Combatant ChooseTurn(CombatSession s, IReadOnlyList<Combatant> candidates)
        {
            TurnChoices.Add(candidates);
            return Turn(candidates);
        }
        /// <summary>Whether a delaying creature steps back in (default: at once).</summary>
        public Func<Combatant, bool> Return = _ => true;
        public bool ReturnFromDelay(CombatSession s, Combatant delayer) => Return(delayer);
    }

    // Ref: Brief 06 §3.3–3.6, D5–D9.
    public class PlayTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        [Test]
        public void ExampleFighter_NumbersFollowTheCreationRules()
        {
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            Assert.AreEqual(34, f.HitPoints.Maximum, "15 + Con 14 + Toughness 5");
            Assert.AreEqual(11, f.HitPoints.SurgesRemaining, "9 + Con mod 2");
            Assert.AreEqual(18, f.Defense(DefenseKind.AC), "10 + chainmail 6 + heavy shield 2");
            Assert.AreEqual(16, f.Defense(DefenseKind.Fortitude), "10 + Str 3 + fighter 2 + human 1");
            Assert.AreEqual(14, f.Defense(DefenseKind.Reflex), "10 + Int 1 + shield 2 + human 1");
            Assert.AreEqual(13, f.Defense(DefenseKind.Will), "10 + Wis 2 + human 1");
            Assert.AreEqual(0, f.InitiativeModifier);
            Assert.AreEqual(5, f.Speed, "human 6, chainmail −1");
            Assert.AreEqual(11, f.DexterityScore);
            Assert.AreEqual(7, PowerResolver.AttackBonus(f, f.MeleeBasicAttack), "Str 3 + longsword 3 + Weapon Talent 1");
            Assert.AreEqual("melee-basic-attack", f.MeleeBasicAttack.Id);
        }

        [Test]
        public void Scenarios_BuildFromData()
        {
            Assert.IsEmpty(Lib.Errors, string.Join("\n", Lib.Errors));
            foreach (var id in new[] { "sandbox-skirmish", "sandbox-hard" })
            {
                var s = Scenario.Build(Lib, id);
                Assert.AreEqual(12, s.Grid.Width);
                Assert.AreEqual(10, s.Grid.Height);
                Assert.IsTrue(s.Grid[new GridPos(0, 0)].Blocking);
                Assert.IsTrue(s.Grid[new GridPos(8, 2)].Difficult);
                Assert.AreEqual(1, s.Combatants.Count(c => c.Side == Scenario.PartySide));
            }
            var easy = Scenario.Build(Lib, "sandbox-skirmish");
            Assert.AreEqual(new[] { "Fighter", "Kobold Quickblade 1", "Kobold Tunneler 1", "Kobold Tunneler 2" },
                easy.Combatants.Select(c => c.Id).ToArray());
        }

        [Test]
        public void Pathfinder_PathsAreLegal_AndAvoidOpportunityAttacks()
        {
            var g = new BattleGrid(8, 8);
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            var k = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), "T");
            g.Place(f, new GridPos(3, 3));
            g.Place(k, new GridPos(4, 3));
            var reach = Pathfinder.Reachable(g, f, MoveMode.Walk);
            Assert.IsFalse(reach.ContainsKey(new GridPos(4, 3)), "can't end in the kobold's square");
            foreach (var o in reach.Values)
                Assert.IsTrue(Movement.Validate(g, f, o.Path, MoveMode.Walk).Legal);
            // Leaving the kobold's reach always provokes; moving within it costs nothing extra but provokes too.
            Assert.AreEqual(1, reach[new GridPos(0, 3)].Risk);
            var shifts = Pathfinder.Reachable(g, f, MoveMode.Shift);
            Assert.AreEqual(7, shifts.Count, "8 neighbours minus the kobold's square");
            Assert.IsTrue(shifts.Values.All(o => o.Risk == 0));
        }

        [Test]
        public void Pathfinder_PrefersStraightPaths()
        {
            var g = new BattleGrid(10, 10);
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            g.Place(f, new GridPos(1, 5));
            var reach = Pathfinder.Reachable(g, f, MoveMode.Walk);
            CollectionAssert.AreEqual(new[] { new GridPos(2, 5), new GridPos(3, 5), new GridPos(4, 5), new GridPos(5, 5) },
                reach[new GridPos(5, 5)].Path, "a straight walk stays on its row");
            CollectionAssert.AreEqual(new[] { new GridPos(2, 4), new GridPos(3, 3), new GridPos(4, 2) },
                reach[new GridPos(4, 2)].Path, "a diagonal walk stays on its diagonal");
            var bent = reach[new GridPos(5, 3)].Path;
            Assert.AreEqual(4, bent.Count);
            Assert.IsTrue(bent.Zip(bent.Skip(1), (a, b) => b.Y - a.Y).Count(d => d > 0) == 0, "never steps back away from the target row");
        }

        private static (CombatSession s, Combatant f, Combatant k, ScriptedDecisions party, ScriptedDecisions monsters)
            Duel(string monster, GridPos fighterAt, GridPos monsterAt, params int[] rolls)
        {
            var g = new BattleGrid(10, 10);
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            var k = MonsterFactory.Create(Lib.Monster(monster), "K");
            g.Place(f, fighterAt);
            g.Place(k, monsterAt);
            var party = new ScriptedDecisions();
            var monsters = new ScriptedDecisions();
            var s = new CombatSession(g, new[] { f, k }, new ScriptedRandomProvider(rolls), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });
            return (s, f, k, party, monsters);
        }

        [Test]
        public void CombatChallenge_MarksOnAttack_InterruptsAShiftAway()
        {
            // Initiative: fighter 20, kobold 1. Fighter attacks and misses; the kobold shifts away and is interrupted.
            var (s, f, k, party, monsters) = Duel("kobold-quickblade", new GridPos(3, 3), new GridPos(4, 3),
                20, 1, // initiative
                2,     // fighter's attack misses
                15, 5, // Combat Challenge interrupt hits: d20, 1d8
                10);   // spare
            s.Start();
            Assert.AreEqual(f, s.Encounter.Initiative.Order[0]);
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", k));
            s.RunTurn();
            Assert.AreEqual(f.Id, k.MarkedBy, "marked on a miss too");

            monsters.Commands.Enqueue(CombatCommand.Power("shifty"));
            monsters.Shift = (m, d) => new[] { new GridPos(5, 3) };
            s.RunTurn();
            Assert.AreEqual(1, party.Offers.Count, string.Join("\n", s.Log));
            Assert.AreEqual(29 - 8, k.HitPoints.Current, "1d8 5 + Str 3");
            Assert.AreEqual(new GridPos(5, 3), s.Grid.PositionOf(k), "the shift goes ahead after the interrupt");
            Assert.IsFalse(f.ImmediateActionAvailable);
        }

        [Test]
        public void CombatChallenge_InterruptsAnAttackOnSomeoneElse()
        {
            var g = new BattleGrid(10, 10);
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            var ally = new Combatant("Ally", new HitPoints(30, true, 5)) { Side = Scenario.PartySide };
            var k = MonsterFactory.Create(Lib.Monster("kobold-quickblade"), "K");
            g.Place(f, new GridPos(3, 3));
            g.Place(k, new GridPos(4, 3));
            g.Place(ally, new GridPos(5, 3));
            k.AddEffect(new Effect("Combat Challenge (mark)", f.Id, DurationKind.UntilRemoved, f.Id) { MarkerId = f.Id }.With(Condition.Marked), null);
            var party = new ScriptedDecisions();
            var monsters = new ScriptedDecisions();
            var s = new CombatSession(g, new Combatant[] { f, ally, k }, new ScriptedRandomProvider(1, 1, 20, 15, 3, 10, 2), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });
            s.Start(); // initiative: fighter 1, ally 1, kobold 20 (the kobold goes first)
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0], string.Join(",", s.Encounter.Initiative.Order.Select(c => c.Id)));
            monsters.Commands.Enqueue(CombatCommand.Power("short-sword", ally));
            s.RunTurn();
            Assert.AreEqual(1, party.Offers.Count, string.Join("\n", s.Log));
            Assert.AreEqual(29 - 6, k.HitPoints.Current, "interrupt: 1d8 3 + Str 3");
        }

        [Test]
        public void CombatSuperiority_OpportunityAttackAddsWisdom_AndAHitStopsTheMove()
        {
            var (s, f, k, party, monsters) = Duel("kobold-tunneler", new GridPos(3, 3), new GridPos(4, 3),
                1, 20,  // kobold first
                6,      // OA: 6 + 7 + Wis 2 = 15 = tunneler AC 15, hits
                4, 10);
            s.Start();
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(5, 3), new GridPos(6, 3) }));
            s.RunTurn();
            Assert.AreEqual(LifeState.Dead, k.HitPoints.State, string.Join("\n", s.Log));
            Assert.IsFalse(s.Grid.IsPlaced(k), "dead monsters leave the board");
            Assert.AreEqual(CombatResult.PartyWins, s.Result);
        }

        [Test]
        public void OpportunityAttack_DeclinedKeepsTheAction()
        {
            var (s, f, k, party, monsters) = Duel("kobold-quickblade", new GridPos(3, 3), new GridPos(4, 3), 1, 20, 10, 10);
            party.Opportunity = (a, t) => false;
            s.Start();
            monsters.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(5, 3), new GridPos(6, 3) }));
            s.RunTurn();
            Assert.AreEqual(new GridPos(6, 3), s.Grid.PositionOf(k));
            Assert.IsFalse(f.OpportunityActionUsedThisTurn);
        }

        [Test]
        public void DragonshieldTactics_FollowsAFighterWhoShiftsAway_D7()
        {
            var (s, f, k, party, _) = Duel("kobold-dragonshield", new GridPos(3, 3), new GridPos(4, 3), 20, 1, 10, 10, 10);
            var ai = new TacticalAI();
            var session = new CombatSession(s.Grid, new[] { f, k }, new ScriptedRandomProvider(20, 1, 10, 10), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = ai,
            });
            session.Start();
            party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(2, 3) }, MoveMode.Shift));
            session.RunTurn();
            Assert.AreEqual(new GridPos(2, 3), session.Grid.PositionOf(f));
            Assert.IsTrue(GridGeometry.Adjacent(session.Grid.SpaceOf(f), session.Grid.SpaceOf(k)), string.Join("\n", session.Log));
            Assert.IsFalse(k.ImmediateActionAvailable);
        }

        [Test]
        public void TideOfIron_ThroughTheSession_PushesAndFollows()
        {
            var (s, f, k, party, _) = Duel("kobold-dragonshield", new GridPos(3, 3), new GridPos(4, 3), 20, 1, 15, 4, 10);
            party.Forced = (t, kind, d) => new[] { new GridPos(5, 3) };
            s.Start();
            party.Commands.Enqueue(CombatCommand.Power("fighter-tide-of-iron", k));
            s.RunTurn();
            Assert.AreEqual(new GridPos(5, 3), s.Grid.PositionOf(k), string.Join("\n", s.Log));
            Assert.AreEqual(new GridPos(4, 3), s.Grid.PositionOf(f));
            Assert.AreEqual(f.Id, k.MarkedBy);
        }

        [Test]
        public void RefusedCommands_AreReported()
        {
            var (s, f, k, party, _) = Duel("kobold-quickblade", new GridPos(1, 1), new GridPos(8, 8), 20, 1, 10);
            s.Start();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", k));
            s.RunTurn();
            StringAssert.Contains("out of range", party.Refusals.Single());
        }

        [TestCase("sandbox-skirmish", 1)]
        [TestCase("sandbox-skirmish", 2)]
        [TestCase("sandbox-skirmish", 3)]
        [TestCase("sandbox-hard", 4)]
        [TestCase("sandbox-hard", 5)]
        public void WholeFight_ComputerVsComputer_Finishes(string encounter, int seed)
        {
            var scenario = Scenario.Build(Lib, encounter);
            var s = CombatSession.FromScenario(scenario, new SeededRandomProvider(seed), new TacticalAI(), new TacticalAI());
            var result = s.RunToEnd(400);
            Assert.AreNotEqual(CombatResult.Ongoing, result, string.Join("\n", s.Log.Skip(Math.Max(0, s.Log.Count - 60))));
            TestContext.WriteLine($"{encounter} seed {seed}: {result} after round {s.Encounter.Round}");
        }
    }
}
