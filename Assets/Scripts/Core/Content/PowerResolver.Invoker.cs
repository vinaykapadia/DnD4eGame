using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Content
{
    public static partial class PowerResolver
    {
        private sealed partial class Context
        {
            /// <summary>How many enemies the power was aimed at (Covenant of Wrath's bonus).</summary>
            public int EnemiesChosen;

            /// <summary>True if a bloodied ally of the user (not the user) is next to the target. Ref: invoker.md "Avenging Light".</summary>
            private bool BloodiedAllyNextTo(Combatant target) =>
                _grid.IsPlaced(target) && _grid.Combatants.Any(c => c != _user && c != target && c.IsAllyOf(_user)
                    && c.HitPoints.State != LifeState.Dead && c.HitPoints.IsBloodied && _grid.IsPlaced(c)
                    && GridGeometry.Adjacent(_grid.SpaceOf(c), _grid.SpaceOf(target)));

            /// <summary>
            /// Covenant of Wrath's manifestation: "when you use a divine encounter or daily attack power, you gain a bonus to the
            /// damage roll equal to 1 for each enemy you attack with the power". Ref: invoker.md "Divine Covenant (PHB2 p. 101)".
            /// </summary>
            private int InvokerExtraDamage(Combatant target, bool crit, List<string> notes)
            {
                if (_power?.Attack == null || !_power.HasKeyword("Divine")) return 0;
                int total = 0;
                // Preserver's Vengeance feat: +2 to damage rolls with divine attack powers while a bloodied ally is within 5 squares.
                // Ref: 05_feats_and_rituals/03_feats_paragon_epic_part1of2.md "Preserver's Vengeance (PHB2 p. 191)".
                if (_user.HasFeat("preservers-vengeance") && _grid.IsPlaced(_user) && _grid.Combatants.Any(c => c != _user && c.IsAllyOf(_user)
                        && c.HitPoints.State != LifeState.Dead && c.HitPoints.IsBloodied && _grid.IsPlaced(c)
                        && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= 5))
                {
                    total += 2;
                    notes.Add("+2 Preserver's Vengeance");
                }
                if (!_user.Has(ClassFeature.CovenantOfWrath)) return total;
                if (_power.Usage != PowerUsage.Encounter && _power.Usage != PowerUsage.Daily) return total;
                int enemies = EnemiesChosen;
                if (enemies > 0) notes.Add($"+{enemies} Covenant of Wrath");
                return total + enemies;
            }
        }
    }
}
