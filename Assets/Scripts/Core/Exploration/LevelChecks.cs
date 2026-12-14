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
