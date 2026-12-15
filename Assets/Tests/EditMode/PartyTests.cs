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
    /// The party (Brief 09). Ref: Docs/RulesCorpus/03_math_and_design_chassis.md §1 "Building a Combat Encounter (RC
    /// pp. 285–288)", "Encounter Level (DMG p. 56–57)"; 01_core_mechanics_and_skills.md "Heal (Wisdom) (RC pp. 145–146)";
    /// 02_combat_and_conditions.md §9 Delay; Brief 03 D1.
    /// </summary>
    public class PartyTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class Rolls : IRandomProvider
        {
            private readonly Queue<int> _first;
            private readonly int _rest;
            public Rolls(int rest, params int[] first)
            {
                _rest = rest;
                _first = new Queue<int>(first);
            }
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

        private static CombatSession Session(BattleGrid g, IRandomProvider random, ICombatDecisions party, ICombatDecisions monsters,
            params Combatant[] all) =>
            new CombatSession(g, all, random, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });

        // ---- The encounter budget ----

        [Test]
        public void Budget_FollowsTheTable()
        {
            Assert.AreEqual(100, EncounterBudget.XpPerCharacter(1));
            Assert.AreEqual(4150, EncounterBudget.XpPerCharacter(22));
            Assert.AreEqual(111000, EncounterBudget.XpPerCharacter(40));
            Assert.AreEqual(500, EncounterBudget.Budget(1, 5));
            // DMG p. 56: a 9th-level encounter for five (2,000 XP) is 7th level for six and 10th level for four.
            Assert.AreEqual(9, EncounterBudget.EncounterLevel(2000, 5));
            Assert.AreEqual(7, EncounterBudget.EncounterLevel(2000, 6));
            Assert.AreEqual(10, EncounterBudget.EncounterLevel(2000, 4));
            // DMG p. 57: spending 2,200 of a 10th-level budget of 2,500 for five makes a 9th-level encounter.
            Assert.AreEqual(9, EncounterBudget.EncounterLevel(2200, 5));
            Assert.AreEqual(0, EncounterBudget.EncounterLevel(300, 4), "below the level 1 budget");
        }

        [Test]
        public void Difficulty_EasyStandardHard()
        {
            Assert.AreEqual(EncounterDifficulty.Easy, EncounterBudget.Difficulty(3, 5));
            Assert.AreEqual(EncounterDifficulty.Easy, EncounterBudget.Difficulty(0, 1));
            Assert.AreEqual(EncounterDifficulty.Standard, EncounterBudget.Difficulty(5, 5));
            Assert.AreEqual(EncounterDifficulty.Standard, EncounterBudget.Difficulty(6, 5));
            Assert.AreEqual(EncounterDifficulty.Hard, EncounterBudget.Difficulty(7, 5));
            Assert.AreEqual(EncounterDifficulty.Hard, EncounterBudget.Difficulty(9, 5));
            Assert.AreEqual(EncounterDifficulty.BeyondHard, EncounterBudget.Difficulty(10, 5));
            Assert.AreEqual(2, EncounterBudget.PartyLevel(new[] { 1, 2, 2, 3 }));
        }

        [TestCase("party-easy", 300, EncounterDifficulty.Easy)]
        [TestCase("party-standard", 425, EncounterDifficulty.Standard)]
        [TestCase("party-hard", 650, EncounterDifficulty.Hard)]
        public void PartyEncounters_AreSizedForFourHeroes(string id, int xp, EncounterDifficulty difficulty)
        {
            var def = Lib.Encounter(id);
            Assert.AreEqual(xp, Scenario.MonsterXp(Lib, def));
            Assert.AreEqual(5, Scenario.PartySlots(def));
            Assert.AreEqual(difficulty, EncounterBudget.Difficulty(EncounterBudget.EncounterLevel(xp, 4), 1));
        }

        // ---- Building a party fight ----

        [Test]
        public void Scenario_PlacesThePartyInPickOrder()
        {
            var party = new[] { "example-paladin", "example-ranger", "example-warlock", "example-warlord", "example-cleric" }
                .Select(Lib.Hero).ToList();
            var s = Scenario.Build(Lib, "party-standard", party);
            var heroes = s.Combatants.Where(c => c.Side == Scenario.PartySide).ToList();
            Assert.AreEqual(5, heroes.Count);
            var slots = Lib.Encounter("party-standard").Heroes;
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(party[i].Id, heroes[i].DefinitionId);
                Assert.AreEqual(new GridPos(slots[i].X, slots[i].Y), s.Grid.PositionOf(heroes[i]));
            }
            Assert.AreEqual(7, s.Combatants.Count(c => c.Side == Scenario.MonsterSide));
        }

        [Test]
        public void Scenario_WithoutAPartyUsesTheEncounterHeroes()
        {
            var s = Scenario.Build(Lib, "party-easy");
            CollectionAssert.AreEqual(new[] { "example-fighter", "example-cleric", "example-rogue", "example-wizard" },
                s.Combatants.Where(c => c.Side == Scenario.PartySide).Select(c => c.DefinitionId).ToArray());
        }

        [Test]
        public void Scenario_TooManyHeroesOrTwinsAreHandled()
        {
            var six = Enumerable.Repeat(Lib.Hero("example-fighter"), 6).ToList();
            Assert.Throws<ArgumentException>(() => Scenario.Build(Lib, "party-easy", six));
            var s = Scenario.Build(Lib, "party-easy", six.Take(2).ToList());
            var names = s.Combatants.Where(c => c.Side == Scenario.PartySide).Select(c => c.Id).ToList();
            Assert.AreEqual(2, names.Distinct().Count());
            Assert.AreEqual(names[0] + " 2", names[1]);
        }

        // ---- Turn order ----

        /// <summary>A and B (heroes) roll 20 and 19, K rolls 1: A and B are next in line together.</summary>
        private static (BattleGrid g, Combatant a, Combatant b, Combatant k, ScriptedDecisions party, CombatSession s, List<Combatant> turns) Pair()
        {
            var g = new BattleGrid(12, 12);
            var a = Hero(g, "example-fighter", "A", 1, 1);
            var b = Hero(g, "example-cleric", "B", 1, 3);
            var k = Kobold(g, "K", 10, 10);
            var party = new ScriptedDecisions();
            var s = Session(g, new Rolls(10, 20, 19, 1), party, new ScriptedDecisions(), a, b, k);
            var turns = new List<Combatant>();
            s.Happened += e => { if (e.Kind == CombatEventKind.TurnStarted) turns.Add(e.Actor); };
            s.Start();
            return (g, a, b, k, party, s, turns);
        }

        [Test]
        public void ConsecutiveHeroes_TheFirstIsReadyAndCanHandOver()
        {
            var (g, a, b, k, party, s, turns) = Pair();
            party.Commands.Enqueue(CombatCommand.SwitchTo(b)); // A hands over before doing anything
            s.RunTurn();
            Assert.IsTrue(s.Encounter.IsPaused(a));
            s.RunTurn(); // B's whole turn
            s.RunTurn(); // A picks its turn up
            s.RunTurn(); // K
            CollectionAssert.AreEqual(new[] { a, b, a, k }, turns);
            StringAssert.Contains("A goes on with its turn.", string.Join("\n", s.Log));
        }

        [Test]
        public void ConsecutiveHeroes_CanSplitTheirTurns()
        {
            var (g, a, b, k, party, s, turns) = Pair();
            // A moves and switches; B moves and switches; A ends (standard unused); B ends.
            party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(2, 1) }));
            party.Commands.Enqueue(CombatCommand.SwitchTo(b));
            party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(2, 3) }));
            party.Commands.Enqueue(CombatCommand.SwitchTo(a));
            s.RunTurn();
            Assert.AreEqual(new GridPos(2, 1), g.PositionOf(a));
            s.RunTurn();
            Assert.AreEqual(new GridPos(2, 3), g.PositionOf(b));
            Assert.IsTrue(s.Encounter.IsPaused(a) && s.Encounter.IsPaused(b));
            var refusals = party.Refusals.Count;
            // A's move action is spent: one more move takes its standard action, a third has nothing left.
            party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(3, 1) }));
            party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(4, 1) }));
            s.RunTurn();
            Assert.Greater(party.Refusals.Count, refusals, "A's first move stays spent after the pause");
            Assert.AreEqual(new GridPos(3, 1), g.PositionOf(a));
            Assert.IsFalse(s.Encounter.IsPaused(a), "A ended its turn");
            s.RunTurn(); // B finishes
            s.RunTurn(); // K
            CollectionAssert.AreEqual(new[] { a, b, a, b, k }, turns);
        }

        [Test]
        public void SplitTurns_StartAndEndOfTurnHappenOncePerHero()
        {
            var (g, a, b, k, party, s, turns) = Pair();
            a.AddEffect(new Effect("Burning", k.Id, DurationKind.SaveEnds, a.Id) { Ongoing = { new OngoingDamage(5, DamageTypes.Fire) } }, k.Id);
            int start = a.HitPoints.Current;
            party.Commands.Enqueue(CombatCommand.SwitchTo(b));
            s.RunTurn(); // A's turn starts: 5 fire, then pauses
            Assert.AreEqual(start - 5, a.HitPoints.Current);
            Assert.IsTrue(a.Effects.Any(e => e.Name == "Burning"), "no saving throw yet: A's turn hasn't ended");
            s.RunTurn(); // B
            s.RunTurn(); // A resumes and ends: its save (rolls 10) happens now, its start doesn't repeat
            Assert.AreEqual(start - 5, a.HitPoints.Current);
            Assert.IsFalse(a.Effects.Any(e => e.Name == "Burning"), "saved at the end of A's turn");
        }

        [Test]
        public void SplitTurns_OnlyToAlliesNextInLine()
        {
            var (g, a, b, k, party, s, turns) = Pair();
            party.Commands.Enqueue(CombatCommand.SwitchTo(k));
            s.RunTurn();
            StringAssert.Contains("only to an ally next in line", string.Join("\n", party.Refusals));
            Assert.IsFalse(s.Encounter.IsPaused(a));
            // After A's turn has ended, B can't switch back to it.
            party.Commands.Enqueue(CombatCommand.SwitchTo(a));
            s.RunTurn();
            Assert.AreEqual(2, party.Refusals.Count);
        }
        [Test]
        public void Delay_StepsOutAndBackInAfterAnotherTurn()
        {
            var g = new BattleGrid(12, 12);
            var a = Hero(g, "example-fighter", "A", 1, 1);
            var b = Hero(g, "example-cleric", "B", 1, 3);
            var k = Kobold(g, "K", 10, 10);
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Delay());
            var s = Session(g, new Rolls(10, 20, 19, 1), party, new ScriptedDecisions(), a, b, k);
            var turns = new List<Combatant>();
            s.Happened += e => { if (e.Kind == CombatEventKind.TurnStarted) turns.Add(e.Actor); };
            s.Start();
            s.RunTurn();
            Assert.IsTrue(s.Encounter.Initiative.IsDelaying(a));
            StringAssert.Contains("A delays.", string.Join("\n", s.Log));
            s.RunTurn(); // B, after which A steps back in
            s.RunTurn();
            CollectionAssert.AreEqual(new[] { a, b, a }, turns);
            StringAssert.Contains("A stops delaying and acts now.", string.Join("\n", s.Log));
            StringAssert.Contains("A acts after delaying.", string.Join("\n", s.Log));
        }

        [Test]
        public void Delay_OnlyBeforeAnyAction()
        {
            var g = new BattleGrid(12, 12);
            var a = Hero(g, "example-fighter", "A", 1, 1);
            var k = Kobold(g, "K", 10, 10);
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(2, 1) }));
            party.Commands.Enqueue(CombatCommand.Delay());
            var s = Session(g, new Rolls(10, 20, 1), party, new ScriptedDecisions(), a, k);
            s.Start();
            s.RunTurn();
            Assert.IsFalse(s.Encounter.Initiative.IsDelaying(a));
            StringAssert.Contains("delay only before taking any action", string.Join("\n", party.Refusals));
        }

        // ---- First aid ----

        private static (BattleGrid g, Combatant cleric, Combatant fighter, Combatant k) Dying()
        {
            var g = new BattleGrid(12, 12);
            var cleric = Hero(g, "example-cleric", "C", 1, 1);
            var fighter = Hero(g, "example-fighter", "F", 2, 1);
            var k = Kobold(g, "K", 10, 10);
            fighter.TakeDamage(new DamageInstance(fighter.HitPoints.Maximum + 1, DamageTypes.None));
            Assert.IsTrue(fighter.HitPoints.NeedsDeathSave);
            return (g, cleric, fighter, k);
        }

        [Test]
        public void FirstAid_StabilizesADyingAlly()
        {
            var (g, cleric, fighter, k) = Dying();
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.FirstAid(fighter, FirstAidTask.Stabilize));
            var s = Session(g, new Rolls(10, 20, 1, 1, 20), party, new ScriptedDecisions(), cleric, fighter, k);
            s.Start();
            s.RunTurn();
            Assert.IsTrue(fighter.HitPoints.IsStabilized);
            Assert.IsFalse(fighter.HitPoints.NeedsDeathSave);
            StringAssert.Contains("F is stabilized", string.Join("\n", s.Log));
        }

        [Test]
        public void FirstAid_SecondWindGetsADyingAllyUp_WithoutTheDefenseBonus()
        {
            var (g, cleric, fighter, k) = Dying();
            var lines = new List<string>();
            Assert.IsTrue(FirstAid.Apply(cleric, fighter, FirstAidTask.SecondWind, 10, new Rolls(10), lines));
            Assert.AreEqual(LifeState.Conscious, fighter.HitPoints.State);
            Assert.AreEqual(fighter.HitPoints.SurgeValue, fighter.HitPoints.Current, "healing from below 0 starts at 0");
            Assert.IsTrue(fighter.SecondWindUsed);
            Assert.IsFalse(fighter.Effects.Any(e => e.Name == Encounter.SecondWindEffectName));
            Assert.IsFalse(FirstAid.Tasks(fighter).Contains(FirstAidTask.SecondWind), "used up");
        }

        [Test]
        public void FirstAid_AFailedCheckDoesNothing()
        {
            var (g, cleric, fighter, k) = Dying();
            var lines = new List<string>();
            int needed = 15 - cleric.HealSkill.Value - 1;
            Assert.Greater(needed, 0, "the test needs a roll that misses DC 15");
            Assert.IsFalse(FirstAid.Apply(cleric, fighter, FirstAidTask.Stabilize, needed, new Rolls(10), lines));
            Assert.IsTrue(fighter.HitPoints.NeedsDeathSave);
            StringAssert.Contains("failure", lines[0]);
        }

        [Test]
        public void FirstAid_NeedsAnAdjacentAllyWhoNeedsIt()
        {
            var (g, cleric, fighter, k) = Dying();
            Assert.IsNull(FirstAid.Problem(g, cleric, fighter));
            Assert.IsNotNull(FirstAid.Problem(g, cleric, cleric), "not yourself");
            Assert.IsNotNull(FirstAid.Problem(g, cleric, k), "not an enemy");
            Assert.IsNull(k.HealSkill, "monsters don't give first aid");
            g.Remove(fighter);
            g.Place(fighter, new GridPos(5, 5));
            StringAssert.Contains("adjacent", FirstAid.Problem(g, cleric, fighter));
        }

        [Test]
        public void FirstAid_OffersEveryTaskThatWouldHelp()
        {
            var (g, cleric, fighter, k) = Dying();
            fighter.AddEffect(new Effect("Dazed", k.Id, DurationKind.SaveEnds, fighter.Id) { Conditions = { Condition.Dazed } }, k.Id);
            CollectionAssert.AreEquivalent(
                new[] { FirstAidTask.Stabilize, FirstAidTask.SecondWind, FirstAidTask.SaveNow, FirstAidTask.SaveBonus },
                FirstAid.Tasks(fighter));
            var party = new ScriptedDecisions { Option = o => o.ToList().FindIndex(x => x.StartsWith("+2")) };
            party.Commands.Enqueue(CombatCommand.FirstAid(fighter));
            var s = Session(g, new Rolls(10, 20, 1, 1, 20), party, new ScriptedDecisions(), cleric, fighter, k);
            s.Start();
            s.RunTurn();
            Assert.AreEqual(2, fighter.Effects.First(e => e.Name == "Dazed").NextSaveModifier);
        }

        [Test]
        public void TheComputerGivesFirstAidToADyingAlly()
        {
            var (g, cleric, fighter, k) = Dying();
            // The cleric's healing word would do it better; with both uses spent, it falls back on first aid.
            Assert.IsTrue(cleric.Powers.TryUse("cleric-healing-word"));
            cleric.Powers.NewRound(); // once per round
            Assert.IsTrue(cleric.Powers.TryUse("cleric-healing-word"));
            cleric.Powers.NewRound();
            var s = Session(g, new Rolls(10, 20, 1, 1, 20), new TacticalAI(), new ScriptedDecisions(), cleric, fighter, k);
            s.Start();
            s.RunTurn();
            Assert.AreEqual(LifeState.Conscious, fighter.HitPoints.State, "second wind first (DC 10)");
            StringAssert.Contains("C gives F first aid", string.Join("\n", s.Log));
        }

        [Test]
        public void TheComputerCleric_HealsADyingAllyWithHealingWord()
        {
            var (g, cleric, fighter, k) = Dying();
            var s = Session(g, new Rolls(10, 20, 1, 1, 20), new TacticalAI(), new ScriptedDecisions(), cleric, fighter, k);
            s.Start();
            s.RunTurn();
            Assert.AreEqual(LifeState.Conscious, fighter.HitPoints.State, string.Join("\n", s.Log));
            StringAssert.Contains("C uses Healing Word", string.Join("\n", s.Log));
        }
    }
}
