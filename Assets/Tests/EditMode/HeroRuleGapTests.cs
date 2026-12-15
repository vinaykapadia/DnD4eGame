using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// Small hero rule gaps: tiefling Fire Resistance, elf Group Awareness, thieves' tools.
    /// Refs: Docs/RulesCorpus/04_character_creation_and_classes/01a_races.md "Tiefling (HOFK p. 270)", "Elf (HOFL p. 260)";
    /// 06_equipment_and_magic_items/01_mundane_equipment.md "Gear Descriptions (PHB p. 221)" Thieves' Tools;
    /// 01_core_mechanics_and_skills.md "Thievery (RC pp. 155–156)".
    /// </summary>
    public class HeroRuleGapTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class Fixed : IRandomProvider
        {
            private readonly int _v;
            public Fixed(int v) { _v = v; }
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _v));
        }

        // ---- Tiefling Fire Resistance: fire resistance 5 + one-half level.

        [Test]
        public void Tiefling_HasFireResistanceOfFivePlusHalfLevel()
        {
            var warlock = Lib.Hero("example-warlock");
            Assert.That(warlock.Race, Is.EqualTo("tiefling"));
            var c = HeroFactory.Create(warlock, Lib);
            Assert.That(c.Traits.ResistanceAgainst(DamageTypes.Fire), Is.EqualTo(5));
            Assert.That(c.Traits.ResistanceAgainst(DamageTypes.Cold), Is.EqualTo(0));
            var tenth = warlock.At(1);
            tenth.Level = 10; // only the number matters here
            var high = HeroFactory.Create(tenth, Lib);
            Assert.That(high.Traits.ResistanceAgainst(DamageTypes.Fire), Is.EqualTo(10), "5 + 10/2");
        }

        [Test]
        public void Tiefling_TakesFireDamageReducedAndOtherDamageInFull()
        {
            var c = HeroFactory.Create(Lib.Hero("example-warlock"), Lib);
            int hp = c.HitPoints.Current;
            c.TakeDamage(new DamageInstance(8, DamageTypes.Fire));
            Assert.That(hp - c.HitPoints.Current, Is.EqualTo(3), "8 fire - resist 5");
            hp = c.HitPoints.Current;
            c.TakeDamage(new DamageInstance(3, DamageTypes.Fire));
            Assert.That(hp - c.HitPoints.Current, Is.EqualTo(0));
            c.TakeDamage(new DamageInstance(4, DamageTypes.Cold));
            Assert.That(hp - c.HitPoints.Current, Is.EqualTo(4));
        }

        [Test]
        public void NonTiefling_HasNoFireResistance()
        {
            var c = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            Assert.That(c.Traits.ResistanceAgainst(DamageTypes.Fire), Is.EqualTo(0));
        }

        // ---- Elf Group Awareness: non-elf allies within 5 squares get +1 Perception.

        private static ExplorationSession Session(params string[] ids) =>
            new ExplorationSession(Lib, "kobold-warren", ids.Select(i => Lib.Hero(i)).ToList(), new Fixed(10));

        private static void Put(ExplorationSession s, PartyMember pm, GridPos at)
        {
            s.Grid.Remove(pm.Creature);
            s.Grid.Place(pm.Creature, at);
        }

        [Test]
        public void GroupAwareness_GivesNonElvesWithinFiveSquaresPlusOne()
        {
            var s = Session("example-ranger", "example-fighter", "example-rogue");
            var elf = s.Party[0]; var human = s.Party[1]; var halfling = s.Party[2];
            var origin = s.Grid.PositionOf(elf.Creature);
            Put(s, human, origin.Offset(5, 0));
            Put(s, halfling, origin.Offset(6, 0));
            int baseHuman = SkillChecks.HeroSkill(human.Sheet, "perception");
            int baseHalfling = SkillChecks.HeroSkill(halfling.Sheet, "perception");
            Assert.That(human.Skill("perception"), Is.EqualTo(baseHuman + 1), "5 squares away");
            Assert.That(human.PassivePerception, Is.EqualTo(10 + baseHuman + 1));
            Assert.That(halfling.Skill("perception"), Is.EqualTo(baseHalfling), "6 squares away");
            Assert.That(elf.Skill("perception"), Is.EqualTo(SkillChecks.HeroSkill(elf.Sheet, "perception")), "an elf gets nothing from its own trait");
            Assert.That(human.Skill("stealth"), Is.EqualTo(SkillChecks.HeroSkill(human.Sheet, "stealth")), "Perception only");
        }

        [Test]
        public void GroupAwareness_NotFromAnElfThatIsDown_AndElvesDontStack()
        {
            var s = Session("example-ranger", "example-fighter");
            var elf = s.Party[0]; var human = s.Party[1];
            Put(s, human, s.Grid.PositionOf(elf.Creature).Offset(1, 0));
            int baseHuman = SkillChecks.HeroSkill(human.Sheet, "perception");
            Assert.That(human.Skill("perception"), Is.EqualTo(baseHuman + 1));
            elf.Creature.HitPoints.TakeDamage(elf.Creature.HitPoints.Current + 10);
            Assert.That(elf.IsUp, Is.False);
            Assert.That(human.Skill("perception"), Is.EqualTo(baseHuman));
        }

        // ---- Thieves' tools: +2 to Thievery checks to open a lock or disable a trap.

        [Test]
        public void ThievesTools_AddTwoToOpeningALock()
        {
            var rogue = Lib.Hero("example-rogue");
            Assert.That(rogue.Gear, Does.Contain("thieves-tools"));
            var with = CharacterSheet.Compute(rogue, Lib);
            Assert.That(with.SkillUseBonus("thievery", "open-lock"), Is.EqualTo(2));
            Assert.That(with.SkillUseBonus("thievery", "disable-trap"), Is.EqualTo(2));
            Assert.That(with.SkillUseBonus("thievery", "pick-pocket"), Is.EqualTo(0));
            Assert.That(with.SkillUseBonus("stealth", "open-lock"), Is.EqualTo(0));
            var bare = rogue.At(1);
            bare.Gear = new List<string>();
            Assert.That(CharacterSheet.Compute(bare, Lib).SkillUseBonus("thievery", "open-lock"), Is.EqualTo(0));
            Assert.That(CharacterRules.Validate(rogue, Lib), Is.Empty);
            Assert.That(with.GoldSpent, Is.LessThanOrEqualTo(CharacterRules.StartingGold));
        }

        [Test]
        public void ThievesTools_ChangeTheOutcomeOfPickingALock()
        {
            // The same roll opens the lock with the tools and fails without them.
            foreach (bool tools in new[] { true, false })
            {
                var rogue = Lib.Hero("example-rogue").At(1);
                rogue.Gear = tools ? new List<string> { "thieves-tools" } : new List<string>();
                var s = new ExplorationSession(Lib, "kobold-warren", new List<CharacterBuild> { rogue }, new Fixed(10));
                var pm = s.Party[0];
                var door = s.Doors.First(d => d.Locked);
                int mod = pm.Skill("thievery");
                // Put the DC so that 10 + mod misses it by exactly 1 without tools.
                int? savedDc = door.Definition.LockDc;
                door.Definition.LockDc = 10 + mod + 1;
                var spot = new[] { new GridPos(door.Position.X + 1, door.Position.Y), new GridPos(door.Position.X - 1, door.Position.Y),
                                   new GridPos(door.Position.X, door.Position.Y + 1), new GridPos(door.Position.X, door.Position.Y - 1) }
                    .First(p => s.Grid.InBounds(p) && !s.Grid[p].Blocking);
                s.Grid.Remove(pm.Creature);
                s.Grid.Place(pm.Creature, spot);
                try
                {
                    var r = s.PickLock(door, pm);
                    Assert.That(r.Success, Is.EqualTo(tools), r.Text);
                }
                finally { door.Definition.LockDc = savedDc; } // the level definition is shared by every test
            }
        }

        [Test]
        public void UnknownGear_IsAProblem()
        {
            var b = Lib.Hero("example-rogue").At(1);
            b.Gear = new List<string> { "bag-of-nothing" };
            Assert.That(CharacterRules.Validate(b, Lib), Has.Some.Contain("Unknown gear"));
        }
    }
}
