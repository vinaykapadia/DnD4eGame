using System;
using System.Linq;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Monster auras: "Aura 1: living enemies take a -2 penalty to attack rolls" (MV Troglodyte Stench), "allies within the aura
    /// gain a +2 bonus to AC" (MM3 Gnoll War Fang), "any living creature that starts its turn within the aura is slowed"
    /// (MM3 Ghast). An aura reaches squares within its radius of the creature (same distance as a burst); it works while
    /// the creature is conscious and on the grid.
    /// Ref: Docs/RulesCorpus/07_monsters_and_traps/10_heroic_part9of10.md "Troglodyte Mauler"; 10_heroic_part4of10.md "Gnoll War Fang", "Ghast".
    /// </summary>
    public static class Auras
    {
        /// <summary>Living: not undead and not a construct (the keywords of the stat block).</summary>
        public static bool IsLiving(Combatant c) => !c.Keywords.Contains("undead") && !c.Keywords.Contains("construct");

        private static bool Reaches(BattleGrid grid, Combatant owner, Combatant other, int radius) =>
            owner != other && radius > 0 && owner.HitPoints.State == LifeState.Conscious && grid.IsPlaced(owner) && grid.IsPlaced(other)
            && Targeting.Range(grid, grid.SpaceOf(owner), grid.SpaceOf(other)) <= radius;

        /// <summary>The penalty to attack rolls that enemy auras give a living attacker (the largest one; auras of the same kind don't add up).</summary>
        public static int AttackPenalty(BattleGrid grid, Combatant attacker)
        {
            if (grid == null || !IsLiving(attacker)) return 0;
            return grid.Combatants.Where(o => !o.IsAllyOf(attacker) && o.AttackPenaltyAura > 0 && Reaches(grid, o, attacker, o.AttackPenaltyAuraRadius))
                .Select(o => o.AttackPenaltyAura).DefaultIfEmpty(0).Max();
        }

        /// <summary>The bonus to AC that allied auras give the target (the largest one).</summary>
        public static int AllyAcBonus(BattleGrid grid, Combatant target)
        {
            if (grid == null) return 0;
            return grid.Combatants.Where(o => o.IsAllyOf(target) && o.AllyAcAura > 0 && Reaches(grid, o, target, o.AllyAcAuraRadius))
                .Select(o => o.AllyAcAura).DefaultIfEmpty(0).Max();
        }

        /// <summary>
        /// A living creature that starts its turn in a slowing aura is slowed until the end of the aura owner's next turn. Returns
        /// the log lines.
        /// </summary>
        public static System.Collections.Generic.List<string> SlowAtTurnStart(BattleGrid grid, Combatant active)
        {
            var log = new System.Collections.Generic.List<string>();
            if (grid == null || !IsLiving(active)) return log;
            foreach (var o in grid.Combatants.Where(o => !o.IsAllyOf(active) && o.SlowAuraRadius > 0 && Reaches(grid, o, active, o.SlowAuraRadius)).ToList())
            {
                var slow = new Effect("Stench of Death (slowed)", o.Id, DurationKind.EndOfNextTurn, o.Id).With(Condition.Slowed);
                if (active.AddEffect(slow, active.Id)) log.Add($"{active.Id} starts its turn in {o.Id}'s stench and is slowed until the end of {o.Id}'s next turn.");
            }
            return log;
        }
    }
}
