using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DnD4e.Core.Content;
using DnD4e.Core.Exploration;
using DnD4e.Core.Rules;
using UnityEngine;

namespace DnD4e.Data
{
    /// <summary>
    /// The player's saved heroes (Brief 07 D7): one JSON file per hero under the player's save folder, in the same format as
    /// <c>Assets/Content/heroes</c>. They are player data, not rules content, so they never go into the content library.
    /// </summary>
    public static class HeroStore
    {
        public static string Folder => Path.Combine(Application.persistentDataPath, "Heroes");

        public static List<CharacterBuild> LoadAll()
        {
            var list = new List<CharacterBuild>();
            if (!Directory.Exists(Folder)) return list;
            foreach (var path in Directory.GetFiles(Folder, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    list.AddRange(ContentLoader.Parse(File.ReadAllText(path)).Heroes);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"Skipping saved hero {path}: {e.Message}");
                }
            }
            return list;
        }

        /// <summary>Saves a hero, giving it an id from its name if it has none.</summary>
        public static void Save(CharacterBuild hero)
        {
            if (string.IsNullOrEmpty(hero.Id) || hero.Id.StartsWith("example-", StringComparison.Ordinal))
                hero.Id = "hero-" + Regex.Replace((hero.Name ?? "hero").ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-')
                          + "-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, hero.Id + ".json"), ContentWriter.Serialize(new { heroes = new[] { hero } }));
        }

        public static void Delete(CharacterBuild hero)
        {
            var path = Path.Combine(Folder, hero.Id + ".json");
            if (File.Exists(path)) File.Delete(path);
        }

        private static string PartyFile => Path.Combine(Application.persistentDataPath, "party.txt");

        /// <summary>The ids of the last party that fought, in order (Brief 09 §3.1). Empty if none was saved.</summary>
        public static List<string> LoadParty()
        {
            try
            {
                return File.Exists(PartyFile)
                    ? File.ReadAllLines(PartyFile).Select(l => l.Trim()).Where(l => l.Length > 0).ToList()
                    : new List<string>();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't read the last party: {e.Message}");
                return new List<string>();
            }
        }

        public static void SaveParty(IEnumerable<string> ids)
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllLines(PartyFile, ids);
        }

        private static string ProgressFile => Path.Combine(Application.persistentDataPath, "progress.txt");

        /// <summary>The party's XP bank as last saved, or a fresh one when nothing usable was saved for this party level.</summary>
        public static PartyProgress LoadProgress(AdvancementDefinition table, int partyLevel)
        {
            try
            {
                return PartyProgress.FromSaveText(table, File.Exists(ProgressFile) ? File.ReadAllText(ProgressFile) : null, partyLevel);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't read the saved XP: {e.Message}");
                return new PartyProgress(table, partyLevel);
            }
        }

        public static void SaveProgress(PartyProgress progress)
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(ProgressFile, progress.ToSaveText());
        }

        private static string InventoryFile => Path.Combine(Application.persistentDataPath, "inventory.txt");

        /// <summary>The party's gold and unworn magic items as last saved, or null when none were.</summary>
        public static PartyInventory LoadInventory()
        {
            try
            {
                return File.Exists(InventoryFile) ? PartyInventory.FromSaveText(File.ReadAllText(InventoryFile)) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't read the saved inventory: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Writes the gold and unworn items. <paramref name="alsoInStash"/>: what heroes who aren't saved (the examples) carry,
        /// so it is back in the stash next time instead of lost.
        /// </summary>
        public static void SaveInventory(PartyInventory inventory, IEnumerable<string> alsoInStash)
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(InventoryFile, inventory.ToSaveText(alsoInStash));
        }

        /// <summary>A deep copy, so editing never changes the original until it is saved.</summary>
        public static CharacterBuild Copy(CharacterBuild hero) =>
            ContentLoader.Parse(ContentWriter.Serialize(new { heroes = new[] { hero } })).Heroes[0];
    }
}
