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
    /// Monster traits that the level 2-5 roster first left out: the battletested orc's charge (MV p. 225), the hulking zombie's
    /// rush (MV p. 294), the bear's devour and bear grab (MV p. 296), and the hobgoblin commander's tactical deployment and
    /// resilience (MV p. 158). Ref: 07_monsters_and_traps/10_heroic_part*.md; 02 §9 "Charge".
    /// </summary>
    public class LeftOutMonsterTraitTests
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
            return m;
        }

        private static Combatant Hero(BattleGrid g, string name, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero("example-fighter"), Lib, Scenario.PartySide, name);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        /// <summary>A session in which the heroes do nothing and the monsters play by the computer's tactics.</summary>
        private static CombatSession Session(BattleGrid g, IRandomProvider random, params Combatant[] all) =>
            new CombatSession(g, all, random, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = new ScriptedDecisions(),
                [Scenario.MonsterSide] = new TacticalAI(),
            });

        /// <summary>Plays turns until <paramref name="who"/> has had one, and stops there.</summary>
        private static void PlayTurnOf(CombatSession s, Combatant who)
        {
            bool had = false;
            s.Happened += e => { if (e.Kind == CombatEventKind.TurnStarted && e.Actor == who) had = true; };
            s.Start();
            for (int i = 0; i < 12 && !had; i++) s.RunTurn();
            Assert.IsTrue(had, "the creature never got a turn");
        }

        // ---------------------------------------------------------------- Orc

        [Test]
        public void Orc_ChargeAllowsEightSquares_AndTheChargeAttackDealsFiveMore()
        {
            var g = new BattleGrid(14, 10);
            var orc = Monster(g, "battletested-orc", "Orc", 2, 5);
            var hero = Hero(g, "F", 3, 5);
            Assert.AreEqual(6, Movement.Allowance(orc, MoveMode.Walk));
            Assert.AreEqual(8, Movement.Allowance(orc, MoveMode.Charge), "Speed 6 (8 when charging)");
            var axe = orc.PowerDefinitions.Single(p => p.Id == "battleaxe");
            int Damage(bool charge)
            {
                int before = hero.HitPoints.Current;
                var o = PowerResolver.Resolve(g, orc, axe, new[] { hero }, new Fixed(19, 4), new TestChoices(), orc.Id, new ResolveOptions { Charge = charge });
                Assert.IsTrue(o.Used, o.Reason);
                return before - hero.HitPoints.Current;
            }
            Assert.AreEqual(4 + 5, Damage(false), "1d10 + 5");
            Assert.AreEqual(4 + 10, Damage(true), "1d10 + 10 with a charge attack");
        }

        [Test]
        public void Orc_TheComputerChargesAnEnemyEightSquaresAway()
        {
            var g = new BattleGrid(16, 10);
            var orc = Monster(g, "battletested-orc", "Orc", 1, 5);
            var hero = Hero(g, "F", 9, 5);
            var s = Session(g, new Fixed(19, 4), orc, hero);
            PlayTurnOf(s, orc);
            Assert.IsTrue(GridGeometry.Adjacent(g.SpaceOf(orc), g.SpaceOf(hero)), "the charge ended next to the hero");
            Assert.IsTrue(s.Log.Any(l => l.Contains("attacks F") && l.Contains("hit")), string.Join("\n", s.Log));
            Assert.AreEqual(14, hero.HitPoints.Maximum - hero.HitPoints.Current, "1d10 (4) + 10 with a charge attack");
        }

        // ---------------------------------------------------------------- Zombie

        [Test]
        public void Zombie_RushChargesPushesOneSquareAndKnocksTheTargetProne()
        {
            var g = new BattleGrid(16, 10);
            var z = Monster(g, "hulking-zombie", "Zombie", 1, 5);
            var hero = Hero(g, "F", 6, 5);
            var rush = z.PowerDefinitions.Single(p => p.Id == "zombie-rush");
            Assert.IsTrue(rush.Maneuver.Charge);
            Assert.AreEqual(DefenseKind.Fortitude, rush.Attack.Defense);
            var s = Session(g, new Fixed(19, 3), z, hero);
            PlayTurnOf(s, z);
            Assert.IsTrue(s.Log.Any(l => l.Contains("uses Zombie Rush")), string.Join("\n", s.Log));
            Assert.IsTrue(hero.Conditions.Has(Condition.Prone));
            Assert.AreEqual(2 * 3 + 2, hero.HitPoints.Maximum - hero.HitPoints.Current, "2d12 + 2");
            Assert.GreaterOrEqual(GridGeometry.PlainDistance(g.SpaceOf(z), g.SpaceOf(hero)), 2, "pushed 1 square after the zombie stopped next to it");
        }

        // ---------------------------------------------------------------- Bear

        [Test]
        public void Bear_DevoursEachCreatureItHasGrabbed_AtTheStartOfItsTurn()
        {
            var g = new BattleGrid(12, 10);
            var bear = Monster(g, "bear", "Bear", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            Grabs.Grab(bear, hero, 15, bear.Id);
            var s = Session(g, new Fixed(2, 3), bear, hero);
            int before = hero.HitPoints.Current;
            PlayTurnOf(s, bear);
            Assert.IsTrue(s.Log.Any(l => l.Contains("devour")), string.Join("\n", s.Log));
            Assert.GreaterOrEqual(before - hero.HitPoints.Current, 3 + 5, "1d8 + 5 from the devour alone");
        }

        [Test]
        public void Bear_BearGrabRechargesTheFirstTimeTheBearIsBloodied()
        {
            var g = new BattleGrid(12, 10);
            var bear = Monster(g, "bear", "Bear", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            Assert.IsTrue(bear.Powers.TryUse("bear-grab"));
            Assert.IsFalse(bear.Powers.IsAvailable("bear-grab"));
            bear.HitPoints.TakeDamage(bear.HitPoints.Maximum - bear.HitPoints.Maximum / 2 + 1);
            Assert.IsTrue(bear.HitPoints.IsBloodied);
            var s = Session(g, new Fixed(2, 3), bear, hero);
            PlayTurnOf(s, bear);
            Assert.IsTrue(s.Log.Any(l => l.Contains("bear-grab recharges")), string.Join("\n", s.Log));
            Assert.IsTrue(bear.BloodiedRechargeDone);
        }

        // ---------------------------------------------------------------- Hobgoblin commander

        [Test]
        public void Commander_TacticalDeploymentShiftsAnAllyOutOfMeleeNextToAnEnemy()
        {
            var g = new BattleGrid(16, 10);
            var cmd = Monster(g, "hobgoblin-commander", "Commander", 5, 5);
            var thug = Monster(g, "bugbear-thug", "Thug", 6, 8);
            var hero = Hero(g, "F", 9, 8);
            thug.InitiativeModifier = -20; // the commander acts first
            var s = Session(g, new Fixed(19, 3), cmd, thug, hero);
            PlayTurnOf(s, cmd);
            Assert.IsTrue(s.Log.Any(l => l.Contains("uses Tactical Deployment")), string.Join("\n", s.Log));
            Assert.IsTrue(GridGeometry.Adjacent(g.SpaceOf(thug), g.SpaceOf(hero)), "the thug was shifted next to the hero");
        }

        [Test]
        public void Commander_ResilienceGivesOneSaveAgainstANewSaveEndsEffect()
        {
            var g = new BattleGrid(14, 10);
            var cmd = Monster(g, "hobgoblin-commander", "Commander", 9, 5);
            var wiz = HeroFactory.Create(Lib.Hero("example-wizard"), Lib, Scenario.PartySide, "W");
            g.Place(wiz, new GridPos(5, 5));
            Assert.IsTrue(cmd.ReactiveSave);
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.PowerInArea("wizard-sleep", new GridRect(7, 3, 5, 5), cmd));
            var s = new CombatSession(g, new[] { cmd, wiz }, new Fixed(19, 3), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            for (int i = 0; i < 4 && !cmd.ReactiveSaveUsed; i++) s.RunTurn();
            Assert.IsTrue(cmd.ReactiveSaveUsed, string.Join("\n", party.Refusals) + string.Join("\n", s.Log));
            Assert.IsTrue(s.Log.Any(l => l.Contains("uses hobgoblin resilience")), string.Join("\n", s.Log));
            Assert.IsFalse(cmd.Effects.Any(e => e.Duration == DurationKind.SaveEnds), "d20 19 saves: the effect is gone");
        }

        // ---------------------------------------------------------------- Ghoul

        [Test]
        public void Ghoul_RadiantDamageLetsAnImmobilizedCreatureSave()
        {
            var g = new BattleGrid(12, 10);
            var ghoul = Monster(g, "ghoul", "Ghoul", 8, 5);
            var cleric = HeroFactory.Create(Lib.Hero("example-cleric"), Lib, Scenario.PartySide, "C");
            g.Place(cleric, new GridPos(5, 5));
            Assert.IsTrue(ghoul.WeakenedParalysis);
            var fighter = Hero(g, "F", 9, 5);
            fighter.AddEffect(new Effect("Claws", ghoul.Id, DurationKind.SaveEnds).With(Condition.Immobilized), ghoul.Id);
            Assert.IsTrue(fighter.Conditions.Has(Condition.Immobilized));
            fighter.InitiativeModifier = -20; // the cleric acts first
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("cleric-lance-of-faith", ghoul));
            var s = new CombatSession(g, new[] { cleric, ghoul, fighter }, new Fixed(19, 3), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            for (int i = 0; i < 3 && !s.Log.Any(l => l.Contains("weakened paralysis")); i++) s.RunTurn();
            Assert.IsTrue(s.Log.Any(l => l.Contains("weakened paralysis")), string.Join("\n", party.Refusals) + string.Join("\n", s.Log));
            Assert.IsFalse(fighter.Conditions.Has(Condition.Immobilized), "the saving throw (d20 19) succeeded");
        }

        // ---------------------------------------------------------------- Elf archer

        [Test]
        public void ElfArcher_ElvenAccuracyRerollsAMissedAttackRollOncePerEncounter()
        {
            var g = new BattleGrid(14, 10);
            var elf = Monster(g, "elf-archer", "Elf", 2, 5);
            var hero = Hero(g, "F", 9, 5);
            var bow = elf.PowerDefinitions.Single(p => p.Id == "longbow");
            // d20 5 + 9 = 14 misses AC 18; the reroll 18 + 9 hits; then the damage die.
            var o = PowerResolver.Resolve(g, elf, bow, new[] { hero }, new ScriptedRandomProvider(5, 18, 4), new TestChoices(), elf.Id);
            Assert.IsTrue(o.Targets.Single().Hit, string.Join("\n", o.Log.Lines));
            Assert.IsTrue(o.Log.Lines.Any(l => l.Contains("Elven Accuracy")));
            Assert.IsFalse(elf.Powers.IsAvailable("elven-accuracy"));
            var again = PowerResolver.Resolve(g, elf, bow, new[] { hero }, new ScriptedRandomProvider(5), new TestChoices(), elf.Id);
            Assert.IsFalse(again.Targets.Single().Hit, "no second reroll");
        }

        [Test]
        public void ElfArcher_ArchersMobilityNeedsAMoveOfFourSquares_AndOnlyHelpsRangedAttacks()
        {
            foreach (var (squares, expected) in new[] { (3, 0), (4, 2) })
            {
                var g = new BattleGrid(16, 10);
                var elf = Monster(g, "elf-archer", "Elf", 1, 5);
                var hero = Hero(g, "F", 14, 8);
                elf.InitiativeModifier = 20;
                var monsters = new ScriptedDecisions();
                monsters.Commands.Enqueue(CombatCommand.Move(Enumerable.Range(1, squares).Select(i => new GridPos(1 + i, 5)).ToList()));
                var s = new CombatSession(g, new[] { elf, hero }, new Fixed(19, 3), new Dictionary<string, ICombatDecisions>
                {
                    [Scenario.PartySide] = new ScriptedDecisions(),
                    [Scenario.MonsterSide] = monsters,
                });
                PlayTurnOf(s, elf);
                Assert.AreEqual(expected, elf.AttackRollModifier(melee: false), $"{squares} squares: ranged");
                Assert.AreEqual(0, elf.AttackRollModifier(melee: true), $"{squares} squares: melee");
            }
        }

        [Test]
        public void ElfArcher_NotSoCloseShiftsOutOfReachAndShootsTheMeleeAttacker()
        {
            var g = new BattleGrid(14, 10);
            var elf = Monster(g, "elf-archer", "Elf", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            hero.InitiativeModifier = 20; // the fighter attacks first
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", elf));
            var s = new CombatSession(g, new[] { elf, hero }, new Fixed(19, 3), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new TacticalAI(),
            });
            s.Start();
            s.RunTurn();
            Assert.IsTrue(s.Log.Any(l => l.Contains("Not So Close")) || s.Log.Any(l => l.Contains("longbow")), string.Join("\n", party.Refusals) + string.Join("\n", s.Log));
            Assert.IsFalse(GridGeometry.Adjacent(g.SpaceOf(elf), g.SpaceOf(hero)), "the elf shifted away");
            Assert.IsFalse(elf.Powers.IsAvailable("not-so-close"));
            Assert.IsTrue(s.Log.Any(l => l.Contains("makes a longbow")), string.Join("\n", s.Log));
        }

        // ---------------------------------------------------------------- Orc, savage demise

        [Test]
        public void Orc_SavageDemiseGivesAFreeStandardActionWhenItDropsToZero_OncePerEncounter()
        {
            var g = new BattleGrid(12, 10);
            var orc = Monster(g, "battletested-orc", "Orc", 5, 5);
            var hero = Hero(g, "F", 6, 5);
            hero.InitiativeModifier = 20;
            orc.HitPoints.TakeDamage(orc.HitPoints.Current - 1);
            var party = new ScriptedDecisions();
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", orc));
            var s = new CombatSession(g, new[] { orc, hero }, new Fixed(19, 6), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new TacticalAI(),
            });
            s.Start();
            s.RunTurn(); // the hero's turn, in which the orc drops
            Assert.AreNotEqual(LifeState.Conscious, orc.HitPoints.State);
            Assert.IsTrue(s.Log.Any(l => l.Contains("uses savage demise")), string.Join("\n", party.Refusals) + string.Join("\n", s.Log));
            Assert.Less(hero.HitPoints.Current, hero.HitPoints.Maximum, "the dying orc's attack hit");
            Assert.IsTrue(orc.SavageDemiseUsed);
        }

        // ---------------------------------------------------------------- Duergar guard

        [Test]
        public void DuergarGuard_InfernalAngerLetsItShiftAfterAnAdjacentEnemyMoves_OnlyWhileTheAngerLasts()
        {
            foreach (var angry in new[] { true, false })
            {
                var g = new BattleGrid(12, 10);
                var guard = Monster(g, "duergar-guard", "Guard", 5, 5);
                var hero = Hero(g, "F", 6, 5);
                hero.InitiativeModifier = 20;
                if (angry)
                    PowerResolver.Resolve(g, guard, guard.PowerDefinitions.Single(p => p.Id == "infernal-anger"), Array.Empty<Combatant>(), new Fixed(19, 3), new TestChoices(), guard.Id);
                var party = new ScriptedDecisions();
                party.Commands.Enqueue(CombatCommand.Move(new[] { new GridPos(7, 5) })); // one square: out of the guard's reach
                var s = new CombatSession(g, new[] { guard, hero }, new Fixed(19, 3), new Dictionary<string, ICombatDecisions>
                {
                    [Scenario.PartySide] = party,
                    [Scenario.MonsterSide] = new TacticalAI(),
                });
                s.Start();
                s.RunTurn();
                Assert.AreEqual(angry, GridGeometry.Adjacent(g.SpaceOf(guard), g.SpaceOf(hero)), $"angry: {angry}\n" + string.Join("\n", party.Refusals) + string.Join("\n", s.Log));
            }
        }

        [Test]
        public void DuergarGuard_InfernalAngerDamageIsFire_SoResistanceReducesOnlyTheExtraPart()
        {
            var g = new BattleGrid(8, 8);
            var hero = Hero(g, "H", 3, 3);
            var guard = Monster(g, "duergar-guard", "D", 2, 3);
            PowerResolver.Resolve(g, guard, guard.PowerDefinitions.Single(p => p.Id == "infernal-anger"), Array.Empty<Combatant>(), new Fixed(19, 3), new TestChoices(), guard.Id);
            hero.AddEffect(new Effect("Resist fire", hero.Id, DurationKind.EndOfEncounter) { ResistAmount = 3, ResistTypes = DamageTypes.Fire }, hero.Id);
            int before = hero.HitPoints.Current;
            PowerResolver.Resolve(g, guard, guard.PowerDefinitions.Single(p => p.Id == "warhammer"), new[] { hero }, new Fixed(19, 3), new TestChoices(), guard.Id);
            Assert.AreEqual(3 + 6 + (4 - 3), before - hero.HitPoints.Current, "full weapon damage; resist 3 takes 3 off the 4 fire");
        }
    }
}
