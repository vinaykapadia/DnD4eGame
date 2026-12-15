using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// How the computer plays a hero's utility powers (the ones with no attack roll of their own): party buffs (bless, shield of
    /// faith, sacred circle), self defences (blur, mirror image, invisibility, expeditious retreat), healing beyond the
    /// minor-action kind (cure wounds, sanctuary, divine aid, divine vigor), dispel magic on a hostile zone or conjuration, and
    /// the warlord's knight's move. Like the rest of the tactics it only issues commands a player could.
    /// Not played: resistance (needs a damage type), shadow form (gives up the standard action), the stealth powers
    /// (fleeting ghost, shadow stride, chameleon), levitate and the other skill powers, walls and the aura powers.
    /// </summary>
    public sealed partial class TacticalAI
    {
        private CombatCommand HeroUtility(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacent)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            if (enemies.Count == 0 || !grid.IsPlaced(me)) return null;
            CombatCommand c;
            if ((c = Ok(DispelHostile(s, me))) != null) return c;
            if ((c = Ok(HealOrProtect(s, me, enemies))) != null) return c;
            if ((c = Ok(Buffs(s, me, enemies, adjacent))) != null) return c;
            if ((c = Ok(KnightsMove(s, me, enemies))) != null) return c;
            if ((c = Ok(RetreatShift(s, me, enemies, adjacent))) != null) return c;
            return null;
        }

        private static IEnumerable<PowerDefinition> UtilityPowers(Combatant me, ActionType action) =>
            me.PowerDefinitions.Where(p => p.Attack == null && !p.IsTriggered && me.Powers.IsAvailable(p.Id) && Encounter.ToActionType(p.Action) == action);

        private static bool HasStep(PowerDefinition p, StepKind kind) => p.Effect.Any(st => st.Kind == kind);

        /// <summary>A fight worth a daily or encounter buff: two enemies that aren't minions, or a hurt hero, with one close by.</summary>
        private static bool BuffWorthy(BattleGrid grid, Combatant me, List<Combatant> enemies, int within)
        {
            bool real = enemies.Count(e => !e.IsMinion) >= 2 || me.HitPoints.IsBloodied;
            return real && enemies.Any(e => Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e)) <= within);
        }

        private static List<Combatant> PartyOf(BattleGrid grid, Combatant me) =>
            grid.Combatants.Where(a => a.IsAllyOf(me) && grid.IsPlaced(a) && a.HitPoints.State != LifeState.Dead).ToList();

        // ---- Dispel magic ----

        /// <summary>Dispel magic (standard): an enemy's zone or conjuration that has one of ours inside it or next to it.</summary>
        private CombatCommand DispelHostile(CombatSession s, Combatant me)
        {
            var grid = s.Grid;
            if (!s.Encounter.Budget.CanTake(ActionType.Standard) || grid.Zones.Count == 0) return null;
            foreach (var p in me.PowerDefinitions.Where(p => p.Target.Kind == TargetKind.ConjurationOrZone && me.Powers.IsAvailable(p.Id)))
            {
                var best = grid.Zones.Where(z => z.Owner != null && !z.Owner.IsAllyOf(me) && PowerResolver.CheckUse(grid, me, p, Array.Empty<Combatant>(), null, null, z) == null)
                    .Select(z => (z, hurt: Hurting(grid, me, z)))
                    .Where(x => x.hurt > 0)
                    .OrderByDescending(x => x.hurt).ThenBy(x => x.z.Id, StringComparer.Ordinal).FirstOrDefault();
                if (best.z != null) return CombatCommand.PowerOnZone(p.Id, best.z);
            }
            return null;
        }

        /// <summary>How many of our creatures a hostile zone or conjuration is bothering: in its area, or next to a conjuration.</summary>
        private static int Hurting(BattleGrid grid, Combatant me, PowerZone z)
        {
            var area = z.Conjuration ? new GridRect(z.Area.X - 1, z.Area.Y - 1, z.Area.Width + 2, z.Area.Height + 2) : z.Area;
            return PartyOf(grid, me).Count(a => grid.SpaceOf(a).Overlaps(area));
        }

        // ---- Healing and protecting ----

        private static int NeedFor(Combatant a)
        {
            if (a.HitPoints.State == LifeState.Dead) return 0;
            if (a.HitPoints.State == LifeState.Dying) return 3;
            return a.HitPoints.Current <= a.HitPoints.Maximum / 4 ? 2 : 0;
        }

        /// <summary>
        /// Standard-action cures (cure light wounds and the like) on a dying ally or one at a quarter of its hit points; mass cures
        /// when two or more allies are bloodied; sanctuary on a nearly down ally still in the fight; divine aid on an ally held by a
        /// save-ends effect; divine vigor once second wind is spent.
        /// </summary>
        private CombatCommand HealOrProtect(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            var party = PartyOf(grid, me);
            // Minor: regain second wind (divine vigor) once it is spent and we are bloodied.
            if (budget.CanTake(ActionType.Minor) && me.HitPoints.IsBloodied && me.SecondWindUsed)
                foreach (var p in UtilityPowers(me, ActionType.Minor).Where(p => HasStep(p, StepKind.RegainSecondWind)))
                    if (PowerResolver.CheckUse(grid, me, p, new[] { me }) == null) return CombatCommand.Power(p.Id, me);
            if (!budget.CanTake(ActionType.Standard)) return null;

            foreach (var p in UtilityPowers(me, ActionType.Standard).Where(p => HasStep(p, StepKind.HealAsSurge)))
            {
                if (PowerResolver.UsesArea(p))
                {
                    var area = PowerResolver.AreaChoices(grid, me, p).FirstOrDefault();
                    var hurt = PowerResolver.AreaTargets(grid, me, p, area).Where(a => a.IsAllyOf(me) || a == me).ToList();
                    if (hurt.Count(a => a.HitPoints.IsBloodied) >= 2 && hurt.Any(a => NeedFor(a) > 0)
                        && PowerResolver.CheckUse(grid, me, p, hurt, area) == null)
                        return CombatCommand.PowerInArea(p.Id, area, hurt.ToArray());
                    continue;
                }
                foreach (var a in party.Where(a => NeedFor(a) > 0).OrderByDescending(NeedFor).ThenBy(a => a.HitPoints.Current).ThenBy(a => a.Id, StringComparer.Ordinal))
                    if (PowerResolver.CheckUse(grid, me, p, new[] { a }) == null) return CombatCommand.Power(p.Id, a);
            }
            // Sanctuary: an ally at a quarter of its hit points that is in the fight (a dying one can't use it).
            foreach (var p in UtilityPowers(me, ActionType.Standard).Where(p => p.Effect.Any(st => st.Kind == StepKind.DefenseModifier && st.EndsOnAttack)))
            {
                var a = party.Where(x => NeedFor(x) == 2 && enemies.Any(e => Targeting.Range(grid, grid.SpaceOf(x), grid.SpaceOf(e)) <= 6))
                    .OrderBy(x => x.HitPoints.Current).ThenBy(x => x.Id, StringComparer.Ordinal).FirstOrDefault(x => PowerResolver.CheckUse(grid, me, p, new[] { x }) == null);
                if (a != null) return CombatCommand.Power(p.Id, a);
            }
            // Divine aid: a saving throw for an ally under a harmful save-ends effect.
            foreach (var p in UtilityPowers(me, ActionType.Standard).Where(p => HasStep(p, StepKind.SavingThrow) && p.Target.Kind != TargetKind.None))
            {
                var a = party.Where(x => CombatSession.IsUp(x) && x.Effects.Any(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial))
                    .OrderByDescending(x => x.Effects.Count(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial)).ThenBy(x => x.Id, StringComparer.Ordinal)
                    .FirstOrDefault(x => PowerResolver.CheckUse(grid, me, p, new[] { x }) == null);
                if (a != null) return CombatCommand.Power(p.Id, a);
            }
            return null;
        }

        // ---- Buffs ----

        /// <summary>
        /// Party buffs (bless, shield of faith: two or more allies in the burst; sacred and hallowed circle likewise, on the
        /// spot), self defences (blur, mirror image) once an enemy is close, invisibility for a bloodied hero in range of enemies.
        /// </summary>
        private CombatCommand Buffs(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacent)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            if (budget.CanTake(ActionType.Minor))
                foreach (var p in UtilityPowers(me, ActionType.Minor))
                {
                    if (p.Usage == PowerUsage.AtWill) continue;
                    if (p.Target.Kind == TargetKind.SelfAndAllies && p.Effect.All(st => st.Kind == StepKind.AttackModifier || st.Kind == StepKind.DefenseModifier))
                    {
                        if (!BuffWorthy(grid, me, enemies, 12)) continue;
                        if (PowerResolver.UsesArea(p))
                        {
                            var area = PowerResolver.AreaChoices(grid, me, p).FirstOrDefault();
                            var caught = PowerResolver.AreaTargets(grid, me, p, area);
                            int n = caught.Count(a => a.IsAllyOf(me) || a == me);
                            if (n >= 2 && PowerResolver.CheckUse(grid, me, p, caught, area) == null) return CombatCommand.PowerInArea(p.Id, area, caught.ToArray());
                        }
                        else if (PowerResolver.CheckUse(grid, me, p, new[] { me }) == null) return CombatCommand.Power(p.Id, me);
                    }
                    else if (p.Target.Kind == TargetKind.Self && p.Effect.Count > 0
                             && p.Effect.All(st => st.Kind == StepKind.MirrorImage || st.Kind == StepKind.UnseenBeyond || st.Kind == StepKind.DefenseModifier))
                    {
                        if (BuffWorthy(grid, me, enemies, 8) && PowerResolver.CheckUse(grid, me, p, new[] { me }) == null) return CombatCommand.Power(p.Id, me);
                    }
                }
            if (!budget.CanTake(ActionType.Standard)) return null;
            foreach (var p in UtilityPowers(me, ActionType.Standard))
            {
                // Sacred circle, hallowed circle: a zone that helps whoever stands in it, put down where two of us are.
                var zone = PowerResolver.AreaZoneOf(p);
                if (zone != null && zone.DefenseBonus > 0 && PowerResolver.UsesArea(p))
                {
                    if (!BuffWorthy(grid, me, enemies, 8)) continue;
                    foreach (var area in PowerResolver.AreaChoices(grid, me, p))
                    {
                        var inside = PartyOf(grid, me).Count(a => grid.SpaceOf(a).Overlaps(area));
                        if (inside >= 2 && !enemies.Any(e => grid.SpaceOf(e).Overlaps(area)) && PowerResolver.CheckUse(grid, me, p, PowerResolver.AreaTargets(grid, me, p, area), area) == null)
                            return CombatCommand.PowerInArea(p.Id, area);
                    }
                    continue;
                }
                // Invisibility: a bloodied hero whose enemies are in reach of it, who would rather not be hit (the computer never sustains it).
                if (HasStep(p, StepKind.Invisible) && p.Target.Kind == TargetKind.SelfOrAlly && me.HitPoints.IsBloodied && !adjacent
                    && enemies.Count(e => !e.IsMinion) >= 2 && enemies.Any(e => Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e)) <= 8)
                    && PowerResolver.CheckUse(grid, me, p, new[] { me }) == null)
                    return CombatCommand.Power(p.Id, me);
            }
            return null;
        }

        // ---- Knight's move ----

        /// <summary>
        /// Knight's move and the like (move action; the ally takes a free move): a melee ally who isn't next to an enemy and can't
        /// reach one with its own move gets walked to a square next to one, flanking if it can, without opportunity attacks.
        /// </summary>
        private CombatCommand KnightsMove(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            if (!s.Encounter.Budget.CanTake(ActionType.Move) || MovedThisTurn(s, me)) return null;
            foreach (var p in UtilityPowers(me, ActionType.Move).Where(p => HasStep(p, StepKind.AllyMove)))
                foreach (var ally in PartyOf(grid, me).Where(a => a != me && CombatSession.IsUp(a) && !KeepsDistanceSafe(a) && !enemies.Any(e => Adjacent(grid, a, e)))
                             .OrderBy(a => a.Id, StringComparer.Ordinal))
                {
                    if (PowerResolver.CheckUse(grid, me, p, new[] { ally }) != null) continue;
                    var reach = Pathfinder.Reachable(grid, ally, MoveMode.Walk);
                    // Already within its own move of an enemy: it will get there by itself.
                    if (reach.Values.Any(o => o.Risk == 0 && enemies.Any(e => AdjacentAt(grid, ally, o.Destination, e)))) continue;
                    // Otherwise the free move gets it close enough to arrive with its own: the safe square nearest an enemy.
                    int hereDistance = NearestEnemyPath(grid, ally, grid.PositionOf(ally), enemies);
                    var farther = reach.Values.Where(o => o.Risk == 0)
                        .OrderBy(o => NearestEnemyPath(grid, ally, o.Destination, enemies)).ThenBy(o => o.Cost)
                        .ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).FirstOrDefault();
                    if (farther == null) continue;
                    int there = NearestEnemyPath(grid, ally, farther.Destination, enemies);
                    if (there >= hereDistance || there > ally.Speed + 1) continue;
                    _plannedShift = farther.Path;
                    return Moving(s, me, CombatCommand.Power(p.Id, ally));
                }
            return null;
        }

        // ---- Expeditious retreat ----

        /// <summary>A ranged, bloodied hero in melee shifts out with expeditious retreat (a shift of twice its speed, move action).</summary>
        private CombatCommand RetreatShift(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacent)
        {
            var grid = s.Grid;
            if (!adjacent || !KeepsDistance(me) || !me.HitPoints.IsBloodied || !s.Encounter.Budget.CanTake(ActionType.Move) || MovedThisTurn(s, me)) return null;
            foreach (var p in UtilityPowers(me, ActionType.Move).Where(p => p.Effect.Count == 1 && p.Effect[0].Kind == StepKind.Shift && p.Effect[0].Applies == StepTarget.User && p.Effect[0].SpeedTimes > 1))
            {
                int distance = me.Speed * p.Effect[0].SpeedTimes;
                var best = Pathfinder.Reachable(grid, me, MoveMode.Shift, distance - Movement.Allowance(me, MoveMode.Shift)).Values
                    .Where(o => o.Path.Count <= distance && o.Risk == 0 && !enemies.Any(e => AdjacentAt(grid, me, o.Destination, e)))
                    .OrderByDescending(o => NearestEnemy(grid, me, o.Destination, enemies)).ThenBy(o => o.Cost)
                    .ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).FirstOrDefault();
                if (best != null && PowerResolver.CheckUse(grid, me, p, new[] { me }) == null)
                    return Moving(s, me, UseShift(p, best.Path));
            }
            return null;
        }

        // ---- Moving a cloud ----

        /// <summary>
        /// A zone that fills an area and can be moved as a move action (stinking cloud): to where it covers the most enemies and
        /// none of ours.
        /// </summary>
        private static CombatCommand MoveAreaZones(CombatSession s, Combatant me)
        {
            var grid = s.Grid;
            foreach (var z in grid.Zones.Where(z => z.Owner == me && !z.Conjuration && !z.Def.MoveOnSustain && z.Def.MoveDistance > 0 && Zones.CanMoveNow(grid, z)).ToList())
            {
                if (!s.Encounter.Budget.CanTake(Encounter.ToActionType(z.Def.MoveAction))) continue;
                int Score(GridRect a)
                {
                    int foes = Enemies(grid, me).Count(e => grid.SpaceOf(e).Overlaps(a));
                    int friends = PartyOf(grid, me).Count(x => grid.SpaceOf(x).Overlaps(a));
                    return foes * 2 - friends * 3;
                }
                int now = Score(z.Area);
                var best = Zones.AreaMoveOrigins(grid, z)
                    .OrderByDescending(o => Score(new GridRect(o.X, o.Y, z.Area.Width, z.Area.Height))).ThenBy(o => o.Y).ThenBy(o => o.X).FirstOrDefault();
                if (Score(new GridRect(best.X, best.Y, z.Area.Width, z.Area.Height)) > now + 1) return CombatCommand.MoveZone(z, best);
            }
            return null;
        }
    }
}
