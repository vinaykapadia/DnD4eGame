using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    // Magic items (levels 1–10). Ref: 06_equipment_and_magic_items/02_magic_item_rules.md "Magic Items (RC pp. 275–277)",
    // "Magic Item Categories (RC pp. 281–284)".

    public enum ItemCategory
    {
        Weapon,
        Armor,
        Implement,
        Neck,
        Potion,
    }

    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
    }

    /// <summary>Which weapons a magic weapon entry can be ("Any", "Any melee", "Any ranged").</summary>
    public enum WeaponReach
    {
        Any,
        Melee,
        Ranged,
    }

    /// <summary>A resistance a worn item gives: <see cref="Amount"/>, plus the enhancement bonus times <see cref="PerEnhancement"/>.</summary>
    public sealed class ItemResist
    {
        public DamageTypes Type { get; set; }
        public int Amount { get; set; }
        public int PerEnhancement { get; set; }
    }

    /// <summary>A daily power used on a hit with the item ("Power (Daily): Free Action. Use this power when you hit").</summary>
    public sealed class ItemOnHit
    {
        public List<EffectStep> Steps { get; set; } = new List<EffectStep>();
        /// <summary>Lightning weapon: the steps also hit each enemy within this many squares of the target.</summary>
        public int SplashWithin { get; set; }
    }

    /// <summary>One magic item entry. Versions are every five levels from <see cref="Level"/> up to <see cref="MaxLevel"/>.</summary>
    public sealed class MagicItemDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public ItemCategory Category { get; set; }
        public ItemRarity Rarity { get; set; }
        public int Level { get; set; }
        public int MaxLevel { get; set; } = 10;
        /// <summary>A fixed price (potions); otherwise the price of the item's level.</summary>
        public int? PriceGp { get; set; }
        /// <summary>Weapons: which may be enchanted.</summary>
        public WeaponReach Weapons { get; set; }
        /// <summary>Weapons: only these groups; empty for any.</summary>
        public List<string> WeaponGroups { get; set; } = new List<string>();
        /// <summary>Armor: only these kinds; empty for any.</summary>
        public List<string> ArmorKinds { get; set; } = new List<string>();
        /// <summary>Implements: the implement id (holy-symbol, orb, rod, staff, wand).</summary>
        public string Implement { get; set; }
        /// <summary>The critical die: the item deals one per point of enhancement on a critical hit.</summary>
        public int CriticalDie { get; set; } = 6;
        /// <summary>The type of the critical damage; none means the attack's own.</summary>
        public DamageTypes CriticalTypes { get; set; }
        public List<ItemResist> Resists { get; set; } = new List<ItemResist>();
        /// <summary>Skills that get an item bonus equal to the enhancement bonus.</summary>
        public List<string> Skills { get; set; } = new List<string>();
        /// <summary>The id of the item's activated power, or null.</summary>
        public string Power { get; set; }
        public ItemOnHit OnHit { get; set; }
        /// <summary>Defensive weapon: enhancement as an item bonus to all defenses on second wind or total defense.</summary>
        public bool DefensiveStance { get; set; }
        /// <summary>Veteran's armor: item bonus to attacks and all defenses after spending an action point.</summary>
        public int ActionPointBonus { get; set; }
        /// <summary>Lifedrinker: temporary hit points on dropping an enemy with a melee attack.</summary>
        public int KillTemporaryHitPoints { get; set; }
        /// <summary>The rules text shown to the player.</summary>
        public List<string> Text { get; set; } = new List<string>();
        /// <summary>Parts of the printed item the game doesn't carry out.</summary>
        public string Note { get; set; }
        public SourceRef Source { get; set; }
    }

    /// <summary>
    /// One actual item: an entry at one of its levels, on a base weapon or armor where it needs one. Written as
    /// "id@level" or "id@level:base" in saves.
    /// </summary>
    public sealed class MagicItem
    {
        /// <summary>
        /// Market price by item level. Ref: 06_equipment_and_magic_items/02_magic_item_rules.md "Magic Items Rules (HOFK pp.
        /// 338-344)" (the value tables of the common items give every level from 1 to 10).
        /// </summary>
        private static readonly int[] PriceByLevel = { 360, 520, 680, 840, 1000, 1800, 2600, 3400, 4200, 5000 };

        public MagicItemDefinition Definition { get; }
        public int Level { get; }
        public WeaponDefinition BaseWeapon { get; }
        public ArmorDefinition BaseArmor { get; }

        private MagicItem(MagicItemDefinition def, int level, WeaponDefinition weapon, ArmorDefinition armor)
        {
            Definition = def;
            Level = level;
            BaseWeapon = weapon;
            BaseArmor = armor;
        }

        public string Id => Definition.Id;
        public ItemCategory Category => Definition.Category;
        public ItemRarity Rarity => Definition.Rarity;
        /// <summary>+1 at levels 1–5, +2 at 6–10 ("Enhancement Bonus by Item Level (HOFL p. 341)"); potions have none.</summary>
        public int Enhancement => Category == ItemCategory.Potion ? 0 : (Level - 1) / 5 + 1;
        public int Price => Definition.PriceGp ?? PriceByLevel[Math.Min(Math.Max(Level, 1), PriceByLevel.Length) - 1];
        public string Key => $"{Id}@{Level}" + (BaseWeapon != null ? ":" + BaseWeapon.Id : BaseArmor != null ? ":" + BaseArmor.Id : "");
        /// <summary>The power-use record of the item's on-hit daily power.</summary>
        public string OnHitId => "item:" + Key;

        /// <summary>
        /// What a seller gets: rare items their full price, uncommon half, common a fifth. Ref: 02_magic_item_rules.md
        /// "Rarity and Selling Magic Items (MME p. 5)".
        /// </summary>
        public int SalePrice => Rarity == ItemRarity.Rare ? Price : Rarity == ItemRarity.Uncommon ? Price / 2 : Price / 5;

        public string Name
        {
            get
            {
                if (Category == ItemCategory.Potion) return Definition.Name;
                string plus = $"+{Enhancement} ";
                string name = Definition.Name;
                if (BaseWeapon != null) return plus + name.Replace("Weapon", BaseWeapon.Name);
                if (BaseArmor != null) return plus + name + $" ({BaseArmor.Name})";
                return plus + name;
            }
        }

        public static IEnumerable<int> LevelsOf(MagicItemDefinition d)
        {
            for (int level = d.Level; level <= d.MaxLevel; level += 5) yield return level;
        }

        /// <summary>Whether this base weapon can carry the enchantment.</summary>
        public static bool Fits(MagicItemDefinition d, WeaponDefinition w) =>
            d.Category == ItemCategory.Weapon && w != null && w.PriceGp != null && w.Category != WeaponCategory.Improvised
            && (d.Weapons != WeaponReach.Melee || !w.Ranged) && (d.Weapons != WeaponReach.Ranged || w.Ranged || w.NormalRange != null)
            && (d.WeaponGroups.Count == 0 || w.Groups.Any(g => d.WeaponGroups.Contains(g, StringComparer.OrdinalIgnoreCase)));

        /// <summary>Whether this base armor can carry the enchantment (masterwork armor is out: it starts above level 10).</summary>
        public static bool Fits(MagicItemDefinition d, ArmorDefinition a) =>
            d.Category == ItemCategory.Armor && a != null && a.PriceGp != null
            && (d.ArmorKinds.Count == 0 || d.ArmorKinds.Contains(a.Kind, StringComparer.OrdinalIgnoreCase));

        /// <summary>The item for a saved key, or null if the content no longer has it.</summary>
        public static MagicItem Parse(string key, ContentLibrary lib)
        {
            if (string.IsNullOrEmpty(key)) return null;
            int at = key.IndexOf('@');
            if (at <= 0) return null;
            int colon = key.IndexOf(':', at);
            var def = lib.TryItem(key.Substring(0, at));
            if (def == null || !int.TryParse(colon < 0 ? key.Substring(at + 1) : key.Substring(at + 1, colon - at - 1), out var level)
                || !LevelsOf(def).Contains(level))
                return null;
            string baseId = colon < 0 ? null : key.Substring(colon + 1);
            var weapon = def.Category == ItemCategory.Weapon ? lib.TryWeapon(baseId) : null;
            var armor = def.Category == ItemCategory.Armor ? lib.TryArmor(baseId) : null;
            if (def.Category == ItemCategory.Weapon && !Fits(def, weapon)) return null;
            if (def.Category == ItemCategory.Armor && !Fits(def, armor)) return null;
            return new MagicItem(def, level, weapon, armor);
        }

        /// <summary>Every version of an entry, on every base it fits.</summary>
        public static IEnumerable<MagicItem> Versions(MagicItemDefinition d, ContentLibrary lib)
        {
            foreach (int level in LevelsOf(d))
            {
                if (d.Category == ItemCategory.Weapon)
                    foreach (var w in lib.Weapons.Where(w => Fits(d, w))) yield return new MagicItem(d, level, w, null);
                else if (d.Category == ItemCategory.Armor)
                    foreach (var a in lib.Armor.Where(a => Fits(d, a))) yield return new MagicItem(d, level, null, a);
                else yield return new MagicItem(d, level, null, null);
            }
        }

        /// <summary>The base weapon carrying this enchantment. It keeps the base id, so proficiency and feats still apply.</summary>
        public WeaponDefinition EnchantedWeapon() => BaseWeapon?.Enchanted(this);

        /// <summary>One line for lists: name, level, price and what it does.</summary>
        public string Describe() =>
            $"{Name} — level {Level} {Rarity.ToString().ToLowerInvariant()}" + (Definition.Text.Count > 0 ? ". " + string.Join(" ", Definition.Text) : "");
    }

    /// <summary>The slots a hero's magic items go in (<see cref="CharacterBuild.Magic"/>).</summary>
    public static class ItemSlots
    {
        public const string Main = "main";
        public const string OffHand = "off";
        public const string Ranged = "ranged";
        public const string Armor = "armor";
        public const string Implement = "implement";
        public const string Neck = "neck";
        public static readonly string[] All = { Main, OffHand, Ranged, Armor, Implement, Neck };

        public static string Name(string slot) =>
            slot == Main ? "Main hand" : slot == OffHand ? "Off hand" : slot == Ranged ? "Ranged weapon"
            : slot == Armor ? "Armor" : slot == Implement ? "Implement" : "Neck";

        public static IEnumerable<string> For(MagicItem item)
        {
            switch (item.Category)
            {
                case ItemCategory.Weapon:
                    if (item.BaseWeapon.Ranged) return new[] { Ranged };
                    return item.BaseWeapon.NormalRange != null ? new[] { Main, OffHand, Ranged } : new[] { Main, OffHand };
                case ItemCategory.Armor: return new[] { Armor };
                case ItemCategory.Implement: return new[] { Implement };
                case ItemCategory.Neck: return new[] { Neck };
                default: return new string[0];
            }
        }

        /// <summary>Why this hero can't use the item in that slot, or null.</summary>
        public static string WhyCannot(CharacterSheet hero, MagicItem item, string slot)
        {
            if (item == null) return "unknown item";
            if (!For(item).Contains(slot)) return "it doesn't go there";
            if (item.Category == ItemCategory.Implement)
                return hero.Class.Implements.Contains(item.Definition.Implement) ? null : $"a {hero.Class.Name} can't use it as an implement";
            if (item.Category == ItemCategory.Armor)
                return hero.ArmorProficiencies.Contains(item.BaseArmor.Kind) ? null : $"not proficient with {item.BaseArmor.Name}";
            if (item.Category != ItemCategory.Weapon) return null;
            var w = item.BaseWeapon;
            if (!hero.IsProficientWith(w)) return $"not proficient with the {w.Name.ToLowerInvariant()}";
            if (hero.Race.Has(RaceTrait.Small) && w.TwoHanded && !w.HasProperty("Small")) return "too big for a Small creature";
            if (slot == Main)
            {
                if (w.TwoHanded && (hero.Shield != null || hero.OffHandWeapon != null)) return "it needs both hands";
            }
            else if (slot == OffHand)
            {
                if (hero.Shield != null) return "the shield is in that hand";
                if (hero.MainWeapon == null || hero.MainWeapon.TwoHanded || hero.Build.WieldTwoHanded) return "needs a one-handed main weapon";
                bool twoBlade = hero.Features.Contains(ClassFeature.TwoBladeFightingStyle);
                if (!w.HasProperty("Off-hand") && !(twoBlade && !w.TwoHanded)) return "it isn't an off-hand weapon";
            }
            return null;
        }
    }
}
