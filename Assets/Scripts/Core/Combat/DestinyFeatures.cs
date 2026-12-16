using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// The PHB epic destinies' features (06_epic_destinies.md, PHB pp. 173-175). Their limited uses are kept as entries in the
    /// power usage tracker, so rests and saved games treat them like powers.
    /// </summary>
    public static class DestinyFeatures
    {
        public const string DivineRecovery = "feature-divine-recovery";
        public const string ArcaneSpirit = "feature-arcane-spirit";
        public const string SpellRecall = "feature-spell-recall";
        public const string Disposition = "feature-tricksters-disposition";
        public const string DivineMiracle = "feature-divine-miracle";
        public const string ArcaneMastery = "feat-arcane-mastery";
        public const string EpicResurgence = "feat-epic-resurgence";
        private static readonly string[] Fortune = { "feature-sly-fortune-1", "feature-sly-fortune-2", "feature-sly-fortune-3" };

        public static void Register(Combatant c)
        {
            if (c.Has(ClassFeature.DivineRecovery)) Add(c, DivineRecovery, PowerUsage.Daily);
            if (c.Has(ClassFeature.ArcaneSpirit)) Add(c, ArcaneSpirit, PowerUsage.Daily);
            if (c.Has(ClassFeature.SpellRecall)) Add(c, SpellRecall, PowerUsage.Daily);
            if (c.Has(ClassFeature.TrickstersDisposition)) Add(c, Disposition, PowerUsage.Daily);
            if (c.Has(ClassFeature.DivineMiracle)) Add(c, DivineMiracle, PowerUsage.Encounter);
            if (c.HasFeat("arcane-mastery")) Add(c, ArcaneMastery, PowerUsage.Encounter);
            if (c.HasFeat("epic-resurgence")) Add(c, EpicResurgence, PowerUsage.Encounter);
            if (c.Has(ClassFeature.SlyFortunesFavor))
                foreach (var id in Fortune) Add(c, id, PowerUsage.Daily);
        }

        private static void Add(Combatant c, string id, PowerUsage usage)
        {
            if (!c.Powers.IsRegistered(id)) c.Powers.Register(id, usage);
        }

        public static bool Ready(Combatant c, string id) => c.Powers.IsRegistered(id) && c.Powers.IsAvailable(id);

        /// <summary>How many of Sly Fortune's Favor's three rerolls are left today.</summary>
        public static int FortuneLeft(Combatant c) => Fortune.Count(id => Ready(c, id));

        public static void UseFortune(Combatant c) => c.Powers.TryUse(Fortune.First(id => Ready(c, id)));

        /// <summary>
        /// Sly Fortune's Favor on a failed saving throw: a new d20 with the same modifiers, which stands. Returns it, or null.
        /// </summary>
        public static int? RerollSave(Combatant c, int total, string against, IRandomNatural roll, Func<Combatant, string, bool> ask)
        {
            if (ask == null || total >= 10 || FortuneLeft(c) == 0 || c.HitPoints.State == LifeState.Dead
                || !ask(c, $"Sly Fortune's Favor: reroll the saving throw against {against} ({FortuneLeft(c)} left today)?")) return null;
            UseFortune(c);
            return roll();
        }

        public delegate int IRandomNatural();

        /// <summary>Divine Recovery and Arcane Spirit, after the creature takes damage.</summary>
        public static void OnDamaged(Combatant c, LifeState before, List<string> notes)
        {
            if (before != LifeState.Conscious) return;
            var state = c.HitPoints.State;
            if (state == LifeState.Dying && Ready(c, DivineRecovery))
            {
                c.Powers.TryUse(DivineRecovery);
                c.Heal(c.HitPoints.Maximum / 2);
                notes.Add($"{c.Id} rises with half its hit points (Divine Recovery).");
            }
            else if (state == LifeState.Dead && Ready(c, ArcaneSpirit) && c.HitPoints.ReturnToLife())
            {
                // Spirit form: maximum hit points, insubstantial and phasing, no daily spells, until the fight ends.
                c.Powers.TryUse(ArcaneSpirit);
                c.Heal(c.HitPoints.Maximum);
                c.Feature.SpiritForm = true;
                c.Phasing = true;
                c.AddEffect(new Effect("Arcane Spirit", c.Id, DurationKind.EndOfEncounter, c.Id) { Insubstantial = true, Beneficial = true }, c.Id);
                notes.Add($"{c.Id}'s spirit leaves its body (Arcane Spirit).");
            }
        }
    }
}
