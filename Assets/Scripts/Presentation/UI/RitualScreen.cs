using System;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.UI
{
    /// <summary>
    /// Rituals out of combat: each hero's ritual book, the party's scrolls, and what can be bought. All rules come from
    /// <see cref="ExplorationSession"/>; this only offers them.
    /// </summary>
    public sealed class RitualScreen
    {
        private ContentLibrary _lib;
        private ExplorationSession _session;
        private Action _closed;
        private VisualElement _root;
        private ScrollView _heroes;
        private ScrollView _book;
        private ScrollView _buy;
        private Label _about;
        private Label _message;
        private int _hero;
        /// <summary>The ritual whose targets are shown: "book:id" or "scroll:id".</summary>
        private string _open;

        public bool Visible => _root != null && _root.parent != null;

        public void Show(VisualElement parent, ContentLibrary lib, ExplorationSession session, Action closed)
        {
            Hide();
            _lib = lib;
            _session = session;
            _closed = closed;
            _hero = Math.Min(_hero, session.Party.Count - 1);
            _open = null;
            _root = Ui.FullScreen();
            _heroes = (ScrollView)Ui.Column(260, scroll: true);
            _book = (ScrollView)Ui.Column(0, scroll: true);
            _buy = (ScrollView)Ui.Column(460, scroll: true);
            _root.Add(_heroes);
            _root.Add(_book);
            _root.Add(_buy);
            _about = Ui.Line("Point at a button to read about the ritual.", Ui.Muted, 12);
            _message = Ui.Line("", Ui.Muted, 12);
            Ui.Describe = text => { _about.text = text; _about.style.color = Ui.Text; };
            parent.Add(_root);
            Refresh();
        }

        public void Hide() => _root?.RemoveFromHierarchy();

        private void Close()
        {
            Hide();
            _closed?.Invoke();
        }

        /// <summary>Runs an action, then shows why it failed or what happened.</summary>
        private void Do(Func<string> action)
        {
            int before = _session.Log.Count;
            var why = action();
            _message.text = why != null ? "Can't: " + why + "." : string.Join("\n", _session.Log.Skip(before));
            _message.style.color = why != null ? Ui.Bad : Ui.Good;
            _open = null;
            Refresh();
        }

        private void Refresh()
        {
            var party = _session.Party;
            var member = party[_hero];
            var inventory = _session.Inventory;

            _heroes.Clear();
            _heroes.Add(Ui.Heading($"{inventory.Gold} gp · {inventory.Residuum} gp residuum", 18));
            _heroes.Add(Ui.Line("Who performs it:", Ui.Muted, 12));
            for (int i = 0; i < party.Count; i++)
            {
                int k = i;
                var m = party[i];
                _heroes.Add(Ui.Choice($"{m.Creature.Id} ({m.Sheet.Class.Name} {m.Level})" + (m.IsDead ? " — dead" : ""), i == _hero, true,
                    () => { _hero = k; _open = null; _message.text = ""; Refresh(); }));
            }
            var close = Ui.Choice("Close", false, true, Close);
            close.style.marginTop = 12;
            _heroes.Add(close);
            _heroes.Add(_message);
            _heroes.Add(Ui.Heading("About", 14));
            _heroes.Add(_about);

            DrawBook(member);
            DrawBuy(member);
        }

        private static string Describe(RitualDefinition r) =>
            $"{r.Name} — level {r.Level} {r.Category.ToLowerInvariant()}, {Time(r.Minutes)}, "
            + (r.ComponentGp > 0 ? $"{r.ComponentGp} gp of components. " : "") + string.Join(" ", r.Text)
            + (r.Note != null ? " " + r.Note : "");

        private static string Time(int minutes) => minutes >= 60 ? $"{minutes / 60} h" : $"{minutes} min";

        private void DrawBook(PartyMember member)
        {
            _book.Clear();
            _book.Add(Ui.Heading($"{member.Creature.Id}'s ritual book", 18));
            if (!_session.IsRitualCaster(member))
                _book.Add(Ui.Line("No Ritual Caster feat. Anyone can still use a scroll.", Ui.Muted, 12));
            var known = _session.RitualBook(member).ToList();
            if (known.Count == 0 && _session.IsRitualCaster(member))
                _book.Add(Ui.Line("The book is empty. Add rituals on the right.", Ui.Muted, 12));
            foreach (var r in known) DrawRitual(member, r, scroll: false, count: 1);

            _book.Add(Ui.Heading("Scrolls", 18));
            var scrolls = _session.Inventory.Scrolls.GroupBy(s => s).ToList();
            if (scrolls.Count == 0) _book.Add(Ui.Line("None.", Ui.Muted, 12));
            foreach (var g in scrolls) DrawRitual(member, _lib.Ritual(g.Key), scroll: true, count: g.Count());

            var until = member.Understands.Where(kv => kv.Value > _session.Clock.Seconds).ToList();
            if (until.Count > 0)
                _book.Add(Ui.Line("Understands: " + string.Join(", ", until.Select(kv => $"{kv.Key} until {GameClock.Format(kv.Value)}")), Ui.Good, 12));
        }

        private void DrawRitual(PartyMember member, RitualDefinition r, bool scroll, int count)
        {
            string id = (scroll ? "scroll:" : "book:") + r.Id;
            var why = _session.WhyCannotPerform(member, r, scroll);
            _book.Add(Ui.Choice($"{r.Name}" + (count > 1 ? $" ×{count}" : "") + (why != null ? $" — {why}" : ""), _open == id, true,
                () => { _open = _open == id ? null : id; Refresh(); }, Describe(r)));
            if (_open != id) return;
            var row = Ui.Wrap();
            row.style.marginLeft = 16;
            var options = _session.RitualOptions(member, r, scroll);
            if (options.Count == 0) row.Add(Ui.Line("Nothing to use it on right now.", Ui.Muted, 12));
            foreach (var o in options)
            {
                var option = o;
                var label = o.Label + (o.Cost > 0 ? $" · {o.Cost} gp" : "") + (r.Surges > 0 ? " + a healing surge" : "");
                var b = Ui.Choice(label, false, o.Why == null, () => Do(() => _session.Perform(option)),
                    o.Why == null ? Describe(r) : $"{Describe(r)}\nCan't: {o.Why}.");
                b.SetEnabled(o.Why == null);
                row.Add(b);
            }
            _book.Add(row);
        }

        private void DrawBuy(PartyMember member)
        {
            _buy.Clear();
            _buy.Add(Ui.Heading("Add to the book or buy a scroll", 18));
            _buy.Add(Ui.Line("Copying into a book takes 8 hours. A scroll is used once, by anyone, in half the time.", Ui.Muted, 12));
            foreach (var r in _lib.Rituals)
            {
                var row = Ui.Wrap();
                row.Add(Ui.Hover(Ui.Line($"{r.Name} (level {r.Level})", Ui.Text, 13), Describe(r)));
                var why = _session.WhyCannotLearn(member, r);
                bool free = _session.IsFreeRitual(member, r);
                var learn = Ui.Choice(free ? "Take free" : $"Copy {r.PriceGp} gp", false, why == null, () => Do(() => _session.Learn(member, r.Id)),
                    why == null ? Describe(r) : $"{Describe(r)}\nCan't: {why}.");
                learn.SetEnabled(why == null);
                row.Add(learn);
                bool afford = _session.Inventory.Gold >= r.PriceGp;
                var scroll = Ui.Choice($"Scroll {r.PriceGp} gp", false, afford, () => Do(() => _session.BuyScroll(r.Id)), Describe(r));
                scroll.SetEnabled(afford);
                row.Add(scroll);
                _buy.Add(row);
            }
        }
    }
}
