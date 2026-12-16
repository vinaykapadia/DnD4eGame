using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// The PHB2 races' traits and racial feats in a fight (deva, gnome, goliath, half-orc, longtooth and razorclaw shifter).
    /// Ref: Docs/RulesCorpus/04_character_creation_and_classes/01a_races.md "Deva (PHB2 pp. 8–9)", "Gnome (PHB2 pp. 10–11)",
    /// "Goliath (PHB2 pp. 12–13)", "Half-Orc (HOFK p. 258)", "Shifter (PHB2 pp. 16–17)"; the feats are in
    /// 05_feats_and_rituals (PHB2 pp. 184–195).
    /// </summary>
    public static class RacesInCombat
    {
        public const string MemoryPower = "deva-memory-of-a-thousand-lifetimes";
        public const string FadeAwayPower = "gnome-fade-away";
        public const string StoneEndurancePower = "goliath-stone-s-endurance";
        public const string FuriousAssaultPower = "half-orc-furious-assault";
        public const string LongtoothPower = "shifter-longtooth-shifting";
        public const string RazorclawPower = "shifter-razorclaw-shifting";

        public static bool Has(Combatant c, RaceTrait trait) => c != null && c.RaceTraits.Contains(trait);

        /// <summary>11th and 21st level raise most of the numbers (+2/+4/+6 and the like).</summary>
        private static int ByTier(Combatant c, int heroic, int paragon, int epic) =>
            c.Level >= 21 ? epic : c.Level >= 11 ? paragon : heroic;

        private static bool IsShiftingEffect(Effect e) =>
            e.Name != null && (e.Name.StartsWith("Longtooth Shifting (", StringComparison.Ordinal)
                               || e.Name.StartsWith("Razorclaw Shifting (", StringComparison.Ordinal));

        public static bool IsShifted(Combatant c) => c.Effects.Any(IsShiftingEffect);

        public static void EndShifting(Combatant c)
        {
            foreach (var e in c.Effects.Where(IsShiftingEffect).ToList()) c.RemoveEffect(e);
        }

        private static void Temporary(Combatant c, int amount, string why)
        {
            c.HitPoints.GainTemporary(amount);
            c.DamageNotes.Add($"{c.Id} gains {amount} temporary hit points ({why}).");
        }

        private static void Boost(Combatant c, string name, int attack, int damage, DurationKind duration)
        {
            c.AddEffect(new Effect(name, c.Id, duration, c.Id)
            {
                AttackModifier = attack, DamageModifier = damage, Beneficial = true,
            }, c.CurrentTurnId);
        }

        /// <summary>Traits and feats that notice damage: first bloodied, falling to 0 hit points, and Astral Renewal.</summary>
        internal static void OnDamaged(Combatant c, bool wasBloodied, LifeState before, DamageInstance damage, DamageResult result)
        {
            if (!wasBloodied && c.HitPoints.IsBloodied && c.HitPoints.State != LifeState.Dead && !c.Feature.BloodiedBefore)
            {
                c.Feature.BloodiedBefore = true;
                // Half-Orc Resilience.
                if (Has(c, RaceTrait.HalfOrcResilience)) Temporary(c, ByTier(c, 5, 10, 15), "Half-Orc Resilience");
                if (c.HasFeat("anger-unleashed"))
                {
                    Boost(c, "Anger Unleashed", 2, 0, DurationKind.EndOfNextTurn);
                    c.DamageNotes.Add($"{c.Id} gains +2 to attack rolls (Anger Unleashed).");
                }
                if (c.HasFeat("strength-from-pain"))
                {
                    Boost(c, "Strength from Pain", 0, 5, DurationKind.EndOfNextTurn);
                    c.DamageNotes.Add($"{c.Id} gains +5 to damage rolls (Strength from Pain).");
                }
            }
            if (before == LifeState.Conscious && c.HitPoints.State != LifeState.Conscious && c.HitPoints.State != LifeState.Dead
                && c.HasFeat("potent-rebirth"))
                Boost(c, "Potent Rebirth", 2, 2, DurationKind.EndOfEncounter);
            // Astral Renewal: "when your astral resistance reduces the damage of an enemy's attack".
            if (Has(c, RaceTrait.AstralResistance) && c.HasFeat("astral-renewal") && damage.Source == DamageSource.Attack
                && (damage.Types & (DamageTypes.Necrotic | DamageTypes.Radiant)) != DamageTypes.None && result.Final < result.Rolled)
                c.AddEffect(new Effect("Astral Renewal", c.Id, DurationKind.EndOfNextTurn, c.Id)
                    { AttackModifier = 2, EndsAfterAttackRoll = true, Beneficial = true }, c.CurrentTurnId);
        }

        /// <summary>Astral Majesty: +1 to all defenses against attacks by bloodied creatures.</summary>
        public static IEnumerable<(int Amount, BonusType Type, string Source)> DefenseBonuses(Combatant target, Combatant attacker)
        {
            if (Has(target, RaceTrait.AstralMajesty) && attacker != target && attacker.HitPoints.IsBloodied)
                yield return (1, BonusType.Racial, "Astral Majesty");
        }

        private static bool UsesRadiantPower(Combatant user, PowerDefinition power) =>
            user.RadiantPowerOn && user.HasFeat("radiant-power") && power.HasKeyword("Implement");

        public static IEnumerable<(int Amount, string Source)> AttackBonuses(Combatant user, PowerDefinition power)
        {
            if (UsesRadiantPower(user, power)) yield return (-2, "Radiant Power");
        }

        /// <summary>A half-orc's weapon die, or a d8 (d10 on a miss) without a weapon.</summary>
        private static DiceExpression AssaultDie(Combatant user, PowerDefinition power, WeaponDefinition weapon, string otherwise) =>
            DiceExpression.Parse(weapon != null && power.HasKeyword("Weapon") ? ClassFeatures.WeaponDamage(user, weapon) : otherwise);

        public static bool Ready(Combatant c, string powerId) =>
            c.PowerDefinitions.Any(p => p.Id == powerId) && (!c.Powers.IsRegistered(powerId) || c.Powers.IsAvailable(powerId));

        private static void SavageAssault(Combatant user, Combatant target, string turnId)
        {
            if (!user.HasFeat("savage-assault") || target.HitPoints.State == LifeState.Dead) return;
            target.AddEffect(new Effect("Savage Assault", user.Id, DurationKind.EndOfNextTurn, user.Id) { DefenseModifier = -1 }, turnId);
        }

        /// <summary>
        /// Extra damage on a hit from racial powers and feats, asking where the user has a choice (furious assault, burst of
        /// savagery). Maximized on a critical hit (02 "Critical hit").
        /// </summary>
        public static int ExtraDamage(Combatant user, Combatant target, PowerDefinition power, WeaponDefinition weapon,
            bool melee, bool combatAdvantage, bool charge, bool crit, IRandomProvider random, IPowerChoices choices,
            string turnId, List<string> notes)
        {
            int total = 0;
            int Roll(DiceExpression die) => crit ? die.Maximum : die.Roll(random).Total;
            void Add(int amount, string why)
            {
                total += amount;
                notes.Add($"{why} +{amount}");
            }
            if (IsShifted(user))
            {
                if (melee && combatAdvantage && weapon != null && user.HasFeat("blurring-claws")) Add(2, "Blurring Claws");
                if (charge && user.HasFeat("gorebrute-charge")) Add(3, "Gorebrute Charge");
            }
            if (UsesRadiantPower(user, power)) Add(ByTier(user, 2, 4, 6), "Radiant Power");
            if (crit && melee && weapon != null && user.HasFeat("ferocious-critical"))
            {
                user.AddEffect(new Effect("Ferocious Critical", user.Id, DurationKind.EndOfNextTurn, user.Id)
                    { AttackModifier = 4, DamageModifier = 4, Beneficial = true }, turnId);
                notes.Add("Ferocious Critical: +4 to attack and damage rolls");
            }
            if (choices != null && target != user && !target.IsAllyOf(user))
            {
                if (Ready(user, FuriousAssaultPower)
                    && choices.UseFeature(user, $"Furious Assault: deal extra damage to {target.Id} (once per encounter)?"))
                {
                    Spend(user, FuriousAssaultPower);
                    Add(Roll(AssaultDie(user, power, weapon, "1d8")), "Furious Assault");
                    SavageAssault(user, target, turnId);
                }
                if (user.HasFeat("burst-of-savagery") && IsShifted(user)
                    && choices.UseFeature(user, $"Burst of Savagery: end your shifting for +2d6 damage against {target.Id} and 10 temporary hit points?"))
                {
                    EndShifting(user);
                    Add(Roll(DiceExpression.Parse("2d6")), "Burst of Savagery");
                    user.HitPoints.GainTemporary(10);
                }
            }
            return total;
        }

        private static void Spend(Combatant c, string powerId)
        {
            if (c.Powers.IsRegistered(powerId)) c.Powers.TryUse(powerId);
        }

        /// <summary>Unrelenting Assault: furious assault on a miss, for 1[W] with a weapon or 1d10 damage.</summary>
        public static void AfterMiss(Combatant user, Combatant target, PowerDefinition power, WeaponDefinition weapon,
            IRandomProvider random, IPowerChoices choices, string turnId, TurnLog log)
        {
            if (choices == null || target == user || target.IsAllyOf(user) || target.HitPoints.State == LifeState.Dead
                || !user.HasFeat("unrelenting-assault") || !Ready(user, FuriousAssaultPower)
                || !choices.UseFeature(user, $"Unrelenting Assault: use Furious Assault on the miss against {target.Id} (once per encounter)?"))
                return;
            Spend(user, FuriousAssaultPower);
            var dealt = target.TakeDamage(new DamageInstance(AssaultDie(user, power, weapon, "1d10").Roll(random).Total, DamageTypes.None));
            foreach (var note in target.DamageNotes) log.Add(note);
            target.DamageNotes.Clear();
            log.Add($"{target.Id} takes {dealt.Final} damage (Unrelenting Assault).");
            SavageAssault(user, target, turnId);
        }

        /// <summary>Markings of the Victor: the first attack roll of each encounter is rolled twice.</summary>
        public static bool TakesFirstAttackTwice(Combatant user) => user.HasFeat("markings-of-the-victor") && !user.Feature.FirstAttackMade;

        /// <summary>Markings of the Blessed: the first saving throw of each encounter is rolled twice and the better die used.</summary>
        internal static int FirstSave(Combatant c, int natural, TurnLog log)
        {
            if (c.Feature.FirstSaveMade) return natural;
            c.Feature.FirstSaveMade = true;
            if (!c.HasFeat("markings-of-the-blessed") || c.DeathRandom == null) return natural;
            int second = Dice.RollD20(c.DeathRandom);
            log?.Add($"{c.Id} rolls the save twice ({natural}, {second}) (Markings of the Blessed).");
            return Math.Max(natural, second);
        }

        /// <summary>
        /// Memory of a Thousand Lifetimes: adds 1d6 to a roll that fails by <paramref name="shortBy"/>, offered when the die
        /// could make it succeed. Returns the number rolled, or 0 when it isn't used. Auspicious Lineage makes it a d8,
        /// Transcendent Lineage rolls it twice, and Ascendant Lineage keeps the power when the roll still fails.
        /// </summary>
        public static int Memory(Combatant c, int shortBy, string what, IRandomProvider random,
            Func<Combatant, string, bool> ask, TurnLog log)
        {
            if (ask == null || random == null || c.Feature.MemoryLocked || c.HitPoints.State == LifeState.Dead
                || !Ready(c, MemoryPower))
                return 0;
            int sides = c.HasFeat("auspicious-lineage") ? 8 : 6;
            if (shortBy > sides || shortBy <= 0) return 0;
            if (!ask(c, $"Memory of a Thousand Lifetimes: add 1d{sides} to {what} (short by {shortBy})?")) return 0;
            int roll = random.NextInclusive(1, sides);
            if (c.HasFeat("transcendent-lineage")) roll = Math.Max(roll, random.NextInclusive(1, sides));
            if (roll < shortBy && c.HasFeat("ascendant-lineage"))
            {
                c.Feature.MemoryLocked = true;
                log?.Add($"{c.Id} remembers: +{roll} is not enough, so the power isn't spent (Ascendant Lineage).");
            }
            else
            {
                Spend(c, MemoryPower);
                log?.Add($"{c.Id} uses Memory of a Thousand Lifetimes (+{roll}).");
            }
            return roll;
        }

        /// <summary>Group Stealth: allies within 10 squares of a gnome with the feat get a +2 racial bonus to Stealth.</summary>
        public static int StealthBonus(BattleGrid grid, IReadOnlyList<Combatant> everyone, Combatant hider) =>
            !hider.HasRacialStealthBonus && grid.IsPlaced(hider)
            && everyone.Any(o => o != hider && o.IsAllyOf(hider) && o.HasFeat("group-stealth") && o.HitPoints.State == LifeState.Conscious
                                 && grid.IsPlaced(o) && Targeting.Range(grid, grid.SpaceOf(o), grid.SpaceOf(hider)) <= 10)
                ? 2 : 0;
    }
}
