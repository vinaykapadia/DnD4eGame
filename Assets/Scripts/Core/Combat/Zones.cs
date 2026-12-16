using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// The conjurations one use of a power made (astral defenders' two soldiers, the four knights): they share a move action
    /// ("a total of 3 squares as a move action"; "move any of the knights 2 squares"), which stays open for the rest of the turn.
    /// </summary>
    public sealed class ZoneGroup
    {
        public List<PowerZone> Members { get; } = new List<PowerZone>();
        /// <summary>A move action has been spent this turn: more conjurations can move without another one, within the budget.</summary>
        public bool Open { get; internal set; }
        /// <summary>Squares left of a shared total (<see cref="ZoneDefinition.MoveGroupTotal"/>) while the move action is open.</summary>
        public int Left { get; internal set; }
        internal readonly HashSet<PowerZone> Moved = new HashSet<PowerZone>();

        internal void NewTurn()
        {
            Open = false;
            Left = 0;
            Moved.Clear();
        }
    }

    /// <summary>A zone or conjuration in play: what made it, where it is, and how long it has left.</summary>
    public sealed class PowerZone
    {
        private static int _next;

        public string Id { get; } = "zone" + System.Threading.Interlocked.Increment(ref _next);
        public ZoneDefinition Def { get; internal set; }
        public PowerDefinition Power { get; internal set; }
        public Combatant Owner { get; internal set; }
        /// <summary>The other conjurations of the same use of the power, or null when it made one.</summary>
        public ZoneGroup Group { get; internal set; }
        /// <summary>The creature the zone follows (<see cref="ZoneDefinition.Anchor"/>), or null.</summary>
        public Combatant Anchor { get; internal set; }
        /// <summary>The zone's squares, or the conjuration's square.</summary>
        public GridRect Area { get; internal set; }
        public bool Conjuration => Def.Conjuration;
        /// <summary>"cloud of daggers", "flaming sphere".</summary>
        public string Name => Def.Name ?? Power.Name.ToLowerInvariant();
        /// <summary>The owner's turn ends left before it ends (<see cref="ZoneLasts.EndOfYourNextTurn"/>).</summary>
        internal int OwnerTurnEndsLeft;
        /// <summary>Created during the owner's current turn: it can't be sustained yet, and it doesn't end for lack of it.</summary>
        public bool CreatedThisTurn { get; internal set; }
        public bool SustainedThisTurn { get; internal set; }
        /// <summary>Moved since the owner's turn started ("every round, you can move the guardian").</summary>
        public bool MovedThisRound { get; internal set; }
        internal readonly HashSet<Combatant> DamagedThisTurn = new HashSet<Combatant>();
        internal readonly HashSet<Combatant> Inside = new HashSet<Combatant>();
        /// <summary>Enemies that have just entered and are owed the zone's attack (<see cref="ZoneDefinition.SecondaryOnEnter"/>).</summary>
        public List<Combatant> Entered { get; } = new List<Combatant>();

        /// <summary>Marks it sustained for this turn (the action is the caller's).</summary>
        public void Sustain() => SustainedThisTurn = true;

        public bool CanSustain => Def.Lasts == ZoneLasts.Sustained && Def.SustainAction != null && !CreatedThisTurn && !SustainedThisTurn;
        public bool CanMove => Def.MoveDistance > 0 && !Def.MoveOnSustain && !(Def.MoveOncePerRound && MovedThisRound)
                               && (Group == null || !Group.Open || (Def.MoveGroupTotal ? Group.Left > 0 : !Group.Moved.Contains(this)));
        public bool CanAttack => Def.AttackAction != null && Power.Attack != null;
        /// <summary>The move would take a move action: the first conjuration of a group to move this turn does, the others share it.</summary>
        public bool MoveCostsAction => Group == null || !Group.Open;
        /// <summary>The conjuration's attack is repeated when it is sustained (<see cref="ZoneDefinition.SustainRepeatsAttack"/>).</summary>
        public bool CanAttackFromSustain => Conjuration && Power.Attack != null;

        public override string ToString() => $"{Owner.Id}'s {Name} at {Area}";
    }

    /// <summary>
    /// Zones and conjurations. Ref: Docs/RulesCorpus/02_combat_and_conditions.md §5 "Conjuration (RC p. 117)" (not a
    /// creature; you attack from it, with line of effect from it; a movable one ends at the end of your turn if you have no
    /// line of effect to it or it is out of the power's range; it ends if you die) and "Zone (RC p. 121)"; §8 "Durations"
    /// (Sustain). The powers: wizard_part1of2.md (cloud of daggers, icy terrain, flaming sphere, freezing cloud), cleric.md
    /// (guardian of faith). Defaults: Docs/Briefs/08 §4.5.
    /// </summary>
    public static class Zones
    {
        private static bool Alive(Combatant c) => c != null && c.HitPoints.State != LifeState.Dead;

        /// <summary>Puts a zone (the power's area) or a conjuration (one square) into play.</summary>
        public static PowerZone Create(BattleGrid grid, Combatant owner, PowerDefinition power, ZoneDefinition def, GridRect area, bool ownersTurn,
            ZoneGroup group = null)
        {
            var z = new PowerZone
            {
                Def = def, Power = power, Owner = owner, Area = area,
                OwnerTurnEndsLeft = ownersTurn ? 2 : 1,
                CreatedThisTurn = ownersTurn,
                Group = group,
            };
            group?.Members.Add(z);
            // Creatures already there didn't enter it.
            foreach (var c in grid.Combatants.Where(c => Alive(c) && grid.SpaceOf(c).Overlaps(area))) z.Inside.Add(c);
            grid.Zones.Add(z);
            return z;
        }

        public static void End(BattleGrid grid, PowerZone z) => grid.Zones.Remove(z);

        internal static GridRect Grown(GridRect r, int n) => n == 0 ? r : new GridRect(r.X - n, r.Y - n, r.Width + 2 * n, r.Height + 2 * n);

        /// <summary>
        /// Arcane gate: where a creature standing in one rift square can step to "as if it were adjacent" (the other square), or null.
        /// Only creatures taking up one square use it, and neither square may hold another creature.
        /// Ref: wizard_part1of2.md Arcane Gate (PHB p. 163).
        /// </summary>
        public static GridPos? PortalExit(BattleGrid grid, Combatant mover, GridPos from)
        {
            if (grid.Zones.Count == 0 || mover.Size > CreatureSize.Medium) return null;
            foreach (var z in grid.Zones)
            {
                if (!z.Def.Portal || z.Group == null || z.Group.Members.Count != 2 || !z.Area.Contains(from)) continue;
                var other = z.Group.Members[0] == z ? z.Group.Members[1] : z.Group.Members[0];
                if (!grid.Zones.Contains(other)) continue;
                var to = other.Area.Origin;
                if (grid.OccupantsOf(GridRect.Square(to), mover).Any() || grid.OccupantsOf(GridRect.Square(from), mover).Any()) continue;
                return to;
            }
            return null;
        }

        /// <summary>A zone that follows a creature moves with it and ends when the creature is gone (dead or off the grid).</summary>
        public static void FollowAnchors(BattleGrid grid)
        {
            foreach (var z in grid.Zones.ToList())
            {
                if (z.Anchor == null) continue;
                if (!Alive(z.Anchor) || !grid.IsPlaced(z.Anchor)) { grid.Zones.Remove(z); continue; }
                z.Area = Grown(grid.SpaceOf(z.Anchor), z.Def.Margin);
            }
        }

        /// <summary>The living enemies of the zone's owner adjacent to its anchor (radiant pulse's repeated secondary attack).</summary>
        public static List<Combatant> EnemiesNextToAnchor(BattleGrid grid, PowerZone z)
        {
            FollowAnchors(grid);
            if (z.Anchor == null || !grid.Zones.Contains(z)) return new List<Combatant>();
            var space = grid.SpaceOf(z.Anchor);
            return grid.Combatants.Where(c => Alive(c) && c != z.Anchor && c != z.Owner && !c.IsAllyOf(z.Owner)
                                              && GridGeometry.Adjacent(space, grid.SpaceOf(c)) && GridGeometry.LineOfEffect(grid, space, grid.SpaceOf(c)))
                .OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Squares a conjuration can be put in: within the power's range of the owner, in line of effect, not blocked and
        /// not holding a creature; next to <paramref name="target"/> when the power attacks it from there.
        /// </summary>
        public static List<GridPos> PlacementSquares(BattleGrid grid, Combatant owner, PowerDefinition power, Combatant target = null)
        {
            var me = grid.SpaceOf(owner);
            int range = Math.Max(1, power.Range.Distance);
            var list = new List<GridPos>();
            for (int y = me.Y - range; y <= me.Bottom + range; y++)
            for (int x = me.X - range; x <= me.Right + range; x++)
            {
                var p = new GridPos(x, y);
                var sq = GridRect.Square(p);
                if (!grid.InBounds(p) || grid[p].Blocking || grid.OccupantsOf(sq).Any()) continue;
                if (grid.Zones.Any(z => z.Conjuration && z.Area.Contains(p))) continue;
                if (Targeting.Range(grid, me, sq) > range || !GridGeometry.LineOfEffect(grid, me, sq)) continue;
                if (target != null && !GridGeometry.Adjacent(sq, grid.SpaceOf(target))) continue;
                list.Add(p);
            }
            return list;
        }

        /// <summary>Spiritual weapon: "Your allies gain combat advantage against the target": the attacker is an ally of the weapon's owner (not the owner), the target an enemy in the weapon's square.</summary>
        public static bool GrantsCombatAdvantage(BattleGrid grid, Combatant attacker, Combatant target)
        {
            if (grid.Zones.Count == 0 || !grid.IsPlaced(target)) return false;
            var space = grid.SpaceOf(target);
            return grid.Zones.Any(z => z.Def.AlliesCombatAdvantage && Alive(z.Owner) && attacker != z.Owner && attacker.IsAllyOf(z.Owner)
                                       && !target.IsAllyOf(z.Owner) && space.Overlaps(z.Area));
        }

        /// <summary>The creatures a conjuration can attack when it is sustained: next to it, or in its square (spiritual weapon).</summary>
        public static List<Combatant> SustainAttackTargets(BattleGrid grid, PowerZone z) =>
            z.Def.OccupiesTarget
                ? grid.Combatants.Where(c => Alive(c) && c != z.Owner && !c.IsAllyOf(z.Owner) && grid.SpaceOf(c).Overlaps(z.Area)).ToList()
                : AttackTargets(grid, z).Where(t => !t.IsAllyOf(z.Owner)).ToList();

        /// <summary>
        /// Where a conjuration can be moved: up to its move distance, square by square (diagonals allowed), never through
        /// blocking terrain; it can pass creatures but can't end in a creature's space or another conjuration's.
        /// </summary>
        public static List<GridPos> MoveDestinations(BattleGrid grid, PowerZone z) => MoveDistances(grid, z).Keys.OrderBy(p => p.Y).ThenBy(p => p.X).ToList();

        /// <summary>How many squares a conjuration may move now: its move distance, or what is left of a group's shared total.</summary>
        public static int MoveAllowance(PowerZone z) =>
            z.Def.MoveGroupTotal && z.Group != null && z.Group.Open ? z.Group.Left : z.Def.MoveDistance;

        /// <summary>Whether the conjuration can move now: it isn't holding a creature (Bigby's icy grasp), and it or its group still can.</summary>
        public static bool CanMoveNow(BattleGrid grid, PowerZone z) => z.CanMove && !Holding(grid, z);

        /// <summary>Whether the conjuration can attack now (it isn't holding a creature).</summary>
        public static bool CanAttackNow(BattleGrid grid, PowerZone z) => z.CanAttack && !Holding(grid, z);

        /// <summary>A conjuration that grabs and has hold of a creature: "While the hand persists and doesn't have a creature grabbed, you can ...".</summary>
        public static bool Holding(BattleGrid grid, PowerZone z) => z.Def.IdleWhileHolding && Grabs.HeldBy(grid, z).Count > 0;

        /// <summary>The squares a conjuration can reach, and how many squares of movement each takes.</summary>
        public static Dictionary<GridPos, int> MoveDistances(BattleGrid grid, PowerZone z)
        {
            var start = z.Area.Origin;
            int allowance = MoveAllowance(z);
            // Spiritual weapon: only into another enemy's square, up to its move distance away.
            if (z.Def.MoveToEnemySquare)
                return grid.Combatants.Where(c => Alive(c) && !c.IsAllyOf(z.Owner) && !grid.SpaceOf(c).Overlaps(z.Area))
                    .Select(c => grid.SpaceOf(c).Origin)
                    .Where(p => Math.Max(Math.Abs(p.X - start.X), Math.Abs(p.Y - start.Y)) <= z.Def.MoveDistance)
                    .Distinct().ToDictionary(p => p, p => Math.Max(Math.Abs(p.X - start.X), Math.Abs(p.Y - start.Y)));
            var seen = new Dictionary<GridPos, int> { [start] = 0 };
            var queue = new Queue<GridPos>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (seen[p] == allowance) continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var q = p.Offset(dx, dy);
                    if ((dx == 0 && dy == 0) || seen.ContainsKey(q) || !grid.InBounds(q) || grid[q].Blocking) continue;
                    seen[q] = seen[p] + 1;
                    queue.Enqueue(q);
                }
            }
            return seen.Where(kv => kv.Key != start && !grid.OccupantsOf(GridRect.Square(kv.Key)).Any()
                                    && !grid.Zones.Any(o => o != z && o.Conjuration && o.Area.Contains(kv.Key)))
                .ToDictionary(kv => kv.Key, kv => kv.Value);
        }

        /// <summary>Creatures a conjuration that attacks (flaming sphere) can attack: adjacent to it, in its line of effect and the owner's sight.</summary>
        public static List<Combatant> AttackTargets(BattleGrid grid, PowerZone z) =>
            grid.Combatants.Where(c => Alive(c) && c != z.Owner && AttackProblem(grid, z, c) == null).ToList();

        /// <summary>Null if the conjuration can attack <paramref name="target"/>, otherwise why not.</summary>
        public static string AttackProblem(BattleGrid grid, PowerZone z, Combatant target)
        {
            if (!grid.IsPlaced(target) || !Alive(target)) return "no target";
            var to = grid.SpaceOf(target);
            if (!GridGeometry.Adjacent(z.Area, to)) return $"{target.Id} isn't adjacent to the {z.Name}";
            if (!GridGeometry.LineOfEffect(grid, z.Area, to)) return $"no line of effect from the {z.Name} to {target.Id}";
            if (grid.IsPlaced(z.Owner) && (!z.Owner.Conditions.CanSee || !GridGeometry.LineOfSight(grid, grid.SpaceOf(z.Owner), to)))
                return $"{z.Owner.Id} can't see {target.Id}";
            return null;
        }

        /// <summary>
        /// The attack a guardian makes against an enemy ending its turn next to it, as a power of its owner: the
        /// conjuration power's keywords, its attack and its hit damage.
        /// </summary>
        public static PowerDefinition EndAdjacentPower(PowerZone z) => new PowerDefinition
        {
            Id = z.Power.Id + "-attack", Name = z.Power.Name, Owner = z.Power.Owner, Kind = PowerKind.Attack, Level = z.Power.Level,
            Usage = PowerUsage.AtWill, Keywords = z.Power.Keywords.ToList(), Action = PowerAction.NoAction,
            Range = new RangeDefinition { Kind = RangeKind.Ranged, Distance = z.Power.Range.Distance },
            Target = new TargetDefinition { Kind = TargetKind.Enemy, Count = 1, AdjacentToConjuration = true },
            Attack = z.Def.EndAdjacentAttack,
            Hit = { z.Def.EndAdjacentHit },
            Source = z.Power.Source,
        };

        /// <summary>Damage with no attack roll (a zone's or a sphere's), as the step says, from the owner's modifiers.</summary>
        private static string Damage(PowerZone z, EffectStep step, Combatant victim, IRandomProvider random)
        {
            int amount = step.Flat;
            if (!string.IsNullOrEmpty(step.Dice)) amount += DiceExpression.Parse(step.Dice).Roll(random).Total;
            // "1[W] damage" (unyielding avalanche).
            for (int w = 0; w < step.WeaponDice; w++)
                amount += DiceExpression.Parse(ClassFeatures.WeaponDamage(z.Owner, z.Owner.MainWeapon)).Roll(random).Total;
            if (step.Ability != null) amount += z.Owner.AbilityModifier(step.Ability.Value);
            amount = Math.Max(z.Def.DamageMinimum, Math.Max(0, amount));
            var r = victim.TakeDamage(new DamageInstance(amount, step.Types, DamageSource.Other));
            string line = $"{victim.Id} takes {r.Final} damage from {z.Owner.Id}'s {z.Name}.";
            // Blade barrier: "plus ongoing 5 damage (save ends)".
            if (z.Def.EnterOrStartOngoing > 0 && Alive(victim))
            {
                victim.AddEffect(new Effect($"ongoing {z.Def.EnterOrStartOngoing} damage from {z.Name}", z.Owner.Id, DurationKind.SaveEnds, victim.Id)
                    .WithOngoing(z.Def.EnterOrStartOngoing, step.Types).FromZone(z), victim.Id);
                line += $" {victim.Id} takes ongoing {z.Def.EnterOrStartOngoing} damage (save ends).";
            }
            return line;
        }

        /// <summary>Whether <paramref name="c"/> takes the zone's damage: not an ally of the owner when the zone hurts only enemies.</summary>
        private static bool Hurts(PowerZone z, Combatant c) => (!z.Def.DamageEnemiesOnly || !c.IsAllyOf(z.Owner))
            && (z.Def.DamageKeywords.Count == 0 || z.Def.DamageKeywords.Any(k => c.Keywords.Contains(k, StringComparer.OrdinalIgnoreCase)));

        private static bool CanBeDamagedNow(PowerZone z, Combatant c) => !z.Def.OncePerTurn || !z.DamagedThisTurn.Contains(c);

        /// <summary>
        /// A creature's turn starts: once-per-turn damage can happen again; the owner's conjurations can be sustained and
        /// moved again; a creature starting its turn in a damaging zone or next to a flaming sphere takes its damage.
        /// </summary>
        public static List<string> TurnStarts(BattleGrid grid, Combatant active, IRandomProvider random)
        {
            var log = new List<string>();
            FollowAnchors(grid);
            foreach (var z in grid.Zones.ToList())
            {
                z.DamagedThisTurn.Clear();
                if (z.Owner == active)
                {
                    z.SustainedThisTurn = false;
                    z.CreatedThisTurn = false;
                    z.MovedThisRound = false;
                    z.Group?.NewTurn();
                }
            }
            if (!Alive(active) || !grid.IsPlaced(active)) return log;
            var me = grid.SpaceOf(active);
            foreach (var z in grid.Zones.ToList())
            {
                if (!Alive(active)) break;
                if (z.Def.EnterOrStartDamage != null && !z.Def.DamageAtEndOfTurn && me.Overlaps(z.Area) && CanBeDamagedNow(z, active) && Hurts(z, active))
                {
                    z.DamagedThisTurn.Add(active);
                    log.Add(Damage(z, z.Def.EnterOrStartDamage, active, random));
                }
                // Consecrated ground: the owner and bloodied allies starting their turns in the zone regain hit points.
                if (z.Def.StartHealsBloodied && me.Overlaps(z.Area) && Alive(z.Owner) && active.IsAllyOf(z.Owner)
                    && active.HitPoints.IsBloodied && active.HitPoints.State != LifeState.Dead)
                {
                    int amount = z.Def.StartHealFlat + (z.Def.StartHealAbility != null ? z.Owner.AbilityModifier(z.Def.StartHealAbility.Value) : 0);
                    if (amount > 0)
                    {
                        int had = active.HitPoints.Current;
                        active.Heal(amount);
                        log.Add($"{active.Id} regains {Math.Max(0, active.HitPoints.Current - had)} hit points from {z.Owner.Id}'s {z.Name}.");
                    }
                }
                // Crown of glory: an enemy of the owner starting its turn next to the owner takes the aura's condition.
                if (z.Def.AuraCondition != null && z.Anchor != null && Alive(z.Owner) && active.IsAllyOf(z.Owner) == false && active != z.Owner
                    && GridGeometry.Adjacent(me, grid.SpaceOf(z.Anchor)))
                {
                    var step = z.Def.AuraCondition;
                    var timed = step.Conditions.ToArray();
                    active.AddEffect(new Effect(z.Name + " (" + string.Join(", ", timed.Select(c => c.ToString())) + ")", z.Owner.Id, step.Duration, z.Owner.Id)
                        .With(timed).FromZone(z), active.Id);
                    log.Add($"{active.Id} starts its turn next to {z.Owner.Id}'s {z.Name} and is {string.Join(", ", timed.Select(c => c.ToString().ToLowerInvariant()))}.");
                }
                if (z.Def.SecondaryOnStart && me.Overlaps(z.Area) && !active.IsAllyOf(z.Owner) && Alive(z.Owner) && !z.Entered.Contains(active))
                    z.Entered.Add(active);
                if (z.Def.AllySaveBonus != 0 && me.Overlaps(z.Area) && Alive(z.Owner) && (active == z.Owner || active.IsAllyOf(z.Owner)))
                    active.AddEffect(new Effect(z.Name + " (saving throws)", z.Owner.Id, DurationKind.EndOfTurn, active.Id)
                        { SaveModifier = z.Def.AllySaveBonus, Beneficial = true }.FromZone(z), active.Id);
                if (z.Def.StartAdjacentDamage != null && !me.Overlaps(z.Area) && GridGeometry.Adjacent(me, z.Area) && Hurts(z, active)) // in the wall: not next to it
                    log.Add(Damage(z, z.Def.StartAdjacentDamage, active, random));
            }
            return log;
        }

        /// <summary>A creature's turn ends: it takes the damage of each zone it ends the turn in that hurts at the end of the turn.</summary>
        public static List<string> TurnEnds(BattleGrid grid, Combatant active, IRandomProvider random)
        {
            var log = new List<string>();
            if (!Alive(active) || !grid.IsPlaced(active)) return log;
            var me = grid.SpaceOf(active);
            foreach (var z in grid.Zones.ToList())
                if (Alive(active) && z.Def.DamageAtEndOfTurn && z.Def.EnterOrStartDamage != null && me.Overlaps(z.Area) && Hurts(z, active))
                    log.Add(Damage(z, z.Def.EnterOrStartDamage, active, random));
            foreach (var z in grid.Zones.Where(z => z.Def.EndHealFlat > 0 || z.Def.EndHealAbility != null).ToList())
            {
                if (!Alive(active) || !Alive(z.Owner) || !active.IsAllyOf(z.Owner) || !me.Overlaps(z.Area)) continue;
                int healed = active.Heal(z.Def.EndHealFlat + (z.Def.EndHealAbility != null ? z.Owner.AbilityModifier(z.Def.EndHealAbility.Value) : 0));
                if (healed > 0) log.Add($"{active.Id} regains {healed} hit points in {z.Name}.");
            }
            return log;
        }

        /// <summary>
        /// "Any creature that enters the zone ... takes damage": every creature now in a zone it wasn't in before (or that
        /// passed through one along <paramref name="path"/>) takes the damage, at most once per turn.
        /// </summary>
        public static List<string> CheckEntered(BattleGrid grid, IRandomProvider random, Combatant mover = null, IReadOnlyList<GridPos> path = null)
        {
            var log = new List<string>();
            foreach (var z in grid.Zones.ToList())
                foreach (var c in grid.Combatants.ToList())
                {
                    bool inside = Alive(c) && grid.SpaceOf(c).Overlaps(z.Area);
                    bool passed = c == mover && path != null && path.Any(p => BattleGrid.SpaceAt(c, p).Overlaps(z.Area));
                    bool entered = (inside || passed) && !z.Inside.Contains(c);
                    if (inside) z.Inside.Add(c);
                    else z.Inside.Remove(c);
                    if (entered && z.Def.SecondaryOnEnter && Alive(c) && Alive(z.Owner) && !c.IsAllyOf(z.Owner) && !z.Entered.Contains(c)) z.Entered.Add(c);
                    if (!entered || z.Def.EnterOrStartDamage == null || z.Def.DamageAtStartOnly || z.Def.DamageAtEndOfTurn || !Alive(c) || !CanBeDamagedNow(z, c) || !Hurts(z, c)) continue;
                    z.DamagedThisTurn.Add(c);
                    log.Add(Damage(z, z.Def.EnterOrStartDamage, c, random));
                    if (z.Def.EnterPush > 0 && z.Anchor != null && c.CanBeForceMoved && Alive(c))
                    {
                        var away = PushAway(grid, c, grid.SpaceOf(z.Anchor), z.Def.EnterPush);
                        if (away != null) log.Add($"{c.Id} is pushed to {away.Value}.");
                        if (!grid.SpaceOf(c).Overlaps(z.Area)) z.Inside.Remove(c);
                    }
                }
            return log;
        }

        /// <summary>Pushes the creature straight away from <paramref name="from"/>, as far as it can go up to <paramref name="squares"/>.</summary>
        private static GridPos? PushAway(BattleGrid grid, Combatant c, GridRect from, int squares)
        {
            var path = new List<GridPos>();
            var at = grid.PositionOf(c);
            for (int i = 0; i < squares; i++)
            {
                var me = BattleGrid.SpaceAt(c, at);
                var next = at.Offset(Math.Sign(2 * me.X + me.Width - 2 * from.X - from.Width), Math.Sign(2 * me.Y + me.Height - 2 * from.Y - from.Height));
                var longer = path.Concat(new[] { next }).ToList();
                if (!ForcedMovement.Validate(grid, c, ForcedMoveKind.Push, from, squares, longer).Legal) break;
                path = longer;
                at = next;
            }
            if (path.Count == 0) return null;
            grid.Place(c, at);
            return at;
        }

        /// <summary>The guardians whose owners' enemies end their turn next to them: each makes its attack against <paramref name="active"/>.</summary>
        public static List<PowerZone> EndOfTurnAttackers(BattleGrid grid, Combatant active)
        {
            if (!Alive(active) || !grid.IsPlaced(active)) return new List<PowerZone>();
            var me = grid.SpaceOf(active);
            return grid.Zones.Where(z => z.Def.EndAdjacentAttack != null && z.Def.EndAdjacentHit != null && !z.Def.AttackOnProvoke && !active.IsAllyOf(z.Owner)
                                         && Alive(z.Owner) && GridGeometry.Adjacent(me, z.Area)).ToList();
        }

        /// <summary>
        /// The owner's turn ends: zones lasting "until the end of your next turn" run out, an unsustained one ends, and a
        /// movable conjuration ends if the owner has no line of effect to it or it is beyond the power's range.
        /// </summary>
        public static List<string> OwnerTurnEnds(BattleGrid grid, Combatant owner)
        {
            var log = new List<string>();
            foreach (var z in grid.Zones.Where(x => x.Owner == owner).ToList())
            {
                string why = null;
                if (z.Def.Lasts == ZoneLasts.EndOfYourNextTurn && --z.OwnerTurnEndsLeft <= 0) why = "it runs out";
                else if (z.Def.Lasts == ZoneLasts.Sustained && !z.CreatedThisTurn && !z.SustainedThisTurn) why = "it wasn't sustained";
                else if (z.Def.EndsWithoutTemporaryHitPoints && owner.HitPoints.Temporary <= 0) why = "no temporary hit points are left";
                else if (z.Def.EndsWhenOwnerBloodied && owner.HitPoints.IsBloodied) why = $"{owner.Id} is bloodied";
                else if (z.Conjuration && z.Def.MoveDistance > 0 && grid.IsPlaced(owner))
                {
                    var me = grid.SpaceOf(owner);
                    if (!GridGeometry.LineOfEffect(grid, me, z.Area)) why = $"{owner.Id} has no line of effect to it";
                    else if (Targeting.Range(grid, me, z.Area) > Math.Max(1, z.Power.Range.Distance)) why = "it is out of range";
                }
                z.CreatedThisTurn = false;
                if (why == null) continue;
                End(grid, z);
                log.Add($"{owner.Id}'s {z.Name} ends ({why}).");
            }
            return log;
        }

        /// <summary>Zones and conjurations whose owner died end (RC p. 117, p. 121).</summary>
        public static List<string> Prune(BattleGrid grid)
        {
            var log = new List<string>();
            foreach (var z in grid.Zones.Where(z => !Alive(z.Owner)).ToList())
            {
                End(grid, z);
                log.Add($"{z.Owner.Id}'s {z.Name} ends.");
            }
            return log;
        }

        /// <summary>
        /// Where a zone that moves when sustained (<see cref="ZoneDefinition.MoveOnSustain"/>) can move: its corner shifted up to
        /// its move distance in each direction, staying on the grid.
        /// </summary>
        public static List<GridPos> AreaMoveOrigins(BattleGrid grid, PowerZone z)
        {
            var list = new List<GridPos>();
            if (z.Conjuration || z.Def.MoveDistance <= 0) return list; // a zone that moves as part of sustaining it, or as a move action (stinking cloud)
            int d = z.Def.MoveDistance;
            for (int dy = -d; dy <= d; dy++)
            for (int dx = -d; dx <= d; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var o = z.Area.Origin.Offset(dx, dy);
                if (grid.InBounds(new GridRect(o.X, o.Y, z.Area.Width, z.Area.Height))) list.Add(o);
            }
            return list;
        }

        /// <summary>Moves a zone that moves when sustained to a new corner.</summary>
        public static string MoveArea(BattleGrid grid, PowerZone z, GridPos origin)
        {
            if (!AreaMoveOrigins(grid, z).Contains(origin)) return $"the {z.Name} can't move there";
            z.Area = new GridRect(origin.X, origin.Y, z.Area.Width, z.Area.Height);
            return null;
        }

        /// <summary>
        /// The attack penalty from zones the attacker stands in that hinder their owner's enemies (vexing cloud, MV p. 155).
        /// Zones of the same name don't stack.
        /// </summary>
        public static (int Penalty, string Name) AttackPenalty(BattleGrid grid, Combatant attacker)
        {
            if (!grid.IsPlaced(attacker)) return (0, null);
            var me = grid.SpaceOf(attacker);
            var z = grid.Zones.Where(x => x.Def.EnemyAttackPenalty > 0 && x.Owner != attacker && !x.Owner.IsAllyOf(attacker)
                                          && me.Squares().Any(x.Area.Contains))
                .OrderByDescending(x => x.Def.EnemyAttackPenalty).FirstOrDefault();
            return z == null ? (0, null) : (z.Def.EnemyAttackPenalty, z.Name);
        }

        // ---- Big conjurations (Brief 13): Bigby's icy grasp, astral defenders, knights of unyielding valor; dispel magic ----

        /// <summary>
        /// "Sustain Minor: ... a creature grabbed by the hand takes 1d8 + Intelligence modifier cold damage": what sustaining a
        /// conjuration that holds creatures does to them.
        /// </summary>
        public static List<string> SustainDamage(BattleGrid grid, PowerZone z, IRandomProvider random)
        {
            var log = new List<string>();
            if (z.Def.SustainDamage != null)
                foreach (var c in InsideZone(grid, z))
                    if (Alive(c) && Hurts(z, c)) log.Add(Damage(z, z.Def.SustainDamage, c, random));
            if (z.Def.SustainGrabDamage == null) return log;
            foreach (var c in Grabs.HeldBy(grid, z))
                if (Alive(c)) log.Add(Damage(z, z.Def.SustainGrabDamage, c, random));
            return log;
        }

        /// <summary>
        /// The conjurations whose creator's enemy <paramref name="mover"/> provokes by leaving <paramref name="left"/> squares: "whenever
        /// an opportunity attack would be provoked from a conjured soldier". Next to the conjuration, in its line of effect, and the
        /// owner can see the mover (<see cref="AttackProblem"/>).
        /// </summary>
        public static List<PowerZone> ProvokedByLeaving(BattleGrid grid, Combatant mover, IEnumerable<GridPos> left)
        {
            var result = new List<PowerZone>();
            if (grid.Zones.Count == 0) return result;
            foreach (var z in grid.Zones)
            {
                if (!z.Def.AttackOnProvoke || z.Def.EndAdjacentAttack == null || !Alive(z.Owner) || mover.IsAllyOf(z.Owner)) continue;
                if (left.Any(p => GridGeometry.Adjacent(z.Area, GridRect.Square(p)) && GridGeometry.LineOfEffect(grid, z.Area, GridRect.Square(p)))) result.Add(z);
            }
            return result;
        }

        /// <summary>The conjurations an enemy provokes by using a ranged or area power next to them.</summary>
        public static List<PowerZone> ProvokedByRangedOrArea(BattleGrid grid, Combatant attacker) =>
            grid.IsPlaced(attacker) ? ProvokedByLeaving(grid, attacker, grid.SpaceOf(attacker).Squares()) : new List<PowerZone>();

        /// <summary>The attack a conjuration makes when it is provoked: <see cref="EndAdjacentPower"/>.</summary>
        public static PowerDefinition OpportunityPower(PowerZone z) => EndAdjacentPower(z);

        /// <summary>"Enemies can't enter a square occupied by a conjured knight": whether a conjuration keeps <paramref name="mover"/> out of the space.</summary>
        public static bool BlocksMover(BattleGrid grid, Combatant mover, GridRect space)
        {
            if (grid.Zones.Count == 0) return false;
            foreach (var z in grid.Zones)
                if ((z.Def.BlocksAll || z.Def.BlocksEnemies && Alive(z.Owner) && !mover.IsAllyOf(z.Owner)) && space.Overlaps(z.Area)) return true;
            return false;
        }

        /// <summary>
        /// "The conjured knights grant cover to allies but not enemies": the squares of conjurations that block a ranged attack on
        /// <paramref name="target"/> by <paramref name="attacker"/> (a creature of the owner's side being attacked by its enemy).
        /// </summary>
        public static IEnumerable<GridPos> CoverBlockers(BattleGrid grid, Combatant attacker, Combatant target)
        {
            if (grid.Zones.Count == 0) yield break;
            foreach (var z in grid.Zones)
                if (z.Def.CoverForAllies && Alive(z.Owner) && !attacker.IsAllyOf(z.Owner) && (target == z.Owner || target.IsAllyOf(z.Owner)))
                    foreach (var p in z.Area.Squares()) yield return p;
        }

        /// <summary>The conjurations and zones <paramref name="user"/> could dispel from where it stands: within range, in line of effect.</summary>
        public static List<PowerZone> DispelTargets(BattleGrid grid, Combatant user, PowerDefinition power) =>
            grid.IsPlaced(user) ? grid.Zones.Where(z => DispelProblem(grid, user, power, z) == null).ToList() : new List<PowerZone>();

        /// <summary>Null if <paramref name="user"/> can target the zone or conjuration with the power, otherwise why not.</summary>
        public static string DispelProblem(BattleGrid grid, Combatant user, PowerDefinition power, PowerZone z)
        {
            if (z == null || !grid.Zones.Contains(z)) return "no such conjuration or zone";
            if (!grid.IsPlaced(user)) return "not on the grid";
            var me = grid.SpaceOf(user);
            // The nearest square of the zone is the one that counts for range and line of effect.
            var squares = z.Area.Squares().OrderBy(p => Targeting.Range(grid, me, GridRect.Square(p))).ToList();
            if (power.Range.Distance > 0 && Targeting.Range(grid, me, GridRect.Square(squares[0])) > power.Range.Distance) return $"the {z.Name} is out of range";
            if (!squares.Any(p => GridGeometry.LineOfEffect(grid, me, GridRect.Square(p)))) return $"no line of effect to the {z.Name}";
            return null;
        }

        /// <summary>
        /// "The conjuration or the zone is destroyed. All its effects end, including those that normally last until a target
        /// saves" (dispel magic): the zone goes, and so does every effect it or its power put on a creature, grabs included.
        /// </summary>
        public static List<string> Dispel(BattleGrid grid, PowerZone z)
        {
            var log = new List<string> { $"{z.Owner.Id}'s {z.Name} is destroyed." };
            End(grid, z);
            foreach (var c in grid.Combatants.ToList())
                foreach (var e in c.Effects.Where(e => e.OriginZoneId == z.Id).ToList())
                {
                    c.RemoveEffect(e);
                    log.Add($"{c.Id} is no longer affected by {e.Name}.");
                }
            return log;
        }

        /// <summary>Moves a conjuration (the action is the caller's).</summary>
        public static string Move(BattleGrid grid, PowerZone z, GridPos to)
        {
            if (Holding(grid, z)) return $"the {z.Name} has hold of a creature";
            if (!z.CanMove) return z.Def.MoveDistance > 0 ? $"the {z.Name} has already moved this round" : $"the {z.Name} can't move";
            var reach = MoveDistances(grid, z);
            if (!reach.TryGetValue(to, out int squares)) return $"the {z.Name} can't move there";
            z.Area = GridRect.Square(to);
            z.MovedThisRound = true;
            // Several conjurations share one move action: the first move opens it, the rest of the turn's moves are free.
            if (z.Group != null)
            {
                if (!z.Group.Open)
                {
                    z.Group.Open = true;
                    z.Group.Left = z.Def.MoveDistance;
                }
                if (z.Def.MoveGroupTotal) z.Group.Left -= squares;
                else z.Group.Moved.Add(z);
            }
            return null;
        }
        /// <summary>The power bonus to attack rolls that zones give a creature of the owner's side standing in them.</summary>
        public static (int Bonus, string Name) AttackBonus(BattleGrid grid, Combatant attacker)
        {
            if (grid.Zones.Count == 0 || !grid.IsPlaced(attacker)) return (0, null);
            var me = grid.SpaceOf(attacker);
            var z = grid.Zones.Where(x => x.Def.AllyAttackBonus != 0 && Alive(x.Owner) && (x.Owner == attacker || x.Owner.IsAllyOf(attacker)) && me.Overlaps(x.Area))
                .OrderByDescending(x => x.Def.AllyAttackBonus).FirstOrDefault();
            return z == null ? (0, null) : (z.Def.AllyAttackBonus, z.Name);
        }

        /// <summary>
        /// The power bonus to <paramref name="kind"/> that zones give a creature standing in them (sacred circle: +1 AC for you and
        /// allies; hallowed circle: +1 to all defenses). Zones of different powers give the largest, not the sum.
        /// </summary>
        public static (int Bonus, string Name) DefenseBonus(BattleGrid grid, Combatant target, DefenseKind kind)
        {
            if (grid.Zones.Count == 0 || !grid.IsPlaced(target)) return (0, null);
            var me = grid.SpaceOf(target);
            var z = grid.Zones.Where(x => x.Def.DefenseBonus != 0 && (x.Def.DefenseBonusKind == null || x.Def.DefenseBonusKind == kind)
                                          && Alive(x.Owner) && (x.Owner == target || x.Owner.IsAllyOf(target)) && me.Overlaps(Grown(x.Area, x.Def.DefenseMargin)))
                .OrderByDescending(x => x.Def.DefenseBonus).FirstOrDefault();
            return z == null ? (0, null) : (z.Def.DefenseBonus, z.Name);
        }

        /// <summary>
        /// "Any creature that ends its move in the web is immobilized (save ends)": the creature finished a move inside such a zone.
        /// </summary>
        public static List<string> EndedMove(BattleGrid grid, Combatant mover)
        {
            var log = new List<string>();
            if (!Alive(mover) || !grid.IsPlaced(mover)) return log;
            var me = grid.SpaceOf(mover);
            foreach (var z in grid.Zones.Where(x => x.Def.EndMoveImmobilizes && me.Overlaps(x.Area)).ToList())
            {
                if (mover.Conditions.Has(Condition.Immobilized) && mover.Effects.Any(e => e.Name == $"immobilized by {z.Name}")) continue;
                mover.AddEffect(new Effect($"immobilized by {z.Name}", z.Owner.Id, DurationKind.SaveEnds, mover.Id).With(Condition.Immobilized).FromZone(z), mover.Id);
                log.Add($"{mover.Id} is immobilized in the {z.Name} (save ends).");
            }
            return log;
        }

        /// <summary>
        /// The secondary attack made when a zone is sustained (hunger of hadar), as a power of its owner: the power's secondary
        /// attack, hit and miss, against every creature in the zone (see <see cref="ResolveOptions.ZoneWide"/>).
        /// </summary>
        public static PowerDefinition SecondaryPower(PowerZone z)
        {
            var s = z.Power.Secondary;
            var p = new PowerDefinition
            {
                Id = z.Power.Id + "-secondary", Name = z.Power.Name, Owner = z.Power.Owner, Kind = PowerKind.Attack, Level = z.Power.Level,
                Usage = PowerUsage.AtWill, Keywords = z.Power.Keywords.ToList(), Action = PowerAction.NoAction,
                Range = new RangeDefinition { Kind = RangeKind.AreaBurst, Distance = 99, Size = 1 },
                Target = new TargetDefinition { Kind = TargetKind.EachCreature }, Attack = s.Attack, Source = z.Power.Source,
            };
            p.Hit.AddRange(s.Hit);
            p.Miss.AddRange(s.Miss);
            return p;
        }

        /// <summary>Creatures in a zone's area, for attacks the zone's owner makes against everything in it (hunger of hadar).</summary>
        public static List<Combatant> InsideZone(BattleGrid grid, PowerZone z) =>
            grid.Combatants.Where(c => Alive(c) && grid.SpaceOf(c).Overlaps(z.Area)).OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
    }
}
