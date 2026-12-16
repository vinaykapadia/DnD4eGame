using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
    /// <summary>A way to reach one square: the path (origin after each step), its cost, and how many opportunity attacks it risks.</summary>
    public sealed class PathOption
    {
        public GridPos Destination { get; internal set; }
        public List<GridPos> Path { get; internal set; }
        public int Cost { get; internal set; }
        /// <summary>Squares left that an enemy threatens (each one may provoke an opportunity attack).</summary>
        public int Risk { get; internal set; }
        /// <summary>Damage expected on the way, by the caller's measure; 0 when none was given.</summary>
        public int Harm { get; internal set; }
        public MoveResult Check { get; internal set; }
    }

    /// <summary>
    /// Finds legal paths for a creature's own move. Every path it returns has been checked with
    /// <see cref="Movement.Validate"/>, so it follows the same rules as a move the player draws by hand (Brief 04).
    /// Among paths to the same square it prefers the one that risks fewer opportunity attacks, then the cheaper one,
    /// then the one that stays closest to a straight line (so equal-cost paths do not zigzag).
    /// A caller that passes <c>harm</c> (the damage one step does) gets the least harmful path first.
    /// </summary>
    public static class Pathfinder
    {
        public static Dictionary<GridPos, PathOption> Reachable(BattleGrid grid, Combatant mover, MoveMode mode,
            int extraAllowance = 0, Combatant chargeTarget = null, Func<GridPos, GridPos, int> harm = null)
        {
            if (mode == MoveMode.Shift && (!mover.CanShift || EffectHooks.Pinned(grid, mover))) return new Dictionary<GridPos, PathOption>();
            int allowance = Movement.Allowance(mover, mode) + extraAllowance;
            var start = grid.PositionOf(mover);
            bool provokes = mode != MoveMode.Shift;
            var threatened = provokes ? ThreatenedSquares(grid, mover) : new HashSet<GridPos>();
            GridRect? targetSpace = chargeTarget != null ? grid.SpaceOf(chargeTarget) : (GridRect?)null;

            // Best (harm, risk) for each (square, cost) state; layered by cost so every path is found within the allowance.
            // Every predecessor that reaches a state at its best risk is kept, so the straightest one can be picked later.
            var best = new Dictionary<(GridPos, int), (int harm, int risk, List<(GridPos, int)> prevs)>();
            best[(start, 0)] = (0, 0, new List<(GridPos, int)>());
            for (int cost = 0; cost <= allowance; cost++)
            {
                foreach (var key in best.Keys.Where(k => k.Item2 == cost).ToList())
                {
                    var (pos, _) = key;
                    int risk = best[key].risk;
                    int hurt = best[key].harm;
                    var steps = new List<(int dx, int dy, bool jump)>();
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (dx != 0 || dy != 0) steps.Add((dx, dy, false));
                    var exit = Zones.PortalExit(grid, mover, pos); // arcane gate: step into the other end of the rift
                    if (exit != null) steps.Add((exit.Value.X - pos.X, exit.Value.Y - pos.Y, true));
                    foreach (var (dx, dy, jump) in steps)
                    {
                        var next = pos.Offset(dx, dy);
                        int step = StepCost(grid, mover, pos, next, dx, dy, mode, allowance, jump);
                        if (step < 0 || cost + step > allowance) continue;
                        if (targetSpace != null &&
                            GridGeometry.PlainDistance(BattleGrid.SpaceAt(mover, next), targetSpace.Value)
                            >= GridGeometry.PlainDistance(BattleGrid.SpaceAt(mover, pos), targetSpace.Value))
                            continue;
                        int nextRisk = risk + (provokes && BattleGrid.SpaceAt(mover, pos).Squares().Any(threatened.Contains) ? 1 : 0);
                        int nextHarm = hurt + (harm?.Invoke(pos, next) ?? 0);
                        var nk = (next, cost + step);
                        if (!best.TryGetValue(nk, out var cur) || nextHarm < cur.harm || (nextHarm == cur.harm && nextRisk < cur.risk))
                            best[nk] = (nextHarm, nextRisk, new List<(GridPos, int)> { key });
                        else if (nextHarm == cur.harm && nextRisk == cur.risk)
                            cur.prevs.Add(key);
                    }
                }
            }

            var result = new Dictionary<GridPos, PathOption>();
            foreach (var kv in best.OrderBy(k => k.Value.harm).ThenBy(k => k.Value.risk).ThenBy(k => k.Key.Item2))
            {
                var (pos, cost) = kv.Key;
                if (pos == start || result.ContainsKey(pos)) continue;
                var path = new List<GridPos>();
                var k = kv.Key;
                while (k != (start, 0))
                {
                    path.Add(k.Item1);
                    var here = k.Item1;
                    k = best[k].prevs
                        .OrderBy(p => OffLine(p.Item1, start, pos))
                        .ThenBy(p => Math.Abs(here.X - p.Item1.X) + Math.Abs(here.Y - p.Item1.Y)) // straight steps before diagonals on ties
                        .First();
                }
                path.Reverse();
                var check = Movement.Validate(grid, mover, path, mode, chargeTarget, extraAllowance);
                if (!check.Legal) continue;
                result[pos] = new PathOption { Destination = pos, Path = path, Cost = cost, Risk = check.Provoked.Count, Harm = kv.Value.harm, Check = check };
            }
            return result;
        }

        /// <summary>How far a square lies from the straight line between the start and the destination.</summary>
        private static double OffLine(GridPos p, GridPos a, GridPos b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len == 0) return 0;
            return Math.Abs(dy * (p.X - a.X) - dx * (p.Y - a.Y)) / len;
        }

        /// <summary>The cost of one step, or −1 if it isn't allowed. Ends of moves are checked by <see cref="Movement.Validate"/>.</summary>
        private static int StepCost(BattleGrid grid, Combatant mover, GridPos from, GridPos to, int dx, int dy, MoveMode mode, int allowance, bool jump = false)
        {
            var oldSpace = BattleGrid.SpaceAt(mover, from);
            var newSpace = BattleGrid.SpaceAt(mover, to);
            if (!grid.InBounds(newSpace)) return -1;
            var entered = newSpace.Squares().Where(p => !oldSpace.Contains(p)).ToList();
            if (!mover.Phasing)
            {
                if (entered.Any(p => grid[p].Blocking)) return -1;
                if (!jump && Movement.CutsCorner(grid, mover, from, dx, dy)) return -1;
            }
            foreach (var other in grid.OccupantsOf(newSpace, mover))
            {
                if (oldSpace.Overlaps(grid.SpaceOf(other)) || other.IsAllyOf(mover)) continue;
                if (!Movement.CanEnterEnemySpace(mover, other)) return -1;
            }
            if (!mover.Phasing && Zones.BlocksMover(grid, mover, newSpace) && !Zones.BlocksMover(grid, mover, oldSpace)) return -1; // a conjured knight
            int extra = grid.ExtraMoveCost(entered); // a wall of fire
            if (!mover.Phasing && !mover.IgnoresDifficultTerrain && !(mode == MoveMode.Shift && mover.WildStep) && entered.Any(p => grid[p].Difficult))
            {
                if (mode == MoveMode.Shift && allowance < 2) return -1;
                return 2 + extra;
            }
            return 1 + extra;
        }

        /// <summary>Squares an enemy of <paramref name="mover"/> threatens (leaving one may provoke).</summary>
        public static HashSet<GridPos> ThreatenedSquares(BattleGrid grid, Combatant mover)
        {
            var set = new HashSet<GridPos>();
            var enemies = grid.Combatants.Where(e => e != mover && !e.IsAllyOf(mover) && Movement.CanMakeOpportunityAttacks(e)).ToList();
            var soldiers = grid.Zones.Where(z => z.Def.AttackOnProvoke && z.Def.EndAdjacentAttack != null && !mover.IsAllyOf(z.Owner)).ToList();
            if (enemies.Count == 0 && soldiers.Count == 0) return set;
            for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                var p = new GridPos(x, y);
                if (grid[p].Blocking) continue;
                if (enemies.Any(e => Movement.Threatens(grid, e, GridRect.Square(p)))
                    || soldiers.Any(z => GridGeometry.Adjacent(z.Area, GridRect.Square(p)) && GridGeometry.LineOfEffect(grid, z.Area, GridRect.Square(p)))) set.Add(p);
            }
            return set;
        }
    }
}
