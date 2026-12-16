using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Grid
{
    /// <summary>Ref: 02 §5 "Attack and Utility Types (RC pp. 99–105)".</summary>
    public enum AttackKind
    {
        Melee,
        Ranged,
        Close,
        Area,
    }

    public enum CoverLevel
    {
        None,
        Partial,
        Superior,
    }

    public enum ConcealmentLevel
    {
        None,
        Partial,
        Total,
    }

    /// <summary>
    /// Ranges, line of effect to targets, and area shapes.
    /// Ref: 02 §5 "Attack and Utility Types", "Choosing Targets", "Areas of Effect (RC pp. 108–110)"; Brief 04 §4 D1, D2.
    /// </summary>
    public static class Targeting
    {
        /// <summary>Range from one space to another, counted around blocking terrain (D2), including one square of the target.</summary>
        public static int Range(BattleGrid grid, GridRect from, GridRect to) => GridGeometry.PathDistance(grid, from, to);

        /// <summary>Melee or ranged: the target is within <paramref name="range"/> squares and has line of effect from the attacker.</summary>
        public static bool CanTarget(BattleGrid grid, Combatant attacker, Combatant target, int range)
        {
            var from = grid.SpaceOf(attacker);
            var to = grid.SpaceOf(target);
            return Range(grid, from, to) <= range && GridGeometry.LineOfEffect(grid, from, to);
        }

        /// <summary>
        /// Melee weapon reach: the creature's reach, +1 if the weapon also has reach and the creature's reach is over 1;
        /// a reach weapon on a reach-1 creature gives 2.
        /// </summary>
        public static int MeleeWeaponReach(Combatant attacker, bool weaponHasReach)
        {
            int reach = Math.Max(1, attacker.Reach);
            if (!weaponHasReach) return reach;
            return reach > 1 ? reach + 1 : 2;
        }

        /// <summary>Ranged weapon: beyond normal range −2 (long range); beyond long range not allowed.</summary>
        public static bool RangedWeaponInRange(int distance, int normalRange, int longRange, out bool longRangePenalty)
        {
            longRangePenalty = distance > normalRange && distance <= longRange;
            return distance <= longRange;
        }

        /// <summary>Close burst N: N squares in every direction from the user's space (bigger creatures make bigger bursts).</summary>
        public static GridRect CloseBurst(BattleGrid grid, Combatant user, int n)
        {
            var s = grid.SpaceOf(user);
            return new GridRect(s.X - n, s.Y - n, s.Width + 2 * n, s.Height + 2 * n);
        }

        /// <summary>Area burst N centred on a square.</summary>
        public static GridRect AreaBurst(GridPos centre, int n) => new GridRect(centre.X - n, centre.Y - n, 2 * n + 1, 2 * n + 1);

        /// <summary>Whether an area burst's origin square is within range M of the user and has line of effect from the user.</summary>
        public static bool AreaOriginValid(BattleGrid grid, Combatant user, GridPos origin, int range) =>
            grid.InBounds(origin)
            && Range(grid, grid.SpaceOf(user), GridRect.Square(origin)) <= range
            && GridGeometry.LineOfEffect(grid, grid.SpaceOf(user), GridRect.Square(origin));

        /// <summary>Close blast N: an N × N square adjacent to the user's space and not including it.</summary>
        public static bool IsValidBlast(BattleGrid grid, Combatant user, GridRect blast, int n)
        {
            var s = grid.SpaceOf(user);
            return blast.Width == n && blast.Height == n && !blast.Overlaps(s) && GridGeometry.Adjacent(blast, s);
        }

        /// <summary>
        /// Area wall N within M: N squares including the origin (the first); each shares a side with another; none
        /// shares more than two sides with other wall squares; all within range; the origin needs line of effect from the
        /// user; a solid wall can't be created in creatures' squares.
        /// </summary>
        public static bool IsValidWall(BattleGrid grid, Combatant user, IReadOnlyList<GridPos> squares, int n, int range,
            bool solid, out string reason)
        {
            reason = null;
            var set = new HashSet<GridPos>(squares);
            var userSpace = grid.SpaceOf(user);
            if (squares.Count != n || set.Count != n) reason = $"a wall {n} has {n} different squares";
            else if (squares.Any(p => !grid.InBounds(p))) reason = "part of the wall is off the grid";
            else if (squares.Any(p => Range(grid, userSpace, GridRect.Square(p)) > range)) reason = "part of the wall is out of range";
            else if (!GridGeometry.LineOfEffect(grid, userSpace, GridRect.Square(squares[0]))) reason = "no line of effect to the origin square";
            else if (solid && squares.Any(p => grid.OccupantsOf(GridRect.Square(p)).Any())) reason = "a solid wall can't go in a creature's square";
            else
            {
                int SideNeighbours(GridPos p) =>
                    new[] { p.Offset(1, 0), p.Offset(-1, 0), p.Offset(0, 1), p.Offset(0, -1) }.Count(set.Contains);
                if (n > 1 && squares.Any(p => SideNeighbours(p) == 0)) reason = "every wall square must share a side with another";
                else if (squares.Any(p => SideNeighbours(p) > 2)) reason = "no wall square may share more than two sides";
                else if (!Connected(set)) reason = "the wall's squares must be contiguous";
            }
            return reason == null;
        }

        private static bool Connected(HashSet<GridPos> set)
        {
            if (set.Count == 0) return true;
            var seen = new HashSet<GridPos>();
            var stack = new Stack<GridPos>();
            stack.Push(set.First());
            while (stack.Count > 0)
            {
                var p = stack.Pop();
                if (!seen.Add(p)) continue;
                foreach (var q in new[] { p.Offset(1, 0), p.Offset(-1, 0), p.Offset(0, 1), p.Offset(0, -1) })
                    if (set.Contains(q) && !seen.Contains(q)) stack.Push(q);
            }
            return seen.Count == set.Count;
        }

        /// <summary>
        /// Creatures in an area: at least one of their squares is in the area, with line of effect from the origin to
        /// that square. A large creature is one target. A close burst excludes its user unless <paramref name="includeUser"/>.
        /// </summary>
        public static IReadOnlyList<Combatant> CreaturesInArea(BattleGrid grid, IEnumerable<GridPos> area, GridRect origin,
            Combatant user = null, bool includeUser = false)
        {
            var squares = new HashSet<GridPos>(area.Where(grid.InBounds));
            return grid.Combatants
                .Where(c => includeUser || c != user)
                .Where(c => grid.SpaceOf(c).Squares().Any(p => squares.Contains(p)
                    && GridGeometry.LineOfEffect(grid, origin, GridRect.Square(p))))
                .ToList();
        }

        /// <summary>
        /// Flanking: attacker and an ally both adjacent to the enemy on opposite sides or corners of its space; both can
        /// see it, have line of effect and can take actions. Ref: 02 §6 "Combat Advantage and Flanking".
        /// </summary>
        public static bool IsFlanking(BattleGrid grid, Combatant attacker, Combatant enemy)
        {
            if (!CanHelpFlank(grid, attacker, enemy)) return false;
            var e = grid.SpaceOf(enemy);
            var mine = grid.SpaceOf(attacker).Squares().Where(p => GridGeometry.Adjacent(GridRect.Square(p), e)).ToList();
            foreach (var ally in grid.Combatants)
            {
                if (ally == attacker || ally == enemy || !ally.IsAllyOf(attacker) || ally.IsAllyOf(enemy)) continue;
                if (!CanHelpFlank(grid, ally, enemy)) continue;
                foreach (var b in grid.SpaceOf(ally).Squares())
                {
                    if (!GridGeometry.Adjacent(GridRect.Square(b), e)) continue;
                    foreach (var a in mine)
                    {
                        var (ha, va) = Side(a, e);
                        var (hb, vb) = Side(b, e);
                        if ((ha != 0 || va != 0) && ha == -hb && va == -vb) return true;
                    }
                }
            }
            return false;
        }

        private static bool CanHelpFlank(BattleGrid grid, Combatant c, Combatant enemy) =>
            c.HitPoints.State != LifeState.Dead
            && c.Conditions.CanFlank
            && c.Conditions.CanSee
            && GridGeometry.Adjacent(grid.SpaceOf(c), grid.SpaceOf(enemy))
            && GridGeometry.LineOfEffect(grid, grid.SpaceOf(c), grid.SpaceOf(enemy));

        private static (int h, int v) Side(GridPos p, GridRect r) =>
            (p.X < r.X ? -1 : p.X > r.Right ? 1 : 0, p.Y < r.Y ? -1 : p.Y > r.Bottom ? 1 : 0);

        /// <summary>
        /// Cover. Choose a corner of a square of the attack's origin and one of the target's squares; count the lines
        /// to that square's four corners that are blocked; the attacker uses the best choice. 1–2 blocked: partial;
        /// 3–4 blocked with line of effect: superior. Blocking and cover terrain block lines; for ranged attacks so do
        /// the attacker's enemies (other than the target). Ref: 02 §6 "Cover (RC pp. 219–220)"; Brief 04 §4 D1.
        /// </summary>
        /// <param name="origin">The attacker's space (melee, ranged, close) or an area attack's origin square.</param>
        public static CoverLevel Cover(BattleGrid grid, Combatant attacker, GridRect origin, Combatant target, AttackKind kind)
        {
            var targetSpace = grid.SpaceOf(target);
            if (!GridGeometry.LineOfEffect(grid, origin, targetSpace)) return CoverLevel.None;
            var blockers = new HashSet<GridPos>();
            if (kind == AttackKind.Ranged)
                foreach (var c in grid.Combatants)
                    if (c != target && c != attacker && !c.IsAllyOf(attacker))
                        foreach (var p in grid.SpaceOf(c).Squares()) blockers.Add(p);
            // Knights of unyielding valor: a conjured knight gives cover to its creator's allies against ranged attacks, not to enemies.
            if (kind == AttackKind.Ranged)
                foreach (var p in Zones.CoverBlockers(grid, attacker, target)) blockers.Add(p);

            bool Blocks(GridPos p) =>
                !origin.Contains(p) && !targetSpace.Contains(p) && (grid[p].GivesCover || blockers.Contains(p));

            int best = int.MaxValue;
            foreach (var (ax, ay) in GridGeometry.Corners(origin))
            foreach (var t in targetSpace.Squares())
            {
                int blocked = 0;
                foreach (var (bx, by) in GridGeometry.Corners(GridRect.Square(t)))
                    if (GridGeometry.LineBlocked(ax, ay, bx, by, Blocks, grid.InBounds)) blocked++;
                if (blocked < best) best = blocked;
            }
            if (best == 0) return CoverLevel.None;
            return best <= 2 ? CoverLevel.Partial : CoverLevel.Superior;
        }

        /// <summary>
        /// Concealment from obscured squares, for melee and ranged attacks only. A target in a lightly obscured square,
        /// or a heavily obscured one adjacent to the attacker, has partial concealment; heavily obscured and not adjacent,
        /// or totally obscured, or out of sight, total. A large target uses its least obscured square. Poor light obscures
        /// according to the attacker's vision. Ref: 02 §6 "Concealment"; 02 §4 "Obscured Terrain".
        /// </summary>
        public static ConcealmentLevel Concealment(BattleGrid grid, Combatant attacker, Combatant target, AttackKind kind)
        {
            if (kind == AttackKind.Close || kind == AttackKind.Area) return ConcealmentLevel.None;
            var from = grid.SpaceOf(attacker);
            var to = grid.SpaceOf(target);
            if (!attacker.CanSeeCreature(target) || !GridGeometry.LineOfSight(grid, from, to)) return ConcealmentLevel.Total;
            // Blur: enemies far enough away can't see the target.
            if (!attacker.IsAllyOf(target) && target.Effects.Any(e => e.UnseenBeyond > 0 && Range(grid, from, to) >= e.UnseenBeyond)) return ConcealmentLevel.Total;
            bool adjacent = GridGeometry.Adjacent(from, to);
            var best = ConcealmentLevel.Total;
            foreach (var p in to.Squares())
            {
                ConcealmentLevel level;
                switch (grid.ObscurementFor(attacker, p))
                {
                    case Obscurement.None: level = ConcealmentLevel.None; break;
                    case Obscurement.Light: level = ConcealmentLevel.Partial; break;
                    case Obscurement.Heavy: level = adjacent ? ConcealmentLevel.Partial : ConcealmentLevel.Total; break;
                    default: level = ConcealmentLevel.Total; break;
                }
                if (level < best) best = level;
            }
            // Concealment from an effect on the target (warlock Shadow Walk).
            if (best < ConcealmentLevel.Partial && target.Effects.Any(e => e.Concealed)) best = ConcealmentLevel.Partial;
            return best;
        }
    }

    /// <summary>
    /// Turns positions into the situational attack-roll modifiers of Brief 01 (combat advantage from flanking or the
    /// target's conditions, cover, concealment, long range, the attacker's own conditions).
    /// Ref: 02 §6; 10_runtime/01 Resolving an Attack step 2.
    /// </summary>
    public static class AttackContext
    {
        /// <summary>
        /// Whether the attacker has combat advantage against the target: the target's conditions and effects, flanking in
        /// melee, or rogue First Strike against a creature that hasn't acted yet (rogue.md PHB p. 117); the attacker must
        /// see the target.
        /// </summary>
        public static bool HasCombatAdvantage(BattleGrid grid, Combatant attacker, Combatant target, AttackKind kind, bool extra = false)
        {
            bool melee = kind == AttackKind.Melee;
            bool ca = extra || target.GrantsCombatAdvantage(melee, attacker)
                      || (melee && Targeting.IsFlanking(grid, attacker, target))
                      || (attacker.Has(Content.ClassFeature.FirstStrike) && !target.HasActed)
                      || (attacker.PackHarrier && PackHarried(grid, attacker, target))
                      || !target.CanSeeCreature(attacker) // invisible to the target (02 §6 "Invisible")
                      || Zones.GrantsCombatAdvantage(grid, attacker, target) // spiritual weapon
                      // Seize the Moment: in the first round and surprise rounds, against a foe that rolled lower initiative.
                      || (attacker.HasFeat("seize-the-moment") && grid.InitiativeOf != null && (grid.SurpriseRound || grid.CombatRound == 1)
                          && grid.InitiativeOf(attacker) > grid.InitiativeOf(target));
            return ca && attacker.CanSeeCreature(target) && GridGeometry.LineOfSight(grid, grid.SpaceOf(attacker), grid.SpaceOf(target));
        }

        /// <summary>Pack harrier (MV Dire Wolf): the target is adjacent to two or more of the attacker's allies.</summary>
        private static bool PackHarried(BattleGrid grid, Combatant attacker, Combatant target)
        {
            var space = grid.SpaceOf(target);
            return grid.Combatants.Count(c => c != attacker && c.IsAllyOf(attacker) && c.HitPoints.State != LifeState.Dead
                                              && GridGeometry.Adjacent(space, grid.SpaceOf(c))) >= 2;
        }

        public static ModifierSet Build(BattleGrid grid, Combatant attacker, Combatant target, AttackKind kind,
            GridRect? origin = null, bool longRange = false, bool attackIncludesMarker = false, bool ignoreCover = false,
            bool extraCombatAdvantage = false, bool ignoreConcealment = false)
        {
            var set = new ModifierSet();
            var from = origin ?? grid.SpaceOf(attacker);

            bool melee = kind == AttackKind.Melee;
            // Uncanny Dodge: enemies don't gain the +2 for combat advantage.
            if (!target.HasFeat("uncanny-dodge") && HasCombatAdvantage(grid, attacker, target, kind, extraCombatAdvantage))
                set.Add(AttackRolls.Situational.CombatAdvantage, BonusType.Untyped, "combat advantage");

            // Blind-Fight (PHB p. 206): adjacent creatures gain nothing from concealment or invisibility.
            if (attacker.HasFeat("blind-fight") && GridGeometry.Adjacent(grid.SpaceOf(attacker), grid.SpaceOf(target))) ignoreConcealment = true;
            // Point-Blank Shot: a ranged attack within 5 squares ignores cover and concealment, but not total concealment.
            bool pointBlank = kind == AttackKind.Ranged && attacker.HasFeat("point-blank-shot")
                && Targeting.Range(grid, grid.SpaceOf(attacker), grid.SpaceOf(target)) <= 5;
            if (pointBlank) ignoreCover = true;

            switch (Targeting.Cover(grid, attacker, from, target, kind))
            {
                case CoverLevel.Partial: if (!ignoreCover) set.Add(AttackRolls.Situational.PartialCover, BonusType.Untyped, "cover"); break;
                case CoverLevel.Superior: if (!pointBlank) set.Add(AttackRolls.Situational.SuperiorCover, BonusType.Untyped, "cover"); break;
            }
            switch (ignoreConcealment ? ConcealmentLevel.None : Targeting.Concealment(grid, attacker, target, kind))
            {
                case ConcealmentLevel.Partial: if (!ignoreCover) set.Add(AttackRolls.Situational.PartialConcealment, BonusType.Untyped, "concealment"); break;
                case ConcealmentLevel.Total: set.Add(AttackRolls.Situational.TotalConcealment, BonusType.Untyped, "concealment"); break;
            }
            // Forest ghost (ranger utility 22): "enemies treat you as invisible if you have cover or concealment from them".
            if (target.Effects.Any(e => e.ForestGhost) && (Targeting.Cover(grid, attacker, from, target, kind) != CoverLevel.None
                    || Targeting.Concealment(grid, attacker, target, kind) != ConcealmentLevel.None))
                set.Add(AttackRolls.Situational.TotalConcealment, BonusType.Untyped, "forest ghost");
            if (longRange) set.Add(AttackRolls.Situational.LongRange, BonusType.Untyped, "long range");

            var (zonePenalty, zoneName) = Zones.AttackPenalty(grid, attacker);
            if (zonePenalty != 0) set.Add(-zonePenalty, BonusType.Untyped, zoneName);

            int own = attacker.AttackRollModifier(attackIncludesMarker, target, melee);
            if (own != 0) set.Add(own, BonusType.Untyped, "conditions and effects");
            // Running Shot: no penalty to ranged attacks after running.
            if (kind == AttackKind.Ranged && attacker.HasFeat("running-shot") && attacker.Effects.Any(e => e.Name == Encounter.RunningEffectName))
                set.Add(5, BonusType.Untyped, "Running Shot");
            return set;
        }
    }
}
