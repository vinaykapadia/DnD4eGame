using System;
using System.Collections.Generic;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// The numbers behind the sorcerer's Dragon Magic and Wild Magic. Ref: Docs/RulesCorpus/04_character_creation_and_classes/03_classes_arcane/sorcerer.md
    /// "Dragon Magic (PHB2 p. 137)", "Wild Magic (PHB2 p. 137)".
    /// </summary>
    public static class SorcererRules
    {
        /// <summary>The key in a combatant's PathChoices holding the damage type of its Dragon Soul or Wild Soul.</summary>
        public const string SoulChoice = "soul-type";

        /// <summary>The damage types a Dragon Soul can be (Wild Soul can be any of the ten).</summary>
        public static readonly HashSet<string> DragonSoulTypes = new HashSet<string>(StringComparer.Ordinal)
            { "acid", "cold", "fire", "lightning", "poison", "thunder" };

        /// <summary>Resist 5 (10 at 11th level, 15 at 21st).</summary>
        public static int SoulResistance(int level) => level >= 21 ? 15 : level >= 11 ? 10 : 5;

        /// <summary>Improved Dragon Soul (PHB2 p. 185): + 2 (5 at 11th level, 10 at 21st).</summary>
        public static int SoulResistance(int level, bool improved) =>
            SoulResistance(level) + (improved ? (level >= 21 ? 10 : level >= 11 ? 5 : 2) : 0);

        /// <summary>Draconic Power and Chaos Power: the ability modifier, + 2 at 11th level, + 4 at 21st.</summary>
        public static int PowerBonus(int level) => level >= 21 ? 4 : level >= 11 ? 2 : 0;
    }
}
