using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Grid
{
    /// <summary>Ref: 02 §3 "Speed and Movement Modes"; 02 §9 Charge, Run, Shift, Squeeze, Walk, Crawl.</summary>
    public enum MoveMode
    {
        Walk,
        Shift,
        Run,
        Crawl,
        Squeeze,
        /// <summary>The movement part of a charge.</summary>
        Charge,
    }

    /// <summary>An enemy's chance at an opportunity attack, before the mover leaves the square of step <see cref="StepIndex"/>.</summary>
    public readonly struct ProvokedAttack
    {
        public Combatant Attacker { get; }
        /// <summary>Steps already completed when the attack happens (0 = before the first step).</summary>
        public int StepIndex { get; }
        /// <summary>The conjuration that makes the attack (a conjured soldier), whose owner is <see cref="Attacker"/>; null for a creature's.</summary>
        public Combat.PowerZone Zone { get; }

        public ProvokedAttack(Combatant attacker, int stepIndex, Combat.PowerZone zone = null)
        {
            Attacker = attacker;
            StepIndex = stepIndex;
            Zone = zone;
        }

        public override string ToString() => Zone != null ? $"{Zone.Name} of {Attacker.Id} before step {StepIndex + 1}" : $"{Attacker.Id} before step {StepIndex + 1}";
    }

    public sealed class MoveResult
    {
        public bool Legal { get; internal set; }
        public string Reason { get; internal set; }
        /// <summary>Squares of movement spent.</summary>
        public int Cost { get; internal set; }
        public int Allowance { get; internal set; }
        public GridPos End { get; internal set; }
        /// <summary>An opportunity attack stopped the move early; <see cref="End"/> is where it stopped.</summary>
        public bool Stopped { get; internal set; }
        /// <summary>Triggered powers others could use in response to this move (Brief 05 §4 D7).</summary>
        public List<Content.TriggerOffer> Triggers { get; } = new List<Content.TriggerOffer>();
        /// <summary>Opportunity attacks the move provokes, in order; each enemy at most once.</summary>
        public IReadOnlyList<ProvokedAttack> Provoked { get; internal set; } = Array.Empty<ProvokedAttack>();

        internal static MoveResult Fail(string reason) => new MoveResult { Legal = false, Reason = reason };
        public override string ToString() => Legal ? $"legal, cost {Cost}/{Allowance}" : $"illegal: {Reason}";
    }

    /// <summary>
    /// Checks a creature's own movement one square at a time.
    /// Ref: 02 §3 "Basic Movement Rules (RC pp. 204–205)", "Terrain (RC pp. 205–208)"; 02 §9; 02 §8 Slowed, Prone,
    /// Immobilized; 10_runtime/01 Each Turn step 2a; Brief 04 §4 D3, D5.
    /// </summary>
    public static class Movement
    {
        /// <summary>
        /// Validates a move. <paramref name="path"/> is the mover's origin square after each step (not including the start).
        /// <paramref name="extraAllowance"/> adds squares (a double move's second speed, or a power's longer shift).
        /// </summary>
        public static MoveResult Validate(BattleGrid grid, Combatant mover, IReadOnlyList<GridPos> path, MoveMode mode,
            Combatant chargeTarget = null, int extraAllowance = 0)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (mover == null) throw new ArgumentNullException(nameof(mover));
            if (path == null) throw new ArgumentNullException(nameof(path));

            var conditions = mover.Conditions;
            bool prone = conditions.Has(Condition.Prone);
            if (conditions.Has(Condition.Immobilized) || conditions.Has(Condition.Restrained))
                return MoveResult.Fail("can't move while immobilized or restrained");
            if (prone && mode != MoveMode.Crawl) return MoveResult.Fail("a prone creature can only crawl");
            if (mode == MoveMode.Shift && !mover.CanShift) return MoveResult.Fail("can't shift right now");
            if (mode == MoveMode.Shift && EffectHooks.Pinned(grid, mover)) return MoveResult.Fail("pinned: two enemies are adjacent");
            if (mode == MoveMode.Crawl && !prone) return MoveResult.Fail("only a prone creature crawls");
            if (mode == MoveMode.Squeeze && mover.Size < CreatureSize.Large)
                return MoveResult.Fail("only Large or larger creatures can squeeze"); // Brief 04 §4 D5
            if (mode == MoveMode.Charge && chargeTarget == null) throw new ArgumentNullException(nameof(chargeTarget));

            int allowance = Allowance(mover, mode) + extraAllowance;
            var start = grid.PositionOf(mover);
            bool wasSqueezing = mover.Squeezing;
            if (mode == MoveMode.Squeeze) mover.Squeezing = true;
            try
            {
                return Walk(grid, mover, start, path, mode, chargeTarget, allowance);
            }
            finally
            {
                mover.Squeezing = wasSqueezing;
            }
        }

        /// <summary>
        /// Squares the move allows. Slowed makes speed 2 if higher; run still adds 2.
        /// Crawl and squeeze move half speed (rounded down). Shift is 1 square.
        /// </summary>
        public static int Allowance(Combatant mover, MoveMode mode)
        {
            int speed = Math.Max(0, Math.Max(mover.Speed, mover.FlySpeed) + mover.SpeedModifier);
            if (mover.Conditions.Has(Condition.Slowed)) speed = Math.Min(speed, 2);
            switch (mode)
            {
                case MoveMode.Shift: return 1 + Math.Max(0, mover.ShiftBonus);
                case MoveMode.Run: return speed + 2 + Combat.FeatsInCombat.SpeedBonus(mover, mode);
                case MoveMode.Charge: return speed > 0 ? speed + mover.ChargeSpeedBonus + Combat.FeatsInCombat.SpeedBonus(mover, mode) : 0;
                case MoveMode.Crawl:
                case MoveMode.Squeeze: return RulesMathHalf(speed);
                default: return speed;
            }
        }

        private static int RulesMathHalf(int speed) => Rules.RulesMath.FloorDiv(speed, 2);

        private static MoveResult Walk(BattleGrid grid, Combatant mover, GridPos start, IReadOnlyList<GridPos> path,
            MoveMode mode, Combatant chargeTarget, int allowance)
        {
            var provoked = new List<ProvokedAttack>();
            var alreadyProvoked = new HashSet<Combatant>();
            var alreadyProvokedZones = new HashSet<Combat.PowerZone>();
            bool provokes = mode != MoveMode.Shift;
            int cost = 0;
            var current = start;
            var startSpace = BattleGrid.SpaceAt(mover, start);
            GridRect? targetSpace = chargeTarget != null ? grid.SpaceOf(chargeTarget) : (GridRect?)null;

            for (int i = 0; i < path.Count; i++)
            {
                var next = path[i];
                int dx = next.X - current.X, dy = next.Y - current.Y;
                bool jump = (Math.Abs(dx) > 1 || Math.Abs(dy) > 1) && Combat.Zones.PortalExit(grid, mover, current) == next;
                if (!jump && (Math.Abs(dx) > 1 || Math.Abs(dy) > 1 || (dx == 0 && dy == 0)))
                    return MoveResult.Fail($"step {i + 1} isn't a move to a neighbouring square");

                var oldSpace = BattleGrid.SpaceAt(mover, current);
                var newSpace = BattleGrid.SpaceAt(mover, next);
                if (!grid.InBounds(newSpace)) return MoveResult.Fail($"step {i + 1} leaves the grid");

                var entered = newSpace.Squares().Where(p => !oldSpace.Contains(p)).ToList();
                if (!mover.Phasing)
                {
                    if (entered.Any(p => grid[p].Blocking)) return MoveResult.Fail($"step {i + 1} enters blocking terrain");
                    if (mover.FlySpeed == 0 && !jump && entered.Any(p => grid[p].DropFeet > 0)) return MoveResult.Fail($"step {i + 1} walks into a drop");
                    if (!jump && CutsCorner(grid, mover, current, dx, dy))
                        return MoveResult.Fail($"step {i + 1} cuts the corner of an obstacle");
                }

                foreach (var other in grid.OccupantsOf(newSpace, mover))
                {
                    if (oldSpace.Overlaps(grid.SpaceOf(other))) continue; // already sharing
                    if (other.IsAllyOf(mover)) continue;
                    if (!CanEnterEnemySpace(mover, other))
                        return MoveResult.Fail($"step {i + 1} enters {other.Id}'s space");
                }
                // Terrifying smite: "The target can't move nearer to you on its next turn".
                foreach (var held in mover.Effects.Where(e => e.CannotApproachId != null))
                {
                    var feared = grid.Combatants.FirstOrDefault(c => c.Id == held.CannotApproachId);
                    if (feared != null && grid.IsPlaced(feared)
                        && GridGeometry.PlainDistance(newSpace, grid.SpaceOf(feared)) < GridGeometry.PlainDistance(oldSpace, grid.SpaceOf(feared)))
                        return MoveResult.Fail($"step {i + 1} moves nearer to {feared.Id}");
                }

                // Knights of unyielding valor: "Enemies can't enter a square occupied by a conjured knight".
                if (!mover.Phasing && Combat.Zones.BlocksMover(grid, mover, newSpace) && !Combat.Zones.BlocksMover(grid, mover, oldSpace))
                    return MoveResult.Fail($"step {i + 1} enters a conjured knight's square");

                if (mode == MoveMode.Charge &&
                    GridGeometry.PlainDistance(newSpace, targetSpace.Value) >= GridGeometry.PlainDistance(oldSpace, targetSpace.Value))
                    return MoveResult.Fail($"step {i + 1} doesn't bring the charger closer"); // Brief 04 §4 D3

                // Opportunity attacks happen before the mover leaves its square (10_runtime/01 step 2a).
                if (provokes)
                {
                    var left = oldSpace.Squares().Where(p => !newSpace.Contains(p)).ToList();
                    foreach (var enemy in grid.Combatants)
                    {
                        if (enemy == mover || alreadyProvoked.Contains(enemy)) continue;
                        if (enemy.IsAllyOf(mover) && !enemy.Effects.Any(e => e.AttacksEveryone)) continue; // bewitching whispers
                        if (!CanMakeOpportunityAttacks(enemy) || !enemy.CanSeeCreature(mover)) continue; // invisible: 02 §6
                        if (!left.Any(sq => Threatens(grid, enemy, GridRect.Square(sq)))) continue;
                        // Underfoot: going into or out of a large creature's space doesn't provoke from that creature.
                        if (mover.HasFeat("underfoot") && enemy.Size >= CreatureSize.Large
                            && (newSpace.Overlaps(grid.SpaceOf(enemy)) || oldSpace.Overlaps(grid.SpaceOf(enemy)))) continue;
                        alreadyProvoked.Add(enemy);
                        provoked.Add(new ProvokedAttack(enemy, i));
                    }
                    // Astral defenders: a conjured soldier makes the opportunity attack for its owner.
                    foreach (var z in Combat.Zones.ProvokedByLeaving(grid, mover, left))
                        if (alreadyProvokedZones.Add(z)) provoked.Add(new ProvokedAttack(z.Owner, i, z));
                }

                int stepCost = 1;
                if (!mover.Phasing && !mover.IgnoresDifficultTerrain && !(mode == MoveMode.Shift && mover.WildStep) && mover.FlySpeed == 0 && entered.Any(p => grid[p].Difficult))
                {
                    if (mode == MoveMode.Shift && allowance < 2)
                        return MoveResult.Fail("can't shift into difficult terrain");
                    stepCost = 2;
                }
                stepCost += grid.ExtraMoveCost(entered); // a wall of fire
                cost += stepCost;
                if (cost > allowance) return MoveResult.Fail($"needs {cost} squares of movement, has {allowance}");
                current = next;
            }

            var endSpace = BattleGrid.SpaceAt(mover, current);
            if (mover.Phasing && grid.AnyBlocking(endSpace)) return MoveResult.Fail("can't end in blocking terrain");
            foreach (var other in grid.OccupantsOf(endSpace, mover))
            {
                if (mover.SharesSpaceWith(other)) continue; // close quarters
                var conds = other.Conditions;
                if (other.IsAllyOf(mover) ? !conds.Has(Condition.Prone) : !conds.Has(Condition.Helpless))
                    return MoveResult.Fail($"can't end the move in {other.Id}'s space");
            }
            if (mode == MoveMode.Charge && GridGeometry.PlainDistance(startSpace, endSpace) < 2)
                return MoveResult.Fail("a charge must end at least 2 squares from where it started");

            return new MoveResult { Legal = true, Cost = cost, Allowance = allowance, End = current, Provoked = provoked };
        }

        /// <summary>
        /// A diagonal step may not cross the corner of a blocking square: the squares swept by the two orthogonal
        /// halves of the step, outside the old and new spaces, must be clear.
        /// </summary>
        internal static bool CutsCorner(BattleGrid grid, Combatant mover, GridPos from, int dx, int dy)
        {
            if (dx == 0 || dy == 0 || mover.HasFeat("flanking-maneuver")) return false;
            var oldSpace = BattleGrid.SpaceAt(mover, from);
            var newSpace = BattleGrid.SpaceAt(mover, from.Offset(dx, dy));
            var a = BattleGrid.SpaceAt(mover, from.Offset(dx, 0));
            var b = BattleGrid.SpaceAt(mover, from.Offset(0, dy));
            return a.Squares().Concat(b.Squares())
                .Where(p => !oldSpace.Contains(p) && !newSpace.Contains(p))
                .Any(p => grid[p].Blocking);
        }

        /// <summary>An enemy's space can be entered if it is helpless or two size categories away (02 §3 Basic Movement Rules).</summary>
        public static bool CanEnterEnemySpace(Combatant mover, Combatant enemy) =>
            mover.Phasing
            || mover.SharesSpaceWith(enemy)
            || (mover.HasFeat("underfoot") && enemy.Size >= CreatureSize.Large)
            || mover.HasFeat("flanking-maneuver") // Flanking Maneuver (PHB p. 207)
            || enemy.Conditions.Has(Condition.Helpless)
            || Math.Abs(mover.Size.Category() - enemy.Size.Category()) >= 2;

        /// <summary>Not dead, able to take opportunity actions, able to see, not already used one this turn.</summary>
        public static bool CanMakeOpportunityAttacks(Combatant c) =>
            c.HitPoints.State != LifeState.Dead
            && c.Conditions.CanTakeImmediateOrOpportunityActions
            && c.Conditions.CanSee
            && !c.OpportunityActionUsedThisTurn;

        /// <summary>
        /// Whether <paramref name="enemy"/> threatens the given squares: adjacent to them, or within its reach if it
        /// has threatening reach (02 §9 Opportunity Attack). Reach counts around walls (Brief 04 §4 D2) and needs line of effect.
        /// </summary>
        public static bool Threatens(BattleGrid grid, Combatant enemy, GridRect squares)
        {
            var space = grid.SpaceOf(enemy);
            int reach = enemy.ThreateningReach ? Math.Max(1, enemy.Reach) : 1;
            if (GridGeometry.PathDistance(grid, space, squares) > reach) return false;
            return GridGeometry.LineOfEffect(grid, space, squares);
        }

        /// <summary>
        /// The path a creature takes when a power makes it move away from <paramref name="awayFrom"/> (cause fear: "The
        /// target moves its speed + your Charisma modifier away from you. The fleeing target avoids unsafe squares and
        /// difficult terrain if it can", cleric.md PHB p. 63). Brief 08 G7: every step ends farther from the user than the
        /// one before; paths that keep out of difficult terrain come first, then the one that ends farthest, then the one
        /// that provokes fewer opportunity attacks. Empty if it can't move.
        /// </summary>
        public static IReadOnlyList<GridPos> FleePath(BattleGrid grid, Combatant mover, GridRect awayFrom, int extraSquares)
        {
            int allowance = Allowance(mover, MoveMode.Walk) + extraSquares;
            var start = grid.PositionOf(mover);
            var candidates = new List<List<GridPos>>();
            var path = new List<GridPos>();

            void Walk(GridPos at, int cost)
            {
                if (path.Count > 0) candidates.Add(new List<GridPos>(path));
                int here = GridGeometry.PlainDistance(awayFrom, BattleGrid.SpaceAt(mover, at));
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var next = at.Offset(dx, dy);
                        var space = BattleGrid.SpaceAt(mover, next);
                        if (!grid.InBounds(space) || grid.AnyBlocking(space)) continue;
                        if (GridGeometry.PlainDistance(awayFrom, space) <= here) continue;
                        int step = (space.Squares().Any(p => grid[p].Difficult) && !mover.Phasing ? 2 : 1) + grid.ExtraMoveCost(space.Squares());
                        if (cost + step > allowance) continue;
                        path.Add(next);
                        Walk(next, cost + step);
                        path.RemoveAt(path.Count - 1);
                    }
            }
            Walk(start, 0);

            var ranked = candidates
                .Select(p => new
                {
                    Path = p,
                    Difficult = p.Any(q => BattleGrid.SpaceAt(mover, q).Squares().Any(s => grid[s].Difficult)),
                    Distance = GridGeometry.PlainDistance(awayFrom, BattleGrid.SpaceAt(mover, p[p.Count - 1])),
                })
                .OrderBy(x => x.Difficult).ThenByDescending(x => x.Distance).ThenBy(x => x.Path.Count);
            foreach (var x in ranked.GroupBy(x => (x.Difficult, x.Distance)))
            {
                // Among equally good ends, the legal path that provokes the fewest opportunity attacks.
                var best = x.Select(c => (c.Path, Result: Validate(grid, mover, c.Path, MoveMode.Walk, null, extraSquares)))
                    .Where(c => c.Result.Legal).OrderBy(c => c.Result.Provoked.Count).ThenBy(c => c.Path.Count).FirstOrDefault();
                if (best.Path != null) return best.Path;
            }
            return Array.Empty<GridPos>();
        }

        /// <summary>
        /// Enemies that get an opportunity attack when <paramref name="attacker"/> uses a ranged or area power:
        /// those it is adjacent to (02 §9 Opportunity Attack).
        /// </summary>
        public static IReadOnlyList<Combatant> ProvokedByRangedOrArea(BattleGrid grid, Combatant attacker)
        {
            var space = grid.SpaceOf(attacker);
            return grid.Combatants
                .Where(e => e != attacker && (!e.IsAllyOf(attacker) || e.Effects.Any(x => x.AttacksEveryone)) && CanMakeOpportunityAttacks(e) && e.CanSeeCreature(attacker)
                            && Threatens(grid, e, space))
                .ToList();
        }

        /// <summary>
        /// Stand up (move action): ends prone. If another creature shares the space, the creature also shifts to an
        /// adjacent unoccupied space; if none exists it can't stand. Returns the new origin, or null if it can't stand.
        /// Ref: 02 §9 Stand Up.
        /// </summary>
        public static GridPos? StandUpPosition(BattleGrid grid, Combatant c)
        {
            var pos = grid.PositionOf(c);
            var space = grid.SpaceOf(c);
            if (!grid.OccupantsOf(space, c).Any()) return pos;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var p = pos.Offset(dx, dy);
                var s = BattleGrid.SpaceAt(c, p);
                if (!grid.InBounds(s) || grid.AnyBlocking(s) || grid.OccupantsOf(s, c).Any()) continue;
                if (CutsCorner(grid, c, pos, dx, dy)) continue;
                return p;
            }
            return null;
        }
    }
}
