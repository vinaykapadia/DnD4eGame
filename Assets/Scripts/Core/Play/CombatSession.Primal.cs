using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// What barbarian rages and warden forms do between attacks: at the start of turns, on charges and shifts, and on second wind.
    /// Ref: Docs/RulesCorpus/04_character_creation_and_classes/05_classes_primal_psionic_shadow/barbarian.md and warden.md.
    /// </summary>
    public sealed partial class CombatSession
    {
        /// <summary>"When charging, you can use this power in place of a melee basic attack."</summary>
        private static bool PrimalCharge(PowerDefinition p) => p.Id == "barbarian-howling-strike" || p.Id == "barbarian-daring-charge"
            || p.Id == "barbarian-thunderfall" || p.Id == "barbarian-shoulder-slam" || p.Id == "barbarian-crater-fall"
            || p.Id == "barbarian-world-serpent-rage";

        private IEnumerable<Combatant> FoesNextTo(Combatant c) =>
            Combatants.Where(x => x != c && !x.IsAllyOf(c) && IsUp(x) && Grid.IsPlaced(x) && Next(c, x)).ToList();

        private void PrimalTurnStarts(Combatant c)
        {
            if (!Grid.IsPlaced(c) || c.HitPoints.State == LifeState.Dead) return;
            foreach (var e in c.Effects.Where(x => x.Primal != null).ToList())
            {
                var h = e.Primal;
                switch (h.Def.Trick)
                {
                    case PrimalTrick.StartBurn:
                        foreach (var foe in FoesNextTo(c))
                        {
                            var r = foe.TakeDamage(new DamageInstance(h.Amount, h.Def.Types, DamageSource.Other));
                            Say($"{foe.Id} takes {r.Final} damage ({e.Name}).");
                        }
                        break;
                    case PrimalTrick.StartBlind:
                        foreach (var foe in FoesNextTo(c))
                            foe.AddEffect(new Effect($"{e.Name} (blinded)", c.Id, DurationKind.EndOfTurn, c.Id).With(Condition.Blinded), c.Id);
                        break;
                    case PrimalTrick.DamageVsAdjacentAtStart:
                        h.Adjacent = FoesNextTo(c).Select(x => x.Id).ToList();
                        break;
                }
            }
            // An enemy that starts its turn near a holder of an aura: marked, slowed, giving combat advantage...
            foreach (var holder in Combatants.Where(x => x != c && !x.IsAllyOf(c) && IsUp(x) && Grid.IsPlaced(x)).ToList())
                foreach (var e in holder.Effects.Where(x => x.Primal?.Def.Trick == PrimalTrick.EnemyStarts).ToList())
                {
                    var d = e.Primal.Def;
                    if (Apart(holder, c) > Math.Max(1, d.Within)) continue;
                    if (d.Mark) c.AddEffect(Marked(new Effect($"{e.Name} (marked)", holder.Id, DurationKind.EndOfNextTurn, holder.Id).With(Condition.Marked), holder), holder.Id);
                    if (d.Conditions.Count > 0)
                        c.AddEffect(new Effect($"{e.Name} ({string.Join(", ", d.Conditions).ToLowerInvariant()})", holder.Id, DurationKind.EndOfTurn, c.Id).With(d.Conditions.ToArray()), holder.Id);
                    if (d.GrantsCombatAdvantage)
                        c.AddEffect(new Effect($"{e.Name} (combat advantage)", holder.Id, DurationKind.EndOfTurn, c.Id) { GrantsCombatAdvantage = true }, holder.Id);
                }
        }

        private static Effect Marked(Effect e, Combatant marker) { e.MarkerId = marker.Id; return e; }

        /// <summary>Swift charge (barbarian, PHB2 p. 51): after dropping an enemy, a charge as a free action (the session carries it out).</summary>
        private void PrimalAfterPower(Combatant c)
        {
            var ready = c.Effects.FirstOrDefault(e => e.Name == "Swift Charge ready");
            if (ready == null) return;
            c.RemoveEffect(ready);
            var power = c.PowerDefinitions.FirstOrDefault(p => p.Id == "barbarian-swift-charge");
            var mba = c.MeleeBasicAttack;
            if (power == null || mba == null || !IsUp(c) || !Grid.IsPlaced(c)) return;
            var targets = Combatants.Where(x => !x.IsAllyOf(c) && IsUp(x) && Grid.IsPlaced(x)).OrderBy(x => Apart(c, x)).ToList();
            foreach (var t in targets)
            {
                if (!DecisionsFor(c).UseFeature(c, $"{power.Name}: charge {t.Id} (free action)?")) return;
                var path = DecisionsFor(c).ManeuverPath(c, mba, new[] { t }, Movement.Allowance(c, MoveMode.Charge), true) ?? Array.Empty<GridPos>();
                if (path.Count == 0) continue;
                var from = Grid.PositionOf(c);
                var result = Encounter.MoveOther(c, path, 0, oa => OpportunityAttack(oa, c), MoveMode.Charge, t);
                if (!result.Legal) continue;
                if (c.Powers.IsRegistered(power.Id)) c.Powers.TryUse(power.Id);
                Say($"{c.Id} charges {t.Id} (swift charge).");
                EmitMove(c, from, path, result);
                HandleTriggers(result.Triggers);
                if (result.Stopped || !IsUp(c) || !IsUp(t) || PowerResolver.CheckUse(Grid, c, mba, new[] { t }) != null) return;
                Report(c, PowerResolver.Resolve(Grid, c, mba, new[] { t }, _random, DecisionsFor(c), Encounter.Active?.Id,
                    new ResolveOptions { Charge = true, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor }));
                return;
            }
        }

        /// <summary>Guardian Might: what second wind adds for an Earthstrength or Wildblood warden.</summary>
        private void PrimalSecondWind(Combatant c)
        {
            if (c.Has(ClassFeature.Earthstrength) && c.AbilityModifier(Ability.Constitution) > 0)
                c.AddEffect(new Effect("Earthstrength (AC)", c.Id, DurationKind.EndOfNextTurn, c.Id)
                    { DefenseModifier = c.AbilityModifier(Ability.Constitution), DefenseOnly = DefenseKind.AC, Beneficial = true }, c.Id);
            if (c.Has(ClassFeature.Wildblood) && c.AbilityModifier(Ability.Wisdom) > 0)
                foreach (var foe in Combatants.Where(x => x.MarkedBy == c.Id && IsUp(x)).ToList())
                    foe.AddEffect(new Effect("Wildblood (attack penalty)", c.Id, DurationKind.EndOfNextTurn, c.Id)
                        { Primal = new PrimalHold { Def = new PrimalDefinition { Trick = PrimalTrick.PenaltyVsOthers }, Amount = c.AbilityModifier(Ability.Wisdom) } }, c.Id);
        }
    }
}
