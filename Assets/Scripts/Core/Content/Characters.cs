using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Content
{
    // Content types for character creation (Brief 07). Races, classes, feats, skills and deities are rules content
    // (JSON under Assets/Content, each entry citing the corpus); a CharacterBuild is a player's choices and is either
    // an example hero in content or player save data.

    // ---------------------------------------------------------------- Skills and deities

    /// <summary>Ref: 01_core_mechanics_and_skills.md §3 "Skill Check Modifier (RC pp. 123–125)".</summary>
    public sealed class SkillDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public Ability Ability { get; set; }
        public SourceRef Source { get; set; }

        /// <summary>The armor check penalty applies to Strength, Dexterity and Constitution skills (RC p. 123).</summary>
        public bool ArmorCheckPenalty =>
            Ability == Ability.Strength || Ability == Ability.Dexterity || Ability == Ability.Constitution;
    }

    /// <summary>The PHB alignments (PHB p. 19–20).</summary>
    public enum Alignment
    {
        Good,
        LawfulGood,
        Unaligned,
        Evil,
        ChaoticEvil,
    }

    /// <summary>Ref: 00_creation_powers_hybrid_multiclass.md "Deities (PHB p. 20–22)".</summary>
    public sealed class DeityDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public Alignment Alignment { get; set; }
        public SourceRef Source { get; set; }
    }

    // ---------------------------------------------------------------- Races

    public enum Vision
    {
        Normal,
        LowLight,
        Darkvision,
    }

    /// <summary>Racial traits that rules code implements (Brief 07 §6.2). Numbers such as skill and defense bonuses
    /// are fields of <see cref="RaceDefinition"/> instead.</summary>
    public enum RaceTrait
    {
        /// <summary>Dwarf: +5 racial bonus to saving throws against poison.</summary>
        CastIronStomach,
        /// <summary>Dwarf: speed isn't reduced by armor or a heavy load.</summary>
        EncumberedSpeed,
        /// <summary>Dwarf: forced movement 1 square shorter; a save to avoid being knocked prone.</summary>
        StandYourGround,
        /// <summary>Eladrin: +5 racial bonus to saving throws against charm effects.</summary>
        EladrinWill,
        /// <summary>Eladrin, elf: fey origin.</summary>
        FeyOrigin,
        /// <summary>Elf: non-elf allies within 5 squares get +1 racial bonus to Perception.</summary>
        GroupAwareness,
        /// <summary>Elf: ignore difficult terrain when shifting.</summary>
        WildStep,
        /// <summary>Dragonborn: +1 racial bonus to attack rolls while bloodied.</summary>
        DragonbornFury,
        /// <summary>Dragonborn: healing surge value is one-quarter maximum hit points + Constitution modifier.</summary>
        DraconicHeritage,
        /// <summary>Half-elf: can take elf and human feats.</summary>
        DualHeritage,
        /// <summary>Half-elf: allies within 10 squares get +1 racial bonus to Diplomacy.</summary>
        GroupDiplomacy,
        /// <summary>Halfling: +5 racial bonus to saving throws against fear.</summary>
        Bold,
        /// <summary>Halfling: +2 racial bonus to AC against opportunity attacks.</summary>
        NimbleReaction,
        /// <summary>Halfling: no two-handed weapons unless they have the small property; versatile weapons are used
        /// two-handed without the +1 damage.</summary>
        Small,
        /// <summary>Tiefling: +1 racial bonus to attack rolls against bloodied enemies.</summary>
        Bloodhunt,
        /// <summary>Tiefling: fire resistance 5 + one-half level.</summary>
        FireResistance,
        /// <summary>Deva: +1 to all defenses against attacks by bloodied creatures.</summary>
        AstralMajesty,
        /// <summary>Deva: resist necrotic and radiant 5 + one-half level.</summary>
        AstralResistance,
        /// <summary>Deva: immortal origin.</summary>
        ImmortalOrigin,
        /// <summary>Gnome: ghost sound once per encounter (a trick with no effect on a fight).</summary>
        MasterTrickster,
        /// <summary>Gnome: with cover or concealment at the initiative check, a Stealth check to start hidden.</summary>
        ReactiveStealth,
        /// <summary>Gnome: +5 racial bonus to saving throws against illusions.</summary>
        TrickstersCunning,
        /// <summary>Goliath: +1 racial bonus to Will (in the race's defense bonuses).</summary>
        MountainsTenacity,
        /// <summary>Goliath: jumps and climbs are rolled twice (no jumping or climbing in the game).</summary>
        PowerfulAthlete,
        /// <summary>Half-orc: temporary hit points the first time bloodied in an encounter.</summary>
        HalfOrcResilience,
        /// <summary>Half-orc: +2 speed when charging.</summary>
        SwiftCharge,
    }

    /// <summary>
    /// A PHB2 background element (04_character_creation_and_classes/01c_backgrounds_and_skill_powers.md "4. Backgrounds
    /// (PHB2 pp. 178–183)"). Its one benefit at creation is +2 to an associated skill, or that skill added to the class
    /// list; the language and regional benefits aren't modeled.
    /// </summary>
    public sealed class BackgroundDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>Geography, Society, Birth, Occupation or Racial.</summary>
        public string Category { get; set; }
        /// <summary>For a racial background, the races that can take it.</summary>
        public List<string> Races { get; set; } = new List<string>();
        /// <summary>The associated skills; empty for "a skill the other race gains a bonus to" (Among Another Race).</summary>
        public List<string> Skills { get; set; } = new List<string>();
        public SourceRef Source { get; set; }
    }

    /// <summary>What a racial option grants besides its power.</summary>
    public enum RaceOptionGrant
    {
        None,
        /// <summary>Human (PHB): one extra 1st-level at-will attack power from your class.</summary>
        BonusClassAtWill,
        /// <summary>Half-elf Dilettante (PHB): a 1st-level at-will attack power from another class, used as an encounter power.</summary>
        OtherClassAtWillAsEncounter,
    }

    /// <summary>One of a race's alternative traits (the PHB "classic option kept" choices; Brief 07 D4, G1).</summary>
    public sealed class RaceOption
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>The racial power this option grants, if any.</summary>
        public string Power { get; set; }
        public RaceOptionGrant Grant { get; set; }
    }

    /// <summary>Ref: 04_character_creation_and_classes/01a_races.md (the current printing of each race).</summary>
    public sealed class RaceDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public CreatureSize Size { get; set; } = CreatureSize.Medium;
        public int Speed { get; set; }
        public Vision Vision { get; set; }
        /// <summary>The ability that always gets +2. Null for humans.</summary>
        public Ability? FixedAbility { get; set; }
        /// <summary>The abilities the second +2 can go to (all six for humans, whose only +2 is a free choice).</summary>
        public List<Ability> AbilityOptions { get; set; } = new List<Ability>();
        /// <summary>Racial bonuses to skills, by skill id.</summary>
        public Dictionary<string, int> SkillBonuses { get; set; } = new Dictionary<string, int>();
        /// <summary>Racial bonuses to defenses.</summary>
        public Dictionary<DefenseKind, int> DefenseBonuses { get; set; } = new Dictionary<DefenseKind, int>();
        /// <summary>Weapon ids the race is proficient with.</summary>
        public List<string> WeaponProficiencies { get; set; } = new List<string>();
        /// <summary>Racial powers every member of the race has.</summary>
        public List<string> Powers { get; set; } = new List<string>();
        /// <summary>Choose exactly one, if any are listed.</summary>
        public List<RaceOption> Options { get; set; } = new List<RaceOption>();
        public int BonusFeats { get; set; }
        /// <summary>Extra trained skills from the class skill list (human Bonus Skill).</summary>
        public int BonusClassSkills { get; set; }
        /// <summary>Extra trained skills from any skill (eladrin Eladrin Education).</summary>
        public int BonusAnySkills { get; set; }
        public List<RaceTrait> Traits { get; set; } = new List<RaceTrait>();
        public List<string> Languages { get; set; } = new List<string>();
        public int LanguageChoices { get; set; }
        public SourceRef Source { get; set; }

        public bool Has(RaceTrait t) => Traits.Contains(t);
    }

    // ---------------------------------------------------------------- Classes

    /// <summary>Class features that rules code implements (Brief 06 §4 D5, Brief 07 §6.1).</summary>
    public enum ClassFeature
    {
        // Fighter (fighter.md "Fighter Class Features (PHB p. 76)")
        /// <summary>Mark every enemy you attack; interrupt with a melee basic attack when a marked, adjacent enemy shifts or attacks someone else.</summary>
        CombatChallenge,
        /// <summary>+Wisdom modifier to opportunity attacks; an enemy you hit with one stops moving.</summary>
        CombatSuperiority,
        /// <summary>+1 to weapon attack rolls with a one-handed weapon.</summary>
        FighterWeaponTalentOneHanded,
        /// <summary>+1 to weapon attack rolls with a two-handed weapon.</summary>
        FighterWeaponTalentTwoHanded,

        // Cleric and paladin (cleric.md PHB pp. 61–62; paladin.md PHB p. 91)
        /// <summary>Only one Channel Divinity power per encounter.</summary>
        ChannelDivinity,
        /// <summary>Cleric healing powers that spend a surge add the cleric's Wisdom modifier.</summary>
        HealersLore,
        /// <summary>Cleric and wizard bonus feat; rituals are out of scope (Brief 07 D8).</summary>
        RitualCasting,

        // Ranger (ranger.md PHB p. 104)
        ArcherFightingStyle,
        TwoBladeFightingStyle,
        HuntersQuarry,
        PrimeShot,

        // Rogue (rogue.md PHB p. 117)
        FirstStrike,
        ArtfulDodger,
        BrutalScoundrel,
        RogueWeaponTalent,
        SneakAttack,

        // Warlock (warlock.md PHB pp. 130–131)
        FeyPact,
        InfernalPact,
        StarPact,
        ShadowWalk,
        WarlocksCurse,

        // Warlord (warlord.md PHB p. 144)
        CombatLeader,
        InspiringPresence,
        TacticalPresence,

        // Wizard (wizard_part1of2.md PHB pp. 157–158)
        OrbOfImposition,
        StaffOfDefense,
        WandOfAccuracy,
        Spellbook,

        // Epic destiny features (06_paragon_paths_and_epic_destinies/06_epic_destinies.md, PHB pp. 172-175); the text of
        // each is in Assets/Content/epic.
        SpellRecall,
        ArcaneSpirit,
        Archspell,
        SlyFortunesFavor,
        TrickstersControl,
        TrickstersDisposition,
        DivineSpark,
        DivineRecovery,
        DivineMiracle,
        SeekerOfTheManyPaths,
        EternalAction,
        SeekersLore,
        SeekingDestiny,

        // Paragon path features (06_paragon_paths_and_epic_destinies 01-03); the text of each is in Assets/Content/paragon.
        EnduringWarrior,
        FerociousReaction,
        TrampleTheFallen,
        KenseiControlAction,
        KenseiFocus,
        KenseiMastery,
        ArmorOptimization,
        ExtraDamageAction,
        DirtyFighting,
        SteelDefenseAction,
        SteelGrace,
        SteelBlitz,
        ArchersAction,
        BattlefieldExperience,
        BattleSurge,
        BeastStalkersAction,
        ChosenPrey,
        ActionShift,
        Battlehoned,
        PathfindersAction,
        CruelRecovery,
        BladeStorm,
        StormstepAction,
        TwinBladeStorm,
        BonusMoveAction,
        BodyControl,
        AthleticMaster,
        DaggermastersAction,
        DaggerPrecision,
        DaggerAdvantage,
        SkillfulInfiltrator,
        InvisibleInfiltrator,
        AttackBonusAction,
        ShadowRiposte,
        BloodyEvisceration,
        BattleAction,
        CryHavoc,
        BattleInspiration,
        CombatVeteransAction,
        ToughAsNails,
        BattleHealer,
        HonorAndGlory,
        KnightCommandersAction,
        PressOfArms,
        DisciplinedBlade,
        SwordMarshalsAction,
        SkewerTheWeak,
        DoomsayersAction,
        DoomsayersProclamation,
        DoomsayersOath,
        SlashingWake,
        PatronsFavor,
        InfernalAction,
        CollectLifeSpark,
        SustainLifeSpark,
        ArcaneRiposte,
        BattleEdge,
        BloodAction,
        BolsteringBlood,
        BurningBlood,
        StormSpell,
        StormFury,
        CorellonsImplement,
        SpiralTowerAction,
        RadiantCensure,
        AstralVibrance,
        AngelicWeaponTraining,
        BloodAndRadiance,
        Foresight,
        PropheticAction,
        TerrifyingInsight,
        IlluminatingAttacks,
        RadiantAction,
        LastingLight,
        WarpriestsStrategy,
        WarpriestsTraining,
        WarpriestsChallenge,
        AstralJudgment,
        AstralRejuvenationAction,
        CourageFromOnHigh,
        ChampionsAction,
        InDefenseOfOrder,
        ChampionsHammer,
        HospitalersBlessing,
        HospitalersAction,
        HospitalersCare,
        JustAction,
        JustSpirit,
        JustShelter,
        /// <summary>Sneak of Shadows: Sneak Attack once per encounter.</summary>
        MulticlassSneakAttack,
        /// <summary>Warrior of the Wild: Hunter's Quarry once per encounter, until the end of the next turn.</summary>
        MulticlassQuarry,
        /// <summary>Student of the Sword: +1 to one weapon attack per encounter, marking the target.</summary>
        MulticlassSword,

        // Avenger (avenger.md "Avenger Class Features (PHB2 p. 32)")
        /// <summary>+3 to AC in cloth or no armor without a shield.</summary>
        ArmorOfFaith,
        /// <summary>Damage bonus when the oath target moves away willingly.</summary>
        CensureOfPursuit,
        /// <summary>Damage bonus against the oath target when another enemy hits the avenger.</summary>
        CensureOfRetribution,
        // Avenger paragon paths (PHB2 pp. 44-47) and Revered One (PHB2 p. 175); each feature's text is in the content.
        AvalancheAction,
        BoneCrusher,
        BloodthirstyHammer,
        BloodOath,
        SwornAction,
        EnduringOath,
        UnveiledAction,
        SoaringCharge,
        BloodiedMight,
        DivineShroudAction,
        FinishingTechnique,
        ZealotsVeil,
        ImmortalFoe,
        ManifestTheDivine,
        BestowGrace,
        // Barbarian and warden class features (PHB2 pp. 48-52, 152-155).
        RagebloodVigor,
        ThanebornTriumph,
        Rampage,
        BarbarianAgility,
        FontOfLife,
        Earthstrength,
        Wildblood,
        // Barbarian and warden paragon paths and primal epic destinies (PHB2 pp. 62-65, 166-174).
        BearsToughness,
        BearForm,
        WildPush,
        StaggeringFury,
        InspireFerocity,
        DominatingPresence,
        FrenziedBlood,
        Warpath,
        UnfeelingRage,
        HuntersFury,
        WildrunnersSwiftness,
        WildResilience,
        FuriousAction,
        BloodwrathStride,
        BloodwrathFury,
        ViciousAction,
        FervantPursuit,
        BlessingOfSpring,
        InvigoratingAction,
        CriticalJolt,
        UndyingWind,
        ReachingAction,
        WrithingRoots,
        IronBoughs,
        WorthyFoe,
        SeekerOfFoes,
        BearerOfDoom,
        PrimalTravel,
        SpiritBoon,
        EternalReturn,

        // Invoker (invoker.md "Class Traits (PHB2 p. 100)") and its paragon paths (PHB2 pp. 114-117)
        /// <summary>The Divine Covenant class feature itself: the prerequisite of Resonating Covenant.</summary>
        DivineCovenant,
        /// <summary>Covenant of Preservation: slide an ally 1 square after a divine encounter or daily attack; the preserving riders of invoker powers.</summary>
        CovenantOfPreservation,
        /// <summary>Covenant of Wrath: a damage bonus for each enemy a divine encounter or daily attack targets; the wrathful riders of invoker powers.</summary>
        CovenantOfWrath,
        WingsOfAction,
        AngelicResistance,
        AngelicEmanation,
        BlightingAction,
        DissolutionsCall,
        EchoedMalediction,
        InspiringAttackAction,
        EnduringHope,
        RighteousResurgence,
        LingeringRebuke,
        EnduringCastigation,
        Penance,

        // Bard (bard.md "Class Traits (PHB2 p. 66)") and sorcerer (sorcerer.md "Class Traits (PHB2 p. 136)")
        /// <summary>Song of Rest: allies who hear the bard spend extra surge healing in a short rest (an out-of-combat feature).</summary>
        SongOfRest,
        /// <summary>+1 to untrained skill checks.</summary>
        SkillVersatility,
        /// <summary>Class-specific multiclass feats from more than one class.</summary>
        MulticlassVersatility,
        /// <summary>Virtue of Cunning: slide an ally 1 square when an enemy attack misses an ally near you.</summary>
        VirtueOfCunning,
        /// <summary>Virtue of Valor: temporary hit points for an ally who bloodies or drops an enemy.</summary>
        VirtueOfValor,
        /// <summary>The Spell Source class feature itself (Dragon Magic or Wild Magic): the prerequisite of Arcane Flexibility.</summary>
        SpellSource,
        /// <summary>Dragon Magic: Draconic Power, Draconic Resilience, Dragon Soul and Scales of the Dragon; the draconic riders of sorcerer powers.</summary>
        DragonMagic,
        /// <summary>Wild Magic: Chaos Burst, Chaos Power, Unfettered Power and Wild Soul; the chaotic riders of sorcerer powers.</summary>
        WildMagic,
        // PHB2 bard and sorcerer paragon paths and the Fatesinger epic destiny (text in the content; none has combat effect yet)
        AntagonisticTransposition,
        BoomingWords,
        ChaosAction,
        CompensatoryInsight,
        CriticalSurge,
        DailyMastery,
        DemonFury,
        DestinyFulfilled,
        DoubleResistance,
        DraconicDurability,
        DraconicResilienceAction,
        DragonSoulResistance,
        FatesClarity,
        Feypath,
        GlimpseOfTheAbyss,
        HeroicInspiration,
        InspireByDeed,
        InspireByExample,
        InspireByWord,
        JudgmentOfTheSummerCourt,
        SplitSpellAction,
        TheQueensGrace,
        VariableResistance,
        VersatileAction,
        VoiceOfThunder,
        VoiceToWakeTheDead,
        WildSurge,
    }

    /// <summary>One choice inside a class feature (Fighter Weapon Talent, Rogue Tactics, Eldritch Pact...).</summary>
    public sealed class FeatureOption
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<ClassFeature> Features { get; set; } = new List<ClassFeature>();
        /// <summary>Powers the option grants (a warlock pact's at-will spell).</summary>
        public List<string> Powers { get; set; } = new List<string>();
        /// <summary>Feats the option grants (the ranger fighting styles).</summary>
        public List<string> BonusFeats { get; set; } = new List<string>();
    }

    public sealed class FeatureChoice
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<FeatureOption> Options { get; set; } = new List<FeatureOption>();
    }

    /// <summary>A class's traits table and class features. Ref: each class file's "Class Traits" and "Class Features" sections.</summary>
    public sealed class ClassDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Role { get; set; }
        public string PowerSource { get; set; }
        public List<Ability> KeyAbilities { get; set; } = new List<Ability>();
        public int HitPointsAtFirstLevel { get; set; }
        public int HitPointsPerLevel { get; set; }
        public int HealingSurgesPerDay { get; set; }
        public Dictionary<DefenseKind, int> DefenseBonuses { get; set; } = new Dictionary<DefenseKind, int>();
        /// <summary>Armor kinds: cloth, leather, hide, chain, scale, plate.</summary>
        public List<string> ArmorProficiencies { get; set; } = new List<string>();
        /// <summary>light, heavy.</summary>
        public List<string> ShieldProficiencies { get; set; } = new List<string>();
        /// <summary>simple-melee, military-melee, simple-ranged, military-ranged, or weapon ids.</summary>
        public List<string> WeaponProficiencies { get; set; } = new List<string>();
        /// <summary>Implement ids the class can use.</summary>
        public List<string> Implements { get; set; } = new List<string>();
        /// <summary>Skills every member of the class is trained in.</summary>
        public List<string> FixedSkills { get; set; } = new List<string>();
        /// <summary>Pick one skill from each group (the ranger's Dungeoneering or Nature).</summary>
        public List<List<string>> SkillChoiceGroups { get; set; } = new List<List<string>>();
        /// <summary>How many more skills to choose from <see cref="ClassSkills"/>.</summary>
        public int ExtraSkills { get; set; }
        public List<string> ClassSkills { get; set; } = new List<string>();
        public List<ClassFeature> Features { get; set; } = new List<ClassFeature>();
        public List<FeatureChoice> FeatureChoices { get; set; } = new List<FeatureChoice>();
        /// <summary>Powers every member of the class has (healing word, divine challenge, eldritch blast...).</summary>
        public List<string> FeaturePowers { get; set; } = new List<string>();
        /// <summary>The level at which a feature power is gained, where it is not the first ( "At 5th level you gain the rage strike power").</summary>
        public Dictionary<string, int> FeaturePowerLevels { get; set; } = new Dictionary<string, int>();
        public List<string> BonusFeats { get; set; } = new List<string>();
        /// <summary>1st-level at-will attack powers to choose (the Character Advancement Table's 2; the warlock's are set by its features).</summary>
        public int AtWillPicks { get; set; } = 2;
        public int EncounterPicks { get; set; } = 1;
        /// <summary>Daily attack powers known at 1st level (the wizard's spellbook holds two).</summary>
        public int DailyPicks { get; set; } = 1;
        /// <summary>Deity rule: none, compatible (cleric) or identical alignment (paladin).</summary>
        public DeityRule DeityRule { get; set; }
        public SourceRef Source { get; set; }
    }

    public enum DeityRule
    {
        None,
        /// <summary>Cleric: good serves good, lawful good serves lawful good; unaligned deities and unaligned clerics match anything.</summary>
        Compatible,
        /// <summary>Paladin: must choose a deity with the same alignment; evil and chaotic evil paladins aren't for players.</summary>
        Identical,
    }

    // ---------------------------------------------------------------- Paragon paths

    public sealed class ParagonFeature
    {
        public ClassFeature Feature { get; set; }
        /// <summary>11 or 16 for a path; 21, 24, 26 or 30 for an epic destiny.</summary>
        public int Level { get; set; }
        public string Name { get; set; }
        public string Text { get; set; }
        /// <summary>What of the feature the game does differently or not yet, or null.</summary>
        public string Note { get; set; }
    }

    /// <summary>A choice a path feature asks for (Kensei Focus weapon, Astral Vibrance energy).</summary>
    public sealed class ParagonChoice
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<string> Options { get; set; } = new List<string>();
        /// <summary>The choice is a weapon: "Melee" for any melee weapon, else a weapon group.</summary>
        public string Weapons { get; set; }
        /// <summary>The level at which it is asked; 0 for when the path or destiny is taken.</summary>
        public int Level { get; set; }
        /// <summary>Options that depend on the hero: <see cref="FromAbilities"/>, <see cref="FromDailyAttacks"/> or
        /// <see cref="FromDestinyFeatures"/>. Null for a fixed list or a weapon.</summary>
        public string From { get; set; }
        /// <summary>Choices whose ids share this value must be answered differently (Divine Spark's two abilities).</summary>
        public string Distinct { get; set; }

        public const string FromAbilities = "Abilities";
        public const string FromDailyAttacks = "DailyAttacks";
        public const string FromDestinyFeatures = "DestinyFeatures";
    }

    /// <summary>
    /// A paragon path (PHB p. 26: chosen at 11th level). Its powers are the ones owned by its id, gained at the powers' own
    /// levels (11th encounter attack, 12th utility, 20th daily attack).
    /// </summary>
    public class ParagonPathDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Class { get; set; }
        public List<ClassFeature> RequiredFeatures { get; set; } = new List<ClassFeature>();
        public string RequiredWeapon { get; set; }
        /// <summary>"Prerequisite: ... trained in Stealth" (zealous assassin).</summary>
        public string RequiredTrainedSkill { get; set; }
        /// <summary>"Any divine class" (revered one).</summary>
        public string PowerSource { get; set; }
        public string RequiredWeaponGroup { get; set; }
        public List<string> RequiredArmor { get; set; } = new List<string>();
        public List<ParagonChoice> Choices { get; set; } = new List<ParagonChoice>();
        public List<ParagonFeature> Features { get; set; } = new List<ParagonFeature>();
        public SourceRef Source { get; set; }
    }

    // ---------------------------------------------------------------- Epic destinies

    /// <summary>
    /// An epic destiny (PHB p. 172: chosen at 21st level): features at 21st, 24th, 26th and 30th level and powers owned by
    /// its id. <see cref="ParagonPathDefinition.Class"/> is null when any class can take it.
    /// </summary>
    public sealed class EpicDestinyDefinition : ParagonPathDefinition
    {
        /// <summary>Any one of these minimum ability scores (Deadly Trickster: Dexterity 21 or Charisma 21).</summary>
        public Dictionary<Ability, int> AnyAbility { get; set; } = new Dictionary<Ability, int>();
        /// <summary>Trained in any of these skills.</summary>
        public List<string> AnyTrainedSkill { get; set; } = new List<string>();
    }

    // ---------------------------------------------------------------- Feats

    /// <summary>What a feat needs. All listed requirements must hold; lists marked "any" need one of their entries.</summary>
    public sealed class FeatPrerequisites
    {
        /// <summary>Any of these races (half-elves count as elves and humans: Dual Heritage).</summary>
        public List<string> Races { get; set; } = new List<string>();
        /// <summary>Any of these classes.</summary>
        public List<string> Classes { get; set; } = new List<string>();
        /// <summary>All of these class features.</summary>
        public List<ClassFeature> Features { get; set; } = new List<ClassFeature>();
        /// <summary>All of these minimum ability scores (after racial bonuses).</summary>
        public Dictionary<Ability, int> Abilities { get; set; } = new Dictionary<Ability, int>();
        /// <summary>Any one of these minimum ability scores ("Con 13 or Cha 13").</summary>
        public Dictionary<Ability, int> AnyAbility { get; set; } = new Dictionary<Ability, int>();
        /// <summary>Trained in any of these skills. "chosen" means the skill the feat is taken for.</summary>
        public List<string> TrainedSkills { get; set; } = new List<string>();
        /// <summary>All of these powers.</summary>
        public List<string> Powers { get; set; } = new List<string>();
        /// <summary>All of these feats.</summary>
        public List<string> Feats { get; set; } = new List<string>();
        /// <summary>Proficient with any of these armor kinds.</summary>
        public List<string> ArmorProficiencies { get; set; } = new List<string>();
        /// <summary>Proficient with any of these shield kinds.</summary>
        public List<string> ShieldProficiencies { get; set; } = new List<string>();
        /// <summary>The lowest level that can take it (11 for paragon tier feats).</summary>
        public int MinLevel { get; set; }
        /// <summary>Worships this deity.</summary>
        public string Deity { get; set; }
        /// <summary>Has a class-specific multiclass feat (the power-swap feats).</summary>
        public bool AnyMulticlass { get; set; }
    }

    /// <summary>The kinds of feat benefit the engine implements. A feat is offered only if all of its effects are known.</summary>
    public enum FeatEffectKind
    {
        /// <summary>+<see cref="FeatEffect.Amount"/> hit points (5/10/15 by tier for Toughness).</summary>
        HitPoints,
        HealingSurges,
        /// <summary>Feat bonus to initiative.</summary>
        Initiative,
        /// <summary>Feat bonus to <see cref="FeatEffect.Skills"/>, or to the chosen skill.</summary>
        SkillBonus,
        /// <summary>Training in the chosen skill (any skill).</summary>
        SkillTraining,
        /// <summary>Feat bonus to untrained skill checks.</summary>
        UntrainedSkillBonus,
        /// <summary>Feat bonus to saving throws.</summary>
        SaveBonus,
        ArmorProficiency,
        ShieldProficiency,
        /// <summary>Proficiency with the chosen weapon, or with every weapon in <see cref="FeatEffect.WeaponGroups"/>.</summary>
        WeaponProficiency,
        /// <summary>Feat bonus to damage rolls of weapon attacks with the chosen group, or with listed groups or weapons.</summary>
        WeaponDamage,
        /// <summary>Gain a sense (Dragonborn Senses: low-light vision).</summary>
        LowLightVision,
        /// <summary>
        /// Feat bonus to attack rolls (<see cref="FeatEffect.AttackAmount"/>) and damage rolls (<see cref="FeatEffect.Amount"/>, by tier) of powers
        /// that have one of <see cref="FeatEffect.Keywords"/> (Astral Fire, Hellfire Blood...).
        /// </summary>
        KeywordBonus,
        /// <summary>The feat's rule is carried out by the combat engine itself, looked up by the feat's id (Power Attack, Combat Reflexes...).</summary>
        InCombat,
        /// <summary>The feat changes nothing the game models yet (Linguist): it is listed for completeness.</summary>
        NoCombatEffect,
        /// <summary>Master and perform rituals of your level or lower (Ritual Caster).</summary>
        RitualCaster,
    }

    public sealed class FeatEffect
    {
        public FeatEffectKind Kind { get; set; }
        /// <summary>The amount at heroic tier.</summary>
        public int Amount { get; set; }
        /// <summary>Amounts at paragon and epic tier, when the feat scales ("increases to +2 at 11th level").</summary>
        public int ParagonAmount { get; set; }
        public int EpicAmount { get; set; }
        public List<string> Skills { get; set; } = new List<string>();
        /// <summary>Armor or shield kind for proficiency feats.</summary>
        public string Proficiency { get; set; }
        public List<string> WeaponGroups { get; set; } = new List<string>();
        public List<string> Weapons { get; set; } = new List<string>();
        /// <summary>Power keywords a <see cref="FeatEffectKind.KeywordBonus"/> applies to ("fire", "radiant"...); any one is enough.</summary>
        public List<string> Keywords { get; set; } = new List<string>();
        /// <summary>The bonus to attack rolls of a <see cref="FeatEffectKind.KeywordBonus"/> (Hellfire Blood); <see cref="Amount"/> is the damage bonus.</summary>
        public int AttackAmount { get; set; }
        /// <summary>The benefit applies to the choice the player made for the feat.</summary>
        public bool UsesChoice { get; set; }

        public int AmountAt(int level) =>
            level >= 21 && EpicAmount != 0 ? EpicAmount : level >= 11 && ParagonAmount != 0 ? ParagonAmount : Amount;
    }

    public enum FeatChoiceKind
    {
        None,
        WeaponGroup,
        Weapon,
        /// <summary>Any skill.</summary>
        Skill,
        /// <summary>A skill the character is trained in.</summary>
        TrainedSkill,
        /// <summary>A second Arcane Implement Mastery option (Second Implement).</summary>
        ImplementMastery,
        /// <summary>A class-specific multiclass feat's skill and option (<see cref="MulticlassRules"/>).</summary>
        Multiclass,
        /// <summary>A power-swap feat's trade: "power given up&gt;power gained".</summary>
        PowerSwap,
    }

    /// <summary>Ref: 05_feats_and_rituals/02_feats_heroic_part*.md (the current printing of each feat).</summary>
    public sealed class FeatDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>The bracketed type: a race, a class, "Divinity", or empty for general feats.</summary>
        public string Type { get; set; }
        public FeatPrerequisites Prerequisites { get; set; } = new FeatPrerequisites();
        public FeatChoiceKind Choice { get; set; }
        public bool Repeatable { get; set; }
        public List<FeatEffect> Effects { get; set; } = new List<FeatEffect>();
        /// <summary>The benefit as printed, for the creation screen.</summary>
        public string Benefit { get; set; }
        /// <summary>The id of the feat power the feat grants (the Channel Divinity feats), or null.</summary>
        public string GrantsPower { get; set; }
        /// <summary>For a class-specific multiclass feat, what it gives (PHB p. 208); else null.</summary>
        public MulticlassGrant Multiclass { get; set; }
        /// <summary>For Novice, Acolyte and Adept Power, the power they swap (PHB p. 209); else null.</summary>
        public PowerSwapSlot? Swap { get; set; }
        /// <summary>What the engine can't do yet for this feat, or null. Unsupported feats are listed but can't be chosen (Brief 07 D5).</summary>
        public string Unsupported { get; set; }
        /// <summary>Parts of the benefit that touch things the game doesn't have yet (surprise, jumping, travel, rituals...).</summary>
        public string Note { get; set; }
        public SourceRef Source { get; set; }
    }

    // ---------------------------------------------------------------- A character's choices

    public sealed class FeatPick
    {
        public string Id { get; set; }
        /// <summary>The weapon group, weapon or skill the feat was taken for, if it asks for one.</summary>
        public string Choice { get; set; }
    }

    /// <summary>Choices a power asks for when the character is created ("choose Strength, Constitution, or Dexterity...").</summary>
    public sealed class PowerChoice
    {
        public Ability? Ability { get; set; }
        public DamageTypes? DamageType { get; set; }
    }

    /// <summary>
    /// A player's character: every choice made during creation (Brief 07 §3.1). The numbers are derived from it by
    /// <see cref="CharacterSheet"/>, never stored, so they can't disagree with the rules.
    /// </summary>
    public sealed class CharacterBuild
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Level { get; set; } = 1;
        /// <summary>The choices made on reaching each level after 1st, in order (Brief 12). The fields below hold the
        /// 1st-level choices.</summary>
        public List<LevelChoices> Levels { get; set; } = new List<LevelChoices>();
        /// <summary>Wizard: the daily and utility spells prepared after the last extended rest (PHB p. 158). Empty: the
        /// defaults (<see cref="CharacterSheet.PreparedSpells"/>).</summary>
        public List<string> PreparedSpells { get; set; } = new List<string>();
        public string Race { get; set; }
        public string Class { get; set; }
        /// <summary>Scores bought with point buy, before racial bonuses (Brief 07 D3).</summary>
        public Dictionary<Ability, int> AbilityScores { get; set; } = new Dictionary<Ability, int>();
        /// <summary>Where the race's choosable +2 goes.</summary>
        public Ability? RacialAbility { get; set; }
        /// <summary>The chosen <see cref="RaceOption"/>, for races that have options.</summary>
        public string RaceOption { get; set; }
        /// <summary>PHB2 background id, or null.</summary>
        public string Background { get; set; }
        /// <summary>The associated skill the background's benefit applies to.</summary>
        public string BackgroundSkill { get; set; }
        /// <summary>The benefit is adding the skill to the class list instead of +2 to checks.</summary>
        public bool BackgroundAddsClassSkill { get; set; }
        /// <summary>Feature choice id → option id.</summary>
        public Dictionary<string, string> ClassOptions { get; set; } = new Dictionary<string, string>();
        /// <summary>Chosen trained skills (class choices, racial bonus skills); fixed class skills are added automatically.</summary>
        public List<string> Skills { get; set; } = new List<string>();
        public List<FeatPick> Feats { get; set; } = new List<FeatPick>();
        /// <summary>Chosen attack powers: class at-wills, encounter, dailies, and racial picks (bonus at-will, Dilettante).</summary>
        public List<string> Powers { get; set; } = new List<string>();
        /// <summary>The power a half-elf took with Dilettante (also listed in <see cref="Powers"/>).</summary>
        public string DilettantePower { get; set; }
        /// <summary>Wizard: which known daily is prepared today (Brief 07 G4).</summary>
        public string PreparedDaily { get; set; }
        /// <summary>Power id → creation-time choices (dragon breath's ability and damage type, eldritch blast's ability).</summary>
        public Dictionary<string, PowerChoice> PowerChoices { get; set; } = new Dictionary<string, PowerChoice>();
        public string Armor { get; set; }
        public string Shield { get; set; }
        public string MainWeapon { get; set; }
        /// <summary>A second melee weapon held in the off hand.</summary>
        public string OffHandWeapon { get; set; }
        /// <summary>A ranged weapon carried besides the melee weapon (a ranger's bow, a rogue's sling).</summary>
        public string RangedWeapon { get; set; }
        /// <summary>Start each fight holding the ranged weapon (the melee weapons stowed); otherwise the melee weapons are held
        /// and the ranged weapon is stowed (Brief 08 G11).</summary>
        public bool StartWithRangedWeapon { get; set; }
        public string Implement { get; set; }
        /// <summary>Adventuring gear carried (<see cref="GearDefinition"/> ids), such as thieves' tools.</summary>
        public List<string> Gear { get; set; } = new List<string>();
        /// <summary>Hold a versatile main weapon in both hands.</summary>
        public bool WieldTwoHanded { get; set; }
        public Alignment Alignment { get; set; } = Alignment.Unaligned;
        public string Deity { get; set; }
        /// <summary>Magic items worn and wielded: <see cref="ItemSlots"/> id → item key. They override the mundane gear above,
        /// which comes back when the item is taken off.</summary>
        public Dictionary<string, string> Magic { get; set; } = new Dictionary<string, string>();
        /// <summary>Potions of healing carried.</summary>
        public int Potions { get; set; }
        /// <summary>Rituals bought and copied into the hero's ritual book or spellbook.</summary>
        public List<string> Rituals { get; set; } = new List<string>();
        /// <summary>Rituals taken free with the class feature (the spellbook's or the cleric's choice).</summary>
        public List<string> FreeRituals { get; set; } = new List<string>();
        /// <summary>For example heroes in content: why the hero looks the way it does.</summary>
        public string Design { get; set; }

        public IEnumerable<string> FeatIds => Feats.Select(f => f.Id);

        /// <summary>A copy to change gear on, leaving this one as it was.</summary>
        public CharacterBuild Copy() => Clone();

        /// <summary>This hero as it was at a level it has reached.</summary>
        public CharacterBuild At(int level)
        {
            var b = Clone();
            b.Level = level;
            b.Levels = Levels.Where(l => l.Level <= level).ToList();
            if (level < Level) b.PreparedSpells = new List<string>();
            return b;
        }

        /// <summary>This hero one level up with these choices (not checked).</summary>
        public CharacterBuild With(LevelChoices choices)
        {
            var b = Clone();
            b.Level = choices.Level;
            b.Levels = Levels.Where(l => l.Level < choices.Level).Concat(new[] { choices }).ToList();
            return b;
        }

        private CharacterBuild Clone()
        {
            var b = (CharacterBuild)MemberwiseClone();
            b.PowerChoices = new Dictionary<string, PowerChoice>(PowerChoices);
            b.Gear = new List<string>(Gear ?? new List<string>());
            b.Magic = new Dictionary<string, string>(Magic ?? new Dictionary<string, string>());
            b.Rituals = new List<string>(Rituals ?? new List<string>());
            b.FreeRituals = new List<string>(FreeRituals ?? new List<string>());
            return b;
        }
    }
}
