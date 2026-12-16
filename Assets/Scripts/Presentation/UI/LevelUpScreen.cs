using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using UnityEngine;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.UI
{
    /// <summary>
    /// The level-up screen (Brief 12 §4.4): a tab per hero with only the steps the new level has, a "Suggest for me"
    /// button, and a review of what changes. All rules come from <see cref="LevelRules"/>; this only offers them.
    /// Ref: 01_core_mechanics_and_skills.md §2 "Gaining Levels (RC pp. 85–87)", "Retraining (RC p. 87)".
    /// </summary>
    public sealed class LevelUpScreen
    {
        private sealed class Draft
        {
            public CharacterBuild Before;
            public LevelChoices Choices;
            /// <summary>The powers picked for each of the plan's slots.</summary>
            public List<List<string>> Slots = new List<List<string>>();
            public List<string> Problems = new List<string>();
            /// <summary>A feat that still needs its weapon or skill.</summary>
            public string PendingFeat;
            public string ReplaceOld;
            public RetrainKind? Kind;
            public string Old;
            public List<Retraining> Offers;
        }

        private ContentLibrary _lib;
        private readonly List<Draft> _drafts = new List<Draft>();
        private int _current;
        private Action<IReadOnlyList<LevelChoices>> _done;
        private Action _later;
        private string _laterLabel;
        private VisualElement _root;
        private VisualElement _tabs;
        private ScrollView _steps;
        private ScrollView _side;
        private Label _about;
        private VisualElement _review;

        public bool Visible => _root != null && _root.parent != null;

        /// <summary>Shows the screen for heroes who each gain one level. <paramref name="done"/> gets their choices in order.</summary>
        public void Show(VisualElement parent, ContentLibrary lib, IReadOnlyList<CharacterBuild> heroes,
            Action<IReadOnlyList<LevelChoices>> done, Action later, string laterLabel = "Later")
        {
            Hide();
            _lib = lib;
            _done = done;
            _later = later;
            _laterLabel = laterLabel;
            _current = 0;
            _drafts.Clear();
            foreach (var h in heroes)
            {
                var d = new Draft { Before = h, Choices = new LevelChoices { Level = h.Level + 1 } };
                Changed(d);
                _drafts.Add(d);
            }
            _root = Ui.FullScreen();
            _tabs = Ui.Column(240, scroll: true);
            _steps = (ScrollView)Ui.Column(0, scroll: true);
            _side = (ScrollView)Ui.Column(420, scroll: true);
            _root.Add(_tabs);
            _root.Add(_steps);
            _root.Add(_side);
            _side.Add(Ui.Heading("About", 16));
            _about = Ui.Line("Point at an option to read about it here.", Ui.Muted, 12);
            _side.Add(_about);
            _review = new VisualElement();
            _side.Add(_review);
            Ui.Describe = text => { _about.text = text; _about.style.color = Ui.Text; };
            parent.Add(_root);
            Refresh();
        }

        public void Hide() => _root?.RemoveFromHierarchy();

        private LevelUpPlan Plan(Draft d) => LevelUpPlan.For(d.Before, d.Choices.Level, _lib, d.Choices);

        /// <summary>Brings a draft up to date after a choice: the slots its plan has, its powers and its problems.</summary>
        private void Changed(Draft d, bool keepOffers = false)
        {
            var plan = Plan(d);
            while (d.Slots.Count < plan.Powers.Count) d.Slots.Add(new List<string>());
            if (d.Slots.Count > plan.Powers.Count) d.Slots.RemoveRange(plan.Powers.Count, d.Slots.Count - plan.Powers.Count);
            for (int i = 0; i < d.Slots.Count; i++)
                while (d.Slots[i].Count > plan.Powers[i].Count) d.Slots[i].RemoveAt(0);
            d.Choices.Powers = d.Slots.SelectMany(s => s).ToList();
            if (!keepOffers) d.Offers = null;
            d.Problems.Clear();
            LevelRules.Check(d.Before, d.Choices, _lib, d.Problems);
        }

        private void Suggest(Draft d)
        {
            d.Choices = LevelRules.AutoPick(d.Before, _lib);
            d.PendingFeat = null;
            d.Kind = null;
            d.Old = null;
            d.ReplaceOld = d.Choices.Replaced.FirstOrDefault()?.Old;
            var plan = Plan(d);
            var left = d.Choices.Powers.Select(_lib.TryPower).Where(p => p != null).ToList();
            d.Slots = plan.Powers.Select(_ => new List<string>()).ToList();
            foreach (int i in Enumerable.Range(0, plan.Powers.Count)
                         .OrderByDescending(i => plan.Powers[i].ExactLevel).ThenBy(i => plan.Powers[i].Level))
            {
                var take = left.Where(p => plan.Powers[i].Fits(p, d.Before.Class)).Take(plan.Powers[i].Count).ToList();
                foreach (var p in take) left.Remove(p);
                d.Slots[i] = take.Select(p => p.Id).ToList();
            }
            Changed(d);
        }

        // ---------------------------------------------------------------- Drawing

        private void Refresh()
        {
            _tabs.Clear();
            _tabs.Add(Ui.Heading($"Level {_drafts[0].Choices.Level}", 20));
            _tabs.Add(Ui.Line("Choose for each hero. A tick means that hero is ready.", Ui.Muted, 11));
            for (int i = 0; i < _drafts.Count; i++)
            {
                int k = i;
                var d = _drafts[i];
                _tabs.Add(Ui.Choice((d.Problems.Count == 0 ? "✓ " : "") + d.Before.Name, i == _current, true,
                    () => { _current = k; _steps.scrollOffset = Vector2.zero; Refresh(); }));
            }
            var suggest = Ui.Choice("Suggest for me", false, true, () => { Suggest(_drafts[_current]); Refresh(); });
            suggest.style.marginTop = 12;
            _tabs.Add(suggest);
            if (_drafts.Count > 1)
                _tabs.Add(Ui.Choice("Suggest for all", false, true, () => { foreach (var d in _drafts) Suggest(d); Refresh(); }));
            var go = Ui.Choice("Done", false, _drafts.All(d => d.Problems.Count == 0), () =>
            {
                var choices = _drafts.Select(d => d.Choices).ToList();
                Hide();
                _done?.Invoke(choices);
            });
            go.style.marginTop = 12;
            go.style.height = 40;
            _tabs.Add(go);
            _tabs.Add(Ui.Choice(_laterLabel, false, true, () => { Hide(); _later?.Invoke(); }));
            Steps(_drafts[_current]);
            Review(_drafts[_current]);
        }

        private void Review(Draft d)
        {
            _review.Clear();
            if (d.Problems.Count > 0)
            {
                _review.Add(Ui.Heading("Still to do", 14));
                foreach (var p in d.Problems) _review.Add(Ui.Line("• " + p, Ui.Bad, 12));
            }
            _review.Add(Ui.Heading("What changes", 14));
            foreach (var line in LevelUpSummary.Changes(d.Before, d.Before.With(d.Choices), _lib))
                _review.Add(Ui.Line(line, Ui.Text, 12));
        }

        private void Set(Draft d, Action change, bool keepOffers = false)
        {
            change();
            Changed(d, keepOffers);
            Refresh();
        }

        private void Steps(Draft d)
        {
            _steps.Clear();
            var cls = _lib.TryClass(d.Before.Class);
            var plan = Plan(d);
            _steps.Add(Ui.Heading($"{d.Before.Name}: {_lib.TryRace(d.Before.Race)?.Name} {cls?.Name}, level {d.Before.Level} → {d.Choices.Level}", 18));
            if (plan.AbilityIncreases > 0) AbilityStep(d, plan);
            if (plan.AllAbilities) _steps.Add(Ui.Line("Every ability score rises by 1.", Ui.Good));
            if (plan.ParagonPath) PathStep(d);
            if (plan.EpicDestiny) DestinyStep(d);
            DestinyChoiceSteps(d);
            if (plan.Feats > 0) FeatStep(d);
            for (int i = 0; i < plan.Powers.Count; i++) PowerStep(d, plan.Powers[i], i);
            if (plan.Replace != null) ReplaceStep(d, plan);
            SwapStep(d, plan);
            RetrainStep(d);
        }

        /// <summary>Multiclassing trades made on gaining a level: the paragon multiclass at-will trade and new choices for the
        /// power-swap feats (PHB p. 209). Both are optional.</summary>
        private void SwapStep(Draft d, LevelUpPlan plan)
        {
            var history = CharacterHistory.Of(d.Before);
            var sheet = CharacterSheet.Compute(d.Before, _lib);
            if (plan.AtWillSwapClass != null)
            {
                _steps.Add(Ui.Heading("Trade an at-will power for one of your second class (optional)", 14));
                var row = Ui.Wrap();
                var mine = history.Powers.Select(_lib.TryPower).Where(p => p != null && p.Owner == d.Before.Class
                    && p.Usage == PowerUsage.AtWill && p.Id != d.Before.DilettantePower).ToList();
                var theirs = _lib.Powers.Where(p => p.Owner == plan.AtWillSwapClass && p.Kind == PowerKind.Attack && p.Usage == PowerUsage.AtWill
                    && p.Level == 1 && p.Unsupported == null && !sheet.Powers.Contains(p.Id)).OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
                foreach (var was in mine)
                    foreach (var now in theirs)
                    {
                        var a = was;
                        var b = now;
                        bool on = d.Choices.AtWillSwap?.Old == a.Id && d.Choices.AtWillSwap.New == b.Id;
                        row.Add(Ui.Choice($"{a.Name} → {b.Name}", on, true,
                            () => Set(d, () => d.Choices.AtWillSwap = on ? null : new PowerSwap { Old = a.Id, New = b.Id }), PowerText.Full(b)));
                    }
                _steps.Add(row);
            }
            foreach (var feat in history.Feats.Select(f => _lib.TryFeat(f.Id)).Where(f => f?.Swap != null).ToList())
            {
                var f = feat;
                _steps.Add(Ui.Heading($"{f.Name}: trade different powers (optional)", 14));
                var row = Ui.Wrap();
                foreach (var choice in LevelRules.Choices(f, sheet, _lib))
                {
                    var c = choice;
                    bool on = d.Choices.Swaps != null && d.Choices.Swaps.TryGetValue(f.Id, out var v) && v == c;
                    row.Add(Ui.Choice(MulticlassRules.Label(f, c, _lib), on, true, () => Set(d, () =>
                    {
                        d.Choices.Swaps = d.Choices.Swaps ?? new System.Collections.Generic.Dictionary<string, string>();
                        if (on) d.Choices.Swaps.Remove(f.Id);
                        else d.Choices.Swaps[f.Id] = c;
                    }), f.Benefit));
                }
                _steps.Add(row);
            }
        }

        private void AbilityStep(Draft d, LevelUpPlan plan)
        {
            _steps.Add(Ui.Heading($"Raise {plan.AbilityIncreases} ability scores by 1", 14));
            var sheet = CharacterSheet.Compute(d.Before, _lib);
            var row = Ui.Wrap();
            foreach (Ability a in Enum.GetValues(typeof(Ability)))
            {
                var ability = a;
                bool picked = d.Choices.Abilities.Contains(a);
                row.Add(Ui.Choice($"{a} {sheet.Scores[a]}" + (picked ? $" → {sheet.Scores[a] + 1}" : ""), picked, true, () => Set(d, () =>
                {
                    if (d.Choices.Abilities.Remove(ability)) return;
                    d.Choices.Abilities.Add(ability);
                    while (d.Choices.Abilities.Count > plan.AbilityIncreases) d.Choices.Abilities.RemoveAt(0);
                })));
            }
            _steps.Add(row);
        }

        private void PathStep(Draft d)
        {
            _steps.Add(Ui.Heading("Choose a paragon path", 14));
            var bare = d.Choices.Copy();
            bare.ParagonPath = null;
            var sheet = CharacterSheet.Compute(d.Before.With(bare), _lib);
            var row = Ui.Wrap();
            if (MulticlassRules.CanParagonMulticlass(sheet))
                row.Add(Ui.Choice(MulticlassRules.ParagonMulticlassName, d.Choices.ParagonPath == MulticlassRules.ParagonMulticlass, true,
                    () => Set(d, () => LevelRules.PickPath(d.Before, d.Choices, _lib, MulticlassRules.ParagonMulticlass)),
                    "Instead of a paragon path, gain powers of your second class: an encounter power at 11th, a utility power at 12th and a daily power at 20th level."));
            foreach (var path in _lib.ParagonPaths.Where(p => p.Class == d.Before.Class || p.Class == sheet.SecondClass).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                var p = path;
                var why = ParagonRules.Unmet(p, sheet, _lib);
                var text = $"<b>{p.Name}</b>" + (why != null ? $" ({why})" : "")
                    + string.Concat(p.Features.Select(f => $"\n{f.Name} ({f.Level}th): {f.Text}"));
                row.Add(Ui.Choice(p.Name, d.Choices.ParagonPath == p.Id, why == null,
                    () => Set(d, () => LevelRules.PickPath(d.Before, d.Choices, _lib, p.Id)), text));
            }
            _steps.Add(row);

            var chosen = _lib.TryParagonPath(d.Choices.ParagonPath);
            if (chosen == null) return;
            foreach (var choice in chosen.Choices)
            {
                var c = choice;
                _steps.Add(Ui.Line($"{c.Name}:", Ui.Muted, 12));
                var options = Ui.Wrap();
                foreach (var option in ParagonRules.Options(c, _lib))
                {
                    var o = option;
                    bool picked = d.Choices.PathChoices != null && d.Choices.PathChoices.TryGetValue(c.Id, out var v) && v == o;
                    options.Add(Ui.Choice(o, picked, true, () => Set(d, () => d.Choices.PathChoices[c.Id] = o)));
                }
                _steps.Add(options);
            }
        }

        private void DestinyStep(Draft d)
        {
            _steps.Add(Ui.Heading("Choose an epic destiny", 14));
            var bare = d.Choices.Copy();
            bare.EpicDestiny = null;
            var sheet = CharacterSheet.Compute(d.Before.With(bare), _lib);
            var row = Ui.Wrap();
            foreach (var destiny in _lib.EpicDestinies.OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                var p = destiny;
                var why = ParagonRules.Unmet(p, sheet, _lib);
                var text = $"<b>{p.Name}</b>" + (why != null ? $" ({why})" : "")
                    + string.Concat(p.Features.Select(f => $"\n{f.Name} ({f.Level}th): {f.Text}"));
                row.Add(Ui.Choice(p.Name, d.Choices.EpicDestiny == p.Id, why == null,
                    () => Set(d, () => LevelRules.PickDestiny(d.Before, d.Choices, _lib, p.Id)), text));
            }
            _steps.Add(row);
        }

        /// <summary>The destiny choices asked at this level (Divine Spark, Archspell, Seeking Destiny).</summary>
        private void DestinyChoiceSteps(Draft d)
        {
            var sheet = CharacterSheet.Compute(d.Before.With(d.Choices), _lib);
            if (sheet.EpicDestiny == null) return;
            foreach (var choice in ParagonRules.DueChoices(sheet.EpicDestiny, d.Choices.Level))
            {
                var c = choice;
                _steps.Add(Ui.Line($"{c.Name}:", Ui.Muted, 12));
                var options = Ui.Wrap();
                foreach (var option in ParagonRules.Options(c, _lib, sheet))
                {
                    var o = option;
                    bool picked = d.Choices.PathChoices != null && d.Choices.PathChoices.TryGetValue(c.Id, out var v) && v == o;
                    string label = _lib.TryPower(o)?.Name ?? _lib.TryEpicDestiny(o)?.Name ?? o;
                    options.Add(Ui.Choice(label, picked, true, () => Set(d, () =>
                    {
                        d.Choices.PathChoices = d.Choices.PathChoices ?? new System.Collections.Generic.Dictionary<string, string>();
                        d.Choices.PathChoices[c.Id] = o;
                    })));
                }
                _steps.Add(options);
            }
        }

        private void FeatStep(Draft d)
        {
            _steps.Add(Ui.Heading("Choose a feat", 14));
            var bare = d.Choices.Copy();
            bare.Feats.Clear();
            var at = d.Before.With(bare);
            var sheet = CharacterSheet.Compute(at, _lib);
            var row = Ui.Wrap();
            foreach (var feat in LevelRules.FeatOptions(at, _lib))
            {
                var f = feat;
                bool picked = d.Choices.Feats.Any(x => x.Id == f.Id) || d.PendingFeat == f.Id;
                row.Add(Ui.Choice(f.Name, picked, true, () => Set(d, () =>
                {
                    d.Choices.Feats.Clear();
                    d.PendingFeat = null;
                    if (f.Choice == FeatChoiceKind.None) d.Choices.Feats.Add(new FeatPick { Id = f.Id });
                    else d.PendingFeat = f.Id;
                }), FeatText(f)));
            }
            _steps.Add(row);

            var chosen = _lib.TryFeat(d.PendingFeat ?? d.Choices.Feats.FirstOrDefault()?.Id);
            if (chosen != null && chosen.Choice != FeatChoiceKind.None)
            {
                _steps.Add(Ui.Line($"{chosen.Name}: for which?", Ui.Muted, 12));
                var choices = Ui.Wrap();
                foreach (var pick in LevelRules.PicksFor(chosen, sheet, _lib))
                {
                    var p = pick;
                    choices.Add(Ui.Choice(MulticlassRules.Label(chosen, p.Choice, _lib), d.Choices.Feats.Any(x => x.Id == p.Id && x.Choice == p.Choice), true,
                        () => Set(d, () => { d.Choices.Feats.Clear(); d.Choices.Feats.Add(p); d.PendingFeat = p.Id; })));
                }
                _steps.Add(choices);
            }
        }

        private static string FeatText(FeatDefinition f) => $"<b>{f.Name}</b>\n{f.Benefit}";

        private void PowerStep(Draft d, PowerSlot slot, int index)
        {
            _steps.Add(Ui.Heading($"Choose {slot.Describe()}", 14));
            var row = Ui.Wrap();
            foreach (var option in LevelRules.PowerOptions(d.Before, slot, _lib))
            {
                var p = option.Power;
                bool picked = d.Slots[index].Contains(p.Id);
                bool elsewhere = !picked && d.Choices.Powers.Contains(p.Id);
                row.Add(Ui.Choice(PowerName(p), picked, option.Selectable && !elsewhere, () => Set(d, () =>
                {
                    if (d.Slots[index].Remove(p.Id)) return;
                    d.Slots[index].Add(p.Id); // the oldest pick drops out when the slot is full
                }), PowerText.Full(p)));
            }
            _steps.Add(row);
        }

        private static string PowerName(PowerDefinition p) => $"{p.Name} ({p.Level}){(p.Unsupported != null ? " *" : "")}";

        private void ReplaceStep(Draft d, LevelUpPlan plan)
        {
            string what = plan.Replace == PowerUsage.Daily ? "daily" : "encounter";
            _steps.Add(Ui.Heading($"Replace one {what} attack power: which goes?", 14));
            var row = Ui.Wrap();
            foreach (var p in CharacterHistory.Of(d.Before).Powers.Select(_lib.TryPower)
                         .Where(p => p != null && p.Owner == d.Before.Class && p.Kind == PowerKind.Attack && p.Usage == plan.Replace && p.Level < plan.Level))
            {
                var old = p;
                row.Add(Ui.Choice(PowerName(old), d.ReplaceOld == old.Id, true,
                    () => Set(d, () => { d.ReplaceOld = old.Id; d.Choices.Replaced.Clear(); }), PowerText.Full(old)));
            }
            _steps.Add(row);
            if (d.ReplaceOld == null) return;
            _steps.Add(Ui.Line("And which takes its place?", Ui.Muted, 12));
            var next = Ui.Wrap();
            var slot = new PowerSlot { Kind = PowerKind.Attack, Usage = plan.Replace, Level = plan.Level, ExactLevel = true, Count = 1 };
            foreach (var option in LevelRules.PowerOptions(d.Before, slot, _lib))
            {
                var p = option.Power;
                next.Add(Ui.Choice(PowerName(p), d.Choices.Replaced.Any(r => r.New == p.Id), option.Selectable, () => Set(d, () =>
                {
                    d.Choices.Replaced.Clear();
                    d.Choices.Replaced.Add(new PowerSwap { Old = d.ReplaceOld, New = p.Id });
                }), PowerText.Full(p)));
            }
            _steps.Add(next);
        }

        private void RetrainStep(Draft d)
        {
            _steps.Add(Ui.Heading("Retrain (optional): swap one earlier choice", 14));
            var kinds = Ui.Wrap();
            void Kind(string label, RetrainKind? kind) => kinds.Add(Ui.Choice(label, d.Kind == kind, true,
                () => Set(d, () => { d.Kind = kind; d.Old = null; d.Choices.Retrain = null; })));
            Kind("Keep everything", null);
            Kind("A feat", RetrainKind.Feat);
            Kind("A power", RetrainKind.Power);
            Kind("A skill", RetrainKind.Skill);
            _steps.Add(kinds);
            if (d.Kind == null) return;

            var olds = Ui.Wrap();
            foreach (var id in LevelRules.RetrainOldOptions(d.Before, d.Kind.Value, _lib))
            {
                var old = id;
                olds.Add(Ui.Choice(NameOf(d.Kind.Value, old), d.Old == old, true,
                    () => Set(d, () => { d.Old = old; d.Choices.Retrain = null; }), TextOf(d.Kind.Value, old)));
            }
            _steps.Add(olds);
            if (d.Old == null) return;

            if (d.Offers == null) d.Offers = LevelRules.RetrainNewOptions(d.Before, d.Choices, d.Kind.Value, d.Old, _lib);
            _steps.Add(Ui.Line(d.Offers.Count == 0 ? "Nothing can take its place." : "Swap it for:", Ui.Muted, 12));
            var news = Ui.Wrap();
            foreach (var offer in d.Offers)
            {
                var r = offer;
                var now = d.Choices.Retrain;
                bool picked = now != null && now.New == r.New && now.NewChoice == r.NewChoice;
                string label = NameOf(r.Kind, r.New) + (r.NewChoice != null ? $" ({r.NewChoice})" : "");
                news.Add(Ui.Choice(label, picked, true, () => Set(d, () => d.Choices.Retrain = picked ? null : r, keepOffers: true), TextOf(r.Kind, r.New)));
            }
            _steps.Add(news);
        }

        private string NameOf(RetrainKind kind, string id)
        {
            switch (kind)
            {
                case RetrainKind.Feat: return _lib.TryFeat(id)?.Name ?? id;
                case RetrainKind.Power: return _lib.TryPower(id) is PowerDefinition p ? PowerName(p) : id;
                default: return _lib.Skills.FirstOrDefault(s => s.Id == id)?.Name ?? id;
            }
        }

        private string TextOf(RetrainKind kind, string id)
        {
            switch (kind)
            {
                case RetrainKind.Feat: return _lib.TryFeat(id) is FeatDefinition f ? FeatText(f) : null;
                case RetrainKind.Power: return _lib.TryPower(id) is PowerDefinition p ? PowerText.Full(p) : null;
                default: return null;
            }
        }
    }
}
