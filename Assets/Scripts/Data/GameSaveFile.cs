using System;
using Newtonsoft.Json;
using DnD4e.Core.Exploration;

namespace DnD4e.Data
{
    /// <summary>A saved game as JSON text, in the same tidy format as the other content files (no UnityEngine, so it tests offline).</summary>
    public static class GameSaveFile
    {
        public static string Serialize(GameSave save) => ContentWriter.Serialize(save);

        /// <summary>Reads a save. Throws <see cref="FormatException"/> with a plain message when the text isn't a usable save.</summary>
        public static GameSave Parse(string json)
        {
            GameSave save;
            try
            {
                save = JsonConvert.DeserializeObject<GameSave>(json ?? "", ContentWriter.Settings);
            }
            catch (JsonException e)
            {
                throw new FormatException("The save file is damaged: " + e.Message, e);
            }
            if (save == null || string.IsNullOrEmpty(save.LevelId) || save.Heroes == null || save.Heroes.Count == 0)
                throw new FormatException("The save file is empty or has no party.");
            return save;
        }
    }
}
