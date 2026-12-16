using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    // Multiclassing. Ref: 05_feats_and_rituals/01_feat_rules_and_summaries.md "Class-Specific Multiclass Feats (PHB p. 208)",
    // "Power-Swap Feats (PHB p. 209)", "Paragon Multiclassing (PHB p. 209)"; the feats' own entries are in
    // 05_feats_and_rituals/04_feats_multiclass_and_combat_styles.md.

    /// <summary>The extra choice a class-specific multiclass feat asks for, besides the trained skill.</summary>
    public enum MulticlassOption
    {
        None,
        /// <summary>Arcane Initiate: a 1st-level at-will attack power of the class, used once per encounter.</summary>
        AtWillPower,
        /// <summary>Pact Initiate: a warlock pact; its at-will power, used once per encounter.</summary>
        Pact,
        /// <summary>Student of the Sword: one-handed or two-handed melee weapons.</summary>
        WeaponCategory,
    }

    /// <summary>What a class-specific multiclass feat gives.</summary>
    public sealed class MulticlassGrant
    {
        /// <summary>The second class: the hero counts as a member of it for feats and paragon paths.</summary>
        public string Class { get; set; }
        /// <summary>The skill the feat trains, or null to choose one from the class's skill list.</summary>
        public string Skill { get; set; }
        /// <summary>A class power the feat grants, or null.</summary>
        public string Power { get; set; }
        /// <summary>How often the granted power (or the chosen at-will) can be used.</summary>
        public PowerUsage? PowerUsage { get; set; }
        /// <summary>A limited form of a class feature the combat engine runs, or null.</summary>
        public ClassFeature? Feature { get; set; }
        /// <summary>Class features the hero counts as having, only for feat and paragon path prerequisites.</summary>
        public List<ClassFeature> CountsAs { get; set; } = new List<ClassFeature>();
        /// <summary>Implements the hero can use besides its own class's.</summary>
        public List<string> Implements { get; set; } = new List<string>();
        public MulticlassOption Option { get; set; }
    }

    /// <summary>Which power a power-swap feat trades.</summary>
    public enum PowerSwapSlot
    {
        Encounter,
        Utility,
        Daily,
    }

    /// <summary>
    /// The rules for multiclass picks. A pick's <see cref="FeatPick.Choice"/> holds the feat's choices:
    /// "skill" (when the feat lets the player choose one) and the option, joined by '|'; a power-swap pick holds
    /// "power given up&gt;power gained".
    /// </summary>
    public static class MulticlassRules
    {
        /// <summary>The paragon path id of paragon multiclassing (PHB p. 209: powers of the second class instead of a path).</summary>
        public const string ParagonMulticlass = "paragon-multiclassing";
        public const string ParagonMulticlassName = "Paragon Multiclassing";
        public const string SwordChoice = "student-of-the-sword";
        public const string OneHanded = "one-handed";
        public const string TwoHanded = "two-handed";

        public static readonly PowerSwapSlot[] Slots = { PowerSwapSlot.Encounter, PowerSwapSlot.Utility, PowerSwapSlot.Daily };

        /// <summary>The second class a set of feat picks multiclasses into, or null.</summary>
        public static string ClassOf(IEnumerable<FeatPick> picks, ContentLibrary lib) =>
            picks.Select(p => lib.TryFeat(p.Id)?.Multiclass?.Class).FirstOrDefault(c => c != null);

        public static (string Skill, string Option) Parse(MulticlassGrant grant, string choice)
        {
            if (choice == null) return (grant.Skill, null);
            var parts = choice.Split('|');
            if (grant.Skill != null) return (grant.Skill, parts[0]);
            return (parts[0], parts.Length > 1 ? parts[1] : null);
        }

        private static IEnumerable<string> SkillsOf(MulticlassGrant grant, ContentLibrary lib)
        {
            var cls = lib.TryClass(grant.Class);
            return cls == null ? Enumerable.Empty<string>() : cls.FixedSkills.Concat(cls.ClassSkills).Distinct().OrderBy(k => k, StringComparer.Ordinal);
        }

        private static IEnumerable<string> OptionsOf(MulticlassGrant grant, ContentLibrary lib)
        {
            switch (grant.Option)
            {
                case MulticlassOption.AtWillPower:
                    return lib.Powers.Where(p => p.Owner == grant.Class && p.Kind == PowerKind.Attack && p.Level == 1
                            && p.Usage == PowerUsage.AtWill && p.Unsupported == null)
                        .Select(p => p.Id).OrderBy(id => id, StringComparer.Ordinal);
                case MulticlassOption.Pact:
                    return PactsOf(grant, lib).Select(o => o.Id);
                case MulticlassOption.WeaponCategory:
                    return new[] { OneHanded, TwoHanded };
                default:
                    return new string[] { null };
            }
        }

        private static IEnumerable<FeatureOption> PactsOf(MulticlassGrant grant, ContentLibrary lib) =>
            lib.TryClass(grant.Class)?.FeatureChoices.Where(c => c.Id.IndexOf("pact", StringComparison.Ordinal) >= 0)
                .SelectMany(c => c.Options) ?? Enumerable.Empty<FeatureOption>();

        public static FeatureOption Pact(MulticlassGrant grant, string option, ContentLibrary lib) =>
            PactsOf(grant, lib).FirstOrDefault(o => o.Id == option);

        /// <summary>Every choice a class-specific multiclass feat offers this hero.</summary>
        public static IEnumerable<string> Choices(MulticlassGrant grant, CharacterSheet sheet, ContentLibrary lib)
        {
            var options = OptionsOf(grant, lib).ToList();
            if (grant.Option == MulticlassOption.AtWillPower) options.RemoveAll(sheet.Powers.Contains);
            if (grant.Skill != null) return options;
            var skills = SkillsOf(grant, lib).Where(k => !sheet.TrainedSkills.Contains(k)).ToList();
            return skills.SelectMany(k => options.Select(o => o == null ? k : k + "|" + o));
        }

        /// <summary>Null if the pick's choice is complete and legal.</summary>
        public static string ChoiceProblem(MulticlassGrant grant, FeatPick pick, ContentLibrary lib)
        {
            var (skill, option) = Parse(grant, pick.Choice);
            if (grant.Skill == null && !SkillsOf(grant, lib).Contains(skill)) return "choose a skill from the class's list";
            if (grant.Option == MulticlassOption.None) return grant.Skill != null && pick.Choice != null ? "takes no choice" : null;
            return OptionsOf(grant, lib).Contains(option) ? null : "choose what it grants";
        }

        // ---------------------------------------------------------------- Power swaps

        public static (string Old, string New) ParseSwap(string choice)
        {
            var parts = (choice ?? "").Split('>');
            return parts.Length == 2 ? (parts[0], parts[1]) : (null, null);
        }

        private static bool Fits(PowerDefinition p, PowerSwapSlot slot) =>
            p.Level >= 1 && (slot == PowerSwapSlot.Utility ? p.Kind == PowerKind.Utility
                : p.Kind == PowerKind.Attack && p.Usage == (slot == PowerSwapSlot.Encounter ? PowerUsage.Encounter : PowerUsage.Daily));

        /// <summary>Why this trade isn't legal, or null: a power of the hero's own class for one of the same kind and the same
        /// level or lower from the second class (PHB p. 209). <paramref name="held"/> is what the hero has before any swap.</summary>
        public static string SwapProblem(PowerSwapSlot slot, string choice, string ownClass, string secondClass, ICollection<string> held,
            ContentLibrary lib)
        {
            var (oldId, newId) = ParseSwap(choice);
            var was = oldId == null ? null : lib.TryPower(oldId);
            var now = newId == null ? null : lib.TryPower(newId);
            if (was == null || now == null) return "choose the power to give up and the power to gain";
            if (!held.Contains(oldId) || was.Owner != ownClass || !Fits(was, slot)) return $"give up one of the hero's {Name(slot)} powers";
            if (now.Owner != secondClass || !Fits(now, slot) || now.Level > was.Level || now.Unsupported != null || held.Contains(newId))
                return $"gain a {Name(slot)} power of the second class of level {was.Level} or lower";
            return null;
        }

        /// <summary>Every legal trade, the higher-level powers first.</summary>
        public static IEnumerable<string> SwapChoices(PowerSwapSlot slot, CharacterSheet sheet, ContentLibrary lib)
        {
            var second = sheet.SecondClass;
            if (second == null) return Enumerable.Empty<string>();
            var held = sheet.PowersBeforeSwaps;
            var mine = held.Select(lib.TryPower).Where(p => p != null && p.Owner == sheet.Build.Class && Fits(p, slot))
                .OrderByDescending(p => p.Level).ThenBy(p => p.Name, StringComparer.Ordinal).ToList();
            var theirs = lib.Powers.Where(p => p.Owner == second && Fits(p, slot) && p.Unsupported == null && !held.Contains(p.Id))
                .OrderByDescending(p => p.Level).ThenBy(p => p.Name, StringComparer.Ordinal).ToList();
            return mine.SelectMany(was => theirs.Where(now => now.Level <= was.Level).Select(now => was.Id + ">" + now.Id)).ToList();
        }

        private static string Name(PowerSwapSlot slot) =>
            slot == PowerSwapSlot.Utility ? "utility" : slot == PowerSwapSlot.Encounter ? "encounter attack" : "daily attack";

        /// <summary>Paragon multiclassing needs all three power-swap feats (PHB p. 209).</summary>
        public static bool CanParagonMulticlass(CharacterSheet sheet) =>
            sheet.SecondClass != null && Slots.All(s => sheet.FeatDefinitions.Any(f => f?.Swap == s));

        // ---------------------------------------------------------------- Naming

        /// <summary>A pick's choice as a player reads it, for any feat.</summary>
        public static string Label(FeatDefinition feat, string choice, ContentLibrary lib)
        {
            if (choice == null) return null;
            string Skill(string id) => lib.Skills.FirstOrDefault(k => k.Id == id)?.Name ?? id;
            string Power(string id) => lib.TryPower(id)?.Name ?? id;
            if (feat?.Swap != null)
            {
                var (was, now) = ParseSwap(choice);
                return was == null ? choice : $"{Power(was)} → {Power(now)}";
            }
            if (feat?.Multiclass is MulticlassGrant grant)
            {
                var (skill, option) = Parse(grant, choice);
                string what = grant.Option == MulticlassOption.AtWillPower ? Power(option)
                    : grant.Option == MulticlassOption.Pact ? Pact(grant, option, lib)?.Name ?? option : option;
                if (grant.Skill != null) return what;
                return what == null ? Skill(skill) : $"{Skill(skill)}, {what}";
            }
            return choice;
        }

        // ---------------------------------------------------------------- What it gives the sheet

        /// <summary>Adds the multiclass feats' powers, features and implements to a sheet, then applies the power swaps.</summary>
        internal static void Apply(CharacterSheet sheet, ContentLibrary lib)
        {
            var feats = sheet.Feats.Zip(sheet.FeatDefinitions, (pick, def) => (pick, def)).Where(x => x.def != null).ToList();
            foreach (var (pick, def) in feats.Where(x => x.def.Multiclass != null))
            {
                var grant = def.Multiclass;
                sheet.SecondClass = grant.Class;
                if (grant.Feature != null) sheet.Features.Add(grant.Feature.Value);
                foreach (var f in grant.CountsAs) sheet.PrerequisiteFeatures.Add(f);
                foreach (var i in grant.Implements) sheet.ImplementIds.Add(i);
                var (_, option) = Parse(grant, pick.Choice);
                var granted = new List<string>();
                if (grant.Power != null) granted.Add(grant.Power);
                if (grant.Option == MulticlassOption.AtWillPower && option != null) granted.Add(option);
                if (grant.Option == MulticlassOption.Pact && Pact(grant, option, lib) is FeatureOption pact)
                {
                    granted.AddRange(pact.Powers);
                    foreach (var f in pact.Features) sheet.PrerequisiteFeatures.Add(f);
                }
                foreach (var id in granted)
                {
                    if (!sheet.Powers.Contains(id)) sheet.Powers.Add(id);
                    if (grant.PowerUsage != null) sheet.UsageOverrides[id] = grant.PowerUsage.Value;
                }
            }
            sheet.PowersBeforeSwaps.AddRange(sheet.Powers);
            if (sheet.SecondClass == null) return;
            foreach (var (pick, def) in feats.Where(x => x.def.Swap != null).OrderBy(x => x.def.Swap))
            {
                if (SwapProblem(def.Swap.Value, pick.Choice, sheet.Build.Class, sheet.SecondClass, sheet.PowersBeforeSwaps, lib) != null)
                    continue; // the power given up has since been replaced: the swap lapses until it is made again
                var (was, now) = ParseSwap(pick.Choice);
                int i = sheet.Powers.IndexOf(was);
                if (i >= 0 && !sheet.Powers.Contains(now)) sheet.Powers[i] = now;
            }
        }
    }
}
