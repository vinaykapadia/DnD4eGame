using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Exploration
{
    /// <summary>How ready a monster group is. Ref: 02_combat_and_conditions.md §1 "Monster Readiness (DMG p. 36)".</summary>
    public enum Readiness
    {
        /// <summary>–5 Perception; surprised when it wakes.</summary>
        Asleep,
        /// <summary>–2 Perception.</summary>
        Distracted,
        /// <summary>The default.</summary>
        Ready,
        /// <summary>Has perceived a possible threat: it can't be surprised.</summary>
        Alert,
    }

    /// <summary>A rectangle of squares in level data.</summary>
    public sealed class AreaRect
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; } = 1;
        public int Height { get; set; } = 1;
        public GridRect ToRect() => new GridRect(X, Y, Width, Height);
    }

    /// <summary>
    /// A door on a floor square. A closed door blocks movement and sight; opening it is a minor action, forcing it a
    /// Strength check, a lock a Thievery check. Ref: 01_core_mechanics_and_skills.md §5 "Interacting with the Environment
    /// (RC pp. 173–177)"; §3 "Thievery (RC pp. 155–156)".
    /// </summary>
    public sealed class DoorDefinition
    {
        public string Id { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        /// <summary>wooden, reinforced, barred, iron, adamantine or force portal: sets the Strength DC to force it.</summary>
        public string Material { get; set; } = "wooden";
        public bool Locked { get; set; }
        /// <summary>The Thievery DC printed for the lock; none means the hard DC of the hero's level (RC p. 155).</summary>
        public int? LockDc { get; set; }
        /// <summary>A secret door: looks like wall until found (hard DC, 02 §1 "Searching the Room (DMG p. 41)").</summary>
        public bool Secret { get; set; }
        public bool Open { get; set; }

        /// <summary>Strength DC to force the door open (RC p. 174).</summary>
        public static int? ForceDc(string material)
        {
            switch ((material ?? "wooden").Trim().ToLowerInvariant())
            {
                case "wooden": return 13;
                case "reinforced": return 16;
                case "barred": return 20;
                case "iron": return 23;
                case "adamantine": return 27;
                case "force portal": return 30;
                default: return null;
            }
        }
    }

    /// <summary>A group of monsters at its post (Brief 11 §3.3).</summary>
    public sealed class MonsterGroupDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public Readiness Readiness { get; set; } = Readiness.Ready;
        /// <summary>Hiding in ambush: its Stealth against each hero's passive Perception (Brief 11 E5).</summary>
        public bool Hidden { get; set; }
        /// <summary>Comes to a nearby fight it hears (Brief 11 E7); otherwise it holds its post.</summary>
        public bool Joins { get; set; }
        /// <summary>Defends its lair: fights to the end whatever the morale default says (GM procedure §5, Running Monsters).</summary>
        public bool FightsToTheEnd { get; set; }
        /// <summary>The squares it watches and listens to: the room and its approaches.</summary>
        public List<AreaRect> Area { get; set; } = new List<AreaRect>();
        public List<Placement> Monsters { get; set; } = new List<Placement>();

        public bool InArea(GridPos p) => Area.Any(a => a.ToRect().Contains(p));
    }

    /// <summary>A room the party can search (02 §1 "Searching the Room (DMG p. 41)").</summary>
    public sealed class RoomDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<AreaRect> Area { get; set; } = new List<AreaRect>();
        public bool Contains(GridPos p) => Area.Any(a => a.ToRect().Contains(p));
        /// <summary>The room and the squares around it (its walls), where a secret door can be found.</summary>
        public bool ContainsOrBorders(GridPos p) => Area.Any(a => new GridRect(a.X - 1, a.Y - 1, a.Width + 2, a.Height + 2).Contains(p));
    }

    /// <summary>
    /// Where the party can leave the level: a rectangle of squares. When the lead hero stands in it the party may travel
    /// to another level, arriving at that level's entrance (default: its start squares). Our own design, no corpus rule.
    /// </summary>
    public sealed class ExitDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public AreaRect Area { get; set; } = new AreaRect();
        /// <summary>Id of the level this leads to.</summary>
        public string To { get; set; }
        /// <summary>Id of the entrance in that level; none means its start squares.</summary>
        public string Entrance { get; set; }
    }

    /// <summary>A named set of arrival squares in a level, in marching order (first for the first hero).</summary>
    public sealed class EntranceDefinition
    {
        public string Id { get; set; }
        public List<Placement> Start { get; set; } = new List<Placement>();
    }

    /// <summary>
    /// A level to explore (Brief 11 §3.1): a map in the maps JSON, the party's start squares in marching order, doors,
    /// monster groups and rooms. Levels are our own designs, so they carry a design note instead of a corpus source.
    /// </summary>
    public sealed class LevelDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Map { get; set; }
        /// <summary>Start squares, first for the first hero in marching order.</summary>
        public List<Placement> Start { get; set; } = new List<Placement>();
        public List<DoorDefinition> Doors { get; set; } = new List<DoorDefinition>();
        public List<MonsterGroupDefinition> Groups { get; set; } = new List<MonsterGroupDefinition>();
        public List<RoomDefinition> Rooms { get; set; } = new List<RoomDefinition>();
        /// <summary>Ways out to other levels.</summary>
        public List<ExitDefinition> Exits { get; set; } = new List<ExitDefinition>();
        /// <summary>Extra arrival points; the start squares are the default entrance.</summary>
        public List<EntranceDefinition> Entrances { get; set; } = new List<EntranceDefinition>();
        public string Design { get; set; }

        /// <summary>The arrival squares for an entrance id, or the start squares when none is named. Null if the id is unknown.</summary>
        public List<Placement> StartFor(string entrance) =>
            string.IsNullOrEmpty(entrance) ? Start : Entrances.FirstOrDefault(e => e.Id == entrance)?.Start;
    }
}
