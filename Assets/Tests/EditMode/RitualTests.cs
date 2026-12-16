using System;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Rules;
using DnD4e.Data;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>Rituals. Ref: Docs/RulesCorpus/05_feats_and_rituals/05_rituals_and_martial_practices.md.</summary>
    public class RitualTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;
        private const string Level = "kobold-warren";

        /// <summary>d20 rolls the given value; every other die rolls 1.</summary>
        private sealed class Dice : IRandomProvider
        {
            public int D20 = 10;
            public int NextInclusive(int min, int max) => max == 20 ? D20 : min;
        }

        private static ExplorationSession Party(int level, Dice dice = null, int gold = 10000)
        {
            var heroes = new[] { "example-fighter", "example-cleric", "example-rogue", "example-wizard" }
                .Select(h => level > 1 ? LevelRules.AutoLevel(Lib.Hero(h), level, Lib) : Lib.Hero(h).Copy()).ToArray();
            return new ExplorationSession(Lib, Level, heroes, dice ?? new Dice(), null, null, new PartyInventory { Gold = gold });
        }

        private static PartyMember Fighter(ExplorationSession s) => s.Party[0];
        private static PartyMember Cleric(ExplorationSession s) => s.Party[1];
        private static PartyMember Wizard(ExplorationSession s) => s.Party[3];

        private static void Kill(PartyMember m) =>
            m.Creature.HitPoints.TakeDamage(m.Creature.HitPoints.Maximum + m.Creature.HitPoints.BloodiedValue);

        private static RitualOption Scroll(ExplorationSession s, PartyMember m, string ritual, Func<RitualOption, bool> pick = null)
        {
            s.Inventory.Scrolls.Add(ritual);
            return s.RitualOptions(m, Lib.Ritual(ritual), true).First(pick ?? (_ => true));
        }

        [Test]
        public void ContentHasTheNineRitualsAndTheirSources()
        {
            Assert.That(Lib.Errors, Is.Empty);
            Assert.That(Lib.Rituals.Count(), Is.EqualTo(9));
            Assert.That(Lib.Ritual("raise-dead").Level, Is.EqualTo(8));
        }

        [Test]
        public void ClericsAndWizardsAreRitualCastersAndTheFighterIsNot()
        {
            var s = Party(1);
            Assert.That(s.IsRitualCaster(Cleric(s)), Is.True);
            Assert.That(s.IsRitualCaster(Wizard(s)), Is.True);
            Assert.That(s.IsRitualCaster(Fighter(s)), Is.False);
            Assert.That(s.RitualBook(Cleric(s)).Select(r => r.Id), Is.EqualTo(new[] { "gentle-repose" }));
            Assert.That(s.RitualBook(Wizard(s)), Is.Empty);
        }

        [Test]
        public void TheClassPicksAreFreeAndLaterRitualsAreBoughtOverEightHours()
        {
            var s = Party(5);
            var wizard = Wizard(s);
            long start = s.Clock.Seconds;
            Assert.That(s.Learn(wizard, "comprehend-language"), Is.Null);
            Assert.That(s.Learn(wizard, "knock"), Is.Null, "one of the two 5th-level picks");
            Assert.That(s.Learn(wizard, "brew-potion"), Is.Null, "the other");
            Assert.That(s.Inventory.Gold, Is.EqualTo(10000));
            Assert.That(s.Clock.Seconds, Is.EqualTo(start));
            Assert.That(s.Learn(wizard, "enchant-magic-item"), Is.Null);
            Assert.That(s.Inventory.Gold, Is.EqualTo(10000 - 175));
            Assert.That(s.Clock.Seconds, Is.EqualTo(start + 8 * GameClock.Hour));
            Assert.That(s.Learn(wizard, "raise-dead"), Is.EqualTo("needs level 8"));
        }

        [Test]
        public void RaiseDeadBringsTheHeroBackWithAPenaltyThatShowsInChecks()
        {
            var s = Party(8);
            var fighter = Fighter(s);
            int athletics = fighter.Skill("athletics");
            Kill(fighter);
            Assert.That(fighter.IsDead, Is.True);
            Assert.That(s.Learn(Cleric(s), "raise-dead"), Is.Null);
            int gold = s.Inventory.Gold;
            var option = s.RitualOptions(Cleric(s), Lib.Ritual("raise-dead"), false).Single();
            Assert.That(s.Perform(option), Is.Null);
            Assert.That(fighter.IsDead, Is.False);
            Assert.That(fighter.Creature.HitPoints.Current, Is.EqualTo(fighter.Creature.HitPoints.Maximum));
            Assert.That(s.Grid.IsPlaced(fighter.Creature), Is.True);
            Assert.That(s.Inventory.Gold, Is.EqualTo(gold - 500));
            Assert.That(fighter.Creature.DeathPenaltyMilestones, Is.EqualTo(3));
            Assert.That(fighter.Skill("athletics"), Is.EqualTo(athletics - 1));
        }

        [Test]
        public void TheDeadCanBeRaisedForThirtyDaysUnlessTheBodyWasReposed()
        {
            var s = Party(8);
            var fighter = Fighter(s);
            Kill(fighter);
            var save = s.Capture();
            save.Heroes[0].DiedAt = save.ClockSeconds;
            save.ClockSeconds += 31 * 24 * GameClock.Hour;
            var late = ExplorationSession.FromSave(Lib, save, new Dice());
            Assert.That(Scroll(late, Cleric(late), "raise-dead").Why, Is.EqualTo("dead too long"));
            save.Heroes[0].Reposed = true;
            var reposed = ExplorationSession.FromSave(Lib, save, new Dice());
            Assert.That(Scroll(reposed, Cleric(reposed), "raise-dead").Why, Is.Null);
        }

        [Test]
        public void AScrollWorksForAnyoneOnceAtHalfTheTime()
        {
            var s = Party(1);
            var fighter = Fighter(s);
            long start = s.Clock.Seconds;
            var option = Scroll(s, fighter, "comprehend-language", o => o.Value == "Goblin");
            Assert.That(s.Perform(option), Is.Null);
            Assert.That(s.Clock.Seconds, Is.EqualTo(start + 5 * GameClock.Minute));
            Assert.That(fighter.Understands["Goblin"], Is.EqualTo(s.Clock.Seconds + 24 * GameClock.Hour));
            Assert.That(s.Inventory.Scrolls, Is.Empty);
        }

        [Test]
        public void KnockOpensALockAndCostsAHealingSurge()
        {
            var dice = new Dice { D20 = 20 };
            var s = Party(5, dice);
            var door = s.Doors.First(d => !d.Secret);
            var save = s.Capture();
            save.Doors.First(d => d.Id == door.Definition.Id).Locked = true;
            save.Heroes[3].X = door.Position.X;
            save.Heroes[3].Y = door.Position.Y + 1;
            s = ExplorationSession.FromSave(Lib, save, dice);
            door = s.Doors.First(d => d.Definition.Id == door.Definition.Id);
            var wizard = Wizard(s);
            Assert.That(s.Learn(wizard, "knock"), Is.Null);
            int surges = s.Party.Sum(p => p.Creature.HitPoints.SurgesRemaining);
            var option = s.RitualOptions(wizard, Lib.Ritual("knock"), false).Single(o => o.Door == door);
            Assert.That(s.Perform(option), Is.Null);
            Assert.That(door.Locked, Is.False);
            Assert.That(s.Party.Sum(p => p.Creature.HitPoints.SurgesRemaining), Is.EqualTo(surges - 1));
        }

        [Test]
        public void DisenchantedItemsBecomeResiduumThatPaysForLaterRituals()
        {
            var s = Party(6, gold: 1000);
            var wizard = Wizard(s);
            var item = s.ShopStock().First(i => i.Category != ItemCategory.Potion && i.Level <= 5);
            s.Inventory.Stash.Add(item.Key);
            var off = Scroll(s, wizard, "disenchant-magic-item", o => o.Value == item.Key);
            Assert.That(s.Perform(off), Is.Null);
            int dust = item.Price / 5;
            Assert.That(s.Inventory.Stash, Is.Empty);
            Assert.That(s.Inventory.Residuum, Is.EqualTo(dust));
            Assert.That(s.Inventory.Gold, Is.EqualTo(1000 - 25));

            var make = Scroll(s, wizard, "enchant-magic-item", o => o.Value == item.Key);
            Assert.That(s.Perform(make), Is.Null);
            Assert.That(s.Inventory.Stash, Is.EqualTo(new[] { item.Key }));
            Assert.That(s.Inventory.Residuum, Is.EqualTo(0));
            Assert.That(s.Inventory.Gold, Is.EqualTo(1000 - 25 - (item.Price - dust)));
        }

        [Test]
        public void CureDiseaseRemovesTheDiseaseAndALowCheckKills()
        {
            var disease = Lib.Diseases.First();
            var good = new Dice { D20 = 20 };
            var s = Party(6, good);
            var fighter = Fighter(s);
            fighter.Creature.Diseases.Add(new DiseaseState(disease, disease.StartStage));
            Assert.That(s.Perform(Scroll(s, Cleric(s), "cure-disease")), Is.Null);
            Assert.That(fighter.Creature.Diseases, Is.Empty);
            Assert.That(fighter.IsDead, Is.False);

            var bad = new Dice { D20 = 1 };
            s = Party(1, bad);
            fighter = Fighter(s);
            fighter.Creature.Diseases.Add(new DiseaseState(disease, disease.StartStage));
            Assert.That(s.Perform(Scroll(s, Fighter(s), "cure-disease")), Is.Null);
            Assert.That(fighter.Creature.Diseases, Is.Empty);
            Assert.That(fighter.Creature.HitPoints.Current, Is.LessThan(fighter.Creature.HitPoints.Maximum));
        }

        [Test]
        public void DetectSecretDoorsNeedsALineOfSight()
        {
            var dice = new Dice { D20 = 20 };
            var s = Party(3, dice);
            var option = Scroll(s, Wizard(s), "detect-secret-doors");
            Assert.That(s.Perform(option), Is.Null);
            Assert.That(s.Doors.Where(d => d.Secret).All(d => !d.Found), Is.True, "nothing in sight from the entrance");

            var door = s.Doors.First(d => d.Secret);
            var save = s.Capture();
            var floor = new[] { (0, 1), (0, -1), (1, 0), (-1, 0) }
                .Select(o => door.Position.Offset(o.Item1, o.Item2)).First(p => s.Grid.InBounds(p) && !s.Grid[p].Blocking);
            save.Heroes[3].X = floor.X;
            save.Heroes[3].Y = floor.Y;
            s = ExplorationSession.FromSave(Lib, save, dice);
            Assert.That(s.Perform(Scroll(s, Wizard(s), "detect-secret-doors")), Is.Null);
            Assert.That(s.Doors.Any(d => d.Secret && d.Found), Is.True);
        }

        [Test]
        public void ResiduumScrollsBooksAndPenaltiesSurviveASave()
        {
            var s = Party(5);
            s.Inventory.Residuum = 40;
            s.Inventory.Scrolls.Add("knock");
            Assert.That(s.Learn(Wizard(s), "knock"), Is.Null);
            Fighter(s).Creature.DeathPenaltyMilestones = 2;
            var loaded = ExplorationSession.FromSave(Lib, GameSaveFile.Parse(GameSaveFile.Serialize(s.Capture())), new Dice());
            Assert.That(loaded.Inventory.Residuum, Is.EqualTo(40));
            Assert.That(loaded.Inventory.Scrolls, Is.EqualTo(new[] { "knock" }));
            Assert.That(loaded.RitualBook(Wizard(loaded)).Select(r => r.Id), Is.EqualTo(new[] { "knock" }));
            Assert.That(Fighter(loaded).Creature.DeathPenaltyMilestones, Is.EqualTo(2));

            var text = PartyInventory.FromSaveText(s.Inventory.ToSaveText());
            Assert.That(text.Residuum, Is.EqualTo(40));
            Assert.That(text.Scrolls, Is.EqualTo(new[] { "knock" }));
        }
    }
}
