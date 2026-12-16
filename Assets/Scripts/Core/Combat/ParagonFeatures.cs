using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// The numbers paragon path features add to attacks and damage, and what spending an action point brings.
    /// Ref: 04_character_creation_and_classes/06_paragon_paths_and_epic_destinies/01_paths_martial.md, 02_paths_arcane.md,
    /// 03_paths_divine.md; the feature text of each is in Assets/Content/paragon/phb-paragon-paths.json.
    /// </summary>
    public static class ParagonFeatures
    {
        private static bool Standing(Combatant c) => c.HitPoints.State == LifeState.Conscious;

        private static int Distance(BattleGrid grid, Combatant a, Combatant b) => Targeting.Range(grid, grid.SpaceOf(a), grid.SpaceOf(b));

        private static bool Chosen(Combatant c, string id, string value) =>
            c.PathChoices.TryGetValue(id, out var v) && string.Equals(v, value, StringComparison.OrdinalIgnoreCase);

        /// <summary>The bonuses (and where they come from) that path features give an attack roll.</summary>
        public static int AttackBonus(BattleGrid grid, Combatant user, Combatant target, WeaponDefinition weapon, PowerDefinition power,
            List<(int Value, string Why)> parts)
        {
            int total = 0;
            void Add(int value, string why)
            {
                total += value;
                parts?.Add((value, why));
            }
            if (user.Has(ClassFeature.KenseiFocus) && power.HasKeyword("Weapon") && weapon != null && Chosen(user, "weapon", weapon.Id))
                Add(1, "Kensei Focus");
            if (user.Has(ClassFeature.DoomsayersOath) && user.HitPoints.IsBloodied && power.HasKeyword("Fear"))
                Add(2, "Doomsayer's Oath");
            if (user.Has(ClassFeature.BattlefieldExperience) && user.Feature.HasQuarry(target.Id))
                Add(1, "Battlefield Experience");
            // Honor and Glory: "allies get a +2 power bonus to attack rolls while adjacent to you".
            if (grid.IsPlaced(user) && grid.Combatants.Any(k => k != user && k.IsAllyOf(user) && Standing(k) && k.Has(ClassFeature.HonorAndGlory)
                    && grid.IsPlaced(k) && GridGeometry.Adjacent(grid.SpaceOf(k), grid.SpaceOf(user))))
                Add(2, "Honor and Glory");
            return total;
        }

        /// <summary>The lowest natural roll that is a critical hit, or 20.</summary>
        public static int CritMin(Combatant user, PowerDefinition power, WeaponDefinition weapon)
        {
            if (user.Has(ClassFeature.DaggerPrecision) && weapon?.Id == "dagger" && power.Kind == PowerKind.Attack
                && (power.Owner == "rogue" || power.Owner == "daggermaster"))
                return 18;
            if (user.Has(ClassFeature.IlluminatingAttacks) && power.HasKeyword("Radiant")
                && (power.Owner == "cleric" || power.Owner == "radiant-servant"))
                return 19;
            return 20;
        }

        /// <summary>Extra damage a hit deals from path features.</summary>
        public static int DamageBonus(BattleGrid grid, Combatant user, Combatant target, WeaponDefinition weapon, PowerDefinition power,
            bool opportunityAttack, bool crit, IRandomProvider random, List<string> notes)
        {
            int total = 0;
            void Add(int value, string why)
            {
                if (value <= 0) return;
                total += value;
                notes.Add($"{why} +{value}");
            }
            bool weaponAttack = power.HasKeyword("Weapon");
            if (user.Has(ClassFeature.KenseiMastery) && weaponAttack && weapon != null && Chosen(user, "weapon", weapon.Id))
                Add(4, "Kensei Mastery");
            if (user.Has(ClassFeature.DirtyFighting) && weaponAttack && (power.Owner == "fighter" || power.Owner == "pit-fighter"))
                Add(user.AbilityModifier(Ability.Wisdom), "Dirty Fighting");
            if (opportunityAttack && grid.IsPlaced(user))
                Add(grid.Combatants.Where(k => k.IsAllyOf(user) && Standing(k) && k.Has(ClassFeature.PressOfArms) && grid.IsPlaced(k)
                        && (k == user || Distance(grid, k, user) <= 3))
                    .Select(k => k.AbilityModifier(Ability.Charisma)).DefaultIfEmpty(0).Max(), "Press of Arms");
            // In Defense of Order: +2d6 radiant against demons and elementals the paladin challenges.
            if (user.Has(ClassFeature.InDefenseOfOrder) && target.MarkedBy == user.Id
                && (target.Keywords.Contains("demon") || target.Keywords.Contains("elemental")))
            {
                var dice = DiceExpression.Parse("2d6");
                Add(crit ? dice.Maximum : dice.Roll(random).Total, "In Defense of Order");
            }
            return total;
        }

        /// <summary>
        /// Slashing Wake: "once per turn, when you leave a square by teleporting, enemies adjacent to that square take damage
        /// equal to your Intelligence modifier".
        /// </summary>
        public static void SlashingWake(BattleGrid grid, Combatant c, GridRect left, List<string> log)
        {
            if (!c.Has(ClassFeature.SlashingWake) || c.Feature.SlashingWakeThisTurn) return;
            int amount = c.AbilityModifier(Ability.Intelligence);
            var caught = grid.Combatants.Where(e => !e.IsAllyOf(c) && e.HitPoints.State != LifeState.Dead && grid.IsPlaced(e)
                && GridGeometry.Adjacent(left, grid.SpaceOf(e))).ToList();
            if (amount <= 0 || caught.Count == 0) return;
            c.Feature.SlashingWakeThisTurn = true;
            foreach (var foe in caught)
            {
                var taken = foe.TakeDamage(new DamageInstance(amount, DamageTypes.None, DamageSource.Other));
                log.Add($"Slashing Wake: {foe.Id} takes {taken.Final} damage.");
            }
        }

        /// <summary>
        /// "When you spend an action point to take an extra action": the benefits that are a number or a condition. The ones that
        /// move, choose or regain something are in the session.
        /// </summary>
        public static List<string> ActionPointSpent(BattleGrid grid, Combatant c, IRandomProvider random, string turnId)
        {
            var log = new List<string>();
            if (grid == null || !grid.IsPlaced(c)) return log;
            var allies = grid.Combatants.Where(a => a != c && a.IsAllyOf(c) && Standing(a) && grid.IsPlaced(a)).ToList();
            var enemies = grid.Combatants.Where(e => !e.IsAllyOf(c) && e.HitPoints.State != LifeState.Dead && grid.IsPlaced(e)).ToList();
            bool Seen(Combatant a) => a.Conditions.CanSee && GridGeometry.LineOfSight(grid, grid.SpaceOf(a), grid.SpaceOf(c));
            Effect Until(Combatant on, string name) =>
                new Effect(name, c.Id, DurationKind.StartOfNextTurn, c.Id) { Beneficial = true };
            void Give(Combatant on, Effect e)
            {
                on.AddEffect(e, turnId);
                log.Add($"{on.Id}: {e.Name}.");
            }

            if (c.Has(ClassFeature.AttackBonusAction))
            {
                var e = Until(c, "+4 to attack rolls");
                e.AttackModifier = 4;
                Give(c, e);
            }
            if (c.Has(ClassFeature.SteelDefenseAction))
                foreach (var d in new[] { DefenseKind.AC, DefenseKind.Reflex })
                {
                    var e = Until(c, $"Steel Defense +4 {d}");
                    e.DefenseModifier = 4;
                    e.DefenseOnly = d;
                    Give(c, e);
                }
            if (c.Has(ClassFeature.FerociousReaction))
            {
                var e = Until(c, "Ferocious Reaction +4 defenses");
                e.DefenseModifier = 4;
                Give(c, e);
            }
            if (c.Has(ClassFeature.BeastStalkersAction) && c.Feature.QuarryId != null)
            {
                var e = Until(c, "+4 to attack the quarry");
                e.VersusId = c.Feature.QuarryId;
                e.VersusAttack = 4;
                Give(c, e);
            }
            if (c.Has(ClassFeature.BattleAction))
                foreach (var a in allies.Where(Seen))
                {
                    var e = Until(a, "Battle Action +1 to attack rolls");
                    e.AttackModifier = 1;
                    Give(a, e);
                }
            if (c.Has(ClassFeature.KnightCommandersAction))
                foreach (var a in allies.Where(Seen))
                {
                    var e = Until(a, "Knight Commander +1 defenses");
                    e.DefenseModifier = 1;
                    Give(a, e);
                }
            if (c.Has(ClassFeature.ExtraDamageAction))
                Give(c, new Effect($"+{c.Level / 2} damage this turn", c.Id, DurationKind.EndOfTurn, c.Id) { DamageModifier = c.Level / 2, Beneficial = true });
            if (c.Has(ClassFeature.BattleSurge))
                Give(c, new Effect("Battle Surge +5 AC against opportunity attacks", c.Id, DurationKind.EndOfEncounter, c.Id) { OpportunityAcBonus = 5, Beneficial = true });
            if (c.Has(ClassFeature.HospitalersAction))
                foreach (var a in allies.Where(a => Distance(grid, c, a) <= 5))
                {
                    int healed = a.Heal(c.AbilityModifier(Ability.Wisdom));
                    log.Add($"Hospitaler's Action: {a.Id} regains {healed} hit points.");
                }
            if (c.Has(ClassFeature.JustAction))
                foreach (var foe in enemies.Where(e => GridGeometry.Adjacent(grid.SpaceOf(e), grid.SpaceOf(c))))
                {
                    var e = new Effect("Just Action", c.Id, DurationKind.EndOfNextTurn, foe.Id);
                    e.Conditions.Add(Condition.Weakened);
                    Give(foe, e);
                }
            if (c.Has(ClassFeature.ChampionsAction))
                foreach (var foe in enemies.Where(e => GridGeometry.Adjacent(grid.SpaceOf(e), grid.SpaceOf(c))))
                    Give(foe, new Effect("Champion's Action -1 defenses", c.Id, DurationKind.StartOfNextTurn, c.Id) { DefenseModifier = -1 });
            if (c.Has(ClassFeature.DoomsayersAction))
                foreach (var foe in enemies.Where(e => e.CursedBy == c.Id))
                {
                    var rolled = DiceExpression.Parse(ClassFeatures.CurseDice(c.Level)).Roll(random).Total;
                    var taken = foe.TakeDamage(new DamageInstance(rolled, DamageTypes.None, DamageSource.Other));
                    log.Add($"Doomsayer's Action: {foe.Id} takes {taken.Final} damage.");
                }
            if (c.Has(ClassFeature.InfernalAction)) c.Feature.NextHitOngoing = (5, DamageTypes.Fire);
            if (c.Has(ClassFeature.BloodAction)) c.Feature.NextHitOngoing = (10, DamageTypes.None);
            if (c.Has(ClassFeature.PropheticAction)) c.Feature.StoredMoveAction = true;
            return log;
        }
    }
}
