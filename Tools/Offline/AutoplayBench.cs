using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;
using DnD4e.Data;

// Computer-vs-computer win rates for the sandbox party fights, to measure the TacticalAI. Offline only (not in Unity):
//   dotnet bench.dll <repoRoot> [seeds=200] [encounter-filter]
//   dotnet bench.dll <repoRoot> <seed> <encounter> log          one fight's log
// Set PARTY=example-paladin,example-ranger,... to replace the encounter's heroes (levelled to the encounter).
// Set LEARN=wizard-wall-of-fire,... to give each power to every hero of its class.
// Prints, per encounter, how often the party wins, how many rounds the fight takes and how many heroes end it down.
public static class AutoplayBench
{
    public static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : ".";
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 200;
        string filter = args.Length > 2 ? args[2] : "party-";
        var lib = ContentLoader.LoadDirectory(Path.Combine(root, "Assets", "Content"));
        var partyIds = Environment.GetEnvironmentVariable("PARTY");
        var heroIds = string.IsNullOrEmpty(partyIds) ? null : partyIds.Split(',');
        var learn = (Environment.GetEnvironmentVariable("LEARN") ?? "").Split(',').Where(x => x.Length > 0).Select(lib.Power).ToList();
        Scenario Fight(string encounter)
        {
            int level = lib.Encounter(encounter).PartyLevel;
            var party = heroIds?.Select(h => level > 1 ? LevelRules.AutoLevel(lib.Hero(h), level, lib) : lib.Hero(h)).ToList();
            var scenario = Scenario.Build(lib, encounter, party);
            foreach (var hero in scenario.Combatants.Where(c => c.Side == Scenario.PartySide))
                foreach (var p in learn.Where(p => hero.PowerDefinitions.Any(own => own.Owner == p.Owner)))
                {
                    if (!hero.PowerDefinitions.Contains(p)) hero.PowerDefinitions.Add(p);
                    if (!hero.Powers.IsRegistered(p.Id)) hero.Powers.Register(p.Id, p.Usage);
                }
            return scenario;
        }
        if (args.Length > 3)
        {
            // dotnet bench.dll <root> <seed> <encounter> log: one fight's log.
            var one = CombatSession.FromScenario(Fight(filter), new SeededRandomProvider(seeds), new TacticalAI(), new TacticalAI());
            Console.WriteLine(one.RunToEnd(600));
            foreach (var line in one.Log) Console.WriteLine(line);
            return 0;
        }
        var ids = lib.Encounters.Select(e => e.Id).Where(id => id.Contains(filter)).ToList();
        int totalWins = 0, totalFights = 0;
        foreach (var id in ids)
        {
            int wins = 0, losses = 0, unfinished = 0, rounds = 0, down = 0, dead = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var scenario = Fight(id);
                var s = CombatSession.FromScenario(scenario, new SeededRandomProvider(seed), new TacticalAI(), new TacticalAI());
                CombatResult r;
                try { r = s.RunToEnd(600); }
                catch (Exception e) { Console.WriteLine($"  {id} seed {seed}: {e.GetType().Name}: {e.Message}\n{e.StackTrace}"); unfinished++; continue; }
                if (r == CombatResult.PartyWins) wins++;
                else if (r == CombatResult.Ongoing) unfinished++;
                else losses++;
                rounds += s.Encounter.Round;
                var heroes = s.Combatants.Where(c => c.Side == Scenario.PartySide).ToList();
                down += heroes.Count(h => h.HitPoints.State != LifeState.Conscious);
                dead += heroes.Count(h => h.HitPoints.State == LifeState.Dead);
            }
            totalWins += wins;
            totalFights += seeds;
            Console.WriteLine($"{id,-20} party wins {100.0 * wins / seeds,5:0.0}%  (lost {losses}, unfinished {unfinished})  avg rounds {1.0 * rounds / seeds,4:0.0}  heroes down at end {1.0 * down / seeds:0.00}, dead {1.0 * dead / seeds:0.00}");
        }
        Console.WriteLine($"{"all",-20} party wins {100.0 * totalWins / Math.Max(1, totalFights),5:0.0}%");
        return 0;
    }
}
