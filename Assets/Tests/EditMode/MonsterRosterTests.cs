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

        [TestCase("party-goblins", 1)]
        [TestCase("party-goblins", 2)]
        [TestCase("party-bandits", 3)]
        [TestCase("party-bandits", 4)]
        [TestCase("party-undead", 5)]
        [TestCase("party-undead", 6)]
        [TestCase("party-mixed-hard", 7)]
        [TestCase("party-mixed-hard", 8)]
        public void NewEncounters_ComputerVsComputer_Finish(string encounter, int seed)
        {
            var scenario = Scenario.Build(Lib, encounter);
            var s = CombatSession.FromScenario(scenario, new SeededRandomProvider(seed), new TacticalAI(), new TacticalAI());
            var result = s.RunToEnd(400);
            Assert.AreNotEqual(CombatResult.Ongoing, result, string.Join("\n", s.Log.Skip(Math.Max(0, s.Log.Count - 60))));
        }
    }
}
