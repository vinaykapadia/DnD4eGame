using System;
using System.Linq;
using DnD4e.Core.Content;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Racial powers that change a roll after it's made (01a_races.md "Elven Accuracy", "Second Chance", "Heroic Effort").
    /// They're offered only when they could change the result (Brief 08 G2); second chance whenever you're hit.
    /// </summary>
    public static class RollReactions
    {
        /// <summary>An unexpended power of <paramref name="c"/> with this trigger, or null.</summary>
        public static PowerDefinition Available(Combatant c, TriggerKind trigger) =>
            c?.PowerDefinitions.FirstOrDefault(p => p.Trigger == trigger && p.Effect.Any(s => s.Kind == StepKind.RollReaction)
                                                    && (!c.Powers.IsRegistered(p.Id) || c.Powers.IsAvailable(p.Id)));

        /// <summary>The bonus heroic effort gives (+4), or 0.</summary>
        public static int Bonus(PowerDefinition p) =>
            p?.Effect.Where(s => s.Kind == StepKind.RollReaction).Select(s => s.Amount).DefaultIfEmpty(0).Max() ?? 0;

        /// <summary>Spends the power's use.</summary>
        public static void Use(Combatant c, PowerDefinition p)
        {
            if (c.Powers.IsRegistered(p.Id)) c.Powers.TryUse(p.Id);
        }

        /// <summary>
        /// Heroic effort after a failed saving throw: "+4 racial bonus to ... the saving throw", offered when that makes it
        /// succeed. Returns the bonus taken, or 0.
        /// </summary>
        public static int SaveBonus(Combatant c, int total, string against, Func<Combatant, string, bool> ask)
        {
            if (ask == null || total >= 10) return 0;
            var p = Available(c, TriggerKind.MissOrFailedSave);
            int bonus = Bonus(p);
            if (bonus <= 0 || total + bonus < 10 || c.HitPoints.State == LifeState.Dead) return 0;
            if (!ask(c, $"{p.Name}: +{bonus} to the saving throw against {against} (once per encounter)? It would succeed.")) return 0;
            Use(c, p);
            return bonus;
        }
    }
}
