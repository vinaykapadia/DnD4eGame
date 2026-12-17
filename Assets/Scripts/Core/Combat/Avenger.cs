using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Combat
{
    /// <summary>What an avenger power's effect waits for, held on <see cref="Effect.Avenger"/>.</summary>
    public sealed class AvengerHold
    {
        public AvengerTrick Trick { get; set; }
        /// <summary>The other creature: the avenger on a target's effect, the target on the avenger's.</summary>
        public string OtherId { get; set; }
        public int Amount { get; set; }
        public DamageTypes Types { get; set; }
        public string Dice { get; set; }
        public Condition[] Conditions { get; set; }
        /// <summary>The power that made the effect (inevitable end regains it).</summary>
        public string PowerId { get; set; }
        /// <summary>Flags the rules need once: moved this turn, already fired.</summary>
        public bool Flag { get; set; }
    }

    /// <summary>
    /// The avenger's Oath of Enmity and censures. Ref: Docs/RulesCorpus/04_character_creation_and_classes/04_classes_divine/avenger.md
    /// "Avenger Class Features (PHB2 p. 32)".
    /// </summary>
    public static class AvengerFeatures
    {
        public static AvengerHold Hold(Combatant c, AvengerTrick trick) =>
            c.Effects.Select(e => e.Avenger).FirstOrDefault(h => h != null && h.Trick == trick);

        /// <summary>The id of the creature this avenger has sworn its oath against, or null.</summary>
        public static string OathTarget(Combatant avenger) => Hold(avenger, AvengerTrick.SetOath)?.OtherId;

        public static void SwearOath(Combatant avenger, Combatant target, string turnId)
        {
            foreach (var old in avenger.Effects.Where(e => e.Avenger?.Trick == AvengerTrick.SetOath).ToList()) avenger.RemoveEffect(old);
            avenger.AddEffect(new Effect($"Oath of Enmity ({target.Id})", avenger.Id, DurationKind.EndOfEncounter)
                { Avenger = new AvengerHold { Trick = AvengerTrick.SetOath, OtherId = target.Id }, Beneficial = true }, turnId);
        }

        /// <summary>
        /// Oath of Enmity: two rolls for a melee attack against the oath target while it is the only enemy adjacent to the avenger.
        /// </summary>
        public static bool RollsTwice(BattleGrid grid, Combatant avenger, Combatant target)
        {
            // Sworn Action (an action point's attack) and sworn crusade's allies (PHB2 p. 45).
            if (avenger.Effects.Any(e => e.Avenger?.Trick == AvengerTrick.Crusade && (e.Avenger.OtherId == null || e.Avenger.OtherId == target.Id)))
                return true;
            if (OathTarget(avenger) != target.Id || !grid.IsPlaced(avenger) || !grid.IsPlaced(target)) return false;
            var here = grid.SpaceOf(avenger);
            var adjacent = grid.Combatants.Where(c => c != avenger && !c.IsAllyOf(avenger) && c.HitPoints.State != LifeState.Dead
                && grid.IsPlaced(c) && GridGeometry.Adjacent(here, grid.SpaceOf(c))).ToList();
            return adjacent.Count == 1 && adjacent[0] == target;
        }

        /// <summary>Censure of Pursuit's damage bonus: 2 + Dexterity modifier (4 at 11th level, 6 at 21st).</summary>
        public static int PursuitBonus(Combatant c) => (c.Level >= 21 ? 6 : c.Level >= 11 ? 4 : 2) + c.AbilityModifier(Content.Ability.Dexterity);
    }
}
