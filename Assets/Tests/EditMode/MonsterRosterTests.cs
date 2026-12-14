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
    /// The level 1–3 Monster Vault monsters beyond the kobolds: goblin cutthroat and sniper (MV pp. 152–154), decrepit
    /// skeleton (MV p. 255), gray wolf (MV p. 304), guard and spitting drakes (MV pp. 82–83), common bandit (MV p. 170).
    /// Ref: 07_monsters_and_traps/10_heroic_part3of10.md, part4of10, part5of10, part8of10; 02 §7 "Damage", "Immunity".
    /// </summary>
    public class MonsterRosterTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Every d20 rolls <c>d20</c>; every other die rolls <c>value</c>.</summary>
        private sealed class Fixed : IRandomProvider
        {
            private readonly int _d20, _value;
            public Fixed(int d20, int value) { _d20 = d20; _value = value; }
            public int NextInclusive(int min, int max) => max == 20 ? _d20 : Math.Max(min, Math.Min(max, _value));
        }

        private static Combatant Monster(BattleGrid g, string id, string name, int x, int y)
        {
            var m = MonsterFactory.Create(Lib.Monster(id), name, Scenario.MonsterSide);
            g.Place(m, new GridPos(x, y));
            m.HasActed = true;
            return m;
        }

        private static Combatant Hero(BattleGrid g, string id, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static PowerDefinition Power(Combatant c, string id) => c.PowerDefinitions.Single(p => p.Id == id);

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, Combatant target, int d20 = 19, int dice = 3,
            TestChoices choices = null)
        {
            var o = PowerResolver.Resolve(g, user, Power(user, power), new[] { target }, new Fixed(d20, dice), choices ?? new TestChoices(), user.Id);
            Assert.IsTrue(o.Used, o.Reason);
            return o;
        }

        private static int Dealt(PowerOutcome o) => o.Targets.Sum(t => t.Damage.Sum(d => d.Final));

        [TestCase("goblin-cutthroat")]
        [TestCase("goblin-sniper")]
        [TestCase("decrepit-skeleton")]
        [TestCase("gray-wolf")]
        [TestCase("guard-drake")]
        [TestCase("spitting-drake")]
        [TestCase("common-bandit")]
        [TestCase("human-goon")]
        [TestCase("town-guard")]
        [TestCase("hobgoblin-battle-guard")]
        [TestCase("hobgoblin-spear-soldier")]
        public void NewMonsters_Load(string id)
        {
            var m = Lib.Monster(id);
            Assert.IsNotNull(m);
            Assert.AreEqual("MM3/MV", m.MathEra);
            StringAssert.Contains("(MV p.", m.Source.Heading);
        }

        [Test]
        public void Cutthroat_DealsMoreWithCombatAdvantage_AndCanShift()
        {
            // Alone: 1d6 + 5 = 8 (every die rolls 3).
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var gob = Monster(g, "goblin-cutthroat", "G", 2, 3);
            int before = hero.HitPoints.Current;
            Use(g, gob, "short-sword", hero);
            Assert.AreEqual(8, before - hero.HitPoints.Current);

            // Flanking with an ally: 2d6 + 5 = 11, then it shifts 1 square.
            var g2 = new BattleGrid(8, 8);
            var hero2 = Hero(g2, "H", 3, 3);
            var gob2 = Monster(g2, "goblin-cutthroat", "G", 2, 3);
            Monster(g2, "goblin-cutthroat", "G2", 4, 3);
            before = hero2.HitPoints.Current;
            var choices = new TestChoices { Shift = (m, d) => new[] { new GridPos(2, 2) } };
            Use(g2, gob2, "short-sword", hero2, choices: choices);
            Assert.AreEqual(11, before - hero2.HitPoints.Current);
            Assert.AreEqual(new GridPos(2, 2), g2.PositionOf(gob2));
        }

        [Test]
        public void GoblinTactics_IsOfferedWhenMissedInMelee_NotWhenHit()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var gob = Monster(g, "goblin-cutthroat", "G", 2, 3);
            var miss = PowerResolver.Resolve(g, hero, Lib.Power("melee-basic-attack"), new[] { gob }, new Fixed(2, 3), new TestChoices(), hero.Id);
            Assert.IsTrue(miss.Triggers.Any(t => t.Owner == gob && t.Power.Id == "goblin-tactics"), miss.ToString());
            var hit = PowerResolver.Resolve(g, hero, Lib.Power("melee-basic-attack"), new[] { gob }, new Fixed(19, 1), new TestChoices(), hero.Id);
            Assert.IsFalse(hit.Triggers.Any(t => t.Power.Id == "goblin-tactics"));
        }

        [Test]
        public void GrayWolf_KnocksProneWithCombatAdvantage_AndBitesProneTargetsHarder()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var wolf = Monster(g, "gray-wolf", "W", 2, 3);
            Monster(g, "gray-wolf", "W2", 4, 3);
            int before = hero.HitPoints.Current;
            Use(g, wolf, "bite", hero);
            Assert.AreEqual(8, before - hero.HitPoints.Current, "1d6 + 5: not prone when bitten");
            Assert.IsTrue(hero.Conditions.Has(Condition.Prone));
            before = hero.HitPoints.Current;
            Use(g, wolf, "bite", hero);
            Assert.AreEqual(11, before - hero.HitPoints.Current, "2d6 + 5 against a prone target");
        }

        [Test]
        public void GrayWolf_WithoutCombatAdvantage_DoesNotKnockProne()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var wolf = Monster(g, "gray-wolf", "W", 2, 3);
            Use(g, wolf, "bite", hero);
            Assert.IsFalse(hero.Conditions.Has(Condition.Prone));
        }

        [Test]
        public void GuardDrake_BitesHarderNearAnAlly()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var drake = Monster(g, "guard-drake", "D", 2, 3);
            int before = hero.HitPoints.Current;
            Use(g, drake, "bite", hero);
            Assert.AreEqual(6, before - hero.HitPoints.Current, "1d10 + 3 alone");
            Monster(g, "goblin-sniper", "S", 2, 5); // 2 squares away
            before = hero.HitPoints.Current;
            Use(g, drake, "bite", hero);
            Assert.AreEqual(12, before - hero.HitPoints.Current, "1d10 + 9 within 2 squares of an ally");
        }

        [Test]
        public void ResistAndVulnerable_ComeFromTheStatBlock()
        {
            var drake = MonsterFactory.Create(Lib.Monster("spitting-drake"), "D");
            var r = drake.TakeDamage(new DamageInstance(12, DamageTypes.Acid));
            Assert.AreEqual(2, r.Final, "resist 10 acid");
            var skel = MonsterFactory.Create(Lib.Monster("decrepit-skeleton"), "S");
            Assert.AreEqual(10, skel.Traits.ResistanceAgainst(DamageTypes.Necrotic));
            Assert.IsTrue(skel.Traits.IsImmuneTo(DamageTypes.Poison));
            var v = skel.TakeDamage(new DamageInstance(1, DamageTypes.Radiant));
            Assert.AreEqual(6, v.Final, "vulnerable 5 radiant");
        }

        [Test]
        public void Bandit_DazingStrike_RechargesOnlyWhenItMisses()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var bandit = Monster(g, "common-bandit", "B", 2, 3);
            Assert.IsTrue(bandit.Powers.TryUse("dazing-strike"));
            Use(g, bandit, "dazing-strike", hero, d20: 2);
            Assert.IsTrue(bandit.Powers.IsAvailable("dazing-strike"), "a miss recharges it");
            Assert.IsTrue(bandit.Powers.TryUse("dazing-strike"));
            Use(g, bandit, "dazing-strike", hero, d20: 19);
            Assert.IsFalse(bandit.Powers.IsAvailable("dazing-strike"), "a hit spends it");
            Assert.IsTrue(hero.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void Bandit_AddsItsCombatAdvantageDamage()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var bandit = Monster(g, "common-bandit", "B", 2, 3);
            Monster(g, "common-bandit", "B2", 4, 3);
            int before = hero.HitPoints.Current;
            Use(g, bandit, "mace", hero);
            Assert.AreEqual(11, before - hero.HitPoints.Current, "1d8 + 5 + 1d6");
        }

        /// <summary>The given values first, then <c>rest</c> for every roll (clamped to the die).</summary>
        private sealed class Rolls : IRandomProvider
        {
            private readonly Queue<int> _first;
            private readonly int _rest;
            public Rolls(int rest, params int[] first) { _rest = rest; _first = new Queue<int>(first); }
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _first.Count > 0 ? _first.Dequeue() : _rest));
        }

        private static (CombatSession s, ScriptedDecisions party, ScriptedDecisions monsters) Session(BattleGrid g, IRandomProvider random,
            params Combatant[] combatants)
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

        [Test]
        public void MobRule_TwoOtherGoonsWithin5_GiveAPlus2PowerBonusToDefenses()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "H", 3, 3);
            var goon = Monster(g, "human-goon", "G", 2, 3);
            Monster(g, "human-goon", "G2", 2, 7);
            var power = Lib.Power("melee-basic-attack");
            var o = PowerResolver.Resolve(g, hero, power, new[] { goon }, new Fixed(10, 1), new TestChoices(), hero.Id);
            Assert.AreEqual(15, o.Targets[0].Defense, "one other goon: no bonus");
            var far = Monster(g, "human-goon", "G3", 9, 3); // 7 squares away
            o = PowerResolver.Resolve(g, hero, power, new[] { goon }, new Fixed(10, 1), new TestChoices(), hero.Id);
            Assert.AreEqual(15, o.Targets[0].Defense, "the third goon is too far");
            g.Place(far, new GridPos(7, 3));
            o = PowerResolver.Resolve(g, hero, power, new[] { goon }, new Fixed(10, 1), new TestChoices(), hero.Id);
            Assert.AreEqual(17, o.Targets[0].Defense, "two others within 5 squares");
        }

        [Test]
        public void ShareShield_TurnsAHitOnAnAdjacentAllyIntoAMiss()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "H", 3, 3);
            var goon = Monster(g, "human-goon", "G", 4, 3);
            var guard = Monster(g, "hobgoblin-battle-guard", "B", 5, 3);
            Assert.IsTrue(guard.ImmediateActionAvailable); // a new creature has its immediate action (the setter is internal to Core)
            var power = Lib.Power("melee-basic-attack");
            // The fighter's melee basic attack bonus against the goon's AC 15: find a d20 that hits by 1 or 2.
            var probe = PowerResolver.Resolve(g, hero, power, new[] { goon }, new Fixed(1, 1), new TestChoices(), hero.Id);
            int d20 = 15 - probe.Targets[0].AttackBonus; // total = 15: a bare hit
            var monsters = new ScriptedDecisions();
            var o = PowerResolver.Resolve(g, hero, power, new[] { goon }, new Fixed(d20, 1), new TestChoices(), hero.Id,
                new ResolveOptions { ChoicesFor = c => c.Side == Scenario.MonsterSide ? monsters : null });
            Assert.IsFalse(o.Targets[0].Hit, o.ToString());
            Assert.IsFalse(guard.ImmediateActionAvailable);
            StringAssert.Contains("Share Shield", o.ToString());
        }

        [Test]
        public void ThreateningReach_SpearSoldierThreatensTwoSquares()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "H", 3, 3);
            var spear = Monster(g, "hobgoblin-spear-soldier", "S", 5, 3);
            var guard = Monster(g, "town-guard", "T", 3, 5);
            var spaceHero = g.SpaceOf(hero);
            Assert.IsTrue(Movement.Threatens(g, spear, spaceHero), "reach 2 with threatening reach");
            Assert.IsFalse(Movement.Threatens(g, guard, spaceHero), "the town guard's halberd reaches 2 but it has no threatening reach");
        }

        [Test]
        public void TacticalWithdrawal_IsOfferedWhenAnEnemyMovesNextToTheHobgoblin()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "H", 3, 3);
            var spear = Monster(g, "hobgoblin-spear-soldier", "S", 6, 3);
            var offers = PowerResolver.MovementTriggers(g, hero, new GridPos(3, 3), new[] { new GridPos(4, 3), new GridPos(5, 3) }, shifted: false).ToList();
            Assert.IsTrue(offers.Any(o => o.Owner == spear && o.Power.Id == "tactical-withdrawal"));
        }

        [Test]
        public void IntercedingStrike_HitsAMarkedEnemyThatAttacksSomeoneElse()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "H", 3, 3);
            var guard = Monster(g, "town-guard", "T", 5, 3);
            var goon = Monster(g, "human-goon", "G", 3, 4);
            Use(g, guard, "halberd", hero);
            Assert.AreEqual("T", hero.MarkedBy);
            guard.HasActed = false;
            goon.HasActed = false;
            // Initiative: the hero 20, then everyone else 1; every later roll 15.
            var (s, party, monsters) = Session(g, new Rolls(15, 20, 1, 1), hero, guard, goon);
            s.Start();
            Assert.AreEqual(hero, s.Encounter.Initiative.Order[0]);
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", goon));
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            StringAssert.Contains("Interceding Strike", log);
            Assert.Less(log.IndexOf("T interrupts", StringComparison.Ordinal), log.IndexOf("H attacks G", StringComparison.Ordinal), log);
        }

        [Test]
        public void PhalanxMovement_AlliesFollowToStayAdjacent()
        {
            var g = new BattleGrid(12, 12);
            Hero(g, "H", 10, 10);
            var guard = Monster(g, "hobgoblin-battle-guard", "B", 4, 4);
            var ally = Monster(g, "hobgoblin-battle-guard", "B2", 3, 4);
            var choices = new TestChoices { Shift = (m, d) => m == guard ? new[] { new GridPos(5, 4) } : Array.Empty<GridPos>() };
            var o = PowerResolver.Resolve(g, guard, Power(guard, "phalanx-movement"), null, new Fixed(10, 1), choices, guard.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(new GridPos(5, 4), g.PositionOf(guard));
            Assert.IsTrue(GridGeometry.Adjacent(g.SpaceOf(guard), g.SpaceOf(ally)), o.ToString());
        }

        [TestCase("party-goblins", 1)]
        [TestCase("party-goblins", 2)]
        [TestCase("party-bandits", 3)]
        [TestCase("party-bandits", 4)]
        [TestCase("party-undead", 5)]
        [TestCase("party-undead", 6)]
        [TestCase("party-mixed-hard", 7)]
        [TestCase("party-mixed-hard", 8)]
        [TestCase("party-town-watch", 9)]
        [TestCase("party-town-watch", 10)]
        [TestCase("party-hobgoblins", 11)]
        [TestCase("party-hobgoblins", 12)]
        public void NewEncounters_ComputerVsComputer_Finish(string encounter, int seed)
        {
            var scenario = Scenario.Build(Lib, encounter);
            var s = CombatSession.FromScenario(scenario, new SeededRandomProvider(seed), new TacticalAI(), new TacticalAI());
            var result = s.RunToEnd(400);
            Assert.AreNotEqual(CombatResult.Ongoing, result, string.Join("\n", s.Log.Skip(Math.Max(0, s.Log.Count - 60))));
        }
    }
}
