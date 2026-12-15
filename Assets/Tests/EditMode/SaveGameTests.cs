using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using DnD4e.Data;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>Saving and loading the whole game between fights (no corpus rule: this is game plumbing).</summary>
    public class SaveGameTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;
        private const string Level = "kobold-warren";

        private sealed class Fixed : IRandomProvider
        {
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, 10));
        }

        private static ExplorationSession New(params string[] heroes) =>
            new ExplorationSession(Lib, Level, (heroes.Length == 0 ? new[] { "example-fighter", "example-cleric", "example-rogue", "example-wizard" } : heroes)
                .Select(id => Lib.Hero(id)).ToList(), new Fixed());

        /// <summary>Saves, writes to JSON text and back, and loads: what the game does through a slot.</summary>
        private static ExplorationSession RoundTrip(ExplorationSession s)
        {
            var text = GameSaveFile.Serialize(s.Capture());
            return ExplorationSession.FromSave(Lib, GameSaveFile.Parse(text), new Fixed());
        }

        private static PartyMember Hero(ExplorationSession s, string id) => s.Party.Single(p => p.Build.Id == id);

        [Test]
        public void RoundTrip_KeepsTimeXpPositionsAndHitPoints()
        {
            var s = New();
            s.Tick(30);
            s.Progress.Award(40, 1);
            var cleric = Hero(s, "example-cleric").Creature;
            cleric.HitPoints.TakeDamage(5);
            cleric.HitPoints.GainTemporary(3);
            s.Grid.Place(cleric, new GridPos(6, 20));

            var loaded = RoundTrip(s);

            Assert.That(loaded.Level.Id, Is.EqualTo(Level));
            Assert.That(loaded.Clock.Seconds, Is.EqualTo(s.Clock.Seconds));
            Assert.That(loaded.Progress.Xp, Is.EqualTo(s.Progress.Xp));
            Assert.That(loaded.Progress.Level, Is.EqualTo(s.Progress.Level));
            var back = Hero(loaded, "example-cleric").Creature;
            Assert.That(back.HitPoints.Current, Is.EqualTo(cleric.HitPoints.Current));
            Assert.That(back.HitPoints.Temporary, Is.EqualTo(3));
            Assert.That(back.HitPoints.SurgesRemaining, Is.EqualTo(cleric.HitPoints.SurgesRemaining));
            Assert.That(loaded.Grid.PositionOf(back), Is.EqualTo(new GridPos(6, 20)));
            foreach (var p in s.Party)
                Assert.That(loaded.Grid.PositionOf(Hero(loaded, p.Build.Id).Creature), Is.EqualTo(s.Grid.PositionOf(p.Creature)), p.Build.Id);
        }

        [Test]
        public void RoundTrip_KeepsSpentPowersSurgesAndActionPoints()
        {
            var s = New();
            var fighter = Hero(s, "example-fighter").Creature;
            var spent = fighter.PowerDefinitions.First(p => p.Usage == PowerUsage.Encounter || p.Usage == PowerUsage.Daily);
            Assert.That(fighter.Powers.TryUse(spent.Id), Is.True);
            fighter.HitPoints.SpendSurgeOnly();
            fighter.ActionPoints.Count = 2;

            var back = Hero(RoundTrip(s), "example-fighter").Creature;

            Assert.That(back.Powers.IsAvailable(spent.Id), Is.False, spent.Id);
            Assert.That(back.HitPoints.SurgesRemaining, Is.EqualTo(fighter.HitPoints.SurgesRemaining));
            Assert.That(back.ActionPoints.Count, Is.EqualTo(2));
            var other = back.PowerDefinitions.First(p => p.Usage == PowerUsage.AtWill);
            Assert.That(back.Powers.IsAvailable(other.Id), Is.True);
        }

        [Test]
        public void RoundTrip_KeepsLevelledHeroesAndGear()
        {
            var party = new List<CharacterBuild>
            {
                LevelRules.AutoLevel(Lib.Hero("example-rogue"), 3, Lib),
                LevelRules.AutoLevel(Lib.Hero("example-wizard"), 3, Lib),
            };
            var s = new ExplorationSession(Lib, Level, party, new Fixed());
            var loaded = RoundTrip(s);

            Assert.That(loaded.Progress.Level, Is.EqualTo(3));
            var rogue = Hero(loaded, "example-rogue");
            Assert.That(rogue.Build.Level, Is.EqualTo(3));
            Assert.That(rogue.Build.Gear, Is.EqualTo(Lib.Hero("example-rogue").Gear));
            Assert.That(rogue.Build.Levels.Count, Is.EqualTo(2));
            Assert.That(rogue.Sheet.HitPoints.Total, Is.EqualTo(Hero(s, "example-rogue").Sheet.HitPoints.Total));
            Assert.That(rogue.SkillFor("thievery", "open-lock"), Is.EqualTo(Hero(s, "example-rogue").SkillFor("thievery", "open-lock")));
        }

        [Test]
        public void RoundTrip_KeepsDoorsAndWhatMonstersKnow()
        {
            var s = New();
            var door = s.Doors.First(d => !d.Secret && !d.Open);
            door.Open = true;
            door.ForceAttempts = 2;
            var group = s.Groups.First();
            group.Aware = true;
            group.ApproachChecked = true;
            s.Knowledge["kobold-quickblade"] = 1;

            var loaded = RoundTrip(s);

            var back = loaded.Doors.Single(d => d.Definition.Id == door.Definition.Id);
            Assert.That(back.Open, Is.True);
            Assert.That(back.ForceAttempts, Is.EqualTo(2));
            Assert.That(loaded.Grid[back.Position].Blocking, Is.False, "an open door is no wall");
            var g = loaded.Groups.Single(x => x.Definition.Id == group.Definition.Id);
            Assert.That(g.Aware, Is.True);
            Assert.That(g.ApproachChecked, Is.True);
            Assert.That(loaded.Knowledge["kobold-quickblade"], Is.EqualTo(1));
        }

        [Test]
        public void RoundTrip_KeepsAFoundSecretDoor()
        {
            var s = New();
            var secret = s.Doors.First(d => d.Secret);
            secret.Found = true;
            var back = RoundTrip(s).Doors.Single(d => d.Definition.Id == secret.Definition.Id);
            Assert.That(back.Found, Is.True);
            Assert.That(back.Visible, Is.True);
        }

        [Test]
        public void RoundTrip_KeepsDefeatedMonstersGoneAndHurtOnesHurt()
        {
            var s = New();
            var group = s.Groups.First(g => g.Members.Count >= 2);
            var gone = group.Members[0];
            var hurt = group.Members[1];
            group.Members.Remove(gone);
            s.Grid.Remove(gone);
            hurt.HitPoints.TakeDamage(3);

            var loaded = RoundTrip(s);

            var g = loaded.Groups.Single(x => x.Definition.Id == group.Definition.Id);
            Assert.That(g.Members.Count, Is.EqualTo(group.Members.Count));
            Assert.That(g.Members.Any(m => m.Id == gone.Id), Is.False);
            var back = g.Members.Single(m => m.Id == hurt.Id);
            Assert.That(back.HitPoints.Current, Is.EqualTo(hurt.HitPoints.Current));
            Assert.That(loaded.Grid.PositionOf(back), Is.EqualTo(s.Grid.PositionOf(hurt)));
        }

        [Test]
        public void RoundTrip_AFallenHeroStaysDownAndOffTheBoard()
        {
            var s = New();
            var wizard = Hero(s, "example-wizard").Creature;
            wizard.HitPoints.TakeDamage(500);
            s.Grid.Remove(wizard);

            var back = Hero(RoundTrip(s), "example-wizard");

            Assert.That(back.IsDead, Is.True);
            Assert.That(back.Creature.HitPoints.State, Is.EqualTo(LifeState.Dead));
        }

        [Test]
        public void RoundTrip_ADyingHeroStillNeedsHelp()
        {
            var s = New();
            var cleric = Hero(s, "example-cleric").Creature;
            cleric.HitPoints.TakeDamage(cleric.HitPoints.Current);
            Assume.That(cleric.HitPoints.State, Is.EqualTo(LifeState.Dying));

            var back = Hero(RoundTrip(s), "example-cleric").Creature;

            Assert.That(back.HitPoints.State, Is.EqualTo(LifeState.Dying));
            Assert.That(back.HitPoints.Current, Is.EqualTo(cleric.HitPoints.Current));
        }

        [Test]
        public void RoundTrip_ASavedLoadSavesTheSameThing()
        {
            var s = New();
            s.Tick(12);
            s.Groups[0].Aware = true;
            var once = GameSaveFile.Serialize(s.Capture());
            var twice = GameSaveFile.Serialize(RoundTrip(s).Capture());
            Assert.That(twice, Is.EqualTo(once));
        }

        [Test]
        public void ExtraWeaponsPickedUpComeBack()
        {
            var s = New("example-fighter");
            var weapon = Lib.Weapon("dagger");
            var fighter = s.Party[0].Creature;
            fighter.Stowed.Add(weapon);
            var before = fighter.Stowed.Count;

            var back = RoundTrip(s).Party[0].Creature;

            Assert.That(back.Stowed.Count, Is.EqualTo(before));
        }

        [Test]
        public void GroundItemsComeBack()
        {
            var s = New();
            var weapon = Lib.Weapon("dagger");
            s.Grid.Items.Add(new GroundItem(weapon, new GridPos(8, 12)));
            var loaded = RoundTrip(s);
            Assert.That(loaded.Grid.Items.Any(i => i.Position == new GridPos(8, 12) && i.Weapon.Id == weapon.Id), Is.True);
        }

        [Test]
        public void CannotSaveWhileFighting()
        {
            var s = New();
            Assert.That(s.MoveTo(new GridPos(4, 16)), Is.True);
            for (int i = 0; i < 200 && s.IsMoving; i++) s.Step();
            Assert.That(s.WhyCannotSave(), Is.Null);
            var den = s.Groups.Single(g => g.Definition.Id == "den-sleepers");
            s.Open(s.DoorAt(new GridPos(5, 15)) ?? throw new InvalidOperationException("no den door"));
            Assert.That(s.AttackFirst(den), Is.True);
            s.BeginFight();
            Assert.That(s.WhyCannotSave(), Is.Not.Null);
            Assert.Throws<InvalidOperationException>(() => s.Capture());
        }

        [Test]
        public void DamagedOrEmptyOrNewerSaves_AreRefusedWithAPlainMessage()
        {
            Assert.Throws<FormatException>(() => GameSaveFile.Parse("{ not json"));
            Assert.Throws<FormatException>(() => GameSaveFile.Parse(""));
            Assert.Throws<FormatException>(() => GameSaveFile.Parse("{}"));
            var save = New().Capture();
            save.Version = GameSave.CurrentVersion + 1;
            Assert.Throws<InvalidOperationException>(() => ExplorationSession.FromSave(Lib, save, new Fixed()));
        }

        [Test]
        public void ASaveFromChangedContent_LoadsAsFarAsItCan()
        {
            var save = New().Capture();
            save.Groups.Add(new GroupSave { Id = "no-such-group" });
            save.Doors.Add(new DoorSave { Id = "no-such-door" });
            save.Items.Add(new ItemSave { Weapon = "no-such-weapon" });
            save.Heroes[0].Powers.Add(new PowerStateSave { Id = "no-such-power", Expended = true });
            save.Heroes[0].Diseases.Add(new DiseaseSave { Id = "no-such-disease" });
            Assert.DoesNotThrow(() => ExplorationSession.FromSave(Lib, save, new Fixed()));
        }

        [Test]
        public void SummaryNamesTheLevelTimeAndParty()
        {
            var text = New("example-fighter", "example-cleric").Capture().Summary();
            Assert.That(text, Does.Contain("Kobold Warren"));
            Assert.That(text, Does.Contain("Day 1"));
            Assert.That(text, Does.Contain("level 1"));
        }
    }
}
