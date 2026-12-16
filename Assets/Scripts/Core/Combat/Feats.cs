using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// What heroes' feats do in a fight. A feat's numbers live in the content file (<see cref="FeatEffect"/>); the feats that
    /// change how an attack, defense or move is worked out are carried out here, found by the feat's id. Monsters have no feats.
    /// Ref: Docs/RulesCorpus/05_feats_and_rituals/02_feats_heroic_part1of3.md, part2of3.md, part3of3.md (the current printing of each feat).
    /// </summary>
    public static class FeatsInCombat
    {
        private static bool InGroup(WeaponDefinition w, string group) =>
            w != null && w.Groups.Any(g => string.Equals(g, group, StringComparison.OrdinalIgnoreCase));

        private static IEnumerable<(FeatEffect effect, FeatPick pick, FeatDefinition feat)> Effects(Combatant c, FeatEffectKind kind)
        {
            for (int i = 0; i < c.Feats.Count && i < c.FeatDefinitions.Count; i++)
            {
                var def = c.FeatDefinitions[i];
                if (def == null) continue;
                foreach (var e in def.Effects.Where(e => e.Kind == kind)) yield return (e, c.Feats[i], def);
            }
        }

        // ------------------------------------------------------------------ Attack rolls

        /// <summary>
        /// Feat bonuses to an attack roll that don't depend on the target: Combat Reflexes and Blade Opportunist on opportunity
        /// attacks (PHB pp. 194), Hellfire Blood's bonus for fire and fear powers, Power Attack's penalty (PHB p. 199).
        /// </summary>
        public static IEnumerable<(int amount, string source)> AttackBonuses(Combatant user, PowerDefinition power, WeaponDefinition weapon,
            ResolveOptions options, bool melee)
        {
            if (user.Feats.Count == 0) yield break;
            if (options != null && options.OpportunityAttack)
            {
                // Combat Reflexes: "+1 bonus to opportunity attack rolls". Blade Opportunist: "+2 bonus to opportunity attack
                // rolls with a heavy blade or a light blade".
                if (user.HasFeat("combat-reflexes")) yield return (1, "Combat Reflexes");
                if (user.HasFeat("blade-opportunist") && weapon != null && (InGroup(weapon, "Heavy blade") || InGroup(weapon, "Light blade")))
                    yield return (2, "Blade Opportunist");
            }
            foreach (var (e, _, def) in Effects(user, FeatEffectKind.KeywordBonus))
                if (e.AttackAmount != 0 && power.Keywords.Any(k => e.Keywords.Any(w => string.Equals(w, k, StringComparison.OrdinalIgnoreCase))))
                    yield return (e.AttackAmount, def.Name);
            if (UsesPowerAttack(user, options) && melee) yield return (-2, "Power Attack");
        }

        /// <summary>Power Attack is in use for this attack: the hero has the feat and chose it (the action bar toggle, or the attack's own option).</summary>
        public static bool UsesPowerAttack(Combatant user, ResolveOptions options) =>
            user.HasFeat("power-attack") && (user.PowerAttackOn || (options != null && options.PowerAttack));

        /// <summary>Nimble Blade: "+1 bonus to attack rolls" with a light blade while having combat advantage (PHB p. 199).</summary>
        public static int NimbleBlade(Combatant user, WeaponDefinition weapon, bool combatAdvantage) =>
            combatAdvantage && user.HasFeat("nimble-blade") && InGroup(weapon, "Light blade") ? 1 : 0;

        /// <summary>
        /// Wintertouched: a creature vulnerable to cold is attacked with combat advantage by a cold power (PHB p. 201).
        /// </summary>
        public static bool Wintertouched(Combatant user, Combatant target, PowerDefinition power) =>
            user.HasFeat("wintertouched") && power != null && power.Attack != null && power.HasKeyword("Cold")
            && (target.Traits.VulnerabilityAgainst(DamageTypes.Cold) > 0 || target.Effects.Any(e => e.TypeVulnerability > 0 && (e.TypeVulnerabilityTypes & DamageTypes.Cold) != 0));

        /// <summary>
        /// Action Surge: "+3 bonus to attack rolls you make during any action you gained by spending an action point" (PHB p. 193).
        /// The extra action isn't told apart from the others, so the bonus goes to the next attack power the user uses with an
        /// action of the kind the action point bought. Returns true once, for the use that takes it.
        /// </summary>
        public static bool TakeActionSurge(Combatant user, PowerDefinition power, ResolveOptions options)
        {
            if (!user.HasFeat("action-surge") || user.Feature.ActionSurgeFor == null || (options != null && options.OpportunityAttack)) return false;
            var wanted = user.Feature.ActionSurgeFor.Value;
            bool match = (wanted == ActionType.Standard && power.Action == PowerAction.Standard)
                         || (wanted == ActionType.Minor && power.Action == PowerAction.Minor)
                         || (wanted == ActionType.Move && power.Action == PowerAction.Move);
            if (!match) return false;
            user.Feature.ActionSurgeFor = null;
            return true;
        }

        // ------------------------------------------------------------------ Damage rolls

        /// <summary>
        /// Feat bonuses to the damage roll of an attack: Weapon Focus and the racial weapon feats (+1/+2/+3 or +2 with a weapon group),
        /// Two-Weapon Fighting, the keyword feats (Astral Fire, Burning Blizzard, Dark Fury, Raging Storm, Hellfire Blood), Dragonborn
        /// Frenzy while bloodied, Powerful Charge on a charge, and Power Attack when the attack hits.
        /// </summary>
        public static IEnumerable<(int amount, string source)> DamageBonuses(Combatant user, PowerDefinition power, WeaponDefinition weapon,
            ResolveOptions options, bool melee, bool hit)
        {
            if (user.Feats.Count == 0) yield break;
            bool weaponAttack = power.HasKeyword("Weapon") && weapon != null;
            foreach (var (e, pick, def) in Effects(user, FeatEffectKind.WeaponDamage))
            {
                if (!weaponAttack) continue;
                bool applies = e.UsesChoice ? pick.Choice != null && InGroup(weapon, pick.Choice)
                    : e.WeaponGroups.Any(g => InGroup(weapon, g)) || e.Weapons.Any(w => string.Equals(w, weapon.Id, StringComparison.OrdinalIgnoreCase));
                if (applies) yield return (e.AmountAt(user.Level), def.Name);
            }
            // Two-Weapon Fighting: "While wielding a melee weapon in each hand, +1 to the damage rolls of weapon attacks that you
            // make with a melee weapon."
            if (weaponAttack && melee && user.HasFeat("two-weapon-fighting") && WieldsTwoMeleeWeapons(user)) yield return (1, "Two-Weapon Fighting");
            foreach (var (e, _, def) in Effects(user, FeatEffectKind.KeywordBonus))
                if (e.Amount != 0 && power.Keywords.Any(k => e.Keywords.Any(w => string.Equals(w, k, StringComparison.OrdinalIgnoreCase))))
                    yield return (e.AmountAt(user.Level), def.Name);
            if (user.HasFeat("dragonborn-frenzy") && user.HitPoints.IsBloodied) yield return (2, "Dragonborn Frenzy");
            if (options != null && options.Charge && user.HasFeat("powerful-charge")) yield return (2, "Powerful Charge");
            // Potent Challenge: "add your Constitution modifier to the damage roll" of the Combat Challenge attack, two-handed weapons only.
            if (hit && options != null && options.CombatChallenge && user.HasFeat("potent-challenge") && weaponAttack && weapon.TwoHanded)
                yield return (Math.Max(0, user.AbilityModifier(Ability.Constitution)), "Potent Challenge");
            if (hit && melee && UsesPowerAttack(user, options))
            {
                // Level 1-10: +2 (+3 with a two-handed weapon); 11-20: +4 (+6); 21-30: +6 (+9).
                int tier = user.Level >= 21 ? 3 : user.Level >= 11 ? 2 : 1;
                yield return (weaponAttack && weapon.TwoHanded ? 3 * tier : 2 * tier, "Power Attack");
            }
        }

        /// <summary>Back to the Wall and Sweeping Flail: attack bonuses that depend on the square or the target.</summary>
        public static int TargetAttackBonus(BattleGrid grid, Combatant user, Combatant target, WeaponDefinition weapon, bool melee,
            List<(int Value, string Why)> parts)
        {
            int total = 0;
            void Add(int n, string why) { total += n; parts.Add((n, why)); }
            if (user.Feats.Count == 0 || !melee) return 0;
            if (user.HasFeat("back-to-the-wall") && NextToWall(grid, user)) Add(1, "Back to the Wall");
            if (user.HasFeat("sweeping-flail") && weapon != null && InGroup(weapon, "Flail") && target.Shield != null) Add(2, "Sweeping Flail");
            return total;
        }

        /// <summary>Adjacent to a wall: a square of blocking terrain touching the creature's space.</summary>
        public static bool NextToWall(BattleGrid grid, Combatant c)
        {
            if (grid == null || !grid.IsPlaced(c)) return false;
            var s = grid.SpaceOf(c);
            for (int y = s.Y - 1; y <= s.Y + s.Height; y++)
            for (int x = s.X - 1; x <= s.X + s.Width; x++)
            {
                var p = new GridPos(x, y);
                if (!s.Contains(p) && grid.InBounds(GridRect.Square(p)) && grid[p].Blocking) return true;
            }
            return false;
        }

        /// <summary>Damage bonuses that depend on the target or on where the attacker stands.</summary>
        public static IEnumerable<(int amount, string source)> TargetDamageBonuses(BattleGrid grid, Combatant user, Combatant target,
            PowerDefinition power, WeaponDefinition weapon, bool melee)
        {
            if (user.Feats.Count == 0) yield break;
            bool weaponAttack = power.HasKeyword("Weapon") && weapon != null;
            if (melee && target.HitPoints.IsBloodied && user.HasFeat("blood-thirst")) yield return (2, "Blood Thirst");
            if (melee && user.HasFeat("back-to-the-wall") && NextToWall(grid, user)) yield return (1, "Back to the Wall");
            if (weaponAttack && target.Size >= CreatureSize.Large && InGroup(weapon, "Light blade") && user.HasFeat("light-blade-precision"))
                yield return (2, "Light Blade Precision");
            // Sly Hunter: a bow against a target with no creature within 3 squares of it.
            if (weaponAttack && InGroup(weapon, "Bow") && user.HasFeat("sly-hunter") && grid.IsPlaced(target)
                && !grid.Combatants.Any(c => c != target && c.HitPoints.State != LifeState.Dead && grid.IsPlaced(c)
                    && Targeting.Range(grid, grid.SpaceOf(target), grid.SpaceOf(c)) <= 3))
                yield return (3, "Sly Hunter");
            if (weaponAttack && InGroup(weapon, "Crossbow") && user.HasFeat("steady-shooter") && grid.IsPlaced(user)
                && user.Feature.StoodAt is GridPos stood && stood.Equals(grid.PositionOf(user)))
                yield return (3, "Steady Shooter");
        }

        /// <summary>A melee weapon in each hand (Two-Weapon Fighting and Defense).</summary>
        public static bool WieldsTwoMeleeWeapons(Combatant c) =>
            c.MainWeapon != null && c.OffHandWeapon != null && !c.MainWeapon.Ranged && !c.OffHandWeapon.Ranged;

        // ------------------------------------------------------------------ Defenses

        /// <summary>
        /// Feat bonuses to the defense an attack targets: Two-Weapon Defense (+1 shield bonus to AC and Reflex), Defensive Mobility
        /// (+2 to AC against opportunity attacks), Dodge Giants (+1 to AC and Reflex against Large or larger attackers) and Lost in
        /// the Crowd (+2 to AC next to two or more larger enemies). Each is a separate bonus, so they add.
        /// </summary>
        public static IEnumerable<(int amount, BonusType type, string source)> DefenseBonuses(BattleGrid grid, Combatant defender, Combatant attacker,
            DefenseKind defense, ResolveOptions options, AttackKind kind = AttackKind.Melee)
        {
            if (defender.Feats.Count == 0) yield break;
            // Combat Anticipation: +1 feat bonus to all defenses against ranged, area and close attacks.
            if (kind != AttackKind.Melee && defender.HasFeat("combat-anticipation")) yield return (1, BonusType.Feat, "Combat Anticipation");
            // Defensive Advantage: +2 to AC against an enemy you have combat advantage against.
            if (defense == DefenseKind.AC && attacker != null && defender.HasFeat("defensive-advantage") && grid != null && grid.IsPlaced(defender)
                && grid.IsPlaced(attacker) && AttackContext.HasCombatAdvantage(grid, defender, attacker, AttackKind.Melee))
                yield return (2, BonusType.Untyped, "Defensive Advantage");
            bool acOrReflex = defense == DefenseKind.AC || defense == DefenseKind.Reflex;
            if (acOrReflex && defender.HasFeat("two-weapon-defense") && WieldsTwoMeleeWeapons(defender)) yield return (1, BonusType.Shield, "Two-Weapon Defense");
            if (defense == DefenseKind.AC && options != null && options.OpportunityAttack && defender.HasFeat("defensive-mobility"))
                yield return (2, BonusType.Untyped, "Defensive Mobility");
            if (acOrReflex && attacker != null && attacker.Size >= CreatureSize.Large && defender.HasFeat("dodge-giants"))
                yield return (1, BonusType.Untyped, "Dodge Giants");
            if (defense == DefenseKind.AC && defender.HasFeat("lost-in-the-crowd") && grid != null && grid.IsPlaced(defender))
            {
                var space = grid.SpaceOf(defender);
                int larger = grid.Combatants.Count(c => c != defender && !c.IsAllyOf(defender) && c.HitPoints.State != LifeState.Dead
                                                        && grid.IsPlaced(c) && c.Size > defender.Size && GridGeometry.Adjacent(space, grid.SpaceOf(c)));
                if (larger >= 2) yield return (2, BonusType.Untyped, "Lost in the Crowd");
            }
        }

        // ------------------------------------------------------------------ Races

        /// <summary>
        /// Enlarged Dragon Breath: dragon breath "can blast 5 instead of blast 3" when the hero chooses (<see cref="Combatant.EnlargedBreathOn"/>).
        /// Other close blasts and bursts keep their printed size. Ref: PHB p. 195.
        /// </summary>
        public static int BlastSize(Combatant user, PowerDefinition p) =>
            (p.Id == "dragonborn-dragon-breath" && user.EnlargedBreathOn && user.HasFeat("enlarged-dragon-breath") ? 5 : p.Range.Size)
            // Resounding Thunder: +1 to the size of a thunder blast or burst.
            + (user.HasFeat("resounding-thunder") && p.HasKeyword("Thunder") && p.Range.Kind != RangeKind.AreaWall ? 1 : 0);

        /// <summary>Arcane Reach: how far from its own square a close arcane attack may start.</summary>
        public static int CloseOriginReach(Combatant user, PowerDefinition p) =>
            user.HasFeat("arcane-reach") && p.Attack != null && p.HasKeyword("Arcane")
            && (p.Range.Kind == RangeKind.CloseBlast || p.Range.Kind == RangeKind.CloseBurst) ? 2 : 0;

        /// <summary>
        /// Group Insight: a half-elf with the feat grants allies within 10 squares +1 to initiative checks; as a racial bonus it
        /// doesn't add up. Ref: PHB p. 195.
        /// </summary>
        public static int GroupInsightInitiative(BattleGrid grid, Combatant c)
        {
            if (grid == null || !grid.IsPlaced(c)) return 0;
            var here = grid.SpaceOf(c);
            return grid.Combatants.Any(h => h != c && h.IsAllyOf(c) && h.HasFeat("group-insight") && h.HitPoints.State != LifeState.Dead
                                            && grid.IsPlaced(h) && Targeting.Range(grid, grid.SpaceOf(h), here) <= 10) ? 1 : 0;
        }

        // ------------------------------------------------------------------ Movement and range

        /// <summary>Fast Runner: "+2 bonus to speed when you charge or run" (PHB p. 195).</summary>
        public static int SpeedBonus(Combatant mover, MoveMode mode) =>
            ((mode == MoveMode.Charge || mode == MoveMode.Run) && mover.HasFeat("fast-runner") ? 2 : 0)
            // Half-orc Swift Charge: +2 speed when charging (01a_races.md "Half-Orc (HOFK p. 258)").
            + (mode == MoveMode.Charge && RacesInCombat.Has(mover, Content.RaceTrait.SwiftCharge) ? 2 : 0);

        /// <summary>
        /// Far Shot adds 5 squares to both ranges of a projectile weapon (a bow, a crossbow or a sling); Far Throw adds 2 to a thrown
        /// weapon (a dagger or a javelin). Ref: PHB pp. 195.
        /// </summary>
        public static int RangeBonus(Combatant user, WeaponDefinition weapon)
        {
            if (weapon == null || user == null || user.Feats.Count == 0 || weapon.NormalRange == null) return 0;
            bool thrown = weapon.HasProperty("Light thrown") || weapon.HasProperty("Heavy thrown");
            if (thrown) return user.HasFeat("far-throw") ? 2 : 0;
            return weapon.Ranged && weapon.Category != WeaponCategory.Improvised && user.HasFeat("far-shot") ? 5 : 0;
        }

        public static int NormalRange(Combatant user, WeaponDefinition weapon) => (weapon?.NormalRange ?? 0) + RangeBonus(user, weapon);
        public static int LongRange(Combatant user, WeaponDefinition weapon) => (weapon?.LongRange ?? 0) + RangeBonus(user, weapon);
    }
}
