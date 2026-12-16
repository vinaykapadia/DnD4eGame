using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Exploration
{
    /// <summary>Checks a level's references and squares when content loads (Brief 11 §3.1).</summary>
    public static class LevelChecks
    {
        public static IEnumerable<string> Problems(LevelDefinition l, ContentLibrary lib)
        {
            string w = $"level {l.Id}";
            var map = lib.Maps.FirstOrDefault(m => m.Id == l.Map);
            if (map == null)
            {
                yield return $"{w}: unknown map '{l.Map}'";
                yield break;
            }
            bool Floor(int x, int y) => y >= 0 && y < map.Height && x >= 0 && x < map.Rows[y].Length && !MapDefinition.Cell(map.Rows[y][x]).Blocking;
            if (l.Start.Count == 0) yield return $"{w}: needs start squares";
            var used = new HashSet<(int, int)>();
            foreach (var p in l.Start)
                if (!Floor(p.X, p.Y)) yield return $"{w}: start square ({p.X},{p.Y}) is off the map or in a wall";
                else if (!used.Add((p.X, p.Y))) yield return $"{w}: two start squares at ({p.X},{p.Y})";
            foreach (var d in l.Doors)
            {
                if (!Floor(d.X, d.Y)) yield return $"{w}: door {d.Id} at ({d.X},{d.Y}) must be on a floor square";
                if (DoorDefinition.ForceDc(d.Material) == null) yield return $"{w}: door {d.Id} has unknown material '{d.Material}'";
            }
            foreach (var e in l.Entrances)
            {
                if (string.IsNullOrWhiteSpace(e.Id)) yield return $"{w}: an entrance has no id";
                if (e.Start.Count < l.Start.Count) yield return $"{w}: entrance {e.Id} needs {l.Start.Count} squares like the start";
                foreach (var p in e.Start)
                    if (!Floor(p.X, p.Y)) yield return $"{w}: entrance {e.Id} square ({p.X},{p.Y}) is off the map or in a wall";
                    else if (l.Doors.Any(d => d.X == p.X && d.Y == p.Y)) yield return $"{w}: entrance {e.Id} square ({p.X},{p.Y}) is a doorway";
            }
            foreach (var x in l.Exits)
            {
                string xw = $"{w}: exit {x.Id}";
                if (string.IsNullOrWhiteSpace(x.Id)) yield return $"{w}: an exit has no id";
                if (x.Area == null || x.Area.Width < 1 || x.Area.Height < 1) { yield return $"{xw} needs an area"; continue; }
                for (int yy = x.Area.Y; yy < x.Area.Y + x.Area.Height; yy++)
                for (int xx = x.Area.X; xx < x.Area.X + x.Area.Width; xx++)
                    if (!Floor(xx, yy)) yield return $"{xw}: square ({xx},{yy}) is off the map or in a wall";
                var target = lib.Levels.FirstOrDefault(t => t.Id == x.To);
                if (target == null) { yield return $"{xw}: unknown level '{x.To}'"; continue; }
                var arrive = target.StartFor(x.Entrance);
                if (arrive == null) yield return $"{xw}: level {x.To} has no entrance '{x.Entrance}'";
                else if (arrive.Count < 5) yield return $"{xw}: arrival in {x.To} has room for {arrive.Count} heroes, a party can be 5";
            }
            foreach (var g in l.Groups)
            {
                if (g.Monsters.Count == 0) yield return $"{w}: group {g.Id} has no monsters";
                if (g.Area.Count == 0) yield return $"{w}: group {g.Id} needs an area";
                foreach (var p in g.Monsters)
                {
                    if (lib.TryMonster(p.Id) == null) yield return $"{w}: group {g.Id}: unknown monster '{p.Id}'";
                    if (!Floor(p.X, p.Y)) yield return $"{w}: group {g.Id}: {p.Id} at ({p.X},{p.Y}) is off the map or in a wall";
                    else if (!used.Add((p.X, p.Y))) yield return $"{w}: two creatures at ({p.X},{p.Y})";
                    if (l.Doors.Any(d => d.X == p.X && d.Y == p.Y)) yield return $"{w}: {p.Id} stands in a doorway";
                }
            }
        }
    }
}
