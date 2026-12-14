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
    /// The PHB races' powers and fox's cunning (Brief 08 step 4). Ref: Docs/RulesCorpus/04_character_creation_and_classes/
    /// 01a_races.md (Dragon Breath, Dwarven Resilience, Fey Step, Elven Accuracy, Knack for Success, Second Chance, Heroic
    /// Effort, Infernal Wrath); ranger.md "Fox's Cunning".
    /// </summary>
    public class RacialPowerTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>The given values first, then <c>rest</c> for every roll (clamped to the die).</summary>
        private sealed class Rolls : IRandomProvider
        {
            private readonly Queue<int> _first;
            private readonly int _rest;
            public Rolls(int rest, params int[] first)
            {
                _rest = rest;
                _first = new Queue<int>(first);
            }
            public int Remaining => _first.Count;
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
            k.HasActed = true;
            return k;
        }

        private static void Learn(Combatant c, string power)
        {
            var p = Lib.Power(power);
            Assert.IsNull(p.Unsupported, p.Unsupported);
            c.PowerDefinitions.Add(p);
            c.Powers.Register(p.Id, p.Usage);
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, TestChoices choices, params Combatant[] targets)
        {
            var outcome = PowerResolver.Resolve(g, user, Lib.Power(power), targets, random, choices ?? new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        [Test]
        public void TheRacialPowersAreRegisteredForTheirRaces()
        {
            var expected = new Dictionary<string, string>
            {
                ["example-cleric"] = "dwarf-dwarven-resilience", ["example-paladin"] = "dragonborn-dragon-breath",
                ["example-ranger"] = "elf-elven-accuracy", ["example-rogue"] = "halfling-second-chance",
                ["example-warlock"] = "tiefling-infernal-wrath", ["example-warlord"] = "half-elf-knack-for-success",
                ["example-wizard"] = "eladrin-fey-step",
            };
            foreach (var kv in expected)
                Assert.IsTrue(HeroFactory.Create(Lib.Hero(kv.Key), Lib).Powers.IsRegistered(kv.Value), kv.Key);
            foreach (var p in Lib.Powers.Where(p => p.Id.StartsWith("ranger-fox") || expected.ContainsValue(p.Id) || p.Id == "human-heroic-effort"))
                Assert.IsNull(p.Unsupported, $"{p.Id}: {p.Unsupported}");
        }

        [Test]
        public void DragonBreath_DealsTheChosenDamageType()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var power = Lib.Power("dragonborn-dragon-breath");
            var area = PowerResolver.AreaChoices(g, p, power).First(a => a.Overlaps(g.SpaceOf(k)));
            Assert.AreEqual(DamageTypes.Fire, p.PowerChoices["dragonborn-dragon-breath"].DamageType);
            k.Traits.Vulnerable(DamageTypes.Fire, 5);
            int hp = k.HitPoints.Current;
            var o = PowerResolver.Resolve(g, p, power, PowerResolver.AreaTargets(g, p, power, area), new Rolls(4, 15), new TestChoices(), p.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(o.Targets[0].Hit, o.ToString());
            Assert.AreEqual(hp - (4 + p.AbilityModifier(Ability.Constitution) + 5), k.HitPoints.Current, "fire damage, so vulnerable 5 fire applies");
        }

        [Test]
        public void DwarvenResilience_IsTheSecondWindAsAMinorAction()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            c.TakeDamage(new DamageInstance(15, DamageTypes.None, DamageSource.Other));
            int before = c.HitPoints.Current, ac = c.Defense(DefenseKind.AC);
            var power = Lib.Power("dwarf-dwarven-resilience");
            Assert.AreEqual(PowerAction.Minor, power.Action);
            Use(g, c, "dwarf-dwarven-resilience", new Rolls(10), null);
            Assert.AreEqual(before + c.HitPoints.SurgeValue, c.HitPoints.Current);
            Assert.IsTrue(c.SecondWindUsed);
            Assert.AreEqual(ac + 2, c.Defense(DefenseKind.AC));
            Assert.IsNotNull(PowerResolver.CheckUse(g, c, power, new Combatant[0]), "not after the second wind is used");
        }

        [Test]
        public void FeyStep_TeleportsUpToFiveSquares()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-wizard", "W", 1, 1);
            Kobold(g, "K", 2, 1);
            Use(g, w, "eladrin-fey-step", new Rolls(10), new TestChoices { Teleport = new GridPos(6, 6) });
            Assert.AreEqual(new GridPos(6, 6), g.PositionOf(w));
            Use(g, w, "eladrin-fey-step", new Rolls(10), new TestChoices { Teleport = new GridPos(0, 0) });
            Assert.AreEqual(new GridPos(6, 6), g.PositionOf(w), "6 squares is too far");
        }

        [Test]
        public void KnackForSuccess_ChoosesASaveOrAnAttackBonus()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 1, 1);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            f.AddEffect(new Effect("Test daze", "K", DurationKind.SaveEnds).With(Condition.Dazed), null);
            var labels = new List<string>();
            Use(g, w, "half-elf-knack-for-success", new Rolls(12), new TestChoices { Option = o => { labels.AddRange(o); return 0; } }, f);
            Assert.AreEqual(3, labels.Count, "the skill check option is left out (G3)");
            Assert.IsFalse(f.Conditions.Has(Condition.Dazed), "saved with 12");
            w.Powers.ShortRest();
            Use(g, w, "half-elf-knack-for-success", new Rolls(12), new TestChoices { Option = o => o.ToList().FindIndex(x => x.Contains("attack roll")) }, f);
            Assert.IsTrue(f.Effects.Any(e => e.AttackModifier == 2 && e.EndsAfterAttackRoll && e.DurationCreatureId == f.Id), "until the end of F's next turn");
        }

        [Test]
        public void ElvenAccuracy_RerollsAMiss_Once()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var o = Use(g, r, "melee-basic-attack", new Rolls(5, 2, 19), null, k);
            Assert.IsTrue(o.Targets[0].Hit, o.ToString());
            Assert.IsFalse(r.Powers.IsAvailable("elf-elven-accuracy"));
            o = Use(g, r, "melee-basic-attack", new Rolls(5, 2, 19), null, k);
            Assert.IsFalse(o.Targets[0].Hit, "used up");
        }

        [Test]
        public void SecondChance_TheAttackerRerolls()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var o = PowerResolver.Resolve(g, k, k.MeleeBasicAttack, new[] { rogue }, new Rolls(3, 19, 2), new TestChoices(), k.Id,
                new ResolveOptions { ChoicesFor = c => new TestChoices() });
            Assert.IsFalse(o.Targets[0].Hit, o.ToString());
            Assert.IsFalse(rogue.Powers.IsAvailable("halfling-second-chance"));
            Assert.IsFalse(rogue.ImmediateActionAvailable);
        }

        [Test]
        public void HeroicEffort_PlusFourToAMissOrAFailedSave()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 1, 1);
            Learn(f, "human-heroic-effort");
            var k = Kobold(g, "K", 2, 1);
            int bonus = PowerResolver.AttackBonus(f, f.MeleeBasicAttack);
            int natural = k.Defense(DefenseKind.AC) - bonus - 2; // misses by 2
            var o = Use(g, f, "melee-basic-attack", new Rolls(3, natural), null, k);
            Assert.IsTrue(o.Targets[0].Hit, o.ToString());
            Assert.IsFalse(f.Powers.IsAvailable("human-heroic-effort"));

            f.Powers.ShortRest();
            var daze = new Effect("Test daze", "K", DurationKind.SaveEnds).With(Condition.Dazed);
            f.AddEffect(daze, null);
            TurnBoundaries.EndOfTurn(f, new[] { f, k }, new Rolls(7), (c, q) => true);
            Assert.IsFalse(f.Effects.Contains(daze), "7 + 4 saves");
            Assert.IsFalse(f.Powers.IsAvailable("human-heroic-effort"));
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
        public void InfernalWrath_BurnsTheEnemyThatHitYou()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var (s, party, monsters) = Session(g, new Rolls(15, 1, 20), w, k);
            s.Start();
            Assert.AreEqual(k, s.Encounter.Initiative.Order[0]);
            monsters.Commands.Enqueue(CombatCommand.Power(k.MeleeBasicAttack.Id, w));
            int hp = k.HitPoints.Current;
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            Assert.IsTrue(party.Offers.Any(o => o.Power.Id == "tiefling-infernal-wrath"), log);
            int mod = Math.Max(w.AbilityModifier(Ability.Intelligence), w.AbilityModifier(Ability.Charisma));
            Assert.AreEqual(hp - (6 + mod), k.HitPoints.Current, log);
            Assert.IsFalse(w.Powers.IsAvailable("tiefling-infernal-wrath"));
        }

        [Test]
        public void FoxsCunning_ABasicAttackBackAfterAMeleeAttack()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            Learn(r, "ranger-foxs-cunning");
            var k = Kobold(g, "K", 2, 1);
            var (s, party, monsters) = Session(g, new Rolls(10, 1, 20), r, k);
            party.UseFeatures = false; // keep elven accuracy out of it
            s.Start();
            monsters.Commands.Enqueue(CombatCommand.Power(k.MeleeBasicAttack.Id, r));
            s.RunTurn();
            var log = string.Join("\n", s.Log);
            Assert.IsTrue(party.Offers.Any(o => o.Power.Id == "ranger-foxs-cunning"), log);
            StringAssert.Contains($"+{r.AbilityModifier(Ability.Wisdom)} to the attack roll", log);
            StringAssert.Contains("R attacks K", log);
            Assert.IsFalse(r.Powers.IsAvailable("ranger-foxs-cunning"));
        }
    }
}
