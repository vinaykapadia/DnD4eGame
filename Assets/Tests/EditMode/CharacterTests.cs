using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Data;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Brief 07 (character creation at 1st level); RC pp. 77–78 point buy; 01a_races.md; the class files under
    // 04_character_creation_and_classes/.
    public class CharacterTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private static CharacterBuild Copy(string heroId, Action<CharacterBuild> change = null)
        {
            var json = ContentWriter.Serialize(new { heroes = new[] { Lib.Hero(heroId) } });
            var b = ContentLoader.Parse(json).Heroes[0];
            change?.Invoke(b);
            return b;
        }

        private static List<string> Problems(CharacterBuild b) => CharacterRules.Validate(b, Lib);

        [Test]
        public void PointBuy_CostsFollowTheTable()
        {
            Assert.AreEqual(0, PointBuy.Spent(PointBuy.Start()), "10,10,10,10,10,8 is free");
            Assert.AreEqual(22, PointBuy.Spent(new[] { 16, 14, 12, 11, 14, 8 }));
            Assert.AreEqual(22, PointBuy.Spent(new[] { 12, 16, 12, 13, 9, 14 }), "a 9 costs 1 when it's the only score below 10");
            Assert.AreEqual(16 + 1 + 1 + 1, PointBuy.Spent(new[] { 18, 11, 11, 11, 10, 8 }));
            Assert.IsNull(PointBuy.Spent(new[] { 19, 10, 10, 10, 10, 8 }), "above 18 before racial bonuses");
            Assert.IsNull(PointBuy.Spent(new[] { 14, 8, 8, 10, 10, 10 }), "only one score below 10");
            Assert.IsNull(PointBuy.Spent(new[] { 14, 7, 10, 10, 10, 10 }), "nothing below 8");
        }

        [Test]
        public void EveryExampleHeroIsLegal_AndBuildsACombatant()
        {
            Assert.AreEqual(14, Lib.Heroes.Select(h => h.Class).Distinct().Count(), "one per PHB class, the avenger, the barbarian, the warden, the invoker, the bard and the sorcerer");
            Assert.AreEqual(9, Lib.Heroes.Select(h => h.Race).Distinct().Count(), "one per PHB race and the half-orc barbarian");
            foreach (var h in Lib.Heroes)
            {
                CollectionAssert.IsEmpty(Problems(h), h.Id);
                var c = HeroFactory.Create(h, Lib);
                Assert.IsTrue(c.Powers.IsRegistered(HeroFactory.MeleeBasicAttack), h.Id);
                Assert.Greater(c.HitPoints.Maximum, 0, h.Id);
            }
        }

        [Test]
        public void Wizard_SheetNumbers()
        {
            var s = CharacterSheet.Compute(Lib.Hero("example-wizard"), Lib);
            Assert.AreEqual(18, s.Scores[Ability.Intelligence], "16 + eladrin 2");
            Assert.AreEqual(16, s.Scores[Ability.Dexterity], "14 + eladrin 2");
            Assert.AreEqual(10 + 12, s.HitPoints.Total, "wizard 10 + Con 12");
            Assert.AreEqual(6 + 1, s.HealingSurges.Total, "wizard 6 + Con mod 1");
            Assert.AreEqual(10 + 4, s.Defenses[DefenseKind.AC].Total, "Int 4 beats Dex 3; cloth adds nothing");
            Assert.AreEqual(10 + 2 + 2 + 1, s.Defenses[DefenseKind.Will].Total, "Wis 2 + wizard 2 + eladrin 1");
            Assert.AreEqual(3 + 4, s.Initiative.Total, "Dex 3 + Improved Initiative 4");
        }

        [Test]
        public void Validate_CatchesBrokenBuilds()
        {
            Assert.IsTrue(Problems(Copy("example-fighter", b => b.AbilityScores[Ability.Strength] = 16)).Any(p => p.Contains("point")),
                "overspent");
            Assert.IsTrue(Problems(Copy("example-fighter", b => b.Powers.Remove("fighter-cleave"))).Any(), "too few at-wills");
            Assert.IsTrue(Problems(Copy("example-fighter", b => b.Powers.Add("wizard-sleep"))).Any(), "another class's power");
            Assert.IsTrue(Problems(Copy("example-fighter", b => b.Skills.Add("arcana"))).Any(), "too many skills");
            Assert.IsTrue(Problems(Copy("example-fighter", b => b.Armor = "plate-armor")).Any(), "fighters aren't proficient with plate");
            Assert.IsTrue(Problems(Copy("example-wizard", b => b.Shield = "light-shield")).Any(), "no shield proficiency");
            Assert.IsTrue(Problems(Copy("example-rogue", b => b.MainWeapon = "greatsword")).Any(), "not proficient, and halflings can't use it");
            Assert.IsTrue(Problems(Copy("example-paladin", b => b.Deity = "pelor")).Any(), "a paladin's alignment matches the deity's");
            Assert.IsTrue(Problems(Copy("example-cleric", b => b.Alignment = Alignment.Evil)).Any(), "lawful good Moradin");
            Assert.IsTrue(Problems(Copy("example-fighter", b => b.Feats.Add(new FeatPick { Id = "power-attack" }))).Any(), "not yet supported, and one feat too many");
            Assert.IsTrue(Problems(Copy("example-ranger", b => b.Skills.Remove("nature"))).Any(), "dungeoneering or nature");
            Assert.IsTrue(Problems(Copy("example-wizard", b => b.PreparedDaily = "wizard-flaming-sphere")).Any(), "must be in the spellbook");
        }

        [Test]
        public void Feats_ChangeTheSheet()
        {
            var plain = CharacterSheet.Compute(Copy("example-cleric", b => b.Feats = new List<FeatPick> { new FeatPick { Id = "alertness" } }), Lib);
            var durable = CharacterSheet.Compute(Lib.Hero("example-cleric"), Lib);
            Assert.AreEqual(plain.HealingSurges.Total + 2, durable.HealingSurges.Total, "Durable: +2 surges");
            var init = CharacterSheet.Compute(Copy("example-cleric", b => b.Feats = new List<FeatPick> { new FeatPick { Id = "improved-initiative" } }), Lib);
            Assert.AreEqual(plain.Initiative.Total + 4, init.Initiative.Total, "Improved Initiative: +4");
        }

        [Test]
        public void RaceSpeed_AndArmorPenalty()
        {
            Assert.AreEqual(5, CharacterSheet.Compute(Lib.Hero("example-cleric"), Lib).Speed.Total, "dwarf 5, chainmail ignored");
            Assert.AreEqual(5, CharacterSheet.Compute(Lib.Hero("example-paladin"), Lib).Speed.Total, "dragonborn 6, plate −1");
            Assert.AreEqual(6, CharacterSheet.Compute(Lib.Hero("example-rogue"), Lib).Speed.Total, "halfling 6");
            Assert.AreEqual(7, CharacterSheet.Compute(Lib.Hero("example-ranger"), Lib).Speed.Total, "elf 7");
        }
    }

    // Ref: Brief 07 Tooling: powers are imported from the corpus, and the content must match a fresh import.
    public class PowerImportTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;
        private static string Corpus => Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Docs", "RulesCorpus"));

        [Test]
        public void ContentMatchesAFreshImport()
        {
            var fresh = PowerSelection.ImportAll(f => File.ReadAllLines(Path.Combine(Corpus, f)));
            Assert.AreEqual(fresh.Count, fresh.Select(p => p.Id).Distinct().Count(), "unique ids");
            var problems = new List<string>();
            foreach (var p in fresh)
            {
                var have = Lib.TryPower(p.Id);
                if (have == null)
                {
                    problems.Add($"{p.Id}: not in content; run DnD4e > Import Powers From Corpus");
                    continue;
                }
                string Header(PowerDefinition x) => ContentWriter.Serialize(new { x.Name, x.Owner, x.Kind, x.Level, x.Usage, x.Action, x.Range, x.Keywords, x.Source, x.Text });
                string Steps(PowerDefinition x) => ContentWriter.Serialize(new { x.Target, x.Attack, x.Hit, x.Miss, x.Effect, x.Scaling, x.Unsupported });
                if (Header(have) != Header(p)) problems.Add($"{p.Id}: header differs from the corpus");
                if (!have.HandAuthored && Steps(have) != Steps(p)) problems.Add($"{p.Id}: steps differ from a fresh import");
                if (have.HandAuthored && have.Unsupported == null && EngineSupport.Gaps(have).Count > 0)
                    problems.Add($"{p.Id}: claims support but uses {string.Join(", ", EngineSupport.Gaps(have))}");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void HeroFactory_SkipsUnsupportedPowers()
        {
            // Every PHB power runs now (Brief 08 step 5), so the guardian is marked unsupported for this test only.
            var source = Lib.Hero("example-cleric");
            var build = new CharacterBuild
            {
                Id = "test-cleric", Name = source.Name, Race = source.Race, Class = source.Class,
                AbilityScores = new Dictionary<Ability, int>(source.AbilityScores), RacialAbility = source.RacialAbility,
                RaceOption = source.RaceOption, ClassOptions = new Dictionary<string, string>(source.ClassOptions),
                Skills = source.Skills.ToList(), Feats = source.Feats.ToList(), PowerChoices = source.PowerChoices,
                Powers = source.Powers.Where(p => p != "cleric-avenging-flame").Append("cleric-guardian-of-faith").ToList(),
                Armor = source.Armor, Shield = source.Shield, MainWeapon = source.MainWeapon, Implement = source.Implement,
                Deity = source.Deity, Alignment = source.Alignment,
            };
            var guardian = Lib.Power("cleric-guardian-of-faith");
            Assert.IsNull(guardian.Unsupported);
            Assert.IsTrue(HeroFactory.Create(build, Lib).Powers.IsRegistered("cleric-guardian-of-faith"));
            Combatant c;
            try
            {
                guardian.Unsupported = "test";
                c = HeroFactory.Create(build, Lib);
            }
            finally
            {
                guardian.Unsupported = null;
            }
            Assert.IsFalse(c.Powers.IsRegistered("cleric-guardian-of-faith"), "unsupported powers are skipped");
            Assert.IsTrue(c.Powers.IsRegistered("cleric-lance-of-faith"));
            Assert.IsTrue(c.Powers.IsRegistered("cleric-wrathful-thunder"));
        }

        [Test]
        public void Parser_ReadsAPlainAttack()
        {
            var lines = new[]
            {
                "#### Test Strike — Fighter Attack 1 (PHB p. 1)",
                "`At-Will ✦ Martial, Weapon` · Standard Action · Melee weapon",
                "- **Target:** One creature",
                "- **Attack:** Strength vs. AC",
                "- **Hit:** 1[W] + Strength modifier damage, and you push the target 1 square.",
                "- **Miss:** Half damage.",
            };
            var block = PowerImport.ReadBlocks(lines).Single();
            var gaps = new List<string>();
            var p = PowerImport.Convert(block, "f.md", gaps);
            CollectionAssert.IsEmpty(gaps);
            Assert.AreEqual("fighter-test-strike", p.Id);
            Assert.AreEqual(PowerUsage.AtWill, p.Usage);
            Assert.AreEqual(RangeKind.MeleeWeapon, p.Range.Kind);
            Assert.AreEqual(Ability.Strength, p.Attack.Ability);
            Assert.AreEqual(DefenseKind.AC, p.Attack.Defense);
            Assert.AreEqual(1, p.Hit[0].WeaponDice);
            Assert.AreEqual(StepKind.Push, p.Hit[1].Kind);
            Assert.AreEqual(StepKind.HalfDamage, p.Miss[0].Kind);
        }

        [Test]
        public void Parser_ReportsWhatItCantRead()
        {
            var lines = new[]
            {
                "#### Odd Strike — Fighter Attack 1 (PHB p. 1)",
                "`Encounter ✦ Martial, Weapon` · Standard Action · Melee weapon",
                "- **Target:** One creature",
                "- **Attack:** Strength vs. AC",
                "- **Hit:** 2[W] damage, and the target can't take opportunity actions until the end of your next turn.",
            };
            var gaps = new List<string>();
            PowerImport.Convert(PowerImport.ReadBlocks(lines).Single(), "f.md", gaps);
            Assert.AreEqual(1, gaps.Count, string.Join("\n", gaps));
            StringAssert.Contains("opportunity actions", gaps[0]);
        }
    }
}
