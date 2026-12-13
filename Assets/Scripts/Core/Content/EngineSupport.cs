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
                case RangeKind.CloseBlast: gaps.Add("close blasts"); break;
                case RangeKind.AreaBurst: gaps.Add("area bursts"); break;
                case RangeKind.AreaWall: gaps.Add("walls"); break;
                case RangeKind.MeleeOrRangedWeapon: gaps.Add("melee-or-ranged weapon powers"); break;
            }
            if (p.Target.Kind == TargetKind.SelfOrAlly) gaps.Add("targeting you or an ally");
            if (p.Attack != null && p.Attack.Bonus == null && p.Attack.Ability == null) gaps.Add("a choice of attack ability");
            if (p.ChooseAtCreation) gaps.Add("choices made at character creation");
            if (p.Scaling.Any(s => s.Dice != null)) gaps.Add("dice scaling");
            foreach (var s in All(p.Hit).Concat(All(p.Miss)).Concat(All(p.Effect)))
            {
                if (s.AbilityOptions.Count > 0) gaps.Add("damage with a choice of ability");
                if (s.ExtraAbility != null) gaps.Add("damage with two ability modifiers");
                if (s.ChosenType) gaps.Add("a damage type chosen at creation");
                if (s.DistanceAbility != null) gaps.Add("forced movement by ability modifier");
                if (s.Kind == StepKind.Condition && s.Conditions.Contains(Condition.Prone)) gaps.Add("knocking prone");
                if (s.Kind == StepKind.DefenseModifier && s.Defense != null) gaps.Add("a modifier to one defense");
                if (s.Kind == StepKind.TemporaryHitPoints && s.Ability != null) gaps.Add("temporary hit points from an ability");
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

    /// <summary>Which corpus powers the game imports (Brief 07 D1, D2): the PHB 1st-level class attack powers and class
    /// feature powers of the eight PHB classes, and the racial powers of the eight PHB races (current printings).</summary>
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

        /// <summary>Whether a block from a class file is imported: PHB attack powers of level 1 and PHB feature powers
        /// (wizard cantrips are out of scope, Brief 07 D8).</summary>
        public static bool TakeFromClassFile(CorpusPower p) =>
            p.Heading.Contains("(PHB p.") && ((p.KindLabel == "Attack" && p.Level == 1) || p.KindLabel == "Feature");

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
