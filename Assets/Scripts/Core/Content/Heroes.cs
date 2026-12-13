using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Content
{
    /// <summary>Class features that rules code implements (Brief 06 §4 D5). Ref: fighter.md "Fighter Class Features (PHB p. 76)".</summary>
    public enum ClassFeature
    {
        /// <summary>Mark every enemy you attack; interrupt with a melee basic attack when a marked, adjacent enemy shifts or attacks someone else.</summary>
        CombatChallenge,
        /// <summary>+Wisdom modifier to opportunity attacks; an enemy you hit with one stops moving.</summary>
        CombatSuperiority,
        /// <summary>+1 to weapon attack rolls with a one-handed weapon.</summary>
        FighterWeaponTalentOneHanded,
        /// <summary>+1 to weapon attack rolls with a two-handed weapon.</summary>
        FighterWeaponTalentTwoHanded,
    }

    /// <summary>A class's fixed numbers from its traits table.</summary>
    public sealed class ClassDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Role { get; set; }
        public string PowerSource { get; set; }
        public int HitPointsAtFirstLevel { get; set; }
        public int HitPointsPerLevel { get; set; }
        public int HealingSurgesPerDay { get; set; }
        public Dictionary<DefenseKind, int> DefenseBonuses { get; set; } = new Dictionary<DefenseKind, int>();
        public SourceRef Source { get; set; }
    }

    /// <summary>
    /// A ready-made adventurer. Its numbers are derived from its class, ability scores and equipment by
    /// <see cref="HeroFactory"/>, not written down, so they can't disagree with the rules.
    /// </summary>
    public sealed class HeroDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Class { get; set; }
        public int Level { get; set; } = 1;
        public Dictionary<Ability, int> AbilityScores { get; set; } = new Dictionary<Ability, int>();
        /// <summary>Base speed before armor. Normally from the race.</summary>
        public int BaseSpeed { get; set; }
        public CreatureSize Size { get; set; } = CreatureSize.Medium;
        public string Weapon { get; set; }
        public bool WieldTwoHanded { get; set; }
        public string Armor { get; set; }
        public string Shield { get; set; }
        /// <summary>Power ids from the content library (class powers and basic attacks).</summary>
        public List<string> Powers { get; set; } = new List<string>();
        public List<ClassFeature> Features { get; set; } = new List<ClassFeature>();
        /// <summary>Why this hero looks the way it does (it is a design choice, not a corpus entry).</summary>
        public string Design { get; set; }
    }

    /// <summary>
    /// Builds an adventurer's numbers. Ref: 00_creation_powers_hybrid_multiclass.md "Filling in the Numbers (RC pp. 79–80)";
    /// fighter.md class traits table (PHB p. 75).
    /// </summary>
    public static class HeroFactory
    {
        public static Combatant Create(HeroDefinition hero, ContentLibrary library, string side = "party", string instanceId = null)
        {
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            if (library == null) throw new ArgumentNullException(nameof(library));
            var cls = library.Class(hero.Class);
            int con = Score(hero, Ability.Constitution);
            int conMod = Rules.RulesMath.AbilityModifier(con);
            int halfLevel = Rules.RulesMath.FloorDiv(hero.Level, 2);

            int hp = cls.HitPointsAtFirstLevel + con + cls.HitPointsPerLevel * (hero.Level - 1);
            int surges = cls.HealingSurgesPerDay + conMod;
            var c = new Combatant(instanceId ?? hero.Id, new HitPoints(hp, isAdventurer: true, surges))
            {
                Side = side,
                DefinitionId = hero.Id,
                Level = hero.Level,
                Role = cls.Role ?? "",
                Size = hero.Size,
                DexterityScore = Score(hero, Ability.Dexterity),
            };
            foreach (var kv in hero.AbilityScores) c.AbilityScores[kv.Key] = kv.Value;

            var armor = hero.Armor != null ? library.ArmorById(hero.Armor) : null;
            var shield = hero.Shield != null ? library.Shield(hero.Shield) : null;
            c.MainWeapon = hero.Weapon != null ? library.Weapon(hero.Weapon) : null;
            c.WieldingTwoHanded = hero.WieldTwoHanded || (c.MainWeapon?.TwoHanded ?? false);
            c.Shield = shield;

            int Mod(Ability a) => c.AbilityModifier(a);
            int Bonus(DefenseKind k) => cls.DefenseBonuses.TryGetValue(k, out var b) ? b : 0;
            bool lightOrNone = armor == null || !armor.Heavy;
            int shieldBonus = shield?.Bonus ?? 0;
            c.BaseDefenses = new DefenseValues
            {
                AC = 10 + halfLevel + (armor?.Bonus ?? 0) + shieldBonus
                     + (lightOrNone ? Math.Max(Mod(Ability.Dexterity), Mod(Ability.Intelligence)) : 0) + Bonus(DefenseKind.AC),
                Fortitude = 10 + halfLevel + Math.Max(Mod(Ability.Strength), Mod(Ability.Constitution)) + Bonus(DefenseKind.Fortitude),
                Reflex = 10 + halfLevel + Math.Max(Mod(Ability.Dexterity), Mod(Ability.Intelligence)) + shieldBonus + Bonus(DefenseKind.Reflex),
                Will = 10 + halfLevel + Math.Max(Mod(Ability.Wisdom), Mod(Ability.Charisma)) + Bonus(DefenseKind.Will),
            };
            c.InitiativeModifier = halfLevel + Mod(Ability.Dexterity);
            // Armor speed penalties are negative numbers in the table (PHB p. 214).
            c.Speed = Math.Max(1, hero.BaseSpeed + (armor?.SpeedPenalty ?? 0));

            foreach (var f in hero.Features) c.Features.Add(f);
            foreach (var id in hero.Powers)
            {
                var p = library.Power(id);
                c.PowerDefinitions.Add(p);
                c.Powers.Register(p.Id, p.Usage, p.RechargeOn.ToArray());
                if (p.UsesPerEncounter > 0) c.Powers.SetUsesPerEncounter(p.Id, p.UsesPerEncounter);
            }
            return c;
        }

        private static int Score(HeroDefinition h, Ability a) => h.AbilityScores.TryGetValue(a, out var v) ? v : 10;
    }
}
