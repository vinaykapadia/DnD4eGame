using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>A zone or conjuration in play: what made it, where it is, and how long it has left.</summary>
    public sealed class PowerZone
    {
        private static int _next;

        public string Id { get; } = "zone" + System.Threading.Interlocked.Increment(ref _next);
        public ZoneDefinition Def { get; internal set; }
        public PowerDefinition Power { get; internal set; }
        public Combatant Owner { get; internal set; }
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

        /// <summary>Marks it sustained for this turn (the action is the caller's).</summary>
        public void Sustain() => SustainedThisTurn = true;

        public bool CanSustain => Def.Lasts == ZoneLasts.Sustained && Def.SustainAction != null && !CreatedThisTurn && !SustainedThisTurn;
        public bool CanMove => Def.MoveDistance > 0 && !Def.MoveOnSustain && !(Def.MoveOncePerRound && MovedThisRound);
        public bool CanAttack => Def.AttackAction != null && Power.Attack != null;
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
        public static PowerZone Create(BattleGrid grid, Combatant owner, PowerDefinition power, ZoneDefinition def, GridRect area, bool ownersTurn)
        {
            var z = new PowerZone
            {
                Def = def, Power = power, Owner = owner, Area = area,
                OwnerTurnEndsLeft = ownersTurn ? 2 : 1,
                CreatedThisTurn = ownersTurn,
            };
            // Creatures already there didn't enter it.
            foreach (var c in grid.Combatants.Where(c => Alive(c) && grid.SpaceOf(c).Overlaps(area))) z.Inside.Add(c);
            grid.Zones.Add(z);
            return z;
        }

        public static void End(BattleGrid grid, PowerZone z) => grid.Zones.Remove(z);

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
        public static List<GridPos> MoveDestinations(BattleGrid grid, PowerZone z)
        {
            var start = z.Area.Origin;
            // Spiritual weapon: only into another enemy's square, up to its move distance away.
            if (z.Def.MoveToEnemySquare)
                return grid.Combatants.Where(c => Alive(c) && !c.IsAllyOf(z.Owner) && !grid.SpaceOf(c).Overlaps(z.Area))
                    .Select(c => grid.SpaceOf(c).Origin)
                    .Where(p => Math.Max(Math.Abs(p.X - start.X), Math.Abs(p.Y - start.Y)) <= z.Def.MoveDistance)
                    .OrderBy(p => p.Y).ThenBy(p => p.X).ToList();
            var seen = new Dictionary<GridPos, int> { [start] = 0 };
            var queue = new Queue<GridPos>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (seen[p] == z.Def.MoveDistance) continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var q = p.Offset(dx, dy);
                    if ((dx == 0 && dy == 0) || seen.ContainsKey(q) || !grid.InBounds(q) || grid[q].Blocking) continue;
                    seen[q] = seen[p] + 1;
                    queue.Enqueue(q);
                }
            }
            return seen.Keys.Where(p => p != start && !grid.OccupantsOf(GridRect.Square(p)).Any()
                                        && !grid.Zones.Any(o => o != z && o.Conjuration && o.Area.Contains(p)))
                .OrderBy(p => p.Y).ThenBy(p => p.X).ToList();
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
            if (step.Ability != null) amount += z.Owner.AbilityModifier(step.Ability.Value);
            amount = Math.Max(z.Def.DamageMinimum, Math.Max(0, amount));
            var r = victim.TakeDamage(new DamageInstance(amount, step.Types, DamageSource.Other));
            string line = $"{victim.Id} takes {r.Final} damage from {z.Owner.Id}'s {z.Name}.";
            // Blade barrier: "plus ongoing 5 damage (save ends)".
            if (z.Def.EnterOrStartOngoing > 0 && Alive(victim))
            {
                victim.AddEffect(new Effect($"ongoing {z.Def.EnterOrStartOngoing} damage from {z.Name}", z.Owner.Id, DurationKind.SaveEnds, victim.Id)
                    .WithOngoing(z.Def.EnterOrStartOngoing, step.Types), victim.Id);
                line += $" {victim.Id} takes ongoing {z.Def.EnterOrStartOngoing} damage (save ends).";
            }
            return line;
        }

        /// <summary>Whether <paramref name="c"/> takes the zone's damage: not an ally of the owner when the zone hurts only enemies.</summary>
        private static bool Hurts(PowerZone z, Combatant c) => !z.Def.DamageEnemiesOnly || !c.IsAllyOf(z.Owner);

        private static bool CanBeDamagedNow(PowerZone z, Combatant c) => !z.Def.OncePerTurn || !z.DamagedThisTurn.Contains(c);

        /// <summary>
        /// A creature's turn starts: once-per-turn damage can happen again; the owner's conjurations can be sustained and
        /// moved again; a creature starting its turn in a damaging zone or next to a flaming sphere takes its damage.
        /// </summary>
        public static List<string> TurnStarts(BattleGrid grid, Combatant active, IRandomProvider random)
        {
            var log = new List<string>();
            foreach (var z in grid.Zones.ToList())
            {
                z.DamagedThisTurn.Clear();
                if (z.Owner == active)
                {
                    z.SustainedThisTurn = false;
                    z.CreatedThisTurn = false;
                    z.MovedThisRound = false;
                }
            }
            if (!Alive(active) || !grid.IsPlaced(active)) return log;
            var me = grid.SpaceOf(active);
            foreach (var z in grid.Zones.ToList())
            {
                if (!Alive(active)) break;
                if (z.Def.EnterOrStartDamage != null && me.Overlaps(z.Area) && CanBeDamagedNow(z, active) && Hurts(z, active))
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
                if (z.Def.StartAdjacentDamage != null && !me.Overlaps(z.Area) && GridGeometry.Adjacent(me, z.Area)) // in the wall: not next to it
                    log.Add(Damage(z, z.Def.StartAdjacentDamage, active, random));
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
                    if (!entered || z.Def.EnterOrStartDamage == null || z.Def.DamageAtStartOnly || !Alive(c) || !CanBeDamagedNow(z, c) || !Hurts(z, c)) continue;
                    z.DamagedThisTurn.Add(c);
                    log.Add(Damage(z, z.Def.EnterOrStartDamage, c, random));
                }
            return log;
        }

        /// <summary>The guardians whose owners' enemies end their turn next to them: each makes its attack against <paramref name="active"/>.</summary>
        public static List<PowerZone> EndOfTurnAttackers(BattleGrid grid, Combatant active)
        {
            if (!Alive(active) || !grid.IsPlaced(active)) return new List<PowerZone>();
            var me = grid.SpaceOf(active);
            return grid.Zones.Where(z => z.Def.EndAdjacentAttack != null && z.Def.EndAdjacentHit != null && !active.IsAllyOf(z.Owner)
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

        /// <summary>Moves a conjuration (the action is the caller's).</summary>
        public static string Move(BattleGrid grid, PowerZone z, GridPos to)
        {
            if (!z.CanMove) return z.Def.MoveDistance > 0 ? $"the {z.Name} has already moved this round" : $"the {z.Name} can't move";
            if (!MoveDestinations(grid, z).Contains(to)) return $"the {z.Name} can't move there";
            z.Area = GridRect.Square(to);
            z.MovedThisRound = true;
            return null;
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
                                          && Alive(x.Owner) && (x.Owner == target || x.Owner.IsAllyOf(target)) && me.Overlaps(x.Area))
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
                mover.AddEffect(new Effect($"immobilized by {z.Name}", z.Owner.Id, DurationKind.SaveEnds, mover.Id).With(Condition.Immobilized), mover.Id);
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
