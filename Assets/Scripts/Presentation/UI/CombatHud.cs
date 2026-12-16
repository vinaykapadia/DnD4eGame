using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.UI
{
    /// <summary>How often a power can be used: the colored bar along a button's bottom edge.</summary>
    public enum HudUsage { None, AtWill, Encounter, Daily }

    /// <summary>A button on the action bar.</summary>
    public sealed class HudButton
    {
        public string Label;
        public HudUsage Usage;
        /// <summary>The action it takes ("Standard", "Move", "Minor", "Free", "Interrupt"...), shown as a tag; null: none.</summary>
        public string Action;
        public string Detail;
        public string Tooltip;
        public bool Enabled = true;
        public bool Selected;
        public Action OnClick;
    }

    /// <summary>One row of the turn order strip.</summary>
    public sealed class HudCreature
    {
        public string Name;
        public string Info;
        public bool Active;
        public bool Party;
        public bool Down;
        /// <summary>For a hero: whether the computer runs it, and how to switch (Brief 09 P7). Null Toggle: no switch.</summary>
        public bool Computer;
        public Action Toggle;
        /// <summary>Clicking the name acts with this hero now (Brief 09 §6). Null: not clickable.</summary>
        public Action Select;
        /// <summary>The creature's statistics, shown while the pointer is over its row.</summary>
        public Func<string> Details;
    }

    /// <summary>
    /// The combat screen's panels, built in code with UI Toolkit (Brief 06 §3.2, §3.4, §3.7): turn order, action bar,
    /// prompts, hint line, combat log, nameplates and floating numbers. It shows what it is given and reports clicks;
    /// it knows nothing about the rules.
    /// </summary>
    public sealed class CombatHud
    {
        private static readonly Color Panel = new Color(0.08f, 0.09f, 0.12f, 0.88f);
        private static readonly Color Text = new Color(0.92f, 0.92f, 0.9f);
        private static readonly Color Muted = new Color(0.65f, 0.67f, 0.7f);
        private static readonly Color Accent = new Color(1f, 0.82f, 0.3f);

        private VisualElement _root;
        private VisualElement _order;
        private Label _orderInfo;
        private Func<string> _hovered;
        private VisualElement _bar;
        private Label _barTitle;
        private Label _barInfo;
        private Label _hint;
        private VisualElement _prompt;
        private Label _promptText;
        private VisualElement _promptButtons;
        private ScrollView _log;
        private VisualElement _overlay;
        private VisualElement _banner;
        private Label _bannerText;
        private readonly Dictionary<object, Label> _plates = new Dictionary<object, Label>();
        private readonly List<(Label label, float born, Vector2 at)> _floaters = new List<(Label, float, Vector2)>();
        private int _logCount;

        public Toggle GridToggle { get; private set; }
        public Toggle ManualMonstersToggle { get; private set; }
        public Toggle RevealToggle { get; private set; }
        public Toggle FudgeToggle { get; private set; }
        /// <summary>Whether the player answers each kind of reaction for their heroes; off: the computer decides.</summary>
        public Toggle OpportunityToggle { get; private set; }
        public Toggle InterruptToggle { get; private set; }
        public Toggle ReactionToggle { get; private set; }
        public Action Restart;
        public Action Quit;
        public Action ChangeHero;
        /// <summary>Back to the main menu (unsaved progress is lost).</summary>
        public Action MainMenu;
        private VisualElement _menu;

        /// <summary>Whether the Esc menu is showing; the board ignores clicks while it is.</summary>
        public bool MenuOpen => _menu != null && _menu.style.display == DisplayStyle.Flex;

        public void Build(VisualElement root)
        {
            _root = root;
            Stretch(root);
            root.pickingMode = PickingMode.Ignore;

            _overlay = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(_overlay);
            root.Add(_overlay);

            // Turn order, top left.
            _order = Box(root, 12, null, null, 12, 260);
            _order.Add(Title("Turn order"));
            // Statistics of the creature under the pointer, beside the turn order.
            _orderInfo = new Label { pickingMode = PickingMode.Ignore, enableRichText = true };
            _orderInfo.style.position = Position.Absolute;
            _orderInfo.style.top = 12;
            _orderInfo.style.left = 284;
            _orderInfo.style.width = 330;
            _orderInfo.style.whiteSpace = WhiteSpace.Normal;
            _orderInfo.style.color = Text;
            _orderInfo.style.fontSize = 13;
            _orderInfo.style.paddingLeft = _orderInfo.style.paddingRight = 10;
            _orderInfo.style.paddingTop = _orderInfo.style.paddingBottom = 8;
            _orderInfo.style.backgroundColor = new Color(0.14f, 0.15f, 0.2f, 0.96f);
            _orderInfo.style.display = DisplayStyle.None;
            root.Add(_orderInfo);

            // Settings, top right.
            var settings = Box(root, 12, null, 12, null, 0);
            settings.style.flexDirection = FlexDirection.Row;
            GridToggle = AddToggle(settings, "Grid (G)", true);
            RevealToggle = AddToggle(settings, "Reveal monster stats", false);
            ManualMonstersToggle = AddToggle(settings, "I control the monsters (test)", false);
            FudgeToggle = AddToggle(settings, "Choose dice (test)", false);
            settings.Add(new Button(() => SetMenu(true)) { text = "Menu (Esc)" });

            // Which reactions the player answers; the computer decides the rest.
            var reactions = Box(root, 52, null, 12, null, 0);
            reactions.style.flexDirection = FlexDirection.Row;
            reactions.Add(new Label("I handle:") { style = { color = Text, marginRight = 8, unityTextAlign = TextAnchor.MiddleLeft } });
            OpportunityToggle = AddToggle(reactions, "Opportunity attacks", true);
            InterruptToggle = AddToggle(reactions, "Interrupts", true);
            ReactionToggle = AddToggle(reactions, "Reactions", true);

            // Combat log, right.
            var logBox = Box(root, 96, 130, 12, null, 380);
            logBox.Add(Title("Combat log"));
            _log = new ScrollView(ScrollViewMode.Vertical);
            _log.style.flexGrow = 1;
            logBox.Add(_log);

            // Action bar, bottom.
            _bar = Box(root, null, 12, 12, 12, 0);
            _bar.style.right = 404;
            // Description of the button under the pointer (runtime panels draw no tooltips).
            _barInfo = new Label { pickingMode = PickingMode.Ignore };
            _barInfo.style.whiteSpace = WhiteSpace.Normal;
            _barInfo.style.color = new Color(0.92f, 0.92f, 0.9f);
            _barInfo.style.fontSize = 13;
            _barInfo.style.marginBottom = 6;
            _barInfo.style.paddingLeft = _barInfo.style.paddingRight = 8;
            _barInfo.style.paddingTop = _barInfo.style.paddingBottom = 6;
            _barInfo.style.backgroundColor = new Color(0.14f, 0.15f, 0.2f, 1f);
            _barInfo.style.display = DisplayStyle.None;
            _bar.Add(_barInfo);
            _barTitle = Title("");
            _bar.Add(_barTitle);
            var row = new VisualElement { name = "buttons" };
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            _bar.Add(row);

            _hint = new Label { pickingMode = PickingMode.Ignore };
            _hint.style.position = Position.Absolute;
            _hint.style.bottom = 120;
            _hint.style.left = 300;
            _hint.style.right = 420;
            _hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _hint.style.color = Accent;
            _hint.style.fontSize = 15;
            _hint.style.unityFontStyleAndWeight = FontStyle.Bold;
            root.Add(_hint);

            // Prompt, centre.
            _prompt = Box(root, 90, null, null, null, 460);
            _prompt.style.left = new Length(50, LengthUnit.Percent);
            _prompt.style.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            _promptText = new Label();
            _promptText.style.whiteSpace = WhiteSpace.Normal;
            _promptText.style.color = Text;
            _promptText.style.fontSize = 15;
            _promptText.style.marginBottom = 8;
            _prompt.Add(_promptText);
            _promptButtons = new VisualElement();
            _promptButtons.style.flexDirection = FlexDirection.Row;
            _promptButtons.style.justifyContent = Justify.Center;
            _promptButtons.style.flexWrap = Wrap.Wrap;
            _prompt.Add(_promptButtons);
            _prompt.style.display = DisplayStyle.None;

            // End banner.
            _banner = Box(root, null, null, null, null, 420);
            _banner.style.left = new Length(50, LengthUnit.Percent);
            _banner.style.top = new Length(40, LengthUnit.Percent);
            _banner.style.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            _bannerText = new Label();
            _bannerText.style.fontSize = 24;
            _bannerText.style.color = Accent;
            _bannerText.style.unityTextAlign = TextAnchor.MiddleCenter;
            _banner.Add(_bannerText);
            var again = new Button(() => Restart?.Invoke()) { text = "Play again" };
            again.style.marginTop = 10;
            _banner.Add(again);
            var change = new Button(() => ChangeHero?.Invoke()) { text = "Change hero or fight" };
            change.style.marginTop = 6;
            _banner.Add(change);
            var quit = new Button(() => Quit?.Invoke()) { text = "Quit" };
            quit.style.marginTop = 6;
            _banner.Add(quit);
            _banner.style.display = DisplayStyle.None;

            // Esc menu: a dimmed backdrop that swallows clicks, with Resume, Restart and Quit.
            _menu = new VisualElement();
            Stretch(_menu);
            _menu.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            _menu.style.alignItems = Align.Center;
            _menu.style.justifyContent = Justify.Center;
            var box = new VisualElement();
            box.style.backgroundColor = Panel;
            box.style.width = 280;
            box.style.paddingLeft = box.style.paddingRight = 16;
            box.style.paddingTop = box.style.paddingBottom = 14;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = 6;
            box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 6;
            var heading = Title("Paused");
            heading.style.unityTextAlign = TextAnchor.MiddleCenter;
            heading.style.fontSize = 18;
            box.Add(heading);
            foreach (var (label, action) in new (string, Action)[]
                     {
                         ("Resume", () => SetMenu(false)),
                         ("Restart fight", () => { SetMenu(false); Restart?.Invoke(); }),
                         ("Change hero or fight", () => { SetMenu(false); ChangeHero?.Invoke(); }),
                         ("Main menu (unsaved progress is lost)", () => { SetMenu(false); MainMenu?.Invoke(); }),
                         ("Quit", () => Quit?.Invoke()),
                     })
            {
                var b = new Button(action) { text = label };
                b.style.height = 34;
                b.style.marginTop = 8;
                box.Add(b);
            }
            _menu.Add(box);
            _menu.style.display = DisplayStyle.None;
            root.Add(_menu);
        }

        // ---- Layout helpers ----

        private static void Stretch(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0;
            e.style.right = 0;
            e.style.top = 0;
            e.style.bottom = 0;
        }

        private static VisualElement Box(VisualElement parent, float? top, float? bottom, float? right, float? left, float width)
        {
            var b = new VisualElement();
            b.style.position = Position.Absolute;
            if (top != null) b.style.top = top.Value;
            if (bottom != null) b.style.bottom = bottom.Value;
            if (right != null) b.style.right = right.Value;
            if (left != null) b.style.left = left.Value;
            if (width > 0) b.style.width = width;
            b.style.backgroundColor = Panel;
            b.style.paddingLeft = b.style.paddingRight = 10;
            b.style.paddingTop = b.style.paddingBottom = 8;
            b.style.borderTopLeftRadius = b.style.borderTopRightRadius = 6;
            b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = 6;
            parent.Add(b);
            return b;
        }

        private static Label Title(string text)
        {
            var l = new Label(text);
            l.style.color = Accent;
            l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.fontSize = 14;
            l.style.marginBottom = 4;
            return l;
        }

        private static Toggle AddToggle(VisualElement parent, string label, bool value)
        {
            var t = new Toggle(label) { value = value };
            t.style.marginRight = 12;
            t.labelElement.style.color = Text;
            t.labelElement.style.minWidth = 0;
            parent.Add(t);
            return t;
        }

        /// <summary>Whether a screen point (pixels, origin bottom left) is over a panel, so board clicks should be ignored.</summary>
        public bool IsPointerOverUi(Vector2 screen)
        {
            var panel = _root?.panel;
            if (panel == null) return false;
            var picked = panel.Pick(ScreenToPanel(screen));
            return picked != null && picked != _root && picked != _overlay;
        }

        /// <summary>
        /// Screen pixels (origin bottom left) to panel coordinates (origin top left). Done here rather than with
        /// RuntimePanelUtils because the panel draws into a texture with its own screen mapping (see CombatController).
        /// </summary>
        public Vector2 ScreenToPanel(Vector2 screen)
        {
            float width = _root?.panel?.visualTree.layout.width ?? 0f;
            float scale = width > 0 && Screen.width > 0 ? width / Screen.width : 1f;
            return new Vector2(screen.x, Screen.height - screen.y) * scale;
        }

        private Vector2 WorldToPanel(Vector3 world, Camera cam) => ScreenToPanel(cam.WorldToScreenPoint(world));

        // ---- Content ----

        private string _orderShown;

        public void SetTurnOrder(IEnumerable<HudCreature> rows)
        {
            var list = rows.ToList();
            // Rebuilt only when something changed, so its buttons survive between frames and can be clicked.
            string key = string.Join("|", list.Select(r => $"{r.Name};{r.Info};{r.Active};{r.Down};{r.Computer};{r.Toggle != null};{r.Select != null}"));
            if (key == _orderShown) return;
            _orderShown = key;
            _orderInfo.style.display = DisplayStyle.None;
            _hovered = null;
            while (_order.childCount > 1) _order.RemoveAt(1);
            foreach (var r in list)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                var l = new Label((r.Active ? "▶ " : "   ") + r.Name + (string.IsNullOrEmpty(r.Info) ? "" : "  " + r.Info));
                l.style.color = r.Down ? Muted : r.Party ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.62f, 0.55f);
                if (r.Active) l.style.unityFontStyleAndWeight = FontStyle.Bold;
                l.style.whiteSpace = WhiteSpace.Normal;
                l.style.flexShrink = 1;
                l.style.flexGrow = 1;
                if (r.Select != null)
                {
                    // A hero next in line: click the name to act with it now.
                    var select = r.Select;
                    l.text = "   " + r.Name + "  ▸ click to act" + (string.IsNullOrEmpty(r.Info) ? "" : "  " + r.Info);
                    l.style.color = Accent;
                    l.RegisterCallback<ClickEvent>(_ => select());
                    l.RegisterCallback<PointerEnterEvent>(_ => l.style.unityFontStyleAndWeight = FontStyle.Bold);
                    l.RegisterCallback<PointerLeaveEvent>(_ => l.style.unityFontStyleAndWeight = FontStyle.Normal);
                }
                row.Add(l);
                if (r.Details != null)
                {
                    var details = r.Details;
                    row.RegisterCallback<PointerEnterEvent>(_ => { _hovered = details; _orderInfo.text = details(); _orderInfo.style.display = DisplayStyle.Flex; });
                    row.RegisterCallback<PointerLeaveEvent>(_ => { _hovered = null; _orderInfo.style.display = DisplayStyle.None; });
                }
                if (r.Toggle != null)
                {
                    var toggle = r.Toggle;
                    var b = new Button(() => toggle()) { text = r.Computer ? "Computer" : "You" };
                    b.tooltip = r.Computer ? "The computer runs this hero. Click to take it back." : "You run this hero. Click to let the computer run it.";
                    b.style.fontSize = 10;
                    b.style.height = 18;
                    b.style.minWidth = 58;
                    b.style.marginLeft = 6;
                    if (r.Computer) b.style.color = Muted;
                    row.Add(b);
                }
                _order.Add(row);
            }
        }

        public void SetActionBar(string title, IEnumerable<HudButton> buttons)
        {
            _barTitle.text = title;
            _barInfo.style.display = DisplayStyle.None;
            var row = _bar.Q("buttons");
            row.Clear();
            int n = 0;
            foreach (var b in buttons)
            {
                var hb = b;
                var btn = new Button(() => { if (hb.Enabled) hb.OnClick?.Invoke(); })
                {
                    // The usage bar and the action tag say what the detail line used to, so a marked button shows just its name.
                    text = string.IsNullOrEmpty(b.Detail) || b.Usage != HudUsage.None || b.Action != null ? b.Label : $"{b.Label}\n<size=10>{b.Detail}</size>",
                };
                if (!string.IsNullOrEmpty(b.Tooltip))
                {
                    string tip = b.Tooltip;
                    btn.RegisterCallback<PointerEnterEvent>(_ => { _barInfo.text = tip; _barInfo.style.display = DisplayStyle.Flex; });
                    btn.RegisterCallback<PointerLeaveEvent>(_ => _barInfo.style.display = DisplayStyle.None);
                }
                Decorate(btn, b.Usage, b.Action);
                // Unavailable buttons stay hoverable so their description still shows; the click handler ignores them.
                if (!b.Enabled) { btn.style.opacity = 0.45f; btn.AddToClassList("hud-unavailable"); }
                btn.style.minWidth = 112; // wide enough for two-line names like "Melee Basic Attack"
                btn.style.minHeight = 46; // grows for a three-line name so the text stays clear of the usage bar
                btn.style.whiteSpace = WhiteSpace.Normal;
                if (b.Selected)
                {
                    btn.style.borderTopColor = btn.style.borderBottomColor = btn.style.borderLeftColor = btn.style.borderRightColor = Accent;
                    btn.style.borderTopWidth = btn.style.borderBottomWidth = btn.style.borderLeftWidth = btn.style.borderRightWidth = 2;
                }
                row.Add(btn);
                n++;
            }
            _bar.style.display = n > 0 || !string.IsNullOrEmpty(title) ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static readonly Color AtWillColor = new Color(0.2f, 0.72f, 0.3f);
        public static readonly Color EncounterColor = new Color(0.85f, 0.18f, 0.15f);
        public static readonly Color DailyColor = new Color(0.04f, 0.04f, 0.05f);

        /// <summary>
        /// A thin bar along the bottom for a power's usage (at-will green, encounter red, daily black), and a small tag in
        /// the top corner for the action it takes, colored by kind (Brief 10 F10).
        /// </summary>
        public static void Decorate(VisualElement button, HudUsage usage, string action)
        {
            button.style.overflow = Overflow.Hidden;
            if (usage != HudUsage.None)
            {
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.style.position = Position.Absolute;
                bar.style.left = 0;
                bar.style.right = 0;
                bar.style.bottom = 0;
                bar.style.height = 4;
                bar.style.backgroundColor = usage == HudUsage.AtWill ? AtWillColor : usage == HudUsage.Encounter ? EncounterColor : DailyColor;
                button.Add(bar);
                button.style.paddingBottom = 5;
            }
            if (string.IsNullOrEmpty(action)) return;
            string tag;
            Color color;
            switch (action)
            {
                case "Standard": tag = "STD"; color = new Color(0.95f, 0.7f, 0.15f); break;
                case "Move": tag = "MOVE"; color = new Color(0.25f, 0.55f, 0.95f); break;
                case "Move ×2": tag = "MOVE×2"; color = new Color(0.25f, 0.55f, 0.95f); break;
                case "Minor": tag = "MINOR"; color = new Color(0.6f, 0.4f, 0.85f); break;
                case "Free": tag = "FREE"; color = new Color(0.5f, 0.52f, 0.55f); break;
                case "Interrupt": tag = "INTERRUPT"; color = new Color(0.95f, 0.45f, 0.15f); break;
                case "Reaction": tag = "REACTION"; color = new Color(0.95f, 0.45f, 0.15f); break;
                case "Opportunity": tag = "OPPORTUNITY"; color = new Color(0.95f, 0.45f, 0.15f); break;
                default: tag = action.ToUpperInvariant(); color = new Color(0.5f, 0.52f, 0.55f); break;
            }
            var chip = new Label(tag) { pickingMode = PickingMode.Ignore };
            chip.style.position = Position.Absolute;
            chip.style.top = 0;
            chip.style.right = 0;
            chip.style.fontSize = 8;
            chip.style.unityFontStyleAndWeight = FontStyle.Bold;
            chip.style.color = Color.white;
            chip.style.backgroundColor = color;
            chip.style.paddingLeft = chip.style.paddingRight = 3;
            chip.style.paddingTop = chip.style.paddingBottom = 0;
            chip.style.marginTop = chip.style.marginRight = 0;
            chip.style.borderBottomLeftRadius = 3;
            button.Add(chip);
            button.style.paddingTop = 9;
        }

        public void SetHint(string text) => _hint.text = text ?? "";

        public void ShowPrompt(string text, params (string label, Action action)[] buttons)
        {
            _promptText.text = text;
            _promptButtons.Clear();
            foreach (var (label, action) in buttons)
            {
                var a = action;
                var b = new Button(() => a()) { text = label };
                b.style.minWidth = buttons.Length > 8 ? 38 : 90;
                _promptButtons.Add(b);
            }
            _prompt.style.display = DisplayStyle.Flex;
        }

        public void HidePrompt() => _prompt.style.display = DisplayStyle.None;

        public void AppendLog(string line)
        {
            var l = new Label(line);
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.color = line.StartsWith("Round ") ? Accent : Text;
            l.style.fontSize = 12;
            _log.Add(l);
            if (++_logCount > 400)
            {
                _log.RemoveAt(0);
                _logCount--;
            }
            _log.schedule.Execute(() => _log.scrollOffset = new Vector2(0, float.MaxValue));
        }

        public void ClearLog()
        {
            _log.Clear();
            _logCount = 0;
        }

        public void ShowBanner(string text)
        {
            _bannerText.text = text;
            _banner.style.display = DisplayStyle.Flex;
        }

        public void HideBanner() => _banner.style.display = DisplayStyle.None;

        public void SetMenu(bool open) => _menu.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;

        // ---- World-anchored labels ----

        public void Nameplate(object key, Vector3 world, Camera cam, string text, Color color, bool visible)
        {
            if (!_plates.TryGetValue(key, out var l))
            {
                l = new Label { pickingMode = PickingMode.Ignore };
                l.style.position = Position.Absolute;
                l.style.fontSize = 12;
                l.style.unityTextAlign = TextAnchor.MiddleCenter;
                l.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
                l.style.paddingLeft = l.style.paddingRight = 4;
                l.style.borderTopLeftRadius = l.style.borderTopRightRadius = 3;
                l.style.borderBottomLeftRadius = l.style.borderBottomRightRadius = 3;
                l.style.translate = new Translate(new Length(-50, LengthUnit.Percent), new Length(-100, LengthUnit.Percent));
                _overlay.Add(l);
                _plates[key] = l;
            }
            var p = WorldToPanel(world, cam);
            bool inFront = cam.WorldToViewportPoint(world).z > 0;
            l.style.display = visible && inFront ? DisplayStyle.Flex : DisplayStyle.None;
            l.text = text;
            l.style.color = color;
            l.style.left = p.x;
            l.style.top = p.y;
        }

        public void ClearNameplates()
        {
            foreach (var l in _plates.Values) l.RemoveFromHierarchy();
            _plates.Clear();
        }

        public void Float(Vector3 world, Camera cam, string text, Color color)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.position = Position.Absolute;
            l.style.fontSize = 20;
            l.style.unityFontStyleAndWeight = FontStyle.Bold;
            l.style.color = color;
            l.style.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            _overlay.Add(l);
            var p = WorldToPanel(world, cam);
            _floaters.Add((l, Time.unscaledTime, p));
        }

        public void Tick()
        {
            // The hint line sits just above the action bar, however many rows of buttons it has.
            float barTop = _bar.resolvedStyle.display == DisplayStyle.Flex && !float.IsNaN(_bar.layout.height) ? _bar.layout.height + 12 : 0;
            _hint.style.bottom = Mathf.Max(120, barTop + 8);
            if (_hovered != null && _orderInfo.style.display == DisplayStyle.Flex) _orderInfo.text = _hovered();
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var (l, born, at) = _floaters[i];
                float age = Time.unscaledTime - born;
                if (age > 1.4f)
                {
                    l.RemoveFromHierarchy();
                    _floaters.RemoveAt(i);
                    continue;
                }
                l.style.left = at.x;
                l.style.top = at.y - age * 40f;
                l.style.opacity = 1f - age / 1.4f;
            }
        }
    }
}
