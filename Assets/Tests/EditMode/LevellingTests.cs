using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// Party levelling (Brief 12). Refs: Docs/RulesCorpus/01_core_mechanics_and_skills.md §2 "Gaining Levels (RC pp. 85–87)",
    /// "Retraining (RC p. 87)"; 04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md "Character
    /// Advancement Table (PHB p. 29)"; 06_equipment_and_magic_items/10_boons_and_alternative_rewards.md "Fixed Enhancement
    /// Bonus (DSCS p. 209)".
    /// </summary>
    public class LevellingTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private static readonly string[] Examples =
        {
            "example-fighter", "example-cleric", "example-paladin", "example-ranger",
            "example-rogue", "example-warlock", "example-warlord", "example-wizard",
        };

        private static CharacterBuild At(string id, int level) => LevelRules.AutoLevel(Lib.Hero(id), level, Lib);

        private static List<string> Check(CharacterBuild before, LevelChoices choices)
        {
            var problems = new List<string>();
            LevelRules.Check(before, choices, Lib, problems);
            return problems;
        }

        // ---- XP ----

        [Test]
        public void Xp_EachFightIsDividedByItsHeroesAndRoundedDown()
        {
            var p = new PartyProgress(Lib.Advancement);
            Assert.That(p.Award(375, 4), Is.EqualTo(93));
            Assert.That(p.Award(375, 4), Is.EqualTo(93));
            Assert.That(p.Xp, Is.EqualTo(186));
            Assert.That(p.LevelUpReady, Is.False);
        }

        [Test]
        public void Xp_TheStandardTableSaysWhenALevelIsReady()
        {
            var p = new PartyProgress(Lib.Advancement);
            p.Award(999 * 4, 4);
            Assert.That(p.LevelUpReady, Is.False);
            p.Award(4, 4);
            Assert.That(p.LevelUpReady, Is.True);
            Assert.That(p.Level, Is.EqualTo(1), "the level waits for a rest and the choices");
        }

        [Test]
        public void Xp_TheHeroicTierIsTheLimit()
        {
            var p = new PartyProgress(Lib.Advancement, 10);
            Assert.That(p.Xp, Is.EqualTo(20500));
            p.Award(1_000_000, 4);
            Assert.That(p.LevelUpReady, Is.False);
        }

        [Test]
        public void SavedBankComesBackWithPendingLevelUp()
        {
            var p = new PartyProgress(Lib.Advancement);
            p.GrantToNextLevel();
            var back = PartyProgress.FromSaveText(Lib.Advancement, p.ToSaveText(), 1);
            Assert.That(back.Xp, Is.EqualTo(p.Xp));
            Assert.That(back.LevelUpReady, Is.True);
        }

        [Test]
        public void MismatchedOrBrokenSaveStartsFresh()
        {
            var p = new PartyProgress(Lib.Advancement);
            p.GrantToNextLevel();
            var other = PartyProgress.FromSaveText(Lib.Advancement, p.ToSaveText(), 2);
            Assert.That(other.Xp, Is.EqualTo(Lib.Advancement.XpFor(2)));
            Assert.That(PartyProgress.FromSaveText(Lib.Advancement, "junk", 1).Xp, Is.EqualTo(0));
            Assert.That(PartyProgress.FromSaveText(Lib.Advancement, null, 1).Level, Is.EqualTo(1));
        }

        [Test]
        public void ChangedFiresOnAwardAndGrant()
        {
            var p = new PartyProgress(Lib.Advancement);
            int n = 0;
            p.Changed += () => n++;
            p.Award(100, 4);
            p.GrantToNextLevel();
            Assert.That(n, Is.EqualTo(2));
        }

        // ---- Every class, every level ----

        [Test]
        public void EveryExample_AutoLevelsToTenLegally()
        {
            foreach (var id in Examples)
            {
                var build = Lib.Hero(id);
                for (int level = 2; level <= 10; level++)
                {
                    var choices = LevelRules.AutoPick(build, Lib);
                    Assert.That(Check(build, choices), Is.Empty, $"{id} to level {level}");
                    build = build.With(choices);
                    Assert.That(build.Level, Is.EqualTo(level));
                    Assert.That(CharacterRules.Validate(build, Lib), Is.Empty, $"{id} at level {level}");
                }
                Assert.That(HeroFactory.Create(build, Lib).Level, Is.EqualTo(10), id);
            }
        }

        [Test]
        public void Levels_AddHitPointsHalfLevelAndEnhancement()
        {
            var one = CharacterSheet.Compute(Lib.Hero("example-fighter"), Lib);
            var two = CharacterSheet.Compute(At("example-fighter", 2), Lib);
            // A fighter gains 6 hit points a level (fighter.md, PHB p. 75).
            Assert.That(two.HitPoints.Total - one.HitPoints.Total, Is.EqualTo(6));
            // Half level, plus the DSCS +1 to attacks at 2nd level and to defenses from 4th.
            Assert.That(two.Defenses[DefenseKind.Will].Total - one.Defenses[DefenseKind.Will].Total, Is.EqualTo(1));
            Assert.That(one.EnhancementBonus, Is.EqualTo(0));
            Assert.That(two.EnhancementBonus, Is.EqualTo(1));
        }

        [Test]
        public void Enhancement_CanBeSwitchedOff()
        {
            var table = Lib.Advancement.FixedEnhancement;
            var build = At("example-fighter", 6);
            int with = CharacterSheet.Compute(build, Lib).Defenses[DefenseKind.AC].Total;
            table.Enabled = false;
            try
            {
                var sheet = CharacterSheet.Compute(build, Lib);
                Assert.That(sheet.EnhancementBonus, Is.EqualTo(0));
                Assert.That(sheet.Defenses[DefenseKind.AC].Total, Is.EqualTo(with - 1));
            }
            finally { table.Enabled = true; }
        }

        // ---- Choices ----

        [Test]
        public void Level4_RaisesTwoDifferentScoresAndGivesAFeat()
        {
            var build = At("example-fighter", 3);
            var plan = LevelUpPlan.For(build, 4, Lib);
            Assert.That(plan.AbilityIncreases, Is.EqualTo(2));
            Assert.That(plan.Feats, Is.EqualTo(1));
            var choices = LevelRules.AutoPick(build, Lib);
            choices.Abilities = new List<Ability> { Ability.Strength, Ability.Strength };
            Assert.That(Check(build, choices), Is.Not.Empty);
            choices.Abilities = new List<Ability> { Ability.Strength, Ability.Wisdom };
            Assert.That(Check(build, choices), Is.Empty);
            int before = CharacterSheet.Compute(build, Lib).Scores[Ability.Wisdom];
            Assert.That(CharacterSheet.Compute(build.With(choices), Lib).Scores[Ability.Wisdom], Is.EqualTo(before + 1));
        }

        [Test]
        public void MissingChoices_AreReported()
        {
            var problems = Check(Lib.Hero("example-fighter"), new LevelChoices { Level = 2 });
            Assert.That(problems.Count, Is.GreaterThanOrEqualTo(2), "a feat and a utility power are missing");
        }

        [Test]
        public void Retraining_SwapsAFeatOfTheHerosOwn()
        {
            var build = Lib.Hero("example-fighter");
            var choices = LevelRules.AutoPick(build, Lib);
            var taken = choices.Feats[0].Id;
            var other = new[] { "durable", "improved-initiative", "alertness" }.First(f => f != taken);
            choices.Retrain = new Retraining { Kind = RetrainKind.Feat, Old = "toughness", New = other };
            Assert.That(Check(build, choices), Is.Empty);
            var sheet = CharacterSheet.Compute(build.With(choices), Lib);
            Assert.That(sheet.HasFeat("toughness"), Is.False);
            Assert.That(sheet.HasFeat(other), Is.True);
        }

        [Test]
        public void Retraining_CantTakeAwayAHigherLevelPowerChoice()
        {
            var build = At("example-fighter", 2);
            var old = CharacterSheet.Compute(build, Lib).Powers.Select(Lib.TryPower).First(p => p.Level == 1 && p.Usage == PowerUsage.Encounter && p.Owner == "fighter");
            var higher = Lib.Powers.First(p => p.Owner == "fighter" && p.Level == 3 && p.Usage == PowerUsage.Encounter);
            var choices = LevelRules.AutoPick(build, Lib);
            choices.Retrain = new Retraining { Kind = RetrainKind.Power, Old = old.Id, New = higher.Id };
            Assert.That(Check(build, choices), Is.Not.Empty);
        }

        // ---- Wizard ----

        [Test]
        public void Wizard_AddsSpellsToTheBookAndPreparesAsManyAsItUses()
        {
            var two = At("example-wizard", 2);
            // Expanded Spellbook, if taken, adds a daily spell besides the two utility spells.
            Assert.That(two.Levels[0].Powers.Count(id => Lib.TryPower(id).Kind == PowerKind.Utility), Is.EqualTo(2), "two utility spells");
            var five = At("example-wizard", 5);
            var sheet = CharacterSheet.Compute(five, Lib);
            var prepared = sheet.PreparedSpells.Select(Lib.TryPower).ToList();
            Assert.That(prepared.Count(p => p.Kind == PowerKind.Attack), Is.EqualTo(Lib.Advancement.DailySlots(5)));
            Assert.That(prepared.Count(p => p.Kind == PowerKind.Utility), Is.EqualTo(Lib.Advancement.UtilitySlots(5)));
        }

        [Test]
        public void Retraining_OffersOnlyLegalSwaps()
        {
            var build = At("example-fighter", 5);
            var choices = LevelRules.AutoPick(build, Lib);
            foreach (RetrainKind kind in new[] { RetrainKind.Feat, RetrainKind.Power, RetrainKind.Skill })
                foreach (var old in LevelRules.RetrainOldOptions(build, kind, Lib))
                    foreach (var offer in LevelRules.RetrainNewOptions(build, choices, kind, old, Lib).Take(3))
                    {
                        var with = choices.Copy();
                        with.Retrain = offer;
                        Assert.That(Check(build, with), Is.Empty, $"{kind}: {old} for {offer.New}");
                    }
            Assert.That(LevelRules.RetrainNewOptions(build, choices, RetrainKind.Feat, "toughness", Lib), Is.Not.Empty);
        }

        [Test]
        public void Summary_ShowsOldAndNewNumbers()
        {
            var one = Lib.Hero("example-fighter");
            var lines = LevelUpSummary.Changes(one, At("example-fighter", 2), Lib);
            Assert.That(lines, Has.Member("Level 1 → 2"));
            Assert.That(lines.Any(l => l.StartsWith("Hit points ")), Is.True);
            Assert.That(lines.Any(l => l.StartsWith("New power: ")), Is.True);
            Assert.That(lines.Any(l => l.StartsWith("New feat: ")), Is.True);
        }

        [Test]
        public void Wizard_PreparingASpellMakesTheEarliestOfItsKindGiveWay()
        {
            var sheet = CharacterSheet.Compute(At("example-wizard", 5), Lib);
            var spare = LevelRules.Preparable(sheet, Lib).First(p => p.Kind == PowerKind.Attack && !sheet.PreparedSpells.Contains(p.Id));
            var now = LevelRules.TogglePrepared(sheet.PreparedSpells, spare.Id, 5, Lib);
            Assert.That(now, Has.Member(spare.Id));
            Assert.That(now.Count, Is.EqualTo(sheet.PreparedSpells.Count));
            Assert.That(LevelRules.TogglePrepared(now, spare.Id, 5, Lib), Has.No.Member(spare.Id));
        }

        // ---- In the world ----

        [Test]
        public void Party_LevelsTogetherOrNotAtAll()
        {
            var party = Examples.Take(4).Select(Lib.Hero).ToList();
            var progress = new PartyProgress(Lib.Advancement);
            progress.GrantToNextLevel();
            var choices = party.Select(h => LevelRules.AutoPick(h, Lib)).ToList();
            var bad = choices.Select(c => c.Copy()).ToList();
            bad[2] = new LevelChoices { Level = 2 };
            Assert.That(progress.LevelParty(party, bad, Lib, out var none), Is.Not.Empty);
            Assert.That(none, Is.Empty);
            Assert.That(progress.Level, Is.EqualTo(1));
            Assert.That(progress.LevelParty(party, choices, Lib, out var levelled), Is.Empty);
            Assert.That(levelled.Select(b => b.Level), Is.All.EqualTo(2));
            Assert.That(progress.Level, Is.EqualTo(2));
        }

        [Test]
        public void LevelUp_RaisesHitPointsByTheGainAndKeepsTheDamage()
        {
            var party = Examples.Take(4).Select(Lib.Hero).ToList();
            var world = new ExplorationSession(Lib, "kobold-warren", party, new SeededRandomProvider(1));
            var hero = world.Party[0].Creature;
            int max = hero.HitPoints.Maximum;
            hero.TakeDamage(new DamageInstance(7, DamageTypes.None));
            int current = hero.HitPoints.Current;
            world.Progress.GrantToNextLevel();
            var problems = world.LevelUp(world.Party.Select(p => LevelRules.AutoPick(p.Build, Lib)).ToList());
            Assert.That(problems, Is.Empty);
            Assert.That(hero.Level, Is.EqualTo(2));
            Assert.That(hero.HitPoints.Maximum, Is.GreaterThan(max));
            Assert.That(hero.HitPoints.Current, Is.EqualTo(current + hero.HitPoints.Maximum - max));
        }
    }
}
