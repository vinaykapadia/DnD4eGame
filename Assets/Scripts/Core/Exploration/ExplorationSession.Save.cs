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

        /// <summary>Levels the party has left, as they were left (the current level is not in here).</summary>
        private readonly Dictionary<string, LevelSave> _visited = new Dictionary<string, LevelSave>(StringComparer.Ordinal);

        /// <summary>Ids of the levels the party has been to and left.</summary>
        public IReadOnlyCollection<string> VisitedLevels => _visited.Keys;

        /// <summary>The exit the lead hero is standing in, or null.</summary>
        public ExitDefinition ExitHere()
        {
            var lead = MarchingOrder.FirstOrDefault();
            if (lead == null || !Grid.IsPlaced(lead)) return null;
            var pos = Grid.PositionOf(lead);
            return Level.Exits.FirstOrDefault(x => x.Area.ToRect().Contains(pos));
        }

        /// <summary>Why the party can't take this exit now, or null. Same limits as saving, plus the lead hero must be in the exit.</summary>
        public string WhyCannotTravel(ExitDefinition exit)
        {
            if (exit == null) return "there is no exit here";
            var why = WhyCannotSave();
            if (why != null) return why;
            if (PendingFight != null) return "a fight is starting";
            if (!ReferenceEquals(ExitHere(), exit)) return "the lead hero must stand in the exit";
            var arrive = _library.Level(exit.To).StartFor(exit.Entrance);
            if (arrive == null || arrive.Count < Party.Count) return "no room to arrive";
            return null;
        }

        /// <summary>
        /// Takes the party through an exit. Returns a new session for the other level: the same heroes (hit points, spent powers,
        /// carried weapons), clock, XP and rest timers, standing on the entrance squares. The level left behind is remembered as it
        /// was (monsters, doors, dropped weapons) and comes back if the party returns; time does not pass there. Effects still
        /// running on creatures end, as with a save. The old session should be dropped.
        /// </summary>
        public ExplorationSession Travel(ExitDefinition exit)
        {
            var why = WhyCannotTravel(exit);
            if (why != null) throw new InvalidOperationException("Can't travel: " + why + ".");
            var target = _library.Level(exit.To);
            var arrive = target.StartFor(exit.Entrance);
            var save = Capture();
            save.Levels[Level.Id] = new LevelSave { Groups = save.Groups, Doors = save.Doors, Items = save.Items };
            if (save.Levels.TryGetValue(exit.To, out var next)) save.Levels.Remove(exit.To);
            else next = new LevelSave();
            save.LevelId = target.Id;
            save.LevelName = target.Name;
            save.Groups = next.Groups ?? new List<GroupSave>();
            save.Doors = next.Doors ?? new List<DoorSave>();
            save.Items = next.Items ?? new List<ItemSave>();
            for (int i = 0; i < save.Heroes.Count; i++)
            {
                var h = save.Heroes[i];
                if (!h.Placed) continue;
                h.X = arrive[i].X;
                h.Y = arrive[i].Y;
            }
            var s = Build(_library, save, _random);
            s._log.Clear();
            s.Say($"{s.Clock}: the party leaves {Level.Name} by {exit.Name ?? exit.Id} and comes to {target.Name}.");
            return s;
        }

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
                Gold = Inventory.Gold,
                Stash = Inventory.Stash.ToList(),
                Residuum = Inventory.Residuum,
                Scrolls = Inventory.Scrolls.ToList(),
                EncountersSinceExtendedRest = EncountersSinceExtendedRest,
                EncounterOpenUntil = _encounterOpenUntil,
                LastExtendedRestStart = _lastExtendedRestStart,
                Sneaking = Sneaking,
                Reactions = Reactions?.Clone(),
                Knowledge = new Dictionary<string, int>(Knowledge),
                KnowledgeChecked = _knowledgeChecked.OrderBy(k => k, StringComparer.Ordinal).ToList(),
            };
            foreach (var p in Party)
            {
                var c = CaptureCreature(p.Creature);
                c.Build = p.Build;
                c.DiedAt = p.DiedAt;
                c.Reposed = p.Reposed;
                c.Understands = p.Understands.Count > 0 ? new Dictionary<string, long>(p.Understands) : null;
                var fresh = HeroFactory.Create(p.Build, _library, Scenario.PartySide);
                var extra = fresh.Stowed.Select(w => w.SaveKey).ToList();
                foreach (var w in p.Creature.Stowed)
                    if (!extra.Remove(w.SaveKey)) c.ExtraWeapons.Add(w.SaveKey);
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
                save.Items.Add(new ItemSave { Weapon = item.Weapon.SaveKey, X = item.Position.X, Y = item.Position.Y });
            foreach (var kv in _visited) save.Levels[kv.Key] = kv.Value;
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
                DeathPenalty = c.DeathPenaltyMilestones,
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
            var s = Build(library, save, random);
            s.Say($"{s.Clock}: game loaded.");
            return s;
        }

        private static ExplorationSession Build(ContentLibrary library, GameSave save, IRandomProvider random)
        {
            if (library == null) throw new ArgumentNullException(nameof(library));
            if (save == null) throw new ArgumentNullException(nameof(save));
            if (save.Version > GameSave.CurrentVersion) throw new InvalidOperationException($"This save is from a newer version of the game (format {save.Version}).");
            if (save.Heroes == null || save.Heroes.Count == 0 || save.Heroes.Any(h => h.Build == null)) throw new InvalidOperationException("The save has no party.");
            var builds = save.Heroes.Select(h => h.Build).ToList();
            var progress = new PartyProgress(library.Advancement, Math.Max(save.PartyLevel, builds.Max(b => b.Level)), save.Xp);
            // A save from before items existed has no gold: the party gets what its heroes didn't spend.
            var inventory = save.Gold == null ? null : new PartyInventory
            {
                Gold = save.Gold.Value, Stash = (save.Stash ?? new List<string>()).ToList(),
                Residuum = save.Residuum, Scrolls = (save.Scrolls ?? new List<string>()).ToList(),
            };
            var s = new ExplorationSession(library, save.LevelId, builds, random, new GameClock(save.ClockSeconds), progress, inventory);
            s.Apply(save);
            return s;
        }

        private void Apply(GameSave save)
        {
            EncountersSinceExtendedRest = save.EncountersSinceExtendedRest;
            _encounterOpenUntil = save.EncounterOpenUntil;
            _lastExtendedRestStart = save.LastExtendedRestStart;
            Sneaking = save.Sneaking;
            Reactions = save.Reactions?.Clone() ?? new DnD4e.Core.Play.ReactionSettings();
            foreach (var kv in save.Knowledge ?? new Dictionary<string, int>()) Knowledge[kv.Key] = kv.Value;
            foreach (var k in save.KnowledgeChecked ?? new List<string>()) _knowledgeChecked.Add(k);

            for (int i = 0; i < Party.Count && i < save.Heroes.Count; i++)
            {
                var hs = save.Heroes[i];
                var c = Party[i].Creature;
                ApplyCreature(c, hs);
                Party[i].DiedAt = hs.DiedAt;
                Party[i].Reposed = hs.Reposed;
                foreach (var kv in hs.Understands ?? new Dictionary<string, long>()) Party[i].Understands[kv.Key] = kv.Value;
                foreach (var w in hs.ExtraWeapons ?? new List<string>())
                    if (SavedWeapon(w) is WeaponDefinition def) c.Stowed.Add(def);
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

            NoteDeaths(); // a save from before the time of death was kept counts from now

            Grid.Items.Clear();
            foreach (var it in save.Items ?? new List<ItemSave>())
                if (SavedWeapon(it.Weapon) is WeaponDefinition def) Grid.Items.Add(new GroundItem(def, new GridPos(it.X, it.Y)));

            foreach (var kv in save.Levels ?? new Dictionary<string, LevelSave>()) _visited[kv.Key] = kv.Value;
        }

        /// <summary>A saved weapon: a weapon id, or a magic weapon's item key.</summary>
        private WeaponDefinition SavedWeapon(string key) => MagicItem.Parse(key, _library)?.EnchantedWeapon() ?? _library.TryWeapon(key);

        private void ApplyCreature(Combatant c, CreatureSave s)
        {
            c.HitPoints.Restore(s.HitPoints, s.TemporaryHitPoints, s.Surges, s.DeathSaveFailures, s.Stabilized, s.State);
            c.ActionPoints.Count = s.ActionPoints;
            c.SecondWindUsed = s.SecondWindUsed;
            c.SavageDemiseUsed = s.SavageDemiseUsed;
            c.BloodiedRechargeDone = s.BloodiedRechargeDone;
            c.ReactiveSaveUsed = s.ReactiveSaveUsed;
            c.DeathPenaltyMilestones = s.DeathPenalty;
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
