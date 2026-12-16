using System;
using DnD4e.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.UI
{
    /// <summary>
    /// The first screen: Continue (the newest save), New Game (pick or make a party, then begin the first level), Load Game
    /// (the save slots), Party and heroes (create, edit, level and arrange heroes without starting), Sandbox fights (test
    /// encounters) and Quit.
    /// </summary>
    public sealed class MainMenuScreen
    {
        /// <summary>Called with the slot to load: Continue passes the newest save, Load Game the chosen slot.</summary>
        public Action<int> LoadGame;
        public Action NewGame;
        public Action Party;
        public Action Sandbox;
        public Action Quit;

        private VisualElement _root;
        private readonly SaveSlotsPanel _slots = new SaveSlotsPanel();

        public bool IsOpen => _root != null;

        public void Show(VisualElement parent)
        {
            Hide();
            _root = Ui.FullScreen();
            _root.style.flexDirection = FlexDirection.Column;
            _root.style.alignItems = Align.Center;
            _root.style.justifyContent = Justify.Center;
            parent.Add(_root);
            Build(parent);
        }

        private void Build(VisualElement parent)
        {
            _root.Clear();
            var title = Ui.Heading("Dungeons & Dragons 4th Edition", 30);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            _root.Add(title);
            var sub = Ui.Line("A party adventure of exploration and tactical combat", Ui.Muted, 14);
            sub.style.marginBottom = 28;
            _root.Add(sub);

            var latest = GameSaveStore.Latest();
            int any = 0;
            foreach (var s in GameSaveStore.List()) if (s.HasSave && !s.Damaged) any++;

            if (latest != null)
            {
                string name = latest.Slot == GameSaveStore.AutosaveSlot ? "Autosave" : $"Slot {latest.Slot}";
                Add(Ui.Choice("Continue", false, true, () => LoadGame?.Invoke(latest.Slot), $"{name}: {latest.Text}"));
                _root.Add(SmallNote($"{name}: {latest.Text}"));
            }
            Add(Ui.Choice("New Game", false, true, () => NewGame?.Invoke(), "Choose a party, then begin the first level."));
            Add(Ui.Choice("Load Game", false, any > 0, () => _slots.Show(parent, null, slot => LoadGame?.Invoke(slot)),
                any > 0 ? "Pick a save slot." : "No saved games yet."));
            Add(Ui.Choice("Party and heroes", false, true, () => Party?.Invoke(), "Create, edit, level up and arrange heroes."));
            Add(Ui.Choice("Sandbox fights", false, true, () => Sandbox?.Invoke(), "Test encounters without exploring."));
            Add(Ui.Choice("Quit", false, true, () => Quit?.Invoke()));
        }

        private void Add(Button b)
        {
            b.style.width = 280;
            b.style.height = 38;
            b.style.marginTop = 6;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            _root.Add(b);
        }

        private static Label SmallNote(string text)
        {
            var l = Ui.Line(text, Ui.Muted, 11);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.maxWidth = 420;
            return l;
        }

        public void Hide()
        {
            _slots.Hide();
            _root?.RemoveFromHierarchy();
            _root = null;
        }
    }
}
