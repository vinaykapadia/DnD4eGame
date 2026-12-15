using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Exploration
{
    /// <summary>Saving and loading a game in exploration (see <see cref="GameSave"/> for what is kept).</summary>
    public sealed partial class ExplorationSession
    {
        /// <summary>Why the game can't be saved now, or null. Saving waits for the fight to end so a save never holds half a combat.</summary>
        public string WhyCannotSave() =>
            State == ExplorationState.Combat ? "not while fighting"
            : State == ExplorationState.Defeated ? "the party has fallen"
            : null;

        /// <summary>Takes the game as it stands. Throws if <see cref="WhyCannotSave"/> says no.</summary>
        public GameSave Capture()
        {
            var why = WhyCannotSave();
            if (why != null) throw new InvalidOperationException("Can't save: " + why + ".");
            var save = new GameSave
            {
                LevelId = Level.Id,
                LevelName = Level.Name,
                ClockSeconds = Clock.Seconds,
                PartyLevel = Progress.Level,
                Xp = Progress.Xp,
                EncountersSinceExtendedRest = EncountersSinceExtendedRest,
                EncounterOpenUntil = _encounterOpenUntil,
                LastExtendedRestStart = _lastExtendedRestStart,
                Sneaking = Sneaking,
                Knowledge = new Dictionary<string, int>(Knowledge),
                KnowledgeChecked = _knowledgeChecked.OrderBy(k => k, StringComparer.Ordinal).ToList(),
            };
            foreach (var p in Party)
            {
                var c = CaptureCreature(p.Creature);
                c.Build = p.Build;
                var fresh = HeroFactory.Create(p.Build, _library, Scenario.PartySide);
                var extra = fresh.Stowed.Select(w => w.Id).ToList();
                foreach (var w in p.Creature.Stowed)
                    if (!extra.Remove(w.Id)) c.ExtraWeapons.Add(w.Id);
                save.Heroes.Add(c);
            }
            foreach (var g in Groups)
            {
                var gs = new GroupSave
                {
                    Id = g.Definition.Id, Aware = g.Aware, Hidden = g.Hidden, ApproachChecked = g.ApproachChecked,
                    PartyUnheard = g.PartyUnheard, AmbushResult = g.AmbushResult,
                    SpottedBy = g.SpottedBy.Select(c => c.Id).OrderBy(i => i, StringComparer.Ordinal).ToList(),
                };
                foreach (var m in g.Members) gs.Members.Add(CaptureCreature(m));
                save.Groups.Add(gs);
            }
            foreach (var d in Doors)
                save.Doors.Add(new DoorSave { Id = d.Definition.Id, Open = d.Open, Locked = d.Locked, Found = d.Found, ForceAttempts = d.ForceAttempts });
            foreach (var item in Grid.Items)
                save.Items.Add(new ItemSave { Weapon = item.Weapon.Id, X = item.Position.X, Y = item.Position.Y });
            return save;
        }

        private CreatureSave CaptureCreature(Combatant c)
        {
            var hp = c.HitPoints;
            var s = new CreatureSave
            {
                Id = c.Id, HitPoints = hp.Current, TemporaryHitPoints = hp.Temporary, Surges = hp.SurgesRemaining,
                DeathSaveFailures = hp.DeathSaveFailures, Stabilized = hp.IsStabilized, State = hp.State,
                ActionPoints = c.ActionPoints.Count, SecondWindUsed = c.SecondWindUsed, SavageDemiseUsed = c.SavageDemiseUsed,
                BloodiedRechargeDone = c.BloodiedRechargeDone, ReactiveSaveUsed = c.ReactiveSaveUsed,
                GroupsUsed = c.Powers.SaveGroupsUsed(),
            };
            if (Grid.IsPlaced(c))
            {
                var pos = Grid.PositionOf(c);
                s.Placed = true;
                s.X = pos.X;
                s.Y = pos.Y;
            }
            foreach (var (id, expended, used) in c.Powers.SaveStates())
                if (expended || used > 0) s.Powers.Add(new PowerStateSave { Id = id, Expended = expended, Used = used });
            foreach (var d in c.Diseases) s.Diseases.Add(new DiseaseSave { Id = d.Definition.Id, Stage = d.Stage });
            return s;
        }

        /// <summary>
        /// Rebuilds a session from a save: the level and party are made fresh, then each creature, door and group is put back as
        /// it was. A save from changed content loads as far as it can (unknown monsters, doors, powers and weapons are skipped).
        /// </summary>
        public static ExplorationSession FromSave(ContentLibrary library, GameSave save, IRandomProvider random)
        {
            if (library == null) throw new ArgumentNullException(nameof(library));
            if (save == null) throw new ArgumentNullException(nameof(save));
            if (save.Version > GameSave.CurrentVersion) throw new InvalidOperationException($"This save is from a newer version of the game (format {save.Version}).");
            if (save.Heroes == null || save.Heroes.Count == 0 || save.Heroes.Any(h => h.Build == null)) throw new InvalidOperationException("The save has no party.");
            var builds = save.Heroes.Select(h => h.Build).ToList();
            var progress = new PartyProgress(library.Advancement, Math.Max(save.PartyLevel, builds.Max(b => b.Level)), save.Xp);
            var s = new ExplorationSession(library, save.LevelId, builds, random, new GameClock(save.ClockSeconds), progress);
            s.Apply(save);
            return s;
        }

        private void Apply(GameSave save)
        {
            EncountersSinceExtendedRest = save.EncountersSinceExtendedRest;
            _encounterOpenUntil = save.EncounterOpenUntil;
            _lastExtendedRestStart = save.LastExtendedRestStart;
            Sneaking = save.Sneaking;
            foreach (var kv in save.Knowledge ?? new Dictionary<string, int>()) Knowledge[kv.Key] = kv.Value;
            foreach (var k in save.KnowledgeChecked ?? new List<string>()) _knowledgeChecked.Add(k);

            for (int i = 0; i < Party.Count && i < save.Heroes.Count; i++)
            {
                var hs = save.Heroes[i];
                var c = Party[i].Creature;
                ApplyCreature(c, hs);
                foreach (var w in hs.ExtraWeapons ?? new List<string>())
                    if (_library.TryWeapon(w) is WeaponDefinition def) c.Stowed.Add(def);
            }

            foreach (var gs in save.Groups ?? new List<GroupSave>())
            {
                var g = Groups.FirstOrDefault(x => x.Definition.Id == gs.Id);
                if (g == null) continue;
                g.Aware = gs.Aware;
                g.Hidden = gs.Hidden;
                g.ApproachChecked = gs.ApproachChecked;
                g.PartyUnheard = gs.PartyUnheard;
                g.AmbushResult = gs.AmbushResult;
                foreach (var name in gs.SpottedBy ?? new List<string>())
                {
                    var hero = Party.FirstOrDefault(p => p.Creature.Id == name);
                    if (hero != null) g.SpottedBy.Add(hero.Creature);
                }
                var keep = (gs.Members ?? new List<CreatureSave>()).ToDictionary(m => m.Id, m => m, StringComparer.Ordinal);
                foreach (var m in g.Members.ToList())
                {
                    if (!keep.TryGetValue(m.Id, out var ms))
                    {
                        g.Members.Remove(m);
                        if (Grid.IsPlaced(m)) Grid.Remove(m);
                        continue;
                    }
                    ApplyCreature(m, ms);
                }
            }

            foreach (var ds in save.Doors ?? new List<DoorSave>())
            {
                var d = Doors.FirstOrDefault(x => x.Definition.Id == ds.Id);
                if (d == null) continue;
                d.Open = ds.Open;
                d.Locked = ds.Locked;
                d.Found = ds.Found;
                d.ForceAttempts = ds.ForceAttempts;
                SetDoorTerrain(d);
            }

            Grid.Items.Clear();
            foreach (var it in save.Items ?? new List<ItemSave>())
                if (_library.TryWeapon(it.Weapon) is WeaponDefinition def) Grid.Items.Add(new GroundItem(def, new GridPos(it.X, it.Y)));

            Say($"{Clock}: game loaded.");
        }

        private void ApplyCreature(Combatant c, CreatureSave s)
        {
            c.HitPoints.Restore(s.HitPoints, s.TemporaryHitPoints, s.Surges, s.DeathSaveFailures, s.Stabilized, s.State);
            c.ActionPoints.Count = s.ActionPoints;
            c.SecondWindUsed = s.SecondWindUsed;
            c.SavageDemiseUsed = s.SavageDemiseUsed;
            c.BloodiedRechargeDone = s.BloodiedRechargeDone;
            c.ReactiveSaveUsed = s.ReactiveSaveUsed;
            foreach (var p in s.Powers ?? new List<PowerStateSave>()) c.Powers.RestoreState(p.Id, p.Expended, p.Used);
            c.Powers.RestoreGroupsUsed(s.GroupsUsed ?? new List<string>());
            c.Diseases.Clear();
            foreach (var d in s.Diseases ?? new List<DiseaseSave>())
            {
                try { c.Diseases.Add(new DiseaseState(_library.Disease(d.Id), d.Stage)); }
                catch (KeyNotFoundException) { }
            }
            if (c.HitPoints.IsDead || !s.Placed)
            {
                if (Grid.IsPlaced(c)) Grid.Remove(c);
            }
            else Grid.Place(c, new GridPos(s.X, s.Y));
        }
    }
}
