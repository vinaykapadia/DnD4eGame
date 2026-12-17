using System;
using System.Collections.Generic;
using System.Linq;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Something an effect waits for (Brief 08 step 3): another creature's attack, damage, movement or turn start. The
    /// effect's <see cref="Effect.HookCreatureId"/> is the other creature involved. Ref: the class files' power entries.
    /// </summary>
    public enum EffectHook
    {
        None,
        /// <summary>Riposte strike: if the holder attacks the hook creature, it makes <see cref="Effect.HookPower"/> against the holder first (immediate interrupt).</summary>
        Riposte,
        /// <summary>Hellish rebuke: the first time the holder takes damage, the hook creature takes the hook damage.</summary>
        DamagedRetaliation,
        /// <summary>Dire radiance: the first time the holder moves nearer the hook creature on its turn, it takes the hook damage (Brief 08 G5).</summary>
        MovesCloserDamage,
        /// <summary>On pain of death: at the end of a turn in which the holder attacked, it takes the hook damage (Brief 08 G6).</summary>
        AfterAttackingDamage,
        /// <summary>Armor of agathys: an enemy that starts its turn adjacent to the holder takes the hook damage.</summary>
        StartsTurnAdjacentDamage,
        /// <summary>Viper's strike: if the holder shifts, it provokes an opportunity attack from an ally of the hook creature.</summary>
        ProvokesOnShift,
        /// <summary>Hit and run: the holder's next opportunity attack provoked from the hook creature by leaving a square doesn't happen.</summary>
        NoOpportunityAttackFrom,
        /// <summary>Pin the foe: the holder can't shift while two of the hook creature's side (it included) are adjacent to it.</summary>
        PinnedByTwoEnemies,
        /// <summary>Trick strike: each time the holder hits the hook creature, it slides it <see cref="Effect.HookFlat"/> squares.</summary>
        SlideOnHit,
        /// <summary>
        /// Curse of the dark dream: the hook creature can slide the holder <see cref="Effect.HookFlat"/> squares as a minor
        /// action once per round, from its next turn (warlock.md PHB p. 133). <see cref="Effect.HookCount"/> 1: used this round.
        /// </summary>
        MinorActionSlide,
        /// <summary>
        /// Stinging hex (MV Goblin Hex Hurler): the holder takes the hook's damage the first time it moves during each of its
        /// turns. <see cref="Effect.HookCount"/> 1: already taken this turn.
        /// </summary>
        DamageIfMoves,
        /// <summary>
        /// A warlock's curse with a follow-up (bloody fangs, crown of madness, black frost, summons of khirad): the hook creature
        /// can use <see cref="Effect.HookPower"/> against the holder as a minor action once per round, starting on its next turn
        /// (warlock.md PHB pp. 134-135). <see cref="Effect.HookCount"/> 1: used this round.
        /// </summary>
        MinorActionPower,
        /// <summary>Clever riposte: each time the holder attacks the hook creature, it takes the hook damage and the hook creature can shift 1 square.</summary>
        DamagedWhenAttacksHookCreature,
        /// <summary>Deadly positioning: the holder (the rogue) slides the hook creature 1 square before each melee attack against it while adjacent to it.</summary>
        SlidesTargetBeforeMeleeAttack,
        /// <summary>Warding curse (MV Shambling Mummy): the holder takes the hook damage whenever it attacks.</summary>
        DamagedWhenAttacks,
        /// <summary>Demonic challenge (MM3 Gnoll War Fang): the holder takes the hook damage whenever it makes an attack that doesn't include the hook creature as a target.</summary>
        DamagedWhenAttacksOthers,
        /// <summary>The holder takes damage whenever it makes an opportunity attack (vanguard's lightning).</summary>
        DamagedWhenOpportunity,
    }

    /// <summary>
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §7 "Durations (RC pp. 226–227)".
    /// Turn-based kinds name the creature whose turn ends them, which need not be the target.
    /// "End of encounter" ends when the encounter ends; the 5-minute limits come later (Brief 02 §4 D7).
    /// </summary>
    public enum DurationKind
    {
        /// <summary>Lasts until removed by another rule.</summary>
        UntilRemoved,
        /// <summary>Until the start of the named creature's next turn.</summary>
        StartOfNextTurn,
        /// <summary>Until the end of the named creature's next turn.</summary>
        EndOfNextTurn,
        /// <summary>Until the end of the named creature's current turn.</summary>
        EndOfTurn,
        EndOfEncounter,
        SaveEnds,
        /// <summary>Sustained by the creator: lasts to the end of the creator's next turn, then must be sustained each turn.</summary>
        Sustain,
    }

    /// <summary>Ongoing damage. Taken at the start of the target's turn.</summary>
    public readonly struct OngoingDamage
    {
        public int Amount { get; }
        public DamageTypes Types { get; }

        public OngoingDamage(int amount, DamageTypes types = DamageTypes.None)
        {
            Amount = amount;
            Types = types;
        }
    }

    /// <summary>
    /// A "Failed Saving Throw" line of a save-ends effect (corpus convention R1,
    /// Docs/RulesCorpus/10_runtime/01_gm_procedure.md §9).
    /// </summary>
    public sealed class FailedSaveStage
    {
        /// <summary>Conditions this line names. They replace the effect's conditions unless <see cref="AddsToExisting"/>.</summary>
        public List<Condition> Conditions { get; } = new List<Condition>();
        /// <summary>The line says "also", "and remains" or similar.</summary>
        public bool AddsToExisting { get; set; }
        /// <summary>Ongoing damage this line names; replaces the effect's ongoing damage of the same type.</summary>
        public List<OngoingDamage> Ongoing { get; } = new List<OngoingDamage>();
        /// <summary>Damage the line deals once, at that failed save.</summary>
        public DamageInstance ImmediateDamage { get; set; }
        /// <summary>An "Each Failed Saving Throw" line: applies on every failure and never advances.</summary>
        public bool Repeats { get; set; }
    }

    /// <summary>
    /// An effect on a creature: conditions, ongoing damage and other states, with a duration.
    /// <see cref="Name"/> identifies the effect for the "identical effects" rules.
    /// </summary>
    public sealed class Effect
    {
        private static int _nextId;

        public int Id { get; } = ++_nextId;
        public string Name { get; }
        /// <summary>The creature that created the effect.</summary>
        public string SourceId { get; }
        public DurationKind Duration { get; }
        /// <summary>For turn-based and sustain durations: the creature whose turn ends the effect.</summary>
        public string DurationCreatureId { get; }

        public List<Condition> Conditions { get; } = new List<Condition>();
        public List<OngoingDamage> Ongoing { get; } = new List<OngoingDamage>();
        /// <summary>For a mark: the marking creature.</summary>
        public string MarkerId { get; set; }
        public bool Insubstantial { get; set; }
        public int Regeneration { get; set; }
        /// <summary>The regeneration works only while the holder is bloodied (boundless endurance).</summary>
        public bool RegenerationWhenBloodied { get; set; }
        /// <summary>A bonus or penalty to the holder's speed (quick step, shroud of black steel).</summary>
        public int SpeedModifier { get; set; }
        /// <summary>Untyped bonus (or penalty) to all defenses while the effect lasts, e.g. second wind, total defense.</summary>
        public int DefenseModifier { get; set; }
        /// <summary>When set, <see cref="DefenseModifier"/> applies to this defense only ("a −2 penalty to Will").</summary>
        public Content.DefenseKind? DefenseOnly { get; set; }
        /// <summary>Untyped modifier to the creature's own attack rolls while the effect lasts (e.g. running −5).</summary>
        public int AttackModifier { get; set; }
        /// <summary>The creature grants combat advantage to all attackers while the effect lasts (e.g. running).</summary>
        public bool GrantsCombatAdvantage { get; set; }
        /// <summary>The creature has partial concealment against melee and ranged attacks (Shadow Walk).</summary>
        public bool Concealed { get; set; }
        /// <summary>Bonus to the creature's next attack roll or saving throw; the effect ends when used (divine fortune).</summary>
        public int NextRollBonus { get; set; }
        /// <summary>Extra damage on the creature's next attack; the effect ends when it attacks (divine strength).</summary>
        public int NextAttackDamage { get; set; }
        /// <summary>Divine challenge: radiant damage to the marked creature when it attacks the marker's allies without it.</summary>
        public int ChallengeDamage { get; set; }
        /// <summary>The holder can't regain hit points while the effect lasts (mummy's rotting grasp).</summary>
        public bool NoHealing { get; set; }
        /// <summary>The holder regains half of the normal hit points from healing while the effect lasts (troglodyte mauler's bite).</summary>
        public bool HalfHealing { get; set; }
        /// <summary>The round in which the divine challenge damage last happened (once per round).</summary>
        public int ChallengeRound { get; set; } = -1;
        /// <summary>The creature grants combat advantage to this creature only ("grants combat advantage to you").</summary>
        public string GrantsCombatAdvantageTo { get; set; }
        /// <summary>The creature grants combat advantage to every creature on this side ("to you and your allies").</summary>
        public string GrantsCombatAdvantageToSide { get; set; }
        /// <summary>A bonus to every attack roll against the creature (blazing beacon); <see cref="BonusToAttacksAgainstRangedOnly"/>: ranged ones.</summary>
        public int BonusToAttacksAgainst { get; set; }
        public bool BonusToAttacksAgainstRangedOnly { get; set; }
        /// <summary>Modifier to the creature's damage rolls while the effect lasts (villain's menace).</summary>
        public int DamageModifier { get; set; }
        /// <summary>
        /// The type of <see cref="AttackModifier"/>, <see cref="DefenseModifier"/> and <see cref="DamageModifier"/> when they
        /// are bonuses. Bonuses of the same type don't stack (01 §1 "Bonuses and Penalties (RC pp. 27–28)").
        /// </summary>
        public Rules.BonusType ModifierType { get; set; } = Rules.BonusType.Untyped;
        /// <summary>The attack and damage modifiers apply only against this creature ("against the target").</summary>
        public string AgainstId { get; set; }
        /// <summary>An attack modifier that applies only against targets this size or larger.</summary>
        public Grid.CreatureSize? AgainstMinSize { get; set; }
        /// <summary>A regeneration that ends when the holder is no longer bloodied.</summary>
        public bool RegenerationUntilHealed { get; set; }
        /// <summary>Close quarters: the holder may enter and share the space of this creature (its host).</summary>
        public string ShareSpaceWith { get; set; }
        /// <summary>The attack modifier applies only to melee attack rolls.</summary>
        public bool MeleeOnly { get; set; }
        /// <summary>
        /// With <see cref="DamageModifier"/>: the extra damage is of these types and is dealt as a separate part of the hit, so
        /// resistance and vulnerability apply to it on their own (MV Duergar Guard's infernal anger: 4 extra fire damage).
        /// </summary>
        public Combat.DamageTypes ExtraDamageTypes { get; set; }
        /// <summary>The attack modifier applies only to ranged attack rolls (archer's mobility).</summary>
        public bool RangedOnly { get; set; }
        /// <summary>The effect ends after the creature's next attack roll it applies to ("his or her next attack roll").</summary>
        public bool EndsAfterAttackRoll { get; set; }
        /// <summary>The effect ends once the creature has made an attack it applies to, damage included (furious smash).</summary>
        public bool EndsAfterAttack { get; set; }
        /// <summary>White raven onslaught: after a successful attack, slide an adjacent ally this many squares.</summary>
        public int SlideAllyAfterHit { get; set; }
        /// <summary>With <see cref="SlideAllyAfterHit"/>: allies within this many squares of the creature do the same.</summary>
        public int SlideAllyAura { get; set; }
        /// <summary>What the effect waits for (riposte, hellish rebuke...); see <see cref="EffectHook"/>.</summary>
        /// <summary>What an avenger power's effect waits for.</summary>
        public AvengerHold Avenger { get; set; }
        /// <summary>What a barbarian rage, warden guardian form or stance does while it lasts.</summary>
        public PrimalHold Primal { get; set; }
        public EffectHook Hook { get; set; }
        /// <summary>The other creature a hook involves (the riposting rogue, the rebuked target...).</summary>
        public string HookCreatureId { get; set; }
        /// <summary>A hook's damage: dice, a flat amount (ability modifier included) and types; or a slide distance.</summary>
        public string HookDice { get; set; }
        public int HookFlat { get; set; }
        public DamageTypes HookTypes { get; set; }
        /// <summary>Hellish rebuke: how many times the holder had taken damage when the effect began.</summary>
        public int HookCount { get; set; }
        /// <summary>Riposte strike: the riposte attack. Warlock curses: the minor action follow-up.</summary>
        public Content.PowerDefinition HookPower { get; set; }
        /// <summary>Rain of steel: the hook works only while the holder can make opportunity attacks.</summary>
        public bool HookNeedsOpportunity { get; set; }
        /// <summary>Stalwart guard: allies adjacent to the holder gain this shield bonus to AC (and, with <see cref="AdjacentAllyReflex"/>, to Reflex).</summary>
        public int AdjacentAllyAc { get; set; }
        public int AdjacentAllyReflex { get; set; }
        /// <summary>Divine bodyguard: the holder (the protected ally) passes half of the damage it takes to this creature.</summary>
        public Combatant Bodyguard { get; set; }
        /// <summary>Shadow form: the creature flies this many squares (0: it doesn't).</summary>
        public int FlySpeed { get; set; }
        /// <summary>Shadow form: "can't take standard actions".</summary>
        public bool NoStandardActions { get; set; }
        /// <summary>Villain's nightmare: on this effect's holder, the id of the creature whose walking or running the holder can cancel when adjacent to it.</summary>
        public string CancelMovesOfId { get; set; }
        /// <summary>Iron dragon charge: on the holder, allies within this many squares can charge a target the holder charges (0: none).</summary>
        public int AlliesMayChargeWithin { get; set; }
        /// <summary>Guide the charge: on the charging ally, the target is pushed this far after a hit (0: no).</summary>
        public int ChargePush { get; set; }
        /// <summary>Guide the charge: and the ally can shift this far to stay adjacent to it.</summary>
        public int ChargeShift { get; set; }
        /// <summary>
        /// Curse of the black frost: the damage the holder takes the first time it moves on each of its turns (dice, flat, types);
        /// <see cref="MoveDamageUsed"/> once taken this turn.
        /// </summary>
        public string MoveDamageDice { get; set; }
        public DamageTypes MoveDamageTypes { get; set; }
        public bool MoveDamageUsed { get; set; }
        /// <summary>Sunder armor: attack rolls against the holder score a critical hit on this natural roll or higher (0: no change).</summary>
        /// <summary>The holder's own attacks are critical hits from this natural roll (raise the stakes).</summary>
        public int CritMinOwn { get; set; }
        /// <summary>A bonus to AC against opportunity attacks (battle surge).</summary>
        public int OpportunityAcBonus { get; set; }
        /// <summary>The next hit of the holder dazes (a fey life spark).</summary>
        public bool NextHitDazes { get; set; }
        /// <summary>A mark from Warpriest's Challenge: the warpriest may strike when the creature shifts or attacks another.</summary>
        public string ChallengedBy { get; set; }
        /// <summary>The effect came from a fear power, or a charm power.</summary>
        public bool IsFear { get; set; }
        public bool IsCharm { get; set; }
        /// <summary>Left behind by a power with the Poison keyword (Cast-Iron Stomach).</summary>
        public bool IsPoison { get; set; }
        /// <summary>A second d20 for saving throws against this effect; the lower roll counts (doomsayer's proclamation).</summary>
        public Func<int> SaveSecondDie { get; set; }
        /// <summary>A penalty to saving throws against this effect only (lasting light).</summary>
        /// <summary>Put on a creature by a power with the Illusion keyword (the gnome's Trickster's Cunning).</summary>
        public bool IsIllusion { get; set; }
        public int OwnSavePenalty { get; set; }
        public string ShareDamageWithId { get; set; }
        public string RerollHitsFor { get; set; }
        public string ProphecySide { get; set; }
        public bool NoCriticals { get; set; }
        public bool HealAllyOnHit { get; set; }
        public bool HealedThisTurn { get; set; }
        public string MustIncludeId { get; set; }
        public bool DoubleChallenge { get; set; }
        public bool EndsWhenBloodied { get; set; }
        // ---- Epic tier ----
        public bool OnlyBasicAttacks { get; set; }
        public bool OffHandFollowUp { get; set; }
        public int FollowUpRound { get; set; } = -1;
        public bool FailNextSave { get; set; }
        /// <summary>With <see cref="Untargetable"/>: this creature can still reach the holder.</summary>
        public string UntargetableExceptId { get; set; }
        /// <summary>1: the holder takes all its attacks' damage; 2: half.</summary>
        public int Backlash { get; set; }
        /// <summary>The creature that takes the damage the holder deals.</summary>
        public string MartyrId { get; set; }
        /// <summary>The creature whose turns the holder's melee attacks can be turned away from.</summary>
        public string MisdirectId { get; set; }
        public bool ForestGhost { get; set; }
        public bool AttackersRollTwice { get; set; }
        /// <summary>The holder takes half damage from this creature's attacks.</summary>
        public string HalveFromId { get; set; }
        public int ChargeDamage { get; set; }
        public bool CritsRally { get; set; }
        public bool ExtraWeaponDie { get; set; }
        /// <summary>Removed from play. Turns of the source left before it returns (0: until the holder's own turn or a maze check).</summary>
        public bool Banished { get; set; }
        public int BanishTurns { get; set; }
        public bool ReturnsOnOwnTurn { get; set; }
        /// <summary>The number the holder's Intelligence check must reach (a maze); 0: no check.</summary>
        public int MazeDc { get; set; }
        public int MazeBonus { get; set; }
        public Grid.GridPos BanishOrigin { get; set; }
        public bool ReturnsProneStunned { get; set; }
        public int SustainDamage { get; set; }
        public int HookOngoing { get; set; }
        public string EndsWhenNotMarkedBy { get; set; }
        public bool DamagePerSquare { get; set; }
        public bool DelayedAttack { get; set; }
        /// <summary>The holder's bonus against one creature (or all, when null).</summary>
        public string VersusId { get; set; }
        public int VersusAttack { get; set; }
        public int VersusDamage { get; set; }
        public int WeaponDieSteps { get; set; }
        /// <summary>A penalty to saving throws against this effect while the holder is next to the source.</summary>
        public int AdjacentSavePenalty { get; set; }
        /// <summary>What the source answers, and with what (<see cref="HookPower"/>).</summary>
        public Content.WatchDefinition Watch { get; set; }
        public string CannotApproachId { get; set; }
        public string NoDamageToId { get; set; }
        /// <summary>The source's bonus to opportunity attacks against the holder.</summary>
        public int OpportunityPunish { get; set; }
        public bool AttacksEveryone { get; set; }
        public int EveryoneBonus { get; set; }
        public bool Delusion { get; set; }
        public bool OpportunityBackfire { get; set; }
        public string RemoteEyeId { get; set; }
        /// <summary>Turns the grabber has kept a garrote on; at the third sustain the holder falls unconscious.</summary>
        public int GarroteTurns { get; set; } = -1;
        public string StartAuraDice { get; set; }
        public DamageTypes StartAuraTypes { get; set; }
        public int StartAuraWithin { get; set; }
        public int StartAuraHeals { get; set; }
        /// <summary>Damage rolled at the start of each of the holder's turns (wrath of Acamar).</summary>
        public string StartDamageDice { get; set; }
        public DamageTypes StartDamageTypes { get; set; }
        /// <summary>The holder uses up a minor action at the start of its next turn, then the effect ends.</summary>
        public bool LosesMinorAction { get; set; }
        public bool Untargetable { get; set; }
        /// <summary>A hit on the holder by <see cref="SourceId"/> or its side also deals this much ongoing damage.</summary>
        public int BleedsWhenHit { get; set; }
        /// <summary>A hit on the holder by <see cref="SourceId"/> or its side gives the attacker this many temporary hit points (war song strike).</summary>
        public int RewardTempHp { get; set; }
        /// <summary>A hit on the holder by <see cref="SourceId"/> or its side heals the attacker this many hit points (stirring shout).</summary>
        public int RewardHeal { get; set; }
        /// <summary>After a standard action the holder makes a basic attack as a free action, once.</summary>
        public bool FollowUpBasicAttack { get; set; }
        /// <summary>With <see cref="CannotSeeId"/>: ends when the unseen creature leaves its square.</summary>
        public bool EndsWhenSubjectMoves { get; set; }
        public int CritMinAgainst { get; set; }
        /// <summary>Hold the line: the holder can't be pulled, pushed or slid.</summary>
        public bool CannotBeForceMoved { get; set; }
        /// <summary>Sign of ill omen: the holder rolls twice for its next attack roll and uses the lower; both rolls take the penalty.</summary>
        public bool RollTwiceLower { get; set; }
        public int RollTwicePenalty { get; set; }
        /// <summary>
        /// The curse of five fates: while above 0, counts down each time the holder makes an attack roll or a saving throw or takes
        /// damage, and the effect ends at 0. <see cref="SaveModifier"/> and <see cref="AllDamageVulnerability"/> go with it.
        /// </summary>
        public int InstancesLeft { get; set; }
        /// <summary>Sign of vulnerability: the holder takes this much extra damage of <see cref="TypeVulnerabilityTypes"/>.</summary>
        public int TypeVulnerability { get; set; }
        public DamageTypes TypeVulnerabilityTypes { get; set; }
        public int SaveModifier { get; set; }
        public int AllDamageVulnerability { get; set; }
        /// <summary>Ease suffering: allies of the holder that start their turn adjacent to it ignore ongoing damage and its saving throws.</summary>
        public bool IgnoresOngoingForAdjacentAllies { get; set; }
        /// <summary>Avenging flame: no saving throw against this effect at the end of a turn in which the creature attacked.</summary>
        public bool NoSaveIfAttacked { get; set; }
        /// <summary>The holder can't see this creature: it is invisible to the holder (eyebite, warlock.md PHB p. 132).</summary>
        public string CannotSeeId { get; set; }
        /// <summary>"Vulnerability 5 to all your attacks" (cascade of light, cleric.md PHB p. 64): extra damage from the source's attacks.</summary>
        public int AttackVulnerability { get; set; }
        /// <summary>"Your healing powers restore +5 hit points" (beacon of hope, cleric.md PHB p. 64).</summary>
        public int HealingPowerBonus { get; set; }
        /// <summary>The creature can't shift while the effect lasts.</summary>
        public bool CannotShift { get; set; }
        /// <summary>Rune of peace: the holder "cannot attack" at all (save ends).</summary>
        public bool CannotAttack { get; set; }
        /// <summary>Rune of peace, on a miss: "The target cannot attack you until the end of your next turn" - the creature the holder can't attack.</summary>
        public string CannotAttackId { get; set; }
        /// <summary>
        /// Weapon of the gods: attacks the holder makes with <see cref="BlessedWeapon"/> (in the off hand when <see cref="BlessedOffHand"/>)
        /// deal an extra <see cref="BlessingDice"/> of <see cref="BlessingTypes"/> damage, and an enemy they hit takes a penalty to AC
        /// of <see cref="BlessingAcPenalty"/> until the end of the holder's next turn (cleric.md PHB p. 65).
        /// </summary>
        public Content.WeaponDefinition BlessedWeapon { get; set; }
        public bool BlessedOffHand { get; set; }
        public string BlessingDice { get; set; }
        public DamageTypes BlessingTypes { get; set; }
        public int BlessingAcPenalty { get; set; }
        /// <summary>
        /// Astral refuge: the holder is out of play, in the Astral Sea, for this many more of its own turns (0: not away); it comes back
        /// to <see cref="AstralOrigin"/> or the nearest unoccupied square (cleric.md PHB p. 67).
        /// </summary>
        public int AstralTurnsLeft { get; set; }
        public Grid.GridPos AstralOrigin { get; set; }
        /// <summary>Expeditious stride: "when you shift, you can shift 1 additional square" (ranger.md PHB p. 108).</summary>
        public int ShiftBonus { get; set; }
        /// <summary>Undaunted stride: "Your movement is not hindered by difficult terrain" (ranger.md PHB p. 109).</summary>
        public bool IgnoreDifficultTerrain { get; set; }
        /// <summary>
        /// A monster's grab (the effect holds the grabbed condition; <see cref="SourceId"/> is the grabber): the escape DC
        /// printed with it ("escape DC 12"), or 0 for the default (Acrobatics vs. Reflex, Athletics vs. Fortitude). Ref: 02 §9
        /// "Escape (RC p. 243)"; §8 "Grabbed".
        /// </summary>
        public bool Grab { get; set; }
        /// <summary>A grab made by a conjuration (Bigby's icy grasp): the zone's id. <see cref="SourceId"/> is its owner, whose Reflex or Fortitude the escape uses.</summary>
        public string GrabZoneId { get; set; }
        /// <summary>The zone or conjuration whose power put the effect there; dispel magic ends it with the zone ("all its effects end").</summary>
        public string OriginZoneId { get; set; }
        public int EscapeDc { get; set; }
        /// <summary>
        /// Hiding (01 §3 "Stealth (RC pp. 152–154)"): the holder can't see <see cref="CannotSeeId"/>, who is hidden from it;
        /// this is the hider's Stealth result, which the holder's Perception check opposes.
        /// </summary>
        public int? HiddenStealth { get; set; }
        /// <summary>The hider's attack counts when it hid (<see cref="Combatant.AttackRollCount"/>): attacking since then ends hiding.</summary>
        public int HiddenAttackRolls { get; set; }
        public int HiddenRevealingAttacks { get; set; }
        /// <summary>The effect helps its target (Brief 03 §4 D4). Used when a creature delays.</summary>
        public bool Beneficial { get; set; }
        /// <summary>Knockout: the effect ends when the holder takes damage.</summary>
        public bool EndsOnDamage { get; set; }
        /// <summary>Walking wounded: the holder falls prone at the end of a move of more than half its speed.</summary>
        public bool FallsProneIfMovesFar { get; set; }
        /// <summary>Resistance (wizard): the holder resists damage of these types by <see cref="ResistAmount"/>.</summary>
        public DamageTypes ResistTypes { get; set; }
        public int ResistAmount { get; set; }
        /// <summary>Mirror image: how many duplicate images are left (0: none). The effect's defense bonus drops by 2 with each one lost.</summary>
        public int ImagesLeft { get; set; }
        /// <summary>Blur: enemies at least this many squares away can't see the holder (0: no such effect).</summary>
        public int UnseenBeyond { get; set; }
        /// <summary>
        /// Invisibility (the effect is on the observer, <see cref="CannotSeeId"/> is the invisible creature): it ends when that creature
        /// has made an attack roll since <see cref="HiddenAttackRolls"/>.
        /// </summary>
        public bool EndsWhenSeenAttacking { get; set; }
        /// <summary>
        /// Chameleon (on the hide effect): the hider stays hidden without cover or concealment until the end of its next turn; at the end of
        /// that turn an observer it has no cover from notices it. 0: no chameleon, 1: the turn it was used on (not yet counted), 2: lasts to the next turn's end.
        /// </summary>
        public int ChameleonTurns { get; set; }

        public List<FailedSaveStage> FailedSaveStages { get; } = new List<FailedSaveStage>();
        /// <summary>Starts when the target saves against this effect.</summary>
        public Effect Aftereffect { get; set; }
        /// <summary>Added to the next saving throw against this effect, then reset.</summary>
        public int NextSaveModifier { get; set; }

        internal int StageIndex;
        internal int BoundariesToSkip;
        internal bool CreatedThisTurnOfCreator;
        internal bool SustainedThisTurn;

        public Effect(string name, string sourceId, DurationKind duration, string durationCreatureId = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            SourceId = sourceId;
            Duration = duration;
            DurationCreatureId = durationCreatureId ?? sourceId;
            bool needsCreature = duration == DurationKind.StartOfNextTurn || duration == DurationKind.EndOfNextTurn
                                 || duration == DurationKind.EndOfTurn || duration == DurationKind.Sustain;
            if (needsCreature && DurationCreatureId == null)
                throw new ArgumentException("This duration needs the creature whose turn ends it.", nameof(durationCreatureId));
        }

        public Effect With(params Condition[] conditions)
        {
            Conditions.AddRange(conditions);
            return this;
        }

        /// <summary>Marks the effect as one of a zone's or conjuration's, so dispelling it ends the effect.</summary>
        public Effect FromZone(PowerZone zone)
        {
            OriginZoneId = zone?.Id;
            return this;
        }

        public Effect WithOngoing(int amount, DamageTypes types = DamageTypes.None)
        {
            Ongoing.Add(new OngoingDamage(amount, types));
            return this;
        }
    }
}
