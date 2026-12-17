using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// What the invoker's covenants do around a power. Ref: Docs/RulesCorpus/04_character_creation_and_classes/04_classes_divine/invoker.md
    /// "Divine Covenant (PHB2 p. 101)".
    /// </summary>
    public sealed partial class CombatSession
    {
        /// <summary>
        /// Covenant of Preservation's manifestation: "on your turn, when you use a divine encounter or daily attack power, you can
        /// slide an ally within 10 squares of you 1 square". (Wrath's damage bonus is in <c>PowerResolver.Invoker.cs</c>.)
        /// </summary>
        private void InvokerAfterAttack(Combatant user, PowerOutcome outcome)
        {
            var power = outcome.Power;
            // Invoker Defense feat: "When you hit an enemy within 3 squares of you with an invoker power, you gain a +2 feat bonus to AC
            // until the start of your next turn." Ref: 05_feats_and_rituals/02_feats_heroic_part2of3.md "Invoker Defense (PHB2 p. 187)".
            if (power != null && power.Owner == "invoker" && user.HasFeat("invoker-defense") && IsUp(user) && Grid.IsPlaced(user)
                && !user.Effects.Any(e => e.Name == "Invoker Defense")
                && outcome.Targets.Any(t => t.Hit && !t.Target.IsAllyOf(user) && Grid.IsPlaced(t.Target)
                    && Targeting.Range(Grid, Grid.SpaceOf(user), Grid.SpaceOf(t.Target)) <= 3))
            {
                user.AddEffect(new Effect("Invoker Defense", user.Id, DurationKind.StartOfNextTurn)
                    { DefenseModifier = 2, DefenseOnly = DefenseKind.AC, ModifierType = BonusType.Feat, Beneficial = true }, Encounter.Active?.Id);
                Say($"{user.Id} gains +2 AC until the start of their next turn (Invoker Defense).");
            }
            if (power == null || !outcome.Used || power.Attack == null || user != Encounter.Active || !user.Has(ClassFeature.CovenantOfPreservation)) return;
            if (!power.HasKeyword("Divine") || (power.Usage != PowerUsage.Encounter && power.Usage != PowerUsage.Daily)) return;
            if (!IsUp(user) || !Grid.IsPlaced(user)) return;
            var allies = Combatants.Where(a => a != user && a.IsAllyOf(user) && IsUp(a) && Grid.IsPlaced(a) && a.CanBeForceMoved
                && Targeting.Range(Grid, Grid.SpaceOf(user), Grid.SpaceOf(a)) <= 10).ToList();
            if (allies.Count == 0) return;
            var dec = DecisionsFor(user);
            var ally = allies.Count == 1 ? allies[0] : dec.ChooseCreature(user, allies);
            if (ally == null) return;
            var path = dec.ForcedMovePath(user, ally, ForcedMoveKind.Slide, 1) ?? Array.Empty<GridPos>();
            var check = ForcedMovement.Validate(Grid, ally, ForcedMoveKind.Slide, Grid.SpaceOf(user), 1, path);
            if (path.Count == 0 || !check.Legal) return;
            Say($"{user.Id} slides {ally.Id} to {ForcedMovement.Apply(Grid, ally, check, path, _random)} (Covenant of Preservation).");
        }
    }
}
