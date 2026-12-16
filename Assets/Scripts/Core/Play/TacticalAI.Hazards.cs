using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// How monsters weigh damaging walls, zones and conjurations when they move. Harm is the hit points a monster expects
    /// to lose (after its own resistances; a minion loses everything), for entering on the way and for where it stops.
    /// It takes a harm-free way to attack when there is one. Otherwise it pays up to an eighth of its hit points to attack
    /// now, up to half when no clean route gets it there within two moves, and any non-lethal amount only when there is no
    /// clean route at all and nothing to attack from where it stands. Heroes are not affected.
    /// </summary>
    public sealed partial class TacticalAI
    {
        /// <summary>A save-ends ongoing damage is expected to tick about twice.</summary>
        private const int OngoingTicks = 2;
        /// <summary>Extra squares a monster will walk to avoid harm: this much for any, plus up to the next for all its hit points.</summary>
        private const int HarmSquaresBase = 2, HarmSquaresPerLife = 20;
        private const int Unwalkable = 100000;

        private static int Life(Combatant me) => Math.Max(1, me.HitPoints.Current + me.HitPoints.Temporary);

        private static bool Harms(PowerZone z, Combatant me)
        {
            if (z.Owner == null || z.Owner.HitPoints.State == LifeState.Dead) return false;
            bool enemys = !me.IsAllyOf(z.Owner) && me != z.Owner;
            return (z.Def.EnterOrStartDamage != null && (enemys || !z.Def.DamageEnemiesOnly))
                   || z.Def.StartAdjacentDamage != null
                   || (z.Def.EndAdjacentAttack != null && z.Def.EndAdjacentHit != null && !z.Def.AttackOnProvoke && enemys)
                   || z.Def.EndMoveImmobilizes;
        }

        /// <summary>Whether this creature has to watch where it walks: a monster with a zone in play that can hurt it.</summary>
        private static bool Wary(BattleGrid grid, Combatant me) =>
            me.Side == Scenario.MonsterSide && grid.Zones.Count > 0 && grid.Zones.Any(z => Harms(z, me));

        private static int ExpectedDamage(PowerZone z, EffectStep step, Combatant me)
        {
            double amount = step.Flat;
            if (!string.IsNullOrEmpty(step.Dice) && DiceExpression.TryParse(step.Dice, out var dice)) amount += (dice.Minimum + dice.Maximum) / 2.0;
            if (step.Ability != null) amount += z.Owner.AbilityModifier(step.Ability.Value);
            int raw = Math.Max(z.Def.DamageMinimum, Math.Max(0, (int)amount));
            int final = DamageCalculator.Calculate(new DamageInstance(raw, step.Types, DamageSource.Other), me.Traits, me.IsMinion,
                me.IsInsubstantial, me.Conditions.ResistAll).Final;
            return final > 0 && me.IsMinion ? Life(me) : final;
        }

        /// <summary>The damage of being caught in the zone once, with its ongoing damage.</summary>
        private static int Caught(PowerZone z, Combatant me)
        {
            int harm = ExpectedDamage(z, z.Def.EnterOrStartDamage, me);
            if (harm > 0 && z.Def.EnterOrStartOngoing > 0 && !me.IsMinion) harm += OngoingTicks * z.Def.EnterOrStartOngoing;
            return harm;
        }

        /// <summary>Harm taken on one step: each zone it enters that hurts on entering.</summary>
        private static int EntryHarm(BattleGrid grid, Combatant me, GridPos from, GridPos to)
        {
            var before = BattleGrid.SpaceAt(me, from);
            var after = BattleGrid.SpaceAt(me, to);
            int harm = 0;
            foreach (var z in grid.Zones)
            {
                if (z.Def.EnterOrStartDamage == null || z.Def.DamageAtStartOnly || z.Def.DamageAtEndOfTurn || !Harms(z, me)) continue;
                if (!after.Overlaps(z.Area) || before.Overlaps(z.Area) || (z.Def.OncePerTurn && z.DamagedThisTurn.Contains(me))) continue;
                harm += Caught(z, me);
            }
            return harm;
        }

        /// <summary>Harm to expect from stopping at a square: what hits it there before or as its next turn starts.</summary>
        private static int StandHarm(BattleGrid grid, Combatant me, GridPos at)
        {
            var space = BattleGrid.SpaceAt(me, at);
            int harm = 0;
            foreach (var z in grid.Zones)
            {
                if (!Harms(z, me)) continue;
                bool inside = space.Overlaps(z.Area);
                bool beside = !inside && GridGeometry.Adjacent(space, z.Area);
                if (inside && z.Def.EnterOrStartDamage != null && (!z.Def.DamageEnemiesOnly || !me.IsAllyOf(z.Owner))) harm += Caught(z, me);
                if (beside && z.Def.StartAdjacentDamage != null) harm += ExpectedDamage(z, z.Def.StartAdjacentDamage, me);
                // A guardian's attack on those ending their turn next to it: counted as hitting half the time.
                if ((inside || beside) && z.Def.EndAdjacentAttack != null && z.Def.EndAdjacentHit != null && !z.Def.AttackOnProvoke
                    && !me.IsAllyOf(z.Owner))
                    harm += me.IsMinion ? Life(me) / 2 : ExpectedDamage(z, z.Def.EndAdjacentHit, me) / 2;
                // Web: stuck is only a problem with nothing to hit from there.
                if (inside && z.Def.EndMoveImmobilizes && !Enemies(grid, me).Any(e => AdjacentAt(grid, me, at, e)))
                    harm += Life(me) / 4;
            }
            return harm;
        }

        /// <summary><see cref="Pathfinder.Reachable"/> for the computer: a wary monster also gets the least harmful way to each square.</summary>
        private static Dictionary<GridPos, PathOption> Paths(BattleGrid grid, Combatant me, MoveMode mode, int extra = 0, Combatant charge = null) =>
            Pathfinder.Reachable(grid, me, mode, extra, charge,
                Wary(grid, me) ? (from, to) => EntryHarm(grid, me, from, to) : (Func<GridPos, GridPos, int>)null);

        private static int TotalHarm(BattleGrid grid, Combatant me, PathOption o) => o.Harm + StandHarm(grid, me, o.Destination);

        /// <summary>For optional movement (shifts, stepping back): the squares that leave a monster no worse off than staying.</summary>
        private static IEnumerable<PathOption> NoWorse(BattleGrid grid, Combatant me, IEnumerable<PathOption> options)
        {
            if (!Wary(grid, me)) return options;
            int limit = StandHarm(grid, me, grid.PositionOf(me));
            return options.Where(o =>
            {
                int harm = TotalHarm(grid, me, o);
                return harm == 0 || (harm <= limit && harm < Life(me));
            });
        }

        private static bool CanAttackFrom(BattleGrid grid, Combatant me, GridPos at, List<Combatant> enemies) =>
            me.PowerDefinitions.Where(p => p.Attack != null && !p.IsBullRush && !p.IsTriggered && me.Powers.IsAvailable(p.Id))
                .Any(p => p.Range.AttackKind == AttackKind.Melee
                    ? enemies.Any(e => AdjacentAt(grid, me, at, e))
                    : (p.Range.AttackKind == AttackKind.Ranged || p.Range.Kind == RangeKind.MeleeOrRangedWeapon) && enemies.Any(e => CanTargetFrom(grid, me, at, p, e)));

        private static int HarmSquares(Combatant me, int harm) =>
            harm <= 0 ? 0 : harm >= Life(me) ? Unwalkable / 10 : HarmSquaresBase + HarmSquaresPerLife * harm / Life(me);

        /// <summary>
        /// Squares of movement from each square to one next to an enemy, ignoring creatures. Entering a harmful zone costs
        /// extra squares, or is impossible when <paramref name="clean"/>.
        /// </summary>
        private static Dictionary<GridPos, int> WayToEnemies(BattleGrid grid, Combatant me, List<Combatant> enemies, bool clean)
        {
            bool Fits(GridPos p)
            {
                var space = BattleGrid.SpaceAt(me, p);
                return grid.InBounds(space) && (me.Phasing || !grid.AnyBlocking(space));
            }
            var dist = new Dictionary<GridPos, int>();
            var queue = new SortedSet<(int d, int y, int x)>();
            for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                var p = new GridPos(x, y);
                if (!Fits(p) || !enemies.Any(e => AdjacentAt(grid, me, p, e))) continue;
                dist[p] = 0;
                queue.Add((0, y, x));
            }
            while (queue.Count > 0)
            {
                var (d, y, x) = queue.Min;
                queue.Remove(queue.Min);
                var to = new GridPos(x, y);
                var space = BattleGrid.SpaceAt(me, to);
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var from = to.Offset(dx, dy);
                    if ((dx == 0 && dy == 0) || !Fits(from)) continue;
                    if (!me.Phasing && Movement.CutsCorner(grid, me, from, -dx, -dy)) continue;
                    var old = BattleGrid.SpaceAt(me, from);
                    var entered = space.Squares().Where(q => !old.Contains(q)).ToList();
                    int step = 1 + grid.ExtraMoveCost(entered);
                    if (!me.Phasing && !me.IgnoresDifficultTerrain && me.FlySpeed == 0 && entered.Any(q => grid[q].Difficult)) step++;
                    int harm = EntryHarm(grid, me, from, to);
                    if (harm > 0 && clean) continue;
                    int next = d + step + HarmSquares(me, harm);
                    if (dist.TryGetValue(from, out var cur))
                    {
                        if (cur <= next) continue;
                        queue.Remove((cur, from.Y, from.X));
                    }
                    dist[from] = next;
                    queue.Add((next, from.Y, from.X));
                }
            }
            return dist;
        }

        /// <summary><see cref="Approach"/> for a wary monster.</summary>
        private CombatCommand ApproachWarily(CombatSession s, Combatant me, List<Combatant> enemies, bool artillery)
        {
            var grid = s.Grid;
            if (!artillery && enemies.Any(e => Adjacent(grid, me, e))) return null;
            var here = grid.PositionOf(me);
            var options = Paths(grid, me, MoveMode.Walk).Values
                .Select(o => (path: o, harm: TotalHarm(grid, me, o)))
                .Where(o => o.harm < Life(me)).ToList();

            var ranged = me.PowerDefinitions.Where(p => p.Attack != null && (p.Range.AttackKind == AttackKind.Ranged || p.Range.Kind == RangeKind.MeleeOrRangedWeapon)).ToList();
            var attacking = options.Where(o => artillery
                    ? !enemies.Any(e => AdjacentAt(grid, me, o.path.Destination, e)) && ranged.Any(p => enemies.Any(e => CanTargetFrom(grid, me, o.path.Destination, p, e)))
                    : enemies.Any(e => AdjacentAt(grid, me, o.path.Destination, e)))
                .OrderBy(o => o.harm).ThenBy(o => o.path.Risk)
                .ThenByDescending(o => artillery
                    ? NearestEnemy(grid, me, o.path.Destination, enemies)
                    : enemies.Max(e => AdjacentAt(grid, me, o.path.Destination, e) ? FlankScore(grid, me, o.path.Destination, e) : 0))
                .ThenBy(o => o.path.Cost).ToList();
            if (attacking.Count > 0)
            {
                var best = attacking[0];
                bool worth = best.harm <= Life(me) / 8;
                if (!worth)
                {
                    var clean = WayToEnemies(grid, me, enemies, clean: true);
                    int way = clean.TryGetValue(here, out var w) ? w : Unwalkable;
                    worth = way >= Unwalkable
                        ? best.harm <= Life(me) / 2 || !CanAttackFrom(grid, me, here, enemies)
                        : way > 2 * Movement.Allowance(me, MoveMode.Walk) && best.harm <= Life(me) / 2;
                }
                if (worth) return CombatCommand.Move(best.path.Path);
            }

            // Get closer by the way that costs least, counting what the zones would do; stay put if nothing is better.
            var field = WayToEnemies(grid, me, enemies, clean: false);
            int Score(GridPos at, int harm) => HarmSquares(me, harm) + (field.TryGetValue(at, out var d) ? d : Unwalkable);
            int stay = Score(here, StandHarm(grid, me, here));
            var closer = options.Where(o => Score(o.path.Destination, o.harm) < stay)
                .OrderBy(o => Score(o.path.Destination, o.harm)).ThenBy(o => o.path.Risk).ThenBy(o => o.path.Cost)
                .Select(o => o.path).FirstOrDefault();
            return closer == null ? null : CombatCommand.Move(closer.Path);
        }

        /// <summary>
        /// A monster standing where it will be hurt steps out, shifting if that is enough. <paramref name="keepAttack"/>:
        /// only to a square it can still attack from.
        /// </summary>
        private CombatCommand LeaveHazard(CombatSession s, Combatant me, List<Combatant> enemies, bool keepAttack)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            // Before attacking, never pay for the step with the attack itself.
            if (!(keepAttack ? budget.CanMoveAndStillAct : budget.CanTake(ActionType.Move)) || !Wary(grid, me)) return null;
            int now = StandHarm(grid, me, grid.PositionOf(me));
            if (now == 0) return null;
            var best = new[] { MoveMode.Shift, MoveMode.Walk }
                .SelectMany(mode => Paths(grid, me, mode).Values.Select(o => (mode, path: o, harm: TotalHarm(grid, me, o))))
                .Where(o => o.harm < now && o.harm < Life(me))
                // An opportunity attack is only risked to get away from a lot of harm.
                .Where(o => o.path.Risk == 0 || now - o.harm >= Life(me) / 4)
                .Where(o => !keepAttack || CanAttackFrom(grid, me, o.path.Destination, enemies))
                .OrderBy(o => o.harm).ThenBy(o => o.path.Risk)
                .ThenBy(o => NearestEnemyPath(grid, me, o.path.Destination, enemies)).ThenBy(o => o.path.Cost)
                .ThenBy(o => o.path.Destination.Y).ThenBy(o => o.path.Destination.X)
                .FirstOrDefault();
            if (best.path == null) return null;
            var cmd = CombatCommand.Move(best.path.Path, best.mode);
            return _refused.Contains(cmd.ToString()) ? null : cmd;
        }
    }
}
