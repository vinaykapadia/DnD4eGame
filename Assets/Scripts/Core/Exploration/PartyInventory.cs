using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;

namespace DnD4e.Core.Exploration
{
    /// <summary>
    /// What the party owns together: its gold and the magic items nobody is wearing (by <see cref="MagicItem.Key"/>). What a
    /// hero wears is in the hero's build.
    /// </summary>
    public sealed class PartyInventory
    {
        public int Gold { get; set; }
        public List<string> Stash { get; set; } = new List<string>();
        /// <summary>Residuum in gp: a component for any ritual (PHB p. 298–300).</summary>
        public int Residuum { get; set; }
        /// <summary>Ritual scrolls, by ritual id; one use each.</summary>
        public List<string> Scrolls { get; set; } = new List<string>();

        /// <summary>Raised after the gold, the stash or what a hero wears changes, so the screen can write it down.</summary>
        public event Action Changed;

        public void NotifyChanged() => Changed?.Invoke();

        /// <summary>
        /// A party that has no inventory yet starts with the gold its heroes didn't spend at creation
        /// (00_creation "Starting Skills, Feats, Powers, Equipment (PHB p. 18)": 100 gp each).
        /// </summary>
        public static PartyInventory ForNewParty(IEnumerable<CharacterBuild> party, ContentLibrary library) => new PartyInventory
        {
            Gold = (int)Math.Floor(party.Sum(b => Math.Max(0, CharacterRules.StartingGold - CharacterSheet.Compute(b, library).GoldSpent))),
        };

        /// <summary>One line per thing: "gold 120", "item magic-weapon@1:longsword".</summary>
        public string ToSaveText(IEnumerable<string> alsoInStash = null) =>
            string.Join("\n", new[] { "gold " + Gold }
                .Concat(Residuum > 0 ? new[] { "residuum " + Residuum } : new string[0])
                .Concat(Stash.Concat(alsoInStash ?? Enumerable.Empty<string>()).Select(k => "item " + k))
                .Concat(Scrolls.Select(s => "scroll " + s)));

        /// <summary>The saved inventory, or null if the text holds none.</summary>
        public static PartyInventory FromSaveText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            PartyInventory inventory = null;
            var stash = new List<string>();
            var scrolls = new List<string>();
            int residuum = 0;
            foreach (var line in text.Split('\n').Select(l => l.Trim()))
                if (line.StartsWith("gold ", StringComparison.Ordinal) && int.TryParse(line.Substring(5), out var gold))
                    inventory = new PartyInventory { Gold = Math.Max(0, gold) };
                else if (line.StartsWith("item ", StringComparison.Ordinal))
                    stash.Add(line.Substring(5));
                else if (line.StartsWith("scroll ", StringComparison.Ordinal))
                    scrolls.Add(line.Substring(7));
                else if (line.StartsWith("residuum ", StringComparison.Ordinal) && int.TryParse(line.Substring(9), out var dust))
                    residuum = Math.Max(0, dust);
            if (inventory != null) { inventory.Stash = stash; inventory.Scrolls = scrolls; inventory.Residuum = residuum; }
            return inventory;
        }
    }
}
