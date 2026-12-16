using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Exploration
{
    /// <summary>One treasure: coins, gems and art (all as gold) and perhaps a magic item.</summary>
    public sealed class TreasureHoard
    {
        public int Gold { get; set; }
        public MagicItem Item { get; set; }
        public bool Empty => Gold == 0 && Item == null;
    }

    /// <summary>
    /// Treasure rolled by party level. Ref: 03_math_and_design_chassis.md "Generating Treasure (RC pp. 298–299)",
    /// "Treasure by Party Level (RC pp. 300–302)". Simplifications the game makes (easy to change here): after each fight
    /// a d10 decides how many treasures it gives (1: three, 2–3: two, 4–6: one, else none; one per fight on average, as
    /// "about ten treasures over the 8–10 encounters of one level"); gems and art are turned into their gold value; the
    /// item level is capped at 10; the game has no rare items yet, so a rare result gives an uncommon one.
    /// </summary>
    public static class Treasure
    {
        public const int MaxItemLevel = 10;

        /// <summary>A range on the d20 and what it gives: <see cref="Count"/>d<see cref="Die"/> (or Count itself if Die is 1) × <see cref="Times"/> sp or gp.</summary>
        private readonly struct Entry
        {
            public readonly int Min, Count, Die, Times;
            public readonly bool Silver;
            public Entry(int min, int count, int die, int times, bool silver = false)
            {
                Min = min; Count = count; Die = die; Times = times; Silver = silver;
            }
        }

        private sealed class Row
        {
            public Entry[] Coins, Gems, Art;
        }

        private static Entry E(int min, int count, int die, int times) => new Entry(min, count, die, times);
        private static Entry Sp(int min, int count, int die, int times) => new Entry(min, count, die, times, true);

        // Party levels 1–10; each column's entries from the lowest roll up. The magic item column is 13+ for 1d4 + level on every row.
        private static readonly Row[] Rows =
        {
            new Row { Coins = new[] { Sp(11, 2, 6, 100), E(15, 2, 6, 10) }, Gems = new[] { E(18, 1, 2, 100) }, Art = new[] { E(20, 1, 1, 250) } },
            new Row { Coins = new[] { Sp(11, 3, 6, 100), E(14, 3, 6, 10) }, Gems = new[] { E(18, 1, 3, 100) }, Art = new[] { E(19, 1, 1, 250) } },
            new Row { Coins = new[] { Sp(11, 3, 8, 100), E(13, 3, 8, 10) }, Gems = new[] { E(17, 1, 3, 100) }, Art = new[] { E(19, 1, 1, 250) } },
            new Row { Coins = new[] { Sp(11, 5, 6, 100), E(12, 5, 6, 10) }, Gems = new[] { E(16, 1, 3, 100) }, Art = new[] { E(19, 1, 2, 250) } },
            new Row { Coins = new[] { E(11, 4, 8, 10) }, Gems = new[] { E(16, 1, 4, 100) }, Art = new[] { E(19, 1, 3, 250) } },
            new Row { Coins = new[] { E(11, 8, 8, 10) }, Gems = new[] { E(14, 1, 4, 100), E(20, 1, 1, 500) }, Art = new[] { E(18, 1, 3, 250) } },
            new Row { Coins = new[] { E(11, 2, 4, 100) }, Gems = new[] { E(14, 1, 1, 500), E(20, 1, 1, 1000) }, Art = new[] { E(18, 1, 3, 250) } },
            new Row { Coins = new[] { E(11, 2, 6, 100) }, Gems = new[] { E(13, 1, 1, 500), E(20, 1, 1, 1000) }, Art = new[] { E(18, 1, 3, 250), E(20, 1, 1, 1500) } },
            new Row { Coins = new[] { E(11, 2, 8, 100) }, Gems = new[] { E(13, 1, 1, 500), E(20, 1, 1, 1000) }, Art = new[] { E(18, 1, 4, 250), E(20, 1, 1, 1500) } },
            new Row { Coins = new[] { E(11, 2, 10, 100) }, Gems = new[] { E(13, 1, 1, 500), E(20, 1, 1, 1000) }, Art = new[] { E(18, 1, 1, 1500), E(20, 1, 1, 2500) } },
        };

        /// <summary>The treasures of one won fight.</summary>
        public static List<TreasureHoard> AfterFight(IReadOnlyList<CharacterSheet> party, int partyLevel, ContentLibrary library, IRandomProvider random)
        {
            int roll = random.NextInclusive(1, 10);
            int count = roll == 1 ? 3 : roll <= 3 ? 2 : roll <= 6 ? 1 : 0;
            var list = new List<TreasureHoard>();
            for (int i = 0; i < count; i++)
            {
                var hoard = Roll(party, partyLevel, library, random);
                if (!hoard.Empty) list.Add(hoard);
            }
            return list;
        }

        /// <summary>One treasure: a d20 for each column on the party level's row.</summary>
        public static TreasureHoard Roll(IReadOnlyList<CharacterSheet> party, int partyLevel, ContentLibrary library, IRandomProvider random)
        {
            var row = Rows[Math.Max(1, Math.Min(partyLevel, Rows.Length)) - 1];
            // Group size: +2 per character above five, −2 per character below five.
            int groupSize = 2 * (party.Count - 5);
            var hoard = new TreasureHoard();
            foreach (var column in new[] { row.Coins, row.Gems, row.Art })
            {
                var entry = Pick(column, random.NextInclusive(1, 20), groupSize);
                if (entry == null) continue;
                var e = entry.Value;
                int total = 0;
                for (int d = 0; d < e.Count; d++) total += e.Die == 1 ? 1 : random.NextInclusive(1, e.Die);
                total *= e.Times;
                hoard.Gold += e.Silver ? total / 10 : total; // 10 sp = 1 gp
            }
            int die = random.NextInclusive(1, 20);
            if (die == 20 || die + groupSize >= 13)
            {
                // Rarity from the unmodified die: odd common, even (not 20) uncommon, 20 rare.
                var rarity = die == 20 ? ItemRarity.Rare : die % 2 == 1 ? ItemRarity.Common : ItemRarity.Uncommon;
                int level = Math.Min(MaxItemLevel, random.NextInclusive(1, 4) + partyLevel);
                hoard.Item = PickItem(party, rarity, level, library, random);
            }
            return hoard;
        }

        /// <summary>The entry the modified roll reaches; a natural 20 gives the best one.</summary>
        private static Entry? Pick(Entry[] column, int die, int modifier)
        {
            if (die == 20) return column[column.Length - 1];
            Entry? found = null;
            foreach (var e in column)
                if (die + modifier >= e.Min) found = e;
            return found;
        }

        /// <summary>
        /// An item the party can use ("Choose items the party will use"): of the rarity, at the rolled level or the nearest
        /// one below, then above. Weapons and armor go on a kind the party carries when the entry allows it.
        /// </summary>
        public static MagicItem PickItem(IReadOnlyList<CharacterSheet> party, ItemRarity rarity, int level, ContentLibrary library, IRandomProvider random)
        {
            var usable = library.Items.Where(d => d.Category != ItemCategory.Potion || rarity == ItemRarity.Common)
                .Select(d => (def: d, versions: Usable(party, d, library)))
                .Where(x => x.versions.Count > 0).ToList();
            var wanted = rarity == ItemRarity.Rare && !usable.Any(x => x.def.Rarity == ItemRarity.Rare) ? ItemRarity.Uncommon : rarity;
            var pool = usable.Where(x => x.def.Rarity == wanted).ToList();
            if (pool.Count == 0) return null;
            int best = pool.SelectMany(x => x.versions).Select(v => v.Level)
                .OrderBy(l => l <= level ? level - l : 100 + l - level).First();
            var choices = pool.Select(x => x.versions.Where(v => v.Level == best).ToList()).Where(v => v.Count > 0).ToList();
            var bases = choices[random.NextInclusive(0, choices.Count - 1)];
            return bases[random.NextInclusive(0, bases.Count - 1)];
        }

        private static List<MagicItem> Usable(IReadOnlyList<CharacterSheet> party, MagicItemDefinition d, ContentLibrary library)
        {
            var versions = MagicItem.Versions(d, library).ToList();
            switch (d.Category)
            {
                case ItemCategory.Weapon:
                    var carried = new HashSet<string>(party.SelectMany(h => new[] { h.MainWeapon, h.OffHandWeapon, h.RangedWeapon })
                        .Where(w => w != null).Select(w => w.Id));
                    var held = versions.Where(v => carried.Contains(v.BaseWeapon.Id)).ToList();
                    return held.Count > 0 ? held : versions.Where(v => party.Any(h => h.IsProficientWith(v.BaseWeapon))).ToList();
                case ItemCategory.Armor:
                    var worn = new HashSet<string>(party.Where(h => h.Armor != null).Select(h => h.Armor.Id));
                    var same = versions.Where(v => worn.Contains(v.BaseArmor.Id)).ToList();
                    return same.Count > 0 ? same : versions.Where(v => party.Any(h => h.ArmorProficiencies.Contains(v.BaseArmor.Kind))).ToList();
                case ItemCategory.Implement:
                    return party.Any(h => h.Class.Implements.Contains(d.Implement)) ? versions : new List<MagicItem>();
                default:
                    return versions;
            }
        }
    }
}
