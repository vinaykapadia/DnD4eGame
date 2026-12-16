using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Effects that wait for something to happen (Brief 08 step 3, "event riders"): damage, movement, attacks and turn
    /// starts. The session calls these at the matching moments; see <see cref="EffectHook"/>. Ref: the power entries in
    /// Docs/RulesCorpus/04_character_creation_and_classes (warlock.md "Hellish Rebuke", "Dire Radiance", "Armor of
    /// Agathys"; paladin.md "On Pain of Death"; warlord.md "Pin the Foe"; rogue.md "Trick Strike").
    /// </summary>
    public static class EffectHooks
    {
        private static bool Alive(Combatant c) => c != null && c.HitPoints.State != LifeState.Dead;

        private static Combatant Find(IEnumerable<Combatant> everyone, string id) => everyone.FirstOrDefault(c => c.Id == id);

        /// <summary>Rolls a hook's damage and deals it (not an attack: no attack roll, no extra damage).</summary>
        public static string Damage(Combatant victim, Effect e, IRandomProvider random, string why)
        {
            int rolled = (string.IsNullOrEmpty(e.HookDice) ? 0 : DiceExpression.Parse(e.HookDice).Roll(random).Total) + e.HookFlat;
            var r = victim.TakeDamage(new DamageInstance(Math.Max(0, rolled), e.HookTypes, DamageSource.Other));
            return $"{victim.Id} takes {r.Final} damage ({why}).";
        }

        /// <summary>Hellish rebuke: each holder that took damage since the effect began deals its damage to the hook creature, once.</summary>
        public static List<string> CheckDamaged(IEnumerable<Combatant> everyone, IRandomProvider random)
        {
            var all = everyone.ToList();
            var log = new List<string>();
            foreach (var holder in all)
                foreach (var e in holder.Effects.Where(x => x.Hook == EffectHook.DamagedRetaliation && holder.TimesDamaged > x.HookCount).ToList())
                {
                    holder.RemoveEffect(e);
                    var target = Find(all, e.HookCreatureId);
                    if (Alive(target)) log.Add(Damage(target, e, random, e.Name));
                }
            return log;
        }

        /// <summary>
        /// Dire radiance: the mover ended a move on its own turn nearer the hook creature than it started (Brief 08 G5).
        /// </summary>
        public static List<string> Moved(BattleGrid grid, Combatant mover, GridRect startSpace, bool ownTurn, IRandomProvider random)
        {
            var log = new List<string>();
            if (!grid.IsPlaced(mover)) return log;
            // "You are invisible to that creature until it moves" (hide in plain sight).
            if (grid.SpaceOf(mover).X != startSpace.X || grid.SpaceOf(mover).Y != startSpace.Y)
                foreach (var watcher in grid.Combatants)
                    foreach (var e in watcher.Effects.Where(x => x.EndsWhenSubjectMoves && x.CannotSeeId == mover.Id).ToList())
                        watcher.RemoveEffect(e);
            if (!ownTurn) return log;
            // Stinging hex: "The target takes 3d6 + 1 damage if it moves during its turn (save ends)" (MV p. 155): once a turn.
            if (grid.SpaceOf(mover).X != startSpace.X || grid.SpaceOf(mover).Y != startSpace.Y)
                foreach (var e in mover.Effects.Where(x => x.DamagePerSquare).ToList())
                {
                    var here = grid.SpaceOf(mover);
                    int squares = Math.Max(Math.Abs(here.X - startSpace.X), Math.Abs(here.Y - startSpace.Y));
                    var taken = mover.TakeDamage(new DamageInstance(e.HookFlat * squares, e.HookTypes, DamageSource.Other));
                    log.Add($"{mover.Id} takes {taken.Final} damage ({e.Name}, {squares} squares).");
                }
            if (grid.SpaceOf(mover).X != startSpace.X || grid.SpaceOf(mover).Y != startSpace.Y)
                foreach (var e in mover.Effects.Where(x => x.Hook == EffectHook.DamageIfMoves && x.HookCount == 0 && !x.DamagePerSquare).ToList())
                {
                    e.HookCount = 1;
                    log.Add(Damage(mover, e, random, e.Name));
                }
            // Curse of the black frost: "The first time the target moves on each of its turns it takes 1d8 cold damage".
            if (grid.SpaceOf(mover).X != startSpace.X || grid.SpaceOf(mover).Y != startSpace.Y)
                foreach (var e in mover.Effects.Where(x => x.MoveDamageDice != null && !x.MoveDamageUsed).ToList())
                {
                    e.MoveDamageUsed = true;
                    var r = mover.TakeDamage(new DamageInstance(Math.Max(0, DiceExpression.Parse(e.MoveDamageDice).Roll(random).Total), e.MoveDamageTypes, DamageSource.Other));
                    log.Add($"{mover.Id} takes {r.Final} damage ({e.Name}, it moved).");
                }
            foreach (var e in mover.Effects.Where(x => x.Hook == EffectHook.MovesCloserDamage).ToList())
            {
                var source = Find(grid.Combatants, e.HookCreatureId);
                if (!Alive(source) || !grid.IsPlaced(source)) continue;
                var there = grid.SpaceOf(source);
                if (Targeting.Range(grid, grid.SpaceOf(mover), there) >= Targeting.Range(grid, startSpace, there)) continue;
                mover.RemoveEffect(e);
                log.Add(Damage(mover, e, random, e.Name));
            }
            return log;
        }

        /// <summary>On pain of death: damage at the end of a turn in which the creature attacked (Brief 08 G6).</summary>
        public static List<string> EndOfTurn(Combatant active, IRandomProvider random)
        {
            var log = new List<string>();
            if (!active.AttackedThisTurn || !Alive(active)) return log;
            foreach (var e in active.Effects.Where(x => x.Hook == EffectHook.AfterAttackingDamage).ToList())
                log.Add(Damage(active, e, random, e.Name));
            return log;
        }

        /// <summary>Armor of agathys: an enemy of a holder starts its turn adjacent to that holder.</summary>
        public static List<string> StartOfTurn(BattleGrid grid, Combatant active, IRandomProvider random)
        {
            foreach (var e in active.Effects.Where(x => x.Hook == EffectHook.DamageIfMoves)) e.HookCount = 0;
            foreach (var e in active.Effects.Where(x => x.MoveDamageDice != null)) e.MoveDamageUsed = false;
            var log = new List<string>();
            if (!Alive(active) || !grid.IsPlaced(active)) return log;
            foreach (var holder in grid.Combatants.Where(h => h != active && !h.IsAllyOf(active) && Alive(h)
                         && GridGeometry.Adjacent(grid.SpaceOf(h), grid.SpaceOf(active))).ToList())
                foreach (var e in holder.Effects.Where(x => x.Hook == EffectHook.StartsTurnAdjacentDamage
                                                            && (!x.HookNeedsOpportunity || holder.Conditions.CanTakeImmediateOrOpportunityActions)).ToList())
                {
                    log.Add(Damage(active, e, random, e.Name));
                    if (e.HookOngoing > 0)
                    {
                        active.AddEffect(new Effect(e.Name + " (ongoing)", holder.Id, DurationKind.SaveEnds).WithOngoing(e.HookOngoing, DamageTypes.None), active.Id);
                        log.Add($"{active.Id} takes ongoing {e.HookOngoing} damage (save ends).");
                    }
                }
            return log;
        }

        /// <summary>
        /// Pin the foe: "the target cannot shift if at least two of your allies (or you and one ally) are adjacent to it"
        /// (warlord.md PHB p. 146).
        /// </summary>
        public static bool Pinned(BattleGrid grid, Combatant c)
        {
            if (grid == null || !grid.IsPlaced(c)) return false;
            foreach (var e in c.Effects.Where(x => x.Hook == EffectHook.PinnedByTwoEnemies))
            {
                var warlord = Find(grid.Combatants, e.HookCreatureId);
                if (warlord == null) continue;
                var me = grid.SpaceOf(c);
                int adjacent = grid.Combatants.Count(x => (x == warlord || x.IsAllyOf(warlord)) && x != c && Alive(x)
                    && x.HitPoints.State == LifeState.Conscious && GridGeometry.Adjacent(me, grid.SpaceOf(x)));
                if (adjacent >= 2) return true;
            }
            return false;
        }

        /// <summary>Hit and run: uses up the holder's immunity to an opportunity attack from <paramref name="attacker"/>.</summary>
        public static bool IgnoresOpportunityAttack(Combatant mover, Combatant attacker)
        {
            var e = mover.Effects.FirstOrDefault(x => x.Hook == EffectHook.NoOpportunityAttackFrom && x.HookCreatureId == attacker.Id);
            if (e == null) return false;
            mover.RemoveEffect(e);
            return true;
        }

        /// <summary>Curse of the dark dream on <paramref name="target"/> that <paramref name="warlock"/> controls, or null.</summary>
        public static Effect DreamSlide(Combatant warlock, Combatant target) =>
            target.Effects.FirstOrDefault(x => x.Hook == EffectHook.MinorActionSlide && x.HookCreatureId == warlock.Id);

        /// <summary>The creatures <paramref name="warlock"/> can slide this turn with curse of the dark dream.</summary>
        public static List<Combatant> DreamSlideTargets(BattleGrid grid, Combatant warlock) =>
            grid.Combatants.Where(t => Alive(t) && DreamSlide(warlock, t)?.HookCount == 0).ToList();

        /// <summary>
        /// A new turn for <paramref name="active"/>: its curse of the dark dream slides can be used again ("once per round,
        /// starting on your next turn").
        /// </summary>
        public static void TurnStarts(IEnumerable<Combatant> everyone, Combatant active)
        {
            foreach (var c in everyone)
                foreach (var e in c.Effects.Where(x => (x.Hook == EffectHook.MinorActionSlide || x.Hook == EffectHook.MinorActionPower) && x.HookCreatureId == active.Id))
                    e.HookCount = 0;
        }

        /// <summary>
        /// The warlock curses (bloody fangs, crown of madness, black frost, summons of khirad) that <paramref name="warlock"/> can
        /// use as a minor action this round: the cursed creature and the effect (<see cref="Effect.HookPower"/> is the follow-up).
        /// </summary>
        public static List<(Combatant Target, Effect Curse)> CurseActions(BattleGrid grid, Combatant warlock) =>
            grid.Combatants.Where(t => Alive(t) && grid.IsPlaced(t))
                .SelectMany(t => t.Effects.Where(x => x.Hook == EffectHook.MinorActionPower && x.HookCreatureId == warlock.Id && x.HookCount == 0 && x.HookPower != null)
                    .Select(x => (t, x))).ToList();

        /// <summary>
        /// Before each turn: ease suffering ("Allies ignore ongoing damage on any turn they start adjacent to you") marks the
        /// creatures that start adjacent to a holder (warlord.md PHB p. 149).
        /// </summary>
        public static void MarkIgnoredOngoing(BattleGrid grid, IEnumerable<Combatant> everyone)
        {
            var holders = everyone.Where(h => Alive(h) && grid.IsPlaced(h) && h.Effects.Any(e => e.IgnoresOngoingForAdjacentAllies)).ToList();
            foreach (var c in everyone)
                c.IgnoredOngoingThisTurn = holders.Count > 0 && grid.IsPlaced(c)
                    && holders.Any(h => h != c && h.IsAllyOf(c) && GridGeometry.Adjacent(grid.SpaceOf(h), grid.SpaceOf(c)));
        }

        /// <summary>
        /// Stalwart guard: the shield bonus to <paramref name="kind"/> that allies adjacent to a holder get. The biggest one counts
        /// (shield bonuses don't stack). Zero when nobody gives one.
        /// </summary>
        public static (int Bonus, string Name) AdjacentAllyDefense(BattleGrid grid, Combatant target, Content.DefenseKind kind)
        {
            if (grid == null || !grid.IsPlaced(target)) return (0, null);
            var me = grid.SpaceOf(target);
            int best = 0;
            string name = null;
            foreach (var holder in grid.Combatants.Where(h => h != target && h.IsAllyOf(target) && Alive(h) && grid.IsPlaced(h)
                         && h.HitPoints.State == LifeState.Conscious && GridGeometry.Adjacent(grid.SpaceOf(h), me)))
                foreach (var e in holder.Effects.Where(x => x.AdjacentAllyAc > 0))
                {
                    int bonus = kind == Content.DefenseKind.AC ? e.AdjacentAllyAc : kind == Content.DefenseKind.Reflex ? e.AdjacentAllyReflex : 0;
                    if (bonus > best) { best = bonus; name = e.Name; }
                }
            return (best, name);
        }

        /// <summary>The slide distance of the attacker's trick strike against <paramref name="target"/>, or 0.</summary>
        public static int SlideOnHit(Combatant attacker, Combatant target) =>
            attacker.Effects.Where(x => x.Hook == EffectHook.SlideOnHit && x.HookCreatureId == target.Id).Select(x => x.HookFlat).DefaultIfEmpty(0).Max();
    }
}
