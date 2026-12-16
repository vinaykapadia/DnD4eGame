using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    // Levelling (Brief 12). The corpus tables are data (Assets/Content/rules/advancement.json); a hero's choices are kept
    // level by level in its CharacterBuild, and every number is derived from them.

    /// <summary>What the power schedule gives at a level.</summary>
    public enum PowerGainKind
    {
        Utility,
        /// <summary>A new encounter attack power.</summary>
        Encounter,
        /// <summary>A new daily attack power.</summary>
        Daily,
        /// <summary>From 13th level: swap a lower-level encounter attack power for one of the new level (PHB p. 29).</summary>
        ReplaceEncounter,
        ReplaceDaily,
    }

    public sealed class PowerGain
    {
        public int Level { get; set; }
        public PowerGainKind Gain { get; set; }
    }

    /// <summary>The feats a class's builds suggest, for the auto-pick (Brief 12 §6 L14).</summary>
    public sealed class SuggestedFeats
    {
        public string Class { get; set; }
        public List<string> Feats { get; set; } = new List<string>();
        public SourceRef Source { get; set; }
    }

    /// <summary>
    /// The advancement tables. Ref: 01_core_mechanics_and_skills.md §2 "Gaining Levels (RC pp. 85–87)";
    /// 04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md "Character Advancement Table (PHB p. 29)".
    /// </summary>
    public sealed class AdvancementDefinition
    {
        /// <summary>The highest level the game opens so far (Brief 12 §6 L5; paragon tier added later).</summary>
        public int OpenLevel { get; set; } = 1;
        /// <summary>Total XP needed for each level, index 0 = 1st level.</summary>
        public List<int> Experience { get; set; } = new List<int>();
        /// <summary>Levels where two ability scores of the player's choice each rise by 1.</summary>
        public List<int> AbilityIncreaseLevels { get; set; } = new List<int>();
        /// <summary>Levels where every ability score rises by 1.</summary>
        public List<int> AllAbilityLevels { get; set; } = new List<int>();
        /// <summary>Levels after 1st that give a feat.</summary>
        public List<int> FeatLevels { get; set; } = new List<int>();
        public List<PowerGain> Powers { get; set; } = new List<PowerGain>();
        public List<SuggestedFeats> SuggestedFeats { get; set; } = new List<SuggestedFeats>();
        public SourceRef Source { get; set; }

        /// <summary>The last level in the table.</summary>
        public int TableLevels => Experience.Count;
        public int XpFor(int level) => Experience[Math.Max(1, Math.Min(level, Experience.Count)) - 1];
        /// <summary>How many daily attack powers a hero uses a day: the 1st-level one and one per later daily gain.</summary>
        public int DailySlots(int level) => 1 + Powers.Count(p => p.Gain == PowerGainKind.Daily && p.Level <= level);
        public int UtilitySlots(int level) => Powers.Count(p => p.Gain == PowerGainKind.Utility && p.Level <= level);
    }

    // ---------------------------------------------------------------- A character's choices, level by level

    public sealed class PowerSwap
    {
        public string Old { get; set; }
        public string New { get; set; }
    }

    public enum RetrainKind
    {
        Feat,
        Power,
        Skill,
    }

    /// <summary>The one optional swap at a new level (01 §2 "Retraining (RC p. 87)").</summary>
    public sealed class Retraining
    {
        public RetrainKind Kind { get; set; }
        /// <summary>A feat, power or skill id.</summary>
        public string Old { get; set; }
        public string New { get; set; }
        /// <summary>What the new feat is taken for, if it asks.</summary>
        public string NewChoice { get; set; }
    }

    /// <summary>Everything chosen on reaching one level.</summary>
    public sealed class LevelChoices
    {
        public int Level { get; set; }
        /// <summary>The two ability scores raised by 1.</summary>
        public List<Ability> Abilities { get; set; } = new List<Ability>();
        public List<FeatPick> Feats { get; set; } = new List<FeatPick>();
        /// <summary>New powers (a wizard's new spellbook entries).</summary>
        public List<string> Powers { get; set; } = new List<string>();
        /// <summary>A required replacement from 13th level.</summary>
        public List<PowerSwap> Replaced { get; set; } = new List<PowerSwap>();
        public Retraining Retrain { get; set; }
        /// <summary>The paragon path taken at 11th level.</summary>
        public string ParagonPath { get; set; }
        /// <summary>The epic destiny taken at 21st level.</summary>
        public string EpicDestiny { get; set; }
        /// <summary>Power-swap feats traded again at this level: feat id to "power given up&gt;power gained" (PHB p. 209:
        /// "each time you gain a level you can redo the swap").</summary>
        public Dictionary<string, string> Swaps { get; set; }
        /// <summary>Paragon multiclassing at 11th level: an at-will power traded for one of the second class.</summary>
        public PowerSwap AtWillSwap { get; set; }
        /// <summary>The path's and destiny's <see cref="ParagonChoice"/> answers: choice id to option or weapon id.</summary>
        public Dictionary<string, string> PathChoices { get; set; }

        public LevelChoices Copy() => new LevelChoices
        {
            Level = Level,
            ParagonPath = ParagonPath,
            EpicDestiny = EpicDestiny,
            Swaps = Swaps == null ? null : new Dictionary<string, string>(Swaps),
            AtWillSwap = AtWillSwap == null ? null : new PowerSwap { Old = AtWillSwap.Old, New = AtWillSwap.New },
            PathChoices = PathChoices == null ? null : new Dictionary<string, string>(PathChoices),
            Abilities = Abilities.ToList(),
            Feats = Feats.Select(f => new FeatPick { Id = f.Id, Choice = f.Choice }).ToList(),
            Powers = Powers.ToList(),
            Replaced = Replaced.Select(r => new PowerSwap { Old = r.Old, New = r.New }).ToList(),
            Retrain = Retrain == null ? null : new Retraining { Kind = Retrain.Kind, Old = Retrain.Old, New = Retrain.New, NewChoice = Retrain.NewChoice },
        };
    }

    /// <summary>The choices a build's history adds up to: what it holds at its level.</summary>
    public sealed class CharacterHistory
    {
        public List<FeatPick> Feats { get; } = new List<FeatPick>();
        public List<string> Powers { get; } = new List<string>();
        public List<string> Skills { get; } = new List<string>();
        /// <summary>One entry per +1.</summary>
        public List<Ability> Increases { get; } = new List<Ability>();
        public string ParagonPath { get; private set; }
        public string EpicDestiny { get; private set; }
        public Dictionary<string, string> PathChoices { get; } = new Dictionary<string, string>();

        public static CharacterHistory Of(CharacterBuild build)
        {
            var h = new CharacterHistory();
            h.Feats.AddRange(build.Feats);
            h.Powers.AddRange(build.Powers);
            h.Skills.AddRange(build.Skills);
            foreach (var l in build.Levels.Where(l => l.Level <= build.Level).OrderBy(l => l.Level)) h.Apply(l);
            return h;
        }

        private void Apply(LevelChoices l)
        {
            Increases.AddRange(l.Abilities);
            if (l.ParagonPath != null) ParagonPath = l.ParagonPath;
            if (l.EpicDestiny != null) EpicDestiny = l.EpicDestiny;
            if (l.PathChoices != null) foreach (var kv in l.PathChoices) PathChoices[kv.Key] = kv.Value;
            Feats.AddRange(l.Feats);
            Powers.AddRange(l.Powers);
            foreach (var swap in l.Replaced) Replace(Powers, swap.Old, swap.New);
            if (l.AtWillSwap != null) Replace(Powers, l.AtWillSwap.Old, l.AtWillSwap.New);
            if (l.Swaps != null)
                foreach (var kv in l.Swaps)
                {
                    int at = Feats.FindIndex(f => f.Id == kv.Key);
                    if (at >= 0) Feats[at] = new FeatPick { Id = kv.Key, Choice = kv.Value };
                }
            var r = l.Retrain;
            if (r == null || r.Old == null || r.New == null) return;
            switch (r.Kind)
            {
                case RetrainKind.Feat:
                    int i = Feats.FindIndex(f => f.Id == r.Old);
                    if (i >= 0) Feats[i] = new FeatPick { Id = r.New, Choice = r.NewChoice };
                    break;
                case RetrainKind.Power:
                    Replace(Powers, r.Old, r.New);
                    break;
                default:
                    Replace(Skills, r.Old, r.New);
                    break;
            }
        }

        private static void Replace(List<string> list, string old, string with)
        {
            int i = list.IndexOf(old);
            if (i >= 0) list[i] = with;
        }
    }

    // ---------------------------------------------------------------- What a level asks for

    /// <summary>One group of powers to pick at a level.</summary>
    public sealed class PowerSlot
    {
        public PowerKind Kind { get; set; }
        /// <summary>Attack powers: encounter or daily. Null for utility powers, whose usage varies.</summary>
        public PowerUsage? Usage { get; set; }
        /// <summary>A hero's new power is of the slot's level or lower (DMG p. 143: "you may keep lower-level powers");
        /// a wizard's new spells are of exactly that level (PHB p. 158).</summary>
        public int Level { get; set; }
        public bool ExactLevel { get; set; }
        public int Count { get; set; }
        /// <summary>Other classes whose powers can fill the slot (Eternal Seeker: "from any class"), or null.</summary>
        public HashSet<string> AlsoClasses { get; set; }
        /// <summary>The only class whose powers can fill the slot (paragon multiclassing), or null.</summary>
        public string OnlyClass { get; set; }

        public bool Fits(PowerDefinition p, string classId) =>
            (OnlyClass != null ? p.Owner == OnlyClass : p.Owner == classId || AlsoClasses?.Contains(p.Owner) == true) && p.Kind == Kind && (Usage == null || p.Usage == Usage)
            && p.Level >= 1 && (ExactLevel ? p.Level == Level : p.Level <= Level);

        public string Describe()
        {
            string what = Kind == PowerKind.Utility ? "utility power" : $"{(Usage == PowerUsage.Daily ? "daily" : "encounter")} attack power";
            if (ExactLevel) what = what.Replace("power", "spell");
            if (OnlyClass != null) what = $"{OnlyClass} {what}";
            return $"{Count} {what}{(Count > 1 ? "s" : "")} of level {Level}{(ExactLevel ? "" : " or lower")}";
        }
    }

    /// <summary>What a hero must choose on reaching a level (Brief 12 §4.1).</summary>
    public sealed class LevelUpPlan
    {
        public const string ExpandedSpellbook = "expanded-spellbook";
        /// <summary>"At 11th level, you choose a paragon path" (PHB p. 26, Character Advancement Table).</summary>
        public const int ParagonLevel = 11;
        /// <summary>"Choose an epic destiny at 21st level" (PHB p. 172).</summary>
        public const int EpicLevel = 21;
        public const string EternalSeeker = "eternal-seeker";

        public int Level { get; private set; }
        public int AbilityIncreases { get; private set; }
        public bool AllAbilities { get; private set; }
        public int Feats { get; private set; }
        public bool ParagonPath { get; private set; }
        public bool EpicDestiny { get; private set; }
        public List<PowerSlot> Powers { get; } = new List<PowerSlot>();
        /// <summary>From 13th level: the usage of the attack power that must be replaced, or null.</summary>
        public PowerUsage? Replace { get; private set; }

        /// <summary>The plan for <paramref name="level"/>, for a hero built up to the level before it. The choices made so far
        /// matter only for Expanded Spellbook, which adds spells.</summary>
        public static LevelUpPlan For(CharacterBuild before, int level, ContentLibrary lib, LevelChoices choices = null)
        {
            var adv = lib.Advancement ?? throw new InvalidOperationException("No advancement table is loaded.");
            var plan = new LevelUpPlan
            {
                Level = level,
                AbilityIncreases = adv.AbilityIncreaseLevels.Contains(level) ? 2 : 0,
                AllAbilities = adv.AllAbilityLevels.Contains(level),
                Feats = adv.FeatLevels.Count(l => l == level),
                ParagonPath = level == ParagonLevel && lib.ParagonPaths.Any(p => p.Class == before.Class),
                EpicDestiny = level == EpicLevel && lib.EpicDestinies.Any(),
            };
            var cls = lib.TryClass(before.Class);
            bool spellbook = cls != null && cls.Features.Contains(ClassFeature.Spellbook);
            var had = CharacterHistory.Of(before).Feats.Any(f => f.Id == ExpandedSpellbook);
            bool has = had || (choices != null && (choices.Feats.Any(f => f.Id == ExpandedSpellbook)
                                                   || (choices.Retrain?.Kind == RetrainKind.Feat && choices.Retrain.New == ExpandedSpellbook)));
            foreach (var gain in adv.Powers.Where(g => g.Level == level))
            {
                switch (gain.Gain)
                {
                    case PowerGainKind.Utility:
                        plan.Powers.Add(new PowerSlot { Kind = PowerKind.Utility, Level = level, Count = spellbook ? 2 : 1, ExactLevel = spellbook });
                        break;
                    case PowerGainKind.Encounter:
                        plan.Powers.Add(new PowerSlot { Kind = PowerKind.Attack, Usage = PowerUsage.Encounter, Level = level, Count = 1 });
                        break;
                    case PowerGainKind.Daily:
                        // Wizard: two spells of the new level, three with Expanded Spellbook (PHB p. 158; PHB p. 195).
                        plan.Powers.Add(new PowerSlot { Kind = PowerKind.Attack, Usage = PowerUsage.Daily, Level = level,
                            Count = spellbook ? (has ? 3 : 2) : 1, ExactLevel = spellbook });
                        break;
                    case PowerGainKind.ReplaceEncounter:
                        plan.Replace = PowerUsage.Encounter;
                        break;
                    case PowerGainKind.ReplaceDaily:
                        plan.Replace = PowerUsage.Daily;
                        break;
                }
            }
            // Paragon multiclassing: powers of the second class instead of a path's (PHB p. 209).
            var paragon = choices?.ParagonPath ?? CharacterHistory.Of(before).ParagonPath;
            if (paragon == MulticlassRules.ParagonMulticlass
                && MulticlassRules.ClassOf(CharacterHistory.Of(before).Feats, lib) is string second)
            {
                if (level == ParagonLevel)
                {
                    plan.AtWillSwapClass = second;
                    plan.Powers.Add(new PowerSlot { Kind = PowerKind.Attack, Usage = PowerUsage.Encounter, Level = 7, Count = 1, OnlyClass = second });
                }
                if (level == 12) plan.Powers.Add(new PowerSlot { Kind = PowerKind.Utility, Level = 10, Count = 1, OnlyClass = second });
                if (level == 20) plan.Powers.Add(new PowerSlot { Kind = PowerKind.Attack, Usage = PowerUsage.Daily, Level = 19, Count = 1, OnlyClass = second });
            }
            // Expanded Spellbook taken now also adds one daily spell of every daily level already known (PHB p. 195).
            if (spellbook && has && !had)
                foreach (var known in new[] { 1 }.Concat(adv.Powers.Where(g => g.Gain == PowerGainKind.Daily && g.Level < level).Select(g => g.Level)))
                    plan.Powers.Add(new PowerSlot { Kind = PowerKind.Attack, Usage = PowerUsage.Daily, Level = known, Count = 1, ExactLevel = true });
            // Eternal Seeker: powers gained by level can come from any class, and a 26th-level 22nd-level utility (PHB p. 175).
            if (CharacterHistory.Of(before).EpicDestiny == EternalSeeker && level > EpicLevel)
            {
                var classes = new HashSet<string>(lib.Classes.Select(c => c.Id));
                if (level == 26)
                    plan.Powers.Add(new PowerSlot { Kind = PowerKind.Utility, Level = 22, ExactLevel = true, Count = 1 });
                foreach (var slot in plan.Powers.Where(s => s.OnlyClass == null)) slot.AlsoClasses = classes;
                plan.AnyClass = classes;
            }
            return plan;
        }

        /// <summary>Other classes a replaced-in power may come from (Eternal Seeker), or null.</summary>
        public HashSet<string> AnyClass { get; private set; }
        /// <summary>Paragon multiclassing: an at-will power can be traded for one of this class's, or null.</summary>
        public string AtWillSwapClass { get; private set; }
    }
}
