using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;

namespace DnD4e.Core.Combat
{
    /// <summary>The PHB epic tier feats that change how attacks are resolved (03_feats_paragon_epic, PHB pp. 206-207).</summary>
    public static class EpicFeats
    {
        private static readonly (string Feat, string[] Groups)[] Masteries =
        {
            ("axe-mastery", new[] { "Axe" }), ("bludgeon-mastery", new[] { "Hammer", "Mace", "Staff" }), ("flail-mastery", new[] { "Flail" }),
            ("heavy-blade-mastery", new[] { "Heavy blade" }), ("light-blade-mastery", new[] { "Light blade" }),
            ("pick-mastery", new[] { "Pick" }), ("spear-mastery", new[] { "Spear" }),
        };

        /// <summary>The weapon mastery feats: a melee weapon attack with the group scores a critical hit on 19-20.</summary>
        public static int CritMin(Combatant user, PowerDefinition power, WeaponDefinition weapon)
        {
            if (weapon == null || power == null || !power.HasKeyword("Weapon") && !power.BasicAttack || power.Range?.AttackKind != Grid.AttackKind.Melee) return 20;
            return Masteries.Any(m => user.HasFeat(m.Feat) && m.Groups.Any(g => weapon.Groups.Any(w => string.Equals(w, g, System.StringComparison.OrdinalIgnoreCase)))) ? 19 : 20;
        }
    }
}
