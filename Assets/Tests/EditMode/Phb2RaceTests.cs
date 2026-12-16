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
    /// The PHB2 races, their powers, feats and backgrounds. Ref: Docs/RulesCorpus/04_character_creation_and_classes/
    /// 01a_races.md "Deva", "Gnome", "Goliath", "Half-Orc", "Shifter"; 05_feats_and_rituals (PHB2 pp. 184–195);
    /// 01c_backgrounds_and_skill_powers.md "4. Backgrounds (PHB2 pp. 178–183)".
    /// </summary>
    public class Phb2RaceTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private static readonly string[] NewRaces = { "deva", "gnome", "goliath", "half-orc", "longtooth-shifter", "razorclaw-shifter" };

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

        /// <summary>The example fighter rebuilt as another race, with these feats.</summary>
        private static CharacterBuild Build(string race, params string[] feats)
        {
            var b = Lib.Hero("example-fighter").Copy();
            var def = Lib.Race(race);
            b.Race = race;
            b.RaceOption = null;
            b.RacialAbility = def.AbilityOptions.First(a => a != def.FixedAbility);
            b.Feats = feats.Select(f => new FeatPick { Id = f }).ToList();
            return b;
        }

        private static Combatant Hero(BattleGrid g, string race, int x, int y, params string[] feats)
        {
            var h = HeroFactory.Create(Build(race, feats), Lib, Scenario.PartySide, "H");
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

        private static void Bloody(Combatant c) =>
            c.TakeDamage(new DamageInstance(c.HitPoints.Current - c.HitPoints.Maximum / 2 + 1, DamageTypes.None, DamageSource.Other));

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, TestChoices choices, params Combatant[] targets)
        {
            var outcome = PowerResolver.Resolve(g, user, Lib.Power(power), targets, random, choices ?? new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        [Test]
        public void TheSixRacesHaveWorkingPowersAndTheirAbilityBonuses()
        {
            foreach (var id in NewRaces)
            {
                var race = Lib.Race(id);
                Assert.AreEqual(1, race.Powers.Count, id);
                var power = Lib.Power(race.Powers[0]);
                Assert.IsNull(power.Unsupported, $"{power.Id}: {power.Unsupported}");
                var b = Build(id);
                var sheet = CharacterSheet.Compute(b, Lib);
                Assert.AreEqual(b.AbilityScores[race.FixedAbility.Value] + 2, sheet.Scores[race.FixedAbility.Value], id);
                Assert.AreEqual(b.AbilityScores[b.RacialAbility.Value] + 2, sheet.Scores[b.RacialAbility.Value], id);
                Assert.IsTrue(HeroFactory.Create(b, Lib).Powers.IsRegistered(power.Id), id);
            }
        }

        [Test]
        public void EveryPhb2RacialFeatLoadsAndCanBeTaken()
        {
            var feats = Lib.Feats.Where(f => f.Source.Book == "PHB2" && f.Prerequisites.Races.Any(NewRaces.Contains)).ToList();
            Assert.AreEqual(29, feats.Count);
            Assert.IsTrue(feats.All(f => f.Unsupported == null && f.Effects.Count > 0));
        }

        [Test]
        public void Deva_ResistsNecroticAndRadiantAndIsImmortal()
        {
            var g = new BattleGrid(12, 12);
            var d = Hero(g, "deva", 1, 1);
            Assert.IsTrue(d.Keywords.Contains("immortal"));
            var hit = d.TakeDamage(new DamageInstance(12, DamageTypes.Radiant));
            Assert.AreEqual(12 - (5 + d.Level / 2), hit.Final);
        }

        [Test]
        public void MemoryOfAThousandLifetimes_TurnsANearMissIntoAHit()
        {
            var g = new BattleGrid(12, 12);
            var d = Hero(g, "deva", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var probe = Use(g, d, "melee-basic-attack", new Rolls(1, 10), new TestChoices { UseFeatures = false }, k).Targets[0].Roll.Value;
            int missByOne = probe.Natural + (probe.Defense - 1 - probe.Total);
            var o = Use(g, d, "melee-basic-attack", new Rolls(1, missByOne, 3, 1), new TestChoices(), k);
            Assert.IsTrue(o.Targets[0].Hit, o.ToString());
            Assert.IsFalse(d.Powers.IsAvailable(RacesInCombat.MemoryPower));
        }

        [Test]
        public void StoneEndurance_ResistsFiveToAllDamage()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "goliath", 1, 1);
            Use(g, h, RacesInCombat.StoneEndurancePower, new Rolls(1), null);
            Assert.AreEqual(3, h.TakeDamage(new DamageInstance(8, DamageTypes.Fire)).Final);
            h.Level = 11;
            h.Powers.ShortRest();
            Use(g, h, RacesInCombat.StoneEndurancePower, new Rolls(1), null);
            Assert.AreEqual(2, h.TakeDamage(new DamageInstance(12, DamageTypes.Fire)).Final, "resist 10 at 11th level");
        }

        [Test]
        public void HalfOrcResilience_GivesTemporaryHitPointsOnlyTheFirstTimeBloodied()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "half-orc", 1, 1);
            Bloody(h);
            Assert.AreEqual(5, h.HitPoints.Temporary);
            h.HitPoints.ClearTemporary();
            h.Heal(h.HitPoints.Maximum);
            Bloody(h);
            Assert.AreEqual(0, h.HitPoints.Temporary);
        }

        [Test]
        public void FuriousAssault_AddsAWeaponDieToAHit()
        {
            int Damage(bool use)
            {
                var g = new BattleGrid(12, 12);
                var h = Hero(g, "half-orc", 1, 1);
                var k = Kobold(g, "K", 2, 1);
                Use(g, h, "melee-basic-attack", new Rolls(4, 15), new TestChoices { UseFeatures = use }, k);
                Assert.AreEqual(!use, h.Powers.IsAvailable(RacesInCombat.FuriousAssaultPower));
                return k.HitPoints.Maximum - k.HitPoints.Current;
            }
            Assert.AreEqual(Damage(false) + 4, Damage(true));
        }

        [Test]
        public void SwiftCharge_AddsTwoSquaresToACharge()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "half-orc", 1, 1);
            Assert.AreEqual(2, FeatsInCombat.SpeedBonus(h, MoveMode.Charge));
            Assert.AreEqual(0, FeatsInCombat.SpeedBonus(h, MoveMode.Walk));
        }

        [Test]
        public void LongtoothShifting_NeedsBloodiedAndGivesDamageAndRegeneration()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "longtooth-shifter", 1, 1, "beasthide-shifting");
            var power = Lib.Power(RacesInCombat.LongtoothPower);
            Assert.IsNotNull(PowerResolver.CheckUse(g, h, power, new Combatant[0]), "not while unhurt");
            Bloody(h);
            Use(g, h, power.Id, new Rolls(1), null);
            Assert.AreEqual(2, h.Regeneration);
            Assert.AreEqual(2, h.Effects.Sum(e => e.DamageModifier));
            Assert.IsTrue(RacesInCombat.IsShifted(h));
            Assert.AreEqual(3, h.TakeDamage(new DamageInstance(5, DamageTypes.None)).Final, "Beasthide Shifting: resist 2");
        }

        [Test]
        public void RazorclawShifting_RaisesSpeedAcAndReflex()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "razorclaw-shifter", 1, 1);
            Bloody(h);
            int ac = h.Defense(DefenseKind.AC), reflex = h.Defense(DefenseKind.Reflex);
            Use(g, h, RacesInCombat.RazorclawPower, new Rolls(1), null);
            Assert.AreEqual(2, h.SpeedModifier);
            Assert.AreEqual(ac + 1, h.Defense(DefenseKind.AC));
            Assert.AreEqual(reflex + 1, h.Defense(DefenseKind.Reflex));
        }

        [Test]
        public void FadeAway_IsOfferedOnDamageAndTurnsTheGnomeInvisible()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "gnome", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var attack = k.PowerDefinitions.First(p => p.BasicAttack);
            var o = PowerResolver.Resolve(g, k, attack, new[] { h }, new Rolls(4, 19), new TestChoices(), k.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(o.Triggers.Any(t => t.Power.Id == RacesInCombat.FadeAwayPower), o.ToString());
            PowerResolver.Resolve(g, h, Lib.Power(RacesInCombat.FadeAwayPower), new Combatant[0], new Rolls(4), new TestChoices(), k.Id);
            Assert.IsFalse(k.CanSeeCreature(h));
        }

        [Test]
        public void Background_GivesPlusTwoOrAClassSkill()
        {
            var b = Build("goliath");
            var sheet = CharacterSheet.Compute(b, Lib);
            int plain = sheet.Skills.First(s => s.Skill.Id == "history").Value.Total;
            b.Background = "goliath-skywatcher";
            b.BackgroundSkill = "history";
            Assert.AreEqual(plain + 2, CharacterSheet.Compute(b, Lib).Skills.First(s => s.Skill.Id == "history").Value.Total);
            b.BackgroundAddsClassSkill = true;
            var added = CharacterSheet.Compute(b, Lib);
            Assert.AreEqual(plain, added.Skills.First(s => s.Skill.Id == "history").Value.Total);
            Assert.IsTrue(added.ClassSkillList.Contains("history"));
        }
    }
}
