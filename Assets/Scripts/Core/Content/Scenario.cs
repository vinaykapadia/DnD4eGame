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
    /// <c>r</c> rubble that gives cover but can be walked through as difficult terrain, <c>p</c> a 10-foot pit
    /// (hindering: a saving throw avoids being forced in). <see cref="Light"/> is the map's light without any source.
    /// </summary>
    public sealed class MapDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<string> Rows { get; set; } = new List<string>();
        public string Design { get; set; }
        /// <summary>Bright unless the map is a dim or dark place.</summary>
        public LightLevel Light { get; set; }
        /// <summary>Fixed light sources on the map.</summary>
        public List<LightSource> Lights { get; set; } = new List<LightSource>();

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
                case 'p':
                    return new TerrainCell { Hindering = true, DropFeet = 10 };
                case 'r':
                    return new TerrainCell { Difficult = true, CoverTerrain = true };
                default:
                    return new TerrainCell();
            }
        }

        public static bool KnownSymbol(char c) => ".#o~rp".IndexOf(c) >= 0;

        public BattleGrid Build()
        {
            var grid = new BattleGrid(Width, Height) { Ambient = Light };
            grid.Lights.AddRange(Lights);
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
        /// <summary>A hero or monster definition id. A hero start square may leave it out: a slot for a party's extra hero.</summary>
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
        /// <summary>
        /// The level of the heroes the encounter is designed for (1 when not set). Without a party of the player's own, the
        /// encounter's named heroes fight at this level (<see cref="LevelRules.AutoLevel"/>); the XP design line says why it fits.
        /// </summary>
        public int PartyLevel { get; set; } = 1;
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

        /// <summary>A fight on a level's own grid (Brief 11 §3.4): the world's squares with the creatures already placed.</summary>
        public static Scenario FromWorld(EncounterDefinition def, MapDefinition map, BattleGrid grid, IReadOnlyList<Combatant> combatants) =>
            new Scenario(def, map, grid, combatants.ToList());

        public const string PartySide = "party";
        public const string MonsterSide = "monsters";

        /// <summary>
        /// Builds an encounter. With <paramref name="hero"/>, that character takes the place of the encounter's first hero
        /// (the player's own hero, Brief 07 §3.4).
        /// </summary>
        public static Scenario Build(ContentLibrary library, string encounterId, CharacterBuild hero) =>
            Build(library, encounterId, hero == null ? null : new[] { hero });

        /// <summary>The monsters' total XP (Brief 09 §2, the encounter budget).</summary>
        public static int MonsterXp(ContentLibrary library, EncounterDefinition def) => def.Monsters.Sum(p => library.Monster(p.Id).Xp);

        /// <summary>The most heroes the encounter has start squares for.</summary>
        public static int PartySlots(EncounterDefinition def) => def.Heroes.Count;

        /// <summary>
        /// Builds an encounter with a party (Brief 09 §3.1, P8): each hero starts on the encounter's hero squares in the
        /// order given. Without a party, the heroes the encounter names fight (its slots without a hero stay empty).
        /// </summary>
        public static Scenario Build(ContentLibrary library, string encounterId, IReadOnlyList<CharacterBuild> party = null)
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
            var heroes = party != null && party.Count > 0
                ? party.ToList()
                : def.Heroes.Where(p => p.Id != null).Select(p => def.PartyLevel > 1 ? LevelRules.AutoLevel(library.Hero(p.Id), def.PartyLevel, library) : library.Hero(p.Id)).ToList();
            if (heroes.Count > def.Heroes.Count)
                throw new ArgumentException($"encounter {def.Id} has room for {def.Heroes.Count} heroes, not {heroes.Count}");
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < heroes.Count; i++)
            {
                var p = def.Heroes[i];
                var h = heroes[i];
                string name = party == null && p.Instance != null ? p.Instance : string.IsNullOrWhiteSpace(h.Name) ? h.Id : h.Name;
                // Two heroes with the same name get numbers, so the log and the turn order can tell them apart.
                if (!names.Add(name))
                {
                    int n = 2;
                    while (!names.Add($"{name} {n}")) n++;
                    name = $"{name} {n}";
                }
                var c = HeroFactory.Create(h, library, PartySide, name);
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
