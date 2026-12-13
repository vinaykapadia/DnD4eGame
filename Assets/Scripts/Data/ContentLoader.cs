using System;
using System.IO;
using System.Linq;
using DnD4e.Core.Content;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace DnD4e.Data
{
    /// <summary>
    /// Loads the JSON content files under Assets/Content into a <see cref="ContentLibrary"/> (Brief 05 §3.1, §4 D1–D2).
    /// Unknown keys are errors, so a typo in a file can't silently drop a rule.
    /// </summary>
    public static class ContentLoader
    {
        public static JsonSerializerSettings Settings { get; } = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            NullValueHandling = NullValueHandling.Ignore,
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            Converters = { new StringEnumConverter { AllowIntegerValues = false } },
        };

        /// <summary>
        /// The content folder: Assets/Content in the editor; in a player build the build script copies it to
        /// StreamingAssets/Content, so the JSON stays the one source of truth.
        /// </summary>
        public static string DefaultContentPath => UnityEngine.Application.isEditor
            ? Path.Combine(UnityEngine.Application.dataPath, "Content")
            : Path.Combine(UnityEngine.Application.streamingAssetsPath, "Content");

        public static ContentFile Parse(string json) =>
            JsonConvert.DeserializeObject<ContentFile>(json, Settings) ?? new ContentFile();

        /// <summary>Loads every .json file under <paramref name="directory"/>, in a stable order.</summary>
        public static ContentLibrary LoadDirectory(string directory = null)
        {
            directory = directory ?? DefaultContentPath;
            var library = new ContentLibrary();
            if (!Directory.Exists(directory))
            {
                library.AddError($"content folder not found: {directory}");
                return library;
            }
            foreach (var path in Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
            {
                string name = path.Substring(directory.Length).TrimStart('\\', '/').Replace('\\', '/');
                try
                {
                    library.Add(Parse(File.ReadAllText(path)), name);
                }
                catch (JsonException e)
                {
                    library.AddError($"{name}: {e.Message}");
                }
            }
            library.CheckReferences();
            return library;
        }
    }
}
