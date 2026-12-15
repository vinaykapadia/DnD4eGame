using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// What the combat engine can't run yet (Brief 07 §6.3). The power importer adds these to a power's
    /// <see cref="PowerDefinition.Unsupported"/>; a test checks that no power claims to be supported while using one.
    /// Remove an entry here when the engine learns it, then run the importer again.
    /// </summary>
    public static class EngineSupport
    {
        public static List<string> Gaps(PowerDefinition p)
        {
            var gaps = new List<string>();
            switch (p.Range.Kind)
            {
                case RangeKind.AreaWall: gaps.Add("walls"); break;
            }
            return gaps.Distinct().ToList();
        }

        private static IEnumerable<EffectStep> All(IEnumerable<EffectStep> steps)
        {
            foreach (var s in steps)
            {
                yield return s;
                foreach (var x in All(s.Steps)) yield return x;
                foreach (var x in All(s.Otherwise)) yield return x;
                foreach (var e in s.Entries)
                    foreach (var x in All(e.Steps)) yield return x;
            }
        }
    }

    /// <summary>Which corpus powers the game imports (Brief 07 D1, D2; Brief 12 L5): the PHB heroic-tier class attack and
    /// utility powers and class feature powers of the eight PHB classes, and the racial powers of the eight PHB races
    /// (current printings).</summary>
    public static class PowerSelection
    {
        public const string ClassRoot = "04_character_creation_and_classes/";

        public static readonly string[] ClassFiles =
        {
            "02_classes_martial/fighter.md", "02_classes_martial/ranger.md", "02_classes_martial/rogue.md",
            "02_classes_martial/warlord.md", "03_classes_arcane/warlock.md", "03_classes_arcane/wizard_part1of2.md",
            "04_classes_divine/cleric.md", "04_classes_divine/paladin.md",
        };

        public const string RaceFile = "01a_races.md";

        /// <summary>The highest power level imported: the heroic tier (Brief 12 §6 L5).</summary>
        public const int MaxLevel = 10;

        public static readonly string[] RacialHeadings =
        {
            "Dragon Breath — Dragonborn Racial Attack (HOFK p. 240)",
            "Dwarven Resilience — Dwarf Racial Utility (HOFL p. 248)",
            "Fey Step — Eladrin Racial Utility (HOFL p. 254)",
            "Elven Accuracy — Elf Racial Utility (HOFL p. 260)",
            "Knack for Success — Half-Elf Racial Utility (HOFK p. 252)",
            "Second Chance — Halfling Racial Utility (HOFL p. 266)",
            "Heroic Effort — Human Racial Utility (HOFL p. 272)",
            "Infernal Wrath — Tiefling Racial Attack (HOFK p. 270)",
        };

        /// <summary>Whether a block from a class file is imported: PHB attack and utility powers up to
        /// <see cref="MaxLevel"/> and PHB feature powers (wizard cantrips are out of scope, Brief 07 D8).</summary>
        public static bool TakeFromClassFile(CorpusPower p) =>
            p.Heading.Contains("(PHB p.") && (((p.KindLabel == "Attack" || p.KindLabel == "Utility") && p.Level >= 1 && p.Level <= MaxLevel)
                                              || p.KindLabel == "Feature");

        /// <summary>
        /// Powers whose whole effect is a skill bonus, a trip across terrain or a trick of disguise: nothing in them changes a
        /// fight (skill checks are no part of combat here, Brief 08 G3). They can be chosen and used, and do nothing in combat;
        /// the importer gives them a <see cref="StepKind.NoCombatEffect"/> step. Remove an id when its power gets a real effect.
        /// </summary>
        public static readonly HashSet<string> NoCombatEffects = new HashSet<string>
        {
            "cleric-holy-lantern", "paladin-astral-speech", "paladin-one-heart-one-mind", "ranger-crucial-advice", "ranger-evade-ambush",
            "ranger-skilled-companion", "rogue-master-of-deceit", "rogue-quick-fingers", "rogue-nimble-climb", "rogue-dangerous-theft",
            "rogue-mob-mentality", "rogue-great-leap", "warlock-beguiling-tongue", "warlock-ambassador-imp", "warlock-spider-climb",
            "wizard-feather-fall", "wizard-jump", "wizard-disguise-self",
        };

        public static bool TakeFromRaceFile(CorpusPower p) => RacialHeadings.Contains(p.Heading);

        /// <summary>
        /// Reads every selected power from the corpus. <paramref name="readFile"/> returns a corpus file's lines given its
        /// path under Docs/RulesCorpus. Each power's <see cref="PowerDefinition.Unsupported"/> lists what the importer
        /// couldn't read and what the engine can't run yet.
        /// </summary>
        public static List<PowerDefinition> ImportAll(System.Func<string, IEnumerable<string>> readFile)
        {
            var result = new List<PowerDefinition>();
            void Take(string file, System.Func<CorpusPower, bool> take)
            {
                foreach (var block in PowerImport.ReadBlocks(readFile(file)).Where(take))
                {
                    var gaps = new List<string>();
                    var def = PowerImport.Convert(block, file, gaps);
                    if (NoCombatEffects.Contains(def.Id))
                    {
                        gaps.Clear();
                        def.Effect.Clear();
                        def.Effect.Add(new EffectStep { Kind = StepKind.NoCombatEffect, Applies = StepTarget.User });
                        if (def.IsTriggered && def.Trigger == TriggerKind.None) def.Trigger = TriggerKind.SkillCheck;
                    }
                    gaps.AddRange(EngineSupport.Gaps(def));
                    def.Unsupported = gaps.Count == 0 ? null : string.Join("; ", gaps.Distinct());
                    result.Add(def);
                }
            }
            foreach (var f in ClassFiles) Take(ClassRoot + f, TakeFromClassFile);
            Take(ClassRoot + RaceFile, TakeFromRaceFile);
            return result;
        }

        /// <summary>The content file a power is written to.</summary>
        public static string OutputFile(PowerDefinition p) =>
            p.Kind == PowerKind.Racial ? "powers/racial.json" : $"powers/{p.Owner}.json";
    }
}
