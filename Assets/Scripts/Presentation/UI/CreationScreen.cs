using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Rules;
using DnD4e.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.UI
{
    /// <summary>Shared look for the full-screen menus.</summary>
    internal static class Ui
    {
        public static readonly Color Panel = new Color(0.08f, 0.09f, 0.12f, 0.96f);
        public static readonly Color Text = new Color(0.92f, 0.92f, 0.9f);
        public static readonly Color Muted = new Color(0.62f, 0.64f, 0.68f);
        public static readonly Color Accent = new Color(1f, 0.82f, 0.3f);
        public static readonly Color Bad = new Color(1f, 0.5f, 0.45f);
        public static readonly Color Good = new Color(0.55f, 0.9f, 0.55f);

        public static VisualElement FullScreen()
        {
            var e = new VisualElement();
            e.style.position = Position.Absolute;
            e.style.left = e.style.right = e.style.top = e.style.bottom = 0;
            e.style.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 0.97f);
            e.style.flexDirection = FlexDirection.Row;
            e.style.paddingLeft = e.style.paddingRight = e.style.paddingTop = e.style.paddingBottom = 16;
            return e;
        }

        public static VisualElement Column(float width, bool scroll = false)
        {
            VisualElement c = scroll ? new ScrollView(ScrollViewMode.Vertical) : new VisualElement();
            if (width > 0) c.style.width = width;
            else c.style.flexGrow = 1;
            c.style.backgroundColor = Panel;
            c.style.marginRight = 12;
            c.style.paddingLeft = c.style.paddingRight = 12;
            c.style.paddingTop = c.style.paddingBottom = 10;
            c.style.borderTopLeftRadius = c.style.borderTopRightRadius = 6;
            c.style.borderBottomLeftRadius = c.style.borderBottomRightRadius = 6;
            return c;
        }

        public static Label Heading(string text, int size = 16)
        {
            var l = new Label(text);
            l.style.color = Accent;
            l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.fontSize = size;
            l.style.marginTop = 6;
            l.style.marginBottom = 4;
            l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }

        public static Label Line(string text, Color? color = null, int size = 13)
        {
            var l = new Label(text);
            l.style.color = color ?? Text;
            l.style.fontSize = size;
            l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }

        public static VisualElement Wrap()
        {
            var r = new VisualElement();
            r.style.flexDirection = FlexDirection.Row;
            r.style.flexWrap = UnityEngine.UIElements.Wrap.Wrap;
            r.style.marginBottom = 4;
            return r;
        }

        /// <summary>
        /// Runtime panels don't draw tooltips, so a button's description goes to the screen's description box instead:
        /// the screen that is showing sets this, and a button with a description calls it on hover and on click.
        /// </summary>
        public static Action<string> Describe;

        /// <summary>Shows <paramref name="text"/> in the description box while the pointer is over <paramref name="e"/>.</summary>
        public static T Hover<T>(T e, string text) where T : VisualElement
        {
            if (text != null) e.RegisterCallback<PointerEnterEvent>(_ => Describe?.Invoke(text));
            return e;
        }

        public static Button Choice(string text, bool selected, bool enabled, Action click, string tooltip = null)
        {
            var b = new Button(() =>
            {
                if (tooltip != null) Describe?.Invoke(tooltip);
                if (enabled) click();
            }) { text = text };
            if (tooltip != null) b.RegisterCallback<PointerEnterEvent>(_ => Describe?.Invoke(tooltip));
            b.style.minWidth = 70;
            b.style.minHeight = 28;
            b.style.whiteSpace = WhiteSpace.Normal;
            b.style.marginRight = 4;
            b.style.marginBottom = 4;
            // Unavailable choices stay hoverable so their description (and what they need) still shows.
            if (!enabled) b.style.opacity = 0.4f;
            if (selected)
            {
                b.style.borderTopColor = b.style.borderBottomColor = b.style.borderLeftColor = b.style.borderRightColor = Accent;
                b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 2;
                b.style.unityFontStyleAndWeight = FontStyle.Bold;
            }
            return b;
        }
    }

    /// <summary>
    /// Building a 1st-level hero, step by step (Brief 07 §3.3): race, class, ability scores by point buy, skills, feats,
    /// powers, gear and details, with the character sheet and every rules problem shown live. All rules come from
    /// <see cref="CharacterSheet"/> and <see cref="CharacterRules"/>; this screen only offers choices and shows results.
    /// </summary>
    public sealed class CreationScreen
    {
        private static readonly string[] Steps = { "Race", "Class", "Ability scores", "Skills", "Feats", "Powers", "Gear", "Name and faith" };
        private static readonly string[] StepAbout =
        {
            "Race: your size, speed and vision, +2 to two ability scores, skill bonuses, and racial traits and powers.",
            "Class: your role in the party, hit points, healing surges, defense bonuses, proficiencies, class skills and features.",
            "Ability scores: buy them with 22 points from 10, 10, 10, 10, 10 and 8. Racial bonuses are added on top.",
            "Skills: the skills your hero is trained in (+5). Choose from your class's list.",
            "Feats: special talents. A 1st-level hero has one (humans have two).",
            "Powers: your at-will, encounter and daily attack powers.",
            "Gear: armor, shield, weapons, implement and adventuring gear, bought with 100 gold pieces.",
            "Name, alignment and deity.",
        };

        public Action<CharacterBuild> Saved;
        public Action Cancelled;

        private ContentLibrary _lib;
        private CharacterBuild _b;
        private int _step;
        private VisualElement _root;
        private VisualElement _nav;
        private ScrollView _content;
        private Label _info;
        private string _infoText;
        private ScrollView _sheet;

        public bool Visible => _root != null && _root.parent != null;

        public void Show(VisualElement parent, ContentLibrary lib, CharacterBuild start)
        {
            _lib = lib;
            _b = HeroStore.Copy(start);
            _step = 0;
            _root = Ui.FullScreen();
            _nav = Ui.Column(190);
            _content = new ScrollView(ScrollViewMode.Vertical);
            _content.style.flexGrow = 1;
            var middle = Ui.Column(0);
            middle.Add(_content);
            // The description box under the choices: the power, feat or option last pointed at (Ui.Describe).
            var infoBox = new ScrollView(ScrollViewMode.Vertical);
            infoBox.style.height = 190;
            infoBox.style.flexShrink = 0;
            infoBox.style.marginTop = 8;
            infoBox.style.paddingLeft = infoBox.style.paddingRight = 10;
            infoBox.style.paddingTop = infoBox.style.paddingBottom = 8;
            infoBox.style.backgroundColor = new Color(0.12f, 0.13f, 0.17f, 1f);
            infoBox.style.borderTopColor = Ui.Accent;
            infoBox.style.borderTopWidth = 1;
            _info = Ui.Line("");
            infoBox.Add(_info);
            middle.Add(infoBox);
            Ui.Describe = ShowInfo;
            _infoText = null;
            _sheet = (ScrollView)Ui.Column(330, scroll: true);
            _sheet.style.marginRight = 0;
            _root.Add(_nav);
            _root.Add(middle);
            _root.Add(_sheet);
            parent.Add(_root);
            Refresh();
        }

        public void Hide()
        {
            _root?.RemoveFromHierarchy();
            if (Ui.Describe == ShowInfo) Ui.Describe = null;
        }

        private void ShowInfo(string text)
        {
            _infoText = text;
            _info.text = text;
        }

        private RaceDefinition Race => _lib.TryRace(_b.Race);
        private ClassDefinition Class => _lib.TryClass(_b.Class);

        private void Refresh()
        {
            _info.text = _infoText ?? StepHelp();
            var problems = CharacterRules.Validate(_b, _lib);
            var sheet = CharacterSheet.Compute(_b, _lib);
            BuildNav(problems);
            _content.Clear();
            switch (_step)
            {
                case 0: RaceStep(); break;
                case 1: ClassStep(); break;
                case 2: AbilityStep(sheet); break;
                case 3: SkillStep(sheet); break;
                case 4: FeatStep(sheet); break;
                case 5: PowerStep(sheet); break;
                case 6: GearStep(sheet); break;
                default: DetailStep(); break;
            }
            BuildSheet(sheet, problems);
        }

        private void Set(Action change)
        {
            change();
            Refresh();
        }

        private void BuildNav(List<string> problems)
        {
            _nav.Clear();
            _nav.Add(Ui.Heading("New hero", 18));
            for (int i = 0; i < Steps.Length; i++)
            {
                int k = i;
                var b = Ui.Choice($"{i + 1}. {Steps[i]}", i == _step, true, () => { _step = k; _infoText = null; Refresh(); }, StepAbout[i]);
                b.style.unityTextAlign = TextAnchor.MiddleLeft;
                b.style.height = 32;
                _nav.Add(b);
            }
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            _nav.Add(spacer);
            var save = Ui.Choice("Save hero", false, problems.Count == 0, () =>
            {
                HeroStore.Save(_b);
                Saved?.Invoke(_b);
            }, problems.Count == 0 ? "Save and go back to the hero list." : "Fix the problems listed on the right first.");
            save.style.height = 36;
            save.style.marginTop = 12;
            _nav.Add(save);
            var cancel = Ui.Choice("Cancel", false, true, () => Cancelled?.Invoke());
            cancel.style.height = 30;
            _nav.Add(cancel);
        }

        // ---- Steps ----

        private void RaceStep()
        {
            _content.Add(Ui.Heading("Race"));
            var row = Ui.Wrap();
            foreach (var r in _lib.Races.OrderBy(r => r.Name))
            {
                var race = r;
                row.Add(Ui.Choice(r.Name, r.Id == _b.Race, true, () => Set(() => ChangeRace(race)), AboutRace(r)));
            }
            _content.Add(row);
            var cur = Race;
            if (cur == null) return;
            string abilities = (cur.FixedAbility != null ? $"+2 {cur.FixedAbility}, " : "") +
                               $"+2 {string.Join(" or ", cur.AbilityOptions.Where(a => a != cur.FixedAbility))}";
            _content.Add(Ui.Line($"{cur.Size}, speed {cur.Speed}, {cur.Vision} vision. {abilities}."));
            if (cur.SkillBonuses.Count > 0)
                _content.Add(Ui.Line("Skill bonuses: " + string.Join(", ", cur.SkillBonuses.Select(kv => $"{Skill(kv.Key)} +{kv.Value}")), Ui.Muted));
            if (cur.Traits.Count > 0)
                _content.Add(Ui.Line("Traits: " + string.Join(", ", cur.Traits), Ui.Muted));

            if (cur.AbilityOptions.Count(a => a != cur.FixedAbility) > 1)
            {
                _content.Add(Ui.Heading($"Where does the {cur.Name}'s other +2 go?", 14));
                var ab = Ui.Wrap();
                foreach (var a in cur.AbilityOptions.Where(a => a != cur.FixedAbility))
                {
                    var ability = a;
                    ab.Add(Ui.Choice(a.ToString(), _b.RacialAbility == a, true, () => Set(() => _b.RacialAbility = ability), $"+2 {a}.\n" + AboutAbility(a)));
                }
                _content.Add(ab);
            }

            if (cur.Options.Count > 0)
            {
                _content.Add(Ui.Heading($"{cur.Name} trait", 14));
                var opts = Ui.Wrap();
                foreach (var o in cur.Options)
                {
                    var opt = o;
                    opts.Add(Ui.Choice(o.Name, _b.RaceOption == o.Id, true, () => Set(() => ChangeRaceOption(opt)), AboutRaceOption(o)));
                }
                _content.Add(opts);
                var chosen = cur.Options.FirstOrDefault(o => o.Id == _b.RaceOption);
                if (chosen?.Grant == RaceOptionGrant.BonusClassAtWill)
                    _content.Add(Ui.Line("Pick the extra at-will power in the Powers step.", Ui.Muted));
                if (chosen?.Grant == RaceOptionGrant.OtherClassAtWillAsEncounter)
                {
                    _content.Add(Ui.Line("Dilettante: an at-will attack power from another class, used once per encounter.", Ui.Muted));
                    var ps = Ui.Wrap();
                    foreach (var p in _lib.Powers.Where(p => p.Kind == PowerKind.Attack && p.Level == 1 && p.Usage == PowerUsage.AtWill
                                                              && p.Owner != _b.Class && _lib.TryClass(p.Owner) != null)
                                 .OrderBy(p => p.Owner).ThenBy(p => p.Name))
                    {
                        var power = p;
                        // Dilettante: used once per encounter, so its bar is red.
                        var dil = Ui.Choice($"{p.Name} ({_lib.TryClass(p.Owner).Name}){(p.Unsupported != null ? " *" : "")}",
                            _b.DilettantePower == p.Id, true, () => Set(() => SetDilettante(power.Id)), Tooltip(p));
                        CombatHud.Decorate(dil, HudUsage.Encounter, ActionName(p.Action));
                        ps.Add(dil);
                    }
                    _content.Add(ps);
                    _content.Add(Ui.Line("* not playable in combat yet", Ui.Muted, 11));
                }
            }
        }

        private void ChangeRace(RaceDefinition race)
        {
            _b.Race = race.Id;
            var options = race.AbilityOptions.Where(a => a != race.FixedAbility).ToList();
            if (_b.RacialAbility == null || !options.Contains(_b.RacialAbility.Value)) _b.RacialAbility = options.FirstOrDefault();
            if (race.Options.All(o => o.Id != _b.RaceOption)) _b.RaceOption = race.Options.FirstOrDefault()?.Id;
            if (_lib.TryBackground(_b.Background) is BackgroundDefinition bg && bg.Races.Count > 0 && !bg.Races.Contains(race.Id))
                ChangeBackground(null);
            if (race.Options.FirstOrDefault(o => o.Id == _b.RaceOption)?.Grant != RaceOptionGrant.OtherClassAtWillAsEncounter)
                SetDilettante(null);
            _b.PowerChoices = _b.PowerChoices.Where(kv => !(_lib.TryPower(kv.Key)?.Kind == PowerKind.Racial)).ToDictionary(kv => kv.Key, kv => kv.Value);
            DefaultPowerChoices();
        }

        private void ChangeRaceOption(RaceOption opt)
        {
            _b.RaceOption = opt.Id;
            if (opt.Grant != RaceOptionGrant.OtherClassAtWillAsEncounter) SetDilettante(null);
        }

        private void SetDilettante(string id)
        {
            if (_b.DilettantePower != null) _b.Powers.Remove(_b.DilettantePower);
            _b.DilettantePower = id;
            if (id != null && !_b.Powers.Contains(id)) _b.Powers.Add(id);
        }

        private void ClassStep()
        {
            _content.Add(Ui.Heading("Class"));
            var row = Ui.Wrap();
            foreach (var c in _lib.Classes.OrderBy(c => c.Name))
            {
                var cls = c;
                row.Add(Ui.Choice($"{c.Name}\n<size=10>{c.Role}</size>", c.Id == _b.Class, true, () => Set(() => ChangeClass(cls)), AboutClass(c)));
            }
            _content.Add(row);
            var cur = Class;
            if (cur == null) return;
            _content.Add(Ui.Line($"{cur.Role}, {cur.PowerSource}. Key abilities: {string.Join(", ", cur.KeyAbilities)}. " +
                                 $"Hit points {cur.HitPointsAtFirstLevel} + Constitution score; {cur.HealingSurgesPerDay} + Con modifier healing surges."));
            _content.Add(Ui.Line("Choose its skills, feats, powers and gear in the later steps. Point at a class or an option to read about it below.", Ui.Muted));
            foreach (var choice in cur.FeatureChoices)
            {
                _content.Add(Ui.Heading(choice.Name, 14));
                var opts = Ui.Wrap();
                foreach (var o in choice.Options)
                {
                    var ch = choice;
                    var opt = o;
                    _b.ClassOptions.TryGetValue(choice.Id, out var current);
                    opts.Add(Ui.Choice(o.Name, current == o.Id, true, () => Set(() => _b.ClassOptions[ch.Id] = opt.Id), AboutFeatureOption(o)));
                }
                _content.Add(opts);
            }
        }

        /// <summary>
        /// A new class starts with nothing chosen for it: the skills, feats, powers and gear picked for the old class go
        /// (Brief 10 F2). The race, ability scores, name and a Dilettante power (another class's) stay.
        /// </summary>
        private void ChangeClass(ClassDefinition cls)
        {
            if (cls.Id == _b.Class) return;
            _b.Class = cls.Id;
            _b.ClassOptions.Clear();
            _b.Skills.Clear();
            _b.Feats.Clear();
            _b.Powers.RemoveAll(p => p != _b.DilettantePower);
            if (_b.DilettantePower != null && _lib.TryPower(_b.DilettantePower)?.Owner == cls.Id) SetDilettante(null);
            _b.PowerChoices = _b.PowerChoices.Where(kv => _b.Powers.Contains(kv.Key) || _lib.TryPower(kv.Key)?.Kind == PowerKind.Racial).ToDictionary(kv => kv.Key, kv => kv.Value);
            _b.PreparedDaily = null;
            _b.Armor = _b.Shield = _b.MainWeapon = _b.OffHandWeapon = _b.RangedWeapon = _b.Implement = null;
            _b.StartWithRangedWeapon = _b.WieldTwoHanded = false;
            _b.Gear.Clear();
            DefaultPowerChoices();
        }

        private void AbilityStep(CharacterSheet sheet)
        {
            int? spent = PointBuy.Spent(_b.AbilityScores);
            _content.Add(Ui.Heading("Ability scores (point buy)"));
            _content.Add(Ui.Line($"Points spent: {(spent?.ToString() ?? "—")} of {PointBuy.Budget}. Scores start at 10, 10, 10, 10, 10 and 8; " +
                                 "one score may stay below 10; nothing above 18 before racial bonuses.",
                spent == PointBuy.Budget ? Ui.Good : Ui.Text));
            foreach (Ability a in Enum.GetValues(typeof(Ability)))
            {
                var ability = a;
                int score = _b.AbilityScores.TryGetValue(a, out var v) ? v : 10;
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.style.marginBottom = 4;
                var name = Ui.Hover(Ui.Line(a.ToString()), AboutAbility(a));
                name.style.width = 120;
                row.RegisterCallback<PointerEnterEvent>(_ => Ui.Describe?.Invoke(AboutAbility(ability)));
                row.Add(name);
                row.Add(Ui.Choice("−", false, Legal(ability, score - 1), () => Set(() => _b.AbilityScores[ability] = score - 1), AboutAbility(a)));
                var s = Ui.Line(score.ToString(), Ui.Accent, 15);
                s.style.width = 34;
                s.style.unityTextAlign = TextAnchor.MiddleCenter;
                row.Add(s);
                row.Add(Ui.Choice("+", false, Legal(ability, score + 1), () => Set(() => _b.AbilityScores[ability] = score + 1), AboutAbility(a)));
                int total = sheet.Scores[a];
                int mod = sheet.Modifier(a);
                var t = Ui.Line(total != score ? $"→ {total} with racial +{total - score}   (modifier {mod:+0;-0})" : $"(modifier {mod:+0;-0})", Ui.Muted);
                t.style.marginLeft = 10;
                row.Add(t);
                _content.Add(row);
            }
            _content.Add(Ui.Choice("Reset to 10s and an 8", false, true, () => Set(() => _b.AbilityScores = PointBuy.Start()),
                "Back to 10 in every score and 8 in Constitution, with all 22 points to spend."));
        }

        private bool Legal(Ability a, int value)
        {
            if (value < 8 || value > PointBuy.Maximum) return false;
            var trial = new Dictionary<Ability, int>(_b.AbilityScores) { [a] = value };
            foreach (Ability x in Enum.GetValues(typeof(Ability))) if (!trial.ContainsKey(x)) trial[x] = 10;
            var spent = PointBuy.Spent(trial);
            return spent != null && spent <= PointBuy.Budget;
        }

        private void SkillStep(CharacterSheet sheet)
        {
            var cls = Class;
            var race = Race;
            if (cls == null || race == null)
            {
                _content.Add(Ui.Line("Choose a race and a class first."));
                return;
            }
            int want = cls.SkillChoiceGroups.Count + cls.ExtraSkills + race.BonusClassSkills + race.BonusAnySkills;
            var chosen = _b.Skills.Where(k => !cls.FixedSkills.Contains(k)).ToList();
            _content.Add(Ui.Heading($"Trained skills: choose {want} ({chosen.Count} chosen)"));
            if (cls.FixedSkills.Count > 0)
                _content.Add(Ui.Line($"Always trained: {string.Join(", ", cls.FixedSkills.Select(Skill))}.", Ui.Muted));
            foreach (var g in cls.SkillChoiceGroups)
                _content.Add(Ui.Line($"Train {string.Join(" or ", g.Select(Skill))}.", Ui.Muted));
            if (race.BonusAnySkills > 0)
                _content.Add(Ui.Line($"{race.Name}: {race.BonusAnySkills} of them can be any skill.", Ui.Muted));
            if (race.BonusClassSkills > 0)
                _content.Add(Ui.Line($"{race.Name}: one extra skill from the class list.", Ui.Muted));
            BackgroundChoice(race);
            SkillButtons("Class skills", sheet.ClassSkillList.Where(k => !cls.FixedSkills.Contains(k)), sheet);
            if (race.BonusAnySkills > 0)
                SkillButtons("Other skills", _lib.Skills.Select(s => s.Id).Where(k => !sheet.ClassSkillList.Contains(k)), sheet);
        }

        /// <summary>A PHB2 background: one associated skill gets +2, or joins the class list (PHB2 p. 178).</summary>
        private void BackgroundChoice(RaceDefinition race)
        {
            _content.Add(Ui.Heading("Background (optional)", 14));
            var row = Ui.Wrap();
            row.Add(Ui.Choice("None", _b.Background == null, true, () => Set(() => ChangeBackground(null))));
            foreach (var b in _lib.Backgrounds.Where(b => b.Races.Count == 0 || b.Races.Contains(race.Id))
                         .OrderBy(b => b.Category == "Racial" ? 0 : 1).ThenBy(b => b.Category, StringComparer.Ordinal).ThenBy(b => b.Name, StringComparer.Ordinal))
            {
                var bg = b;
                string skills = string.Join(", ", CharacterSheet.BackgroundSkills(bg, _lib).Select(Skill));
                row.Add(Ui.Choice(bg.Name, _b.Background == bg.Id, true, () => Set(() => ChangeBackground(bg)),
                    $"{(bg.Category == "Racial" ? race.Name : bg.Category)} background. Skills: {skills}."));
            }
            _content.Add(row);
            var cur = _lib.TryBackground(_b.Background);
            if (cur == null) return;
            var skillRow = Ui.Wrap();
            foreach (var id in CharacterSheet.BackgroundSkills(cur, _lib))
            {
                var skill = id;
                skillRow.Add(Ui.Choice(Skill(id), _b.BackgroundSkill == id, true, () => Set(() => _b.BackgroundSkill = skill)));
            }
            _content.Add(skillRow);
            var how = Ui.Wrap();
            how.Add(Ui.Choice($"+2 to {Skill(_b.BackgroundSkill)}", !_b.BackgroundAddsClassSkill, true, () => Set(() => _b.BackgroundAddsClassSkill = false)));
            how.Add(Ui.Choice($"Add {Skill(_b.BackgroundSkill)} to class skills", _b.BackgroundAddsClassSkill, true, () => Set(() => _b.BackgroundAddsClassSkill = true)));
            _content.Add(how);
        }

        private void ChangeBackground(BackgroundDefinition background)
        {
            _b.Background = background?.Id;
            var skills = background == null ? null : CharacterSheet.BackgroundSkills(background, _lib);
            if (skills == null || !skills.Contains(_b.BackgroundSkill)) _b.BackgroundSkill = skills?.FirstOrDefault();
            if (background == null) _b.BackgroundAddsClassSkill = false;
        }

        private void SkillButtons(string title, IEnumerable<string> ids, CharacterSheet sheet)
        {
            _content.Add(Ui.Heading(title, 14));
            var row = Ui.Wrap();
            foreach (var id in ids)
            {
                var k = id;
                var line = sheet.Skills.FirstOrDefault(s => s.Skill.Id == id);
                bool on = _b.Skills.Contains(id);
                row.Add(Ui.Choice($"{Skill(id)} {(line != null ? line.Value.Total.ToString("+0;-0") : "")}", on, true,
                    () => Set(() => { if (on) _b.Skills.Remove(k); else _b.Skills.Add(k); }), AboutSkill(id, line?.Value.Total)));
            }
            _content.Add(row);
        }

        private void FeatStep(CharacterSheet sheet)
        {
            var race = Race;
            if (race == null || Class == null)
            {
                _content.Add(Ui.Line("Choose a race and a class first."));
                return;
            }
            int want = 1 + race.BonusFeats;
            _content.Add(Ui.Heading($"Feats: choose {want} ({_b.Feats.Count} chosen)"));
            _content.Add(Ui.Line("Only feats whose effects the game applies are offered (Brief 07 D5).", Ui.Muted));
            foreach (var pick in _b.Feats.ToList())
            {
                var feat = _lib.TryFeat(pick.Id);
                if (feat == null || feat.Choice == FeatChoiceKind.None) continue;
                _content.Add(Ui.Heading($"{feat.Name}: choose {Describe(feat.Choice)}", 13));
                var row = Ui.Wrap();
                foreach (var (id, label) in ChoiceOptions(feat, sheet))
                {
                    var p = pick;
                    var choice = id;
                    row.Add(Ui.Choice(label, pick.Choice == id, true, () => Set(() => p.Choice = choice), $"{feat.Name} applies to {label}.\n{feat.Benefit}"));
                }
                _content.Add(row);
            }
            var list = Ui.Wrap();
            foreach (var f in _lib.Feats.Where(FeatRules.Supported).OrderBy(f => f.Name))
            {
                var feat = f;
                bool on = _b.Feats.Any(p => p.Id == f.Id);
                string unmet = on ? null : FeatRules.Unmet(f, new FeatPick { Id = f.Id }, sheet, _lib);
                // A choice feat is checked against its choice once picked; before that, "chosen" prerequisites aren't known.
                if (unmet != null && f.Choice != FeatChoiceKind.None && unmet.Contains("choose")) unmet = null;
                list.Add(Ui.Choice(f.Name, on, on || unmet == null, () => Set(() =>
                {
                    if (on) _b.Feats.RemoveAll(p => p.Id == feat.Id);
                    else _b.Feats.Add(new FeatPick { Id = feat.Id });
                }), (unmet != null ? $"Needs: {unmet}. " : "") + f.Benefit));
            }
            _content.Add(list);
        }

        private static string Describe(FeatChoiceKind k) =>
            k == FeatChoiceKind.Weapon ? "a weapon" : k == FeatChoiceKind.WeaponGroup ? "a weapon group"
            : k == FeatChoiceKind.TrainedSkill ? "a trained skill" : k == FeatChoiceKind.ImplementMastery ? "an implement mastery"
            : k == FeatChoiceKind.Multiclass ? "what it gives" : k == FeatChoiceKind.PowerSwap ? "the powers to swap" : "a skill";

        private IEnumerable<(string id, string label)> ChoiceOptions(FeatDefinition feat, CharacterSheet sheet)
        {
            switch (feat.Choice)
            {
                case FeatChoiceKind.Multiclass:
                case FeatChoiceKind.PowerSwap:
                    return LevelRules.Choices(feat, sheet, _lib).Select(c => (c, MulticlassRules.Label(feat, c, _lib)));
                case FeatChoiceKind.Skill:
                    return _lib.Skills.Select(s => (s.Id, s.Name));
                case FeatChoiceKind.TrainedSkill:
                    return _lib.Skills.Where(s => sheet.TrainedSkills.Contains(s.Id)).Select(s => (s.Id, s.Name));
                case FeatChoiceKind.ImplementMastery:
                    return FeatRules.ImplementChoices(sheet).Select(o => (o.Id, o.Name));
                case FeatChoiceKind.Weapon:
                    return _lib.Weapons.Where(w => w.PriceGp != null).Select(w => (w.Id, w.Name));
                case FeatChoiceKind.WeaponGroup:
                    return _lib.Weapons.SelectMany(w => w.Groups).GroupBy(g => g, StringComparer.OrdinalIgnoreCase).Select(g => g.OrderBy(x => x, StringComparer.Ordinal).First()).OrderBy(g => g, StringComparer.OrdinalIgnoreCase).Select(g => (g, g)); // the corpus prints "polearm" and "Polearm"; one group
                default:
                    return Enumerable.Empty<(string, string)>();
            }
        }

        private void PowerStep(CharacterSheet sheet)
        {
            var cls = Class;
            var race = Race;
            if (cls == null || race == null)
            {
                _content.Add(Ui.Line("Choose a race and a class first."));
                return;
            }
            var raceOpt = race.Options.FirstOrDefault(o => o.Id == _b.RaceOption);
            int atWills = cls.AtWillPicks + (raceOpt?.Grant == RaceOptionGrant.BonusClassAtWill ? 1 : 0);
            int dailies = cls.DailyPicks + (cls.Features.Contains(ClassFeature.Spellbook) && sheet.HasFeat("expanded-spellbook") ? 1 : 0);
            var granted = sheet.Powers.Except(_b.Powers).Select(_lib.TryPower).Where(p => p != null).ToList();
            if (granted.Count > 0)
            {
                _content.Add(Ui.Heading("Powers you have from your class and race", 14));
                _content.Add(Ui.Line(string.Join(", ", granted.Select(p => p.Name + (p.Unsupported != null ? " *" : ""))), Ui.Muted));
            }
            PowerGroup($"At-will attack powers: choose {atWills}", PowerUsage.AtWill, atWills);
            PowerGroup($"Encounter attack power: choose {cls.EncounterPicks}", PowerUsage.Encounter, cls.EncounterPicks);
            PowerGroup($"Daily attack power{(dailies > 1 ? "s" : "")}: choose {dailies}{(dailies > 1 ? " for your spellbook" : "")}", PowerUsage.Daily, dailies);
            if (cls.Features.Contains(ClassFeature.Spellbook))
            {
                _content.Add(Ui.Heading("Prepared daily spell (you can change it before each fight)", 13));
                var row = Ui.Wrap();
                foreach (var id in _b.Powers.Where(id => _lib.TryPower(id)?.Usage == PowerUsage.Daily && _lib.TryPower(id)?.Owner == cls.Id))
                {
                    var k = id;
                    row.Add(Tagged(_lib.TryPower(id), Ui.Choice(_lib.TryPower(id).Name, _b.PreparedDaily == id, true, () => Set(() => _b.PreparedDaily = k), Tooltip(_lib.TryPower(id)))));
                }
                _content.Add(row);
            }
            foreach (var p in sheet.Powers.Select(_lib.TryPower).Where(p => p != null && p.ChooseAtCreation))
                PowerChoiceRow(p);
            _content.Add(Ui.Line("* not playable in combat yet: the game skips it until the rules it needs are built. Point at a power to read it below.", Ui.Muted, 11));
        }

        private void PowerGroup(string title, PowerUsage usage, int want)
        {
            var cls = Class;
            int n = _b.Powers.Count(id => id != _b.DilettantePower && _lib.TryPower(id) is PowerDefinition p && p.Owner == cls.Id && p.Usage == usage);
            _content.Add(Ui.Heading($"{title} ({n} chosen)", 14));
            var row = Ui.Wrap();
            foreach (var p in _lib.Powers.Where(p => p.Owner == cls.Id && p.Kind == PowerKind.Attack && p.Level == 1 && p.Usage == usage).OrderBy(p => p.Name))
            {
                var power = p;
                bool on = _b.Powers.Contains(p.Id);
                row.Add(Tagged(p, Ui.Choice(p.Name + (p.Unsupported != null ? " *" : ""), on, true, () => Set(() =>
                {
                    if (on)
                    {
                        _b.Powers.Remove(power.Id);
                        if (_b.PreparedDaily == power.Id) _b.PreparedDaily = null;
                    }
                    else
                    {
                        _b.Powers.Add(power.Id);
                        if (usage == PowerUsage.Daily && Class.Features.Contains(ClassFeature.Spellbook) && _b.PreparedDaily == null)
                            _b.PreparedDaily = power.Id;
                    }
                    DefaultPowerChoices();
                }), Tooltip(p))));
            }
            _content.Add(row);
        }

        private void PowerChoiceRow(PowerDefinition p)
        {
            _b.PowerChoices.TryGetValue(p.Id, out var c);
            if (p.Attack != null && p.Attack.AbilityOptions.Count > 0)
            {
                _content.Add(Ui.Heading($"{p.Name}: ability for its attacks", 13));
                var row = Ui.Wrap();
                foreach (var a in p.Attack.AbilityOptions)
                {
                    var ability = a;
                    row.Add(Ui.Choice(a.ToString(), c?.Ability == a, true, () => Set(() => Choice(p.Id).Ability = ability), $"{p.Name} attacks with {a}.\n\n{Tooltip(p)}"));
                }
                _content.Add(row);
            }
            if (p.DamageTypeOptions.Count > 0)
            {
                _content.Add(Ui.Heading($"{p.Name}: damage type", 13));
                var row = Ui.Wrap();
                foreach (var t in p.DamageTypeOptions)
                {
                    var type = t;
                    row.Add(Ui.Choice(t.ToString(), c?.DamageType == t, true, () => Set(() => Choice(p.Id).DamageType = type), $"{p.Name} deals {t.ToString().ToLowerInvariant()} damage.\n\n{Tooltip(p)}"));
                }
                _content.Add(row);
            }
        }

        private PowerChoice Choice(string id)
        {
            if (!_b.PowerChoices.TryGetValue(id, out var c)) _b.PowerChoices[id] = c = new PowerChoice();
            return c;
        }

        /// <summary>Fills in creation choices the player hasn't made yet with the first option, so a new build starts legal.</summary>
        private void DefaultPowerChoices()
        {
            var sheet = CharacterSheet.Compute(_b, _lib);
            foreach (var p in sheet.Powers.Select(_lib.TryPower).Where(p => p != null && p.ChooseAtCreation))
            {
                var c = Choice(p.Id);
                if (p.Attack != null && p.Attack.AbilityOptions.Count > 0 && (c.Ability == null || !p.Attack.AbilityOptions.Contains(c.Ability.Value)))
                    c.Ability = p.Attack.AbilityOptions.OrderByDescending(sheet.Modifier).First();
                if (p.DamageTypeOptions.Count > 0 && (c.DamageType == null || !p.DamageTypeOptions.Contains(c.DamageType.Value)))
                    c.DamageType = p.DamageTypeOptions[0];
            }
        }

        private static string Tooltip(PowerDefinition p) => PowerText.Full(p);

        /// <summary>The usage bar and action tag, as on the combat screen (Brief 10 F10).</summary>
        private static Button Tagged(PowerDefinition p, Button b)
        {
            CombatHud.Decorate(b, p.Usage == PowerUsage.AtWill ? HudUsage.AtWill : p.Usage == PowerUsage.Encounter ? HudUsage.Encounter
                : p.Usage == PowerUsage.Daily ? HudUsage.Daily : HudUsage.None, ActionName(p.Action));
            b.style.minHeight = 34;
            return b;
        }

        private static string ActionName(PowerAction a) =>
            a == PowerAction.ImmediateInterrupt ? "Interrupt" : a == PowerAction.ImmediateReaction ? "Reaction"
            : a == PowerAction.NoAction ? null : a.ToString();

        // ---- Descriptions for the box under the choices (Brief 10 F3), built from the content entries ----

        /// <summary>Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §2 ability score table.</summary>
        private static string AboutAbility(Ability a)
        {
            switch (a)
            {
                case Ability.Strength: return "Strength: Athletics; the default melee basic attack; Fortitude (or Constitution, if higher).";
                case Ability.Constitution: return "Constitution: Endurance; the score is added to 1st-level hit points and the modifier to healing surges per day; Fortitude (or Strength).";
                case Ability.Dexterity: return "Dexterity: Acrobatics, Stealth, Thievery; the default ranged basic attack; Reflex (or Intelligence); AC in light or no armor (or Intelligence).";
                case Ability.Intelligence: return "Intelligence: Arcana, History, Religion; Reflex (or Dexterity); AC in light or no armor (or Dexterity).";
                case Ability.Wisdom: return "Wisdom: Dungeoneering, Heal, Insight, Nature, Perception; Will (or Charisma).";
                default: return "Charisma: Bluff, Diplomacy, Intimidate, Streetwise; Will (or Wisdom).";
            }
        }

        private static string Words<T>(T e) => System.Text.RegularExpressions.Regex.Replace(e.ToString(), "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant();

        private string AboutRace(RaceDefinition r)
        {
            var sb = new System.Text.StringBuilder($"{r.Name}: {r.Size.ToString().ToLowerInvariant()}, speed {r.Speed}, {r.Vision.ToString().ToLowerInvariant()} vision.\n");
            sb.Append("Ability scores: " + (r.FixedAbility != null ? $"+2 {r.FixedAbility}, " : "") + $"+2 {string.Join(" or ", r.AbilityOptions.Where(a => a != r.FixedAbility))}.\n");
            if (r.SkillBonuses.Count > 0) sb.Append("Skill bonuses: " + string.Join(", ", r.SkillBonuses.Select(kv => $"{Skill(kv.Key)} +{kv.Value}")) + ".\n");
            if (r.DefenseBonuses.Count > 0) sb.Append("Defenses: " + string.Join(", ", r.DefenseBonuses.Select(kv => $"+{kv.Value} {kv.Key}")) + ".\n");
            if (r.WeaponProficiencies.Count > 0) sb.Append("Weapon proficiencies: " + string.Join(", ", r.WeaponProficiencies) + ".\n");
            if (r.BonusFeats > 0) sb.Append($"{r.BonusFeats} bonus feat.\n");
            if (r.BonusAnySkills + r.BonusClassSkills > 0) sb.Append($"{r.BonusAnySkills + r.BonusClassSkills} bonus trained skill.\n");
            if (r.Traits.Count > 0) sb.Append("Traits: " + string.Join(", ", r.Traits.Select(Words)) + ".\n");
            var powers = r.Powers.Select(_lib.TryPower).Where(p => p != null).ToList();
            if (powers.Count > 0) sb.Append("\n" + string.Join("\n\n", powers.Select(Tooltip)));
            return sb.ToString().TrimEnd();
        }

        private string AboutRaceOption(RaceOption o)
        {
            var p = o.Power != null ? _lib.TryPower(o.Power) : null;
            string what = o.Grant == RaceOptionGrant.BonusClassAtWill ? "An extra at-will attack power from your class."
                : o.Grant == RaceOptionGrant.OtherClassAtWillAsEncounter ? "Dilettante: an at-will attack power from another class, used once per encounter."
                : "";
            return $"{o.Name}. {what}" + (p != null ? "\n\n" + Tooltip(p) : "");
        }

        private string AboutClass(ClassDefinition c)
        {
            var sb = new System.Text.StringBuilder($"{c.Name}: {c.Role}, {c.PowerSource} power. Key abilities: {string.Join(", ", c.KeyAbilities)}.\n");
            sb.Append($"Hit points {c.HitPointsAtFirstLevel} + Constitution score (+{c.HitPointsPerLevel} per level). Healing surges {c.HealingSurgesPerDay} + Constitution modifier.\n");
            if (c.DefenseBonuses.Count > 0) sb.Append("Defenses: " + string.Join(", ", c.DefenseBonuses.Select(kv => $"+{kv.Value} {kv.Key}")) + ".\n");
            sb.Append("Armor: " + (c.ArmorProficiencies.Count > 0 ? string.Join(", ", c.ArmorProficiencies) : "none") +
                      (c.ShieldProficiencies.Count > 0 ? $"; shields: {string.Join(", ", c.ShieldProficiencies)}" : "") + ".\n");
            sb.Append("Weapons: " + string.Join(", ", c.WeaponProficiencies) + ".\n");
            if (c.Implements.Count > 0) sb.Append("Implements: " + string.Join(", ", c.Implements.Select(i => _lib.Implements.FirstOrDefault(x => x.Id == i)?.Name ?? i)) + ".\n");
            if (c.FixedSkills.Count > 0) sb.Append("Always trained: " + string.Join(", ", c.FixedSkills.Select(Skill)) + ".\n");
            sb.Append("Class skills: " + string.Join(", ", c.ClassSkills.Select(Skill)) + ".\n");
            if (c.Features.Count > 0) sb.Append("Features: " + string.Join(", ", c.Features.Select(Words)) + ".\n");
            var powers = c.FeaturePowers.Select(_lib.TryPower).Where(p => p != null).Select(p => p.Name).ToList();
            if (powers.Count > 0) sb.Append("Feature powers: " + string.Join(", ", powers) + ".");
            return sb.ToString().TrimEnd();
        }

        private string AboutFeatureOption(FeatureOption o)
        {
            var parts = new List<string>();
            if (o.Features.Count > 0) parts.Add("Features: " + string.Join(", ", o.Features.Select(Words)) + ".");
            if (o.BonusFeats.Count > 0) parts.Add("Bonus feats: " + string.Join(", ", o.BonusFeats.Select(id => _lib.TryFeat(id)?.Name ?? id)) + ".");
            var powers = o.Powers.Select(_lib.TryPower).Where(p => p != null).ToList();
            return $"{o.Name}. " + string.Join(" ", parts) + (powers.Count > 0 ? "\n\n" + string.Join("\n\n", powers.Select(Tooltip)) : "");
        }

        private string AboutSkill(string id, int? total)
        {
            var s = _lib.TrySkill(id);
            if (s == null) return id;
            return $"{s.Name} ({s.Ability}){(total != null ? $": {total.Value:+0;-0} for this hero" : "")}. Trained skills get +5." +
                   (s.ArmorCheckPenalty ? " Armor check penalties apply to it." : "");
        }

        private string AboutGear(string id)
        {
            var w = _lib.Weapons.FirstOrDefault(x => x.Id == id);
            if (w != null)
                return $"{w.Name}: {w.Category.ToString().ToLowerInvariant()} {(w.TwoHanded ? "two-handed" : "one-handed")} weapon, +{w.ProficiencyBonus} proficiency, damage {w.Damage}" +
                       (w.NormalRange != null ? $", range {w.NormalRange}/{w.LongRange}" : "") + $". {w.PriceGp} gp, {w.WeightLb} lb." +
                       (w.Groups.Count > 0 ? $"\nGroups: {string.Join(", ", w.Groups)}." : "") + (w.Properties.Count > 0 ? $"\nProperties: {string.Join(", ", w.Properties)}." : "");
            var a = _lib.Armor.FirstOrDefault(x => x.Id == id);
            if (a != null)
                return $"{a.Name}: {(a.Heavy ? "heavy" : "light")} armor, +{a.Bonus} AC" + (a.CheckPenalty != 0 ? $", check penalty {a.CheckPenalty}" : "") +
                       (a.SpeedPenalty != 0 ? $", speed {a.SpeedPenalty}" : "") + $". {a.PriceGp} gp, {a.WeightLb} lb." + (a.Heavy ? "" : " Light armor adds your Dexterity or Intelligence modifier to AC.");
            var sh = _lib.Shields.FirstOrDefault(x => x.Id == id);
            if (sh != null)
                return $"{sh.Name}: +{sh.Bonus} AC and Reflex" + (sh.CheckPenalty != 0 ? $", check penalty {sh.CheckPenalty}" : "") + $". {sh.PriceGp} gp, {sh.WeightLb} lb.";
            var i = _lib.Implements.FirstOrDefault(x => x.Id == id);
            if (i != null) return $"{i.Name}: {i.PowerSource} implement. {i.Notes} {i.PriceGp} gp.";
            var g = _lib.TryGear(id);
            if (g != null) return $"{g.Name}: {g.Notes} {g.PriceGp} gp, {g.WeightLb} lb.";
            return null;
        }

        private string StepHelp() =>
            _step == 5 ? "Point at a power to read what it does here."
            : _step == 4 ? "Point at a feat to read what it does here."
            : _step == 0 ? "Point at a Dilettante power to read what it does here."
            : "";

        private void GearStep(CharacterSheet sheet)
        {
            if (Class == null)
            {
                _content.Add(Ui.Line("Choose a class first."));
                return;
            }
            _content.Add(Ui.Heading($"Gear: {sheet.GoldSpent:0.##} of {CharacterRules.StartingGold:0} gp spent"));
            _content.Add(Ui.Line("Only weapons and armor you're proficient with are listed.", Ui.Muted));
            GearRow("Armor", _lib.Armor.Where(a => a.PriceGp != null && sheet.ArmorProficiencies.Contains(a.Kind)).Select(a => (a.Id, $"{a.Name} ({a.PriceGp} gp)")),
                _b.Armor, v => _b.Armor = v, allowNone: true);
            GearRow("Shield", _lib.Shields.Where(s => sheet.ShieldProficiencies.Contains(s.Heavy ? "heavy" : "light")).Select(s => (s.Id, $"{s.Name} ({s.PriceGp} gp)")),
                _b.Shield, v => _b.Shield = v, allowNone: true);
            var weapons = _lib.Weapons.Where(w => w.PriceGp != null && sheet.IsProficientWith(w)).ToList();
            GearRow("Main weapon", weapons.Where(w => !w.Ranged).Select(w => (w.Id, $"{w.Name} ({w.Damage})")), _b.MainWeapon, v => _b.MainWeapon = v, allowNone: true);
            if (sheet.MainWeapon != null && sheet.MainWeapon.HasProperty("Versatile"))
            {
                var row = Ui.Wrap();
                row.Add(Ui.Choice("One hand", !_b.WieldTwoHanded, true, () => Set(() => _b.WieldTwoHanded = false), "Versatile weapon in one hand: the other hand stays free for a shield or an off-hand weapon."));
                row.Add(Ui.Choice("Two hands (+1 damage)", _b.WieldTwoHanded, true, () => Set(() => _b.WieldTwoHanded = true), "Versatile weapon in both hands: +1 damage."));
                _content.Add(row);
            }
            GearRow("Off-hand weapon", weapons.Where(w => !w.Ranged && (w.HasProperty("Off-hand") || sheet.Features.Contains(ClassFeature.TwoBladeFightingStyle)) && !w.TwoHanded)
                .Select(w => (w.Id, $"{w.Name} ({w.Damage})")), _b.OffHandWeapon, v => _b.OffHandWeapon = v, allowNone: true);
            GearRow("Ranged weapon", weapons.Where(w => w.Ranged || w.NormalRange != null).Select(w => (w.Id, $"{w.Name} ({w.Damage})")),
                _b.RangedWeapon, v => _b.RangedWeapon = v, allowNone: true);
            if (Class.Implements.Count > 0)
                GearRow("Implement", _lib.Implements.Where(i => Class.Implements.Contains(i.Id)).Select(i => (i.Id, $"{i.Name} ({i.PriceGp} gp)")),
                    _b.Implement, v => _b.Implement = v, allowNone: true);
            if (sheet.MainWeapon != null && sheet.RangedWeapon != null)
            {
                _content.Add(Ui.Heading("Start fights holding", 14));
                var hold = Ui.Wrap();
                hold.Add(Ui.Choice("Melee weapons", !_b.StartWithRangedWeapon, true, () => Set(() => _b.StartWithRangedWeapon = false), "Start each fight with your melee weapons in hand."));
                hold.Add(Ui.Choice(sheet.RangedWeapon.Name, _b.StartWithRangedWeapon, true, () => Set(() => _b.StartWithRangedWeapon = true), $"Start each fight with your {sheet.RangedWeapon.Name.ToLowerInvariant()} in hand."));
                _content.Add(hold);
            }
            GearToggles();
            _content.Add(Ui.Line("Other weapons are carried. In a fight, drawing or putting away a weapon is a minor action, dropping one is free, and picking one up is a minor action.", Ui.Muted, 11));
        }

        /// <summary>Adventuring gear carried (thieves' tools...): each item is switched on or off.</summary>
        private void GearToggles()
        {
            var items = _lib.Gear.OrderBy(g => g.Name, StringComparer.Ordinal).ToList();
            if (items.Count == 0) return;
            _content.Add(Ui.Heading("Adventuring gear", 14));
            var row = Ui.Wrap();
            foreach (var g in items)
            {
                var id = g.Id;
                bool has = _b.Gear.Contains(id);
                row.Add(Ui.Choice($"{g.Name} ({g.PriceGp} gp)", has, true,
                    () => Set(() => { if (!_b.Gear.Remove(id)) _b.Gear.Add(id); }), AboutGear(id)));
            }
            _content.Add(row);
        }

        private void GearRow(string title, IEnumerable<(string id, string label)> items, string current, Action<string> set, bool allowNone)
        {
            _content.Add(Ui.Heading(title, 14));
            var row = Ui.Wrap();
            if (allowNone) row.Add(Ui.Choice("None", current == null, true, () => Set(() => set(null)), $"No {title.ToLowerInvariant()}."));
            foreach (var (id, label) in items)
            {
                var k = id;
                row.Add(Ui.Choice(label, current == id, true, () => Set(() => set(k)), AboutGear(id)));
            }
            _content.Add(row);
        }

        private void DetailStep()
        {
            _content.Add(Ui.Heading("Name"));
            var name = new TextField { value = _b.Name ?? "" };
            name.style.width = 320;
            name.RegisterValueChangedCallback(e =>
            {
                _b.Name = e.newValue;
                BuildSheet(CharacterSheet.Compute(_b, _lib), CharacterRules.Validate(_b, _lib));
                BuildNav(CharacterRules.Validate(_b, _lib));
            });
            _content.Add(name);
            _content.Add(Ui.Heading("Alignment", 14));
            var al = Ui.Wrap();
            foreach (Alignment a in Enum.GetValues(typeof(Alignment)))
            {
                var alignment = a;
                al.Add(Ui.Choice(CharacterRules.Name(a), _b.Alignment == a, true, () => Set(() => _b.Alignment = alignment),
                    $"{CharacterRules.Name(a)}. It matters for a cleric's or paladin's deity; otherwise it has no effect in the game yet."));
            }
            _content.Add(al);
            var rule = Class?.DeityRule ?? DeityRule.None;
            _content.Add(Ui.Heading(rule == DeityRule.None ? "Deity (optional)" : "Deity", 14));
            if (rule == DeityRule.Compatible) _content.Add(Ui.Line("A cleric's alignment must be compatible with the deity's.", Ui.Muted));
            if (rule == DeityRule.Identical) _content.Add(Ui.Line("A paladin's alignment must match the deity's.", Ui.Muted));
            var dr = Ui.Wrap();
            dr.Add(Ui.Choice("None", _b.Deity == null, true, () => Set(() => _b.Deity = null), "No deity."));
            foreach (var d in _lib.Deities.OrderBy(d => d.Name))
            {
                var deity = d;
                bool fits = rule == DeityRule.None
                            || (rule == DeityRule.Compatible ? CharacterRules.Compatible(_b.Alignment, d.Alignment) : d.Alignment == _b.Alignment);
                dr.Add(Ui.Choice($"{d.Name}\n<size=10>{CharacterRules.Name(d.Alignment)}</size>", _b.Deity == d.Id, fits, () => Set(() => _b.Deity = deity.Id),
                    $"{d.Name}, {CharacterRules.Name(d.Alignment).ToLowerInvariant()} deity." + (fits ? "" : rule == DeityRule.Identical ? " A paladin's alignment must match it." : " Not compatible with your alignment.")));
            }
            _content.Add(dr);
        }

        // ---- Character sheet ----

        private void BuildSheet(CharacterSheet s, List<string> problems)
        {
            _sheet.Clear();
            _sheet.Add(Ui.Heading(string.IsNullOrWhiteSpace(_b.Name) ? "(unnamed)" : _b.Name, 18));
            _sheet.Add(Ui.Line($"Level 1 {s.Race?.Name ?? "?"} {s.Class?.Name ?? "?"}", Ui.Muted));
            if (s.Race != null && s.Class != null)
            {
                _sheet.Add(Ui.Line($"Hit points {s.HitPoints.Total}   Bloodied {s.HitPoints.Total / 2}"));
                _sheet.Add(Ui.Line($"Healing surges {s.HealingSurges.Total}   Surge value {s.HitPoints.Total / 4 + s.SurgeValueBonus}"));
                _sheet.Add(Ui.Line($"AC {s.Defenses[DefenseKind.AC].Total}   Fortitude {s.Defenses[DefenseKind.Fortitude].Total}   " +
                                   $"Reflex {s.Defenses[DefenseKind.Reflex].Total}   Will {s.Defenses[DefenseKind.Will].Total}"));
                _sheet.Add(Ui.Line($"Initiative {s.Initiative.Total:+0;-0}   Speed {s.Speed.Total}   {s.Vision} vision"));
                _sheet.Add(Ui.Line(string.Join("  ", Enum.GetValues(typeof(Ability)).Cast<Ability>()
                    .Select(a => $"{a.ToString().Substring(0, 3)} {s.Scores[a]} ({s.Modifier(a):+0;-0})")), Ui.Muted, 12));
                _sheet.Add(Ui.Heading("Trained skills", 13));
                _sheet.Add(Ui.Line(string.Join(", ", s.Skills.Where(k => k.Trained).Select(k => $"{k.Skill.Name} {k.Value.Total:+0;-0}")), Ui.Text, 12));
                _sheet.Add(Ui.Heading("Feats", 13));
                _sheet.Add(Ui.Line(string.Join(", ", s.Feats.Select(f => (_lib.TryFeat(f.Id)?.Name ?? f.Id) + (f.Choice != null ? $" ({f.Choice})" : ""))), Ui.Text, 12));
                _sheet.Add(Ui.Heading("Powers", 13));
                foreach (var p in s.Powers.Select(_lib.TryPower).Where(p => p != null))
                    _sheet.Add(Ui.Line($"{p.Name} · {UsageName(p.Usage)}{(p.Unsupported != null ? " *" : "")}", p.Unsupported != null ? Ui.Muted : Ui.Text, 12));
            }
            _sheet.Add(Ui.Heading(problems.Count == 0 ? "Ready to play" : "To fix", 14));
            if (problems.Count == 0) _sheet.Add(Ui.Line("This hero follows the rules. Save it to play.", Ui.Good));
            foreach (var p in problems) _sheet.Add(Ui.Line("• " + p, Ui.Bad, 12));
        }

        private string Skill(string id) => _lib.TrySkill(id)?.Name ?? id;

        internal static string UsageName(PowerUsage u) => u == PowerUsage.AtWill ? "At-will" : u.ToString();
    }

    /// <summary>
    /// The screen before a fight (Brief 07 §3.4, Brief 09 §3.1): pick the party (up to five of your heroes or the examples,
    /// in starting order), create, edit or delete a hero, choose the fight and see how hard it is for that party, and for
    /// a wizard the daily spell prepared for it (Brief 07 G4).
    /// </summary>
    public sealed class HeroSelectScreen
    {
        public const int MaxParty = 5; // Brief 09 P1
        public Action<IReadOnlyList<CharacterBuild>, string> Fight;
        /// <summary>Explore a level with the party (Brief 11).</summary>
        public Action<IReadOnlyList<CharacterBuild>, string> Explore;
        /// <summary>Load a saved game (slot number) straight into exploration.</summary>
        public Action<int> LoadGame;
        public Action<CharacterBuild> Edit;
        public Action Create;
        public Action Quit;
        /// <summary>Back to the main menu.</summary>
        public Action Back;

        private VisualElement _root;
        private ContentLibrary _lib;
        private CharacterBuild _selected;
        private readonly List<CharacterBuild> _party = new List<CharacterBuild>();
        private string _encounter;
        private VisualElement _list;
        private VisualElement _detail;
        private VisualElement _parent;
        private readonly LevelUpScreen _levelUp = new LevelUpScreen();

        public void Show(VisualElement parent, ContentLibrary lib, string encounterId, string selectedId = null)
        {
            Hide();
            _parent = parent;
            _lib = lib;
            _encounter = encounterId;
            _root = Ui.FullScreen();
            _list = Ui.Column(360, scroll: true);
            _detail = Ui.Column(0);
            _root.Add(_list);
            _root.Add(_detail);
            parent.Add(_root);
            var all = Heroes();
            _selected = all.FirstOrDefault(h => h.Id == selectedId) ?? all.FirstOrDefault();
            // The last party comes back (Brief 09 §3.1); heroes deleted since are left out.
            _party.Clear();
            foreach (var id in HeroStore.LoadParty())
            {
                var h = all.FirstOrDefault(x => x.Id == id);
                if (h != null && !_party.Contains(h) && _party.Count < MaxParty) _party.Add(h);
            }
            if (_party.Count == 0 && _selected != null) _party.Add(_selected);
            Refresh();
        }

        /// <summary>The hero objects are reloaded on every Show; match party members by id.</summary>
        private int PartyIndex(CharacterBuild h) => _party.FindIndex(p => p.Id == h.Id);

        public void Hide()
        {
            _levelUp.Hide();
            _root?.RemoveFromHierarchy();
        }

        /// <summary>
        /// Puts <paramref name="raised"/> in the place of <paramref name="old"/> as a saved hero: an example keeps its own
        /// entry and the raised hero is a copy of it.
        /// </summary>
        private void Keep(CharacterBuild old, CharacterBuild raised)
        {
            int at = PartyIndex(old);
            HeroStore.Save(raised);
            if (at >= 0) _party[at] = raised;
            if (_selected?.Id == old.Id) _selected = raised;
        }

        private List<CharacterBuild> Heroes() => HeroStore.LoadAll().Concat(_lib.Heroes).ToList();

        private void Refresh()
        {
            _list.Clear();
            _list.Add(Ui.Heading("Choose your party", 18));
            _list.Add(Ui.Line($"Pick a hero to see it; add up to {MaxParty} to the party.", Ui.Muted, 11));
            var create = Ui.Choice("Create a new hero", false, true, () => Create?.Invoke());
            create.style.height = 34;
            _list.Add(create);
            var saved = HeroStore.LoadAll();
            if (saved.Count > 0) _list.Add(Ui.Heading("Your heroes", 14));
            foreach (var h in saved) _list.Add(HeroButton(h));
            _list.Add(Ui.Heading("Examples", 14));
            foreach (var h in _lib.Heroes) _list.Add(HeroButton(h));
            if (Back != null)
            {
                var back = Ui.Choice("Main menu", false, true, () => { HeroStore.SaveParty(_party.Select(h => h.Id)); Back(); });
                back.style.marginTop = 12;
                _list.Add(back);
            }
            var quit = Ui.Choice("Quit", false, true, () => Quit?.Invoke());
            quit.style.marginTop = Back != null ? 4 : 12;
            _list.Add(quit);
            Detail();
        }

        private Button HeroButton(CharacterBuild h)
        {
            string race = _lib.TryRace(h.Race)?.Name ?? h.Race;
            string cls = _lib.TryClass(h.Class)?.Name ?? h.Class;
            int at = PartyIndex(h);
            string mark = at >= 0 ? $"<b>{at + 1}.</b> " : "";
            var b = Ui.Choice($"{mark}{h.Name}\n<size=11>Level {h.Level} {race} {cls}{(at >= 0 ? " · in the party" : "")}</size>", _selected?.Id == h.Id, true, () => { _selected = h; Refresh(); });
            b.style.unityTextAlign = TextAnchor.MiddleLeft;
            return b;
        }

        private void Detail()
        {
            _detail.Clear();
            if (_selected == null) return;
            var problems = CharacterRules.Validate(_selected, _lib);
            var s = CharacterSheet.Compute(_selected, _lib);
            bool example = _lib.Heroes.Contains(_selected);
            _detail.Add(Ui.Heading(_selected.Name, 20));
            _detail.Add(Ui.Line($"Level {_selected.Level} {s.Race?.Name} {s.Class?.Name}{(example ? " (example)" : "")}", Ui.Muted));
            if (s.Race != null && s.Class != null)
            {
                _detail.Add(Ui.Line($"Hit points {s.HitPoints.Total}   Surges {s.HealingSurges.Total}   AC {s.Defenses[DefenseKind.AC].Total}   " +
                                    $"Fort {s.Defenses[DefenseKind.Fortitude].Total}   Ref {s.Defenses[DefenseKind.Reflex].Total}   Will {s.Defenses[DefenseKind.Will].Total}   " +
                                    $"Speed {s.Speed.Total}   Initiative {s.Initiative.Total:+0;-0}"));
                var playable = s.Powers.Select(_lib.TryPower).Where(p => p != null).ToList();
                _detail.Add(Ui.Line("Powers: " + string.Join(", ", playable.Select(p => p.Name + (p.Unsupported != null ? " *" : ""))), Ui.Text, 12));
                if (playable.Any(p => p.Unsupported != null))
                    _detail.Add(Ui.Line("* not playable in combat yet", Ui.Muted, 11));
            }
            foreach (var p in problems) _detail.Add(Ui.Line("• " + p, Ui.Bad, 12));

            if (_selected.Level > 1 && s.Features.Contains(ClassFeature.Spellbook))
            {
                var table = _lib.Advancement;
                _detail.Add(Ui.Heading($"Prepared spells (up to {table.DailySlots(_selected.Level)} daily, {table.UtilitySlots(_selected.Level)} utility)", 14));
                var spells = Ui.Wrap();
                foreach (var p in LevelRules.Preparable(s, _lib))
                {
                    var id = p.Id;
                    spells.Add(Ui.Choice(p.Name + (p.Unsupported != null ? " *" : ""), s.PreparedSpells.Contains(id), true, () =>
                    {
                        _selected.PreparedSpells = LevelRules.TogglePrepared(s.PreparedSpells, id, _selected.Level, _lib);
                        if (!example) HeroStore.Save(_selected);
                        Refresh();
                    }));
                }
                _detail.Add(spells);
            }
            else if (s.Features.Contains(ClassFeature.Spellbook))
            {
                _detail.Add(Ui.Heading("Daily spell prepared for this fight", 14));
                var row = Ui.Wrap();
                foreach (var id in _selected.Powers.Where(id => _lib.TryPower(id)?.Usage == PowerUsage.Daily && _lib.TryPower(id)?.Owner == s.Class.Id))
                {
                    var k = id;
                    row.Add(Ui.Choice(_lib.TryPower(id).Name, _selected.PreparedDaily == id, true, () =>
                    {
                        _selected.PreparedDaily = k;
                        if (!example) HeroStore.Save(_selected);
                        Refresh();
                    }));
                }
                _detail.Add(row);
            }

            int at = PartyIndex(_selected);
            var member = Ui.Wrap();
            member.style.marginTop = 8;
            if (at >= 0)
                member.Add(Ui.Choice("Remove from the party", false, true, () => { _party.RemoveAt(at); Refresh(); }));
            else
                member.Add(Ui.Choice(_party.Count >= MaxParty ? $"The party is full ({MaxParty})" : "Add to the party", false,
                    _party.Count < MaxParty && problems.Count == 0, () => { _party.Add(_selected); Refresh(); }));
            if (at > 0)
                member.Add(Ui.Choice("Move up", false, true, () => { var h = _party[at]; _party.RemoveAt(at); _party.Insert(at - 1, h); Refresh(); }));
            _detail.Add(member);

            _detail.Add(Ui.Heading($"Party ({_party.Count} of {MaxParty})", 14));
            _detail.Add(Ui.Line(_party.Count == 0 ? "No one yet." : string.Join(", ", _party.Select((h, i) => $"{i + 1}. {h.Name}")), Ui.Text, 12));

            _detail.Add(Ui.Heading("Fight", 14));
            var fights = Ui.Wrap();
            foreach (var e in _lib.Encounters)
            {
                var id = e.Id;
                fights.Add(Ui.Choice(e.Name, _encounter == e.Id, true, () => { _encounter = id; Refresh(); }));
            }
            _detail.Add(fights);
            var fight = _lib.Encounters.FirstOrDefault(e => e.Id == _encounter);
            string why = null;
            if (_party.Count == 0) why = "Add at least one hero to the party.";
            else if (fight != null && _party.Count > Scenario.PartySlots(fight)) why = $"This fight has room for {Scenario.PartySlots(fight)} heroes.";
            else if (_party.Any(h => CharacterRules.Validate(h, _lib).Count > 0)) why = "A hero in the party isn't finished.";
            if (fight != null && _party.Count > 0)
            {
                // Brief 09 §3.1: how hard the fight is for this party, from the XP budget (RC pp. 285–288).
                int xp = Scenario.MonsterXp(_lib, fight);
                int level = EncounterBudget.EncounterLevel(xp, _party.Count);
                var difficulty = EncounterBudget.Difficulty(level, EncounterBudget.PartyLevel(_party.Select(h => h.Level)));
                _detail.Add(Ui.Line($"{xp} XP: {(level == 0 ? "below a level 1 encounter" : $"a level {level} encounter")} for {_party.Count} " +
                                    $"hero{(_party.Count == 1 ? "" : "es")}, so {EncounterBudget.Describe(difficulty)}.",
                    difficulty >= EncounterDifficulty.Hard ? Ui.Bad : Ui.Muted, 12));
            }
            if (why != null) _detail.Add(Ui.Line(why, Ui.Bad, 12));
            var go = Ui.Choice("Fight!", false, why == null, () =>
            {
                HeroStore.SaveParty(_party.Select(h => h.Id));
                Fight?.Invoke(_party.ToList(), _encounter);
            });
            go.style.height = 40;
            go.style.width = 200;
            go.style.marginTop = 8;
            _detail.Add(go);

            // Brief 11: walk a level with the party; fights start where the monsters notice you.
            if (_lib.Levels.Any())
            {
                _detail.Add(Ui.Heading("Adventure", 14));
                var levels = Ui.Wrap();
                bool ready = _party.Count > 0 && !_party.Any(h => CharacterRules.Validate(h, _lib).Count > 0);
                // A party shares one level (Brief 12 §6 L12).
                int top = _party.Count == 0 ? 1 : _party.Max(h => h.Level);
                if (ready && _party.Any(h => h.Level != top))
                {
                    ready = false;
                    _detail.Add(Ui.Line($"A party that explores is all one level.", Ui.Bad, 12));
                    _detail.Add(Ui.Choice($"Raise everyone to level {top} (suggested choices)", false, true, () =>
                    {
                        foreach (var h in _party.Where(x => x.Level != top).ToList()) Keep(h, LevelRules.AutoLevel(h, top, _lib));
                        Refresh();
                    }));
                }
                bool firstLevel = true;
                foreach (var l in _lib.Levels)
                {
                    var id = l.Id;
                    bool fits = _party.Count <= l.Start.Count;
                    string label = firstLevel ? $"Begin the adventure: {l.Name}" : $"Explore {l.Name}";
                    firstLevel = false;
                    levels.Add(Ui.Choice(label, false, ready && fits, () =>
                    {
                        HeroStore.SaveParty(_party.Select(h => h.Id));
                        Explore?.Invoke(_party.ToList(), id);
                    }, fits ? null : $"Room for {l.Start.Count} heroes"));
                }
                _detail.Add(levels);
            }

            if (LoadGame != null && GameSaveStore.List().Any(x => x.HasSave))
            {
                _detail.Add(Ui.Heading("Saved games", 14));
                var saves = Ui.Wrap();
                foreach (var slot in GameSaveStore.List().Where(x => x.HasSave))
                {
                    var info = slot;
                    string name = info.Slot == GameSaveStore.AutosaveSlot ? "Autosave" : $"Slot {info.Slot}";
                    saves.Add(Ui.Choice($"Load {name}", false, !info.Damaged, () => LoadGame(info.Slot), info.Text));
                }
                _detail.Add(saves);
            }

            var row2 = Ui.Wrap();
            row2.style.marginTop = 16;
            bool first = _selected.Level == 1;
            row2.Add(Ui.Choice(example ? "Make a copy to edit" : first ? "Edit" : "Edit (1st level only)", false, first, () => Edit?.Invoke(_selected)));
            if (problems.Count == 0 && _lib.Advancement != null && _selected.Level < _lib.Advancement.OpenLevel)
                row2.Add(Ui.Choice($"Level up to {_selected.Level + 1} (test)", false, true, () =>
                {
                    var old = _selected;
                    _levelUp.Show(_parent, _lib, new[] { old }, choices => { Keep(old, old.With(choices[0])); Refresh(); }, Refresh, "Cancel");
                }));
            if (!example)
                row2.Add(Ui.Choice("Delete", false, true, () =>
                {
                    HeroStore.Delete(_selected);
                    int gone = PartyIndex(_selected);
                    if (gone >= 0) _party.RemoveAt(gone);
                    _selected = Heroes().FirstOrDefault();
                    Refresh();
                }));
            _detail.Add(row2);
        }
    }
}
