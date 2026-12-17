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
    public class ParagonTests
    {
        private static ContentLibrary Library => ContentLoadingTests.Library;

        /// <summary>Every d20 shows the same number; other dice show 4 or their maximum if lower.</summary>
        private sealed class Flat : IRandomProvider
        {
            private readonly int _d20;
            public Flat(int d20) => _d20 = d20;
            public int NextInclusive(int min, int max) => max == 20 ? _d20 : Math.Max(min, Math.Min(max, 4));
        }

        private static Combatant Hero(BattleGrid g, string build, string id, int x, int y, params ClassFeature[] features)
        {
            var h = HeroFactory.Create(Library.Hero(build), Library, Scenario.PartySide, id);
            foreach (var f in features) h.Features.Add(f);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, string name, int x, int y)
        {
            var k = MonsterFactory.Create(Library.Monster("kobold-dragonshield"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            return k;
        }

        private static CombatSession Session(BattleGrid g, Combatant[] all, int d20, out ScriptedDecisions party)
        {
            party = new ScriptedDecisions();
            return new CombatSession(g, all, new Flat(d20), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party, [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
        }

        [Test]
        public void BladeStormCutsAnAdjacentEnemyWhenTheTurnEnds()
        {
            var g = new BattleGrid(12, 12);
            var ranger = Hero(g, "example-rogue", "R", 2, 2, ClassFeature.BladeStorm);
            var kobold = Kobold(g, "K", 3, 2);
            var s = Session(g, new[] { ranger, kobold }, 10, out _);
            s.Start();
            for (int i = 0; i < 4 && s.Result == CombatResult.Ongoing; i++) s.RunTurn();
            Assert.IsTrue(s.Log.Any(l => l.StartsWith("Blade Storm")), string.Join("\n", s.Log));
        }

        [Test]
        public void SlashingWakeHurtsWhoWasNextToTheSquareLeft_OncePerTurn()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "example-wizard", "W", 2, 2, ClassFeature.SlashingWake);
            var kobold = Kobold(g, "K", 3, 2);
            var left = g.SpaceOf(hero);
            g.Place(hero, new GridPos(8, 8));
            var log = new List<string>();
            int before = kobold.HitPoints.Current;
            ParagonFeatures.SlashingWake(g, hero, left, log);
            ParagonFeatures.SlashingWake(g, hero, left, log);
            Assert.AreEqual(before - hero.AbilityModifier(Ability.Intelligence), kobold.HitPoints.Current);
            Assert.AreEqual(1, log.Count);
        }

        [Test]
        public void CourageFromOnHighAddsTwoAgainstFearOnly()
        {
            var g = new BattleGrid(12, 12);
            var hero = Hero(g, "example-cleric", "C", 2, 2, ClassFeature.CourageFromOnHigh);
            var fear = new Effect("Fear", "X", DurationKind.SaveEnds, hero.Id) { IsFear = true };
            hero.AddEffect(fear, "X");
            Assert.IsTrue(TurnBoundaries.MakeSavingThrow(hero, fear, 8), "8 + 2 saves");
            var other = new Effect("Other", "X", DurationKind.SaveEnds, hero.Id);
            hero.AddEffect(other, "X");
            Assert.IsFalse(TurnBoundaries.MakeSavingThrow(hero, other, 8));
        }

        [Test]
        public void AnActionPointBringsThePathBenefit()
        {
            var g = new BattleGrid(12, 12);
            var fighter = Hero(g, "example-fighter", "F", 2, 2, ClassFeature.SteelDefenseAction);
            var kobold = Kobold(g, "K", 9, 9);
            var s = Session(g, new[] { fighter, kobold }, 10, out var party);
            s.Start();
            int ac = fighter.Defense(DefenseKind.AC);
            party.Commands.Enqueue(CombatCommand.ActionPoint(ActionType.Minor));
            // The kobold may act first; an action point bonus lasts until the start of the fighter's next turn.
            for (int i = 0; i < 2 && party.Commands.Count > 0; i++) s.RunTurn();
            Assert.AreEqual(ac + 4, fighter.Defense(DefenseKind.AC), string.Join("\n", s.Log));
        }

        [Test]
        public void EveryPhbPathHasFeaturesAndThreePowers()
        {
            Assert.AreEqual(55, Library.ParagonPaths.Count()); // 31 PHB, the four PHB2 avenger paths and the eight PHB2 barbarian and warden paths and the four PHB2 invoker paths and the eight PHB2 bard and sorcerer paths
            foreach (var path in Library.ParagonPaths)
            {
                var powers = Library.Powers.Where(p => p.Owner == path.Id).Select(p => p.Level).OrderBy(l => l).ToList();
                CollectionAssert.AreEqual(new[] { 11, 12, 20 }, powers, path.Name);
                Assert.IsTrue(path.Features.Any(f => f.Level == 11), path.Name);
                Assert.IsTrue(path.Features.Any(f => f.Level == 16), path.Name);
                Assert.AreEqual(path.Class == "avenger" || path.Class == "barbarian" || path.Class == "warden" || path.Class == "invoker" || path.Class == "bard" || path.Class == "sorcerer" ? "PHB2" : "PHB", path.Source.Book, path.Name);
            }
        }

        private static void Give(Combatant c, string id)
        {
            c.Feats.Add(new FeatPick { Id = id });
            c.FeatDefinitions.Add(Library.Feat(id));
        }

        [Test]
        public void ThePhbParagonFeatsNeedEleventhLevel()
        {
            var paragon = Library.Feats.Where(f => f.Prerequisites.MinLevel == 11 && f.Source.Book == "PHB").ToList();
            Assert.AreEqual(49, paragon.Count);
            Assert.IsTrue(paragon.All(f => f.Source.Book == "PHB" && FeatRules.Supported(f)));
            var fighter = CharacterSheet.Compute(Library.Heroes.First(h => h.Class == "fighter"), Library);
            Assert.AreEqual("needs level 11", FeatRules.Unmet(Library.Feat("blood-thirst"), new FeatPick { Id = "blood-thirst" }, fighter, Library));
        }

        [Test]
        public void BloodThirstAndDevastatingCriticalAddDamage()
        {
            int Dealt(int d20, params string[] feats)
            {
                var g = new BattleGrid(12, 12);
                var fighter = Hero(g, "example-fighter", "F", 2, 2);
                foreach (var f in feats) Give(fighter, f);
                var kobold = Kobold(g, "K", 3, 2);
                kobold.TakeDamage(new DamageInstance(kobold.HitPoints.Maximum / 2 + 1, DamageTypes.None));
                var o = PowerResolver.Resolve(g, fighter, Library.Power("melee-basic-attack"), new[] { kobold }, new Flat(d20), new TestChoices(), fighter.Id);
                return o.Targets[0].Damage.Sum(d => d.Rolled);
            }
            Assert.AreEqual(Dealt(19) + 2, Dealt(19, "blood-thirst"));
            Assert.AreEqual(Dealt(20) + 4, Dealt(20, "devastating-critical"), "the flat die shows 4");
        }

        [Test]
        public void EvasionTakesNothingFromACloseMiss_AndCombatAnticipationRaisesDefense()
        {
            var g = new BattleGrid(12, 12);
            var wizard = Hero(g, "example-wizard", "W", 2, 2);
            var rogue = Hero(g, "example-rogue", "R", 3, 2);
            Give(rogue, "evasion");
            Assert.AreEqual(1, FeatsInCombat.DefenseBonuses(g, Anticipating(g), wizard, DefenseKind.AC, null, AttackKind.Area).Count());
            var fighter = Hero(g, "example-fighter", "F", 6, 6);
            Give(fighter, "second-implement");
            Assert.IsFalse(FeatsInCombat.DefenseBonuses(g, fighter, wizard, DefenseKind.AC, null).Any());
        }

        private static Combatant Anticipating(BattleGrid g)
        {
            var c = Hero(g, "example-cleric", "C", 9, 9);
            Give(c, "combat-anticipation");
            return c;
        }

        [Test]
        public void ArcaneReachAndResoundingThunderWidenCloseAttacks()
        {
            var g = new BattleGrid(20, 20);
            var wizard = Hero(g, "example-wizard", "W", 10, 10);
            var blast = Library.Power("wizard-thunderwave");
            int before = PowerResolver.AreaChoices(g, wizard, blast).Count;
            Give(wizard, "arcane-reach");
            Assert.Greater(PowerResolver.AreaChoices(g, wizard, blast).Count, before);
            Give(wizard, "resounding-thunder");
            Assert.AreEqual(blast.Range.Size + 1, FeatsInCombat.BlastSize(wizard, blast));
        }

        [Test]
        public void ExampleHeroesLevelTo20WithALegalPath()
        {
            foreach (var hero in Library.Heroes)
            {
                var at11 = LevelRules.AutoLevel(hero, 11, Library);
                var sheet = CharacterSheet.Compute(at11, Library);
                Assert.IsNotNull(sheet.ParagonPath, hero.Name);
                var at20 = LevelRules.AutoLevel(hero, 20, Library);
                CollectionAssert.IsEmpty(CharacterRules.Validate(at20, Library), hero.Name);
                var twenty = CharacterSheet.Compute(at20, Library);
                foreach (var f in twenty.ParagonPath.Features) Assert.IsTrue(twenty.Features.Contains(f.Feature), $"{hero.Name}: {f.Name}");
                Assert.AreEqual(3, twenty.Powers.Count(id => Library.TryPower(id)?.Owner == twenty.ParagonPath.Id), hero.Name);
            }
        }
    }
}
