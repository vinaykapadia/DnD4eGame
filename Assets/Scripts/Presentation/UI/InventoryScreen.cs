using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using UnityEngine;
using UnityEngine.UIElements;

namespace DnD4e.Presentation.UI
{
    /// <summary>
    /// The party's gear between fights: who wears what, the unworn items and gold, and the shop. All rules come from
    /// <see cref="ExplorationSession"/>; this only offers them.
    /// </summary>
    public sealed class InventoryScreen
    {
        private ContentLibrary _lib;
        private ExplorationSession _session;
        private Action _closed;
        private VisualElement _root;
        private ScrollView _heroes;
        private ScrollView _gear;
        private ScrollView _shop;
        private Label _about;
        private Label _message;
        private int _hero;
        private string _shopPick;

        public bool Visible => _root != null && _root.parent != null;

        public void Show(VisualElement parent, ContentLibrary lib, ExplorationSession session, Action closed)
        {
            Hide();
            _lib = lib;
            _session = session;
            _closed = closed;
            _hero = Math.Min(_hero, session.Party.Count - 1);
            _root = Ui.FullScreen();
            _heroes = (ScrollView)Ui.Column(260, scroll: true);
            _gear = (ScrollView)Ui.Column(0, scroll: true);
            _shop = (ScrollView)Ui.Column(460, scroll: true);
            _root.Add(_heroes);
            _root.Add(_gear);
            _root.Add(_shop);
            _about = Ui.Line("Point at a button to read about the item.", Ui.Muted, 12);
            _message = Ui.Line("", Ui.Bad, 12);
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

        private void Do(string why)
        {
            _message.text = why == null ? "" : "Can't: " + why + ".";
            Refresh();
        }

        private void Refresh()
        {
            var party = _session.Party;
            var member = party[_hero];
            var inventory = _session.Inventory;

            _heroes.Clear();
            _heroes.Add(Ui.Heading($"{inventory.Gold} gp", 20));
            for (int i = 0; i < party.Count; i++)
            {
                int k = i;
                var m = party[i];
                _heroes.Add(Ui.Choice($"{m.Creature.Id} ({m.Sheet.Class.Name} {m.Level})" + (m.IsDead ? " — dead" : ""), i == _hero, true,
                    () => { _hero = k; _message.text = ""; Refresh(); }));
            }
            var test = Ui.Choice("Gold +1,000 (test)", false, true, () => { inventory.Gold += 1000; inventory.NotifyChanged(); Refresh(); });
            test.style.marginTop = 12;
            _heroes.Add(test);
            var close = Ui.Choice("Close", false, true, Close);
            close.style.marginTop = 12;
            _heroes.Add(close);
            _heroes.Add(_message);
            _heroes.Add(Ui.Heading("About", 14));
            _heroes.Add(_about);

            DrawGear(member);
            DrawShop(member);
        }

        private void DrawGear(PartyMember member)
        {
            var sheet = member.Sheet;
            _gear.Clear();
            _gear.Add(Ui.Heading($"{member.Creature.Id} wears", 18));
            _gear.Add(Ui.Line($"AC {member.Creature.Defense(DefenseKind.AC)} · Fortitude {member.Creature.Defense(DefenseKind.Fortitude)}"
                              + $" · Reflex {member.Creature.Defense(DefenseKind.Reflex)} · Will {member.Creature.Defense(DefenseKind.Will)}", Ui.Muted, 12));
            foreach (var slot in ItemSlots.All)
            {
                var row = Ui.Wrap();
                if (member.Build.Magic.TryGetValue(slot, out var key) && MagicItem.Parse(key, _lib) is MagicItem item)
                {
                    row.Add(Ui.Hover(Ui.Line($"{ItemSlots.Name(slot)}: {item.Name}", Ui.Good, 13), item.Describe()));
                    var s = slot;
                    row.Add(Ui.Choice("Take off", false, true, () => Do(_session.Unequip(member, s)), item.Describe()));
                }
                else
                {
                    string plain = slot == ItemSlots.Main ? sheet.MainWeapon?.Name : slot == ItemSlots.OffHand ? sheet.OffHandWeapon?.Name ?? sheet.Shield?.Name
                        : slot == ItemSlots.Ranged ? sheet.RangedWeapon?.Name : slot == ItemSlots.Armor ? sheet.Armor?.Name
                        : slot == ItemSlots.Implement ? sheet.Implement?.Name : null;
                    row.Add(Ui.Line($"{ItemSlots.Name(slot)}: {plain ?? "—"}", Ui.Muted, 13));
                }
                _gear.Add(row);
            }
            var potions = Ui.Wrap();
            potions.Add(Ui.Line($"Potions of healing: {member.Build.Potions}", Ui.Text, 13));
            if (member.Build.Potions > 0) potions.Add(Ui.Choice("Put one back", false, true, () => Do(_session.TakePotion(member))));
            _gear.Add(potions);

            _gear.Add(Ui.Heading("Not worn", 18));
            var stash = _session.Inventory.Stash.GroupBy(k => k).ToList();
            if (stash.Count == 0) _gear.Add(Ui.Line("Nothing yet. Win fights or buy from the shop.", Ui.Muted, 12));
            foreach (var group in stash)
            {
                var key = group.Key;
                if (!(MagicItem.Parse(key, _lib) is MagicItem item)) continue;
                var row = Ui.Wrap();
                row.Add(Ui.Hover(Ui.Line($"{item.Name}" + (group.Count() > 1 ? $" ×{group.Count()}" : "") + $" (level {item.Level})", Ui.Text, 13), item.Describe()));
                if (item.Category == ItemCategory.Potion)
                    row.Add(Ui.Choice("Carry", false, !member.IsDead, () => Do(_session.GivePotion(member, key)), item.Describe()));
                else
                    foreach (var slot in ItemSlots.For(item))
                    {
                        var s = slot;
                        var why = _session.WhyCannotEquip(member, item, slot);
                        var b = Ui.Choice(ItemSlots.Name(slot), false, why == null, () => Do(_session.Equip(member, key, s)),
                            why == null ? item.Describe() : $"{item.Describe()}\nCan't: {why}.");
                        b.SetEnabled(why == null);
                        row.Add(b);
                    }
                row.Add(Ui.Choice($"Sell {item.SalePrice} gp", false, true, () => Do(_session.Sell(key))));
                _gear.Add(row);
            }
        }

        private void DrawShop(PartyMember member)
        {
            _shop.Clear();
            _shop.Add(Ui.Heading("Shop", 18));
            _shop.Add(Ui.Line($"Common items. Choose one to see what {member.Creature.Id} can use.", Ui.Muted, 12));
            foreach (var group in _session.ShopStock().GroupBy(i => (i.Id, i.Level)).OrderBy(g => g.First().Category).ThenBy(g => g.Key.Id).ThenBy(g => g.Key.Level))
            {
                var first = group.First();
                string pick = $"{group.Key.Id}@{group.Key.Level}";
                _shop.Add(Ui.Choice((first.Category == ItemCategory.Potion ? "" : $"+{first.Enhancement} ") + $"{first.Definition.Name} · {first.Price} gp", _shopPick == pick, true,
                    () => { _shopPick = _shopPick == pick ? null : pick; Refresh(); }, first.Describe()));
                if (_shopPick != pick) continue;
                var row = Ui.Wrap();
                row.style.marginLeft = 16;
                var usable = group.Where(i => i.Category == ItemCategory.Potion || ItemSlots.For(i).Any(s => ItemSlots.WhyCannot(member.Sheet, i, s) == null)
                                              || (i.BaseWeapon != null && member.Sheet.IsProficientWith(i.BaseWeapon))).ToList();
                if (usable.Count == 0) row.Add(Ui.Line($"{member.Creature.Id} can't use any of these.", Ui.Muted, 12));
                foreach (var item in usable)
                {
                    var key = item.Key;
                    var label = item.BaseWeapon?.Name ?? item.BaseArmor?.Name ?? "Buy";
                    bool afford = _session.Inventory.Gold >= item.Price;
                    var b = Ui.Choice(label, false, afford, () => Do(_session.Buy(key)), item.Describe());
                    b.SetEnabled(afford);
                    row.Add(b);
                }
                _shop.Add(row);
            }
        }
    }
}
