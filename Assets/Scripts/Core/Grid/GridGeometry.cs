using System;
using System.Collections.Generic;
using System.Linq;

namespace DnD4e.Core.Grid
{
    /// <summary>
    /// Distances, adjacency and lines on the grid.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §3 "Size, Space, Reach, Distance", §5 "Choosing Targets";
    /// Docs/Briefs/04_grid_movement_and_targeting.md §4 D1–D3.
    /// </summary>
    public static class GridGeometry
    {
        /// <summary>
        /// The plain square count between two spaces, diagonals 1, ignoring terrain (Brief 04 §4 D3).
        /// 0 if they overlap; 1 if adjacent.
        /// </summary>
        public static int PlainDistance(GridRect a, GridRect b)
        {
            int dx = Math.Max(0, Math.Max(a.X - b.Right, b.X - a.Right));
            int dy = Math.Max(0, Math.Max(a.Y - b.Bottom, b.Y - a.Bottom));
            return Math.Max(dx, dy);
        }

        /// <summary>Adjacent: touching by side or corner, or sharing a square.</summary>
        public static bool Adjacent(GridRect a, GridRect b) => PlainDistance(a, b) <= 1;

        /// <summary>
        /// Distance counted by the shortest path around blocking terrain, without cutting blocking corners,
        /// ignoring creatures and difficult terrain; diagonals count 1 (Brief 04 §4 D2). int.MaxValue if unreachable.
        /// </summary>
        public static int PathDistance(BattleGrid grid, GridRect from, GridRect to)
        {
            if (from.Overlaps(to)) return 0;
            var dist = new Dictionary<GridPos, int>();
            var queue = new Queue<GridPos>();
            foreach (var p in from.Squares())
            {
                dist[p] = 0;
                queue.Enqueue(p);
            }
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                int d = dist[p];
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var n = p.Offset(dx, dy);
                    if (dist.ContainsKey(n) || !grid.InBounds(n)) continue;
                    bool isTarget = to.Contains(n);
                    if (grid[n].Blocking && !isTarget) continue;
                    if (dx != 0 && dy != 0 && (grid[p.Offset(dx, 0)].Blocking || grid[p.Offset(0, dy)].Blocking)) continue;
                    if (isTarget) return d + 1;
                    dist[n] = d + 1;
                    queue.Enqueue(n);
                }
            }
            return int.MaxValue;
        }

        /// <summary>Every corner point of every square of the rectangle.</summary>
        public static IEnumerable<(int x, int y)> Corners(GridRect r)
        {
            for (int y = r.Y; y <= r.Y + r.Height; y++)
            for (int x = r.X; x <= r.X + r.Width; x++)
                yield return (x, y);
        }

        /// <summary>
        /// A line between two grid corners is blocked if it passes through the inside of a square for which
        /// <paramref name="blocks"/> is true, or exactly through a point where two such squares meet diagonally.
        /// Running along an edge or touching a single corner doesn't block (Brief 04 §4 D1).
        /// </summary>
        public static bool LineBlocked(int x0, int y0, int x1, int y1, Func<GridPos, bool> blocks, Func<GridPos, bool> onGrid = null)
        {
            int minX = Math.Min(x0, x1) - 1, maxX = Math.Max(x0, x1);
            int minY = Math.Min(y0, y1) - 1, maxY = Math.Max(y0, y1);
            for (int cy = minY; cy <= maxY; cy++)
            for (int cx = minX; cx <= maxX; cx++)
            {
                var cell = new GridPos(cx, cy);
                if (blocks(cell) && PassesThroughInterior(x0, y0, x1, y1, cx, cy)) return true;
            }

            int ddx = x1 - x0, ddy = y1 - y0;
            if (ddx == 0 && ddy == 0) return false;

            // Along a grid line: blocked where the squares on both sides block (the line runs inside a solid wall).
            if (ddx == 0 || ddy == 0)
            {
                if (ddy == 0)
                {
                    for (int cx = Math.Min(x0, x1); cx < Math.Max(x0, x1); cx++)
                        if (blocks(new GridPos(cx, y0 - 1)) && blocks(new GridPos(cx, y0))) return true;
                }
                else
                {
                    for (int cy = Math.Min(y0, y1); cy < Math.Max(y0, y1); cy++)
                        if (blocks(new GridPos(x0 - 1, cy)) && blocks(new GridPos(x0, cy))) return true;
                }
            }
            else
            {
                // At either end, squeezing between two blocking squares that meet at that corner, across the line's path.
                // The edge of the map doesn't count here, so lines from a map corner aren't pinched by it.
                bool sameSign = Math.Sign(ddx) == Math.Sign(ddy);
                bool B(GridPos q) => (onGrid == null || onGrid(q)) && blocks(q);
                foreach (var (px, py) in new[] { (x0, y0), (x1, y1) })
                {
                    bool pinched = sameSign
                        ? B(new GridPos(px, py - 1)) && B(new GridPos(px - 1, py))
                        : B(new GridPos(px - 1, py - 1)) && B(new GridPos(px, py));
                    if (pinched) return true;
                }
            }

            int g = Gcd(Math.Abs(ddx), Math.Abs(ddy));
            if (g > 1)
            {
                int sx = ddx / g, sy = ddy / g;
                for (int k = 1; k < g; k++)
                {
                    int px = x0 + k * sx, py = y0 + k * sy;
                    bool nw = blocks(new GridPos(px - 1, py - 1));
                    bool ne = blocks(new GridPos(px, py - 1));
                    bool sw = blocks(new GridPos(px - 1, py));
                    bool se = blocks(new GridPos(px, py));
                    if ((nw && se) || (ne && sw)) return true;
                }
            }
            return false;
        }

        /// <summary>Whether the segment crosses the open interior of the unit square at (cx, cy).</summary>
        public static bool PassesThroughInterior(double x0, double y0, double x1, double y1, int cx, int cy)
        {
            const double eps = 1e-9;
            double t0 = 0, t1 = 1;
            double dx = x1 - x0, dy = y1 - y0;
            if (!Clip(-dx, x0 - cx, ref t0, ref t1)) return false;
            if (!Clip(dx, cx + 1 - x0, ref t0, ref t1)) return false;
            if (!Clip(-dy, y0 - cy, ref t0, ref t1)) return false;
            if (!Clip(dy, cy + 1 - y0, ref t0, ref t1)) return false;
            if (t1 - t0 <= eps) return false;
            double tm = (t0 + t1) / 2;
            double mx = x0 + tm * dx, my = y0 + tm * dy;
            return mx > cx + eps && mx < cx + 1 - eps && my > cy + eps && my < cy + 1 - eps;
        }

        private static bool Clip(double p, double q, ref double t0, ref double t1)
        {
            if (Math.Abs(p) < 1e-12) return q >= 0;
            double r = q / p;
            if (p < 0)
            {
                if (r > t1) return false;
                if (r > t0) t0 = r;
            }
            else
            {
                if (r < t0) return false;
                if (r < t1) t1 = r;
            }
            return true;
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0)
            {
                int t = a % b;
                a = b;
                b = t;
            }
            return a;
        }

        /// <summary>
        /// Line of effect: at least one line from a corner of a square of <paramref name="from"/> to a corner of the target's
        /// squares that blocking terrain doesn't block (02 §5 Choosing Targets; Brief 04 §4 D1).
        /// </summary>
        public static bool LineOfEffect(BattleGrid grid, GridRect from, GridRect to) =>
            AnyClearLine(from, to, p => grid[p].BlocksLineOfEffect, grid.InBounds);

        /// <summary>Line of sight: as line of effect, but transparent blocking terrain doesn't block it.</summary>
        public static bool LineOfSight(BattleGrid grid, GridRect from, GridRect to) =>
            AnyClearLine(from, to, p => grid[p].BlocksLineOfSight || (grid.ZoneBlocksSight(p) && !from.Contains(p) && !to.Contains(p)), grid.InBounds);

        private static bool AnyClearLine(GridRect from, GridRect to, Func<GridPos, bool> blocks, Func<GridPos, bool> onGrid)
        {
            if (from.Overlaps(to)) return true;
            var targetCorners = Corners(to).ToList();
            foreach (var (ax, ay) in Corners(from))
            foreach (var (bx, by) in targetCorners)
                if (!LineBlocked(ax, ay, bx, by, blocks, onGrid))
                    return true;
            return false;
        }
    }
}
