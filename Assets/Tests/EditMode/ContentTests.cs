using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using DnD4e.Data;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>Scripted answers to a power's choices.</summary>
    internal sealed class TestChoices : IPowerChoices
    {
        public Func<Combatant, ForcedMoveKind, int, IReadOnlyList<GridPos>> Forced = (t, k, d) => Array.Empty<GridPos>();
        public Func<Combatant, int, IReadOnlyList<GridPos>> Shift = (m, d) => Array.Empty<GridPos>();
        public Func<IReadOnlyList<Combatant>, Combatant> Choose = c => c.FirstOrDefault();
        public bool Optional = true;

        public IReadOnlyList<GridPos> ForcedMovePath(Combatant user, Combatant target, ForcedMoveKind kind, int distance) => Forced(target, kind, distance);
        public IReadOnlyList<GridPos> ShiftPath(Combatant mover, int distance) => Shift(mover, distance);
        public Combatant ChooseCreature(Combatant user, IReadOnlyList<Combatant> candidates) => Choose(candidates);
        public bool TakeOptional(Combatant user, EffectStep step) => Optional;
        public bool UseFeatures { get; set; } = true;
        public bool UseFeature(Combatant user, string question) => UseFeatures;
        public Func<IReadOnlyList<string>, int> Option = o => 0;
        public int ChooseOption(Combatant user, string question, IReadOnlyList<string> options) => Option(options);
        public Func<IReadOnlyList<GridPos>, GridPos?> Square = s => s.Count > 0 ? s[0] : (GridPos?)null;
        public GridPos? ChooseSquare(Combatant user, PowerDefinition power, IReadOnlyList<GridPos> squares, string question) => Square(squares);
        public GridPos? Teleport { get; set; }
        public GridPos? TeleportDestination(Combatant mover, int distance, string why) => Teleport;
        public IReadOnlyList<GridPos> ManeuverPath(Combatant mover, PowerDefinition power, IReadOnlyList<Combatant> targets, int distance, bool beforeAttack) =>
            Shift(mover, distance);
    }

    // Ref: Brief 05 §3.2 (citations), §4 D1–D7.
    public class ContentLoadingTests
    {
        private static ContentLibrary _lib;
        internal static ContentLibrary Library => _lib ?? (_lib = ContentLoader.LoadDirectory());

        [Test]
        public void AllContentLoadsWithoutErrors()
        {
            Assert.IsEmpty(Library.Errors, string.Join("\n", Library.Errors));
            Assert.AreEqual(41, Library.Weapons.Count());
            Assert.AreEqual(18, Library.Armor.Count());
            Assert.AreEqual(2, Library.Shields.Count());
            Assert.AreEqual(6, Library.Implements.Count());
            Assert.AreEqual(53, Library.Monsters.Count());
            Assert.AreEqual(4, Library.Powers.Count(p => p.Id.StartsWith("item-") || p.Id.EndsWith("-potion-of-healing")), "item and potion powers");
            Assert.AreEqual(1104, Library.Powers.Count(p => !p.Id.StartsWith("item-") && !p.Id.EndsWith("-potion-of-healing")), "80 bard powers, 83 sorcerer powers, 24 bard and sorcerer path powers, 1 Fatesinger power, 599 PHB class powers of levels 1-30, 82 avenger powers, 86 invoker powers, 12 invoker path powers, 12 avenger path powers and serene protection, 93 paragon path powers, 3 epic destiny powers, 14 racial powers, 11 Channel Divinity feat powers, 2 basic attacks and bull rush");
            Assert.AreEqual(14, Library.Races.Count());
            Assert.AreEqual(12, Library.Classes.Count());
            Assert.AreEqual(17, Library.Skills.Count());
            Assert.AreEqual(19, Library.Deities.Count());
            Assert.AreEqual(12, Library.Heroes.Count());
        }

        [Test]
        public void EveryEntryCitesAnExistingCorpusHeading_D3()
        {
            string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Docs", "RulesCorpus"));
            var headings = new Dictionary<string, HashSet<string>>();
            var problems = new List<string>();
            foreach (var (what, source) in Library.Citations())
            {
                if (source == null)
                {
                    problems.Add($"{what}: no source");
                    continue;
                }
                if (!headings.TryGetValue(source.File, out var set))
                {
                    string path = Path.Combine(root, source.File);
                    set = File.Exists(path)
                        ? new HashSet<string>(File.ReadLines(path).Where(l => l.StartsWith("#")).Select(l => l.TrimStart('#').Trim()))
                        : null;
                    headings[source.File] = set;
                }
                if (set == null) problems.Add($"{what}: no corpus file {source.File}");
                else if (!set.Contains(source.Heading)) problems.Add($"{what}: no heading \"{source.Heading}\" in {source.File}");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Equipment_SpotChecks()
        {
            var longsword = Library.Weapon("longsword");
            Assert.AreEqual(3, longsword.ProficiencyBonus);
            Assert.AreEqual("1d8", longsword.Damage);
            Assert.IsTrue(longsword.HasProperty("versatile"));
            Assert.AreEqual(WeaponCategory.Military, Library.Weapon("rapier").Category, "08/2012 errata");
            var longbow = Library.Weapon("longbow");
            Assert.IsTrue(longbow.Ranged && longbow.TwoHanded);
            Assert.AreEqual(20, longbow.NormalRange);
            Assert.AreEqual(40, longbow.LongRange);
            var plate = Library.ArmorById("plate-armor");
            Assert.AreEqual(8, plate.Bonus);
            Assert.AreEqual(-2, plate.CheckPenalty);
            Assert.AreEqual(-1, plate.SpeedPenalty);
            Assert.IsNull(Library.ArmorById("forgemail").PriceGp, "masterwork: special");
            Assert.AreEqual(2, Library.Shield("heavy-shield").Bonus);
        }

        [Test]
        public void Validation_RejectsOldMathUnknownKeysAndBadTables_D5()
        {
            var lib = new ContentLibrary();
            lib.Add(ContentLoader.Parse(@"{ ""monsters"": [ { ""id"": ""old"", ""name"": ""Old"", ""level"": 1, ""hitPoints"": 10,
                ""speed"": 6, ""defenses"": { ""ac"": 14 }, ""mathEra"": ""Pre-MM3"",
                ""source"": { ""file"": ""f"", ""heading"": ""h"" } } ] }"), "test");
            Assert.IsTrue(lib.Errors.Any(e => e.Contains("D5")), string.Join("\n", lib.Errors));

            Assert.Catch(() => ContentLoader.Parse(@"{ ""weapons"": [ { ""id"": ""x"", ""damgae"": ""1d4"" } ] }"));

            var lib2 = new ContentLibrary();
            lib2.Add(ContentLoader.Parse(@"{ ""powers"": [ { ""id"": ""p"", ""name"": ""P"", ""usage"": ""AtWill"", ""action"": ""Standard"",
                ""range"": { ""kind"": ""Melee"", ""distance"": 1 }, ""attack"": { ""bonus"": 1, ""defense"": ""AC"" },
                ""hit"": [ { ""kind"": ""RollTable"", ""die"": 6, ""entries"": [ { ""min"": 1, ""max"": 4, ""steps"": [] } ] } ],
                ""source"": { ""file"": ""f"", ""heading"": ""h"" } } ] }"), "test");
            Assert.IsTrue(lib2.Errors.Any(e => e.Contains("result 5")), string.Join("\n", lib2.Errors));
        }

        [Test]
        public void MonsterFactory_UsesPrintedNumbers_D6()
        {
            var c = MonsterFactory.Create(Library.Monster("kobold-dragonshield"), "DS1");
            Assert.AreEqual(36, c.HitPoints.Maximum);
            Assert.AreEqual(18, c.HitPoints.BloodiedValue);
            Assert.AreEqual(18, c.Defense(DefenseKind.AC));
            Assert.AreEqual(13, c.Defense(DefenseKind.Reflex));
            Assert.AreEqual(4, c.InitiativeModifier);
            Assert.AreEqual(13, c.DexterityScore);
            Assert.AreEqual(5, c.Speed);
            Assert.AreEqual(CreatureSize.Small, c.Size);
            Assert.AreEqual("kobold-dragonshield", c.GroupKey);
            Assert.AreEqual(4, c.PowerDefinitions.Count);

            var t = MonsterFactory.Create(Library.Monster("kobold-tunneler"), "T1");
            Assert.IsTrue(t.IsMinion);
            Assert.AreEqual(1, t.HitPoints.Maximum);
        }

        [Test]
        public void SpecialShot_ThreePerEncounter_BackAfterShortRest()
        {
            var s = MonsterFactory.Create(Library.Monster("kobold-slinger"), "S1");
            Assert.IsTrue(s.Powers.TryUse("special-shot"));
            Assert.IsTrue(s.Powers.TryUse("special-shot"));
            Assert.IsTrue(s.Powers.TryUse("special-shot"));
            Assert.IsFalse(s.Powers.TryUse("special-shot"));
            Assert.IsTrue(s.Powers.TryUse("sling"));
            s.ShortRest();
            Assert.IsTrue(s.Powers.IsAvailable("special-shot"));
        }
    }

    // A level 1 fight with the starter content. Ref: Brief 05 §3.4.
    public class KoboldFightTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private static Combatant Fighter(BattleGrid g, int x, int y, bool shield = false)
        {
            var c = new Combatant("Fighter", new HitPoints(30, true, 9))
            {
                Side = "party",
                Level = 1,
                MainWeapon = Lib.Weapon("longsword"),
                Shield = shield ? Lib.Shield("heavy-shield") : null,
                BaseDefenses = new DefenseValues { AC = 17, Fortitude = 15, Reflex = 12, Will = 12 },
                InitiativeModifier = 30,
            };
            c.AbilityScores[Ability.Strength] = 16;
            foreach (var p in Lib.Powers.Where(p => p.Id.StartsWith("fighter-"))) c.PowerDefinitions.Add(p);
            g.Place(c, new GridPos(x, y));
            return c;
        }

        private static Combatant Kobold(string id, string instance, BattleGrid g, int x, int y)
        {
            var c = MonsterFactory.Create(Lib.Monster(id), instance);
            g.Place(c, new GridPos(x, y));
            return c;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string powerId, ScriptedRandomProvider rng,
            TestChoices choices = null, params Combatant[] targets)
        {
            var power = user.PowerDefinitions.First(p => p.Id == powerId);
            return PowerResolver.Resolve(g, user, power, targets, rng, choices ?? new TestChoices(), user.Id);
        }

        [Test]
        public void SlingerSpecialShot_DamageAndGluepot()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 0, 0);
            var s = Kobold("kobold-slinger", "S1", g, 8, 0);
            var rng = new ScriptedRandomProvider(15, 4, 5); // attack, 1d6, table
            var o = Use(g, s, "special-shot", rng, null, f);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(o.Targets[0].Hit);
            Assert.AreEqual(21, f.HitPoints.Current, o.ToString());
            Assert.IsTrue(f.Conditions.Has(Condition.Immobilized));
            StringAssert.Contains("Gluepot", o.ToString());
            Assert.AreEqual(0, rng.Remaining);
        }

        [Test]
        public void SlingerStinkpot_AttackPenaltyUntilSave()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 0, 0);
            var s = Kobold("kobold-slinger", "S1", g, 8, 0);
            Use(g, s, "special-shot", new ScriptedRandomProvider(15, 4, 1), null, f);
            Assert.AreEqual(-2, f.AttackRollModifier());
        }

        [Test]
        public void SlingerOutOfRange_Refused()
        {
            var g = new BattleGrid(30, 3);
            var f = Fighter(g, 0, 0);
            var s = Kobold("kobold-slinger", "S1", g, 25, 0);
            Assert.IsFalse(Use(g, s, "sling", new ScriptedRandomProvider(), null, f).Used);
        }

        [Test]
        public void Dragonshield_MarksEvenOnAMiss_MarkedFighterTakesPenalty()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 1, 1);
            var d = Kobold("kobold-dragonshield", "D1", g, 2, 1);
            var s = Kobold("kobold-slinger", "S1", g, 0, 1);
            var o = Use(g, d, "short-sword", new ScriptedRandomProvider(2), null, f);
            Assert.IsFalse(o.Targets[0].Hit);
            Assert.AreEqual("D1", f.MarkedBy);

            var cleave = Use(g, f, "fighter-cleave", new ScriptedRandomProvider(1), null, s);
            Assert.AreEqual(3 + 3 - 2, cleave.Targets[0].AttackBonus, "Str +3, longsword +3, marked −2");
            var cleave2 = Use(g, f, "fighter-cleave", new ScriptedRandomProvider(1), null, d);
            Assert.AreEqual(6, cleave2.Targets[0].AttackBonus, "no penalty against the marker");
        }

        [Test]
        public void DirtyTactics_MissDealsHalfAndSlows()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 1, 1);
            var d = Kobold("kobold-dragonshield", "D1", g, 2, 1);
            var o = Use(g, d, "dirty-tactics", new ScriptedRandomProvider(2, 3, 3), null, f);
            Assert.IsFalse(o.Targets[0].Hit);
            Assert.AreEqual(24, f.HitPoints.Current, "half of 2d6+7 = 13 is 6");
            Assert.IsTrue(f.Conditions.Has(Condition.Slowed));
            Assert.IsFalse(f.Conditions.Has(Condition.Immobilized));
        }

        [Test]
        public void Quickblade_ExtraDamagePerSquareShifted_D4()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var q = Kobold("kobold-quickblade", "Q1", g, 1, 5);
            var choices = new TestChoices
            {
                Shift = (m, d) => d == 1 ? G.Path((2, 5)) : G.Path((3, 5), (4, 5)),
            };
            Assert.IsTrue(Use(g, q, "shifty", new ScriptedRandomProvider(), choices).Used);
            Assert.IsTrue(Use(g, q, "fleet-feet", new ScriptedRandomProvider(), choices).Used);
            Assert.AreEqual(new GridPos(4, 5), g.PositionOf(q));
            Assert.AreEqual(3, q.SquaresShiftedThisTurn);
            Use(g, q, "short-sword", new ScriptedRandomProvider(15, 2), null, f);
            Assert.AreEqual(30 - (2 + 3 + 6), f.HitPoints.Current);
        }

        [Test]
        public void Cleave_HitsTargetAndAnAdjacentEnemy_MinionDies()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var d = Kobold("kobold-dragonshield", "D1", g, 6, 5);
            var t = Kobold("kobold-tunneler", "T1", g, 4, 5);
            var o = Use(g, f, "fighter-cleave", new ScriptedRandomProvider(15, 5), null, d);
            Assert.IsTrue(o.Targets[0].Hit, o.ToString());
            Assert.AreEqual(36 - 8, d.HitPoints.Current);
            Assert.AreEqual(LifeState.Dead, t.HitPoints.State);
        }

        [Test]
        public void ReapingStrike_MissDealsHalfStrength_NotToMinions()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var d = Kobold("kobold-dragonshield", "D1", g, 6, 5);
            Use(g, f, "fighter-reaping-strike", new ScriptedRandomProvider(2), null, d);
            Assert.AreEqual(35, d.HitPoints.Current, "half of Str +3 is 1");
            f.WieldingTwoHanded = true;
            Use(g, f, "fighter-reaping-strike", new ScriptedRandomProvider(2), null, d);
            Assert.AreEqual(32, d.HitPoints.Current, "two-handed: full Str mod");

            var t = Kobold("kobold-tunneler", "T1", g, 4, 5);
            Use(g, f, "fighter-reaping-strike", new ScriptedRandomProvider(2), null, t);
            Assert.AreEqual(LifeState.Conscious, t.HitPoints.State, "a missed attack never damages a minion");
        }

        [Test]
        public void SureStrike_PlusTwo_NoStrengthDamage()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var d = Kobold("kobold-dragonshield", "D1", g, 6, 5);
            var o = Use(g, f, "fighter-sure-strike", new ScriptedRandomProvider(20, 8), null, d);
            Assert.AreEqual(8, o.Targets[0].AttackBonus);
            Assert.AreEqual(AttackOutcome.CriticalHit, o.Targets[0].Roll.Value.Outcome);
            Assert.AreEqual(36 - 8, d.HitPoints.Current, "a critical hit maximizes 1d8");
        }

        [Test]
        public void TideOfIron_NeedsShield_PushesAndFollows()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var d = Kobold("kobold-dragonshield", "D1", g, 6, 5);
            Assert.IsFalse(Use(g, f, "fighter-tide-of-iron", new ScriptedRandomProvider(), null, d).Used);

            f.Shield = Lib.Shield("heavy-shield");
            var choices = new TestChoices { Forced = (t, k, n) => G.Path((7, 5)) };
            var o = Use(g, f, "fighter-tide-of-iron", new ScriptedRandomProvider(15, 4), choices, d);
            Assert.IsTrue(o.Targets[0].Hit, o.ToString());
            Assert.AreEqual(new GridPos(7, 5), g.PositionOf(d));
            Assert.AreEqual(new GridPos(6, 5), g.PositionOf(f), "shifted into the vacated square");
        }

        [Test]
        public void NarrowEscape_OfferedWhenACloseAttackTargetsTheTunneler_D7()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var t = Kobold("kobold-tunneler", "T1", g, 6, 5);
            var burst = new PowerDefinition
            {
                Id = "test-burst", Name = "Test Burst", Usage = PowerUsage.AtWill, Action = PowerAction.Standard,
                Range = new RangeDefinition { Kind = RangeKind.CloseBurst, Size = 1 },
                Target = new TargetDefinition { Kind = TargetKind.EachEnemy },
                Attack = new AttackDefinition { Ability = Ability.Strength, Defense = DefenseKind.Reflex },
            };
            var o = PowerResolver.Resolve(g, f, burst, new[] { t }, new ScriptedRandomProvider(2), new TestChoices(), f.Id);
            Assert.AreEqual(1, o.Triggers.Count);
            Assert.AreEqual("narrow-escape", o.Triggers[0].Power.Id);
        }

        [Test]
        public void DragonshieldTactics_ShiftAwayTriggersAShiftAfter_D7()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var d = Kobold("kobold-dragonshield", "D1", g, 6, 5);
            var e = new Encounter(new[] { f, d }, new SeededRandomProvider(7)) { Grid = g };
            e.Start();
            e.BeginTurn();
            Assert.AreEqual(f, e.Active);
            var move = e.Move(G.Path((4, 5)), MoveMode.Shift);
            Assert.IsTrue(move.Legal, move.ToString());
            Assert.AreEqual(1, f.SquaresShiftedThisTurn);
            var offer = move.Triggers.Single();
            Assert.AreEqual("dragonshield-tactics", offer.Power.Id);

            var use = e.UseTriggeredPower(offer, null, new TestChoices { Shift = (m, n) => G.Path((5, 5)) });
            Assert.IsTrue(use.Used, use.Reason);
            Assert.AreEqual(new GridPos(5, 5), g.PositionOf(d));
            Assert.IsFalse(d.ImmediateActionAvailable);
        }

        [Test]
        public void EncounterUsePower_SpendsActionAndUse()
        {
            var g = new BattleGrid(12, 12);
            var f = Fighter(g, 5, 5);
            var d = Kobold("kobold-dragonshield", "D1", g, 6, 5);
            var e = new Encounter(new[] { f, d }, new SeededRandomProvider(3)) { Grid = g };
            e.Start();
            e.BeginTurn();
            var o = e.UsePower(f.PowerDefinition("fighter-sure-strike"), new[] { d });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsFalse(e.UsePower(f.PowerDefinition("fighter-cleave"), new[] { d }).Used, "standard action spent");
            e.EndTurn();
            e.BeginTurn();
            Assert.AreEqual(d, e.Active);
            Assert.IsTrue(e.UsePower(d.PowerDefinition("dirty-tactics"), new[] { f }).Used);
            Assert.IsFalse(d.Powers.IsAvailable("dirty-tactics"), "encounter power expended");
        }
    }
}
