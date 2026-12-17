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

    /// <summary>Which corpus powers the game imports (Brief 07 D1, D2; Brief 12 L5): the PHB class attack and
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
            "04_classes_divine/avenger.md", "04_classes_divine/invoker.md",
            "05_classes_primal_psionic_shadow/barbarian.md", "05_classes_primal_psionic_shadow/warden.md",
            "03_classes_arcane/bard.md", "03_classes_arcane/sorcerer.md",
        };

        /// <summary>The PHB2 classes whose powers are imported.</summary>
        public static readonly string[] Phb2Classes = { "Avenger", "Barbarian", "Warden", "Invoker", "Bard", "Sorcerer" };

        public const string RaceFile = "01a_races.md";

        public static readonly string[] PathFiles =
        {
            "06_paragon_paths_and_epic_destinies/01_paths_martial.md", "06_paragon_paths_and_epic_destinies/02_paths_arcane.md",
            "06_paragon_paths_and_epic_destinies/03_paths_divine.md", "06_paragon_paths_and_epic_destinies/04_paths_primal_psionic_shadow_part1of2.md",
        };

        /// <summary>The 31 paragon paths of the PHB (paths from other books are out of scope).</summary>
        public static readonly string[] PhbPaths =
        {
            "Iron Vanguard", "Kensei", "Pit Fighter", "Swordmaster", "Battlefield Archer", "Beast Stalker", "Pathfinder", "Stormwarden",
            "Cat Burglar", "Daggermaster", "Master Infiltrator", "Shadow Assassin", "Battle Captain", "Combat Veteran", "Knight Commander",
            "Sword Marshal", "Doomsayer", "Feytouched", "Life-Stealer", "Battle Mage", "Blood Mage", "Spellstorm Mage",
            "Wizard of the Spiral Tower", "Angelic Avenger", "Divine Oracle", "Radiant Servant", "Tactical Warpriest", "Astral Weapon",
            "Champion of Order", "Hospitaler", "Justiciar",
        };

        /// <summary>The PHB2 paragon paths and epic destinies that are imported.</summary>
        public static readonly string[] Phb2Paths = { "Hammer of Judgment", "Oathsworn", "Unveiled Visage", "Zealous Assassin",
            "Bear Warrior", "Fearbringer Thane", "Frenzied Berserker", "Wildrunner", "Bloodwrath Guardian", "Horned Champion", "Storm Sentinel", "Verdant Lord",
            "Angelic Aspect", "Blightspeaker", "Flame of Hope", "Hammer of Vengeance",
            "Student of the Seven", "Summer Rhymer", "Voice of Thunder", "War Chanter", "Arcane Wellspring", "Demonskin Adept", "Dragonsoul Heir", "Wild Mage" };

        public static readonly string[] Phb2Destinies = { "Revered One", "Glorious Spirit", "Primal Avatar", "Fatesinger" };

        public const string DestinyFile = "06_paragon_paths_and_epic_destinies/06_epic_destinies.md";

        /// <summary>The PHB epic destinies that have a power (Eternal Seeker prints none).</summary>
        public static readonly string[] PhbDestinies = { "Archmage", "Deadly Trickster", "Demigod" };

        public static bool TakeFromPathFile(CorpusPower p) =>
            (p.Heading.Contains("(PHB p.") && PhbPaths.Contains(p.Owner) || p.Heading.Contains("(PHB2 p.") && Phb2Paths.Contains(p.Owner))
            && (p.KindLabel == "Attack" || p.KindLabel == "Utility");

        /// <summary>The highest power level imported: heroic, paragon and epic tiers (Brief 12 §6 L5).</summary>
        public const int MaxLevel = 30;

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
            "Memory of a Thousand Lifetimes — Deva Racial Power (PHB2 p. 8)",
            "Fade Away — Gnome Racial Power (PHB2 p. 10)",
            "Stone’s Endurance — Goliath Racial Power (PHB2 p. 12)",
            "Furious Assault — Half-Orc Racial Utility (HOFK p. 258)",
            "Longtooth Shifting — Shifter Racial Power (PHB2 p. 16)",
            "Razorclaw Shifting — Shifter Racial Power (PHB2 p. 16)",
        };

        /// <summary>Whether a block from a class file is imported: PHB attack and utility powers up to
        /// <see cref="MaxLevel"/> and PHB feature powers (wizard cantrips are out of scope, Brief 07 D8).</summary>
        public static bool TakeFromClassFile(CorpusPower p) =>
            (p.Heading.Contains("(PHB p.") || (p.Heading.Contains("(PHB2 p.") && Phb2Classes.Contains(p.Owner))) && (((p.KindLabel == "Attack" || p.KindLabel == "Utility") && p.Level >= 1 && p.Level <= MaxLevel)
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
            "rogue-mob-mentality", "rogue-great-leap", "warlock-beguiling-tongue", "warlock-ambassador-imp", "warlock-spider-climb", "warlock-shadow-veil",
            "rogue-foil-the-lock", "wizard-feather-fall", "wizard-jump", "wizard-disguise-self", "wizard-levitate",
            "wizard-mordenkainens-mansion",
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
                    // Precision cut's header says "Personal", but it is a weapon attack on an adjacent creature.
                    if (def.Id == "swordmaster-precision-cut") def.Range = new RangeDefinition { Kind = RangeKind.MeleeWeapon };
                    result.Add(def);
                }
            }
            foreach (var f in ClassFiles) Take(ClassRoot + f, TakeFromClassFile);
            Take(ClassRoot + RaceFile, TakeFromRaceFile);
            foreach (var f in PathFiles) Take(ClassRoot + f, TakeFromPathFile);
            Take(ClassRoot + DestinyFile, p => (p.Heading.Contains("(PHB p.") && PhbDestinies.Contains(p.Owner)
                                               || p.Heading.Contains("(PHB2 p.") && Phb2Destinies.Contains(p.Owner)) && p.KindLabel == "Utility");
            return result;
        }

        /// <summary>The content file a power is written to.</summary>
        public static string OutputFile(PowerDefinition p) =>
            p.Kind == PowerKind.Racial ? "powers/racial.json"
            : PhbPaths.Concat(Phb2Paths).Any(n => PowerImport.Slug(n) == p.Owner) ? "powers/paragon-paths.json"
            : PhbDestinies.Concat(Phb2Destinies).Any(n => PowerImport.Slug(n) == p.Owner) ? "powers/epic-destinies.json"
            : $"powers/{p.Owner}.json";
    }
}
