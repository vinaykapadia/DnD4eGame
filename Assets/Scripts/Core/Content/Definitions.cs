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

        private string _book;
        /// <summary>Source book code as the corpus writes it (PHB, MV, HOFL...). Stored in content JSON as "book". When
        /// not set, it is read from the heading's "(BOOK p. N)" cite, so entries that predate the tag still answer.</summary>
        public string Book
        {
            get => _book ?? SourceBooks.CodeFromHeading(Heading);
            set => _book = value;
        }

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

        /// <summary>The enchantment on this weapon, or null for a mundane one.</summary>
        public MagicItem Magic { get; private set; }

        /// <summary>A copy of this weapon carrying <paramref name="magic"/>.</summary>
        public WeaponDefinition Enchanted(MagicItem magic)
        {
            var copy = (WeaponDefinition)MemberwiseClone();
            copy.Magic = magic;
            return copy;
        }

        /// <summary>What a save writes: the item for a magic weapon, else the weapon id.</summary>
        public string SaveKey => Magic?.Key ?? Id;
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

    /// <summary>The improvised weapons table entries (01_mundane_equipment.md "Melee Weapons Table (PHB p. 218–219)").</summary>
    public sealed class ImprovisedWeapons
    {
        public WeaponDefinition OneHanded { get; set; }
        public WeaponDefinition TwoHanded { get; set; }
        public WeaponDefinition Unarmed { get; set; }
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
        public double? PriceGp { get; set; }
        public double? WeightLb { get; set; }
        public SourceRef Source { get; set; }
        /// <summary>Where the price comes from (the PHB adventuring gear table).</summary>
        public SourceRef PriceSource { get; set; }
    }

    /// <summary>
    /// Adventuring gear a hero carries, such as thieves' tools. Ref: 06_equipment_and_magic_items/01_mundane_equipment.md
    /// "Adventuring Gear" (Thieves' Tools).
    /// </summary>
    public sealed class GearDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Notes { get; set; }
        public double? PriceGp { get; set; }
        public double? WeightLb { get; set; }
        /// <summary>For a light source, the radius of its bright light in squares; else 0.</summary>
        public int LightRadius { get; set; }
        /// <summary>Bonus to a skill use while carrying the item: skill id, then use id ("open-lock", "disable-trap") → bonus.</summary>
        public Dictionary<string, Dictionary<string, int>> SkillUseBonuses { get; set; } = new Dictionary<string, Dictionary<string, int>>();
        public SourceRef Source { get; set; }
        /// <summary>Where the price comes from.</summary>
        public SourceRef PriceSource { get; set; }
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
        /// <summary>"Melee or Ranged weapon": the user picks per use (Brief 07 §6.3).</summary>
        MeleeOrRangedWeapon,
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
        /// <summary>"You or one ally".</summary>
        SelfOrAlly,
        /// <summary>"You and each ally in burst" (bless, shield of faith).</summary>
        SelfAndAllies,
        /// <summary>"Each undead creature in burst" (turn undead): creatures with the undead keyword.</summary>
        EachUndead,
        /// <summary>No Target line: the power affects squares, not creatures (guardian of faith's conjuration).</summary>
        None,
        /// <summary>"One conjuration or zone" (dispel magic): the target is a conjuration or a zone in play, not a creature.</summary>
        ConjurationOrZone,
    }

    /// <summary>The second attack of a power with a Secondary Attack (passing attack, force orb, acid arrow).</summary>
    public sealed class SecondaryAttackDefinition
    {
        /// <summary>Made only when the attack dropped the primary target.</summary>
        public bool OnlyIfPrimaryDropped { get; set; }
        public TargetDefinition Target { get; set; } = new TargetDefinition();
        /// <summary>"Other than the primary target".</summary>
        public bool OtherThanPrimary { get; set; }
        /// <summary>"Make a secondary attack against the target": the primary target again.</summary>
        public bool SameTarget { get; set; }
        /// <summary>"Each creature within the zone" (hunger of hadar): the secondary attack is made against every creature in the power's zone.</summary>
        public bool InZone { get; set; }
        /// <summary>"Area burst N centered on the primary target"; null when the secondary attack uses the power's own range.</summary>
        public int? BurstOnPrimary { get; set; }
        /// <summary>Every creature that qualifies is a target ("each enemy adjacent to you other than the primary target").</summary>
        public bool AllInRange { get; set; }
        /// <summary>At most this many targets (chain lightning's "one or two creatures"); 0: no limit.</summary>
        public int MaxTargets { get; set; }
        /// <summary>A further attack after this one (chain lightning's tertiary targets).</summary>
        public SecondaryAttackDefinition Tertiary { get; set; }
        /// <summary>Made against the sustained creature each time the power is sustained (doom of delban).</summary>
        public bool OnSustain { get; set; }
        /// <summary>"One creature within N squares of you" instead of the power's range; 0 for the power's range.</summary>
        public int WithinOfUser { get; set; }
        public AttackDefinition Attack { get; set; }
        public List<EffectStep> Hit { get; set; } = new List<EffectStep>();
        public List<EffectStep> Miss { get; set; } = new List<EffectStep>();
        public List<EffectStep> Effect { get; set; } = new List<EffectStep>();
    }

    public sealed class TargetDefinition
    {
        public TargetKind Kind { get; set; } = TargetKind.Creature;
        public int Count { get; set; } = 1;
        /// <summary>Exactly <see cref="Count"/> targets ("Two creatures"), not "one or two".</summary>
        public bool Exact { get; set; }
        /// <summary>"Two creatures within 3 squares of each other": the most squares between any two targets (0 = no limit).</summary>
        public int WithinEachOther { get; set; }
        /// <summary>"One creature of size Large or smaller": the largest size a target can be.</summary>
        public CreatureSize? MaxSize { get; set; }
        /// <summary>"One creature of your size or smaller".</summary>
        public bool NoLargerThanUser { get; set; }
        /// <summary>"One creature adjacent to the flaming sphere": the target must be adjacent to the power's conjuration.</summary>
        public bool AdjacentToConjuration { get; set; }
        /// <summary>"One beast or magical beast ally": the target must have one of these keywords (origin, type or keyword).</summary>
        public List<string> Keywords { get; set; } = new List<string>();
        /// <summary>"One immobilized, restrained, stunned, or unconscious creature" (MV Ghoul's ghoulish bite): the target must have one of these conditions.</summary>
        public List<Condition> RequiresAnyCondition { get; set; } = new List<Condition>();
        /// <summary>"One creature grabbed by the raider" (DSCC Human Wasteland Raider's gutting dagger): the target must be grabbed by the user.</summary>
        public bool GrabbedByUser { get; set; }
        /// <summary>"One creature granting combat advantage to the troglodyte" (MV Troglodyte Mauler's bite): the user must have combat advantage against the target.</summary>
        public bool GrantingCombatAdvantage { get; set; }
        /// <summary>"One bloodied creature".</summary>
        public bool Bloodied { get; set; }
        /// <summary>"Each creature marked by the gnoll in the burst" (MV Gnoll Blood Caller's blood call): every target must be marked by the user.</summary>
        public bool MarkedByUser { get; set; }
        /// <summary>"One creature that is your quarry" (shadow wasp strike): every target must be the user's quarry.</summary>
        public bool QuarryOnly { get; set; }
        /// <summary>"Your oath of enmity target".</summary>
        public bool OathTargetOnly { get; set; }
        /// <summary>"One ally within a number of squares equal to your Wisdom modifier" (benign transposition): the range of an ally target.</summary>
        public Ability? WithinAbility { get; set; }
    }

    /// <summary>The creature a zone follows.</summary>
    public enum ZoneAnchor { None, Owner, Target }

    /// <summary>How long a zone or conjuration lasts. Ref: 02 §5 "Conjuration (RC p. 117)", "Zone (RC p. 121)"; §8 "Durations".</summary>
    public enum ZoneLasts
    {
        /// <summary>"Lasts until the end of your next turn".</summary>
        EndOfYourNextTurn,
        /// <summary>"Lasts until the end of the encounter".</summary>
        Encounter,
        /// <summary>"Sustain minor": it ends at the end of your turn unless you sustained it that turn (not on the turn you create it).</summary>
        Sustained,
    }

    /// <summary>
    /// A zone or a conjuration a power creates: where it is, how long it lasts, and what it does to creatures around it.
    /// Ref: 02 §5 "Conjuration (RC p. 117)", "Zone (RC p. 121)"; the power entries in wizard_part1of2.md (cloud of daggers,
    /// icy terrain, flaming sphere, freezing cloud) and cleric.md (guardian of faith).
    /// </summary>
    public sealed class ZoneDefinition
    {
        /// <summary>A conjuration (one square, placed within the power's range); otherwise a zone filling the power's area.</summary>
        public bool Conjuration { get; set; }
        /// <summary>What the conjuration is called ("guardian", "flaming sphere").</summary>
        public string Name { get; set; }
        public ZoneLasts Lasts { get; set; }
        /// <summary>The action that sustains it (<see cref="ZoneLasts.Sustained"/>).</summary>
        public PowerAction? SustainAction { get; set; }
        /// <summary>"Until you end it as a minor action".</summary>
        public bool DismissAsMinor { get; set; }
        /// <summary>"The ground of the zone is difficult terrain".</summary>
        public bool DifficultTerrain { get; set; }
        /// <summary>"Creatures can move through the space occupied by the guardian".</summary>
        public bool PassThrough { get; set; }
        /// <summary>"The sphere attacks": the power's attack is made from the conjuration when it appears.</summary>
        public bool AttacksWhenCreated { get; set; }
        /// <summary>"As a standard action, you can make another attack with the sphere": the action, if it can attack again.</summary>
        public PowerAction? AttackAction { get; set; }
        /// <summary>Squares it can be moved, and the action that moves it (0: it can't move).</summary>
        public int MoveDistance { get; set; }
        public PowerAction MoveAction { get; set; } = PowerAction.Move;
        /// <summary>"Every round, you can move the guardian": at most once per round.</summary>
        public bool MoveOncePerRound { get; set; }
        /// <summary>"Any creature that enters the zone or starts its turn there takes ... damage".</summary>
        public EffectStep EnterOrStartDamage { get; set; }
        /// <summary>"A creature can take this damage only once per turn".</summary>
        public bool OncePerTurn { get; set; }
        /// <summary>"Any creature that starts its turn adjacent to the sphere takes ... damage".</summary>
        public EffectStep StartAdjacentDamage { get; set; }
        /// <summary>The least damage an ability-modifier amount deals ("(minimum 1)").</summary>
        public int DamageMinimum { get; set; }
        /// <summary>"Any enemy that ends its turn next to the conjured guardian is subject to a Wisdom vs. Fortitude attack".</summary>
        public AttackDefinition EndAdjacentAttack { get; set; }
        /// <summary>"On a hit, the attack deals ... damage" for <see cref="EndAdjacentAttack"/>.</summary>
        public EffectStep EndAdjacentHit { get; set; }
        /// <summary>"Enemies take a –2 penalty to attack rolls while in the zone" (MV Goblin Hex Hurler's vexing cloud): 2.</summary>
        public int EnemyAttackPenalty { get; set; }
        /// <summary>
        /// "Sustain minor: the zone persists ..., and the goblin can move it up to 5 squares": the whole zone moves up to
        /// <see cref="MoveDistance"/> squares as part of sustaining it (no other action).
        /// </summary>
        public bool MoveOnSustain { get; set; }

        // ---- Higher-level zones and walls (Brief 13) ----
        /// <summary>A wall: a straight line of squares (Area wall N within M) that can be set across a battlefield (wall of fire, blade barrier, wall of fog).</summary>
        public bool Wall { get; set; }
        /// <summary>"The zone is lightly obscured" / "heavily obscured": every square of it counts as obscured (concealment, hiding).</summary>
        public Obscurement Obscured { get; set; }
        /// <summary>"The zone blocks line of sight" (hunger of hadar, wall of fire, wall of fog): sight can't pass through it.</summary>
        public bool BlocksSight { get; set; }
        /// <summary>The damage of <see cref="EnterOrStartDamage"/> is taken only at the start of the creature's turn, not on entering ("start their turns within the zone").</summary>
        public bool DamageAtStartOnly { get; set; }
        /// <summary>The damage of <see cref="EnterOrStartDamage"/> is taken only by a creature that ends its turn in the zone (MV Orc Storm Shaman's vengeful whirlwind).</summary>
        public bool DamageAtEndOfTurn { get; set; }
        /// <summary>Only enemies of the owner take <see cref="EnterOrStartDamage"/> ("Enemies that start their turns within the zone").</summary>
        public bool DamageEnemiesOnly { get; set; }
        /// <summary>Ongoing damage (save ends) a creature takes along with <see cref="EnterOrStartDamage"/> (blade barrier: "plus ongoing 5 damage (save ends)").</summary>
        public int EnterOrStartOngoing { get; set; }
        /// <summary>"You and any allies who are bloodied and start their turns within the zone regain hit points equal to 1 + your Charisma modifier": the amount.</summary>
        public bool StartHealsBloodied { get; set; }
        /// <summary>The flat part of that amount ("1 +"), and the ability whose modifier of the owner is added ("Charisma").</summary>
        public int StartHealFlat { get; set; }
        public Ability? StartHealAbility { get; set; }
        /// <summary>The owner and allies ending their turn in the zone regain this much (healing sun).</summary>
        public int EndHealFlat { get; set; }
        public Ability? EndHealAbility { get; set; }
        /// <summary>The zone only damages creatures with one of these keywords; empty: all it would hurt.</summary>
        public List<string> DamageKeywords { get; set; } = new List<string>();
        /// <summary>The zone ends at the end of its owner's turn if the owner is bloodied.</summary>
        public bool EndsWhenOwnerBloodied { get; set; }
        /// <summary>A power bonus to defenses for the owner and allies in the zone (sacred circle +1 AC, hallowed circle +1 to all defenses).</summary>
        public int DefenseBonus { get; set; }
        /// <summary>The defense <see cref="DefenseBonus"/> applies to; null: all defenses.</summary>
        public DefenseKind? DefenseBonusKind { get; set; }
        /// <summary>"Any creature that ends its move in the web is immobilized (save ends)".</summary>
        public bool EndMoveImmobilizes { get; set; }
        /// <summary>"Each square of movement that includes one or more squares of the wall costs 3 extra squares of movement" (wall of fire).</summary>
        public int ExtraMoveCost { get; set; }
        /// <summary>"When you sustain the power, you make a secondary attack" (hunger of hadar): sustaining makes the power's secondary attack against each creature in the zone.</summary>
        public bool SustainSecondaryAttack { get; set; }
        /// <summary>"When you sustain the sword, it attacks again" (Mordenkainen's sword): sustaining repeats the power's attack against a creature next to the conjuration.</summary>
        public bool SustainRepeatsAttack { get; set; }
        /// <summary>The creature the zone follows (crown of glory: the paladin; radiant pulse: the primary target); the zone has no area of its own.</summary>
        public ZoneAnchor Anchor { get; set; }
        /// <summary>"Any enemy that starts its turn adjacent to you is slowed until the end of your next turn": applied to enemies of the owner starting their turns next to the anchor.</summary>
        public EffectStep AuraCondition { get; set; }
        /// <summary>"You can repeat the secondary attack (the primary target is the same each time)": sustaining attacks the enemies adjacent to the anchor.</summary>
        public bool SustainSecondaryNextToAnchor { get; set; }
        /// <summary>Spiritual weapon: "appears in the target's square": the conjuration shares the target's space instead of standing in an empty square.</summary>
        public bool OccupiesTarget { get; set; }
        // ---- Big conjurations (Brief 13): Bigby's icy grasp, astral defenders, knights of unyielding valor ----
        /// <summary>"You conjure two soldiers" / "four ghostly warriors": how many conjurations the power puts in play (0 or 1: one).</summary>
        public int Count { get; set; }
        /// <summary>
        /// "You can move one soldier or both a total of 3 squares as a move action": <see cref="MoveDistance"/> is shared by every
        /// conjuration of the power in one move action, not each one's own.
        /// </summary>
        public bool MoveGroupTotal { get; set; }
        /// <summary>Arcane gate: two conjured squares joined by a rift; a creature in one can step into the other as if adjacent.</summary>
        public bool Portal { get; set; }
        /// <summary>"While the hand persists and doesn't have a creature grabbed, you can ... attack again or ... move it": a conjuration holding a creature can't attack or move.</summary>
        public bool IdleWhileHolding { get; set; }
        /// <summary>"You can end the grab as a free action" (Bigby's icy grasp).</summary>
        public bool ReleaseAsFree { get; set; }
        /// <summary>"A creature grabbed by the hand takes 1d8 + Intelligence modifier cold damage" when the power is sustained.</summary>
        public EffectStep SustainGrabDamage { get; set; }
        /// <summary>
        /// "Whenever an opportunity attack would be provoked from a conjured soldier, the soldier makes a Wisdom vs. Reflex attack":
        /// <see cref="EndAdjacentAttack"/> and <see cref="EndAdjacentHit"/> are made at an opportunity attack from the conjuration
        /// (an enemy of the owner leaves a square next to it, or uses a ranged or area power next to it), not at the end of turns.
        /// </summary>
        public bool AttackOnProvoke { get; set; }
        /// <summary>"Enemies can't enter a square occupied by a conjured knight, but allies can move through the knights' spaces."</summary>
        public bool BlocksEnemies { get; set; }
        /// <summary>No creature can enter the squares (wall of ice).</summary>
        public bool BlocksAll { get; set; }
        /// <summary>A wall around the outside of the burst: four walls (storm cage).</summary>
        public bool Ring { get; set; }
        /// <summary>An anchored zone also covers this many squares around the creature it follows.</summary>
        public int Margin { get; set; }
        /// <summary>The <see cref="DefenseBonus"/> also reaches creatures this many squares outside the zone (astral shield's "adjacent").</summary>
        public int DefenseMargin { get; set; }
        /// <summary>Power bonuses the owner and allies in the zone get to attack rolls and saving throws (hallowed ground).</summary>
        public int AllyAttackBonus { get; set; }
        public int AllySaveBonus { get; set; }
        /// <summary>The power's secondary attack is made against an enemy that enters the zone (or starts its turn in it, with
        /// <see cref="SecondaryOnStart"/>).</summary>
        public bool SecondaryOnEnter { get; set; }
        public bool SecondaryOnStart { get; set; }
        /// <summary>That attack takes the owner's opportunity action (Evard's black tentacles).</summary>
        public bool SecondaryUsesOpportunity { get; set; }
        /// <summary>Damage to each creature in the zone when it is sustained.</summary>
        public EffectStep SustainDamage { get; set; }
        /// <summary>Squares a creature that takes the entering damage is pushed (minions of Malbolge).</summary>
        public int EnterPush { get; set; }
        /// <summary>"It ends when you end your turn with no temporary hit points".</summary>
        public bool EndsWithoutTemporaryHitPoints { get; set; }
        /// <summary>"The conjured knights grant cover to allies but not enemies": ranged attacks against the owner and allies are blocked by it.</summary>
        public bool CoverForAllies { get; set; }
        /// <summary>"Your allies gain combat advantage against the target": against a creature in the conjuration's square, the owner's allies have combat advantage.</summary>
        public bool AlliesCombatAdvantage { get; set; }
        /// <summary>"You can move the weapon ... to another enemy's square": the conjuration moves only into an enemy's square, up to <see cref="MoveDistance"/> squares away.</summary>
        public bool MoveToEnemySquare { get; set; }
    }

    /// <summary>
    /// Movement a power lets the user make before or after its attack ("Shift 1 square before or after you attack",
    /// "You can move 2 squares before the attack"). The user decides; it costs no action.
    /// </summary>
    public sealed class ManeuverDefinition
    {
        /// <summary>A shift; otherwise a move (which can provoke opportunity attacks).</summary>
        public bool Shift { get; set; }
        public int Distance { get; set; }
        /// <summary>"1 + your Wisdom modifier": this modifier is added to <see cref="Distance"/>.</summary>
        public Ability? DistanceAbility { get; set; }
        public bool Before { get; set; }
        public bool After { get; set; }
        /// <summary>"You can move your speed": the distance is the user's speed (plus <see cref="Distance"/>).</summary>
        public bool Speed { get; set; }
        /// <summary>"Without provoking opportunity attacks" (frenzied skirmish).</summary>
        public bool NoOpportunity { get; set; }
        /// <summary>"To a square where you have cover or concealment" (shadow stride): the move must end where the user can stay hidden.</summary>
        public bool EndsInShelter { get; set; }
        /// <summary>"Move a number of squares equal to your Dexterity modifier (minimum 1)" (sudden surge): at least one square.</summary>
        public bool MinimumOne { get; set; }
        /// <summary>"As long as you can end your move adjacent to an enemy" (into the fray): the move must end next to an enemy.</summary>
        public bool EndAdjacentToEnemy { get; set; }
        /// <summary>"You must charge as part of this attack" (iron dragon charge): the movement before the attack is a charge on the target.</summary>
        public bool Charge { get; set; }
    }

    public sealed class AttackDefinition
    {
        /// <summary>A monster's printed attack bonus (Brief 05 §4 D6). Null for adventurer powers.</summary>
        public int? Bonus { get; set; }
        /// <summary>The attack ability for adventurer powers ("Strength vs. AC").</summary>
        public Ability? Ability { get; set; }
        /// <summary>
        /// "Charisma or Constitution vs. Reflex": the abilities the attack may use. With <see cref="PowerDefinition.ChooseAtCreation"/>
        /// the character picks one when created (eldritch blast, dragon breath); otherwise the better one is used.
        /// </summary>
        public List<Ability> AbilityOptions { get; set; } = new List<Ability>();
        /// <summary>A bonus written into the power ("Strength + 2 vs. AC").</summary>
        public int PowerBonus { get; set; }
        public DefenseKind Defense { get; set; }
        /// <summary>"Strength vs. AC (melee) or Dexterity vs. AC (ranged)": the ability used when the attack is ranged.</summary>
        public Ability? RangedAbility { get; set; }
        /// <summary>"Two attacks" (2): in melee the first uses the main weapon and the second the off-hand weapon. 0 or 1: one attack.</summary>
        public int Attacks { get; set; }
        /// <summary>The attack is made with the off-hand weapon ("Strength vs. AC (off-hand weapon)").</summary>
        public bool OffHand { get; set; }
        /// <summary>"If the target is marked by you, the attack can score a critical hit on a roll of 19-20" (thunder smite): the lowest roll, 0 for none.</summary>
        public int CriticalMinIfMarkedByUser { get; set; }
        /// <summary>"You must spend a healing surge without regaining any hit points" (martyr's retribution).</summary>
        public bool SpendsHealingSurge { get; set; }
        /// <summary>"+ 1 per enemy adjacent to you" (valiant strike).</summary>
        public int BonusPerAdjacentEnemy { get; set; }
        /// <summary>"Make two attack rolls, take the higher result, and apply it to both targets" (split the tree).</summary>
        public bool RollTwiceTakeHigher { get; set; }
        /// <summary>"Weapon: If you're wielding a light blade or a spear, you gain a bonus to the attack roll equal to your Dexterity modifier."</summary>
        public ConditionalAttackBonus ConditionalBonus { get; set; }
        /// <summary>"Gain a power bonus to this attack equal to your Wisdom modifier" (hawk's talon).</summary>
        public Ability? PowerBonusAbility { get; set; }
        /// <summary>"Ignore any penalties from cover or concealment (but not superior cover or total concealment)" (hawk's talon).</summary>
        public bool IgnoreCover { get; set; }
        /// <summary>"This attack does not provoke opportunity attacks" (close quarters shot).</summary>
        public bool NoOpportunity { get; set; }
        /// <summary>"Strength vs. AC, two attacks": every attack uses the main weapon (no off-hand weapon is named).</summary>
        public bool SameWeapon { get; set; }
        /// <summary>"If you're wielding a flail, a light blade, or a spear and have Dexterity 15 or higher, make the attack a third time" (rain of blows).</summary>
        public ExtraAttackRule ExtraAttack { get; set; }
        /// <summary>"If the first attack hits, you gain a +N bonus to the attack roll for the second attack" (two-in-one shot).</summary>
        public int BonusIfFirstHit { get; set; }
        /// <summary>"Shift 1 square and repeat the attack against another target" (storm of blows): the later attacks each follow
        /// a shift and take a new target, and a last shift ends the power.</summary>
        public bool ShiftBetween { get; set; }
        /// <summary>The squares of each of those shifts; 0 means 1.</summary>
        public int ShiftDistance { get; set; }
        public bool NoShiftAfterLast { get; set; }
        /// <summary>Ignores concealment, total concealment included (pinpointing arrow).</summary>
        public bool IgnoreConcealment { get; set; }
        /// <summary>A power bonus to the attack and extra damage against a creature that has scored a critical hit on the user's
        /// side (rule of order).</summary>
        public int BonusIfTargetHasCritted { get; set; }
        /// <summary>A bonus for the first, second and third attack ("Strength + 2 vs. AC" for a tertiary attack).</summary>
        public List<int> BonusByAttack { get; set; } = new List<int>();
        /// <summary>A critical hit on this natural roll or higher; with <see cref="CriticalGroups"/> only with those weapons.</summary>
        public int CriticalMin { get; set; }
        public List<string> CriticalGroups { get; set; } = new List<string>();
        /// <summary>After the attacks, shift this many squares (plus <see cref="RepeatShiftAbility"/>) and attack the burst again (cruel reaper).</summary>
        public int RepeatShift { get; set; }
        public Ability? RepeatShiftAbility { get; set; }
        /// <summary>One attack roll compared with these defenses as well: it hits if it beats any of them (perfect strike).</summary>
        public List<DefenseKind> AlsoDefenses { get; set; } = new List<DefenseKind>();
        /// <summary>With combat advantage, sneak attack and critical damage are doubled (assassin's point).</summary>
        public bool DoubleExtraWithAdvantage { get; set; }
        /// <summary>"If you target only one creature with this power, you gain a +N power bonus to the attack roll" (force volley).</summary>
        public int SingleTargetBonus { get; set; }
        /// <summary>"Until you miss or until you make five attacks" (blade cascade): a miss ends the attacks.</summary>
        public bool StopOnMiss { get; set; }
        /// <summary><see cref="Attacks"/> attacks against every target (wounding whirlwind), not spread over them.</summary>
        public bool AttacksPerTarget { get; set; }
        /// <summary>The lowest critical roll against a bloodied target (slaying strike); 0 for none.</summary>
        public int CriticalMinIfTargetBloodied { get; set; }
    }

    /// <summary>A weapon-and-ability condition under which a power's attack is made once more (rain of blows).</summary>
    public sealed class ExtraAttackRule
    {
        /// <summary>Weapon groups ("Flail", "Light blade", "Spear").</summary>
        public List<string> Groups { get; set; } = new List<string>();
        public Ability Ability { get; set; }
        /// <summary>The ability score needed (15).</summary>
        public int MinScore { get; set; }
    }

    /// <summary>
    /// A bonus to an attack roll that depends on the weapon (armor-piercing thrust, sweeping blow) or on a class feature (the
    /// Brutal Scoundrel line of topple over).
    /// </summary>
    public sealed class ConditionalAttackBonus
    {
        /// <summary>Weapon groups ("Light blade", "Spear", "Axe"...); empty: any weapon.</summary>
        public List<string> Groups { get; set; } = new List<string>();
        /// <summary>The class feature the user must have, or null.</summary>
        public ClassFeature? Feature { get; set; }
        public Ability Ability { get; set; }
        /// <summary>"One-half your Strength modifier".</summary>
        public bool Half { get; set; }
    }

    /// <summary>"Increase damage to 2[W] + Strength modifier at 21st level."</summary>
    public sealed class ScalingDefinition
    {
        /// <summary>The number a resistance or regeneration step has from this level (stone's endurance, longtooth shifting).</summary>
        public int Amount { get; set; }
        public int Level { get; set; }
        /// <summary>The new [W] multiple for the power's first damage step.</summary>
        public int WeaponDice { get; set; }
        /// <summary>The new dice for the power's first damage step ("2d10 at 21st level").</summary>
        public string Dice { get; set; }
        /// <summary>The new flat number for the first damage step, or for divine challenge's damage ("Level 11: 6 + ...").</summary>
        public int Flat { get; set; }
        /// <summary>The new "+N bonus to the attack roll" printed with the attack ("Level 11: The bonus increases to +4").</summary>
        public int AttackBonus { get; set; }
        /// <summary>The burst size from this level ("5 at 21st level").</summary>
        public int RangeSize { get; set; }
    }

    /// <summary>Kinds of effect step (Brief 05 §3.3).</summary>
    public enum StepKind
    {
        /// <summary>"+N bonus to your next attack roll or saving throw before the end of your next turn" (divine fortune).</summary>
        NextRollBonus,
        /// <summary>"The target makes a saving throw [with a bonus equal to your X modifier]" (divine mettle): one save now.</summary>
        SavingThrow,
        /// <summary>"Apply your X modifier as extra damage on your next attack this turn" (divine strength).</summary>
        NextAttackDamage,
        /// <summary>
        /// Divine challenge: mark the target until you use the power again; radiant damage (Amount + Ability) the first time
        /// each round it attacks your allies without you; the mark ends if you don't engage it on your turn.
        /// </summary>
        DivineChallenge,
        /// <summary>Lay on hands: you spend a healing surge and regain nothing; the target regains hit points as if it spent one.</summary>
        TransferSurge,
        /// <summary>"Regains hit points as if it had spent a healing surge" (cure light wounds): no surge is spent.</summary>
        HealAsSurge,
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
        /// <summary>A bonus to damage rolls with a duration (against the target with <see cref="EffectStep.AgainstTarget"/>).</summary>
        DamageModifier,
        /// <summary>The recipient can spend a healing surge, regaining its surge value plus <see cref="EffectStep.Dice"/>.</summary>
        SpendHealingSurge,
        /// <summary>The recipient can't shift for the duration ("the target ... cannot shift").</summary>
        PreventShift,
        /// <summary>
        /// "All ranged attack rolls against the target gain a +4 power bonus" (blazing beacon): <see cref="EffectStep.Amount"/>
        /// to every attacker's roll against the recipient, ranged ones only with <see cref="EffectStep.RangedOnly"/>.
        /// </summary>
        AttackBonusAgainst,
        /// <summary>
        /// "One ally you can see gains combat advantage against the target" (daunting light): the chosen ally (the recipient) has
        /// combat advantage against the power's target for the duration.
        /// </summary>
        AllyCombatAdvantage,
        /// <summary>A skill, travel or roleplay effect that does nothing in a fight (astral speech, feather fall): using it only spends the power.</summary>
        NoCombatEffect,
        /// <summary>"Each target regains the use of his or her second wind" (divine vigor).</summary>
        RegainSecondWind,
        /// <summary>"Increase the ally's speed by 2", "a –2 penalty to speed" (quick step, shroud of black steel): <see cref="EffectStep.Amount"/>, negative for a penalty.</summary>
        SpeedModifier,
        /// <summary>"Regeneration 2 + your Constitution modifier when you are bloodied" (boundless endurance); with <see cref="EffectStep.When"/> = UserBloodied only while bloodied.</summary>
        Regeneration,
        /// <summary>"The targets make saving throws against every effect that a save can end" (turn the tide).</summary>
        SavingThrowAll,
        /// <summary>"You switch places with the target" (bait and switch): the user and the target (of the same size) swap squares.</summary>
        SwitchPlaces,
        /// <summary>Make the power's secondary attack (<see cref="PowerDefinition.Secondary"/>).</summary>
        SecondaryAttack,
        /// <summary>"Switch places with a willing adjacent ally": a slide of the ally into your space, then your shift into its square.</summary>
        SwapWithAlly,
        /// <summary>
        /// The chosen ally makes a melee basic attack against the target as a free action, adding the user's
        /// <see cref="EffectStep.Ability"/> modifier to the damage (commander's strike, hammer and anvil).
        /// </summary>
        AllyBasicAttack,
        /// <summary>
        /// Leaf on the wind: the user (if adjacent to the target) or an ally adjacent to it swaps places with the target,
        /// sliding it 1 square and shifting 1 square.
        /// </summary>
        SwapWithTarget,
        /// <summary>
        /// White raven onslaught: until the step's duration ends, the recipient (and, with <see cref="EffectStep.Within"/>,
        /// its allies within that many squares of it) slides an adjacent ally <see cref="EffectStep.Distance"/> squares after
        /// each successful attack.
        /// </summary>
        SlideAllyAfterHit,
        /// <summary>
        /// Furious smash: the user's <see cref="EffectStep.Ability"/> modifier as a power bonus to the recipient's attack roll
        /// and damage roll on its next attack against the target, lost at the end of the recipient's next turn.
        /// </summary>
        AllyNextAttackBonus,
        /// <summary>
        /// Sacred flame: the recipient chooses <see cref="EffectStep.Steps"/> or <see cref="EffectStep.Otherwise"/> (temporary
        /// hit points or a saving throw).
        /// </summary>
        AllyChoice,
        /// <summary>
        /// An effect that waits for something (<see cref="EffectStep.Hook"/>): riposte strike, hellish rebuke, dire radiance,
        /// on pain of death, armor of agathys, viper's strike, hit and run, pin the foe, trick strike. Its damage is the
        /// step's dice, flat amount and ability; a slide uses <see cref="EffectStep.Distance"/>.
        /// </summary>
        Hook,
        /// <summary>Regain <see cref="EffectStep.Amount"/> hit points, no healing surge spent ("you and all your allies in the burst regain 5 hit points").</summary>
        RegainHitPoints,
        /// <summary>
        /// Cause fear: "The target moves its speed + your Charisma modifier away from you" (cleric.md PHB p. 63). The extra
        /// squares are the step's ability modifier; the path is the game's choice (Brief 08 G7).
        /// </summary>
        Flee,
        /// <summary>"You use your second wind" (dwarven resilience): as the second wind action, without its standard action.</summary>
        SecondWind,
        /// <summary>"You teleport up to N squares" (fey step): the user teleports up to <see cref="EffectStep.Distance"/> squares.</summary>
        Teleport,
        /// <summary>"Choose one of the following" (knack for success): the user picks one of <see cref="EffectStep.Options"/>.</summary>
        ChooseOne,
        /// <summary>"Make a basic attack against the enemy" (fox's cunning): the user's basic attack, + the step's ability modifier to the roll.</summary>
        BasicAttack,
        /// <summary>
        /// A reroll or bonus that a triggered power gives an attack roll or saving throw (elven accuracy, second chance,
        /// heroic effort): the attack roll and saving throw code offers it at its trigger (Brief 08 G2). <see cref="EffectStep.Amount"/>:
        /// the bonus; 0 for a reroll.
        /// </summary>
        RollReaction,
        /// <summary>Creates a zone or a conjuration (<see cref="EffectStep.Zone"/>); applied once per use of the power.</summary>
        Zone,
        /// <summary>
        /// Phalanx movement (MV hobgoblins): the user shifts <see cref="EffectStep.Distance"/> squares, and each ally that was
        /// adjacent to it can shift that far to a square adjacent to the user (a free action).
        /// </summary>
        PhalanxShift,
        /// <summary>
        /// A monster's grab ("the zombie grabs the target (escape DC 12)"): the target is grabbed until it escapes or the grab
        /// ends (02 §8 "Grabbed"); <see cref="EffectStep.Amount"/> is the escape DC, 0 for the default.
        /// </summary>
        Grab,
        /// <summary>"The conjuration or the zone is destroyed. All its effects end" (dispel magic).</summary>
        DispelZone,
        /// <summary>"Roll a d20. On a 15 or higher, the zombie is instead reduced to 1 hit point": <see cref="EffectStep.Amount"/> is the roll needed.</summary>
        SurviveOnRoll,
        /// <summary>
        /// "The goblin can change the attack's target to an adjacent ally of the goblin's level or lower" (MV Goblin Hex Hurler's
        /// lead from the rear): carried out where the attack is resolved, for a <see cref="TriggerKind.HitByRangedAttack"/> power.
        /// </summary>
        RedirectAttack,
        /// <summary>
        /// "The target can make a basic attack as a free action" (MV Hobgoblin Beast Master's attack command): the ally that
        /// is the power's target makes a melee or ranged basic attack against an enemy of its choice.
        /// </summary>
        TargetBasicAttack,
        /// <summary>
        /// "The target takes 3d6 + 1 damage if it moves during its turn (save ends)" (MV Goblin Hex Hurler's stinging hex): the
        /// damage (dice, flat, types) the first time the target moves in each of its turns, until it saves.
        /// </summary>
        DamageIfMoves,
        /// <summary>
        /// "At the end of the encounter, the target makes a saving throw. On a failure, the target contracts [disease]"
        /// (RC p. 184; MV Dire Rat): the target is exposed to the disease <see cref="EffectStep.Disease"/>.
        /// </summary>
        Disease,
        /// <summary>
        /// What an interrupt or reaction does to the attack that triggered it (see <see cref="EffectStep.Interrupt"/>): the attack
        /// code reads these steps; the rest of the power's steps are applied as for any power.
        /// </summary>
        AttackInterrupt,
        /// <summary>"On a miss, the effect ends" (summons of khirad): ends the user's minor-action curse on the target.</summary>
        EndCurse,
        /// <summary>"You teleport the target to an unoccupied square within N squares of you" (summons of khirad): <see cref="EffectStep.Distance"/>.</summary>
        TeleportTarget,
        /// <summary>
        /// "The target must use a free action to make a melee basic attack against one of its adjacent allies of your choice"
        /// (crown of madness).
        /// </summary>
        ForcedBasicAttack,
        /// <summary>"Any attack roll against the target can score a critical hit on a roll of 18-20" (sunder armor): <see cref="EffectStep.Amount"/> is the lowest roll.</summary>
        CriticalRangeAgainst,
        /// <summary>"Cannot be pulled, pushed, or slid" (hold the line).</summary>
        NoForcedMovement,
        /// <summary>"The target must roll twice for its next attack and use the lower of the two rolls" (sign of ill omen); the rider gives a penalty to both.</summary>
        RollTwiceLower,
        /// <summary>
        /// The curse of five fates (thief of five fates): <see cref="EffectStep.Amount"/> penalty to attack rolls and saving throws,
        /// <see cref="EffectStep.Flat"/> vulnerability to all damage, ending after <see cref="EffectStep.Count"/> instances of the
        /// target making an attack roll, making a saving throw or taking damage.
        /// </summary>
        FateCurse,
        /// <summary>"You and all of your allies in range are invisible to the target until the end of your next turn" (mire the mind).</summary>
        InvisibleAlliesToTarget,
        /// <summary>"You and your ally trade spaces" (fey switch): a teleport, not a shift.</summary>
        TeleportSwap,
        /// <summary>
        /// "Allies ignore ongoing damage on any turn they start adjacent to you, neither taking ongoing damage nor making saving
        /// throws to end it" (ease suffering).
        /// </summary>
        IgnoreOngoingNearUser,
        /// <summary>
        /// "An ally within 5 squares of you makes a basic attack with combat advantage as a free action against a target of his
        /// or her choice" (surprise attack): the recipient ally; the bonus to its attack roll is the step's amount plus ability.
        /// </summary>
        AllyFreeBasicAttack,
        /// <summary>"Gain resist N to all damage" for the duration (cloak of resistance): <see cref="EffectStep.Amount"/>.</summary>
        ResistDamage,
        /// <summary>A potion of healing: the recipient spends a healing surge and regains <see cref="EffectStep.Amount"/> hit points
        /// instead of its surge value.</summary>
        DrinkPotion,
        /// <summary>"You slide one ally adjacent to the target up to 5 squares to another square adjacent to the target" (surround foe), through the target's space.</summary>
        SlideAllyAroundTarget,
        /// <summary>"If you are marked, end that condition" (ignoble escape).</summary>
        EndMarked,
        /// <summary>"The target gains vulnerability 5 to radiant damage" (sign of vulnerability): <see cref="EffectStep.Amount"/> and <see cref="EffectStep.Types"/>.</summary>
        TypeVulnerability,
        /// <summary>"The target is invisible until the end of your next turn" (wizard invisibility): every enemy of the target can't see it; it shows itself by attacking.</summary>
        Invisible,
        /// <summary>"Three duplicate images of yourself appear ... you gain a +6 power bonus to AC" (mirror image): <see cref="EffectStep.Count"/> images, <see cref="EffectStep.Amount"/> bonus; each miss costs one image and 2 points.</summary>
        MirrorImage,
        /// <summary>"Enemies 5 or more squares away from you cannot see you" (blur): <see cref="EffectStep.Distance"/> squares.</summary>
        UnseenBeyond,
        /// <summary>
        /// Resistance to a damage type the user picks (wizard resistance): the step's <see cref="EffectStep.Amount"/> plus the user's level
        /// (with <see cref="EffectStep.HalfLevel"/> only half of it) plus the ability modifier; <see cref="EffectStep.Options"/> name the types.
        /// </summary>
        GainResistance,
        /// <summary>"Make a Stealth check" without the penalty for movement (fleeting ghost, shadow stride); <see cref="EffectStep.Stride"/>: keeps the hiding of those it beats.</summary>
        StealthCheck,
        /// <summary>"If the target moves more than half its speed in a single action, it falls prone at the end of its movement" (walking wounded).</summary>
        ProneIfMovesFar,
        /// <summary>"You automatically succeed on an Acrobatics check to escape from a grab" (rogue certain freedom): every grab on the user ends.</summary>
        EscapeGrab,
        /// <summary>"You gain a +10 bonus to your initiative check" (battle awareness): <see cref="EffectStep.Amount"/>.</summary>
        InitiativeBonus,
        /// <summary>
        /// "Any ally gains a +1 shield bonus to AC while adjacent to you. If you are using a shield, the bonus increases to +2 and applies
        /// to Reflex defense as well" (stalwart guard): <see cref="EffectStep.Amount"/>, and <see cref="EffectStep.ShieldAmount"/> with a shield.
        /// </summary>
        AdjacentAllyDefense,
        /// <summary>"You take half that ally's damage until the end of the encounter" (divine bodyguard): the target is the protected ally.</summary>
        Bodyguard,
        /// <summary>"You assume a shadowy form ... insubstantial, gain fly 6, and can't take standard actions" (shadow form): <see cref="EffectStep.Amount"/> is the fly speed.</summary>
        ShadowForm,
        /// <summary>"Reverting to your normal form is a minor action" (shadow form).</summary>
        RevertShadowForm,
        /// <summary>"The target takes a move action as a free action" (knight's move): the ally moves up to its speed.</summary>
        AllyMove,
        /// <summary>
        /// "Every ally within 10 squares of you can move 3 squares and make a melee basic attack against one target of his or her choice as a
        /// free action. These attacks deal no damage but knock a target prone on a hit" (knock them down): <see cref="EffectStep.Within"/> and <see cref="EffectStep.Distance"/>.
        /// </summary>
        AllyMoveAndAttack,
        /// <summary>
        /// "If the ally hits, he or she adds your Intelligence modifier to the damage roll and pushes the attack's target 2 squares. The ally can
        /// shift 2 squares to remain adjacent" (guide the charge): <see cref="EffectStep.Ability"/>, <see cref="EffectStep.Distance"/> (push), <see cref="EffectStep.Amount"/> (shift).
        /// </summary>
        ChargeBoost,
        /// <summary>"When you are adjacent to the target and it walks or runs, you can cancel that movement as an immediate interrupt" (villain's nightmare): marks the target.</summary>
        CancelMovement,
        /// <summary>"An ally of your choice within 5 squares of you can charge a target that you charge" (iron dragon charge): <see cref="EffectStep.Within"/>.</summary>
        AlliesMayCharge,
        /// <summary>
        /// The target can't regain hit points (<see cref="EffectStep.Amount"/> 0) or regains half of the normal number (1) for the
        /// step's duration (MV Shambling Mummy's rotting grasp, Troglodyte Mauler's bite).
        /// </summary>
        HealingModifier,
        /// <summary>"When you shift, you can shift 1 additional square" (expeditious stride): <see cref="EffectStep.Amount"/> extra squares for the recipient's shifts.</summary>
        ShiftBonus,
        /// <summary>"Your movement is not hindered by difficult terrain" (undaunted stride).</summary>
        IgnoreDifficultTerrain,
        /// <summary>
        /// "Move a number of squares equal to 1 + your Wisdom modifier" (open the range): the user moves (not shifts) up to
        /// <see cref="EffectStep.Distance"/> + <see cref="EffectStep.DistanceAbility"/> squares as a free movement the session carries out;
        /// <see cref="EffectStep.NotAdjacentToTrigger"/>: not ending next to the creature that triggered the power.
        /// </summary>
        FreeMove,
        /// <summary>
        /// "The target cannot attack (save ends)" (rune of peace's hit); with <see cref="EffectStep.AgainstUser"/> "cannot attack you"
        /// (its miss): the recipient can't make attacks (or can't attack the user).
        /// </summary>
        CannotAttack,
        /// <summary>"The target doesn't get a standard action on its turns".</summary>
        ForbidStandardActions,
        /// <summary>"Vulnerability N to all attacks".</summary>
        AllVulnerability,
        /// <summary>A fly speed: <see cref="EffectStep.Amount"/> squares, or the creature's speed plus <see cref="EffectStep.Flat"/>.</summary>
        Flight,
        Insubstantial,
        /// <summary>"Your attacks can score a critical hit on a roll of N-20".</summary>
        CriticalRangeOwn,
        /// <summary>"You take damage equal to your level" (warlock's bargain): <see cref="EffectStep.Ability"/> is subtracted.</summary>
        LoseHitPointsByLevel,
        /// <summary>"The target hits itself with its melee basic attack" (fool's opportunity).</summary>
        TargetHitsItself,
        /// <summary>"The target and one adjacent creature take N damage" after a slide (flying foe).</summary>
        SlamAdjacent,
        /// <summary>An Athletics check to jump with a +<see cref="EffectStep.Amount"/> bonus, then move that far (01 §Athletics).</summary>
        Jump,
        /// <summary>The creature spends a minor action on its next turn (picking up what it was disarmed of).</summary>
        LoseMinorAction,
        /// <summary>"When you or an ally hits the target, that attack also deals ongoing N damage" (make them bleed).</summary>
        BleedsWhenHit,
        /// <summary>"Allies can follow up a standard action with a basic attack as a free action" (victory surge).</summary>
        FollowUpBasicAttack,
        /// <summary>The target can't be targeted until the effect ends (ice tomb, resilient sphere).</summary>
        Untargetable,
        /// <summary>When the user takes damage, the target takes half as much psychic damage (fates entwined).</summary>
        ShareDamage,
        /// <summary>The target rerolls every attack that hits while cursed by the user (accursed shroud).</summary>
        RerollHits,
        /// <summary>The next hit on the target by the user or an ally is a critical hit (prophecy of doom).</summary>
        ProphecyOfDoom,
        /// <summary>The creature can't score critical hits (good omens).</summary>
        NoCriticals,
        /// <summary>An attack at the start of the user's next turn, bursting from the target (radiant brilliance).</summary>
        DelayedSecondary,
        /// <summary>Once on each turn that the user hits, an ally regains 1d6 + Wisdom modifier hit points (healing font).</summary>
        HealAllyOnHit,
        /// <summary>The target can't make an attack that doesn't include the user (just radiance).</summary>
        MustInclude,
        /// <summary>The user's divine challenge targets two enemies (none shall pass).</summary>
        DoubleChallenge,
        /// <summary>This power is not expended.</summary>
        KeepPower,
        /// <summary>The user gets +<see cref="EffectStep.Amount"/> to attack rolls (and to damage with <see cref="EffectStep.AlsoDamage"/>)
        /// against the target; against everyone when the step applies to the user.</summary>
        BonusVersus,
        /// <summary>Regain the use of an expended attack power of <see cref="EffectStep.Regain"/> usage.</summary>
        RegainPower,
        GainActionPoint,
        /// <summary>The target is also the user's quarry until the end of the encounter.</summary>
        DesignateQuarry,
        /// <summary>Use a Stealth check in place of the initiative check.</summary>
        StealthInitiative,
        /// <summary>Ends the effects that immobilize, restrain or slow.</summary>
        EndHindrance,
        /// <summary>The user's weapon damage die is one size larger.</summary>
        LargerWeaponDie,
        /// <summary>The creature answers what the target does (<see cref="EffectStep.Watch"/>).</summary>
        Watch,
        /// <summary>The target can't move nearer to the user.</summary>
        CannotApproach,
        /// <summary>The target's attacks do no damage to one ally the user picks (sentinel strike).</summary>
        NoDamageToAlly,
        /// <summary>The user gets +<see cref="EffectStep.Amount"/> to the attack and damage of opportunity attacks against the
        /// target, which knock it prone (unbalancing attack).</summary>
        OpportunityPunish,
        /// <summary>The target attacks every creature that provokes, allies included, with +<see cref="EffectStep.Amount"/>.</summary>
        AttacksEveryone,
        /// <summary>The target must attack whoever last attacked the user (delusions of loyalty).</summary>
        Delusion,
        /// <summary>Opportunity attacks against the creature hit their own maker (bloody path).</summary>
        OpportunityBackfire,
        /// <summary>The user sees and attacks from the target's square (eye of the warlock).</summary>
        RemoteEye,
        /// <summary>A grab that knocks the target out on the third sustain; misses against the user hit it instead (garrote grip).</summary>
        Garrote,
        /// <summary>A bonus to saving throws.</summary>
        SaveBonus,
        /// <summary>
        /// "All attacks made with the weapon deal an extra 1d6 radiant damage ... the enemy takes a -2 penalty to AC" (weapon of the gods):
        /// the target's held weapon (<see cref="EffectStep.Dice"/>, <see cref="EffectStep.Types"/>, <see cref="EffectStep.Amount"/> = the AC penalty).
        /// </summary>
        WeaponBlessing,
        /// <summary>"The target is whisked away to a place of safety in the Astral Sea for 3 rounds" (astral refuge): <see cref="EffectStep.Count"/> turns.</summary>
        AstralRefuge,
        /// <summary>"Move into the space of an adjacent creature larger than you" (close quarters): the user (Applies = Target: the creature) is entered by the session.</summary>
        ShareSpace,
        /// <summary>A creature in the user's space is slid 1 square out of it and its close quarters ends (the host's shake-off attack).</summary>
        ThrowRider,

        // ---- Epic tier (levels 21-30) ----
        /// <summary>"The only attacks the target can make are basic attacks" (supremacy of steel).</summary>
        OnlyBasicAttacks,
        /// <summary>Follow-up blow: once a round, a melee hit is followed by an off-hand basic attack at -2.</summary>
        OffHandFollowUp,
        /// <summary>The target fails its next saving throw against a chosen effect (warlord's doom).</summary>
        DoomSave,
        /// <summary>Extra actions that can't be used to attack (time stop): <see cref="EffectStep.Count"/> extra move actions.</summary>
        ExtraStandardActions,
        /// <summary>Immobilized, out of everyone's reach but the user's, and unable to attack, all ending with one save (tartarean tomb, seal of binding).</summary>
        Entomb,
        /// <summary>"Every effect that a save can end is removed" (purify).</summary>
        ClearSaveEnds,
        /// <summary>"Any penalties to attack rolls or defenses affecting the targets are removed" (cleansing burst).</summary>
        ClearPenalties,
        /// <summary>Gift of life: heal up to half your maximum (or return the dead at 0), and take the same amount.</summary>
        GiftOfLife,
        /// <summary>The user takes the damage the target deals to others (martyr's smite).</summary>
        Martyr,
        /// <summary>The target takes its own attack's damage: <see cref="EffectStep.Amount"/> 1 all of it, 2 half of it.</summary>
        Backlash,
        /// <summary>The user teleports to the square the ally left, having teleported the ally (sublime transposition).</summary>
        TakeTargetsPlace,
        /// <summary>A melee attack by the target against the user can be turned onto another creature (dance of death).</summary>
        MisdirectMelee,
        /// <summary>Enemies the user has cover or concealment from treat it as invisible (forest ghost).</summary>
        ForestGhost,
        /// <summary>Attackers roll twice and use the lower (entropic ward); each miss that causes gives +1 to the user's next attack.</summary>
        AttackersRollTwice,
        /// <summary>The user takes half damage from the target's attacks (diamond shield defense).</summary>
        HalveDamageFromTarget,
        /// <summary>A bonus to the damage of charge attacks: <see cref="EffectStep.Ability"/> modifier (devastating charge).</summary>
        ChargeDamageBonus,
        /// <summary>When an ally scores a critical hit, each ally makes a basic attack (relentless assault).</summary>
        CritsRally,
        /// <summary>The recipient's fighter at-will and encounter weapon powers deal 1[W] extra (force the battle).</summary>
        ExtraWeaponDice,
        /// <summary>
        /// The target is removed from play: <see cref="EffectStep.Count"/> turns of the user (hurl through hell), until its own
        /// next turn (banish to the void, <see cref="EffectStep.TargetsTurn"/>), or until it makes an Intelligence check against
        /// the user's Will (maze, <see cref="EffectStep.MazeCheck"/>).
        /// </summary>
        Banish,
        /// <summary>Regain one expended attack or utility power with the Arcane keyword (shape magic).</summary>
        RegainArcanePower,
        /// <summary>Deadly trickster's epic trick: one of four recoveries.</summary>
        EpicTrick,
        /// <summary>One of the avenger's special effects; <see cref="EffectStep.Trick"/> says which.</summary>
        Avenger,
        /// <summary>A barbarian or warden effect; <see cref="EffectStep.Primal"/> says which.</summary>
        Primal,
        /// <summary>
        /// "Whenever an ally hits the target, that ally regains hit points equal to your Charisma modifier" (stirring shout), "any ally who
        /// hits the target gains temporary hit points" (war song strike): until the step's duration ends, each hit on the target by the user
        /// or an ally of the user rewards the attacker with temporary hit points (<see cref="EffectStep.Count"/> 0) or healing (1):
        /// <see cref="EffectStep.Amount"/> plus the <see cref="EffectStep.Ability"/> modifier.
        /// </summary>
        HitReward,
    }

    /// <summary>What an <see cref="StepKind.AttackInterrupt"/> step does to the triggering attack.</summary>
    public enum AttackInterruptKind
    {
        /// <summary>"Cancel the combat advantage you were about to grant to the attack" (fighter no opening).</summary>
        CancelCombatAdvantage,
        /// <summary>"Reduce the damage from the attack by 5 + your Constitution modifier" (fighter unbreakable).</summary>
        ReduceDamage,
        /// <summary>"You take no damage from the attack" (fighter last-ditch evasion, warlock shielding shades).</summary>
        NoDamage,
        /// <summary>"You are hit by the attack instead" (paladin martyr's blessing).</summary>
        TakeHitInstead,
        /// <summary>"A close attack or an area attack targeting you automatically hits you, and any of your allies who are also hit take only half damage" (paladin noble shield).</summary>
        AutoHitAndHalveAllies,
        /// <summary>"The target takes a penalty to its attack roll for the triggering attack" (ranger disruptive strike).</summary>
        PenalizeAttack,
        /// <summary>"The attacker must reroll the attack roll" (wizard displacement).</summary>
        Reroll,
        /// <summary>The attack, on a hit of the user's own attack, strikes another enemy instead (redirected death).</summary>
        Redirect,
        /// <summary>The attack has no effect on the user (shape the dream).</summary>
        Negate,
        /// <summary>The attack misses the user's allies and hits the user (strike me instead).</summary>
        AutoHitMissAllies,
        /// <summary>The triggering attack misses if every one of the counter attacks hit (weave a web of steel).</summary>
        NegateIfAllHit,
        /// <summary>The triggering attack does half damage if the counter attack misses.</summary>
        HalveDamageOnMiss,
        /// <summary>The counter attacker first moves next to the attacker (defy death).</summary>
        MoveAdjacent,
    }

    /// <summary>Who an effect step applies to.</summary>
    public enum StepTarget
    {
        Target,
        User,
        /// <summary>"An enemy adjacent to you other than the target" (chosen by the user).</summary>
        AdjacentEnemyOtherThanTarget,
        /// <summary>"One ally within N squares of you" / "one ally you can see" (chosen by the user; <see cref="EffectStep.Within"/>).</summary>
        OneAlly,
        /// <summary>"You or one ally within N squares of you" (chosen by the user).</summary>
        UserOrOneAlly,
        /// <summary>"You or an ally within N squares of the creature the trigger is about" (Raven Queen's Blessing).</summary>
        UserOrOneAllyNearSubject,
        /// <summary>"You and one adjacent ally".</summary>
        UserAndOneAlly,
        /// <summary>"Allies within N squares of you": each of them.</summary>
        Allies,
        /// <summary>"You and each ally within N squares of you".</summary>
        UserAndAllies,
        /// <summary>"One ally adjacent to the target" (chosen by the user).</summary>
        AllyAdjacentToTarget,
        /// <summary>"One ally adjacent to either you or the target" (chosen by the user).</summary>
        AllyAdjacentToUserOrTarget,
        /// <summary>"Allies in the blast": each of the user's allies in the power's area.</summary>
        AlliesInArea,
        /// <summary>"A number of enemies adjacent to you equal to your X modifier", other than the target (chosen by the user).</summary>
        AdjacentEnemiesOtherThanTarget,
        /// <summary>"You and all your allies in the burst": the user and each of its allies in the power's area.</summary>
        UserAndAlliesInArea,
        /// <summary>"You and each ally adjacent to the target" (strengthen the faithful).</summary>
        UserAndAlliesAdjacentToTarget,
        /// <summary>"Each ally within N squares of you" without the user (stand the fallen).</summary>
        AlliesNearNotUser,
        /// <summary>"Bloodied allies within N squares of you" (invigorating smite).</summary>
        BloodiedAlliesWithin,
        /// <summary>"Creatures adjacent to the target" (fiery bolt): everyone next to the target, friend or foe, the target itself aside.</summary>
        CreaturesAdjacentToTarget,
        /// <summary>The creature a triggered power is about: the ally that was hit, the creature that took damage, the ally that scored a critical hit.</summary>
        TriggerSubject,
        /// <summary>"Each of your enemies adjacent to the target" (curse of the bloody fangs): the target itself aside.</summary>
        EnemiesAdjacentToTarget,
        /// <summary>"All of your enemies within N squares of the target".</summary>
        EnemiesWithinOfTarget,
        /// <summary>Every ally of the user next to the target.</summary>
        AlliesAdjacentToTarget,
        /// <summary>One ally (other than the user) in the area of the attack (MM3 Gnoll Pack Lord's feed on the weak).</summary>
        OneAllyInArea,
        /// <summary>One enemy of the user within the step's <see cref="EffectStep.Within"/> squares of the target, other than the target (MV Orc Storm Shaman's lightning strike).</summary>
        OneEnemyWithinOfTarget,
        /// <summary>"All of your enemies you can see", within the step's <see cref="EffectStep.Within"/> squares of the user (0: any).</summary>
        VisibleEnemies,
    }

    /// <summary>Conditions an effect step can test.</summary>
    public enum StepCondition
    {
        WieldingTwoHandedWeapon,
        /// <summary>The target's size is at most one category larger than the user's.</summary>
        TargetAtMostOneSizeLarger,
        /// <summary>"If you marked the target".</summary>
        TargetMarkedByUser,
        /// <summary>"If both attacks hit" (two-fanged strike): checked on the second attack.</summary>
        BothAttacksHit,
        /// <summary>"If both attacks hit the same target" (thundertusk boar strike): checked on the second attack.</summary>
        BothAttacksHitSameTarget,
        /// <summary>"If the goblin has combat advantage against the target" (MV Goblin Cutthroat, Gray Wolf, Common Bandit).</summary>
        UserHasCombatAdvantage,
        /// <summary>"Against a prone target" (MV Gray Wolf).</summary>
        TargetProne,
        /// <summary>"If you dropped the target to 0 hit points or fewer with this attack" (white raven strike).</summary>
        TargetDropped,
        /// <summary>"While the drake is within 2 squares of an ally" (MV Guard Drake): an ally within the step's <see cref="EffectStep.Within"/> squares.</summary>
        UserWithinOfAlly,
        /// <summary>"Against a grabbed target" (MV Grasping Zombie).</summary>
        TargetGrabbed,
        /// <summary>"If you have at least three allies within range" (Harmony of Erathis): the step's <see cref="EffectStep.Within"/> squares.</summary>
        AtLeastThreeAlliesWithin,
        /// <summary>"If it does not have a creature grabbed" (MV Grasping Zombie).</summary>
        UserHasNoCreatureGrabbed,
        /// <summary>The attack being resolved is the power's first one (main weapon: "(first shot)" damage).</summary>
        FirstAttack,
        /// <summary>"If you're wielding an axe, a hammer, or a mace": the user's weapon is in one of the step's <see cref="EffectStep.Groups"/>.</summary>
        WieldingWeaponGroup,
        /// <summary>"If you are bloodied" (invigorating smite).</summary>
        UserBloodied,
        /// <summary>"(or a +2 bonus if you're using a shield)" (iron bulwark).</summary>
        UserUsingShield,
        /// <summary>"If the bugbear is hidden from its target" (MV Bugbear Backstabber's expert ambusher).</summary>
        UserHiddenFromTarget,
        /// <summary>"With a charge attack" (MV Battletested Orc): the attack is the one that ends a charge.</summary>
        UserCharged,
        /// <summary>"If it has fewer than two creatures grabbed" (MV Bear Grab).</summary>
        UserHasFewerThanTwoGrabbed,
        /// <summary>"Any enemy that has two or more of the gnoll's allies adjacent to it" (MV gnolls' pack attack): the target has two or more of the user's allies next to it.</summary>
        TargetAdjacentToTwoUserAllies,
        /// <summary>The third of a power's attacks (cruel cage of steel).</summary>
        ThirdAttack,
        SecondAttack,
        AnyTargetHit,
        NoTargetHit,
        /// <summary>No enemy of the user is adjacent to the target (death stroke).</summary>
        TargetHasNoAdjacentEnemy,
        TargetNotActed,
        TargetHasKeyword,
        NoDailyLeft,
        TargetHasCritted,
        TargetBloodied,
        TargetNotLargerThanUser,
        /// <summary>One attack roll beat at least two, or all three, of the defenses it was compared with (perfect strike).</summary>
        TwoDefensesHit,
        ThreeDefensesHit,
        /// <summary>The user has the feature named by the step's <see cref="EffectStep.Rider"/> (a class build's extra line).</summary>
        UserHasRiderFeature,
        /// <summary>"If you are raging".</summary>
        UserRaging,
        /// <summary>The power was aimed at exactly one creature (thunder of judgment's 2d6).</summary>
        OnlyOneTarget,
        /// <summary>A bloodied ally of the user is adjacent to the target (avenging light).</summary>
        BloodiedAllyNextToTarget,
        /// <summary>"If you rolled an even number on the attack roll" (a sorcerer's Wild Magic riders): the natural d20 against the target.</summary>
        AttackRollEven,
        /// <summary>"If you rolled an odd number on the attack roll" (mind hammer).</summary>
        AttackRollOdd,
    }

    /// <summary>
    /// The numbers a class-feature line puts in place of a step's own (pact riders, Rogue Tactics, Commanding Presence lines;
    /// 02 §5 Understanding Powers). Amount and Ability replace the step's amount or distance; ExtraAbility adds a modifier
    /// to a damage roll.
    /// </summary>
    public sealed class FeatureRider
    {
        public ClassFeature Feature { get; set; }
        public int Amount { get; set; }
        public Ability? Ability { get; set; }
        public bool Penalty { get; set; }
        public Ability? ExtraAbility { get; set; }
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
        /// <summary>For <see cref="StepKind.BasicAttack"/>: the id of the user's power to make the attack with ("use longbow"), not the first basic attack that reaches.</summary>
        public string UsePowerId { get; set; }
        /// <summary>For <see cref="StepKind.AllyFreeBasicAttack"/>: the attack gets no combat advantage (only surprise attack has it).</summary>
        public bool NoCombatAdvantage { get; set; }

        /// <summary>A shift of this many times the mover's speed (expeditious retreat); 0 to use <see cref="Distance"/>.</summary>
        public int SpeedTimes { get; set; }

        // Damage
        /// <summary>Extra dice, for example "1d6".</summary>
        public string Dice { get; set; }
        /// <summary>Number of [W].</summary>
        public int WeaponDice { get; set; }
        public int Flat { get; set; }
        /// <summary>Add this ability's modifier.</summary>
        public Ability? Ability { get; set; }
        /// <summary>"1[W] + Strength modifier damage (melee) or 1[W] + Dexterity modifier damage (ranged)": the ranged ability.</summary>
        public Ability? RangedAbility { get; set; }
        /// <summary>A second ability modifier to add ("1[W] + Dexterity modifier + Charisma modifier").</summary>
        public Ability? ExtraAbility { get; set; }
        /// <summary>
        /// "Charisma or Constitution modifier": add one of these modifiers. When the power's attack offers the same
        /// choice, the ability the attack used (or chose at creation) applies; otherwise the better modifier.
        /// </summary>
        public List<Ability> AbilityOptions { get; set; } = new List<Ability>();
        /// <summary>The damage type is the one chosen at creation (dragon breath).</summary>
        public bool ChosenType { get; set; }
        /// <summary>Use half the ability modifier (rounded down).</summary>
        public bool HalfAbility { get; set; }
        /// <summary>Add one-half the user's level (temporary hit points "equal to your Charisma modifier + one-half your level").</summary>
        public bool HalfLevel { get; set; }
        /// <summary>For a <see cref="StepKind.Hook"/> step: what the effect waits for.</summary>
        public EffectHook Hook { get; set; }
        /// <summary>No saving throw against the effect at the end of a turn in which the creature attacked (avenging flame).</summary>
        public bool NoSaveIfAttacked { get; set; }
        /// <summary>"Until the end of its next turn": the timed duration follows the affected creature's turns, not the user's.</summary>
        public bool TargetsTurn { get; set; }
        /// <summary>For a <see cref="StepKind.Disease"/> step: the disease's content id.</summary>
        public string Disease { get; set; }
        /// <summary>The disease <see cref="Disease"/> names, linked when the content library checks references.</summary>
        internal DiseaseDefinition DiseaseDefinition { get; set; }
        /// <summary>For a <see cref="StepKind.ChooseOne"/> step: the choices, one step each.</summary>
        public List<EffectStep> Options { get; set; } = new List<EffectStep>();
        /// <summary>For a <see cref="StepKind.Zone"/> step: the zone or conjuration the power creates.</summary>
        public ZoneDefinition Zone { get; set; }
        /// <summary>For a <see cref="StepKind.Grab"/> step: the power's conjuration does the grabbing, not its user (the hand of ice).</summary>
        public bool ByConjuration { get; set; }
        /// <summary>For a <see cref="StepCondition.WieldingWeaponGroup"/> condition: the weapon groups it names.</summary>
        public List<string> Groups { get; set; } = new List<string>();
        /// <summary>
        /// For a <see cref="StepKind.Condition"/> step: a penalty (a positive number) to the defense in <see cref="Defense"/> (all
        /// defenses if null) that ends with it ("ongoing 5 damage and a –2 penalty to AC (save ends both)"). The step's
        /// <see cref="Ability"/> adds that modifier to its ongoing damage ("ongoing damage equal to 5 + your Strength modifier").
        /// </summary>
        public int DefensePenalty { get; set; }
        /// <summary>For a <see cref="StepKind.Condition"/> step: the creature can't see the user ("you are invisible to the target").</summary>
        public bool InvisibleToTarget { get; set; }
        /// <summary>For a <see cref="StepKind.Condition"/> step: "vulnerability N to all your attacks".</summary>
        public int AttackVulnerability { get; set; }
        /// <summary>For a <see cref="StepKind.Condition"/> step on the user: "your healing powers restore +N hit points".</summary>
        public int HealingPowerBonus { get; set; }
        public DamageTypes Types { get; set; }
        /// <summary>Extra damage per square the user has shifted since the start of its turn (Brief 05 §4 D4).</summary>
        public int PerSquareShifted { get; set; }

        // Ongoing damage, temporary hit points, attack or defense modifier
        public int Amount { get; set; }
        /// <summary>Which avenger effect a <see cref="StepKind.Avenger"/> step is.</summary>
        public AvengerTrick Trick { get; set; }
        /// <summary>For a <see cref="StepKind.Primal"/> step.</summary>
        public PrimalDefinition Primal { get; set; }

        // Condition and durations
        public List<Condition> Conditions { get; set; } = new List<Condition>();
        /// <summary>
        /// For a condition step: the recipient also grants combat advantage to the user, under the same duration and saving
        /// throw ("the target is slowed and grants combat advantage to you (save ends both)"). A condition step's
        /// <see cref="Amount"/> is ongoing damage that ends with it ("slowed and takes ongoing 5 damage (save ends both)").
        /// </summary>
        public bool CombatAdvantageToUser { get; set; }
        /// <summary>
        /// For a condition step: the recipient grants combat advantage to every enemy for the duration ("The orc grants combat
        /// advantage until the start of its next turn", MV Battletested Orc's hacking frenzy).
        /// </summary>
        public bool GrantsCombatAdvantage { get; set; }
        public DurationKind Duration { get; set; } = DurationKind.SaveEnds;

        // Forced movement and shift
        public int Distance { get; set; }
        /// <summary>"A number of squares equal to your Wisdom modifier": this modifier is added to <see cref="Distance"/>.</summary>
        public Ability? DistanceAbility { get; set; }
        /// <summary>For a defense modifier: the one defense it changes, or null for all defenses.</summary>
        public DefenseKind? Defense { get; set; }
        /// <summary>A shift into the square the target left ("you can shift into the space the target occupied").</summary>
        public bool IntoVacatedSquare { get; set; }
        /// <summary>The step is optional for the user ("you can shift").</summary>
        public bool Optional { get; set; }
        /// <summary>For an <see cref="StepKind.AttackInterrupt"/> step: what it does to the triggering attack. <see cref="Amount"/> and
        /// <see cref="Ability"/> give its number (5 + Constitution modifier).</summary>
        public AttackInterruptKind? Interrupt { get; set; }
        /// <summary>For a defense modifier: it counts for the triggering attack only, and isn't an effect on its holder (slippery mind).</summary>
        public bool ThisAttackOnly { get; set; }
        /// <summary>"If the attack bloodies the target, the troll uses claw against it again" (MV Troll): the step happens only when this power's damage bloodied its target.</summary>
        public bool IfBloodiesTarget { get; set; }
        /// <summary>For a <see cref="StepKind.RollReaction"/> step: the reroll keeps the higher of the two rolls (dark one's own luck).</summary>
        public bool TakeHigher { get; set; }
        /// <summary>For a slide, pull or push: it can end only in a square adjacent to the user ("into a square adjacent to you").</summary>
        public bool EndsAdjacentToUser { get; set; }
        /// <summary>The step happens at most once in one use of the power, however many times its list comes round.</summary>
        public bool OnceInPower { get; set; }
        /// <summary>With <see cref="StepKind.Mark"/>: the target is marked by an ally of the user within <see cref="Within"/> squares, not by the user (misdirected mark).</summary>
        public bool MarkerIsAlly { get; set; }
        /// <summary>With <see cref="StepKind.CannotAttack"/> and <see cref="ProtectOneAlly"/>: the user can be the one protected ("choose yourself or an ally").</summary>
        public bool IncludeUser { get; set; }
        /// <summary>A hook that works "as long as you are able to make opportunity attacks" (rain of steel).</summary>
        public bool RequiresOpportunity { get; set; }
        /// <summary>The bonus of <see cref="StepKind.AdjacentAllyDefense"/> while the user is using a shield (+2); it then applies to Reflex too.</summary>
        public int ShieldAmount { get; set; }
        /// <summary>With <see cref="StepKind.FreeMove"/>: "you can't end your move adjacent to the triggering enemy" (open the range).</summary>
        public bool NotAdjacentToTrigger { get; set; }
        /// <summary>With <see cref="StepKind.CannotAttack"/>: the recipient can't attack the user only.</summary>
        public bool AgainstUser { get; set; }
        /// <summary>With <see cref="StepKind.CannotAttack"/>: the user picks one ally within <see cref="Within"/> squares; the
        /// recipient can't attack that ally.</summary>
        public bool ProtectOneAlly { get; set; }
        /// <summary>With <see cref="StepKind.AllyFreeBasicAttack"/>: a melee basic attack against the power's target only.</summary>
        public bool OnlyTheTarget { get; set; }
        /// <summary>A user's shift must end next to the target.</summary>
        public bool EndsAdjacentToTarget { get; set; }
        /// <summary>With <see cref="StepKind.Grab"/>: the grabbed creature is restrained.</summary>
        public bool Restrains { get; set; }
        /// <summary>With <see cref="StepKind.SpendHealingSurge"/>: the surge is spent and no hit points are regained.</summary>
        public bool WithoutHealing { get; set; }
        /// <summary>An effect that ends once the holder is bloodied (angelic presence).</summary>
        public bool UntilBloodied { get; set; }
        /// <summary>A condition that ends once the holder is no longer marked by the user (certain justice).</summary>
        public bool UntilUnmarked { get; set; }
        /// <summary>For <see cref="StepCondition.TargetHasKeyword"/>: undead, demon.</summary>
        public List<string> Keywords { get; set; }
        /// <summary>With <see cref="StepKind.DamageIfMoves"/>: the damage is for every square moved.</summary>
        public bool PerSquare { get; set; }
        public bool AlsoDamage { get; set; }
        public Combat.PowerUsage Regain { get; set; }
        /// <summary>A reduction by the user's level ("equal to your level").</summary>
        public bool PlusLevel { get; set; }
        /// <summary>A shift into the vacated square that is an ordinary shift when nothing was vacated.</summary>
        public bool OrAnywhere { get; set; }
        /// <summary>The ongoing damage on a critical hit, when different.</summary>
        public int CritAmount { get; set; }
        /// <summary>Extra [W] for each ally within this many squares of the user, up to <see cref="MaxWeaponDice"/> in all.</summary>
        public int PerAllyWithin { get; set; }
        public int MaxWeaponDice { get; set; }
        /// <summary>While the holder is next to the user, its saving throws against this effect take this penalty plus the modifier.</summary>
        public Ability? AdjacentSavePenalty { get; set; }
        /// <summary>With <see cref="StepKind.RegainHitPoints"/>: enough to reach half the maximum (no surrender).</summary>
        public bool ToHalfHitPoints { get; set; }
        /// <summary>With <see cref="StepKind.Hook"/>: the hook also gives this much ongoing damage, save ends (reaper's stance).</summary>
        public int HookOngoing { get; set; }
        /// <summary>With <see cref="StepKind.AllyBasicAttack"/>: if the ally hits, make the power's secondary attack (pillar to post).</summary>
        public bool ThenSecondary { get; set; }
        /// <summary>With <see cref="StepKind.TemporaryHitPoints"/>: the recipient's healing surge value is added (heart of the titan).</summary>
        public bool PlusSurgeValue { get; set; }
        /// <summary>A penalty to saving throws against this effect.</summary>
        public int SavePenalty { get; set; }
        /// <summary>Conditions that follow, save ends, once a save ends this one (immobilizing strike).</summary>
        public List<Condition> AfterSaveConditions { get; set; } = new List<Condition>();
        /// <summary>Damage the user takes each time it sustains the effect (seal of binding).</summary>
        public int SustainDamage { get; set; }
        /// <summary>With <see cref="StepKind.Banish"/>: the target escapes by an Intelligence check against the user's Will.</summary>
        public bool MazeCheck { get; set; }
        /// <summary>Regeneration equal to the user's highest ability score (divine regeneration).</summary>
        public bool HighestAbilityScore { get; set; }
        /// <summary>With <see cref="StepKind.RegainHitPoints"/>: half the damage this attack did to the target.</summary>
        public bool HalfDamageDealt { get; set; }
        public WatchDefinition Watch { get; set; }
        /// <summary>With <see cref="StepKind.OngoingDamage"/>: while it lasts, the holder's allies that start their turns within
        /// <see cref="Within"/> squares take this damage (holy spark).</summary>
        public string AuraDice { get; set; }
        /// <summary>With <see cref="StepKind.OngoingDamage"/>: while it lasts, the holder's enemies that start their turns next to
        /// it regain this many hit points plus <see cref="AuraHealAbility"/> modifier of the user (purifying fire).</summary>
        public int AuraHeals { get; set; }
        public Ability? AuraHealAbility { get; set; }
        /// <summary>A teleport that must end next to the creature that set the power off.</summary>
        public bool AdjacentToSubject { get; set; }
        /// <summary>With <see cref="StepKind.Hook"/>: the follow-up takes a standard action, not a minor one (fireswarm).</summary>
        public bool StandardAction { get; set; }
        /// <summary>With <see cref="StepKind.Invisible"/>: it lasts until the creature leaves its square, whatever else it does.</summary>
        public bool UntilItMoves { get; set; }
        /// <summary>With <see cref="StepKind.OngoingDamage"/>: ongoing damage that starts once a save ends this one.</summary>
        public int AfterSaveOngoing { get; set; }
        /// <summary>With <see cref="StepKind.Condition"/>: damage rolled at the start of each of the creature's turns while it lasts.</summary>
        public string StartDamageDice { get; set; }

        // Bonuses and penalties (attack, defense and damage modifiers)
        /// <summary>A power bonus (bonuses of the same type don't stack); otherwise untyped.</summary>
        public bool PowerBonus { get; set; }
        /// <summary>The ability modifier in <see cref="Ability"/> is subtracted ("a penalty equal to your Wisdom modifier").</summary>
        public bool Penalty { get; set; }
        /// <summary>
        /// The modifier applies only to attacks or damage against the power's target; for a defense modifier, only against
        /// the target's attacks ("a +2 power bonus to AC against the target's attacks").
        /// </summary>
        public bool AgainstTarget { get; set; }
        /// <summary>Only melee attack rolls.</summary>
        public bool MeleeOnly { get; set; }
        /// <summary>Only ranged attack rolls (<see cref="StepKind.AttackBonusAgainst"/>).</summary>
        public bool RangedOnly { get; set; }
        /// <summary>
        /// For a <see cref="StepKind.Condition"/> step that grants combat advantage: to the user and its allies, not just the user
        /// ("the target grants combat advantage to you and your allies").
        /// </summary>
        public bool CombatAdvantageToSide { get; set; }
        /// <summary>For a modifier step: the effect ends when its holder attacks ("lasts until the target attacks or until the end of your next turn").</summary>
        public bool EndsOnAttack { get; set; }
        /// <summary>How many allies a "one ally" step affects (steel monsoon's Tactical Presence): 0 or 1 is one.</summary>
        public int Count { get; set; }
        /// <summary>For a healing step with an ability bonus: the user doesn't get it ("Your ally (but not you) gains additional hit points").</summary>
        public bool NoBonusToUser { get; set; }
        /// <summary>Only the recipient's next attack roll (the effect ends once it is used).</summary>
        public bool NextAttackOnly { get; set; }
        /// <summary>For an attack modifier: it applies only against targets of this size or larger (Moradin's Resolve: Large or larger).</summary>
        public Grid.CreatureSize? MinTargetSize { get; set; }
        /// <summary>For <see cref="StepKind.Regeneration"/>: the regeneration ends when the holder is no longer bloodied (Melora's Tide).</summary>
        public bool UntilNotBloodied { get; set; }
        /// <summary>For "you or one ally" steps: only a bloodied creature can be chosen (Melora's Tide).</summary>
        public bool BloodiedOnly { get; set; }
        /// <summary>For ally recipients: within this many squares of the user (0 = any ally the user can see).</summary>
        public int Within { get; set; }
        /// <summary>A teleport that needs no line of sight to its destination (warlock's leap).</summary>
        public bool NoSight { get; set; }
        /// <summary>Temporary hit points: the step's ability modifier counts only if the attack dropped the target (white raven strike).</summary>
        public bool ExtraIfTargetDropped { get; set; }
        /// <summary>For a <see cref="StepKind.Condition"/> step: the condition ends when the recipient takes damage (knockout).</summary>
        public bool EndsOnDamage { get; set; }
        /// <summary>For a <see cref="StepKind.StealthCheck"/> step: the check keeps the hiding of whoever it beats, with or without cover (shadow stride).</summary>
        public bool Stride { get; set; }

        // Saving throws
        /// <summary>Conditions that replace this step's conditions when the target fails its first saving throw (sleep).</summary>
        public List<Condition> OnFirstFailedSave { get; set; } = new List<Condition>();

        // Roll table
        public int Die { get; set; }
        public List<RollTableEntry> Entries { get; set; } = new List<RollTableEntry>();

        // Conditional
        public StepCondition? When { get; set; }
        public List<EffectStep> Steps { get; set; } = new List<EffectStep>();
        public List<EffectStep> Otherwise { get; set; } = new List<EffectStep>();
        /// <summary>
        /// A class-feature line that changes this step ("Infernal Pact: You slide the target a number of squares equal to
        /// 1 + your Intelligence modifier"): used instead of the step's own numbers when the user has the feature.
        /// </summary>
        public FeatureRider Rider { get; set; }

        internal EffectStep Copy() => (EffectStep)MemberwiseClone();
    }

    /// <summary>The avenger's special effects (avenger.md "Avenger Encounter/Daily Powers", PHB2 pp. 33-41).</summary>
    public enum AvengerTrick
    {
        None,
        /// <summary>The target becomes the oath of enmity target.</summary>
        SetOath,
        /// <summary>Enemies that hit or miss the user, or end their turn next to it, take damage (avenging echo).</summary>
        AuraAttackedOrEndsAdjacent,
        /// <summary>Enemies that end their turn next to the user take damage.</summary>
        AuraEndsAdjacent,
        /// <summary>Enemies that start their turn next to the user, or hit or miss it with a melee attack, take damage (aspect of fury).</summary>
        AuraFury,
        /// <summary>Enemies that end their turn next to the target take damage (halo of fire).</summary>
        AuraAroundTarget,
        /// <summary>If the target doesn't end its next turn next to the user, the user shifts closer (bond of pursuit).</summary>
        BondShift,
        /// <summary>The first time another enemy hits or misses the user, the target takes damage (bond of retribution).</summary>
        BondRadiant,
        /// <summary>When the target hits or misses the user, it gains the step's conditions (avenger's shield, aspect of terror).</summary>
        OnAttacksMe,
        /// <summary>For the encounter, after the target's turn in which it moved, the user shifts 3 squares closer (oath of pursuit).</summary>
        Pursue,
        /// <summary>At the start of the user's turn, if the target is more than 3 squares away, it can teleport within 3 of it.</summary>
        FinalDuel,
        /// <summary>The target takes damage at the end of a turn in which it didn't move (oath of divine lightning).</summary>
        MoveOrBurn,
        /// <summary>The target takes damage at the start of its turn while the user is within 5 squares (aspect of death).</summary>
        DeathAura,
        /// <summary>The user's hits on the target deal extra dice (oath of consuming light, temple of light).</summary>
        DivineExtra,
        /// <summary>The user regains the power if the target is alive and not adjacent at the end of its turn (inevitable end).</summary>
        InevitableEnd,
        /// <summary>The target takes damage whenever another enemy hits the user (bond of the sacred duel).</summary>
        SacredDuel,
        /// <summary>The target's attacks against creatures more than 5 squares from it automatically miss (sigil of carceri).</summary>
        Carceri,
        /// <summary>The user's avenger encounter attacks that miss the target deal half damage (sigil of damnation).</summary>
        DamnationHalf,
        /// <summary>A bonus to the user's next damage roll against the target (oath of the inevitable blade).</summary>
        NextDamage,
        /// <summary>If the target moves, the user can slide it 2 squares (avenging winds).</summary>
        WindsSlide,
        /// <summary>The user teleports to a square next to the target.</summary>
        TeleportAdjacent,
        /// <summary>The holder rolls twice with melee attacks against the user's oath target (sworn crusade).</summary>
        Crusade,
        /// <summary>Avalanche action: each hit of the turn pushes (hammer of judgment).</summary>
        Avalanche,
        /// <summary>A second creature the user can see takes the same damage as the target (shared madness).</summary>
        SecondTakesSame,
        /// <summary>The target takes damage equal to that of the critical hit just scored on the user (wrath of the divine).</summary>
        ReturnCrit,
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
        /// <summary>"An enemy within N squares of you hits you" (infernal wrath; N is the power's burst size).</summary>
        EnemyHitsYouWithin,
        /// <summary>"You make an attack roll and dislike the result" (elven accuracy): offered after a miss (Brief 08 G2).</summary>
        OwnAttackRoll,
        /// <summary>"You are hit by an attack" (second chance).</summary>
        HitByAttack,
        /// <summary>"You miss with an attack or fail a saving throw" (heroic effort): offered when the bonus would change it (G2).</summary>
        MissOrFailedSave,
        /// <summary>"An enemy makes a melee attack against you" (fox's cunning).</summary>
        EnemyMeleeAttacksYou,
        /// <summary>"The goblin is missed by a melee attack" (MV goblins' Goblin Tactics).</summary>
        MissedByMeleeAttack,
        /// <summary>"An enemy marked by the town guard makes an attack that doesn't include it as a target" (MV Town Guard's interceding strike).</summary>
        MarkedEnemyAttacksOther,
        /// <summary>"An enemy enters a square adjacent to the hobgoblin" (MV Hobgoblin Spear Soldier's tactical withdrawal).</summary>
        EnemyEntersAdjacent,
        /// <summary>
        /// "An adjacent ally is hit by an attack against AC or Reflex" (MV Hobgoblin Battle Guard's share shield). The power's
        /// first <see cref="StepKind.DefenseModifier"/> step gives the bonus to AC and Reflex against that attack.
        /// </summary>
        AdjacentAllyHitVsAcOrReflex,
        /// <summary>
        /// "The zombie is reduced to 0 hit points, but not by a critical hit" (MV Grasping Zombie's deathless hunger): the
        /// power's <see cref="StepKind.SurviveOnRoll"/> step says what the d20 must roll.
        /// </summary>
        ReducedToZeroNotByCrit,
        /// <summary>"An enemy hits the goblin with a ranged attack" (MV Goblin Hex Hurler's lead from the rear).</summary>
        HitByRangedAttack,
        /// <summary>"An ally damages a creature adjacent to you" (scorpion strike): the creature is the target.</summary>
        AllyDamagesAdjacentEnemy,
        /// <summary>"One creature you can see has just taken damage" (lightning shot).</summary>
        EnemyDamaged,
        /// <summary>"You or an ally in range takes damage" (heroic surge).</summary>
        YouOrAllyDamaged,
        /// <summary>"You are hit by an area attack or a close attack" (hit the dirt).</summary>
        HitByCloseOrArea,
        /// <summary>Interrupts answered with an attack of their own: a melee hit on you; an attack on an ally; an attack on you.</summary>
        CounterMeleeHit,
        CounterAllyAttacked,
        CounterAttacked,
        /// <summary>A skill check by the owner or an ally (crucial advice): skill checks aren't made in fights, so it is never offered.</summary>
        SkillCheck,
        /// <summary>"An enemy damages you with a melee attack" (ranger yield ground).</summary>
        DamagedByMeleeAttack,
        /// <summary>"A creature hits your ally with a melee or a ranged attack" (warlord tactical shift): the subject is the ally.</summary>
        AllyHitByAttack,
        /// <summary>"You or an adjacent ally takes damage" (warlord inspiring reaction): the subject is the creature that took it.</summary>
        YouOrAdjacentAllyTakesDamage,
        /// <summary>"An ally within range scores a critical hit" (warlord crescendo of violence): the subject is the ally.</summary>
        AllyScoresCriticalHit,
        /// <summary>"An enemy attacks you and has combat advantage against you" (fighter no opening).</summary>
        AttackedWithCombatAdvantage,
        /// <summary>"You are hit by an attack against your Will defense" (rogue slippery mind).</summary>
        HitByWillAttack,
        /// <summary>"An adjacent ally is hit by a melee or a ranged attack" (paladin martyr's blessing).</summary>
        AdjacentAllyHitByMeleeOrRanged,
        /// <summary>"An ally in range is hit by an attack" (cleric shielding word).</summary>
        AllyInRangeHit,
        /// <summary>"You are targeted by a close attack or an area attack" (paladin noble shield).</summary>
        TargetedByCloseOrAreaAttack,
        /// <summary>"An enemy targets you with an attack" (leaping dodge).</summary>
        TargetedByAttack,
        /// <summary>"An adjacent enemy moves away from you" (surprise step).</summary>
        AdjacentEnemyLeaves,
        /// <summary>"An ally makes a ranged attack or an area attack".</summary>
        AllyMakesRangedAttack,
        /// <summary>"You become immobilized, restrained, or slowed".</summary>
        BecomesHindered,
        EnemyMissesYou,
        /// <summary>"You are reduced to 0 hit points or fewer".</summary>
        ReducedToZero,
        /// <summary>"If you don't like the damage you have rolled" (pray for more).</summary>
        OwnDamageDisliked,
        /// <summary>"You roll a natural 20 when making a melee attack".</summary>
        NaturalTwentyMelee,
        /// <summary>"You or an ally is attacked by a creature" (ranger disruptive strike).</summary>
        YouOrAllyAttacked,
        /// <summary>"Use this power after rolling your initiative" (fighter battle awareness): offered once initiative is rolled.</summary>
        InitiativeRolled,
        /// <summary>"An ally charges" (warlord guide the charge).</summary>
        AllyCharges,
        /// <summary>"You make a roll you dislike" (warlock dark one's own luck; the deva's Memory of a Thousand Lifetimes).</summary>
        OwnRollDisliked,
        /// <summary>"You take damage" (the gnome's fade away).</summary>
        YouTakeDamage,
        /// <summary>"You hit an enemy with an attack" (the half-orc's furious assault), asked while the damage is rolled.</summary>
        YouHitWithAttack,
        /// <summary>"You are hidden and lose cover or concealment against an opponent" (rogue chameleon): offered where hiding would end.</summary>
        HiddenLosesCover,
        /// <summary>"An enemy adjacent to the guard moves" (MV Duergar Guard's infernal anger): the enemy was next to the owner when it began to move.</summary>
        AdjacentEnemyMoves,
        /// <summary>"An enemy adjacent to the guardian shifts" (MV Skeletal Tomb Guardian's sudden strike, Minotaur Soldier's goring toss): the enemy was next to the owner when it began to shift.</summary>
        AdjacentEnemyShifts,
        /// <summary>"An enemy leaves a square adjacent to the dragonborn" (MV Dragonborn Soldier's impetuous spirit): any move, shifts included.</summary>
        EnemyLeavesAdjacent,
        /// <summary>"The dragonborn misses an enemy with a melee attack" (MV Dragonborn Soldier's martial recovery); the power repeats the attack as a free action.</summary>
        OwnMeleeMiss,
        /// <summary>"An enemy makes an opportunity attack against the pummeler" (MV Orc Pummeler's intercepting swat).</summary>
        OpportunityAttackedBy,
        /// <summary>"An enemy scores a critical hit on you or an ally" (Armor of Bahamut): answered inside the attack, before damage.</summary>
        CriticalHitOnYouOrAlly,
        /// <summary>"Another creature within range spends an action point to take an extra action" (Corellon's Grace).</summary>
        CreatureSpendsActionPoint,
        /// <summary>"You or an ally within range scores a critical hit with a melee attack" (Kord's Favor): the subject is the attacker.</summary>
        YouOrAllyMeleeCriticalHit,
        /// <summary>"Your attack drops an enemy within range to 0 hit points or fewer" (Raven Queen's Blessing): the subject is the enemy.</summary>
        YourAttackDropsEnemy,
        /// <summary>"You roll a natural 20 on a saving throw" (Sehanine's Reversal): offered by the session.</summary>
        NaturalTwentySave,

        /// <summary>The avenger's oath of enmity target drops to 0 hit points (blessing of vengeance).</summary>
        OathTargetDrops,
        /// <summary>An enemy scores a critical hit against you (wrath of the divine).</summary>
        EnemyCritsYou,
        /// <summary>An ally's attack roll against your oath of enmity target (divine guidance).</summary>
        AllyAttacksOathTarget,
        /// <summary>"Your attack reduces an enemy to 0 hit points" (roar of triumph, swift charge).</summary>
        YouDropEnemy,
    }

    public static class TriggerInfo
    {
        /// <summary>Triggers whose power acts on the creature the trigger is about (an ally that was hit, a creature that took damage)
        /// through <see cref="StepTarget.TriggerSubject"/> steps, with no target of its own.</summary>
        public static bool UsesSubject(TriggerKind k) =>
            k == TriggerKind.AllyHitByAttack || k == TriggerKind.YouOrAdjacentAllyTakesDamage || k == TriggerKind.AllyScoresCriticalHit
            || k == TriggerKind.AllyInRangeHit || k == TriggerKind.AdjacentAllyHitByMeleeOrRanged
            || k == TriggerKind.YouOrAllyMeleeCriticalHit || k == TriggerKind.YourAttackDropsEnemy;
    }

    /// <summary>Named requirements a power checks before use.</summary>
    public enum RequirementKind
    {
        None,
        UsingShield,
        /// <summary>"You must be wielding a light blade."</summary>
        LightBlade,
        /// <summary>"You must be wielding a crossbow, a light blade, or a sling."</summary>
        CrossbowLightBladeOrSling,
        /// <summary>"You must be wielding a crossbow, a light thrown weapon, or a sling."</summary>
        CrossbowLightThrownOrSling,
        /// <summary>"You must be wielding two melee weapons."</summary>
        TwoMeleeWeapons,
        /// <summary>"You must be wielding two melee weapons or a ranged weapon."</summary>
        TwoMeleeWeaponsOrRanged,
        /// <summary>"You must be wielding a ranged weapon" (spray of arrows).</summary>
        RangedWeapon,
        /// <summary>"You must be hidden" (rogue shadow stride): hidden from at least one enemy.</summary>
        Hidden,
        /// <summary>"The gnoll must be bloodied" (MV Gnoll Blood Caller's blood frenzy).</summary>
        UserBloodied,
        /// <summary>"An ally within 10 squares of you must be dying, and you must not have spent an action point during this encounter."</summary>
        DyingAllyNoActionPoint,
        /// <summary>"You must be wielding a melee weapon in two hands" (barbarian at-wills).</summary>
        TwoHandedMelee,
        /// <summary>"You must be raging".</summary>
        Raging,
    }

    /// <summary>What kind of power a power is, for choosing powers at creation.</summary>
    public enum PowerKind
    {
        Attack,
        Utility,
        /// <summary>Granted by a class feature (healing word, divine challenge...).</summary>
        Feature,
        /// <summary>Granted by a race.</summary>
        Racial,
        /// <summary>A basic attack every creature has.</summary>
        Basic,
        /// <summary>Granted by a feat (Channel Divinity feats).</summary>
        Feat,
    }

    /// <summary>What happens to a target that was hit at least <see cref="Hits"/> times by one use of a power.</summary>
    /// <summary>What happens when one attack roll also beats a defense (prismatic beams).</summary>
    public sealed class DefenseHitDefinition
    {
        public DefenseKind Defense { get; set; }
        public List<EffectStep> Steps { get; set; } = new List<EffectStep>();
    }

    /// <summary>Which attacks of a watched creature a <see cref="WatchDefinition"/> answers.</summary>
    public enum WatchedAttacks { None, Any, AgainstUser, AgainstUserOrAlly, AgainstAlly }

    /// <summary>An effect that lets its maker answer what a creature does (watchful guard, true nemesis, warlord's gambit).</summary>
    public sealed class WatchDefinition
    {
        public bool Shift { get; set; }
        public WatchedAttacks Attacks { get; set; }
        /// <summary>How near the user the creature must be; 0 for adjacent.</summary>
        public int Within { get; set; }
        /// <summary>The answer comes after the attack (immediate reaction) rather than before it.</summary>
        public bool Reaction { get; set; }
        /// <summary>The answer takes the user's immediate action; false for a free action.</summary>
        public bool Immediate { get; set; }
        /// <summary>The answer is the power's secondary attack rather than a melee basic attack.</summary>
        public bool SecondaryAttack { get; set; }
        /// <summary>Squares the user may move first.</summary>
        public int Move { get; set; }
        /// <summary>One ally within this ability modifier in squares of the user makes the attack instead.</summary>
        public Ability? AllyWithin { get; set; }
        /// <summary>A hit that does damage gives the creature this penalty to its attack roll (break the tempo).</summary>
        public Ability? PenaltyOnDamage { get; set; }
    }

    public sealed class HitCountDefinition
    {
        public int Hits { get; set; }
        public List<EffectStep> Steps { get; set; } = new List<EffectStep>();
    }

    public sealed class PowerDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>The class or race whose power this is (class id or race id); empty for basic attacks and monster powers.</summary>
        public string Owner { get; set; }
        public PowerKind Kind { get; set; }
        /// <summary>The power's level ("Fighter Attack 1").</summary>
        public int Level { get; set; }
        /// <summary>The character picks the attack ability and damage type when created (eldritch blast, dragon breath).</summary>
        public bool ChooseAtCreation { get; set; }
        /// <summary>Damage types the character may pick from at creation.</summary>
        public List<DamageTypes> DamageTypeOptions { get; set; } = new List<DamageTypes>();
        public PowerUsage Usage { get; set; }
        /// <summary>Recharge die results, for <see cref="PowerUsage.RechargeDice"/>.</summary>
        public List<int> RechargeOn { get; set; } = new List<int>();
        /// <summary>"At-Will (3/encounter)": uses per encounter; 0 means no such limit.</summary>
        public int UsesPerEncounter { get; set; }
        /// <summary>"You can use this power twice per day".</summary>
        public int UsesPerDay { get; set; }
        public List<string> Keywords { get; set; } = new List<string>();
        public PowerAction Action { get; set; }
        /// <summary>Melee or ranged basic attack.</summary>
        public bool BasicAttack { get; set; }
        /// <summary>The bull rush default attack: the player may use it; the computer-run creatures never pick it (the AI has no use for pushing).</summary>
        public bool IsBullRush => Id == "bull-rush";
        public RangeDefinition Range { get; set; } = new RangeDefinition();

        /// <summary>The power as a creature of this level uses it: the same object unless its burst has grown.</summary>
        public PowerDefinition ForLevel(int level)
        {
            var grown = Scaling.Where(s => s.RangeSize > 0 && level >= s.Level).OrderBy(s => s.Level).LastOrDefault();
            if (grown == null) return this;
            var copy = (PowerDefinition)MemberwiseClone();
            copy.Range = new RangeDefinition { Kind = Range.Kind, Distance = Range.Distance, Size = grown.RangeSize };
            return copy;
        }
        public TargetDefinition Target { get; set; } = new TargetDefinition();
        public RequirementKind Requirement { get; set; }
        public TriggerKind Trigger { get; set; }
        /// <summary>
        /// The power can be used only while its owner is under an effect of the power with this name ("Until the start of the guard's
        /// next turn ... if an enemy adjacent to the guard moves, the guard can shift 1 square": MV Duergar Guard's infernal anger).
        /// </summary>
        public string WhileEffectOf { get; set; }
        /// <summary>Null for powers without an attack roll.</summary>
        public AttackDefinition Attack { get; set; }
        /// <summary>The power's secondary attack, made by a <see cref="StepKind.SecondaryAttack"/> step.</summary>
        public SecondaryAttackDefinition Secondary { get; set; }
        /// <summary>
        /// "Recharge when the attack misses" (MV Common Bandit's dazing strike): with <see cref="PowerUsage.RechargeCondition"/>,
        /// the power is regained when its attack misses every target.
        /// </summary>
        public bool RechargeOnMiss { get; set; }
        /// <summary>"Only once per round" (healing word, inspiring word).</summary>
        public bool OncePerRound { get; set; }
        /// <summary>"If the tiger is grabbing a creature, it can use this power only against that creature" (MV Sabertooth Tiger's bite).</summary>
        public bool OnlyAgainstGrabbed { get; set; }
        /// <summary>"You can use this power only once per turn" (divine challenge).</summary>
        public bool OncePerTurn { get; set; }
        /// <summary>"A number of times per day equal to your Wisdom modifier (minimum 1)" (lay on hands; per encounter, Brief 08 G9).</summary>
        public Ability? UsesAbility { get; set; }
        /// <summary>A Channel Divinity power: only one per encounter (cleric.md PHB p. 61; paladin.md PHB p. 91).</summary>
        public bool ChannelDivinity { get; set; }
        /// <summary>
        /// "Sustain Standard": the action that keeps the effects this power put on creatures (invisibility) going, in range of its
        /// target. Null: the power isn't sustained. Zones and conjurations have their own sustain (<see cref="ZoneDefinition"/>).
        /// </summary>
        public PowerAction? SustainAction { get; set; }
        /// <summary>Movement the user may make before or after the attack.</summary>
        public ManeuverDefinition Maneuver { get; set; }
        /// <summary>"You cannot use this power if any allies are within 5 squares of you" (one stands alone): the number of squares; 0 for none.</summary>
        public int NoAlliesWithin { get; set; }
        /// <summary>Steps before the attack ("Before you attack, you let one ally ... shift 1 square": wolf pack tactics).</summary>
        public List<EffectStep> BeforeAttack { get; set; } = new List<EffectStep>();
        /// <summary>Steps after each of the power's attacks ("After the first or the second attack, you can shift..."); a step with
        /// <see cref="EffectStep.OnceInPower"/> happens at most once per use.</summary>
        public List<EffectStep> AfterEachAttack { get; set; } = new List<EffectStep>();
        public List<EffectStep> Hit { get; set; } = new List<EffectStep>();
        public List<EffectStep> Miss { get; set; } = new List<EffectStep>();
        public List<EffectStep> Effect { get; set; } = new List<EffectStep>();
        /// <summary>"If one attack hits, ...; if two attacks hit, ...": after all the attacks, each target gets the steps of the
        /// highest entry its number of hits reaches (armor splinter, confounding arrows).</summary>
        public List<HitCountDefinition> ByHits { get; set; } = new List<HitCountDefinition>();
        /// <summary>Steps for each defense the attack roll meets, besides the attack's own.</summary>
        public List<DefenseHitDefinition> ByDefense { get; set; } = new List<DefenseHitDefinition>();
        public List<ScalingDefinition> Scaling { get; set; } = new List<ScalingDefinition>();
        /// <summary>
        /// The Hit, Miss and Effect steps were written by hand rather than by the power importer, which then keeps them
        /// (the importer still refreshes the header fields from the corpus).
        /// </summary>
        public bool HandAuthored { get; set; }
        /// <summary>
        /// Magic missile: an implement's enhancement bonus also adds to the damage. There are no magic implements yet, so the
        /// bonus is 0 until magic items exist.
        /// </summary>
        public bool AddsImplementEnhancement { get; set; }
        /// <summary>The power's lines as printed (for the creation screen and tooltips), without the flavor text.</summary>
        public List<string> Text { get; set; } = new List<string>();
        /// <summary>
        /// What the engine can't do yet for this power (Brief 07 §6.3), or null when the power is fully modeled. Such a
        /// power can be chosen at creation but not used in a fight until the engine supports it.
        /// </summary>
        public string Unsupported { get; set; }
        /// <summary>Skill id the hero must be trained in to take this power ("Prerequisite: You must be trained in Stealth."), or null.</summary>
        public string RequiresTrained { get; set; }
        public SourceRef Source { get; set; }

        public bool HasKeyword(string keyword) =>
            Keywords.Any(k => string.Equals(k, keyword, StringComparison.OrdinalIgnoreCase));

        public bool IsTriggered => Action == PowerAction.ImmediateInterrupt || Action == PowerAction.ImmediateReaction
                                   || Action == PowerAction.Opportunity || Trigger != TriggerKind.None;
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
        /// <summary>"Resist 10 necrotic": damage type name to amount (02 §7 "Damage (RC pp. 222–226)").</summary>
        public Dictionary<string, int> Resist { get; set; } = new Dictionary<string, int>();
        /// <summary>"Vulnerable 5 radiant": damage type name to amount.</summary>
        public Dictionary<string, int> Vulnerable { get; set; } = new Dictionary<string, int>();
        /// <summary>
        /// "Immune disease, poison": damage types (no damage of that type) and the keywords of 02 §7 "Immunity" (charm, disease,
        /// fear, illusion, poison, sleep). Only damage-type immunity changes play so far; see <see cref="MonsterFactory"/>.
        /// </summary>
        public List<string> Immune { get; set; } = new List<string>();
        /// <summary>The stat block's Traits, as printed, with how far the game models each one.</summary>
        public List<MonsterTrait> Traits { get; set; } = new List<MonsterTrait>();
        /// <summary>"MM3/MV" only for now (Brief 05 §4 D5).</summary>
        public string MathEra { get; set; }
        public SourceRef Source { get; set; }
    }

    /// <summary>Traits the game carries out from data; the rest are text only.</summary>
    public enum MonsterTraitKind
    {
        /// <summary>Text only (or written into the monster's powers; see <see cref="MonsterTrait.Note"/>).</summary>
        None,
        /// <summary>
        /// Mob rule (MV Human Goon): while at least <see cref="MonsterTrait.Count"/> other monsters of the same stat block are
        /// within <see cref="MonsterTrait.Within"/> squares, a +<see cref="MonsterTrait.Amount"/> power bonus to all defenses.
        /// </summary>
        MobRule,
        /// <summary>Threatening reach (MV Hobgoblin Spear Soldier): opportunity attacks against enemies within the monster's reach.</summary>
        ThreateningReach,
        /// <summary>Zombie weakness (MV Grasping Zombie): a critical hit reduces it to 0 hit points.</summary>
        CriticalHitKills,
        /// <summary>
        /// Beast master's exhortation (MV Hobgoblin Beast Master): an allied beast or magical beast adjacent to the monster that
        /// hits with an attack gains <see cref="MonsterTrait.Amount"/> temporary hit points.
        /// </summary>
        BeastHitTemporaryHitPoints,
        /// <summary>Sniper (MV Goblin Sniper): a ranged attack that misses doesn't end the monster's hiding.</summary>
        Sniper,
        /// <summary>
        /// Bushwhack (MV Bugbear Thug, Backstabber): a +<see cref="MonsterTrait.Amount"/> bonus to attack rolls against a creature
        /// that has no allies adjacent to it.
        /// </summary>
        Bushwhack,
        /// <summary>Pack harrier (MV Dire Wolf): combat advantage against any enemy adjacent to two or more of the monster's allies.</summary>
        PackHarrier,
        /// <summary>Expert ambusher (MV Bugbear Backstabber): the monster tries to hide when it has nothing better to do, as a sniper does.</summary>
        Ambusher,
        /// <summary>
        /// Bloodied accuracy (MV Dragonborn Soldier): a +<see cref="MonsterTrait.Amount"/> bonus to attack rolls while the monster is bloodied.
        /// </summary>
        BloodiedAccuracy,
        /// <summary>
        /// "Speed 6 (8 when charging)" (MV Battletested Orc): a charge allows <see cref="MonsterTrait.Amount"/> more squares than a
        /// walk. The AI charges a distant enemy it can reach, since the charge attack hits harder (see <see cref="StepCondition.UserCharged"/>).
        /// </summary>
        ChargeSpeed,
        /// <summary>
        /// Devour (MV Bear): any creature grabbed by the monster at the start of the monster's turn takes <see cref="MonsterTrait.Dice"/> damage.
        /// </summary>
        Devour,
        /// <summary>"Recharge when first bloodied" (MV Bear Grab): the power <see cref="MonsterTrait.PowerId"/> recharges the first time the monster is bloodied.</summary>
        RechargeWhenFirstBloodied,
        /// <summary>Hobgoblin resilience (MV Hobgoblin Commander): an encounter immediate reaction, a saving throw against a save-ends effect just applied.</summary>
        ReactiveSave,
        /// <summary>
        /// Weakened paralysis (MV Ghoul): whenever the monster takes radiant damage, one creature immobilized or stunned by it can
        /// make a saving throw against one of those effects.
        /// </summary>
        WeakenedParalysis,
        /// <summary>
        /// Archer's mobility (MV Elf Archer): after a move of at least <see cref="MonsterTrait.Amount"/> squares from where it started,
        /// +2 to ranged attack rolls until the start of its next turn.
        /// </summary>
        ArchersMobility,
        /// <summary>Wild step (MV Elf Archer): difficult terrain costs nothing extra when the monster shifts.</summary>
        WildStep,
        /// <summary>
        /// Savage demise (MV Battletested Orc): once per encounter, when the monster drops to 0 hit points it takes a standard action
        /// as a free action (the computer picks its best single-target attack).
        /// </summary>
        SavageDemise,
        /// <summary>
        /// Regeneration (MV Troll): the monster regains <see cref="MonsterTrait.Amount"/> hit points whenever it starts its turn with at
        /// least 1; damage of one of <see cref="MonsterTrait.Types"/> stops it from working on the monster's next turn.
        /// </summary>
        Regeneration,
        /// <summary>
        /// Troll healing (MV Troll): an attack that reduces the monster to 0 hit points without dealing damage of one of
        /// <see cref="MonsterTrait.Types"/> leaves it unconscious until the start of its next turn, when it returns with
        /// <see cref="MonsterTrait.Amount"/> hit points; damage of those types while it is unconscious means it does not return.
        /// </summary>
        ReviveAfterDeath,
        /// <summary>Aura (MV Troglodyte Stench, aura 1): living enemies within <see cref="MonsterTrait.Within"/> squares take a -<see cref="MonsterTrait.Amount"/> penalty to attack rolls.</summary>
        AttackPenaltyAura,
        /// <summary>Aura (MM3 Gnoll War Fang, War Fang Defense): allies within <see cref="MonsterTrait.Within"/> squares get +<see cref="MonsterTrait.Amount"/> to AC.</summary>
        AllyAcAura,
        /// <summary>Aura (MM3 Ghast, Stench of Death): a living enemy that starts its turn within <see cref="MonsterTrait.Within"/> squares is slowed until the end of the monster's next turn.</summary>
        SlowAura,
        /// <summary>"Recharge when an ally drops to 0 hit points" (MV Gnoll Pack Lord, Demonic Frenzy): the power <see cref="MonsterTrait.PowerId"/> recharges.</summary>
        RechargeWhenAllyDrops,
        /// <summary>"Recharge when the monster uses impetuous spirit" (MV Dragonborn Soldier, Martial Recovery): using <see cref="MonsterTrait.WhenPowerId"/> recharges <see cref="MonsterTrait.PowerId"/>.</summary>
        RechargeWhenPowerUsed,
        /// <summary>Death burst (MM3 Ghast): dropping to 0 hit points sets off the power <see cref="MonsterTrait.PowerId"/> (no action, once).</summary>
        DeathBurst,
        /// <summary>Flammable corpus (MV Shambling Mummy): whenever the monster takes fire damage it also takes ongoing <see cref="MonsterTrait.Amount"/> fire damage (save ends).</summary>
        FlammableCorpus,
        /// <summary>No mercy (MM3 Gnoll War Fang): when an enemy misses it with a melee attack, one ally adjacent to that enemy makes a melee basic attack against it as a free action.</summary>
        NoMercy,
        /// <summary>Berserk flailing (MV Orc Rampager): while bloodied, an enemy that starts its turn adjacent takes <see cref="MonsterTrait.Amount"/> damage.</summary>
        BerserkFlailing,
    }

    /// <summary>A monster trait as printed ("Sniper: If the goblin misses with a ranged attack while hidden, it remains hidden").</summary>
    public sealed class MonsterTrait
    {
        public MonsterTraitKind Kind { get; set; }
        public int Within { get; set; }
        public int Count { get; set; }
        public int Amount { get; set; }
        /// <summary>Dice for the traits that roll ("1d8 + 5").</summary>
        public string Dice { get; set; }
        /// <summary>The power a trait is about (recharge-when-bloodied).</summary>
        public string PowerId { get; set; }
        /// <summary>The power whose use sets a trait off (martial recovery recharges when impetuous spirit is used).</summary>
        public string WhenPowerId { get; set; }
        /// <summary>Damage types a trait is about ("Fire, Acid"): the ones that stop a troll's regeneration and healing.</summary>
        public string Types { get; set; }
        public string Name { get; set; }
        public string Text { get; set; }
        /// <summary>
        /// How the game carries the trait out (for example "as a conditional damage step on each attack"), or why it has no
        /// effect yet (for example "no hiding rules in the game yet"). Null when it needs no note.
        /// </summary>
        public string Note { get; set; }
    }

    /// <summary>What one content file holds. Each list is optional.</summary>
    /// <summary>
    /// A disease. Ref: 01_core_mechanics_and_skills.md §7 "Disease (RC pp. 184–185)": exposure, then a saving throw at the
    /// end of the encounter; infection starts at <see cref="StartStage"/>; an Endurance check at the end of each extended
    /// rest moves it (meet <see cref="ImproveDc"/>: -1 stage; meet <see cref="MaintainDc"/>: no change; else +1). At the
    /// final stage the checks stop. Stage 0 is recovery.
    /// </summary>
    public sealed class DiseaseDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Level { get; set; }
        public int StartStage { get; set; } = 1;
        public int FinalStage { get; set; } = 3;
        public string CheckSkill { get; set; } = "Endurance";
        public int ImproveDc { get; set; }
        public int MaintainDc { get; set; }
        public List<DiseaseStage> Stages { get; set; } = new List<DiseaseStage>();
        public List<string> Text { get; set; } = new List<string>();
        public SourceRef Source { get; set; }

        public DiseaseStage Stage(int stage) => Stages.Find(x => x.Stage == stage);
    }

    /// <summary>What a disease stage does while the creature is at it.</summary>
    public sealed class DiseaseStage
    {
        public int Stage { get; set; }
        public string Text { get; set; }
        /// <summary>Healing surges lost while at this stage; -1: all of them.</summary>
        public int SurgesLost { get; set; }
        public bool CannotRegainHitPoints { get; set; }
        /// <summary>A penalty (a positive number) to the listed defenses.</summary>
        public int DefensePenalty { get; set; }
        public List<DefenseKind> Defenses { get; set; } = new List<DefenseKind>();
    }

    public sealed class ContentFile
    {
        public List<RitualDefinition> Rituals { get; set; }
        public List<MagicItemDefinition> Items { get; set; }
        /// <summary>The levelling tables (Brief 12).</summary>
        public AdvancementDefinition Advancement { get; set; }
        public List<DiseaseDefinition> Diseases { get; set; } = new List<DiseaseDefinition>();
        public List<WeaponDefinition> Weapons { get; set; } = new List<WeaponDefinition>();
        public List<ArmorDefinition> Armor { get; set; } = new List<ArmorDefinition>();
        public List<ShieldDefinition> Shields { get; set; } = new List<ShieldDefinition>();
        public List<ImplementDefinition> Implements { get; set; } = new List<ImplementDefinition>();
        public List<GearDefinition> Gear { get; set; } = new List<GearDefinition>();
        public List<PowerDefinition> Powers { get; set; } = new List<PowerDefinition>();
        public List<MonsterDefinition> Monsters { get; set; } = new List<MonsterDefinition>();
        public List<ClassDefinition> Classes { get; set; } = new List<ClassDefinition>();
        public List<RaceDefinition> Races { get; set; } = new List<RaceDefinition>();
        public List<BackgroundDefinition> Backgrounds { get; set; } = new List<BackgroundDefinition>();
        public List<ParagonPathDefinition> ParagonPaths { get; set; } = new List<ParagonPathDefinition>();
        public List<EpicDestinyDefinition> EpicDestinies { get; set; } = new List<EpicDestinyDefinition>();
        public List<FeatDefinition> Feats { get; set; } = new List<FeatDefinition>();
        public List<SkillDefinition> Skills { get; set; } = new List<SkillDefinition>();
        public List<DeityDefinition> Deities { get; set; } = new List<DeityDefinition>();
        /// <summary>Example heroes (Brief 07 §3.2).</summary>
        public List<CharacterBuild> Heroes { get; set; } = new List<CharacterBuild>();
        public List<MapDefinition> Maps { get; set; } = new List<MapDefinition>();
        public List<EncounterDefinition> Encounters { get; set; } = new List<EncounterDefinition>();
        /// <summary>Levels to explore (Brief 11).</summary>
        public List<Exploration.LevelDefinition> Levels { get; set; } = new List<Exploration.LevelDefinition>();
    }
}
