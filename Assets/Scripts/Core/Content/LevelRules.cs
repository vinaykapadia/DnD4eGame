using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>One power offered for a slot.</summary>
    public sealed class PowerOption
    {
        public PowerDefinition Power { get; set; }
        /// <summary>A power the engine can't run yet can be picked only if the slot has no runnable one (Brief 12 §6 L6).</summary>
        public bool Selectable { get; set; }
    }

    /// <summary>
    /// The rules for one level's choices: what is offered, what is legal, and a legal default (Brief 12 §4.1).
    /// Ref: 01_core_mechanics_and_skills.md §2 "Gaining Levels (RC pp. 85–87)", "Retraining (RC p. 87)".
    /// </summary>
    public static class LevelRules
    {
        /// <summary>The powers that could fill <paramref name="slot"/>: those the hero doesn't already have.</summary>
        public static List<PowerOption> PowerOptions(CharacterBuild before, PowerSlot slot, ContentLibrary lib)
        {
            var sheet = CharacterSheet.Compute(before, lib);
            var known = new HashSet<string>(sheet.Powers.Concat(sheet.PowersBeforeSwaps));
            var fits = lib.Powers.Where(p => slot.Fits(p, before.Class) && !known.Contains(p.Id)
                    && (p.RequiresTrained == null || sheet.TrainedSkills.Contains(p.RequiresTrained)))
                .OrderByDescending(p => p.Level).ThenBy(p => p.Name, StringComparer.Ordinal).ToList();
            bool anyRunnable = fits.Any(p => p.Unsupported == null);
            return fits.Select(p => new PowerOption { Power = p, Selectable = p.Unsupported == null || !anyRunnable }).ToList();
        }

        /// <summary>Feats that could be taken now, on a hero already at the new level. A feat that asks for a choice is listed
        /// if some choice qualifies.</summary>
        public static List<FeatDefinition> FeatOptions(CharacterBuild at, ContentLibrary lib)
        {
            var sheet = CharacterSheet.Compute(at, lib);
            return lib.Feats.Where(f => FeatRules.Supported(f) && PicksFor(f, sheet, lib).Any())
                .OrderBy(f => f.Name, StringComparer.Ordinal).ToList();
        }

        /// <summary>Every legal way to take a feat on this sheet, leaving out what the hero already has.</summary>
        public static IEnumerable<FeatPick> PicksFor(FeatDefinition feat, CharacterSheet sheet, ContentLibrary lib)
        {
            if (!feat.Repeatable && sheet.HasFeat(feat.Id)) yield break;
            foreach (var choice in Choices(feat, sheet, lib))
            {
                if (sheet.Feats.Any(f => f.Id == feat.Id && f.Choice == choice)) continue;
                var pick = new FeatPick { Id = feat.Id, Choice = choice };
                if (FeatRules.Unmet(feat, pick, sheet, lib) == null) yield return pick;
            }
        }

        public static IEnumerable<string> Choices(FeatDefinition feat, CharacterSheet sheet, ContentLibrary lib)
        {
            var kind = feat.Choice;
            switch (kind)
            {
                case FeatChoiceKind.Multiclass: return MulticlassRules.Choices(feat.Multiclass, sheet, lib);
                case FeatChoiceKind.PowerSwap: return MulticlassRules.SwapChoices(feat.Swap.Value, sheet, lib);
                case FeatChoiceKind.None: return new string[] { null };
                case FeatChoiceKind.Skill: return lib.Skills.Select(s => s.Id).OrderBy(s => s, StringComparer.Ordinal);
                case FeatChoiceKind.TrainedSkill: return sheet.TrainedSkills.OrderBy(s => s, StringComparer.Ordinal);
                case FeatChoiceKind.ImplementMastery: return FeatRules.ImplementChoices(sheet).Select(o => o.Id);
                case FeatChoiceKind.Weapon: return lib.Weapons.Where(w => w.PriceGp != null).Select(w => w.Id);
                default: return lib.Weapons.SelectMany(w => w.Groups).Distinct().OrderBy(g => g, StringComparer.Ordinal);
            }
        }

        // ---------------------------------------------------------------- Validation

        /// <summary>Checks one level's choices for a hero built up to the level before. Every problem is added.</summary>
        public static void Check(CharacterBuild before, LevelChoices choices, ContentLibrary lib, List<string> problems)
        {
            int level = choices.Level;
            string L = $"Level {level}: ";
            var plan = LevelUpPlan.For(before, level, lib, choices);
            var old = CharacterSheet.Compute(before, lib);
            var at = before.With(choices);
            var sheet = CharacterSheet.Compute(at, lib);

            if (choices.Abilities.Count != plan.AbilityIncreases)
                problems.Add(L + (plan.AbilityIncreases == 0 ? "no ability scores rise here." : "choose two ability scores to raise by 1."));
            if (choices.Abilities.Distinct().Count() != choices.Abilities.Count) problems.Add(L + "the two ability scores must be different.");

            CheckPath(choices, plan, sheet, lib, problems, L);
            CheckDestiny(choices, plan, sheet, lib, problems, L);
            CheckFeats(choices, plan, sheet, lib, problems, L);
            CheckPowers(choices, plan, old, lib, problems, L);
            CheckReplacement(choices, plan, before, old, lib, problems, L);
            CheckSwaps(choices, plan, before, old, sheet, lib, problems, L);
            if (choices.Retrain != null) CheckRetraining(before, choices, sheet, lib, problems, L);

            foreach (var id in sheet.Powers.Except(old.Powers))
                CheckPowerChoice(at, id, lib, problems);
        }

        /// <summary>Power-swap trades made again, and paragon multiclassing's at-will trade.</summary>
        private static void CheckSwaps(LevelChoices choices, LevelUpPlan plan, CharacterBuild before, CharacterSheet old, CharacterSheet sheet,
            ContentLibrary lib, List<string> problems, string L)
        {
            foreach (var kv in choices.Swaps ?? new Dictionary<string, string>())
            {
                var feat = lib.TryFeat(kv.Key);
                if (feat?.Swap == null || !old.HasFeat(kv.Key)) problems.Add(L + "only a power-swap feat the hero has can be traded again.");
                else if (MulticlassRules.SwapProblem(feat.Swap.Value, kv.Value, before.Class, sheet.SecondClass, sheet.PowersBeforeSwaps, lib) is string why)
                    problems.Add(L + $"{feat.Name}: {why}.");
            }
            var trade = choices.AtWillSwap;
            if (trade == null) return;
            var was = lib.TryPower(trade.Old);
            var now = lib.TryPower(trade.New);
            if (plan.AtWillSwapClass == null) problems.Add(L + "no at-will power can be traded here.");
            else if (was == null || !CharacterHistory.Of(before).Powers.Contains(trade.Old) || was.Owner != before.Class || was.Usage != PowerUsage.AtWill
                     || trade.Old == before.DilettantePower || now == null || now.Owner != plan.AtWillSwapClass || now.Kind != PowerKind.Attack
                     || now.Usage != PowerUsage.AtWill || now.Level != 1 || old.Powers.Contains(trade.New))
                problems.Add(L + "trade one of the hero's at-will powers for an at-will attack power of the second class.");
        }

        private static void CheckDestiny(LevelChoices choices, LevelUpPlan plan, CharacterSheet sheet, ContentLibrary lib, List<string> problems, string L)
        {
            if (!plan.EpicDestiny)
            {
                if (choices.EpicDestiny != null) problems.Add(L + "no epic destiny is chosen here.");
            }
            else
            {
                var taken = lib.TryEpicDestiny(choices.EpicDestiny);
                if (taken == null)
                {
                    problems.Add(L + (choices.EpicDestiny == null ? "choose an epic destiny." : $"unknown epic destiny '{choices.EpicDestiny}'."));
                    return;
                }
                var why = ParagonRules.Unmet(taken, sheet, lib);
                if (why != null) problems.Add(L + $"{taken.Name}: {why}.");
            }
            var destiny = sheet.EpicDestiny;
            if (destiny == null) return;
            foreach (var choice in ParagonRules.DueChoices(destiny, plan.Level))
            {
                string v = null;
                choices.PathChoices?.TryGetValue(choice.Id, out v);
                if (v == null || !ParagonRules.Options(choice, lib, sheet).Contains(v))
                    problems.Add(L + $"choose the {choice.Name}.");
                else if (choice.Distinct != null && destiny.Choices.Any(o => o != choice && o.Distinct == choice.Distinct
                             && choices.PathChoices.TryGetValue(o.Id, out var other) && other == v))
                    problems.Add(L + $"{choice.Name} must differ from the other pick.");
            }
        }

        private static void CheckPath(LevelChoices choices, LevelUpPlan plan, CharacterSheet sheet, ContentLibrary lib, List<string> problems, string L)
        {
            if (!plan.ParagonPath)
            {
                if (choices.ParagonPath != null) problems.Add(L + "no paragon path is chosen here.");
                return;
            }
            if (choices.ParagonPath == MulticlassRules.ParagonMulticlass)
            {
                if (!MulticlassRules.CanParagonMulticlass(sheet)) problems.Add(L + "paragon multiclassing needs Novice, Acolyte and Adept Power.");
                return;
            }
            var path = lib.TryParagonPath(choices.ParagonPath);
            if (path == null)
            {
                problems.Add(L + (choices.ParagonPath == null ? "choose a paragon path." : $"unknown paragon path '{choices.ParagonPath}'."));
                return;
            }
            var why = ParagonRules.Unmet(path, sheet, lib);
            if (why != null) problems.Add(L + $"{path.Name}: {why}.");
            foreach (var choice in path.Choices)
                if (choices.PathChoices == null || !choices.PathChoices.TryGetValue(choice.Id, out var v)
                    || !ParagonRules.Options(choice, lib).Contains(v))
                    problems.Add(L + $"choose the {choice.Name}.");
        }

        private static void CheckFeats(LevelChoices choices, LevelUpPlan plan, CharacterSheet sheet, ContentLibrary lib, List<string> problems, string L)
        {
            if (choices.Feats.Count != plan.Feats)
                problems.Add(L + (plan.Feats == 0 ? "no feat is gained here." : $"choose {plan.Feats} feat{(plan.Feats > 1 ? "s" : "")}."));
            foreach (var pick in choices.Feats)
            {
                var feat = lib.TryFeat(pick.Id);
                if (feat == null) problems.Add(L + $"unknown feat '{pick.Id}'.");
                else CheckFeat(feat, pick, sheet, lib, problems, L);
            }
        }

        private static void CheckFeat(FeatDefinition feat, FeatPick pick, CharacterSheet sheet, ContentLibrary lib, List<string> problems, string L)
        {
            if (!FeatRules.Supported(feat))
            {
                problems.Add(L + $"{feat.Name} isn't available yet ({feat.Unsupported}).");
                return;
            }
            if (sheet.Feats.Count(f => f.Id == pick.Id && f.Choice == pick.Choice) > 1 || (!feat.Repeatable && sheet.Feats.Count(f => f.Id == pick.Id) > 1))
                problems.Add(L + $"{feat.Name} can't be taken twice{(feat.Repeatable ? " for the same choice" : "")}.");
            var why = FeatRules.Unmet(feat, pick, sheet, lib);
            if (why != null) problems.Add(L + $"{feat.Name}: {why}.");
        }

        private static void CheckPowers(LevelChoices choices, LevelUpPlan plan, CharacterSheet old, ContentLibrary lib, List<string> problems, string L)
        {
            if (choices.Powers.Distinct().Count() != choices.Powers.Count) problems.Add(L + "a power is listed twice.");
            var unplaced = new List<PowerDefinition>();
            foreach (var id in choices.Powers.Distinct())
            {
                var p = lib.TryPower(id);
                if (p == null) problems.Add(L + $"unknown power '{id}'.");
                else if (old.Powers.Contains(id)) problems.Add(L + $"the hero already has {p.Name}.");
                else unplaced.Add(p);
            }
            // Exact-level slots first, so a lower-level slot doesn't take a spell meant for them.
            foreach (var slot in plan.Powers.OrderByDescending(s => s.ExactLevel).ThenBy(s => s.Level))
            {
                var taken = unplaced.Where(p => slot.Fits(p, old.Build.Class)).Take(slot.Count).ToList();
                foreach (var p in taken) unplaced.Remove(p);
                if (taken.Count < slot.Count) problems.Add(L + $"choose {slot.Describe()} ({taken.Count} chosen).");
            }
            foreach (var p in unplaced) problems.Add(L + $"{p.Name} can't be taken here.");
        }

        private static void CheckReplacement(LevelChoices choices, LevelUpPlan plan, CharacterBuild before, CharacterSheet old, ContentLibrary lib,
            List<string> problems, string L)
        {
            int want = plan.Replace != null ? 1 : 0;
            if (choices.Replaced.Count != want)
            {
                problems.Add(L + (want == 0 ? "no power is replaced here." : $"replace one {(plan.Replace == PowerUsage.Daily ? "daily" : "encounter")} attack power."));
                return;
            }
            var chosen = CharacterHistory.Of(before).Powers;
            foreach (var swap in choices.Replaced)
            {
                var was = lib.TryPower(swap.Old);
                var now = lib.TryPower(swap.New);
                if (was == null || now == null || !chosen.Contains(swap.Old) || was.Usage != plan.Replace || was.Level >= plan.Level
                    || (now.Owner != before.Class && plan.AnyClass?.Contains(now.Owner) != true) || now.Kind != PowerKind.Attack || now.Usage != plan.Replace || now.Level != plan.Level
                    || old.Powers.Contains(swap.New))
                    problems.Add(L + "replace a lower-level attack power with a new one of this level.");
            }
        }

        /// <summary>One swap, within the limits of RC p. 87. <paramref name="sheet"/> is the hero with this level applied.</summary>
        private static void CheckRetraining(CharacterBuild before, LevelChoices choices, CharacterSheet sheet, ContentLibrary lib,
            List<string> problems, string L)
        {
            var r = choices.Retrain;
            var history = CharacterHistory.Of(before);
            switch (r.Kind)
            {
                case RetrainKind.Feat:
                {
                    // Only the player's own picks: feats from a class or race feature can't be replaced.
                    var was = lib.TryFeat(r.Old);
                    var now = lib.TryFeat(r.New);
                    if (was == null || history.Feats.All(f => f.Id != r.Old)) problems.Add(L + "retrain one of the hero's own feats.");
                    else if (now == null) problems.Add(L + "choose the new feat.");
                    else
                    {
                        if (r.Old == LevelUpPlan.ExpandedSpellbook) problems.Add(L + "Expanded Spellbook can't be retrained: its spells are in the book.");
                        if (sheet.Feats.Any(f => lib.TryFeat(f.Id)?.Prerequisites.Feats.Contains(r.Old) == true))
                            problems.Add(L + $"{was.Name} is a prerequisite of another feat.");
                        CheckFeat(now, new FeatPick { Id = r.New, Choice = r.NewChoice }, sheet, lib, problems, L);
                    }
                    break;
                }
                case RetrainKind.Power:
                {
                    var was = lib.TryPower(r.Old);
                    var now = lib.TryPower(r.New);
                    if (was == null || !history.Powers.Contains(r.Old) || was.Owner != before.Class || r.Old == before.DilettantePower || was.Level < 1)
                        problems.Add(L + "retrain one of the hero's class powers.");
                    else if (now == null || now.Owner != was.Owner || now.Kind != was.Kind || (was.Kind == PowerKind.Attack && now.Usage != was.Usage)
                             || (was.Kind == PowerKind.Utility && now.Usage != was.Usage) || now.Level < 1 || now.Level > was.Level
                             || CharacterSheet.Compute(before, lib).Powers.Contains(r.New) || choices.Powers.Contains(r.New))
                        problems.Add(L + $"{was.Name} can be swapped for a power of the same class and usage, of level {was.Level} or lower.");
                    break;
                }
                default:
                {
                    var cls = sheet.Class;
                    if (!history.Skills.Contains(r.Old) || cls.FixedSkills.Contains(r.Old)) problems.Add(L + "retrain one of the hero's chosen skills.");
                    else if (r.New == null || !CharacterSheet.Compute(before, lib).ClassSkillList.Contains(r.New) || CharacterSheet.Compute(before, lib).TrainedSkills.Contains(r.New))
                        problems.Add(L + "the new skill must be an untrained class skill.");
                    else
                    {
                        // "Where class requires one of two skills, you can swap only between those two."
                        foreach (var group in cls.SkillChoiceGroups)
                            if (group.Contains(r.Old) && !group.Contains(r.New) && !history.Skills.Any(k => k != r.Old && group.Contains(k)))
                                problems.Add(L + $"train {string.Join(" or ", group)}.");
                    }
                    break;
                }
            }
            // A swap mustn't leave another feat without its prerequisites.
            foreach (var pick in sheet.Feats)
            {
                var feat = lib.TryFeat(pick.Id);
                if (feat == null || (r.Kind == RetrainKind.Feat && pick.Id == r.New)) continue;
                var why = FeatRules.Unmet(feat, pick, sheet, lib, checkSwap: false);
                if (why != null) problems.Add(L + $"{feat.Name} would no longer qualify: {why}.");
            }
        }

        public static void CheckPowerChoice(CharacterBuild b, string id, ContentLibrary lib, List<string> problems)
        {
            var p = lib.TryPower(id);
            if (p == null || !p.ChooseAtCreation) return;
            b.PowerChoices.TryGetValue(id, out var c);
            if (p.Attack != null && p.Attack.AbilityOptions.Count > 0 && (c?.Ability == null || !p.Attack.AbilityOptions.Contains(c.Ability.Value)))
                problems.Add($"{p.Name}: choose {string.Join(", ", p.Attack.AbilityOptions)} for its attacks.");
            if (p.DamageTypeOptions.Count > 0 && (c?.DamageType == null || !p.DamageTypeOptions.Contains(c.DamageType.Value)))
                problems.Add($"{p.Name}: choose its damage type ({string.Join(", ", p.DamageTypeOptions)}).");
        }

        // ---------------------------------------------------------------- What the screen offers

        /// <summary>The hero's own feats, powers or skills that could be given up by retraining (ids).</summary>
        public static List<string> RetrainOldOptions(CharacterBuild before, RetrainKind kind, ContentLibrary lib)
        {
            var history = CharacterHistory.Of(before);
            switch (kind)
            {
                case RetrainKind.Feat:
                    return history.Feats.Select(f => f.Id).Where(id => id != LevelUpPlan.ExpandedSpellbook).Distinct().ToList();
                case RetrainKind.Power:
                    return history.Powers.Where(id => id != before.DilettantePower && lib.TryPower(id) is PowerDefinition p
                                                      && p.Owner == before.Class && p.Level >= 1).ToList();
                default:
                    var fixedSkills = lib.TryClass(before.Class)?.FixedSkills;
                    return history.Skills.Where(k => fixedSkills == null || !fixedSkills.Contains(k)).ToList();
            }
        }

        /// <summary>The legal swaps for <paramref name="old"/>: those that add no problem to the level's other choices. A power
        /// the engine can't run yet is offered only if nothing else is (Brief 12 §6 L6).</summary>
        public static List<Retraining> RetrainNewOptions(CharacterBuild before, LevelChoices choices, RetrainKind kind, string old, ContentLibrary lib)
        {
            var trial = choices.Copy();
            trial.Retrain = null;
            var baseline = new HashSet<string>();
            var found = new List<string>();
            Check(before, trial, lib, found);
            baseline.UnionWith(found);

            IEnumerable<Retraining> candidates;
            var sheet = CharacterSheet.Compute(before.With(trial), lib);
            switch (kind)
            {
                case RetrainKind.Feat:
                    candidates = lib.Feats.Where(f => FeatRules.Supported(f) && f.Id != old).OrderBy(f => f.Name, StringComparer.Ordinal)
                        .SelectMany(f => Choices(f, sheet, lib).Select(c => new Retraining { Kind = kind, Old = old, New = f.Id, NewChoice = c }));
                    break;
                case RetrainKind.Power:
                    var was = lib.TryPower(old);
                    if (was == null) return new List<Retraining>();
                    candidates = lib.Powers.Where(p => p.Owner == was.Owner && p.Kind == was.Kind && p.Usage == was.Usage && p.Level >= 1
                                                       && p.Level <= was.Level && p.Id != old && !sheet.Powers.Contains(p.Id))
                        .OrderByDescending(p => p.Level).ThenBy(p => p.Name, StringComparer.Ordinal)
                        .Select(p => new Retraining { Kind = kind, Old = old, New = p.Id });
                    break;
                default:
                    candidates = CharacterSheet.Compute(before, lib).ClassSkillList
                        .Select(k => new Retraining { Kind = kind, Old = old, New = k });
                    break;
            }

            var legal = new List<Retraining>();
            foreach (var r in candidates)
            {
                trial.Retrain = r;
                var problems = new List<string>();
                Check(before, trial, lib, problems);
                // A new Expanded Spellbook asks for more spells; those are picked afterwards.
                if (problems.All(baseline.Contains) || (kind == RetrainKind.Feat && r.New == LevelUpPlan.ExpandedSpellbook)) legal.Add(r);
            }
            if (kind == RetrainKind.Power && legal.Any(r => lib.TryPower(r.New).Unsupported == null))
                legal.RemoveAll(r => lib.TryPower(r.New).Unsupported != null);
            return legal;
        }

        /// <summary>
        /// A wizard's prepared spells after a click on <paramref name="id"/>: it is added or removed, and when the daily
        /// or utility spells prepared would exceed the number used a day, the earliest of that kind makes way (PHB p. 158).
        /// </summary>
        public static List<string> TogglePrepared(IReadOnlyList<string> prepared, string id, int level, ContentLibrary lib)
        {
            var list = prepared.ToList();
            if (list.Remove(id)) return list;
            var spell = lib.TryPower(id);
            if (spell == null) return list;
            int limit = spell.Kind == PowerKind.Utility ? lib.Advancement.UtilitySlots(level) : lib.Advancement.DailySlots(level);
            list.Add(id);
            while (list.Count(x => lib.TryPower(x)?.Kind == spell.Kind) > limit)
                list.RemoveAt(list.FindIndex(x => lib.TryPower(x)?.Kind == spell.Kind));
            return list;
        }

        /// <summary>The daily and utility spells a wizard of this build can prepare from.</summary>
        public static List<PowerDefinition> Preparable(CharacterSheet sheet, ContentLibrary lib) =>
            !sheet.Features.Contains(ClassFeature.Spellbook) ? new List<PowerDefinition>()
                : sheet.Powers.Select(lib.TryPower).Where(p => p != null && p.Owner == sheet.Build.Class && p.Level >= 1
                        && (p.Kind == PowerKind.Utility || (p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Daily)))
                    .OrderBy(p => p.Kind).ThenBy(p => p.Level).ThenBy(p => p.Name, StringComparer.Ordinal).ToList();

        // ---------------------------------------------------------------- Auto-pick (Brief 12 §6 L14)

        /// <summary>
        /// A legal default for every choice of the hero's next level, without retraining: the class's key abilities, a feat
        /// its builds suggest, else a common one, and the highest-level power the engine can run.
        /// </summary>
        public static LevelChoices AutoPick(CharacterBuild before, ContentLibrary lib)
        {
            int level = before.Level + 1;
            var choices = new LevelChoices { Level = level };
            var cls = lib.TryClass(before.Class);
            var plan = LevelUpPlan.For(before, level, lib);

            if (plan.AbilityIncreases > 0)
                choices.Abilities.AddRange(cls.KeyAbilities
                    .Concat(Enum.GetValues(typeof(Ability)).Cast<Ability>()).Distinct().Take(plan.AbilityIncreases));

            if (plan.ParagonPath) PickPath(before, choices, lib);
            if (plan.EpicDestiny) PickDestiny(before, choices, lib);
            else AnswerDestinyChoices(before, choices, lib);

            for (int i = 0; i < plan.Feats; i++)
            {
                var pick = SuggestedFeat(before.With(choices), cls, lib);
                if (pick != null) choices.Feats.Add(pick);
            }

            plan = LevelUpPlan.For(before, level, lib, choices); // Expanded Spellbook adds spells
            foreach (var slot in plan.Powers.OrderByDescending(s => s.ExactLevel))
                choices.Powers.AddRange(PowerOptions(before, slot, lib)
                    .Where(o => !choices.Powers.Contains(o.Power.Id))
                    .OrderByDescending(o => o.Selectable).ThenByDescending(o => o.Power.Unsupported == null)
                    .Take(slot.Count).Select(o => o.Power.Id).ToList());

            if (plan.Replace != null)
            {
                var held = CharacterHistory.Of(before).Powers.Select(lib.TryPower)
                    .Where(p => p != null && p.Owner == before.Class && p.Kind == PowerKind.Attack && p.Usage == plan.Replace)
                    .OrderBy(p => p.Level).FirstOrDefault();
                var next = PowerOptions(before, new PowerSlot { Kind = PowerKind.Attack, Usage = plan.Replace, Level = level, ExactLevel = true, Count = 1 }, lib)
                    .FirstOrDefault(o => o.Selectable);
                if (held != null && next != null) choices.Replaced.Add(new PowerSwap { Old = held.Id, New = next.Power.Id });
            }
            return choices;
        }

        /// <summary>The first path by name the hero qualifies for, with default answers to its choices.</summary>
        public static void PickDestiny(CharacterBuild before, LevelChoices choices, ContentLibrary lib, string id = null)
        {
            var sheet = CharacterSheet.Compute(before.With(choices), lib);
            var destiny = id != null ? lib.TryEpicDestiny(id)
                : lib.EpicDestinies.Where(p => ParagonRules.Unmet(p, sheet, lib) == null).OrderBy(p => p.Name, StringComparer.Ordinal).FirstOrDefault();
            if (destiny == null) return;
            choices.EpicDestiny = destiny.Id;
            AnswerDestinyChoices(before, choices, lib);
        }

        /// <summary>Default answers to the destiny choices due at this level.</summary>
        public static void AnswerDestinyChoices(CharacterBuild before, LevelChoices choices, ContentLibrary lib)
        {
            var sheet = CharacterSheet.Compute(before.With(choices), lib);
            var destiny = sheet.EpicDestiny;
            if (destiny == null) return;
            foreach (var choice in ParagonRules.DueChoices(destiny, choices.Level))
            {
                choices.PathChoices = choices.PathChoices ?? new Dictionary<string, string>();
                var taken = destiny.Choices.Where(o => o != choice && choice.Distinct != null && o.Distinct == choice.Distinct)
                    .Select(o => choices.PathChoices.TryGetValue(o.Id, out var v) ? v : null).ToList();
                var option = ParagonRules.Options(choice, lib, sheet).FirstOrDefault(o => !taken.Contains(o));
                if (option != null) choices.PathChoices[choice.Id] = option;
            }
        }

        public static void PickPath(CharacterBuild before, LevelChoices choices, ContentLibrary lib, string id = null)
        {
            var sheet = CharacterSheet.Compute(before.With(choices), lib);
            if (id == MulticlassRules.ParagonMulticlass)
            {
                choices.ParagonPath = id;
                choices.PathChoices = null;
                return;
            }
            var path = id != null ? lib.TryParagonPath(id)
                : lib.ParagonPaths.Where(p => ParagonRules.Unmet(p, sheet, lib) == null)
                    .OrderByDescending(p => p.Class == before.Class).ThenBy(p => p.Name, StringComparer.Ordinal).FirstOrDefault();
            if (path == null) return;
            choices.ParagonPath = path.Id;
            choices.PathChoices = path.Choices.Count == 0 ? null
                : path.Choices.ToDictionary(c => c.Id, c => ParagonRules.Default(c, sheet, lib));
        }

        private static readonly string[] CommonFeats = { "toughness", "improved-initiative", "durable" };

        private static FeatPick SuggestedFeat(CharacterBuild at, ClassDefinition cls, ContentLibrary lib)
        {
            var sheet = CharacterSheet.Compute(at, lib);
            var suggested = lib.Advancement.SuggestedFeats.Where(s => s.Class == cls.Id).SelectMany(s => s.Feats);
            var ordered = suggested.Concat(CommonFeats)
                .Concat(lib.Feats.Where(f => f.Choice == FeatChoiceKind.None && f.Effects.Any(e => e.Kind != FeatEffectKind.NoCombatEffect && e.Kind != FeatEffectKind.RitualCaster))
                    .Select(f => f.Id).OrderBy(id => id, StringComparer.Ordinal))
                .Concat(lib.Feats.Select(f => f.Id).OrderBy(id => id, StringComparer.Ordinal));
            foreach (var id in ordered)
            {
                var feat = lib.TryFeat(id);
                if (feat == null || !FeatRules.Supported(feat) || feat.Multiclass != null || feat.Swap != null) continue;
                // A weapon feat goes to the weapon the hero holds.
                var picks = PicksFor(feat, sheet, lib).ToList();
                if (picks.Count == 0) continue;
                return picks.FirstOrDefault(p => p.Choice != null && sheet.MainWeapon != null
                                                 && (p.Choice == sheet.MainWeapon.Id
                                                     || sheet.MainWeapon.Groups.Any(g => string.Equals(g, p.Choice, StringComparison.OrdinalIgnoreCase))))
                       ?? picks[0];
            }
            return null;
        }

        /// <summary>The build raised to <paramref name="level"/> by auto-picks (a new or lagging hero joining the party,
        /// DMG p. 143 "Starting at Higher Level"; Brief 12 §6 L12).</summary>
        public static CharacterBuild AutoLevel(CharacterBuild build, int level, ContentLibrary lib)
        {
            var b = build;
            while (b.Level < level) b = b.With(AutoPick(b, lib));
            return b;
        }
    }
}
