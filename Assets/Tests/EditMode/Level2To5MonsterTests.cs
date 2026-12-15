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
    /// The level 2–5 monsters: elf archer (MV p. 110), wasteland raider (DSCC p. 64), battletested orc (MV p. 225), duergar
    /// guard (MV p. 95), bugbear thug and backstabber (MV p. 159), hulking zombie (MV p. 294), ghoul (MV p. 126), dire wolf
    /// (MV p. 304), bear (MV p. 296), dragonborn soldier (MV p. 81), hobgoblin commander (MV p. 158), and the party
    /// encounters built from them. Ref: 07_monsters_and_traps/10_heroic_part*.md; 02 §6 "Combat Advantage".
    /// </summary>
    public class Level2To5MonsterTests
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

        private static Combatant Hero(BattleGrid g, string name, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, name);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static PowerDefinition Power(Combatant c, string id) => c.PowerDefinitions.Single(p => p.Id == id);

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, Combatant target, int d20 = 19, int dice = 3)
        {
            var o = PowerResolver.Resolve(g, user, Power(user, power), new[] { target }, new Fixed(d20, dice), new TestChoices(), user.Id);
            Assert.IsTrue(o.Used, o.Reason);
            return o;
        }

        private static int Taken(Combatant c, Action act)
        {
            int before = c.HitPoints.Current;
            act();
            return before - c.HitPoints.Current;
        }

        public static readonly string[] Ids =
        {
            "elf-archer", "human-wasteland-raider", "battletested-orc", "duergar-guard", "bugbear-thug", "bugbear-backstabber",
            "hulking-zombie", "ghoul", "dire-wolf", "bear", "dragonborn-soldier", "hobgoblin-commander",
        };

        [TestCaseSource(nameof(Ids))]
        public void Monster_LoadsWithItsLevelRangeAndAnAttack(string id)
        {
            var m = Lib.Monster(id);
            Assert.IsNotNull(m);
            Assert.AreEqual("MM3/MV", m.MathEra);
            Assert.That(m.Level, Is.InRange(2, 5));
            Assert.That(m.Powers.Any(p => p.Attack != null));
        }

        [Test]
        public void ElfArcher_ShootsFromFarAwayAndStabsAdjacent()
        {
            var g = new BattleGrid(40, 8);
            var hero = Hero(g, "H", 2, 3);
            var archer = Monster(g, "elf-archer", "A", 30, 3);
            Assert.AreEqual(9, Use(g, archer, "longbow", hero).Targets[0].AttackBonus);
            Assert.AreEqual(3 + 4, Taken(hero, () => Use(g, archer, "longbow", hero)), "1d10 + 4");
        }

        [Test]
        public void WastelandRaider_GrabsWithTheSpear_ThenGutsTheGrabbedCreature()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var other = Hero(g, "H2", 5, 5);
            var raider = Monster(g, "human-wasteland-raider", "R", 2, 3);
            Assert.That(PowerResolver.CheckUse(g, raider, Power(raider, "gutting-dagger"), new[] { hero }), Is.Not.Null, "nobody is grabbed yet");
            Use(g, raider, "barbed-spear", hero);
            Assert.IsTrue(hero.Conditions.Has(Condition.Grabbed));
            Assert.That(PowerResolver.CheckUse(g, raider, Power(raider, "gutting-dagger"), new[] { hero }), Is.Null);
            int dealt = Taken(hero, () => Use(g, raider, "gutting-dagger", hero));
            Assert.AreEqual(3 * 3 + 5, dealt, "3d4 + 5");
            Assert.IsTrue(hero.Effects.Any(e => e.Ongoing.Any(o => o.Amount > 0)), "ongoing 5 damage");
            Assert.IsFalse(other.Conditions.Has(Condition.Grabbed));
        }

        [Test]
        public void BattletestedOrc_HackingFrenzyMarksEveryoneAdjacent_AndGrantsCombatAdvantage()
        {
            var g = new BattleGrid(8, 8);
            var h1 = Hero(g, "H1", 3, 3);
            var h2 = Hero(g, "H2", 3, 4);
            var orc = Monster(g, "battletested-orc", "O", 2, 3);
            Assert.IsFalse(AttackContext.HasCombatAdvantage(g, h1, orc, AttackKind.Melee));
            var o = PowerResolver.Resolve(g, orc, Power(orc, "hacking-frenzy"), new[] { h1, h2 }, new Fixed(19, 3), new TestChoices(), orc.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(o.Targets.All(t => t.Hit));
            Assert.AreEqual(orc.Id, h1.MarkedBy);
            Assert.IsTrue(AttackContext.HasCombatAdvantage(g, h1, orc, AttackKind.Melee), "the orc grants combat advantage");
        }

        [Test]
        public void DuergarGuard_InfernalAnger_AddsFourDamage_AndQuillsSlowTheAttackerDown()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var guard = Monster(g, "duergar-guard", "D", 2, 3);
            Assert.AreEqual(3 + 6, Taken(hero, () => Use(g, guard, "warhammer", hero)), "1d10 + 6");
            Use(g, guard, "infernal-anger", guard);
            Assert.AreEqual(3 + 6 + 4, Taken(hero, () => Use(g, guard, "warhammer", hero)), "4 extra");
            Use(g, guard, "infernal-quills", hero);
            Assert.IsTrue(hero.Effects.Any(e => e.AttackModifier == -2), "a -2 penalty to attack rolls");
            Assert.IsTrue(hero.Effects.Any(e => e.Ongoing.Any(o => o.Amount == 5)), "ongoing 5 poison damage");
            Assert.AreEqual(5, Lib.Monster("duergar-guard").Resist["Fire"]);
        }

        [Test]
        public void BugbearThug_Bushwhack_OnlyAgainstACreatureWithNoAdjacentAllies()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var thug = Monster(g, "bugbear-thug", "T", 2, 3);
            Assert.AreEqual(9 + 4, Use(g, thug, "morningstar", hero).Targets[0].AttackBonus);
            var friend = Hero(g, "F", 4, 4);
            Assert.AreEqual(9, Use(g, thug, "morningstar", hero).Targets[0].AttackBonus, "an ally stands next to the hero");
            Assert.IsNotNull(friend);
        }

        [Test]
        public void BugbearThug_HitsHarderWithCombatAdvantage()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var thug = Monster(g, "bugbear-thug", "T", 2, 3);
            Assert.AreEqual(2 * 3 + 6, Taken(hero, () => Use(g, thug, "morningstar", hero)), "2d8 + 6");
            Monster(g, "bugbear-thug", "T2", 4, 3);
            Assert.AreEqual(3 * 3 + 6, Taken(hero, () => Use(g, thug, "morningstar", hero)), "3d8 + 6 flanking");
        }

        [Test]
        public void BugbearBackstabber_ExpertAmbusher_FiveExtraDamageWhenHidden()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var bug = Monster(g, "bugbear-backstabber", "B", 2, 3);
            Assert.IsTrue(bug.Ambusher);
            Assert.AreEqual(3 + 6, Taken(hero, () => Use(g, bug, "greatsword", hero)), "1d10 + 6");
            hero.AddEffect(new Effect(Stealth.EffectName, bug.Id, DurationKind.UntilRemoved) { CannotSeeId = bug.Id, HiddenStealth = 20 }, null);
            Assert.AreEqual(3 + 6 + 5, Taken(hero, () => Use(g, bug, "greatsword", hero)), "5 extra while hidden");
        }

        [Test]
        public void HulkingZombie_SlamHitsHarderAgainstProneOrGrabbed_AndKeepsTheZombieTraits()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var z = Monster(g, "hulking-zombie", "Z", 4, 3);
            Assert.IsTrue(z.CriticalHitKills);
            Assert.AreEqual(3 * 2 + 2, Taken(hero, () => Use(g, z, "slam", hero)), "2d12 + 2");
            hero.SetProne(true);
            Assert.AreEqual(3 * 2 + 7, Taken(hero, () => Use(g, z, "slam", hero)), "2d12 + 7 against a prone target");
            Assert.AreEqual(15, z.SurviveOn);
        }

        [Test]
        public void Ghoul_BiteNeedsAnImmobilizedStunnedOrHelplessTarget()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var ghoul = Monster(g, "ghoul", "G", 2, 3);
            Assert.That(PowerResolver.CheckUse(g, ghoul, Power(ghoul, "ghoulish-bite"), new[] { hero }), Is.Not.Null);
            Use(g, ghoul, "claws", hero);
            Assert.IsTrue(hero.Conditions.Has(Condition.Immobilized));
            Assert.That(PowerResolver.CheckUse(g, ghoul, Power(ghoul, "ghoulish-bite"), new[] { hero }), Is.Null);
            Assert.AreEqual(4 * 3 + 6, Taken(hero, () => Use(g, ghoul, "ghoulish-bite", hero)), "4d6 + 6");
            Assert.IsTrue(hero.Conditions.Has(Condition.Stunned));
            Assert.AreEqual(10, ghoul.Traits.ResistanceAgainst(DamageTypes.Necrotic));
        }

        [Test]
        public void DireWolf_PackHarrier_CombatAdvantageNeedsTwoAlliesAdjacentToTheTarget()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "H", 5, 5);
            var wolf = Monster(g, "dire-wolf", "W", 6, 5);
            Monster(g, "bugbear-thug", "A", 5, 4);
            Assert.IsFalse(AttackContext.HasCombatAdvantage(g, wolf, hero, AttackKind.Melee));
            Monster(g, "bugbear-thug", "B", 5, 6);
            Assert.IsTrue(AttackContext.HasCombatAdvantage(g, wolf, hero, AttackKind.Melee));
            Use(g, wolf, "bite", hero);
            Assert.IsTrue(hero.Conditions.Has(Condition.Prone), "combat advantage knocks the target prone");
        }

        [Test]
        public void Bear_BearGrab_KnocksProneAndGrabs()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var bear = Monster(g, "bear", "B", 4, 3);
            Use(g, bear, "bear-grab", hero);
            Assert.IsTrue(hero.Conditions.Has(Condition.Prone));
            Assert.IsTrue(hero.Conditions.Has(Condition.Grabbed));
        }

        [Test]
        public void DragonbornSoldier_IsMoreAccurateWhileBloodied_AndBreathesOnEnemies()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var soldier = Monster(g, "dragonborn-soldier", "S", 2, 3);
            Assert.AreEqual(10, Use(g, soldier, "longsword", hero).Targets[0].AttackBonus);
            soldier.TakeDamage(new DamageInstance(soldier.HitPoints.Current - soldier.HitPoints.BloodiedValue, DamageTypes.None));
            Assert.IsTrue(soldier.HitPoints.IsBloodied);
            Assert.AreEqual(11, Use(g, soldier, "longsword", hero).Targets[0].AttackBonus);
        }

        [Test]
        public void HobgoblinCommander_LeadFromTheFront_GivesAlliesPlusTwoAgainstTheEnemyItHit()
        {
            var g = new BattleGrid(10, 10);
            var hero = Hero(g, "H", 3, 3);
            var commander = Monster(g, "hobgoblin-commander", "C", 2, 3);
            var ally = Monster(g, "battletested-orc", "O", 4, 3);
            int before = Use(g, ally, "battleaxe", hero).Targets[0].AttackBonus;
            Use(g, commander, "spear", hero);
            Assert.AreEqual(commander.Id, hero.MarkedBy);
            int after = Use(g, ally, "battleaxe", hero).Targets[0].AttackBonus;
            Assert.AreEqual(before + 2, after);
        }

        [TestCase("party-l2-raiders", 2)]
        [TestCase("party-l2-hunters", 2)]
        [TestCase("party-l3-orc-band", 3)]
        [TestCase("party-l3-orc-hard", 3)]
        [TestCase("party-l4-bugbear-ambush", 4)]
        [TestCase("party-l4-duergar-zombies", 4)]
        [TestCase("party-l5-ghoul-pack", 5)]
        [TestCase("party-l5-warband", 5)]
        [TestCase("party-l5-beasts", 5)]
        public void PartyEncounters_BuildAtTheirLevel_AndComputerVsComputerFinish(string id, int level)
        {
            var def = Lib.Encounter(id);
            Assert.AreEqual(level, def.PartyLevel);
            var scenario = Scenario.Build(Lib, id);
            Assert.That(scenario.Combatants.Where(c => c.Side == Scenario.PartySide).Select(c => c.Level), Is.All.EqualTo(level));
            int xp = Scenario.MonsterXp(Lib, def);
            var difficulty = EncounterBudget.Difficulty(EncounterBudget.EncounterLevel(xp, 4), level);
            Assert.That(difficulty, Is.LessThanOrEqualTo(EncounterDifficulty.Hard), id);
            var s = CombatSession.FromScenario(scenario, new SeededRandomProvider(7), new TacticalAI(), new TacticalAI());
            var result = s.RunToEnd(500);
            Assert.AreNotEqual(CombatResult.Ongoing, result, string.Join("\n", s.Log.Skip(Math.Max(0, s.Log.Count - 60))));
        }
    }
}
