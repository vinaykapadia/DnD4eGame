using System;
using System.Collections.Generic;
using System.Linq;

namespace DnD4e.Core.Rules
{
    public enum EncounterDifficulty
    {
        /// <summary>Party level −1 or lower (the rules call −1 and −2 easy).</summary>
        Easy,
        /// <summary>Party level or +1.</summary>
        Standard,
        /// <summary>Party level +2 to +4.</summary>
        Hard,
        /// <summary>More than party level +4: past what the rules call hard.</summary>
        BeyondHard,
    }

    /// <summary>
    /// The encounter XP budget (Brief 09 §2): the budget is the number of characters × the XP per character at the
    /// encounter's level; an encounter whose XP falls between two levels' budgets is the lower level.
    /// Ref: Docs/RulesCorpus/03_math_and_design_chassis.md §1 "Building a Combat Encounter (RC pp. 285–288)",
    /// "Encounter Level (DMG p. 56–57)", "Spending Your XP Budget (DMG p. 57)".
    /// </summary>
    public static class EncounterBudget
    {
        // XP per character for encounter levels 1–40 (RC pp. 285–288 table).
        private static readonly int[] PerCharacter =
        {
            100, 125, 150, 175, 200, 250, 300, 350, 400, 500,
            600, 700, 800, 1000, 1200, 1400, 1600, 2000, 2400, 2800,
            3200, 4150, 5100, 6050, 7000, 9000, 11000, 13000, 15000, 19000,
            23000, 27000, 31000, 39000, 47000, 55000, 63000, 79000, 95000, 111000,
        };

        public const int MaxLevel = 40;

        public static int XpPerCharacter(int level)
        {
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            return PerCharacter[level - 1];
        }

        /// <summary>The XP budget for <paramref name="characters"/> characters at encounter level <paramref name="level"/>.</summary>
        public static int Budget(int level, int characters) => XpPerCharacter(level) * characters;

        /// <summary>
        /// The encounter's level for a party of <paramref name="characters"/>: the highest level whose budget the XP reaches.
        /// 0 when it is below the level 1 budget (the table has no lower level).
        /// </summary>
        public static int EncounterLevel(int totalXp, int characters)
        {
            if (characters < 1) throw new ArgumentOutOfRangeException(nameof(characters));
            int level = 0;
            for (int l = 1; l <= MaxLevel && Budget(l, characters) <= totalXp; l++) level = l;
            return level;
        }

        public static EncounterDifficulty Difficulty(int encounterLevel, int partyLevel)
        {
            int d = encounterLevel - partyLevel;
            if (d < 0) return EncounterDifficulty.Easy;
            if (d <= 1) return EncounterDifficulty.Standard;
            if (d <= 4) return EncounterDifficulty.Hard;
            return EncounterDifficulty.BeyondHard;
        }

        /// <summary>The party's level: the average of its characters' levels, rounded (all heroes are level 1 for now).</summary>
        public static int PartyLevel(IEnumerable<int> levels)
        {
            var list = levels.ToList();
            if (list.Count == 0) throw new ArgumentException("an empty party has no level");
            return (int)Math.Round(list.Average(), MidpointRounding.AwayFromZero);
        }

        public static string Describe(EncounterDifficulty d) => d switch
        {
            EncounterDifficulty.Easy => "easy",
            EncounterDifficulty.Standard => "standard",
            EncounterDifficulty.Hard => "hard",
            _ => "harder than hard",
        };
    }
}
