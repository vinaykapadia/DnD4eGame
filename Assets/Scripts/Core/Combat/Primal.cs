using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>A rage, guardian form or stance effect, held on <see cref="Effect.Primal"/>.</summary>
    public sealed class PrimalHold
    {
        public PrimalDefinition Def { get; set; }
        public int Amount { get; set; }
        public string PowerId { get; set; }
        /// <summary>A once-only part that has fired.</summary>
        public bool Used { get; set; }
        /// <summary>World serpent rage: the enemies next to the holder at the start of its turn.</summary>
        public List<string> Adjacent { get; set; }
    }

    /// <summary>
    /// Barbarian rages and features and warden guardian forms. Ref: Docs/RulesCorpus/04_character_creation_and_classes/
    /// 05_classes_primal_psionic_shadow/barbarian.md "Barbarian (PHB2 pp. 48–65)" and warden.md "Warden (PHB2 pp. 152–169)".
    /// </summary>
    public static class PrimalFeatures
    {
        public static IEnumerable<Effect> Holds(Combatant c, PrimalTrick trick) =>
            c.Effects.Where(e => e.Primal != null && e.Primal.Def.Trick == trick).ToList();

        public static int Total(Combatant c, PrimalTrick trick) => Holds(c, trick).Sum(e => e.Primal.Amount);

        public static bool Raging(Combatant c) => c.Effects.Any(e => e.Primal?.Def.Rage == true);

        /// <summary>Marks a once-per-round use; false when already used since the holder's last turn started.</summary>
        public static bool OncePerRound(Combatant c, string what, string turnId)
        {
            string name = what + " used";
            if (c.Effects.Any(e => e.Name == name)) return false;
            c.AddEffect(new Effect(name, c.Id, DurationKind.StartOfNextTurn, c.Id) { Beneficial = true }, turnId);
            return true;
        }

        /// <summary>Font of Life (PHB2 p. 153): a save at the start of the turn against one save-ends effect, worst first.</summary>
        public static void FontOfLife(Combatant c, TurnLog log)
        {
            if (c.DeathRandom == null || c.HitPoints.IsDead) return;
            var e = c.EffectList.Where(x => x.Duration == DurationKind.SaveEnds && !x.Beneficial)
                .OrderByDescending(x => x.Ongoing.Count > 0 ? 2 : x.Conditions.Count > 0 ? 1 : 0).FirstOrDefault();
            if (e == null) return;
            log.Add($"{c.Id} uses Font of Life against {e.Name}.");
            if (TurnBoundaries.MakeSavingThrow(c, e, Dice.RollD20(c.DeathRandom), log, endOfTurn: false) && e.Ongoing.Count > 0)
                c.IgnoredOngoingThisTurn = true;
        }

        /// <summary>Ends the other rages, forms or stances of a creature that starts a new one.</summary>
        public static void EndOthers(Combatant c, PrimalDefinition def, string powerId)
        {
            foreach (var old in c.Effects.Where(e => e.Primal != null && e.Primal.PowerId != powerId
                         && (def.Rage && e.Primal.Def.Rage || def.Form && e.Primal.Def.Form || def.Stance && e.Primal.Def.Stance)).ToList())
                c.RemoveEffect(old);
        }

        /// <summary>Puts one part of a rage, form or stance on <paramref name="who"/>.</summary>
        public static void Start(Combatant who, PrimalDefinition def, string powerId, string powerName, DurationKind duration, string turnId)
        {
            EndOthers(who, def, powerId);
            int amount = (who.Level >= 21 && def.AmountAt21 > 0 ? def.AmountAt21 : def.Amount)
                         + (def.Ability != null ? Math.Max(0, who.AbilityModifier(def.Ability.Value)) : 0) + (def.HalfLevel ? who.Level / 2 : 0);
            string kind = def.Rage ? "rage" : def.Form ? "form" : def.Stance ? "stance" : def.Trick.ToString().ToLowerInvariant();
            var e = new Effect($"{powerName} ({kind})", who.Id, duration, who.Id)
            {
                Primal = new PrimalHold { Def = def, Amount = amount, PowerId = powerId }, Beneficial = true,
            };
            switch (def.Trick)
            {
                case PrimalTrick.Speed: e.SpeedModifier = amount; break;
                case PrimalTrick.Regeneration: e.Regeneration = amount; break;
                case PrimalTrick.Resist:
                    e.ResistTypes = def.Types == DamageTypes.None ? (DamageTypes)(~0) : def.Types;
                    e.ResistAmount = amount;
                    break;
                case PrimalTrick.Defense: e.DefenseModifier = amount; e.DefenseOnly = def.Defense; break;
                case PrimalTrick.CriticalRange: e.CritMinOwn = amount; break;
                case PrimalTrick.Fly: e.FlySpeed = amount > 0 ? amount : who.Speed; break;
                case PrimalTrick.NoForcedMovement: e.CannotBeForceMoved = true; break;
                case PrimalTrick.Insubstantial: e.Insubstantial = true; break;
                case PrimalTrick.InsubstantialWhileBloodied: e.Insubstantial = who.HitPoints.IsBloodied; break;
            }
            who.AddEffect(e, turnId);
        }

        /// <summary>Winter ghost's insubstantiality follows the bloodied state; a silver phoenix answers the drop to 0.</summary>
        internal static void OnDamaged(Combatant c, LifeState before, IList<string> notes)
        {
            foreach (var e in Holds(c, PrimalTrick.InsubstantialWhileBloodied)) e.Insubstantial = c.HitPoints.IsBloodied;
            if (before != LifeState.Conscious || c.HitPoints.State != LifeState.Dying && c.HitPoints.State != LifeState.KnockedOut) return;
            var phoenix = Holds(c, PrimalTrick.SurgeOnDrop).FirstOrDefault(e => !e.Primal.Used);
            if (phoenix == null || c.HitPoints.SurgesRemaining <= 0) return;
            // Crimson phoenix answers every drop; silver and winter phoenix only the first.
            if (phoenix.Primal.Def.Amount == 0) phoenix.Primal.Used = true;
            int was = Math.Max(0, c.HitPoints.Current);
            c.HitPoints.HealWithSurge();
            int healed = c.HitPoints.Current - was;
            c.SetProne(false);
            notes.Add($"{c.Id} spends a healing surge as an immediate interrupt and regains {healed} hit points ({phoenix.Name}).");
        }
    }
}
