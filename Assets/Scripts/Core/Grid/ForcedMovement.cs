using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Grid
{
    public enum ForcedMoveKind
    {
        Pull,
        Push,
        Slide,
    }

    public sealed class ForcedMoveResult
    {
        public bool Legal { get; internal set; }
        public string Reason { get; internal set; }
        /// <summary>Index into the path of the first step that enters hindering terrain, or -1.
        /// The target saves immediately before that step.</summary>
        public int HinderingStepIndex { get; internal set; } = -1;
        public GridPos End { get; internal set; }

        internal static ForcedMoveResult Fail(string reason) => new ForcedMoveResult { Legal = false, Reason = reason };
        public override string ToString() => Legal ? $"legal, ends at {End}" : $"illegal: {Reason}";
    }

    /// <summary>
    /// Pull, push and slide. Ref: 02 §3 "Forced Movement (RC pp. 211–213)", "Forced Movement and Terrain (DMG p. 44)";
    /// Brief 04 §4 D3 (closer and farther use the plain square count), D4 (what a push moves away from).
    /// </summary>
    public static class ForcedMovement
    {
        /// <summary>
        /// Checks a forced move. <paramref name="source"/> is what pulls or pushes: the user's space, or an area burst's
        /// origin square (D4). <paramref name="path"/> is the target's origin after each step; it may be shorter than
        /// <paramref name="maxDistance"/>, or empty.
        /// </summary>
        public static ForcedMoveResult Validate(BattleGrid grid, Combatant target, ForcedMoveKind kind, GridRect source,
            int maxDistance, IReadOnlyList<GridPos> path)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (!target.CanBeForceMoved) return ForcedMoveResult.Fail("restrained creatures can't be moved");
            if (path.Count > maxDistance) return ForcedMoveResult.Fail($"moves {path.Count} squares, at most {maxDistance}");

            var current = grid.PositionOf(target);
            int hindering = -1;
            for (int i = 0; i < path.Count; i++)
            {
                var next = path[i];
                int dx = next.X - current.X, dy = next.Y - current.Y;
                if (Math.Abs(dx) > 1 || Math.Abs(dy) > 1 || (dx == 0 && dy == 0))
                    return ForcedMoveResult.Fail($"step {i + 1} isn't a move to a neighbouring square");
                var oldSpace = BattleGrid.SpaceAt(target, current);
                var newSpace = BattleGrid.SpaceAt(target, next);
                if (!grid.InBounds(newSpace)) return ForcedMoveResult.Fail($"step {i + 1} leaves the grid");
                // Every square of the path must be one the target could normally occupy.
                if (grid.AnyBlocking(newSpace)) return ForcedMoveResult.Fail($"step {i + 1} enters blocking terrain");
                if (Movement.CutsCorner(grid, target, current, dx, dy))
                    return ForcedMoveResult.Fail($"step {i + 1} cuts the corner of an obstacle");
                if (grid.OccupantsOf(newSpace, target).Any())
                    return ForcedMoveResult.Fail($"step {i + 1} enters an occupied square");
                if (Combat.Zones.BlocksMover(grid, target, newSpace)) return ForcedMoveResult.Fail($"step {i + 1} enters a conjured knight's square");

                int before = GridGeometry.PlainDistance(oldSpace, source);
                int after = GridGeometry.PlainDistance(newSpace, source);
                if (kind == ForcedMoveKind.Pull && after >= before) return ForcedMoveResult.Fail($"step {i + 1} isn't closer");
                if (kind == ForcedMoveKind.Push && after <= before) return ForcedMoveResult.Fail($"step {i + 1} isn't farther");

                if (hindering < 0 && newSpace.Squares().Where(p => !oldSpace.Contains(p)).Any(p => grid[p].Hindering))
                    hindering = i;
                current = next;
            }
            return new ForcedMoveResult { Legal = true, End = current, HinderingStepIndex = hindering };
        }

        /// <summary>
        /// Carries out a legal forced move. Before entering hindering terrain the target makes a saving throw
        /// (10 or higher, plus its save bonus); on a success it falls prone in the last safe square and the move ends.
        /// Returns the square where the target ends up.
        /// </summary>
        public static GridPos Apply(BattleGrid grid, Combatant target, ForcedMoveResult result,
            IReadOnlyList<GridPos> path, IRandomProvider random)
        {
            if (result == null || !result.Legal) throw new InvalidOperationException("Only a legal forced move can be applied.");
            var end = result.End;
            if (result.HinderingStepIndex >= 0)
            {
                int natural = Dice.RollD20(random);
                if (natural + target.SaveBonus >= 10)
                {
                    end = result.HinderingStepIndex == 0 ? grid.PositionOf(target) : path[result.HinderingStepIndex - 1];
                    target.SetProne(true);
                }
                else Fall(grid, target, end, random);
            }
            grid.Place(target, end);
            return end;
        }

        /// <summary>Falling into a drop: 1d10 per 10 feet and prone, unless no damage is taken (02 "Falling (RC p. 209)").
        /// Flying creatures don't fall.</summary>
        private static void Fall(BattleGrid grid, Combatant target, GridPos end, IRandomProvider random)
        {
            if (target.FlySpeed > 0) return;
            int feet = 0;
            foreach (var p in BattleGrid.SpaceAt(target, end).Squares())
                if (grid[p].DropFeet > feet) feet = grid[p].DropFeet;
            int damage = Falling.Damage(random, feet);
            if (damage == 0) return;
            target.TakeDamage(new DamageInstance(damage, DamageTypes.None, DamageSource.Other));
            target.SetProne(true);
        }
    }

    /// <summary>
    /// Ref: 02 §3 "Teleportation (RC pp. 213–214)". Ignores everything between; the destination must be unoccupied,
    /// big enough and in the user's line of sight. Immobilized and restrained creatures can teleport.
    /// </summary>
    public static class Teleport
    {
        /// <param name="user">The creature whose line of sight matters (the teleporter, or the power's user).</param>
        public static bool CanTeleport(BattleGrid grid, Combatant user, Combatant target, GridPos destination, out string reason, bool needSight = true)
        {
            var space = BattleGrid.SpaceAt(target, destination);
            reason = null;
            if (!grid.InBounds(space)) reason = "the destination is off the grid";
            else if (grid.AnyBlocking(space)) reason = "the destination isn't big enough";
            else if (grid.OccupantsOf(space, target).Any()) reason = "the destination is occupied";
            else if (Combat.Zones.BlocksMover(grid, target, space)) reason = "a conjured knight is there";
            else if (needSight && (!user.Conditions.CanSee || !GridGeometry.LineOfSight(grid, grid.SpaceOf(user), space)))
                reason = "no line of sight to the destination";
            return reason == null;
        }

        /// <summary>Whether arriving at the destination puts the target in hindering terrain (it gets a saving throw to negate it).</summary>
        public static bool ArrivesInHinderingTerrain(BattleGrid grid, Combatant target, GridPos destination) =>
            BattleGrid.SpaceAt(target, destination).Squares().Any(p => grid[p].Hindering);
    }
}
