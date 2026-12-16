using System.Collections.Generic;

namespace DnD4e.Core.Content
{
    /// <summary>What completing a ritual does; each is carried out by the exploration session.</summary>
    public enum RitualEffect
    {
        ComprehendLanguage,
        GentleRepose,
        DetectSecretDoors,
        EnchantMagicItem,
        Knock,
        BrewPotion,
        CureDisease,
        DisenchantMagicItem,
        RaiseDead,
    }

    /// <summary>
    /// A ritual's entry. Ref: 05_feats_and_rituals/05_rituals_and_martial_practices.md "How to Read a Ritual (PHB p. 299–300)".
    /// </summary>
    public sealed class RitualDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>The level needed to perform it from a book or to copy it.</summary>
        public int Level { get; set; }
        public string Category { get; set; }
        /// <summary>Time to perform, in minutes; half from a scroll.</summary>
        public int Minutes { get; set; }
        public string Duration { get; set; }
        /// <summary>Component cost in gp; 0 where the entry says "Special".</summary>
        public int ComponentGp { get; set; }
        /// <summary>Market price: copying it into a book, or a scroll.</summary>
        public int PriceGp { get; set; }
        /// <summary>Skill ids; the key skill sets the component type and the check.</summary>
        public List<string> KeySkills { get; set; } = new List<string>();
        /// <summary>False for "(no check)".</summary>
        public bool Check { get; set; }
        /// <summary>Healing surges it costs.</summary>
        public int Surges { get; set; }
        public RitualEffect Effect { get; set; }
        public List<string> Text { get; set; } = new List<string>();
        public string Note { get; set; }
        public SourceRef Source { get; set; }
    }
}
