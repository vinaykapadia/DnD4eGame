using System.Collections.Generic;
using DnD4e.Core.Content;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// What the heroes have worked out about monster defenses from their own attack rolls (user's request, Brief 10 F8).
    /// The players never see a monster's defense (01 "Informing Players (DMG pp. 26–27)"); a hit with total N shows the
    /// defense is at most N, a miss that it is at least N + 1. Readings:
    /// - a natural 1 misses whatever the total, so it teaches nothing; a natural 20 hits whatever the total, but it is a
    ///   critical hit only if the total would hit (02 §6 "Making Attacks"), so a critical hit shows "at most N" and a plain
    ///   natural-20 hit shows "at least N + 1";
    /// - the bounds are on the monster's printed defense: a roll against a defense raised or lowered by a condition or
    ///   effect (total defense, a ranged attack against a creature that isn't adjacent...) is shifted back by that change;
    /// - it is shared by every monster built from the same stat block, since they have the same defenses;
    /// - it lasts for this fight.
    /// </summary>
    public sealed class DefenseKnowledge
    {
        private readonly Dictionary<(string, DefenseKind), (int Min, int Max)> _known = new Dictionary<(string, DefenseKind), (int, int)>();

        private static string Key(Combatant c) => c.DefinitionId ?? c.Id;

        /// <summary>Records a hero's attack roll against a monster. <paramref name="change"/>: defense used minus printed defense.</summary>
        public void Learn(Combatant attacker, Combatant target, DefenseKind kind, AttackRollResult roll, int change)
        {
            if (!attacker.HitPoints.IsAdventurer || target.HitPoints.IsAdventurer) return;
            if (roll.Natural == 1) return;
            bool totalHits = roll.Natural == 20 ? roll.Outcome == AttackOutcome.CriticalHit : roll.IsHit;
            var (min, max) = Bounds(target, kind);
            int printed = roll.Total - change;
            if (totalHits) max = System.Math.Min(max, printed);
            else min = System.Math.Max(min, printed + 1);
            _known[(Key(target), kind)] = (min, max);
        }

        /// <summary>The known lowest and highest possible printed defense (int.MinValue / int.MaxValue when unknown).</summary>
        public (int Min, int Max) Bounds(Combatant target, DefenseKind kind) =>
            _known.TryGetValue((Key(target), kind), out var b) ? b : (int.MinValue, int.MaxValue);

        /// <summary>"??", "&gt;12", "≤17", "13–17" or "15".</summary>
        public string Describe(Combatant target, DefenseKind kind)
        {
            var (min, max) = Bounds(target, kind);
            bool low = min != int.MinValue, high = max != int.MaxValue;
            if (low && high) return min >= max ? max.ToString() : $"{min}–{max}";
            if (low) return $">{min - 1}";
            if (high) return $"≤{max}"; // a tie hits, so a hit with 17 means 17 or less (user's request)
            return "??";
        }
    }
}
