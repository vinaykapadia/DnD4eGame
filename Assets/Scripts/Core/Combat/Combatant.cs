using System;
using System.Collections.Generic;
using System.Linq;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// A creature in an encounter: hit points, damage traits, effects and conditions.
    /// </summary>
    public sealed class Combatant
    {
        private readonly List<Effect> _effects = new List<Effect>();
        private bool _prone;

        public string Id { get; }
        public HitPoints HitPoints { get; }
        public DamageTraits Traits { get; } = new DamageTraits();
        public bool IsMinion { get; }
        /// <summary>A permanent insubstantial trait (effects can also grant it).</summary>
        public bool InsubstantialTrait { get; set; }
        /// <summary>Bonus to saving throws (racial, feat, item...).</summary>
        public int SaveBonus { get; set; }
        /// <summary>Regeneration from the creature's own traits.</summary>
        public int RegenerationTrait { get; set; }

        public IReadOnlyList<Effect> Effects => _effects;

        public Combatant(string id, HitPoints hitPoints, bool isMinion = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            HitPoints = hitPoints ?? throw new ArgumentNullException(nameof(hitPoints));
            IsMinion = isMinion;
        }

        public bool IsInsubstantial => InsubstantialTrait || _effects.Any(e => e.Insubstantial);

        /// <summary>Only the largest regeneration applies.</summary>
        public int Regeneration => Math.Max(RegenerationTrait, _effects.Select(e => e.Regeneration).DefaultIfEmpty(0).Max());

        /// <summary>
        /// Every condition on the creature: from effects, from its hit point state (dying; a knocked-out monster
        /// is unconscious) and lying prone after falling unconscious. Implied conditions are included.
        /// </summary>
        public ConditionSet Conditions
        {
            get
            {
                var set = new ConditionSet();
                foreach (var e in _effects)
                foreach (var c in e.Conditions)
                    set.Add(c);
                if (_prone) set.Add(Condition.Prone);
                if (HitPoints.State == LifeState.Dying) set.Add(Condition.Dying);
                if (HitPoints.State == LifeState.KnockedOut) set.Add(Condition.Unconscious);
                return set;
            }
        }

        /// <summary>Drop prone, or end prone by standing up.</summary>
        public void SetProne(bool prone) => _prone = prone;

        public string MarkedBy => _effects.Where(e => e.Conditions.Contains(Condition.Marked)).Select(e => e.MarkerId).LastOrDefault();

        /// <summary>
        /// Adds an effect. Returns false if an identical save-ends effect (same name) is already on the creature,
        /// since identical save-ends effects don't stack (02 §7 Saving Throws).
        /// A new mark replaces the old one (02 §8 Marked).
        /// </summary>
        /// <param name="currentTurnCreatureId">Whose turn it is, to time "next turn" durations and sustain.</param>
        public bool AddEffect(Effect effect, string currentTurnCreatureId)
        {
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            if (effect.Duration == DurationKind.SaveEnds
                && _effects.Any(e => e.Duration == DurationKind.SaveEnds && e.Name == effect.Name))
                return false;

            if (effect.Conditions.Contains(Condition.Marked))
            {
                foreach (var old in _effects.Where(e => e.Conditions.Contains(Condition.Marked)).ToList())
                {
                    old.Conditions.RemoveAll(c => c == Condition.Marked);
                    if (old.Conditions.Count == 0 && old.Ongoing.Count == 0) _effects.Remove(old);
                }
            }

            bool isCreatorsTurn = effect.DurationCreatureId != null && effect.DurationCreatureId == currentTurnCreatureId;
            if (effect.Duration == DurationKind.EndOfNextTurn && isCreatorsTurn) effect.BoundariesToSkip = 1;
            // Sustain: can't be sustained on the turn it is created; lasts to the end of the creator's next turn.
            // Created off the creator's turn, that next turn is the one where it can first be sustained.
            if (effect.Duration == DurationKind.Sustain) effect.CreatedThisTurnOfCreator = isCreatorsTurn;

            _effects.Add(effect);
            return true;
        }

        public bool RemoveEffect(Effect effect) => _effects.Remove(effect);

        /// <summary>Ends marks made by the given creature (when it dies or falls unconscious).</summary>
        public void EndMarksBy(string markerId)
        {
            foreach (var e in _effects.Where(x => x.MarkerId == markerId && x.Conditions.Contains(Condition.Marked)).ToList())
            {
                e.Conditions.RemoveAll(c => c == Condition.Marked);
                if (e.Conditions.Count == 0 && e.Ongoing.Count == 0) _effects.Remove(e);
            }
        }

        /// <summary>
        /// Applies a damage instance: computes the final amount (immunity, vulnerability, resistance, halving),
        /// then temporary hit points, then hit points. A creature that falls unconscious drops prone.
        /// </summary>
        public DamageResult TakeDamage(DamageInstance damage)
        {
            var conditions = Conditions;
            var result = DamageCalculator.Calculate(damage, Traits, IsMinion, IsInsubstantial, conditions.ResistAll);
            if (result.Final > 0)
            {
                var before = HitPoints.State;
                var (absorbed, lost) = HitPoints.TakeDamage(result.Final, damage.KnockOutIfDropped);
                result.AbsorbedByTemporaryHitPoints = absorbed;
                result.HitPointsLost = lost;
                if (before == LifeState.Conscious
                    && (HitPoints.State == LifeState.Dying || HitPoints.State == LifeState.KnockedOut))
                    _prone = true; // unconscious: falls prone if possible (02 §8)
            }
            return result;
        }

        /// <summary>Healing, with the dying rules in <see cref="HitPoints.Heal"/>. The creature stays prone.</summary>
        public int Heal(int amount) => HitPoints.Heal(amount);

        /// <summary>Ongoing damage that applies now: all types apply; for the same type only the highest.</summary>
        public IReadOnlyList<OngoingDamage> ActiveOngoingDamage()
        {
            var best = new Dictionary<DamageTypes, int>();
            foreach (var e in _effects)
            foreach (var o in e.Ongoing)
                if (!best.TryGetValue(o.Types, out int cur) || o.Amount > cur)
                    best[o.Types] = o.Amount;
            return best.Select(kv => new OngoingDamage(kv.Value, kv.Key)).ToList();
        }

        internal List<Effect> EffectList => _effects;
    }
}
