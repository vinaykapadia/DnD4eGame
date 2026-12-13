using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// A battle map drawn as rows of characters (row 0 is y = 0). Maps are our own designs, not corpus entries, so they
    /// carry a <see cref="Design"/> note instead of a source (Brief 06 §3.5).
    /// Legend: <c>.</c> floor, <c>#</c> wall (blocking), <c>o</c> pillar (blocking), <c>~</c> difficult terrain,
    /// <c>r</c> rubble that gives cover but can be walked through as difficult terrain.
    /// </summary>
    public sealed class MapDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<string> Rows { get; set; } = new List<string>();
        public string Design { get; set; }

        public int Width => Rows.Count == 0 ? 0 : Rows.Max(r => r.Length);
        public int Height => Rows.Count;

        public static TerrainCell Cell(char c)
        {
            switch (c)
            {
                case '#':
                case 'o':
                    return new TerrainCell { Blocking = true };
                case '~':
                    return new TerrainCell { Difficult = true };
                case 'r':
                    return new TerrainCell { Difficult = true, CoverTerrain = true };
                default:
                    return new TerrainCell();
            }
        }

        public static bool KnownSymbol(char c) => ".#o~r".IndexOf(c) >= 0;

        public BattleGrid Build()
        {
            var grid = new BattleGrid(Width, Height);
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Rows[y].Length; x++)
            {
                var cell = Cell(Rows[y][x]);
                grid.SetTerrain(new GridRect(x, y, 1, 1), _ => cell);
            }
            return grid;
        }
    }

    public sealed class Placement
    {
        /// <summary>A hero or monster definition id.</summary>
        public string Id { get; set; }
        /// <summary>The creature's name in this fight (defaults to the definition id with a number).</summary>
        public string Instance { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }

    public sealed class EncounterDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Map { get; set; }
        public List<Placement> Heroes { get; set; } = new List<Placement>();
        public List<Placement> Monsters { get; set; } = new List<Placement>();
        public string Design { get; set; }
    }

    /// <summary>A fight ready to run: the grid with everyone placed.</summary>
    public sealed class Scenario
    {
        public EncounterDefinition Definition { get; }
        public MapDefinition Map { get; }
        public BattleGrid Grid { get; }
        public IReadOnlyList<Combatant> Combatants { get; }

        private Scenario(EncounterDefinition def, MapDefinition map, BattleGrid grid, List<Combatant> combatants)
        {
            Definition = def;
            Map = map;
            Grid = grid;
            Combatants = combatants;
        }

        public const string PartySide = "party";
        public const string MonsterSide = "monsters";

        /// <summary>
        /// Builds an encounter. With <paramref name="hero"/>, that character takes the place of the encounter's first hero
        /// (the player's own hero, Brief 07 §3.4).
        /// </summary>
        public static Scenario Build(ContentLibrary library, string encounterId, CharacterBuild hero = null)
        {
            if (library == null) throw new ArgumentNullException(nameof(library));
            var def = library.Encounter(encounterId);
            var map = library.Map(def.Map);
            var grid = map.Build();
            var list = new List<Combatant>();
            var counts = new Dictionary<string, int>();
            string Name(Placement p, string baseName)
            {
                if (!string.IsNullOrEmpty(p.Instance)) return p.Instance;
                counts.TryGetValue(p.Id, out var n);
                counts[p.Id] = ++n;
                return $"{baseName} {n}";
            }
            for (int i = 0; i < def.Heroes.Count; i++)
            {
                var p = def.Heroes[i];
                var h = i == 0 && hero != null ? hero : library.Hero(p.Id);
                var c = HeroFactory.Create(h, library, PartySide, p.Instance ?? h.Name);
                grid.Place(c, new GridPos(p.X, p.Y));
                list.Add(c);
            }
            foreach (var p in def.Monsters)
            {
                var m = library.Monster(p.Id);
                var c = MonsterFactory.Create(m, Name(p, m.Name), MonsterSide);
                grid.Place(c, new GridPos(p.X, p.Y));
                list.Add(c);
            }
            return new Scenario(def, map, grid, list);
        }
    }
}
