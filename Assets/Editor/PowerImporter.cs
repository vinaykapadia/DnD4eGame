using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Data;
using UnityEditor;
using UnityEngine;

namespace DnD4e.EditorTools
{
    /// <summary>
    /// Imports powers from the rules corpus into Assets/Content/powers (Brief 07 Tooling). Header fields always come
    /// from the corpus. Hit, Miss and Effect steps come from the importer unless an entry is marked handAuthored, in
    /// which case its steps are kept. Batch mode:
    /// Unity.exe -batchmode -projectPath . -executeMethod DnD4e.EditorTools.PowerImporter.Run -quit
    /// </summary>
    public static class PowerImporter
    {
        [MenuItem("DnD4e/Import Powers From Corpus")]
        public static void Run()
        {
            string corpus = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "RulesCorpus"));
            string content = Path.Combine(Application.dataPath, "Content");
            var imported = PowerSelection.ImportAll(f => File.ReadAllLines(Path.Combine(corpus, f)));

            var existing = new Dictionary<string, PowerDefinition>();
            foreach (var path in Directory.GetFiles(Path.Combine(content, "powers"), "*.json"))
                foreach (var p in ContentLoader.Parse(File.ReadAllText(path)).Powers)
                    existing[p.Id] = p;

            int handKept = 0;
            foreach (var group in imported.GroupBy(PowerSelection.OutputFile))
            {
                string path = Path.Combine(content, group.Key);
                var keep = File.Exists(path)
                    ? ContentLoader.Parse(File.ReadAllText(path)).Powers.Where(p => !group.Any(g => g.Id == p.Id)).ToList()
                    : new List<PowerDefinition>();
                var powers = new List<PowerDefinition>(keep);
                foreach (var p in group)
                {
                    if (existing.TryGetValue(p.Id, out var old) && old.HandAuthored)
                    {
                        Merge(p, old);
                        handKept++;
                    }
                    powers.Add(p);
                }
                File.WriteAllText(path, ContentWriter.Serialize(new { powers }));
            }
            int unsupported = imported.Count(p => p.Unsupported != null);
            Debug.Log($"PowerImporter: {imported.Count} powers imported ({handKept} hand-authored kept, {unsupported} not yet supported).");
            AssetDatabase.Refresh();
        }

        /// <summary>Keeps a hand-authored entry's steps and support note; everything else comes from the corpus.</summary>
        private static void Merge(PowerDefinition fresh, PowerDefinition old)
        {
            fresh.HandAuthored = true;
            fresh.Target = old.Target;
            fresh.Requirement = old.Requirement;
            fresh.Trigger = old.Trigger;
            fresh.BasicAttack = old.BasicAttack;
            fresh.UsesPerEncounter = old.UsesPerEncounter;
            fresh.Hit = old.Hit;
            fresh.Miss = old.Miss;
            fresh.Effect = old.Effect;
            fresh.Scaling = old.Scaling;
            fresh.Secondary = old.Secondary;
            fresh.Attack = old.Attack;
            fresh.Range = old.Range;
            fresh.SustainAction = old.SustainAction;
            fresh.Maneuver = old.Maneuver;
            fresh.BeforeAttack = old.BeforeAttack;
            fresh.AfterEachAttack = old.AfterEachAttack;
            fresh.ByHits = old.ByHits;
            fresh.ByDefense = old.ByDefense;
            fresh.RechargeOnMiss |= old.RechargeOnMiss;
            fresh.OncePerRound = old.OncePerRound;
            fresh.Unsupported = old.Unsupported;
        }
    }
}
