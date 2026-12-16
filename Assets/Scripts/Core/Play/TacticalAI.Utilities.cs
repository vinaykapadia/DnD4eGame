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
    /// How the computer plays a hero's powers that make no attack roll: party buffs, self defences and stances, healing and
    /// saving throws, damaging walls and zones, a fog wall over enemy archers, resistance, shadow form, the stealth powers,
    /// teleports and shifts, dispel magic and the warlord's knight's move. Like the rest of the tactics it only issues
    /// commands a player could. Not played: the skill powers with no combat effect (levitate, jump and the like), the speed
    /// powers (expeditious stride, undaunted stride, quick step), and the ones that need a plan about where an ally should
    /// stand (get over here, fey switch, arcane gate, close quarters).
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
            if ((c = Ok(ShadowForm(s, me, enemies))) != null) return c;
            if ((c = Ok(HealOrProtect(s, me, enemies))) != null) return c;
            if ((c = Ok(SavesAndRallies(s, me, enemies))) != null) return c;
            if ((c = Ok(Buffs(s, me, enemies, adjacent))) != null) return c;
            if ((c = Ok(Stances(s, me, enemies))) != null) return c;
            if ((c = Ok(HazardZones(s, me, enemies))) != null) return c;
            if ((c = Ok(Resistance(s, me, enemies))) != null) return c;
            if ((c = Ok(KnightsMove(s, me, enemies))) != null) return c;
            if ((c = Ok(RetreatShift(s, me, enemies, adjacent))) != null) return c;
            if ((c = Ok(SlipAway(s, me, enemies, adjacent))) != null) return c;
            if ((c = Ok(FlankingTumble(s, me, enemies))) != null) return c;
            if ((c = Ok(StealthMove(s, me, enemies, adjacent))) != null) return c;
            if ((c = Ok(IntoTheFray(s, me, enemies))) != null) return c;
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
                    if (p.Target.Kind == TargetKind.SelfAndAllies && p.Effect.All(st => st.Kind == StepKind.AttackModifier || st.Kind == StepKind.DefenseModifier || st.Kind == StepKind.DamageModifier))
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

        // ---- Shadow form ----

        /// <summary>
        /// Shadow form (no standard actions while it lasts): a hero down to a quarter of its hit points, its attack already made,
        /// turns to shadow while an ally is still fighting. It takes its own shape again once no enemy is near, it is healed
        /// past half, or it is the last one standing.
        /// </summary>
        private CombatCommand ShadowForm(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            if (!budget.CanTake(ActionType.Minor)) return null;
            bool alone = !PartyOf(grid, me).Any(a => a != me && CombatSession.IsUp(a) && !a.NoStandardActions);
            if (me.NoStandardActions)
            {
                bool safe = me.HitPoints.Current > me.HitPoints.Maximum / 2 || !Within(grid, me, enemies, 5);
                var revert = me.PowerDefinitions.FirstOrDefault(p => HasStep(p, StepKind.RevertShadowForm));
                return revert != null && (alone || safe) && PowerResolver.CheckUse(grid, me, revert, new[] { me }) == null
                    ? CombatCommand.Power(revert.Id, me) : null;
            }
            if (alone || budget.CanTake(ActionType.Standard) || me.HitPoints.Current > me.HitPoints.Maximum / 4 || !Within(grid, me, enemies, 8)) return null;
            foreach (var p in UtilityPowers(me, ActionType.Minor).Where(p => HasStep(p, StepKind.ShadowForm)))
                if (PowerResolver.CheckUse(grid, me, p, new[] { me }) == null) return CombatCommand.Power(p.Id, me);
            return null;
        }

        private static bool Within(BattleGrid grid, Combatant me, List<Combatant> enemies, int squares) =>
            enemies.Any(e => Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e)) <= squares);

        // ---- Saving throws, rallies, the Astral Sea ----

        private static int HarmfulSaves(Combatant a) => a.Effects.Count(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial);

        /// <summary>
        /// Saving throws for allies (shake it off, cleansing spirit, divine mettle, turn the tide), rallies that heal several
        /// bloodied allies at once (stand tough, defensive rally), regeneration on a bloodied ally, and astral refuge for a
        /// dying one.
        /// </summary>
        private CombatCommand SavesAndRallies(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            var party = PartyOf(grid, me);
            foreach (var action in new[] { ActionType.Minor, ActionType.Standard })
            {
                if (!budget.CanTake(action)) continue;
                foreach (var p in UtilityPowers(me, action))
                {
                    if (HasStep(p, StepKind.SavingThrowAll) || HasStep(p, StepKind.SpendHealingSurge) && p.Target.Kind == TargetKind.EachAlly
                        || HasStep(p, StepKind.RegainHitPoints) && p.Target.Kind == TargetKind.SelfAndAllies)
                    {
                        if (!PowerResolver.UsesArea(p)) continue;
                        var area = PowerResolver.AreaChoices(grid, me, p).FirstOrDefault();
                        var caught = PowerResolver.AreaTargets(grid, me, p, area);
                        bool worth = HasStep(p, StepKind.SavingThrowAll)
                            ? caught.Sum(HarmfulSaves) >= 2
                            : caught.Count(a => a.HitPoints.IsBloodied) >= 2;
                        if (worth && PowerResolver.CheckUse(grid, me, p, caught, area) == null) return CombatCommand.PowerInArea(p.Id, area, caught.ToArray());
                    }
                    else if (HasStep(p, StepKind.SavingThrow) && action == ActionType.Minor && p.Target.Kind != TargetKind.None && p.Target.Kind != TargetKind.Self)
                    {
                        var a = party.Where(x => CombatSession.IsUp(x) && HarmfulSaves(x) > 0).OrderByDescending(HarmfulSaves).ThenBy(x => x.Id, StringComparer.Ordinal)
                            .FirstOrDefault(x => PowerResolver.CheckUse(grid, me, p, new[] { x }) == null);
                        if (a != null) return CombatCommand.Power(p.Id, a);
                    }
                    else if (HasStep(p, StepKind.Regeneration) && p.Target.Kind != TargetKind.Self && !PowerResolver.UsesArea(p))
                    {
                        var a = party.Where(x => CombatSession.IsUp(x) && x.HitPoints.IsBloodied).OrderBy(x => x.HitPoints.Current).ThenBy(x => x.Id, StringComparer.Ordinal)
                            .FirstOrDefault(x => PowerResolver.CheckUse(grid, me, p, new[] { x }) == null);
                        if (a != null) return CombatCommand.Power(p.Id, a);
                    }
                    else if (HasStep(p, StepKind.AstralRefuge))
                    {
                        var a = party.Where(x => x != me && x.HitPoints.State == LifeState.Dying && x.HitPoints.SurgesRemaining > 0).OrderBy(x => x.Id, StringComparer.Ordinal)
                            .FirstOrDefault(x => PowerResolver.CheckUse(grid, me, p, new[] { x }) == null);
                        if (a != null) return CombatCommand.Power(p.Id, a);
                    }
                }
            }
            return null;
        }

        // ---- Stances and other boons ----

        /// <summary>
        /// Dailies and encounter powers that strengthen one hero for the fight, once it is a real one: regeneration, temporary
        /// hit points, stances (rain of steel, stalwart guard), a blessed weapon, an attack bonus, a bodyguard for a bloodied
        /// ally, ease suffering against ongoing damage, and a worn item's healing or resistance.
        /// </summary>
        private CombatCommand Stances(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            bool hurt = me.HitPoints.IsBloodied;
            int adjacent = enemies.Count(e => Adjacent(grid, me, e));
            var party = PartyOf(grid, me);
            foreach (var p in me.PowerDefinitions.Where(p => p.Attack == null && !p.IsTriggered && p.Usage != PowerUsage.AtWill && me.Powers.IsAvailable(p.Id)).ToList())
            {
                var action = Encounter.ToActionType(p.Action);
                if (action != ActionType.Minor && action != ActionType.Free || !budget.CanTake(action) || p.Effect.Count == 0) continue;
                Combatant on = me;
                bool use;
                if (HasStep(p, StepKind.HealAsSurge) && p.Target.Kind == TargetKind.Self) use = hurt && me.HitPoints.Current <= me.HitPoints.Maximum / 3;
                else if (HasStep(p, StepKind.ResistDamage)) use = hurt && adjacent > 0;
                else if (HasStep(p, StepKind.IgnoreOngoingNearUser))
                    use = party.Any(a => a != me && Adjacent(grid, me, a) && a.Effects.Any(e => e.Ongoing.Count > 0));
                else if (HasStep(p, StepKind.Bodyguard))
                {
                    on = party.Where(a => a != me && CombatSession.IsUp(a) && a.HitPoints.IsBloodied).OrderBy(a => a.HitPoints.Current)
                        .ThenBy(a => a.Id, StringComparer.Ordinal).FirstOrDefault(a => PowerResolver.CheckUse(grid, me, p, new[] { a }) == null);
                    use = on != null && !hurt;
                }
                else if (HasStep(p, StepKind.WeaponBlessing))
                {
                    on = party.Where(a => CombatSession.IsUp(a) && enemies.Any(e => Adjacent(grid, a, e)))
                        .OrderByDescending(a => a == me ? 0 : 1).ThenBy(a => a.Id, StringComparer.Ordinal)
                        .FirstOrDefault(a => PowerResolver.CheckUse(grid, me, p, new[] { a }) == null);
                    use = on != null && BuffWorthy(grid, me, enemies, 8);
                }
                else if (p.Target.Kind != TargetKind.Self) continue;
                else if (!BuffWorthy(grid, me, enemies, 8)) continue;
                else if (HasStep(p, StepKind.Regeneration)) use = hurt || adjacent > 0;
                else if (HasStep(p, StepKind.TemporaryHitPoints)) use = hurt && me.HitPoints.Temporary == 0;
                else if (HasStep(p, StepKind.AdjacentAllyDefense)) use = adjacent > 0 && party.Any(a => a != me && Adjacent(grid, me, a));
                else if (p.Effect.All(st => st.Kind == StepKind.Hook)) use = adjacent > 0;
                else if (p.Effect.All(st => st.Kind == StepKind.AttackModifier)) use = true;
                // Shroud of black steel: better defences for slower feet, worth it once already in the thick of it.
                else if (p.Effect.Any(st => st.Kind == StepKind.SpeedModifier) && p.Effect.Any(st => st.Kind == StepKind.DefenseModifier)) use = adjacent > 0;
                else continue;
                if (use && PowerResolver.CheckUse(grid, me, p, new[] { on }) == null) return CombatCommand.Power(p.Id, on);
            }
            return null;
        }

        // ---- Walls and zones ----

        /// <summary>
        /// Standard-action powers with no attack roll that fill part of the board: a wall or zone that damages (wall of fire,
        /// blade barrier, hunger of hadar, consecrated ground) where it catches the most enemies and no ally it would hurt; a
        /// wall of fog over two or more enemy archers; armor of agathys with two enemies on us.
        /// </summary>
        private CombatCommand HazardZones(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            if (!s.Encounter.Budget.CanTake(ActionType.Standard)) return null;
            bool realFight = enemies.Count(e => !e.IsMinion) >= 2 || me.HitPoints.IsBloodied;
            var party = PartyOf(grid, me);
            foreach (var p in UtilityPowers(me, ActionType.Standard).ToList())
            {
                if (p.Usage == PowerUsage.Daily && !realFight) continue;
                if (p.Target.Kind == TargetKind.Self && HasStep(p, StepKind.TemporaryHitPoints) && HasStep(p, StepKind.Hook))
                {
                    if (enemies.Count(e => !e.IsMinion && Adjacent(grid, me, e)) >= 2 && PowerResolver.CheckUse(grid, me, p, new[] { me }) == null)
                        return CombatCommand.Power(p.Id, me);
                    continue;
                }
                var zone = PowerResolver.AreaZoneOf(p);
                if (zone == null || !PowerResolver.UsesArea(p)) continue;
                bool damages = zone.EnterOrStartDamage != null || zone.EnterOrStartOngoing > 0;
                bool fog = !damages && zone.Obscured == Obscurement.Heavy && zone.Wall;
                if (!damages && !fog) continue;
                GridRect best = default;
                int bestScore = 0;
                foreach (var area in PowerResolver.AreaChoices(grid, me, p))
                {
                    var foes = enemies.Where(e => grid.SpaceOf(e).Overlaps(area)).ToList();
                    int friends = party.Count(a => grid.SpaceOf(a).Overlaps(area));
                    int score = damages
                        ? foes.Sum(e => e.IsMinion ? 1 : 2) - (zone.DamageEnemiesOnly ? 0 : friends * 6)
                        : foes.Count(e => !e.IsMinion && ShootsOnly(e)) * 2 - friends * 6;
                    if (score > bestScore) { bestScore = score; best = area; }
                }
                if (bestScore < 4) continue;
                var targets = PowerResolver.AreaTargets(grid, me, p, best);
                if (PowerResolver.CheckUse(grid, me, p, targets, best) == null) return CombatCommand.PowerInArea(p.Id, best, targets.ToArray());
            }
            return null;
        }

        /// <summary>An enemy whose attacks are all made from a distance.</summary>
        private static bool ShootsOnly(Combatant e) => (e.Role ?? "").IndexOf("Artillery", StringComparison.OrdinalIgnoreCase) >= 0;

        // ---- Resistance ----

        private DamageTypes _resistChoice;

        /// <summary>Resistance, against a damage type an enemy here deals, on the ally with the fewest hit points left.</summary>
        private CombatCommand Resistance(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            if (!s.Encounter.Budget.CanTake(ActionType.Minor) || !BuffWorthy(grid, me, enemies, 12)) return null;
            foreach (var p in UtilityPowers(me, ActionType.Minor).Where(p => HasStep(p, StepKind.GainResistance)))
            {
                var offered = p.Effect.First(st => st.Kind == StepKind.GainResistance).Options.Select(o => o.Types);
                var best = offered.Select(t => (t, n: enemies.Count(e => !e.IsMinion && Deals(e, t))))
                    .Where(x => x.n > 0).OrderByDescending(x => x.n).FirstOrDefault();
                if (best.n == 0) continue;
                var ally = PartyOf(grid, me).Where(CombatSession.IsUp).OrderBy(a => (double)a.HitPoints.Current / Math.Max(1, a.HitPoints.Maximum))
                    .ThenBy(a => a.Id, StringComparer.Ordinal).FirstOrDefault(a => PowerResolver.CheckUse(grid, me, p, new[] { a }) == null);
                if (ally == null) continue;
                _resistChoice = best.t;
                return CombatCommand.Power(p.Id, ally);
            }
            return null;
        }

        private static bool Deals(Combatant e, DamageTypes type) =>
            e.PowerDefinitions.Any(p => p.Attack != null && p.Hit.Any(st => st.Kind == StepKind.Damage && (st.Types & type) != 0));

        // ---- Getting out, flanking, hiding ----

        /// <summary>
        /// A hero who fights at range, in melee and hurt or surrounded, teleports away (dimension door, warlock's leap, ethereal
        /// stride); a grabbed hero slips free (certain freedom).
        /// </summary>
        private CombatCommand SlipAway(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacent)
        {
            var grid = s.Grid;
            if (!s.Encounter.Budget.CanTake(ActionType.Move)) return null;
            if (Grabs.GrabsOn(me).Any())
                foreach (var p in UtilityPowers(me, ActionType.Move).Where(p => HasStep(p, StepKind.EscapeGrab)))
                    if (PowerResolver.CheckUse(grid, me, p, new[] { me }) == null) return CombatCommand.Power(p.Id, me);
            if (!adjacent || !KeepsDistance(me) || MovedThisTurn(s, me)) return null;
            if (!me.HitPoints.IsBloodied && enemies.Count(e => Adjacent(grid, me, e)) < 2) return null;
            foreach (var p in UtilityPowers(me, ActionType.Move).Where(p => p.Target.Kind == TargetKind.Self && HasStep(p, StepKind.Teleport)))
                if (PowerResolver.CheckUse(grid, me, p, new[] { me }) == null) return Moving(s, me, CombatCommand.Power(p.Id, me));
            return null;
        }

        /// <summary>A long shift (tumble, ignoble escape) to flank an enemy that neither standing still nor a single shift would.</summary>
        private CombatCommand FlankingTumble(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            if (!budget.CanTake(ActionType.Move) || !budget.CanTake(ActionType.Standard) || MovedThisTurn(s, me) || KeepsDistance(me) || !me.CanShift) return null;
            var here = grid.PositionOf(me);
            if (enemies.Any(e => InReach(grid, me, here, e) && FlankScore(grid, me, here, e) == 2)) return null;
            foreach (var p in UtilityPowers(me, ActionType.Move))
            {
                var shift = p.Effect.FirstOrDefault(st => st.Kind == StepKind.Shift && st.Applies == StepTarget.User);
                if (shift == null || p.Effect.Any(st => st.Kind == StepKind.Teleport)) continue;
                int distance = shift.SpeedTimes > 0 ? me.Speed * shift.SpeedTimes : shift.Distance;
                var spots = Pathfinder.Reachable(grid, me, MoveMode.Shift, distance - Movement.Allowance(me, MoveMode.Shift)).Values
                    .Where(o => o.Path.Count <= distance && enemies.Any(e => !e.IsMinion && InReach(grid, me, o.Destination, e) && FlankScore(grid, me, o.Destination, e) == 2))
                    .OrderBy(o => o.Cost).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).ToList();
                if (spots.Count == 0 || spots[0].Path.Count <= 1) continue;
                if (PowerResolver.CheckUse(grid, me, p, new[] { me }) == null) return Moving(s, me, UseShift(p, spots[0].Path));
            }
            return null;
        }

        private IReadOnlyList<GridPos> _plannedManeuver;

        /// <summary>
        /// Fleeting ghost: only to hide where the hero already stands, when the terrain allows it and it can attack from there
        /// (walking off to find cover lost more than hiding gained on AutoplayBench). Shadow stride: a hidden hero with nothing
        /// to attack from here crosses to a sheltered square next to its prey.
        /// </summary>
        private CombatCommand StealthMove(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacent)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            if (!budget.CanTake(ActionType.Move) || !budget.CanTake(ActionType.Standard) || MovedThisTurn(s, me)) return null;
            var powers = UtilityPowers(me, ActionType.Move).Where(p => HasStep(p, StepKind.StealthCheck) && p.Maneuver != null).ToList();
            if (powers.Count == 0) return null;
            var shots = me.PowerDefinitions.Where(p => p.Attack != null && !p.IsTriggered && !p.BasicAttack && me.Powers.IsAvailable(p.Id)).ToList();
            var start = grid.PositionOf(me);
            var hiddenFrom = Stealth.HiddenFromWhom(s.Combatants, me).ToList();
            foreach (var p in powers)
            {
                bool stride = p.Effect.Any(st => st.Kind == StepKind.StealthCheck && st.Stride);
                // Fleeting ghost hides an unseen-from-nowhere hero; shadow stride carries a hidden one to its target.
                if (stride == (hiddenFrom.Count == 0) || PowerResolver.CheckUse(grid, me, p, new[] { me }) != null) continue;
                if (stride && shots.Any(a => hiddenFrom.Any(e => CanTargetFrom(grid, me, start, a, e)))) continue;
                int distance = Movement.Allowance(me, MoveMode.Walk);
                var squares = stride
                    ? Pathfinder.Reachable(grid, me, MoveMode.Walk).Values.Where(o => o.Risk == 0 && o.Path.Count <= distance)
                        .OrderBy(o => o.Cost).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).Select(o => (At: o.Destination, Path: (IReadOnlyList<GridPos>)o.Path)).ToList()
                    : new List<(GridPos At, IReadOnlyList<GridPos> Path)> { (start, Array.Empty<GridPos>()) };
                foreach (var (at, path) in squares)
                {
                    grid.Place(me, at);
                    bool good = stride
                        ? hiddenFrom.All(o => Stealth.CanRemainHidden(grid, o, me)) && hiddenFrom.Any(e => shots.Any(a => CanTargetFrom(grid, me, at, a, e)))
                        : Stealth.HideCandidates(grid, s.Combatants, me).Any(e => shots.Any(a => CanTargetFrom(grid, me, at, a, e)));
                    grid.Place(me, start);
                    if (!good) continue;
                    _plannedManeuver = path;
                    return Moving(s, me, CombatCommand.Power(p.Id, me));
                }
            }
            return null;
        }

        /// <summary>Into the fray (minor): a melee hero with no enemy in reach steps next to one, keeping its move action.</summary>
        private CombatCommand IntoTheFray(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            if (!budget.CanTake(ActionType.Minor) || !budget.CanTake(ActionType.Standard) || KeepsDistance(me)) return null;
            var here = grid.PositionOf(me);
            if (enemies.Any(e => InReach(grid, me, here, e))) return null;
            foreach (var p in UtilityPowers(me, ActionType.Minor).Where(p => p.Maneuver != null && p.Maneuver.EndAdjacentToEnemy))
            {
                int distance = p.Maneuver.Distance;
                var spot = Pathfinder.Reachable(grid, me, MoveMode.Walk).Values
                    .Where(o => o.Risk == 0 && o.Path.Count <= distance && enemies.Any(e => AdjacentAt(grid, me, o.Destination, e)))
                    .OrderByDescending(o => enemies.Max(e => AdjacentAt(grid, me, o.Destination, e) ? TargetValue(grid, me, e) : 0))
                    .ThenBy(o => o.Cost).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).FirstOrDefault();
                if (spot == null || PowerResolver.CheckUse(grid, me, p, new[] { me }) != null) continue;
                _plannedManeuver = spot.Path;
                return CombatCommand.Power(p.Id, me);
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
