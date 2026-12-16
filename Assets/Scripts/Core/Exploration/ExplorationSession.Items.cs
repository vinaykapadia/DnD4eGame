using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;

namespace DnD4e.Core.Exploration
{
    /// <summary>The party's gold and magic items between fights: treasure, wearing items, and the shop.</summary>
    public sealed partial class ExplorationSession
    {
        /// <summary>The party's gold and unworn items.</summary>
        public PartyInventory Inventory { get; private set; }

        /// <summary>Why nothing can be bought, sold or changed now, or null.</summary>
        public string WhyCannotTrade() =>
            State == ExplorationState.Combat || PendingFight != null ? "not while fighting"
            : State == ExplorationState.Defeated ? "the party has fallen"
            : null;

        /// <summary>
        /// What the shop sells: every common item at each level up to 10, at its market price (common items "can be made and
        /// bought like mundane gear"; 02_magic_item_rules.md "Magic Items (RC pp. 275–277)").
        /// </summary>
        public IEnumerable<MagicItem> ShopStock() => _library.Items.Where(d => d.Rarity == ItemRarity.Common)
            .SelectMany(d => MagicItem.Versions(d, _library));

        public string Buy(string key)
        {
            if (WhyCannotTrade() is string why) return why;
            var item = MagicItem.Parse(key, _library);
            if (item == null) return "unknown item";
            if (item.Rarity != ItemRarity.Common) return "the shop doesn't sell it";
            if (Inventory.Gold < item.Price) return $"it costs {item.Price} gp; the party has {Inventory.Gold} gp";
            Inventory.Gold -= item.Price;
            Inventory.Stash.Add(item.Key);
            Say($"The party buys {item.Name} for {item.Price} gp ({Inventory.Gold} gp left).");
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>Sells an unworn item for its share of the price (<see cref="MagicItem.SalePrice"/>).</summary>
        public string Sell(string key)
        {
            if (WhyCannotTrade() is string why) return why;
            var item = MagicItem.Parse(key, _library);
            if (item == null || !Inventory.Stash.Remove(key)) return "the party doesn't have it";
            Inventory.Gold += item.SalePrice;
            Say($"The party sells {item.Name} for {item.SalePrice} gp ({Inventory.Gold} gp now).");
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>Why this hero can't wear the item in that slot now, or null.</summary>
        public string WhyCannotEquip(PartyMember member, MagicItem item, string slot)
        {
            if (WhyCannotTrade() is string why) return why;
            if (member.IsDead) return "the hero is dead";
            return ItemSlots.WhyCannot(member.Sheet, item, slot);
        }

        /// <summary>Puts an item from the stash on a hero; what was in that slot goes back to the stash.</summary>
        public string Equip(PartyMember member, string key, string slot)
        {
            var item = MagicItem.Parse(key, _library);
            if (WhyCannotEquip(member, item, slot) is string why) return why;
            if (!Inventory.Stash.Remove(key)) return "the party doesn't have it";
            var build = member.Build.Copy();
            if (build.Magic.TryGetValue(slot, out var old)) Inventory.Stash.Add(old);
            build.Magic[slot] = item.Key;
            Wear(member, build);
            Say($"{member.Creature.Id} now uses {item.Name}.");
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>Takes a hero's magic item off; the mundane gear of that slot comes back.</summary>
        public string Unequip(PartyMember member, string slot)
        {
            if (WhyCannotTrade() is string why) return why;
            if (!member.Build.Magic.TryGetValue(slot, out var key)) return "nothing is worn there";
            var build = member.Build.Copy();
            build.Magic.Remove(slot);
            Inventory.Stash.Add(key);
            Wear(member, build);
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>Hands a potion from the stash to a hero.</summary>
        public string GivePotion(PartyMember member, string key)
        {
            if (WhyCannotTrade() is string why) return why;
            if (member.IsDead) return "the hero is dead";
            if (MagicItem.Parse(key, _library)?.Category != ItemCategory.Potion || !Inventory.Stash.Remove(key)) return "the party doesn't have it";
            var build = member.Build.Copy();
            build.Potions++;
            Wear(member, build);
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>Puts one of a hero's potions back in the stash.</summary>
        public string TakePotion(PartyMember member)
        {
            if (WhyCannotTrade() is string why) return why;
            var potion = _library.Items.FirstOrDefault(d => d.Category == ItemCategory.Potion);
            if (member.Build.Potions < 1 || potion == null) return "no potion to take";
            var build = member.Build.Copy();
            build.Potions--;
            Inventory.Stash.Add($"{potion.Id}@{potion.Level}");
            Wear(member, build);
            Inventory.NotifyChanged();
            return null;
        }

        /// <summary>The keys of what a hero carries: the items worn and one per potion.</summary>
        public IEnumerable<string> ItemsOn(PartyMember member)
        {
            var potion = _library.Items.FirstOrDefault(d => d.Category == ItemCategory.Potion);
            return member.Build.Magic.Values.Concat(Enumerable.Repeat(potion == null ? null : $"{potion.Id}@{potion.Level}", member.Build.Potions))
                .Where(k => k != null);
        }

        private void Wear(PartyMember member, CharacterBuild build)
        {
            var before = member.Build;
            member.Build = build;
            member.Sheet = CharacterSheet.Compute(build, _library);
            HeroFactory.ChangeGear(member.Creature, before, build, _library);
        }

        /// <summary>
        /// After a fight: potions drunk are gone from the builds, a hero's magic weapon left on the floor goes back in the
        /// pack, and, if the party won a new encounter, treasure is rolled.
        /// </summary>
        private void SettleItems(Fight fight, bool treasure)
        {
            foreach (var m in Party) m.Build.Potions = m.Creature.Potions;
            foreach (var item in Grid.Items.Where(i => i.Weapon.Magic != null).ToList())
            {
                var owner = Party.FirstOrDefault(m => !m.IsDead && m.Build.Magic.ContainsValue(item.Weapon.SaveKey));
                if (owner == null) continue;
                Grid.Items.Remove(item);
                owner.Creature.Stowed.Add(item.Weapon);
                Say($"{owner.Creature.Id} takes back {item.Weapon.Magic.Name}.");
            }
            if (treasure)
                foreach (var hoard in Treasure.AfterFight(Party.Select(p => p.Sheet).ToList(), PartyLevel, _library, _random))
                    Take(hoard);
            Inventory.NotifyChanged();
        }

        private void Take(TreasureHoard hoard)
        {
            var found = new List<string>();
            if (hoard.Gold > 0) found.Add($"{hoard.Gold} gp");
            if (hoard.Item != null) found.Add($"{hoard.Item.Name} (level {hoard.Item.Level})");
            if (found.Count == 0) return;
            Inventory.Gold += hoard.Gold;
            if (hoard.Item != null) Inventory.Stash.Add(hoard.Item.Key);
            Say($"Treasure: {string.Join(" and ", found)}.");
        }
    }
}
