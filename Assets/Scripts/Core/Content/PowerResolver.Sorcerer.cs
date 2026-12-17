using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    public static partial class PowerResolver
    {
        private sealed partial class Context
        {
            /// <summary>
            /// Draconic Power and Chaos Power: "bonus to damage rolls of arcane powers equal to your Strength (Dragon Magic) or
            /// Dexterity (Wild Magic) modifier, + 2 at 11th level, + 4 at 21st". Ref: sorcerer.md "Dragon Magic (PHB2 p. 137)",
            /// "Wild Magic (PHB2 p. 137)".
            /// </summary>
            private int SorcererExtraDamage(List<string> notes)
            {
                if (_power?.Attack == null || !_power.HasKeyword("Arcane")) return 0;
                Ability ability;
                if (_user.Has(ClassFeature.DragonMagic)) ability = Ability.Strength;
                else if (_user.Has(ClassFeature.WildMagic)) ability = Ability.Dexterity;
                else return 0;
                int bonus = _user.AbilityModifier(ability) + SorcererRules.PowerBonus(_user.Level);
                if (bonus != 0) notes.Add($"{(bonus > 0 ? "+" : "")}{bonus} {(ability == Ability.Strength ? "Draconic Power" : "Chaos Power")}");
                return bonus;
            }

            /// <summary>The damage type this arcane power ignores resistance to (Dragon Soul, Wild Soul), or none.</summary>
            private DamageTypes SoulType()
            {
                if (_power == null || !_power.HasKeyword("Arcane") || !_user.PathChoices.TryGetValue(SorcererRules.SoulChoice, out var soul)) return DamageTypes.None;
                return Enum.TryParse<DamageTypes>(soul, true, out var t) ? t : DamageTypes.None;
            }
        }
    }
}
