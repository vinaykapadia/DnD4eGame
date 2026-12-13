using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Content
{
    // Plain definition types for content loaded from JSON (Brief 05 §3.1, §4 D1). These hold data only; the
    // rules code in Combat and Grid does the work. Property names map to camelCase JSON keys.

    /// <summary>Where an entry was transcribed from (Brief 05 §3.2, §4 D3).</summary>
    public sealed class SourceRef
    {
        /// <summary>Path relative to Docs/RulesCorpus/.</summary>
        public string File { get; set; }
        /// <summary>The exact heading line text, without the leading #s.</summary>
        public string Heading { get; set; }

        public override string ToString() => $"{File} \"{Heading}\"";
    }

    public enum Ability
    {
        Strength,
        Constitution,
        Dexterity,
        Intelligence,
        Wisdom,
        Charisma,
    }

    public enum DefenseKind
    {
        AC,
        Fortitude,
        Reflex,
        Will,
    }

    // ---------------------------------------------------------------- Equipment
    // Ref: 06_equipment_and_magic_items/01_mundane_equipment.md, RC pp. 265–275 and PHB tables.

    public enum WeaponCategory
    {
        Simple,
        Military,
        Superior,
        Improvised,
    }

    public sealed class WeaponDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public WeaponCategory Category { get; set; }
        public bool TwoHanded { get; set; }
        /// <summary>A ranged weapon (bow, sling...). Melee weapons with a range are thrown.</summary>
        public bool Ranged { get; set; }
        /// <summary>0 for improvised weapons.</summary>
        public int ProficiencyBonus { get; set; }
        /// <summary>The [W] die, for example "1d8" or "2d4".</summary>
        public string Damage { get; set; }
        public int? NormalRange { get; set; }
        public int? LongRange { get; set; }
        public double? PriceGp { get; set; }
        public double? WeightLb { get; set; }
        public List<string> Groups { get; set; } = new List<string>();
        public List<string> Properties { get; set; } = new List<string>();
        public SourceRef Source { get; set; }

        public bool HasProperty(string property) =>
            Properties.Any(p => string.Equals(p, property, StringComparison.OrdinalIgnoreCase));
    }

    public sealed class ArmorDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public bool Heavy { get; set; }
        /// <summary>cloth, leather, hide, chain, scale or plate.</summary>
        public string Kind { get; set; }
        public int Bonus { get; set; }
        /// <summary>For masterwork armor; 0 otherwise.</summary>
        public int MinimumEnhancement { get; set; }
        public int CheckPenalty { get; set; }
        public int SpeedPenalty { get; set; }
        /// <summary>Null for masterwork armor ("special": priced with the magic armor).</summary>
        public double? PriceGp { get; set; }
        public double? WeightLb { get; set; }
        public SourceRef Source { get; set; }
    }

    public sealed class ShieldDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>Shield bonus to AC and Reflex.</summary>
        public int Bonus { get; set; }
        public bool Heavy { get; set; }
        public int CheckPenalty { get; set; }
        public double? PriceGp { get; set; }
        public double? WeightLb { get; set; }
        public SourceRef Source { get; set; }
    }

    public sealed class ImplementDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>The power source the implement group is tied to, if any.</summary>
        public string PowerSource { get; set; }
        public string Notes { get; set; }
        public SourceRef Source { get; set; }
    }

    // ---------------------------------------------------------------- Powers
    // Ref: 02_combat_and_conditions.md §5 "Understanding Powers".

    /// <summary>The action a power takes. Triggered powers are immediate interrupts, reactions or opportunity actions.</summary>
    public enum PowerAction
    {
        Standard,
        Move,
        Minor,
        Free,
        ImmediateInterrupt,
        ImmediateReaction,
        Opportunity,
        NoAction,
    }

    public enum RangeKind
    {
        Personal,
        /// <summary>Melee N.</summary>
        Melee,
        /// <summary>Melee weapon: the wielder's reach with the weapon.</summary>
        MeleeWeapon,
        MeleeTouch,
        /// <summary>Ranged N.</summary>
        Ranged,
        /// <summary>Ranged weapon: the weapon's normal and long range.</summary>
        RangedWeapon,
        RangedSight,
        CloseBurst,
        CloseBlast,
        AreaBurst,
        AreaWall,
    }

    public sealed class RangeDefinition
    {
        public RangeKind Kind { get; set; }
        /// <summary>Melee N, Ranged N, or the M of "within M".</summary>
        public int Distance { get; set; }
        /// <summary>Burst, blast or wall size.</summary>
        public int Size { get; set; }

        public AttackKind AttackKind
        {
            get
            {
                switch (Kind)
                {
                    case RangeKind.Melee:
                    case RangeKind.MeleeWeapon:
                    case RangeKind.MeleeTouch: return AttackKind.Melee;
                    case RangeKind.Ranged:
                    case RangeKind.RangedWeapon:
                    case RangeKind.RangedSight: return AttackKind.Ranged;
                    case RangeKind.CloseBurst:
                    case RangeKind.CloseBlast: return AttackKind.Close;
                    case RangeKind.AreaBurst:
                    case RangeKind.AreaWall: return AttackKind.Area;
                    default: return AttackKind.Melee;
                }
            }
        }

        public bool IsPersonal => Kind == RangeKind.Personal;
    }

    public enum TargetKind
    {
        Self,
        /// <summary>One creature (or "one or more" up to <see cref="TargetDefinition.Count"/>).</summary>
        Creature,
        Enemy,
        Ally,
        EachCreature,
        EachEnemy,
        EachAlly,
    }

    public sealed class TargetDefinition
    {
        public TargetKind Kind { get; set; } = TargetKind.Creature;
        public int Count { get; set; } = 1;
    }

    public sealed class AttackDefinition
    {
        /// <summary>A monster's printed attack bonus (Brief 05 §4 D6). Null for adventurer powers.</summary>
        public int? Bonus { get; set; }
        /// <summary>The attack ability for adventurer powers ("Strength vs. AC").</summary>
        public Ability? Ability { get; set; }
        /// <summary>A bonus written into the power ("Strength + 2 vs. AC").</summary>
        public int PowerBonus { get; set; }
        public DefenseKind Defense { get; set; }
    }

    /// <summary>"Increase damage to 2[W] + Strength modifier at 21st level."</summary>
    public sealed class ScalingDefinition
    {
        public int Level { get; set; }
        /// <summary>The new [W] multiple for the power's first damage step.</summary>
        public int WeaponDice { get; set; }
    }

    /// <summary>Kinds of effect step (Brief 05 §3.3).</summary>
    public enum StepKind
    {
        /// <summary>Dice, [W] multiples, a flat amount and an ability modifier, to the target or another creature.</summary>
        Damage,
        /// <summary>The power's Hit damage steps again, halved (a Miss line's "half damage").</summary>
        HalfDamage,
        OngoingDamage,
        /// <summary>One or more conditions with a duration.</summary>
        Condition,
        /// <summary>A bonus or penalty to the target's attack rolls with a duration.</summary>
        AttackModifier,
        /// <summary>A bonus or penalty to the target's defenses with a duration.</summary>
        DefenseModifier,
        /// <summary>The user marks the target.</summary>
        Mark,
        Push,
        Pull,
        Slide,
        /// <summary>The user shifts.</summary>
        Shift,
        TemporaryHitPoints,
        /// <summary>Roll a die and apply the matching entry's steps.</summary>
        RollTable,
        /// <summary>Apply <see cref="EffectStep.Steps"/> if <see cref="EffectStep.When"/> holds, otherwise <see cref="EffectStep.Otherwise"/>.</summary>
        Conditional,
    }

    /// <summary>Who an effect step applies to.</summary>
    public enum StepTarget
    {
        Target,
        User,
        /// <summary>"An enemy adjacent to you other than the target" (chosen by the user).</summary>
        AdjacentEnemyOtherThanTarget,
    }

    /// <summary>Conditions an effect step can test.</summary>
    public enum StepCondition
    {
        WieldingTwoHandedWeapon,
        /// <summary>The target's size is at most one category larger than the user's.</summary>
        TargetAtMostOneSizeLarger,
    }

    public sealed class RollTableEntry
    {
        public int Min { get; set; }
        public int Max { get; set; }
        public string Name { get; set; }
        public List<EffectStep> Steps { get; set; } = new List<EffectStep>();
    }

    /// <summary>One piece of a Hit, Miss or Effect line. Only the fields its <see cref="Kind"/> uses are set.</summary>
    public sealed class EffectStep
    {
        public StepKind Kind { get; set; }
        public StepTarget Applies { get; set; } = StepTarget.Target;

        // Damage
        /// <summary>Extra dice, for example "1d6".</summary>
        public string Dice { get; set; }
        /// <summary>Number of [W].</summary>
        public int WeaponDice { get; set; }
        public int Flat { get; set; }
        /// <summary>Add this ability's modifier.</summary>
        public Ability? Ability { get; set; }
        /// <summary>Use half the ability modifier (rounded down).</summary>
        public bool HalfAbility { get; set; }
        public DamageTypes Types { get; set; }
        /// <summary>Extra damage per square the user has shifted since the start of its turn (Brief 05 §4 D4).</summary>
        public int PerSquareShifted { get; set; }

        // Ongoing damage, temporary hit points, attack or defense modifier
        public int Amount { get; set; }

        // Condition and durations
        public List<Condition> Conditions { get; set; } = new List<Condition>();
        public DurationKind Duration { get; set; } = DurationKind.SaveEnds;

        // Forced movement and shift
        public int Distance { get; set; }
        /// <summary>A shift into the square the target left ("you can shift into the space the target occupied").</summary>
        public bool IntoVacatedSquare { get; set; }
        /// <summary>The step is optional for the user ("you can shift").</summary>
        public bool Optional { get; set; }

        // Roll table
        public int Die { get; set; }
        public List<RollTableEntry> Entries { get; set; } = new List<RollTableEntry>();

        // Conditional
        public StepCondition? When { get; set; }
        public List<EffectStep> Steps { get; set; } = new List<EffectStep>();
        public List<EffectStep> Otherwise { get; set; } = new List<EffectStep>();
    }

    /// <summary>Named triggers for triggered powers (Brief 05 §4 D7).</summary>
    public enum TriggerKind
    {
        None,
        /// <summary>An enemy adjacent to the owner shifts, or an enemy moves to a square adjacent to the owner.</summary>
        AdjacentEnemyShiftsOrEnemyMovesAdjacent,
        /// <summary>A close or an area attack hits or misses the owner.</summary>
        HitOrMissedByCloseOrAreaAttack,
        /// <summary>An enemy marked by the owner and adjacent to it shifts, or makes an attack that doesn't include the owner (Combat Challenge).</summary>
        MarkedAdjacentEnemyShiftsOrAttacksOther,
    }

    /// <summary>Named requirements a power checks before use.</summary>
    public enum RequirementKind
    {
        None,
        UsingShield,
    }

    public sealed class PowerDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public PowerUsage Usage { get; set; }
        /// <summary>Recharge die results, for <see cref="PowerUsage.RechargeDice"/>.</summary>
        public List<int> RechargeOn { get; set; } = new List<int>();
        /// <summary>"At-Will (3/encounter)": uses per encounter; 0 means no such limit.</summary>
        public int UsesPerEncounter { get; set; }
        public List<string> Keywords { get; set; } = new List<string>();
        public PowerAction Action { get; set; }
        /// <summary>Melee or ranged basic attack.</summary>
        public bool BasicAttack { get; set; }
        public RangeDefinition Range { get; set; } = new RangeDefinition();
        public TargetDefinition Target { get; set; } = new TargetDefinition();
        public RequirementKind Requirement { get; set; }
        public TriggerKind Trigger { get; set; }
        /// <summary>Null for powers without an attack roll.</summary>
        public AttackDefinition Attack { get; set; }
        public List<EffectStep> Hit { get; set; } = new List<EffectStep>();
        public List<EffectStep> Miss { get; set; } = new List<EffectStep>();
        public List<EffectStep> Effect { get; set; } = new List<EffectStep>();
        public List<ScalingDefinition> Scaling { get; set; } = new List<ScalingDefinition>();
        public SourceRef Source { get; set; }

        public bool HasKeyword(string keyword) =>
            Keywords.Any(k => string.Equals(k, keyword, StringComparison.OrdinalIgnoreCase));

        public bool IsTriggered => Action == PowerAction.ImmediateInterrupt || Action == PowerAction.ImmediateReaction
                                   || Action == PowerAction.Opportunity;
    }

    // ---------------------------------------------------------------- Monsters
    // Ref: 07_monsters_and_traps stat blocks (MV format); 00_SYSTEM_INDEX.md §2.4.

    public sealed class DefenseValues
    {
        public int AC { get; set; }
        public int Fortitude { get; set; }
        public int Reflex { get; set; }
        public int Will { get; set; }

        public int Get(DefenseKind kind)
        {
            switch (kind)
            {
                case DefenseKind.AC: return AC;
                case DefenseKind.Fortitude: return Fortitude;
                case DefenseKind.Reflex: return Reflex;
                default: return Will;
            }
        }
    }

    public sealed class MonsterDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        /// <summary>As printed, for example "Artillery", "Minion Skirmisher", "Soldier".</summary>
        public string Role { get; set; }
        public bool Minion { get; set; }
        public CreatureSize Size { get; set; } = CreatureSize.Medium;
        public string Origin { get; set; }
        public string Type { get; set; }
        public List<string> Keywords { get; set; } = new List<string>();
        public int Xp { get; set; }
        public int HitPoints { get; set; }
        public int Initiative { get; set; }
        public DefenseValues Defenses { get; set; } = new DefenseValues();
        public int Perception { get; set; }
        public int Speed { get; set; }
        public int Reach { get; set; } = 1;
        public List<string> Senses { get; set; } = new List<string>();
        public Dictionary<Ability, int> AbilityScores { get; set; } = new Dictionary<Ability, int>();
        public Dictionary<string, int> Skills { get; set; } = new Dictionary<string, int>();
        public string Alignment { get; set; }
        public List<string> Languages { get; set; } = new List<string>();
        public List<string> Equipment { get; set; } = new List<string>();
        public List<PowerDefinition> Powers { get; set; } = new List<PowerDefinition>();
        /// <summary>"MM3/MV" only for now (Brief 05 §4 D5).</summary>
        public string MathEra { get; set; }
        public SourceRef Source { get; set; }
    }

    /// <summary>What one content file holds. Each list is optional.</summary>
    public sealed class ContentFile
    {
        public List<WeaponDefinition> Weapons { get; set; } = new List<WeaponDefinition>();
        public List<ArmorDefinition> Armor { get; set; } = new List<ArmorDefinition>();
        public List<ShieldDefinition> Shields { get; set; } = new List<ShieldDefinition>();
        public List<ImplementDefinition> Implements { get; set; } = new List<ImplementDefinition>();
        public List<PowerDefinition> Powers { get; set; } = new List<PowerDefinition>();
        public List<MonsterDefinition> Monsters { get; set; } = new List<MonsterDefinition>();
        public List<ClassDefinition> Classes { get; set; } = new List<ClassDefinition>();
        public List<HeroDefinition> Heroes { get; set; } = new List<HeroDefinition>();
        public List<MapDefinition> Maps { get; set; } = new List<MapDefinition>();
        public List<EncounterDefinition> Encounters { get; set; } = new List<EncounterDefinition>();
    }
}
