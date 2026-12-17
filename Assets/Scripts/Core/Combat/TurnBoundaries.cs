using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>A plain-text record of what happened, for the combat log and tests.</summary>
    public sealed class TurnLog
    {
        private readonly List<string> _lines = new List<string>();
        public IReadOnlyList<string> Lines => _lines;
        internal void Add(string line) => _lines.Add(line);
        internal void Insert(int index, string line) => _lines.Insert(index, line);
        public override string ToString() => string.Join("\n", _lines);
    }

    /// <summary>
    /// The start-of-turn and end-of-turn steps that this brief covers, in the runtime order
    /// (Ref: Docs/RulesCorpus/10_runtime/01_gm_procedure.md "Each Turn" steps 1b–1c and 3a–3c):
    /// start: end "until the start of X's next turn" effects; ongoing damage, each type; regeneration at 1 hp or more.
    /// end: saving throws; death saving throw; end "until the end of X's turn" effects and unsustained effects.
    /// Saving throws: d20 + save bonus + the effect's next-save modifier; 10 or higher saves
    /// (Ref: Docs/RulesCorpus/02_combat_and_conditions.md §7 "Saving Throws (RC pp. 227–228)").
    /// </summary>
    public static class TurnBoundaries
    {
        public static TurnLog StartOfTurn(Combatant active, IEnumerable<Combatant> everyone)
        {
            if (active == null) throw new ArgumentNullException(nameof(active));
            var all = everyone?.ToList() ?? throw new ArgumentNullException(nameof(everyone));
            var log = new TurnLog();

            // Troll healing (MV Troll): back from unconscious at the start of its next turn.
            if (active.RevivePending && active.HitPoints.Revive(active.ReviveHitPoints))
            {
                active.RevivePending = false;
                log.Add($"{active.Id} returns to life with {active.HitPoints.Current} hit points.");
            }

            foreach (var c in all)
            foreach (var e in c.EffectList.Where(x => x.Duration == DurationKind.StartOfNextTurn
                                                     && x.DurationCreatureId == active.Id).ToList())
            {
                c.RemoveEffect(e);
                log.Add($"{e.Name} ends on {c.Id} (start of {active.Id}'s turn).");
            }

            if (active.Has(Content.ClassFeature.FontOfLife)) PrimalFeatures.FontOfLife(active, log);
            if (!active.HitPoints.IsDead && !active.IgnoredOngoingThisTurn)
            {
                foreach (var o in active.ActiveOngoingDamage())
                {
                    var r = active.TakeDamage(new DamageInstance(o.Amount, o.Types, DamageSource.Ongoing));
                    log.Add($"{active.Id} takes ongoing {o.Amount} {TypeName(o.Types)}: {r.Final} damage.");
                    if (active.HitPoints.IsDead) break;
                }
            }

            int regen = active.Regeneration;
            if (active.RegenerationStopped)
            {
                // "When the troll takes fire or acid damage, its regeneration does not function on its next turn" (MV Troll).
                active.RegenerationStopped = false;
                if (regen > 0) log.Add($"{active.Id}'s regeneration does not function this turn.");
            }
            else if (regen > 0)
            {
                int healed = active.HitPoints.Regenerate(regen);
                if (healed > 0) log.Add($"{active.Id} regenerates {healed}.");
            }
            return log;
        }

        /// <param name="ask">Asks a creature a yes/no question (heroic effort after a failed save); null: never.</param>
        public static TurnLog EndOfTurn(Combatant active, IEnumerable<Combatant> everyone, IRandomProvider random,
            Func<Combatant, string, bool> ask = null)
        {
            if (active == null) throw new ArgumentNullException(nameof(active));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var all = everyone?.ToList() ?? throw new ArgumentNullException(nameof(everyone));
            var log = new TurnLog();

            // a. Saving throws against each save-ends effect.
            foreach (var e in active.EffectList.Where(x => x.Duration == DurationKind.SaveEnds).ToList())
            {
                if (active.HitPoints.IsDead) break;
                // Ease suffering: an ally that started its turn next to the warlord makes no saving throws against ongoing damage.
                if (e.Ongoing.Count > 0 && active.IgnoredOngoingThisTurn)
                {
                    log.Add($"{active.Id} started the turn next to an ally with ease suffering: no saving throw against {e.Name}.");
                    continue;
                }
                // Avenging flame: "If the target attacks on its turn, it can't attempt a saving throw" (cleric.md PHB p. 64).
                if (e.NoSaveIfAttacked && active.AttackedThisTurn)
                {
                    log.Add($"{active.Id} attacked this turn, so it can't save against {e.Name}.");
                    continue;
                }
                MakeSavingThrow(active, e, Dice.RollD20(random), log, ask: ask);
            }

            // b. Death saving throw.
            if (active.HitPoints.NeedsDeathSave)
            {
                int natural = Dice.RollD20(random);
                var outcome = active.HitPoints.MakeDeathSave(natural, active.SaveBonus - active.DeathPenalty);
                log.Add($"{active.Id} death save: d20 {natural} + {active.SaveBonus}: {outcome}.");
            }

            // c. End effects that end at the end of this creature's turn; unsustained effects.
            foreach (var c in all)
            foreach (var e in c.EffectList.Where(x => x.DurationCreatureId == active.Id).ToList())
            {
                bool end = false;
                switch (e.Duration)
                {
                    case DurationKind.EndOfTurn:
                        end = true;
                        break;
                    case DurationKind.EndOfNextTurn:
                        if (e.BoundariesToSkip > 0) e.BoundariesToSkip--;
                        else end = true;
                        break;
                    case DurationKind.Sustain:
                        if (e.CreatedThisTurnOfCreator) e.CreatedThisTurnOfCreator = false;
                        else if (e.SustainedThisTurn) e.SustainedThisTurn = false;
                        else end = true;
                        break;
                }
                if (end)
                {
                    c.RemoveEffect(e);
                    log.Add($"{e.Name} ends on {c.Id} (end of {active.Id}'s turn).");
                }
            }
            return log;
        }

        /// <summary>
        /// Sustains an effect during its creator's turn. Not allowed on the turn it was created, and once per turn.
        /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §7 "Durations" (Sustain).
        /// </summary>
        public static bool Sustain(Effect effect, string currentTurnCreatureId)
        {
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            if (effect.Duration != DurationKind.Sustain || effect.DurationCreatureId != currentTurnCreatureId
                || effect.CreatedThisTurnOfCreator || effect.SustainedThisTurn)
                return false;
            effect.SustainedThisTurn = true;
            return true;
        }

        /// <summary>
        /// One saving throw against one effect (also used for saves granted outside the end of turn).
        /// Success ends the effect and starts its aftereffect. Failure at the end of the target's turn applies the
        /// next Failed Saving Throw line (corpus convention R1); pass <paramref name="endOfTurn"/> false for other saves.
        /// </summary>
        public static bool MakeSavingThrow(Combatant target, Effect effect, int natural, TurnLog log = null, bool endOfTurn = true,
            Func<Combatant, string, bool> ask = null)
        {
            if (natural < 1 || natural > 20) throw new ArgumentOutOfRangeException(nameof(natural));
            if (effect.SaveSecondDie != null) natural = Math.Min(natural, effect.SaveSecondDie());
            if (effect.IsFear && target.Has(Content.ClassFeature.CourageFromOnHigh)) effect.NextSaveModifier += 2;
            if (effect.IsIllusion && RacesInCombat.Has(target, Content.RaceTrait.TrickstersCunning)) effect.NextSaveModifier += 5;
            // Cast-Iron Stomach, Eladrin Will and Bold: +5 racial bonus to saves against poison, charm and fear (01a_races.md).
            if (RacesInCombat.Has(target, Content.RaceTrait.CastIronStomach)
                && (effect.IsPoison || effect.Ongoing.Any(o => (o.Types & DamageTypes.Poison) != 0))) effect.NextSaveModifier += 5;
            if (effect.IsCharm && RacesInCombat.Has(target, Content.RaceTrait.EladrinWill)) effect.NextSaveModifier += 5;
            if (effect.IsFear && RacesInCombat.Has(target, Content.RaceTrait.Bold)) effect.NextSaveModifier += 5;
            natural = RacesInCombat.FirstSave(target, natural, log);
            int total = natural + target.SaveBonus - target.DeathPenalty + effect.NextSaveModifier + target.UseNextRollBonus() + target.SaveModifierFromEffects - effect.OwnSavePenalty;
            effect.NextSaveModifier = 0;
            var fateEnded = target.CountFateInstance();
            if (fateEnded != null) log?.Add(fateEnded);
            bool saved = total >= 10 && !effect.FailNextSave;
            if (effect.FailNextSave) { effect.FailNextSave = false; log?.Add($"{target.Id}'s save against {effect.Name} fails (warlord's doom)."); }
            // Sehanine's Reversal feat: a natural 20 on a saving throw (the session offers the power once the roll is done).
            if (natural == 20 && target.HasFeat("sehanines-reversal") && effect.Conditions.Count > 0) target.ReversalPending.Add(effect);
            log?.Add($"{target.Id} saves against {effect.Name}: d20 {natural} = {total}: {(saved ? "success" : "failure")}.");
            // Sly Fortune's Favor (Deadly Trickster, PHB p. 174): a failed saving throw rolled again.
            if (!saved && !effect.FailNextSave)
            {
                int? again = DestinyFeatures.RerollSave(target, total, effect.Name, () => Dice.RollD20(target.DeathRandom), ask);
                if (again != null && target.DeathRandom != null)
                {
                    total += again.Value - natural;
                    saved = total >= 10;
                    log?.Add($"{target.Id} rerolls (Sly Fortune's Favor): {total}: {(saved ? "success" : "failure")}.");
                }
            }
            // Heroic effort: +4 to a failed saving throw (01a_races.md, HOFL p. 272).
            int effort = saved ? 0 : RollReactions.SaveBonus(target, total, effect.Name, ask);
            if (effort > 0)
            {
                total += effort;
                saved = true;
                log?.Add($"{target.Id} uses heroic effort: {total}, success.");
            }
            if (!saved)
            {
                int remembered = RacesInCombat.Memory(target, 10 - total, $"the saving throw against {effect.Name}", target.DeathRandom, ask, log);
                if (remembered > 0 && total + remembered >= 10)
                {
                    total += remembered;
                    saved = true;
                    log?.Add($"{target.Id} now saves against {effect.Name} ({total}).");
                }
            }

            if (saved)
            {
                target.RemoveEffect(effect);
                if (effect.Aftereffect != null)
                {
                    target.AddEffect(effect.Aftereffect, target.Id);
                    log?.Add($"{effect.Aftereffect.Name} begins on {target.Id} (aftereffect).");
                }
                return true;
            }

            if (endOfTurn && effect.StageIndex < effect.FailedSaveStages.Count)
            {
                var stage = effect.FailedSaveStages[effect.StageIndex];
                if (!stage.AddsToExisting) effect.Conditions.Clear();
                foreach (var c in stage.Conditions)
                    if (!effect.Conditions.Contains(c)) effect.Conditions.Add(c);
                foreach (var o in stage.Ongoing)
                {
                    effect.Ongoing.RemoveAll(x => x.Types == o.Types);
                    effect.Ongoing.Add(o);
                }
                if (stage.ImmediateDamage != null) target.TakeDamage(stage.ImmediateDamage);
                if (!stage.Repeats) effect.StageIndex++;
                log?.Add($"{effect.Name} worsens on {target.Id} (failed saving throw).");
            }
            return false;
        }

        /// <summary>Ends "until the end of the encounter" effects (Brief 02 §4 D7). Other effects keep their own rules.</summary>
        public static void EndEncounter(IEnumerable<Combatant> everyone)
        {
            foreach (var c in everyone)
                c.EffectList.RemoveAll(e => e.Duration == DurationKind.EndOfEncounter);
        }

        private static string TypeName(DamageTypes t) =>
            t == DamageTypes.None ? "untyped" : t.ToString().ToLowerInvariant().Replace(",", " and");
    }
}
