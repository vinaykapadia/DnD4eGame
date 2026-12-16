using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Data;

// Runs the same import as Assets/Editor/PowerImporter.cs without the Unity editor (for when the project is open).
public static class Program
{
    public static int Main(string[] args)
    {
        string root = args[0];
        string corpus = Path.Combine(root, "Docs", "RulesCorpus");
        string content = Path.Combine(root, "Assets", "Content");
        var imported = PowerSelection.ImportAll(f => File.ReadAllLines(Path.Combine(corpus, f)));
        var existing = new Dictionary<string, PowerDefinition>();
        foreach (var path in Directory.GetFiles(Path.Combine(content, "powers"), "*.json"))
            foreach (var p in ContentLoader.Parse(File.ReadAllText(path)).Powers) existing[p.Id] = p;
        foreach (var group in imported.GroupBy(PowerSelection.OutputFile))
        {
            string path = Path.Combine(content, group.Key);
            var keep = File.Exists(path) ? ContentLoader.Parse(File.ReadAllText(path)).Powers.Where(p => !group.Any(g => g.Id == p.Id)).ToList() : new List<PowerDefinition>();
            var powers = new List<PowerDefinition>(keep);
            foreach (var p in group)
            {
                if (existing.TryGetValue(p.Id, out var old) && old.HandAuthored)
                {
                    p.HandAuthored = true; p.Target = old.Target; p.Requirement = old.Requirement; p.Trigger = old.Trigger;
                    p.BasicAttack = old.BasicAttack; p.UsesPerEncounter = old.UsesPerEncounter; p.Hit = old.Hit; p.Miss = old.Miss;
                    p.Effect = old.Effect; p.Scaling = old.Scaling; p.Secondary = old.Secondary; p.OncePerRound = old.OncePerRound;
                    p.Unsupported = old.Unsupported;
                    p.Attack = old.Attack; p.Range = old.Range; p.SustainAction = old.SustainAction; p.Maneuver = old.Maneuver;
                    p.BeforeAttack = old.BeforeAttack; p.AfterEachAttack = old.AfterEachAttack; p.ByHits = old.ByHits; p.ByDefense = old.ByDefense; p.RechargeOnMiss |= old.RechargeOnMiss;
                }
                powers.Add(p);
            }
            File.WriteAllText(path, ContentWriter.Serialize(new { powers }));
        }
        Console.WriteLine($"{imported.Count} powers, {imported.Count(p => p.Unsupported != null)} unsupported");
        return 0;
    }
}
