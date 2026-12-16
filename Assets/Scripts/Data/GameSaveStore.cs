using System;
using System.Collections.Generic;
using System.IO;
using DnD4e.Core.Exploration;
using UnityEngine;

namespace DnD4e.Data
{
    /// <summary>One slot as the load list shows it.</summary>
    public sealed class SaveSlotInfo
    {
        public int Slot { get; set; }
        public bool HasSave { get; set; }
        /// <summary>The summary line, or why the file can't be read.</summary>
        public string Text { get; set; }
        public bool Damaged { get; set; }
        /// <summary>When it was written (sortable text), or null.</summary>
        public string SavedAt { get; set; }
    }

    /// <summary>
    /// Save slots on disk: <c>Saves/slot-N.json</c> under the player's save folder (slot 0 is the autosave). A save is written to
    /// a temporary file first and then moved over the old one, so a crash mid-save never destroys the previous save.
    /// </summary>
    public static class GameSaveStore
    {
        public const int AutosaveSlot = 0;
        public const int ManualSlots = 3;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Saves");

        public static string PathOf(int slot) => System.IO.Path.Combine(Folder, $"slot-{slot}.json");

        public static void Save(int slot, GameSave save)
        {
            if (slot < 0 || slot > ManualSlots) throw new ArgumentOutOfRangeException(nameof(slot));
            save.SavedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss'Z'");
            Directory.CreateDirectory(Folder);
            string path = PathOf(slot), temp = path + ".tmp";
            File.WriteAllText(temp, GameSaveFile.Serialize(save));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        /// <summary>Reads a slot. Throws if it is missing or damaged.</summary>
        public static GameSave Load(int slot)
        {
            var path = PathOf(slot);
            if (!File.Exists(path)) throw new FileNotFoundException("That slot is empty.");
            return GameSaveFile.Parse(File.ReadAllText(path));
        }

        /// <summary>The most recently written save that can be read (what Continue loads), or null when there is none.</summary>
        public static SaveSlotInfo Latest()
        {
            SaveSlotInfo best = null;
            foreach (var s in List())
            {
                if (!s.HasSave || s.Damaged) continue;
                if (best == null || string.CompareOrdinal(s.SavedAt ?? "", best.SavedAt ?? "") > 0) best = s;
            }
            return best;
        }

        public static List<SaveSlotInfo> List()
        {
            var list = new List<SaveSlotInfo>();
            for (int slot = 0; slot <= ManualSlots; slot++)
            {
                var info = new SaveSlotInfo { Slot = slot };
                if (File.Exists(PathOf(slot)))
                {
                    info.HasSave = true;
                    try
                    {
                        var save = Load(slot);
                        info.SavedAt = save.SavedAt;
                        info.Text = (save.SavedAt != null ? save.SavedAt + " · " : "") + save.Summary();
                    }
                    catch (Exception e)
                    {
                        info.Damaged = true;
                        info.Text = e.Message;
                    }
                }
                else info.Text = "empty";
                list.Add(info);
            }
            return list;
        }
    }
}
