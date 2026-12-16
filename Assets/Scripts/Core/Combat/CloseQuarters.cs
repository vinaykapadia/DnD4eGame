using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// The rogue's close quarters (rogue.md, PHB p. 122): the rogue moves into the space of an adjacent creature that is at least Large
    /// and larger than the rogue, gains combat advantage against it, the creature takes a -4 penalty to attack rolls against the rogue,
    /// and the rogue moves along with the creature. The creature can make a Strength or Dexterity vs. Reflex attack (a standard action,
    /// no penalty) to slide the rogue 1 square and end the effect.
    /// Choices (the corpus is silent): the rogue enters on a square of the host's space within 1 square of it; it keeps that part of the
    /// host's space when the host moves (<see cref="BattleGrid.StartRide"/>); the effect also ends if the host dies or leaves the grid, or
    /// the rogue leaves the host's space by any means; the shake-off attack uses the host's half level + better of Str/Dex modifier.
    /// Cover isn't modelled for creatures, so "allies of the target can attack you without penalty" needs no rule.
    /// </summary>
    public static class CloseQuarters
    {
        public const string RiderEffect = "close quarters";
        public const string HostEffect = "close quarters (rider)";
        public const string ShakeOffId = "close-quarters-shake-off";

        /// <summary>Why the rogue can't use the power on the host, or null.</summary>
        public static string Eligible(BattleGrid grid, Combatant rogue, Combatant host)
        {
            if (host == null || !grid.IsPlaced(host) || !grid.IsPlaced(rogue)) return "no creature to move in on";
            if (host.IsAllyOf(rogue)) return "the creature must be an enemy";
            if (host.HitPoints.State == LifeState.Dead) return "the creature is dead";
            if (host.Size < CreatureSize.Large || host.Size <= rogue.Size) return "the creature must be Large or larger and larger than you";
            if (!GridGeometry.Adjacent(grid.SpaceOf(rogue), grid.SpaceOf(host))) return "the creature must be adjacent";
            if (grid.HostOf(rogue) != null) return "you are already in a creature's space";
            return null;
        }

        /// <summary>Squares of the host's space the rogue can step into (the rogue must already be allowed to share the host's space).</summary>
        public static List<GridPos> EntrySquares(BattleGrid grid, Combatant rogue, Combatant host)
        {
            var list = new List<GridPos>();
            var from = grid.PositionOf(rogue);
            foreach (var sq in grid.SpaceOf(host).Squares())
            {
                if (Math.Max(Math.Abs(sq.X - from.X), Math.Abs(sq.Y - from.Y)) != 1) continue;
                if (Movement.Validate(grid, rogue, new[] { sq }, MoveMode.Walk).Legal) list.Add(sq);
            }
            return list;
        }

        /// <summary>The rogue is in the host's space: link their movement, apply the effects and give the host its shake-off power.</summary>
        public static void Start(BattleGrid grid, Combatant rogue, Combatant host, string turnId)
        {
            grid.StartRide(rogue, host);
            host.AddEffect(new Effect(HostEffect, rogue.Id, DurationKind.EndOfEncounter)
                { AttackModifier = -4, AgainstId = rogue.Id, GrantsCombatAdvantageTo = rogue.Id }, turnId);
            var power = ShakeOff(host);
            host.PowerDefinitions.RemoveAll(p => p.Id == ShakeOffId);
            host.PowerDefinitions.Add(power);
            if (!host.Powers.IsRegistered(power.Id)) host.Powers.Register(power.Id, power.Usage);
        }

        /// <summary>The host's standard action: Strength or Dexterity vs. Reflex ("with no penalty": +4 cancels the -4), slide the rider and end the effect.</summary>
        public static PowerDefinition ShakeOff(Combatant host)
        {
            int mod = Math.Max(host.AbilityModifier(Ability.Strength), host.AbilityModifier(Ability.Dexterity));
            var p = new PowerDefinition
            {
                Id = ShakeOffId, Name = "Shake Off Rider", Owner = "close-quarters", Kind = PowerKind.Attack, Usage = PowerUsage.AtWill, Action = PowerAction.Standard,
                Range = new RangeDefinition { Kind = RangeKind.Melee, Distance = 1 }, Target = new TargetDefinition { Kind = TargetKind.Enemy, Count = 1 },
                Attack = new AttackDefinition { Bonus = Rules.RulesMath.HalfLevel(host.Level) + mod, PowerBonus = 4, Defense = DefenseKind.Reflex },
            };
            p.Hit.Add(new EffectStep { Kind = StepKind.ThrowRider, Applies = StepTarget.Target });
            return p;
        }

        /// <summary>Ends the rider's sharing of its host's space and everything that came with it.</summary>
        public static void End(BattleGrid grid, Combatant rider, IEnumerable<Combatant> everyone)
        {
            grid.EndRide(rider);
            foreach (var e in rider.Effects.Where(e => e.ShareSpaceWith != null).ToList())
            {
                var host = everyone.FirstOrDefault(c => c.Id == e.ShareSpaceWith);
                rider.RemoveEffect(e);
                if (host == null) continue;
                foreach (var h in host.Effects.Where(h => h.Name == HostEffect && h.AgainstId == rider.Id).ToList()) host.RemoveEffect(h);
                if (!everyone.Any(c => c.Effects.Any(x => x.ShareSpaceWith == host.Id))) host.PowerDefinitions.RemoveAll(p => p.Id == ShakeOffId);
            }
        }

        /// <summary>Ends close quarters for riders whose host is gone, dead or no longer around them.</summary>
        public static List<string> Sweep(BattleGrid grid, IEnumerable<Combatant> everyone)
        {
            var log = new List<string>();
            var all = everyone.ToList();
            foreach (var r in all)
            {
                var eff = r.Effects.FirstOrDefault(e => e.ShareSpaceWith != null);
                if (eff == null) continue;
                var host = grid.HostOf(r);
                if (host != null && host.Id == eff.ShareSpaceWith && host.HitPoints.State != LifeState.Dead && grid.IsPlaced(r) && grid.IsPlaced(host)) continue;
                End(grid, r, all);
                log.Add($"{r.Id} is no longer in close quarters.");
            }
            return log;
        }
    }
}
