using System.Collections.Generic;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// What a barbarian or warden effect does while it lasts (rages, guardian forms, stances). Ref: Docs/RulesCorpus/
    /// 04_character_creation_and_classes/05_classes_primal_psionic_shadow/barbarian.md "Barbarian (PHB2 pp. 48–65)" and
    /// warden.md "Warden (PHB2 pp. 152–169)"; each power's own text is in Assets/Content/powers.
    /// </summary>
    public enum PrimalTrick
    {
        // Plain numbers on the holder.
        Speed,
        Regeneration,
        /// <summary>Resistance to <see cref="PrimalDefinition.Types"/>, or to all damage when none.</summary>
        Resist,
        /// <summary>A bonus to <see cref="PrimalDefinition.Defense"/>, or to all defenses when null.</summary>
        Defense,
        /// <summary>Critical hits on a natural <see cref="PrimalDefinition.Amount"/> or higher.</summary>
        CriticalRange,
        Fly,
        NoForcedMovement,
        Insubstantial,
        /// <summary>Insubstantial only while bloodied (winter ghost rage).</summary>
        InsubstantialWhileBloodied,

        // Attack and damage bonuses.
        /// <summary>Melee damage bonus while the holder or the target is bloodied (bloodhunt rage).</summary>
        BloodiedBoost,
        /// <summary>A bonus to attack rolls against targets granting the holder combat advantage.</summary>
        AttackWithAdvantage,
        /// <summary>+1 to attack rolls for each bloodied creature within 3 squares (blood hunger rage).</summary>
        AttackPerBloodied,
        /// <summary>+1 to attack rolls for each enemy the holder can see (rage of the primal beast).</summary>
        AttackPerEnemy,
        /// <summary>A bonus to attack rolls against enemies marked by the holder.</summary>
        AttackVsMarked,
        /// <summary>A bonus to attack rolls against enemies that are bloodied or taking ongoing damage.</summary>
        AttackVsWeakened,
        ChargeAttack,
        /// <summary>A bonus to damage rolls (melee ones with <see cref="PrimalDefinition.MeleeOnly"/>), of <see cref="PrimalDefinition.Types"/> as its own part.</summary>
        Damage,
        DamageVsBloodied,
        /// <summary>A bonus to damage against enemies that were next to the holder at the start of its turn (world serpent).</summary>
        DamageVsAdjacentAtStart,
        /// <summary>A bonus to the damage of at-will attack powers (heart strike).</summary>
        AtWillDamage,
        /// <summary>At-will attack powers deal this many extra [W] (crimson phoenix rage).</summary>
        AtWillWeaponDie,

        // After a hit, miss or kill.
        OnHitTemporaryHitPoints,
        /// <summary>A melee hit knocks the target prone; a prone target takes <see cref="PrimalDefinition.Amount"/> extra instead.</summary>
        OnHitProne,
        /// <summary>A melee hit pushes the target 2 squares; blocking terrain next to it costs it <see cref="PrimalDefinition.Amount"/> damage.</summary>
        OnHitPush,
        OnHitSlide,
        /// <summary>An at-will attack's hit pushes the target 1 square (form of the fearsome ram).</summary>
        AtWillPush,
        /// <summary>With combat advantage, a melee hit can knock the target prone (form of the blood wolf).</summary>
        ProneWithAdvantage,
        /// <summary>Once a round, a melee hit also burns each enemy next to the target (blue dragon rage).</summary>
        Splash,
        /// <summary>Once a round, dropping an enemy gives a free melee basic attack (rage drake's frenzy).</summary>
        KillStrike,
        /// <summary>Once a round, a miss gives a free melee basic attack (hydra rage).</summary>
        MissStrike,
        /// <summary>A charge hit can knock the target prone (form of the chimera).</summary>
        ChargeProne,

        // When attacked, dropped or moved against.
        /// <summary>An enemy that hits the holder with a melee attack takes <see cref="PrimalDefinition.Amount"/> damage (and falls prone with <see cref="PrimalDefinition.Prone"/>).</summary>
        Thorns,
        /// <summary>An adjacent enemy that hits or misses the holder draws a melee basic attack (immediate reaction).</summary>
        Counter,
        /// <summary>A d20 of 10+ halves a melee hit's damage (form of the displacer beast).</summary>
        HalveMeleeOnRoll,
        /// <summary>The first time (or every time) the holder drops to 0 hit points, it spends a healing surge.</summary>
        SurgeOnDrop,
        /// <summary>An adjacent enemy that shifts draws a free melee basic attack (world serpent rage).</summary>
        ShiftStrike,

        // At the start of turns.
        /// <summary>Each adjacent enemy takes damage at the start of the holder's turn.</summary>
        StartBurn,
        /// <summary>Each adjacent enemy is blinded until the end of the holder's turn.</summary>
        StartBlind,
        /// <summary>An enemy that starts its turn within <see cref="PrimalDefinition.Within"/> squares gets
        /// <see cref="PrimalDefinition.Conditions"/>, grants combat advantage or is marked.</summary>
        EnemyStarts,
        /// <summary>Allies next to the holder get this bonus to Fortitude (form of the willow sentinel).</summary>
        AllyFortitude,

        /// <summary>On a marked enemy: a penalty to its attack rolls against anyone but the warden (Wildblood after second wind).</summary>
        PenaltyVsOthers,

        // Special steps of single powers.
        /// <summary>Rage strike: expend an unused rage power and deal its level's [W] plus the step's ability modifier.</summary>
        RageStrike,
        /// <summary>"+1 damage for each enemy adjacent to you" (great cleave): Amount per enemy.</summary>
        DamagePerAdjacentEnemy,
    }

    public sealed class PrimalDefinition
    {
        public PrimalTrick Trick { get; set; }
        /// <summary>Part of a rage: ended when another rage starts.</summary>
        public bool Rage { get; set; }
        /// <summary>Part of a guardian form: ended when another form is assumed.</summary>
        public bool Form { get; set; }
        /// <summary>Part of a stance: ended when another stance is assumed.</summary>
        public bool Stance { get; set; }
        public int Amount { get; set; }
        /// <summary>Added to <see cref="Amount"/>.</summary>
        public Ability? Ability { get; set; }
        public bool HalfLevel { get; set; }
        public DamageTypes Types { get; set; }
        public DefenseKind? Defense { get; set; }
        public bool MeleeOnly { get; set; }
        public bool Prone { get; set; }
        public bool Mark { get; set; }
        public bool GrantsCombatAdvantage { get; set; }
        public int Within { get; set; }
        public List<Condition> Conditions { get; set; } = new List<Condition>();
        /// <summary>The <see cref="Amount"/> from this level on, for numbers that grow.</summary>
        public int AmountAt21 { get; set; }
    }
}
