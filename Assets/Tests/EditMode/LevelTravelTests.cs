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
    /// <summary>Travelling between exploration levels (game plumbing, no corpus rule): exits, entrances and what each level remembers.</summary>
    public class LevelTravelTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class Fixed : IRandomProvider
        {
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, 10));
        }

        private static ExplorationSession New(string level = "kobold-warren") =>
            new ExplorationSession(Lib, level, new[] { "example-fighter", "example-cleric", "example-rogue", "example-wizard" }.Select(i => Lib.Hero(i)).ToList(), new Fixed());

        private static PartyMember Hero(ExplorationSession s, string id) => s.Party.Single(p => p.Build.Id == id);

        /// <summary>Walks the lead hero (the fighter) onto the first square of the named exit.</summary>
        private static ExitDefinition StandInExit(ExplorationSession s, string exitId)
        {
            var exit = s.Level.Exits.Single(x => x.Id == exitId);
            s.Grid.Place(s.Party[0].Creature, new GridPos(exit.Area.X, exit.Area.Y));
            return exit;
        }

        [Test]
        public void TestLevelsAreLinkedBothWays()
        {
            Assert.That(Lib.Errors, Is.Empty, string.Join("\n", Lib.Errors));
            foreach (var l in Lib.Levels.Where(l => l.Exits.Count > 0))
                foreach (var x in l.Exits)
                    Assert.That(Lib.Level(x.To).Exits.Any(back => back.To == l.Id), Is.True, $"{l.Id} -> {x.To} has no way back");
        }

        [Test]
        public void ExitHere_NeedsTheLeadHeroInTheExit()
        {
            var s = New();
            Assert.That(s.ExitHere(), Is.Null);
            var exit = StandInExit(s, "to-road");
            Assert.That(s.ExitHere(), Is.SameAs(exit));
            Assert.That(s.WhyCannotTravel(exit), Is.Null);
            s.Grid.Place(s.Party[0].Creature, new GridPos(3, 20));
            Assert.That(s.WhyCannotTravel(exit), Is.Not.Null);
            Assert.Throws<InvalidOperationException>(() => s.Travel(exit));
        }

        [Test]
        public void Travel_CarriesPartyClockAndXp_AndArrivesOnTheEntrance()
        {
            var s = New();
            s.Tick(30);
            s.Progress.Award(40, 1);
            var cleric = Hero(s, "example-cleric").Creature;
            cleric.HitPoints.TakeDamage(5);
            var exit = StandInExit(s, "to-road");

            var road = s.Travel(exit);

            Assert.That(road.Level.Id, Is.EqualTo("forest-road"));
            Assert.That(road.Clock.Seconds, Is.EqualTo(s.Clock.Seconds));
            Assert.That(road.Progress.Xp, Is.EqualTo(s.Progress.Xp));
            Assert.That(Hero(road, "example-cleric").Creature.HitPoints.Current, Is.EqualTo(cleric.HitPoints.Current));
            var entrance = road.Level.Entrances.Single(e => e.Id == "cave-mouth").Start;
            for (int i = 0; i < road.Party.Count; i++)
                Assert.That(road.Grid.PositionOf(road.Party[i].Creature), Is.EqualTo(new GridPos(entrance[i].X, entrance[i].Y)), road.Party[i].Build.Id);
            Assert.That(road.Groups.Count, Is.EqualTo(road.Level.Groups.Count));
            Assert.That(road.Log.Any(l => l.Contains("Forest Road")), Is.True);
        }

        [Test]
        public void Travel_WithoutAnEntranceUsesTheStartSquares()
        {
            var s = New("forest-road");
            var exit = StandInExit(s, "to-warren");
            var warren = s.Travel(exit);
            for (int i = 0; i < warren.Party.Count; i++)
            {
                var st = warren.Level.Start[i];
                Assert.That(warren.Grid.PositionOf(warren.Party[i].Creature), Is.EqualTo(new GridPos(st.X, st.Y)));
            }
        }

        [Test]
        public void ReturningFindsTheLevelAsItWasLeft()
        {
            var s = New();
            var door = s.Doors.First(d => !d.Secret && !d.Open);
            door.Open = true;
            var group = s.Groups.First();
            var gone = group.Members[0];
            group.Members.Remove(gone);
            s.Grid.Remove(gone);
            int left = group.Members.Count;

            var road = s.Travel(StandInExit(s, "to-road"));
            Assert.That(road.VisitedLevels, Is.EquivalentTo(new[] { "kobold-warren" }));
            var back = road.Travel(StandInExit(road, "to-warren"));

            Assert.That(back.Level.Id, Is.EqualTo("kobold-warren"));
            Assert.That(back.Doors.Single(d => d.Definition.Id == door.Definition.Id).Open, Is.True);
            Assert.That(back.Groups.Single(g => g.Definition.Id == group.Definition.Id).Members.Count, Is.EqualTo(left));
            Assert.That(back.VisitedLevels, Is.EquivalentTo(new[] { "forest-road" }));
        }

        [Test]
        public void ADefeatedGroupStaysDefeated_AndTheOtherLevelStaysUntouched()
        {
            var s = New("forest-road");
            var patrol = s.Groups.Single(g => g.Definition.Id == "road-patrol");
            foreach (var m in patrol.Members.ToList()) { patrol.Members.Remove(m); s.Grid.Remove(m); }
            var camp = s.Travel(StandInExit(s, "to-camp"));
            Assert.That(camp.Level.Id, Is.EqualTo("bandit-camp"));
            Assert.That(camp.Groups.All(g => !g.Defeated), Is.True);
            var back = camp.Travel(StandInExit(camp, "to-road"));
            Assert.That(back.Groups.Single(g => g.Definition.Id == "road-patrol").Defeated, Is.True);
            Assert.That(back.Groups.Single(g => g.Definition.Id == "brush-ambush").Defeated, Is.False);
            var entrance = back.Level.Entrances.Single(e => e.Id == "camp-track").Start;
            Assert.That(back.Grid.PositionOf(back.Party[0].Creature), Is.EqualTo(new GridPos(entrance[0].X, entrance[0].Y)));
        }

        [Test]
        public void SavingAfterTravel_KeepsTheLevelsLeftBehind()
        {
            var s = New();
            var door = s.Doors.First(d => !d.Secret && !d.Open);
            door.Open = true;
            var road = s.Travel(StandInExit(s, "to-road"));
            Hero(road, "example-rogue").Creature.HitPoints.TakeDamage(4);

            var loaded = ExplorationSession.FromSave(Lib, GameSaveFile.Parse(GameSaveFile.Serialize(road.Capture())), new Fixed());

            Assert.That(loaded.Level.Id, Is.EqualTo("forest-road"));
            Assert.That(loaded.VisitedLevels, Is.EquivalentTo(new[] { "kobold-warren" }));
            Assert.That(Hero(loaded, "example-rogue").Creature.HitPoints.Current, Is.EqualTo(Hero(road, "example-rogue").Creature.HitPoints.Current));
            var back = loaded.Travel(StandInExit(loaded, "to-warren"));
            Assert.That(back.Doors.Single(d => d.Definition.Id == door.Definition.Id).Open, Is.True);
        }

        [Test]
        public void AnOldSaveWithoutLevelsStillLoads()
        {
            var save = New().Capture();
            save.Levels = null;
            var loaded = ExplorationSession.FromSave(Lib, GameSaveFile.Parse(GameSaveFile.Serialize(save)), new Fixed());
            Assert.That(loaded.VisitedLevels, Is.Empty);
        }
    }
}
