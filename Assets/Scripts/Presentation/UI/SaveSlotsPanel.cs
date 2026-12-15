using System;
using DnD4e.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.UI
{
    /// <summary>
    /// A small panel listing the save slots (the autosave and three manual ones). In the game it offers Save and Load; on the hero
    /// screen only Load. A slot that can't be read shows why and can still be overwritten.
    /// </summary>
    public sealed class SaveSlotsPanel
    {
        private VisualElement _panel;
        private string _message;

        public bool IsOpen => _panel != null;

        /// <param name="save">Called with a manual slot number to save into, or null when the game can't be saved here.</param>
        /// <param name="load">Called with the slot number to load.</param>
        public void Show(VisualElement parent, Action<int> save, Action<int> load, Action closed = null, string cannotSaveBecause = null)
        {
            Hide();
            _message = cannotSaveBecause != null ? "Can't save now: " + cannotSaveBecause + "." : null;
            _panel = new VisualElement();
            var p = _panel.style;
            p.position = Position.Absolute;
            p.top = new Length(15, LengthUnit.Percent);
            p.left = new Length(50, LengthUnit.Percent);
            p.translate = new Translate(new Length(-50, LengthUnit.Percent), 0);
            p.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.97f);
            p.paddingLeft = p.paddingRight = 16;
            p.paddingTop = p.paddingBottom = 12;
            p.minWidth = 520;
            parent.Add(_panel);
            Build(save, load, closed, cannotSaveBecause == null);
        }

        private void Build(Action<int> save, Action<int> load, Action closed, bool canSave)
        {
            _panel.Clear();
            _panel.Add(Ui.Heading(save != null ? "Save or load" : "Load a game", 16));
            if (_message != null) _panel.Add(Ui.Line(_message, Ui.Bad, 12));
            foreach (var slot in GameSaveStore.List())
            {
                var info = slot;
                var row = Ui.Wrap();
                row.style.alignItems = Align.Center;
                string name = info.Slot == GameSaveStore.AutosaveSlot ? "Autosave" : $"Slot {info.Slot}";
                var label = Ui.Line($"{name}: {info.Text}", info.Damaged ? Ui.Bad : Ui.Text, 13);
                label.style.minWidth = 300;
                label.style.flexShrink = 1;
                row.Add(label);
                if (save != null && info.Slot != GameSaveStore.AutosaveSlot)
                    row.Add(Ui.Choice(info.HasSave ? "Overwrite" : "Save", false, canSave, () =>
                    {
                        save(info.Slot);
                        Build(save, load, closed, canSave);
                    }));
                row.Add(Ui.Choice("Load", false, info.HasSave && !info.Damaged, () => { Hide(); load(info.Slot); }));
                _panel.Add(row);
            }
            _panel.Add(Ui.Choice("Close", false, true, () => { Hide(); closed?.Invoke(); }));
        }

        public void Hide()
        {
            _panel?.RemoveFromHierarchy();
            _panel = null;
        }
    }
}
