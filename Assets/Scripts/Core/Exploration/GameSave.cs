using System.Collections.Generic;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;

namespace DnD4e.Core.Exploration
{
    /// <summary>
    /// Everything a saved game keeps, as plain data (the Data assembly turns it into JSON). A save is made while exploring,
    /// between fights: the party (full builds, so levels, gear and prepared spells come back), the level, the clock, the XP
    /// bank, each creature's position and condition, doors and what the monster groups know. Not kept: effects still running
    /// on a creature, a walk in progress, and the pause and sneak switches' screen state.
    /// </summary>
    public sealed class GameSave
    {
        public const int CurrentVersion = 1;
        public int Version { get; set; } = CurrentVersion;
        /// <summary>When it was saved (UTC, ISO 8601), set by the store; shown in the slot list.</summary>
        public string SavedAt { get; set; }
        public string LevelId { get; set; }
        public string LevelName { get; set; }
        public long ClockSeconds { get; set; }
        public int PartyLevel { get; set; } = 1;
        public int Xp { get; set; }
        /// <summary>The party's gold; null in saves from before magic items.</summary>
        public int? Gold { get; set; }
        /// <summary>Unworn magic items, by item key.</summary>
        public List<string> Stash { get; set; } = new List<string>();
        public int Residuum { get; set; }
        public List<string> Scrolls { get; set; }
        public int EncountersSinceExtendedRest { get; set; }
        public long? EncounterOpenUntil { get; set; }
        public long? LastExtendedRestStart { get; set; }
        public bool Sneaking { get; set; }
        /// <summary>Which reactions the player answers; null in older saves (all of them).</summary>
        public DnD4e.Core.Play.ReactionSettings Reactions { get; set; }
        public Dictionary<string, int> Knowledge { get; set; } = new Dictionary<string, int>();
        public List<string> KnowledgeChecked { get; set; } = new List<string>();
        public List<CreatureSave> Heroes { get; set; } = new List<CreatureSave>();
        public List<GroupSave> Groups { get; set; } = new List<GroupSave>();
        public List<DoorSave> Doors { get; set; } = new List<DoorSave>();
        public List<ItemSave> Items { get; set; } = new List<ItemSave>();
        /// <summary>
        /// The other levels the party has left behind, by level id (monsters, doors and dropped weapons as they were left; time
        /// stands still there). Older saves have none. The current level is in <see cref="Groups"/>, <see cref="Doors"/> and <see cref="Items"/>.
        /// </summary>
        public Dictionary<string, LevelSave> Levels { get; set; } = new Dictionary<string, LevelSave>();

        /// <summary>One line for a slot list: "Kobold Warren · Day 1, 9:30 AM · level 2 · Aldric, Mira".</summary>
        public string Summary()
        {
            var names = new List<string>();
            foreach (var h in Heroes) names.Add(h.Build?.Name ?? h.Id);
            return $"{LevelName ?? LevelId} · {GameClock.Format(ClockSeconds)} · level {PartyLevel} · {string.Join(", ", names)}";
        }
    }

    /// <summary>What a level the party has left looks like: its monster groups, doors and dropped weapons.</summary>
    public sealed class LevelSave
    {
        public List<GroupSave> Groups { get; set; } = new List<GroupSave>();
        public List<DoorSave> Doors { get; set; } = new List<DoorSave>();
        public List<ItemSave> Items { get; set; } = new List<ItemSave>();
    }

    /// <summary>A hero or monster: where it stands and its condition. Heroes carry their build.</summary>
    public sealed class CreatureSave
    {
        public string Id { get; set; }
        /// <summary>Heroes only: the whole character, so the party is rebuilt exactly.</summary>
        public CharacterBuild Build { get; set; }
        public bool Placed { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int HitPoints { get; set; }
        public int TemporaryHitPoints { get; set; }
        public int Surges { get; set; }
        public int DeathSaveFailures { get; set; }
        public bool Stabilized { get; set; }
        public LifeState State { get; set; }
        public int ActionPoints { get; set; }
        public bool SecondWindUsed { get; set; }
        public bool SavageDemiseUsed { get; set; }
        public bool BloodiedRechargeDone { get; set; }
        public bool ReactiveSaveUsed { get; set; }
        public List<PowerStateSave> Powers { get; set; } = new List<PowerStateSave>();
        public List<string> GroupsUsed { get; set; } = new List<string>();
        /// <summary>Weapons carried beyond the hero's starting kit (picked up on the way).</summary>
        public List<string> ExtraWeapons { get; set; } = new List<string>();
        public List<DiseaseSave> Diseases { get; set; } = new List<DiseaseSave>();
        public long? DiedAt { get; set; }
        public bool Reposed { get; set; }
        public int DeathPenalty { get; set; }
        public Dictionary<string, long> Understands { get; set; }
    }

    public sealed class PowerStateSave
    {
        public string Id { get; set; }
        public bool Expended { get; set; }
        public int Used { get; set; }
    }

    public sealed class DiseaseSave
    {
        public string Id { get; set; }
        public int Stage { get; set; }
    }

    public sealed class GroupSave
    {
        public string Id { get; set; }
        public bool Aware { get; set; }
        public bool Hidden { get; set; }
        public bool ApproachChecked { get; set; }
        public bool PartyUnheard { get; set; }
        public int? AmbushResult { get; set; }
        public List<string> SpottedBy { get; set; } = new List<string>();
        /// <summary>The members still alive and free; any other member of the group is gone.</summary>
        public List<CreatureSave> Members { get; set; } = new List<CreatureSave>();
    }

    public sealed class DoorSave
    {
        public string Id { get; set; }
        public bool Open { get; set; }
        public bool Locked { get; set; }
        public bool Found { get; set; }
        public int ForceAttempts { get; set; }
    }

    public sealed class ItemSave
    {
        public string Weapon { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }
}
