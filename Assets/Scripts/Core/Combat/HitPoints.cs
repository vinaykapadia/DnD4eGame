using System;

namespace DnD4e.Core.Combat
{
    public enum LifeState
    {
        /// <summary>Above 0 hit points.</summary>
        Conscious,
        /// <summary>Adventurer at 0 hit points or fewer: unconscious and dying.</summary>
        Dying,
        /// <summary>Monster or DM character knocked unconscious at 0 instead of killed.</summary>
        KnockedOut,
        Dead,
    }

    public enum DeathSaveOutcome
    {
        NotRequired,
        Failure,
        NoChange,
        Recovered,
        Died,
    }

    /// <summary>
    /// A creature's hit point pool.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §11 "Hit Points and Healing (RC pp. 256–260)",
    /// "Dying and Death (RC pp. 260–261)"; Docs/RulesCorpus/01_core_mechanics_and_skills.md §8 (RU12 p. 49).
    /// </summary>
    public sealed class HitPoints
    {
        public int Maximum { get; private set; }
        public int Current { get; private set; }
        public int Temporary { get; private set; }
        public int SurgesRemaining { get; private set; }
        public int DeathSaveFailures { get; private set; }
        public bool IsStabilized { get; private set; }
        /// <summary>Adventurers fall dying at 0; monsters and DM characters die (Brief 02 §4 D6).</summary>
        public bool IsAdventurer { get; }
        public LifeState State { get; private set; } = LifeState.Conscious;

        public HitPoints(int maximum, bool isAdventurer, int healingSurges = 0)
        {
            if (maximum < 1) throw new ArgumentOutOfRangeException(nameof(maximum));
            if (healingSurges < 0) throw new ArgumentOutOfRangeException(nameof(healingSurges));
            Maximum = maximum;
            Current = maximum;
            IsAdventurer = isAdventurer;
            SurgesRemaining = healingSurges;
            SurgesPerDay = healingSurges;
        }

        /// <summary>Puts back a saved game's state (maximum hit points come from the rebuilt hero). Values are kept in range.</summary>
        internal void Restore(int current, int temporary, int surgesRemaining, int deathSaveFailures, bool stabilized, LifeState state)
        {
            Current = Math.Min(Maximum, current);
            Temporary = Math.Max(0, temporary);
            SurgesRemaining = Math.Max(0, Math.Min(SurgesPerDay, surgesRemaining));
            DeathSaveFailures = Math.Max(0, deathSaveFailures);
            IsStabilized = stabilized;
            State = state;
        }

        /// <summary>Raise Dead: the dead return as if they had taken an extended rest (PHB p. 311).</summary>
        internal void Raise() => Restore(Maximum, 0, SurgesPerDay, 0, false, LifeState.Conscious);

        /// <summary>Healing surges a day: what an extended rest restores.</summary>
        public int SurgesPerDay { get; private set; }

        /// <summary>
        /// A level gained partway through a day (Brief 12 §6 L3): current hit points rise by the hit points gained, and new
        /// healing surges are added to the remaining ones. The dead stay as they are.
        /// </summary>
        public void ChangeMaximum(int maximum, int surgesPerDay)
        {
            if (maximum < 1) throw new ArgumentOutOfRangeException(nameof(maximum));
            int gained = maximum - Maximum, surges = surgesPerDay - SurgesPerDay;
            Maximum = maximum;
            SurgesPerDay = Math.Max(0, surgesPerDay);
            if (State == LifeState.Dead) return;
            Current = Math.Min(Maximum, Current + Math.Max(0, gained));
            SurgesRemaining = Math.Max(0, Math.Min(SurgesPerDay, SurgesRemaining + surges));
            if (Current > 0) BecomeConscious();
        }

        /// <summary>
        /// Extended rest: all hit points and healing surges return; temporary hit points and death save failures end; an
        /// unconscious creature regains hit points too (a stabilized character with no healing recovers after an extended
        /// rest). The dead stay dead. Ref: 01 §6 "Rest and Recovery (RC pp. 172–173)"; 02 §11 "Dying and Death".
        /// </summary>
        public void ExtendedRest()
        {
            if (State == LifeState.Dead) return;
            Current = Maximum;
            Temporary = 0;
            SurgesRemaining = SurgesPerDay;
            DeathSaveFailures = 0;
            BecomeConscious();
        }

        /// <summary>One-half maximum, rounded down.</summary>
        public int BloodiedValue => Maximum / 2;

        /// <summary>One-quarter maximum, rounded down.</summary>
        public int SurgeValue => Maximum / 4 + SurgeValueBonus;

        /// <summary>Added to the surge value (dragonborn Draconic Heritage adds the Constitution modifier; 01a_races.md "Dragonborn (HOFK p. 240)").</summary>
        public int SurgeValueBonus { get; set; }

        /// <summary>At or below the bloodied value (and still alive).</summary>
        public bool IsBloodied => State != LifeState.Dead && Current <= BloodiedValue;

        public bool IsDead => State == LifeState.Dead;
        public bool IsDying => State == LifeState.Dying;

        /// <summary>Temporary hit points don't add together; the higher value is kept.</summary>
        public void GainTemporary(int amount)
        {
            if (amount > Temporary) Temporary = amount;
        }

        /// <summary>Temporary hit points last until used up or a rest.</summary>
        public void ClearTemporary() => Temporary = 0;

        /// <summary>
        /// Applies final damage: temporary hit points first, then hit points.
        /// Returns (absorbed by temporary, hit points lost).
        /// </summary>
        public (int absorbed, int lost) TakeDamage(int amount, bool knockOutIfDropped = false)
        {
            if (amount <= 0 || State == LifeState.Dead) return (0, 0);

            int absorbed = Math.Min(Temporary, amount);
            Temporary -= absorbed;
            int lost = amount - absorbed;
            if (lost == 0) return (absorbed, 0);

            Current -= lost;
            // A stabilized creature resumes death saves when it takes damage (01 §3 Heal, Stabilize the dying).
            IsStabilized = false;

            if (Current <= 0)
            {
                if (IsAdventurer)
                {
                    // Death: negative hit points equal to the bloodied value.
                    if (Current <= -BloodiedValue) State = LifeState.Dead;
                    else State = LifeState.Dying;
                }
                else if (State == LifeState.Conscious && knockOutIfDropped)
                {
                    State = LifeState.KnockedOut;
                }
                else
                {
                    State = LifeState.Dead;
                }
            }
            return (absorbed, lost);
        }

        /// <summary>
        /// Healing. Can't exceed maximum. A creature at 0 or fewer counts as at 0 first, so it reaches at least 1
        /// (healing the dying). Above 0 it is conscious again (still prone, which the caller keeps).
        /// Returns hit points regained.
        /// </summary>
        public int Heal(int amount)
        {
            if (HealingFilter != null) amount = HealingFilter(amount);
            if (amount <= 0 || State == LifeState.Dead || CannotRegainHitPoints) return 0;
            if (Current < 0) Current = 0;
            int before = Current;
            Current = Math.Min(Maximum, Current + amount);
            if (Current > 0) BecomeConscious();
            return Current - before;
        }

        /// <summary>
        /// Healing that requires spending a healing surge: the surge value plus any bonus.
        /// With no surges left, a dying creature is restored to 1 hit point (RU12 p. 49); otherwise nothing happens.
        /// Returns true if any healing happened.
        /// </summary>
        /// <summary>The creature can't regain hit points (filth fever stage 3, MV p. 298).</summary>
        public bool CannotRegainHitPoints { get; set; }

        /// <summary>Changes the hit points a healing effect gives (effects that stop or halve healing); null: none.</summary>
        public Func<int, int> HealingFilter { get; set; }

        /// <summary>Loses healing surges without healing (a disease); -1 loses all. Returns how many were lost.</summary>
        public int LoseSurges(int count)
        {
            int lost = count < 0 ? SurgesRemaining : Math.Min(count, SurgesRemaining);
            SurgesRemaining -= lost;
            return lost;
        }

        /// <summary>Spends a healing surge without regaining hit points (lay on hands). False if none is left.</summary>
        public bool SpendSurgeOnly()
        {
            if (SurgesRemaining <= 0) return false;
            SurgesRemaining--;
            return true;
        }

        public bool HealWithSurge(int bonus = 0)
        {
            if (State == LifeState.Dead) return false;
            if (SurgesRemaining > 0)
            {
                SurgesRemaining--;
                Heal(SurgeValue + bonus);
                return true;
            }
            if (Current <= 0)
            {
                RestoreToOne();
                return true;
            }
            return false;
        }

        /// <summary>
        /// "Is instead reduced to 1 hit point" (MV Grasping Zombie's deathless hunger): a monster just killed by damage is
        /// back at <paramref name="hp"/> hit points. False for adventurers or a creature that isn't at 0 or fewer.
        /// </summary>
        public bool ReturnFromZero(int hp)
        {
            if (IsAdventurer || State != LifeState.Dead || Current > 0 || hp < 1) return false;
            Current = Math.Min(Maximum, hp);
            State = LifeState.Conscious;
            return true;
        }

        /// <summary>
        /// Troll healing (MV Troll): a monster just killed by damage lies unconscious at 0 hit points instead. False for adventurers
        /// or a creature that isn't dead.
        /// </summary>
        public bool KnockOutFromDead()
        {
            if (IsAdventurer || State != LifeState.Dead) return false;
            Current = 0;
            State = LifeState.KnockedOut;
            return true;
        }

        /// <summary>A monster that was waiting unconscious for its revival dies for good.</summary>
        public void Kill()
        {
            if (IsAdventurer) return;
            State = LifeState.Dead;
        }

        /// <summary>Every healing surge of the day is back (epic trick).</summary>
        public void RestoreSurges() => SurgesRemaining = SurgesPerDay;

        /// <summary>A dead creature returns to life at 0 hit points (gift of life).</summary>
        public bool ReturnToLife()
        {
            if (State != LifeState.Dead) return false;
            Current = 0;
            State = LifeState.Dying;
            IsStabilized = false;
            DeathSaveFailures = 0;
            return true;
        }

        /// <summary>A monster waiting unconscious comes back with <paramref name="hp"/> hit points (troll healing).</summary>
        public bool Revive(int hp)
        {
            if (IsAdventurer || State != LifeState.KnockedOut || hp < 1) return false;
            Current = Math.Min(Maximum, hp);
            State = LifeState.Conscious;
            IsStabilized = false;
            return true;
        }

        /// <summary>Regeneration: only if the creature has at least 1 hit point.</summary>
        public int Regenerate(int amount)
        {
            if (Current < 1 || State != LifeState.Conscious) return 0;
            return Heal(amount);
        }

        /// <summary>Stabilize the dying (Heal DC 15): stops death saves until damaged; hit points unchanged.</summary>
        public void Stabilize()
        {
            if (State == LifeState.Dying) IsStabilized = true;
        }

        public bool NeedsDeathSave => State == LifeState.Dying && !IsStabilized;

        /// <summary>
        /// Death saving throw: a normal save (natural d20 plus save bonuses).
        /// 9 or lower: failure (third before a rest: death); 10–19: no change; 20 or higher: spend a surge,
        /// count as 0 hit points and regain the surge value. With no surge: restored to 1 hit point (Brief 02 §4 D5).
        /// </summary>
        public DeathSaveOutcome MakeDeathSave(int natural, int saveBonus = 0)
        {
            if (natural < 1 || natural > 20) throw new ArgumentOutOfRangeException(nameof(natural));
            if (!NeedsDeathSave) return DeathSaveOutcome.NotRequired;

            int total = natural + saveBonus;
            if (total <= 9)
            {
                DeathSaveFailures++;
                if (DeathSaveFailures >= 3)
                {
                    State = LifeState.Dead;
                    return DeathSaveOutcome.Died;
                }
                return DeathSaveOutcome.Failure;
            }
            if (total < 20) return DeathSaveOutcome.NoChange;

            if (SurgesRemaining > 0)
            {
                SurgesRemaining--;
                Current = 0;
                Heal(SurgeValue);
            }
            else
            {
                RestoreToOne();
            }
            return DeathSaveOutcome.Recovered;
        }

        /// <summary>Death save failures count until a short or extended rest.</summary>
        public void ResetDeathSaves() => DeathSaveFailures = 0;

        private void RestoreToOne()
        {
            Current = 1;
            BecomeConscious();
        }

        private void BecomeConscious()
        {
            if (State == LifeState.Dying || State == LifeState.KnockedOut)
            {
                State = LifeState.Conscious;
                IsStabilized = false;
            }
        }
    }
}
