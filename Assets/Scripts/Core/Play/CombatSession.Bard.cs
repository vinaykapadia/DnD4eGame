using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// What the bard's virtues do around an attack. Ref: Docs/RulesCorpus/04_character_creation_and_classes/03_classes_arcane/bard.md
    /// "Bardic Virtue (PHB2 p. 67)". Only Virtue of Valor is built; Virtue of Cunning (slide an ally when an enemy attack misses it)
    /// still needs a place to ask the player for the slide.
    /// </summary>
    public sealed partial class CombatSession
    {
        /// <summary>The round in which each bard last used Virtue of Valor ("once per round").</summary>
        private readonly Dictionary<string, int> _valorRound = new Dictionary<string, int>();

        /// <summary>
        /// Virtue of Valor: "once per round, when any ally within 5 squares of you reduces an enemy to 0 hit points or bloodies an enemy,
        /// you can grant that ally temporary hit points as a free action: 1 + your Constitution modifier (3 + at 11th level, 5 + at 21st)".
        /// The feat Improved Valor adds 3 (PHB2 p. 191). Always taken when it applies.
        /// </summary>
        private void BardAfterAttack(Combatant user, PowerOutcome outcome)
        {
            if (!outcome.Used || outcome.Power == null || outcome.Power.Attack == null || !IsUp(user) || !Grid.IsPlaced(user)) return;
            if (!outcome.Targets.Any(t => (t.Bloodied || t.Dropped) && !t.Target.IsAllyOf(user))) return;
            foreach (var bard in Combatants.Where(b => b != user && b.IsAllyOf(user) && b.Has(ClassFeature.VirtueOfValor) && IsUp(b) && Grid.IsPlaced(b)).ToList())
            {
                if (Targeting.Range(Grid, Grid.SpaceOf(bard), Grid.SpaceOf(user)) > 5) continue;
                if (_valorRound.TryGetValue(bard.Id, out var round) && round == Encounter.Round) continue;
                _valorRound[bard.Id] = Encounter.Round;
                int baseTemp = bard.Level >= 21 ? 5 : bard.Level >= 11 ? 3 : 1;
                int amount = baseTemp + System.Math.Max(0, bard.AbilityModifier(Ability.Constitution)) + (bard.HasFeat("improved-valor") ? 3 : 0);
                user.HitPoints.GainTemporary(amount);
                Say($"{bard.Id} grants {user.Id} {amount} temporary hit points (Virtue of Valor).");
            }
        }
    }
}
