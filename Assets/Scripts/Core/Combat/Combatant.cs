using System;
using System.Collections.Generic;
using System.Linq;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// A creature in an encounter: hit points, damage traits, effects and conditions.
    /// </summary>
    public sealed class Combatant
    {
        private readonly List<Effect> _effects = new List<Effect>();
        private bool _prone;

        public string Id { get; }
        public HitPoints HitPoints { get; }
        public DamageTraits Traits { get; } = new DamageTraits();
        public bool IsMinion { get; }
        /// <summary>A permanent insubstantial trait (effects can also grant it).</summary>
        public bool InsubstantialTrait { get; set; }
        /// <summary>Heal skill check modifier, for first aid (Brief 09 P6). Null: the creature doesn't give first aid (monsters).</summary>
        public int? HealSkill { get; set; }
        /// <summary>Skill check modifiers by skill name ("Athletics", "Stealth"), for escape, hiding and finding the hidden.</summary>
        public Dictionary<string, int> SkillModifiers { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public int Skill(string name) => (SkillModifiers.TryGetValue(name, out var v) ? v : 0) - DeathPenalty;
        /// <summary>Milestones left before the Raise Dead death penalty fades (PHB p. 311).</summary>
        public int DeathPenaltyMilestones { get; set; }
        /// <summary>-1 to attack rolls, skill checks, saving throws and ability checks while raised from the dead
        /// (05_rituals_and_martial_practices.md "Raise Dead (PHB p. 311)").</summary>
        public int DeathPenalty => DeathPenaltyMilestones > 0 ? 1 : 0;
        /// <summary>Passive Perception: 10 + the Perception modifier (01 §3 "Opposed Checks, Taking 10, Passive Checks").</summary>
        public int PassivePerception => 10 + Skill("Perception");
        /// <summary>The magic items the creature has on (heroes only).</summary>
        public List<Content.MagicItem> MagicItems { get; } = new List<Content.MagicItem>();
        /// <summary>Potions of healing carried.</summary>
        public int Potions { get; set; }

        /// <summary>
        /// The enhancement item a use of <paramref name="power"/> goes through: the weapon for weapon powers, the implement for
        /// implement powers. "Weapon and implement bonuses apply only to powers used through (or from) that item" (02_magic_item_rules.md
        /// "Reading a Magic Item (RC pp. 279–281)").
        /// </summary>
        public Content.MagicItem MagicItemFor(Content.PowerDefinition power, Content.WeaponDefinition weapon)
        {
            if (power.HasKeyword("Weapon")) return weapon?.Magic;
            return power.HasKeyword("Implement") ? MagicItems.FirstOrDefault(i => i.Category == Content.ItemCategory.Implement) : null;
        }

        /// <summary>Defensive weapon: its enhancement bonus as an item bonus to defenses on second wind or total defense.</summary>
        public int DefensiveStanceBonus => new[] { MainWeapon, OffHandWeapon }
            .Where(w => w?.Magic != null && w.Magic.Definition.DefensiveStance).Select(w => w.Magic.Enhancement).DefaultIfEmpty(0).Max();
        /// <summary>Zombie weakness (MV Grasping Zombie): a critical hit reduces the creature to 0 hit points.</summary>
        public bool CriticalHitKills { get; set; }
        /// <summary>Beast master's exhortation (MV p. 156): temporary hit points an adjacent allied beast gains when it hits (0: none).</summary>
        public int ExhortationTemporaryHitPoints { get; set; }
        /// <summary>Sniper (goblin sniper, MV p. 153): a ranged miss while hidden doesn't end hiding.</summary>
        public bool Sniper { get; set; }
        /// <summary>
        /// Deathless hunger (MV Grasping Zombie): when reduced to 0 hit points but not by a critical hit, the power with this
        /// id (if still available) rolls a d20 with <see cref="DeathRandom"/>; on <see cref="SurviveOn"/> or higher the
        /// creature is at 1 hit point instead.
        /// </summary>
        public string SurvivePowerId { get; set; }
        public int SurviveOn { get; set; }
        /// <summary>The dice for <see cref="SurvivePowerId"/>; the combat session sets it.</summary>
        public Rules.IRandomProvider DeathRandom { get; set; }
        /// <summary>Diseases the creature was exposed to this encounter; a saving throw at the end decides (RC p. 184).</summary>
        public HashSet<Content.DiseaseDefinition> DiseaseExposures { get; } = new HashSet<Content.DiseaseDefinition>();
        /// <summary>Diseases the creature has, with their stages (01 §7 "Disease (RC pp. 184–185)"). They outlast encounters and rests.</summary>
        public List<DiseaseState> Diseases { get; } = new List<DiseaseState>();
        /// <summary>Keyword immunities from a stat block's Immune line other than damage types ("disease", "poison").</summary>
        public HashSet<string> ImmuneKeywords { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>What happened to the creature's hit points that a log should mention (zombie weakness, deathless hunger).</summary>
        public List<string> DamageNotes { get; } = new List<string>();
        /// <summary>Bonus to saving throws (racial, feat, item...).</summary>
        public int SaveBonus { get; set; }
        /// <summary>Regeneration from the creature's own traits.</summary>
        public int RegenerationTrait { get; set; }
        /// <summary>Damage of these types stops <see cref="RegenerationTrait"/> from working at the creature's next turn start (MV Troll: fire, acid).</summary>
        public DamageTypes RegenerationStoppedBy { get; set; }
        public bool RegenerationStopped { get; set; }
        /// <summary>
        /// Troll healing (MV Troll): the hit points it returns with after an attack drops it to 0 (0 = none), the damage types that
        /// prevent it, and whether the creature lies unconscious now waiting for its next turn.
        /// </summary>
        public int ReviveHitPoints { get; set; }
        public DamageTypes ReviveBlockedBy { get; set; }
        public bool RevivePending { get; set; }

        public IReadOnlyList<Effect> Effects => _effects;

        /// <summary>Which side the creature fights on; creatures on the same side are allies.</summary>
        public string Side { get; set; } = "";
        /// <summary>Creatures built from the same stat block share this key and one initiative roll (Brief 03 §4 D2).
        /// Null: the creature rolls on its own.</summary>
        public string GroupKey { get; set; }
        public int InitiativeModifier { get; set; }
        /// <summary>Breaks initiative ties (Brief 03 §4 D1).</summary>
        public int DexterityScore { get; set; } = 10;
        public ActionPointPool ActionPoints { get; }
        public PowerUsageTracker Powers { get; } = new PowerUsageTracker();
        /// <summary>Adventurers can use second wind; monsters only if their stat block says so.</summary>
        public bool CanSecondWind { get; set; }
        public bool SecondWindUsed { get; internal set; }

        /// <summary>Immediate action available (once per round, back at the start of this creature's turn).</summary>
        public bool ImmediateActionAvailable { get; internal set; } = true;
        /// <summary>Opportunity action used during the current turn (once per turn).</summary>
        public bool OpportunityActionUsedThisTurn { get; internal set; }
        public bool HasReadiedAction { get; internal set; }

        // Grid traits. Ref: 02 §3 "Size, Space, Reach, Distance", "Speed and Movement Modes", movement traits table.
        public Grid.CreatureSize Size { get; set; } = Grid.CreatureSize.Medium;
        /// <summary>Natural reach in squares (from the stat block; 1 for Small and Medium).</summary>
        public int Reach { get; set; } = 1;
        public int Speed { get; set; } = 6;
        /// <summary>Squeezing: counts as one size smaller (02 §9 Squeeze; Brief 04 §4 D5).</summary>
        public bool Squeezing { get; set; }
        /// <summary>Threatening reach: opportunity attacks against provoking enemies within <see cref="Reach"/>.</summary>
        public bool ThreateningReach { get; set; }
        /// <summary>
        /// Mob rule (MV Human Goon): a power bonus to all defenses while enough creatures of the same stat block are near.
        /// Null for creatures without it. The attack code checks the positions (<see cref="Content.PowerResolver"/>).
        /// </summary>
        public MobRule MobRule { get; set; }
        /// <summary>Bushwhack: a bonus to attack rolls against a creature with no allies adjacent to it (0 = none).</summary>
        public int BushwhackBonus { get; set; }
        /// <summary>Pack harrier: combat advantage against an enemy adjacent to two or more of this creature's allies.</summary>
        public bool PackHarrier { get; set; }
        /// <summary>Ambusher: the AI hides this creature when it has nothing better to do.</summary>
        public bool Ambusher { get; set; }
        /// <summary>A bonus to attack rolls while bloodied (0 = none).</summary>
        public int BloodiedAttackBonus { get; set; }
        /// <summary>"Speed 6 (8 when charging)": extra squares a charge allows (MV Battletested Orc).</summary>
        public int ChargeSpeedBonus { get; set; }
        /// <summary>Devour: damage taken at the start of this creature's turn by each creature it has grabbed (null = none).</summary>
        public Rules.DiceExpression? DevourDamage { get; set; }
        /// <summary>"Recharge when first bloodied": the power that recharges (null = none); <see cref="BloodiedRechargeDone"/> once it has.</summary>
        public string RechargeWhenFirstBloodied { get; set; }
        public bool BloodiedRechargeDone { get; set; }
        /// <summary>Hobgoblin resilience: once per encounter, a saving throw against a save-ends effect as soon as it is applied.</summary>
        public bool ReactiveSave { get; set; }
        /// <summary>Weakened paralysis: radiant damage lets one creature it immobilized or stunned save (MV Ghoul).</summary>
        public bool WeakenedParalysis { get; set; }
        /// <summary>Archer's mobility: squares of straight-line movement that earn +2 to ranged attacks until the next turn (0 = none).</summary>
        public int ArchersMobility { get; set; }
        /// <summary>Wild step: difficult terrain costs nothing extra when this creature shifts.</summary>
        public bool WildStep { get; set; }
        /// <summary>Normal, low-light or darkvision; matters where the light is poor.</summary>
        public Content.Vision Vision { get; set; }
        /// <summary>The radius of bright light the creature carries (a torch or sunrod), or 0.</summary>
        public int LightRadius { get; set; }
        /// <summary>Savage demise: a free standard action on dropping to 0 hit points, once per encounter (MV Battletested Orc).</summary>
        public bool SavageDemise { get; set; }
        public bool SavageDemiseUsed { get; set; }
        public bool ReactiveSaveUsed { get; set; }
        public HashSet<int> ReactiveSaveSeen { get; } = new HashSet<int>();
        /// <summary>Auras (monster traits): radius and amount of the attack penalty living enemies take, and of the AC bonus allies get (0 = none).</summary>
        public int AttackPenaltyAuraRadius { get; set; }
        public int AttackPenaltyAura { get; set; }
        public int AllyAcAuraRadius { get; set; }
        public int AllyAcAura { get; set; }
        /// <summary>Radius of an aura that slows living enemies starting their turn in it (0 = none).</summary>
        public int SlowAuraRadius { get; set; }
        /// <summary>The power that recharges whenever an ally drops to 0 hit points (null = none), and the allies already counted.</summary>
        public string RechargeWhenAllyDrops { get; set; }
        public HashSet<string> AlliesCountedDown { get; } = new HashSet<string>();
        /// <summary>Powers that recharge when another of the creature's powers is used: (used power, power that recharges).</summary>
        public List<(string Used, string Recharges)> RechargeWhenPowerUsed { get; } = new List<(string, string)>();
        /// <summary>Death burst: the power set off on dropping to 0 hit points (null = none), once.</summary>
        public string DeathBurstPowerId { get; set; }
        public bool DeathBurstDone { get; set; }
        /// <summary>Flammable corpus: the ongoing fire damage the creature takes whenever fire hurts it (0 = none).</summary>
        public int FlammableCorpus { get; set; }
        /// <summary>No mercy: an ally attacks an enemy that misses this creature in melee.</summary>
        public bool NoMercy { get; set; }
        /// <summary>Berserk flailing: damage to an enemy that starts its turn next to the bloodied creature (0 = none).</summary>
        public int BerserkFlailing { get; set; }
        /// <summary>Phasing: ignore difficult terrain; can enter blocking terrain and enemy spaces.</summary>
        public bool Phasing { get; set; }

        // Statistics from content (Brief 05).
        /// <summary>The content entry this creature was built from, if any.</summary>
        public string DefinitionId { get; set; }
        public int Level { get; set; } = 1;
        /// <summary>The monster role from its stat block ("Skirmisher", "Minion Skirmisher"...), or the class role.</summary>
        public string Role { get; set; } = "";
        public Dictionary<Content.Ability, int> AbilityScores { get; } = new Dictionary<Content.Ability, int>();
        /// <summary>Defenses before conditions and effects (a monster's printed defenses, or an adventurer's computed ones).</summary>
        public Content.DefenseValues BaseDefenses { get; set; } = new Content.DefenseValues { AC = 10, Fortitude = 10, Reflex = 10, Will = 10 };
        public Content.WeaponDefinition MainWeapon { get; set; }
        /// <summary>A weapon held in the off hand (two-weapon fighting, or a one-handed ranged weapon). The main hand's weapon
        /// is <see cref="MainWeapon"/>; see <see cref="Hands"/> for drawing, sheathing and dropping.</summary>
        public Content.WeaponDefinition OffHandWeapon { get; set; }
        /// <summary>Weapons carried sheathed or slung, ready to draw (a hero's bow while it holds its sword).</summary>
        public List<Content.WeaponDefinition> Stowed { get; } = new List<Content.WeaponDefinition>();
        /// <summary>A held crossbow (a "load minor" weapon) that is loaded.</summary>
        public Content.WeaponDefinition LoadedWeapon { get; set; }
        /// <summary>Wielding the main weapon two-handed (two-handed weapons, or a versatile one held in both hands).</summary>
        public bool WieldingTwoHanded { get; set; }
        /// <summary>Holds a versatile weapon in both hands whenever the other hand is empty (the hero's gear choice).</summary>
        public bool PrefersTwoHanded { get; set; }
        /// <summary>The improvised and unarmed weapons a hero falls back on in melee (null for monsters, whose powers say
        /// what they attack with).</summary>
        public Content.ImprovisedWeapons Improvised { get; set; }
        public Content.ShieldDefinition Shield { get; set; }
        /// <summary>The creature's powers as data (monster powers, or an adventurer's chosen powers).</summary>
        public List<Content.PowerDefinition> PowerDefinitions { get; } = new List<Content.PowerDefinition>();
        /// <summary>Squares shifted since the start of this creature's current turn.</summary>
        public int SquaresShiftedThisTurn { get; internal set; }
        /// <summary>Class features the rules code implements (Brief 06).</summary>
        public HashSet<Content.ClassFeature> Features { get; } = new HashSet<Content.ClassFeature>();
        /// <summary>The paragon path's choices (Kensei Focus weapon, Astral Vibrance energy).</summary>
        public Dictionary<string, string> PathChoices { get; } = new Dictionary<string, string>();
        /// <summary>Choices made at character creation for powers (ability, damage type), by power id (Brief 07).</summary>
        public Dictionary<string, Content.PowerChoice> PowerChoices { get; } = new Dictionary<string, Content.PowerChoice>();
        public bool Has(Content.ClassFeature f) => Features.Contains(f);

        /// <summary>The feats a hero has taken, with what each was taken for (a weapon group, a skill); empty for monsters.</summary>
        public List<Content.FeatPick> Feats { get; } = new List<Content.FeatPick>();
        /// <summary>The definition of each entry of <see cref="Feats"/> (same order), for the numbers the content file holds.</summary>
        public List<Content.FeatDefinition> FeatDefinitions { get; } = new List<Content.FeatDefinition>();
        /// <summary>Whether the creature has the feat (<see cref="FeatsInCombat"/> applies what each one does in combat).</summary>
        /// <summary>Power Attack is switched on: the hero's melee attacks take -2 for extra damage on a hit (the player's choice, shown on the action bar).</summary>
        public bool PowerAttackOn { get; set; }
        /// <summary>Radiant Power (deva feat) is switched on for implement attacks.</summary>
        public bool RadiantPowerOn { get; set; }
        /// <summary>The hero's racial traits (<see cref="RacesInCombat"/>).</summary>
        public HashSet<Content.RaceTrait> RaceTraits { get; } = new HashSet<Content.RaceTrait>();
        /// <summary>The race gives a bonus to Stealth, which another racial bonus (Group Stealth) doesn't add to.</summary>
        public bool HasRacialStealthBonus { get; set; }
        /// <summary>Whose turn it is in the fight, to time effects a creature gives itself when it takes damage.</summary>
        public string CurrentTurnId { get; set; }
        /// <summary>Effects this hero saved against with a natural 20 and hasn't yet answered with Sehanine's Reversal.</summary>
        public List<Effect> ReversalPending { get; } = new List<Effect>();
        /// <summary>Enlarged Dragon Breath is switched on: the next dragon breath is a blast 5.</summary>
        public bool EnlargedBreathOn { get; set; }
        public bool HasFeat(string id) => Feats.Count > 0 && Feats.Any(f => f.Id == id);
        /// <summary>What the class features remember during a fight (quarry, curses, once-per-turn extras).</summary>
        public FeatureState Feature { get; } = new FeatureState();
        /// <summary>The warlock whose Warlock's Curse is on this creature, or null.</summary>
        public string CursedBy { get; set; }
        /// <summary>The creature has taken a turn or an action this encounter (rogue First Strike).</summary>
        public bool HasActed { get; set; }
        /// <summary>A monster's origin, type and keywords ("Undead"), for powers that target them.</summary>
        public HashSet<string> Keywords { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>The hero's implement (id), for Arcane Implement Mastery ("you must wield the matching implement").</summary>
        public string Implement { get; set; }

        /// <summary>The melee basic attack (also used for opportunity attacks and charges; 02 "Basic Attacks (RC pp. 238–239)").</summary>
        public Content.PowerDefinition MeleeBasicAttack =>
            PowerDefinitions.FirstOrDefault(p => p.BasicAttack && p.Range != null && p.Range.AttackKind == Grid.AttackKind.Melee);

        /// <summary>Ability modifier for the given ability (score 10 if unknown). Ref: 01 §2 Ability Scores.</summary>
        public int AbilityModifier(Content.Ability ability) =>
            Rules.RulesMath.AbilityModifier(AbilityScores.TryGetValue(ability, out var v) ? v : 10);

        /// <summary>A defense after conditions and effects.</summary>
        public int Defense(Content.DefenseKind kind, bool rangedFromNonadjacent = false) =>
            BaseDefenses.Get(kind) + DefenseModifier(rangedFromNonadjacent, kind);

        public Content.PowerDefinition PowerDefinition(string id) =>
            PowerDefinitions.FirstOrDefault(p => p.Id == id)
            ?? throw new KeyNotFoundException($"{Id} has no power '{id}'.");

        public Combatant(string id, HitPoints hitPoints, bool isMinion = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            HitPoints = hitPoints ?? throw new ArgumentNullException(nameof(hitPoints));
            IsMinion = isMinion;
            CanSecondWind = hitPoints.IsAdventurer;
            ActionPoints = new ActionPointPool(hitPoints.IsAdventurer, hitPoints.IsAdventurer ? 1 : 0);
            // "Can't regain hit points", "regains half the normal hit points" (mummy's rotting grasp, troglodyte mauler's bite).
            hitPoints.HealingFilter = amount => _effects.Any(e => e.NoHealing) ? 0 : _effects.Any(e => e.HalfHealing) ? amount / 2 : amount;
        }

        public bool IsAllyOf(Combatant other) => other != null && other.Side == Side;

        /// <summary>
        /// Modifier to all defenses from conditions (unconscious, prone vs ranged) and effects
        /// (untyped; two effects of the same name don't stack, Brief 01 §2.4).
        /// </summary>
        public int DefenseModifier(bool rangedFromNonadjacent = false, Content.DefenseKind? kind = null)
        {
            var set = new DnD4e.Core.Rules.ModifierSet();
            foreach (var e in _effects)
                if (e.DefenseModifier != 0 && e.AgainstId == null && (e.DefenseOnly == null || e.DefenseOnly == kind))
                    set.Add(e.DefenseModifier, e.ModifierType, e.Name);
            if (kind != null)
                foreach (var d in Diseases)
                {
                    var stage = d.Current;
                    if (stage != null && stage.DefensePenalty != 0 && stage.Defenses.Contains(kind.Value))
                        set.Add(-stage.DefensePenalty, Rules.BonusType.Untyped, d.Definition.Name);
                }
            return Conditions.DefenseModifier(rangedFromNonadjacent) + set.Total;
        }

        /// <summary>
        /// Defense bonuses that apply only against one attacker ("+2 power bonus to AC against the target's attacks":
        /// guarding attack), on top of <see cref="Defense"/>. Same-type bonuses don't stack with the general ones.
        /// </summary>
        public int DefenseModifierAgainst(Combatant attacker, Content.DefenseKind kind)
        {
            if (attacker == null) return 0;
            var all = new DnD4e.Core.Rules.ModifierSet();
            var general = new DnD4e.Core.Rules.ModifierSet();
            foreach (var e in _effects)
            {
                if (e.DefenseModifier == 0 || (e.DefenseOnly != null && e.DefenseOnly != kind)) continue;
                if (e.AgainstId == null) general.Add(e.DefenseModifier, e.ModifierType, e.Name);
                if (e.AgainstId == null || e.AgainstId == attacker.Id) all.Add(e.DefenseModifier, e.ModifierType, e.Name);
            }
            return all.Total - general.Total;
        }

        /// <summary>
        /// How much a further defense bonus adds once stacking is applied (bonuses of the same type don't add; 01 §2.4):
        /// for bonuses that depend on positions, such as mob rule.
        /// </summary>
        public int ExtraDefenseModifier(int amount, Rules.BonusType type, string source, Content.DefenseKind kind)
        {
            var set = new DnD4e.Core.Rules.ModifierSet();
            foreach (var e in _effects)
                if (e.DefenseModifier != 0 && e.AgainstId == null && (e.DefenseOnly == null || e.DefenseOnly == kind))
                    set.Add(e.DefenseModifier, e.ModifierType, e.Name);
            int before = set.Total;
            set.Add(amount, type, source);
            return set.Total - before;
        }

        /// <summary>How many times the creature has taken damage (hellish rebuke: "the first time you take damage").</summary>
        public int TimesDamaged { get; private set; }
        /// <summary>Ease suffering: this creature started its turn next to an ally that ignores ongoing damage for its allies.</summary>
        public bool IgnoredOngoingThisTurn { get; set; }

        /// <summary>The creature made an attack roll on its own turn (on pain of death, avenging flame).</summary>
        public bool AttackedThisTurn { get; set; }
        /// <summary>Attack rolls made this encounter, and those that weren't ranged misses (hiding: 01 §3 Stealth; goblin sniper MV p. 153).</summary>
        public int AttackRollCount { get; set; }
        public int RevealingAttackCount { get; set; }

        /// <summary>Ends effects that last until the creature's next attack against <paramref name="target"/> (furious smash).</summary>
        public void AttackMade(Combatant target)
        {
            _effects.RemoveAll(e => e.EndsAfterAttack && (e.AgainstId == null || e.AgainstId == target?.Id));
        }

        /// <summary>
        /// Whether attackers have combat advantage against this creature from its conditions, effects (running) or
        /// squeezing. Ref: 02 §8; 02 §9 Run, Squeeze.
        /// </summary>
        public bool GrantsCombatAdvantage(bool meleeAttack, Combatant attacker = null) =>
            Conditions.GrantsCombatAdvantage(meleeAttack) || Squeezing
            || _effects.Any(e => e.GrantsCombatAdvantage || (attacker != null && (e.GrantsCombatAdvantageTo == attacker.Id
                                 || (e.GrantsCombatAdvantageToSide != null && e.GrantsCombatAdvantageToSide == attacker.Side))));

        /// <summary>The bonus every attacker gets to its attack roll against this creature from its effects (blazing beacon).</summary>
        public int AttackBonusAgainstMe(bool ranged) =>
            _effects.Where(e => e.BonusToAttacksAgainst != 0 && (!e.BonusToAttacksAgainstRangedOnly || ranged)).Sum(e => e.BonusToAttacksAgainst);

        /// <summary>
        /// Modifier to this creature's own attack rolls from conditions, effects (running −5, power bonuses) and squeezing
        /// (−5). Effects limited to one target or to melee attacks count only when <paramref name="target"/> and
        /// <paramref name="melee"/> match.
        /// </summary>
        public int AttackRollModifier(bool attackIncludesMarker = false, Combatant target = null, bool melee = false)
        {
            var set = new DnD4e.Core.Rules.ModifierSet();
            foreach (var e in AttackEffects(target, melee))
                set.Add(e.AttackModifier, e.ModifierType, e.Name);
            if (Squeezing) set.Add(-5, DnD4e.Core.Rules.BonusType.Untyped, "squeezing");
            return Conditions.AttackRollModifier(attackIncludesMarker) + set.Total;
        }

        private IEnumerable<Effect> AttackEffects(Combatant target, bool melee) =>
            _effects.Where(e => e.AttackModifier != 0 && (e.AgainstId == null || e.AgainstId == target?.Id) && (e.AgainstMinSize == null || (target != null && target.Size >= e.AgainstMinSize)) && (!e.MeleeOnly || melee) && (!e.RangedOnly || !melee));

        /// <summary>Ends "next attack roll" effects that applied to an attack roll just made.</summary>
        public void AttackRollMade(Combatant target, bool melee)
        {
            foreach (var e in AttackEffects(target, melee).Where(e => e.EndsAfterAttackRoll).ToList()) _effects.Remove(e);
        }

        /// <summary>Bonus to this creature's damage rolls against <paramref name="target"/> from effects (villain's menace).</summary>
        public int DamageRollModifier(Combatant target)
        {
            var set = new DnD4e.Core.Rules.ModifierSet();
            foreach (var e in _effects)
                if (e.DamageModifier != 0 && e.ExtraDamageTypes == DamageTypes.None && (e.AgainstId == null || e.AgainstId == target?.Id))
                    set.Add(e.DamageModifier, e.ModifierType, e.Name);
            return set.Total;
        }

        /// <summary>Extra damage of its own type on this creature's attack damage against <paramref name="target"/>, one part per type.</summary>
        public IEnumerable<(int Amount, DamageTypes Types)> TypedExtraDamage(Combatant target) =>
            _effects.Where(e => e.DamageModifier > 0 && e.ExtraDamageTypes != DamageTypes.None && (e.AgainstId == null || e.AgainstId == target?.Id))
                .Select(e => (e.DamageModifier, e.ExtraDamageTypes)).ToList();

        /// <summary>False while an effect says the creature "cannot shift".</summary>
        public bool CanShift => !_effects.Any(e => e.CannotShift);

        /// <summary>An effect says the creature cannot attack at all (rune of peace).</summary>
        /// <summary>Close quarters: this creature is allowed to share <paramref name="other"/>'s space.</summary>
        public bool SharesSpaceWith(Combatant other) => other != null && _effects.Any(e => e.ShareSpaceWith == other.Id);

        public bool CannotAttackAnyone => _effects.Any(e => e.CannotAttack);

        /// <summary>An effect says the creature cannot attack this creature (rune of peace's miss).</summary>
        public bool CannotAttack(Combatant other) => other != null && _effects.Any(e => e.CannotAttackId != null && e.CannotAttackId == other.Id);

        /// <summary>The creature is in the Astral Sea (astral refuge): out of play, with no actions.</summary>
        public bool IsInAstralRefuge => _effects.Any(e => e.AstralTurnsLeft > 0);

        /// <summary>Extra squares a shift allows (expeditious stride).</summary>
        public int ShiftBonus => _effects.Sum(e => e.ShiftBonus);

        /// <summary>An effect says difficult terrain doesn't hinder the creature's movement (undaunted stride).</summary>
        public bool IgnoresDifficultTerrain => HasFeat("unfettered-stride") || _effects.Any(e => e.IgnoreDifficultTerrain);

        /// <summary>Short rest: encounter and recharge powers return, second wind returns, temporary hit points end,
        /// death save failures reset. Ref: 02 §5 Usage Types; §9 Second Wind; §11.</summary>
        public void ShortRest()
        {
            Powers.ShortRest();
            SecondWindUsed = false;
            HitPoints.ClearTemporary();
            HitPoints.ResetDeathSaves();
        }

        /// <summary>Fly speed from an effect (shadow form), or 0.</summary>
        public int FlySpeed => _effects.Select(e => e.FlySpeed).DefaultIfEmpty(0).Max();
        /// <summary>An effect says the creature can't take standard actions (shadow form).</summary>
        public bool NoStandardActions => _effects.Any(e => e.NoStandardActions);
        public bool IsInsubstantial => InsubstantialTrait || _effects.Any(e => e.Insubstantial);

        /// <summary>Only the largest regeneration applies.</summary>
        public int Regeneration
        {
            get
            {
                // Melora's Tide: the regeneration ends once the creature is no longer bloodied.
                if (!HitPoints.IsBloodied) _effects.RemoveAll(e => e.RegenerationUntilHealed);
                return Math.Max(RegenerationTrait,
                    _effects.Where(e => !e.RegenerationWhenBloodied || HitPoints.IsBloodied).Select(e => e.Regeneration).DefaultIfEmpty(0).Max());
            }
        }

        /// <summary>The bonus or penalty to speed the creature's effects give (quick step).</summary>
        public int SpeedModifier => _effects.Sum(e => e.SpeedModifier);

        /// <summary>
        /// Every condition on the creature: from effects, from its hit point state (dying; a knocked-out monster
        /// is unconscious) and lying prone after falling unconscious. Implied conditions are included.
        /// </summary>
        public ConditionSet Conditions
        {
            get
            {
                var set = new ConditionSet();
                foreach (var e in _effects)
                foreach (var c in e.Conditions)
                    set.Add(c);
                if (_prone) set.Add(Condition.Prone);
                if (HitPoints.State == LifeState.Dying) set.Add(Condition.Dying);
                if (HitPoints.State == LifeState.KnockedOut) set.Add(Condition.Unconscious);
                return set;
            }
        }

        /// <summary>Drop prone, or end prone by standing up.</summary>
        public void SetProne(bool prone) => _prone = prone;

        public string MarkedBy => _effects.Where(e => e.Conditions.Contains(Condition.Marked)).Select(e => e.MarkerId).LastOrDefault();

        /// <summary>
        /// Adds an effect. Returns false if an identical save-ends effect (same name) is already on the creature,
        /// since identical save-ends effects don't stack (02 §7 Saving Throws).
        /// A new mark replaces the old one (02 §8 Marked).
        /// </summary>
        /// <param name="currentTurnCreatureId">Whose turn it is, to time "next turn" durations and sustain.</param>
        public bool AddEffect(Effect effect, string currentTurnCreatureId)
        {
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            if (effect.Duration == DurationKind.SaveEnds
                && _effects.Any(e => e.Duration == DurationKind.SaveEnds && e.Name == effect.Name))
                return false;

            if (effect.Conditions.Contains(Condition.Marked))
            {
                foreach (var old in _effects.Where(e => e.Conditions.Contains(Condition.Marked)).ToList())
                {
                    old.Conditions.RemoveAll(c => c == Condition.Marked);
                    if (old.Conditions.Count == 0 && old.Ongoing.Count == 0) _effects.Remove(old);
                }
            }

            bool isCreatorsTurn = effect.DurationCreatureId != null && effect.DurationCreatureId == currentTurnCreatureId;
            if (effect.Duration == DurationKind.EndOfNextTurn && isCreatorsTurn) effect.BoundariesToSkip = 1;
            // Sustain: can't be sustained on the turn it is created; lasts to the end of the creator's next turn.
            // Created off the creator's turn, that next turn is the one where it can first be sustained.
            if (effect.Duration == DurationKind.Sustain) effect.CreatedThisTurnOfCreator = isCreatorsTurn;

            _effects.Add(effect);
            return true;
        }

        public bool RemoveEffect(Effect effect) => _effects.Remove(effect);

        /// <summary>
        /// Whether this creature can see <paramref name="other"/>: not blinded, and <paramref name="other"/> isn't invisible to
        /// it (eyebite: "you are invisible to the target", warlock.md PHB p. 132).
        /// </summary>
        public bool CanSeeCreature(Combatant other) => Conditions.CanSee && (other == null || !_effects.Any(e => e.CannotSeeId == other.Id));

        /// <summary>Extra damage this creature takes from attacks by <paramref name="attackerId"/> (cascade of light's vulnerability).</summary>
        public int AttackVulnerabilityTo(string attackerId) =>
            _effects.Where(e => e.AttackVulnerability > 0 && e.SourceId == attackerId).Select(e => e.AttackVulnerability).DefaultIfEmpty(0).Max();

        /// <summary>Whether the creature can be pulled, pushed or slid: not restrained, and not held by hold the line.</summary>
        public bool CanBeForceMoved => Conditions.CanBeForceMoved && !_effects.Any(e => e.CannotBeForceMoved);

        /// <summary>The lowest natural roll that is a critical hit against this creature (sunder armor), or 0 if no effect changes it.</summary>
        public int CriticalMinAgainstMe => _effects.Where(e => e.CritMinAgainst > 0).Select(e => e.CritMinAgainst).DefaultIfEmpty(0).Min();

        /// <summary>The modifier to this creature's saving throws from effects (the curse of five fates).</summary>
        public int SaveModifierFromEffects => _effects.Sum(e => e.SaveModifier);

        /// <summary>
        /// The curse of five fates counts an instance: an attack roll, a saving throw or damage. The effect ends when none is left.
        /// Returns the log line when it ends.
        /// </summary>
        public string CountFateInstance()
        {
            foreach (var e in _effects.Where(x => x.InstancesLeft > 0).ToList())
            {
                if (--e.InstancesLeft > 0) continue;
                _effects.Remove(e);
                return $"{e.Name} ends on {Id}.";
            }
            return null;
        }

        /// <summary>Extra hit points this creature's healing powers restore (beacon of hope).</summary>
        public int HealingPowerBonus => _effects.Select(e => e.HealingPowerBonus).DefaultIfEmpty(0).Max();

        /// <summary>Uses up "+N to your next attack roll or saving throw" effects (divine fortune, Fate of the Void).</summary>
        /// <summary>A bonus to the next attack roll that grows by 1 each time (entropic ward).</summary>
        public void NextRollBonusStack()
        {
            var held = _effects.FirstOrDefault(e => e.Name == "entropic ward bonus");
            if (held != null) held.NextRollBonus++;
            else _effects.Add(new Effect("entropic ward bonus", Id, DurationKind.EndOfEncounter, Id) { NextRollBonus = 1, Beneficial = true });
        }

        public int UseNextRollBonus()
        {
            int n = _effects.Where(e => e.NextRollBonus > 0).Sum(e => e.NextRollBonus);
            _effects.RemoveAll(e => e.NextRollBonus > 0);
            return n;
        }

        /// <summary>Uses up "extra damage on your next attack" effects (divine strength).</summary>
        public int UseNextAttackDamage()
        {
            int n = _effects.Where(e => e.NextAttackDamage > 0).Sum(e => e.NextAttackDamage);
            _effects.RemoveAll(e => e.NextAttackDamage > 0);
            return n;
        }

        /// <summary>"If you are marked, end that condition" (ignoble escape): ends every mark on this creature. Returns whether there was one.</summary>
        public bool EndMarkedCondition()
        {
            bool had = false;
            foreach (var e in _effects.Where(x => x.Conditions.Contains(Condition.Marked)).ToList())
            {
                had = true;
                e.Conditions.RemoveAll(c => c == Condition.Marked);
                if (e.Conditions.Count == 0 && e.Ongoing.Count == 0) _effects.Remove(e);
            }
            return had;
        }

        /// <summary>Ends marks made by the given creature (when it dies or falls unconscious).</summary>
        public void EndMarksBy(string markerId)
        {
            foreach (var e in _effects.Where(x => x.MarkerId == markerId && x.Conditions.Contains(Condition.Marked)).ToList())
            {
                e.Conditions.RemoveAll(c => c == Condition.Marked);
                if (e.Conditions.Count == 0 && e.Ongoing.Count == 0) _effects.Remove(e);
            }
        }

        /// <summary>
        /// Applies a damage instance: computes the final amount (immunity, vulnerability, resistance, halving),
        /// then temporary hit points, then hit points. A creature that falls unconscious drops prone.
        /// </summary>
        public DamageResult TakeDamage(DamageInstance damage)
        {
            var conditions = Conditions;
            bool bloodiedBefore = HitPoints.IsBloodied;
            var stateBefore = HitPoints.State;
            // The curse of five fates: vulnerable to all damage.
            int fateVulnerability = _effects.Sum(e => e.AllDamageVulnerability);
            if (fateVulnerability > 0) damage.ExtraVulnerability += fateVulnerability;
            // Sign of vulnerability: vulnerable to one type of damage until the end of the encounter.
            int typed = _effects.Where(e => e.TypeVulnerability > 0 && (damage.Types & e.TypeVulnerabilityTypes) != DamageTypes.None)
                .Select(e => e.TypeVulnerability).DefaultIfEmpty(0).Max();
            if (typed > 0) damage.ExtraVulnerability += typed;
            // Resistance (wizard): one damage type, from an effect; the higher of it and the creature's own resistance applies.
            // "Resist all damage" covers untyped damage too (stone's endurance, beasthide shifting).
            int resisted = _effects.Where(e => e.ResistAmount > 0 && (e.ResistTypes == (DamageTypes)(~0)
                    || (damage.Types != DamageTypes.None && (damage.Types & ~e.ResistTypes) == DamageTypes.None)))
                .Select(e => e.ResistAmount).DefaultIfEmpty(0).Max();
            var result = DamageCalculator.Calculate(damage, Traits, IsMinion, IsInsubstantial, Math.Max(conditions.ResistAll, resisted));
            // Divine bodyguard: the guard takes half of the damage (rounded down), which nothing reduces.
            var guarded = _effects.FirstOrDefault(e => e.Bodyguard != null && e.Bodyguard != this && e.Bodyguard.HitPoints.State == LifeState.Conscious);
            if (guarded != null && result.Final > 1)
            {
                int shared = result.Final / 2;
                result.Final -= shared;
                guarded.Bodyguard.TakeSharedDamage(shared);
                DamageNotes.Add($"{guarded.Bodyguard.Id} takes {shared} of the damage ({guarded.Name}).");
            }
            if (result.Final > 0)
            {
                TimesDamaged++;
                var fateEnded = CountFateInstance();
                if (fateEnded != null) DamageNotes.Add(fateEnded);
                var before = HitPoints.State;
                if (RegenerationTrait > 0 && (damage.Types & RegenerationStoppedBy) != DamageTypes.None) RegenerationStopped = true;
                // Flammable corpus (MV Shambling Mummy): "Whenever the mummy takes fire damage, it also takes ongoing 5 fire damage (save ends)."
                if (FlammableCorpus > 0 && (damage.Types & DamageTypes.Fire) != DamageTypes.None && HitPoints.State != LifeState.Dead
                    && AddEffect(new Effect("Flammable Corpus", Id, DurationKind.SaveEnds, Id).WithOngoing(FlammableCorpus, DamageTypes.Fire), Id))
                    DamageNotes.Add($"{Id} catches fire: ongoing {FlammableCorpus} fire damage (flammable corpus).");
                if (RevivePending)
                {
                    // Troll healing: lying unconscious, only damage of the blocking types does anything: the creature does not return.
                    if ((damage.Types & ReviveBlockedBy) != DamageTypes.None)
                    {
                        RevivePending = false;
                        HitPoints.Kill();
                        DamageNotes.Add($"{Id} does not return to life.");
                    }
                    return result;
                }
                var (absorbed, lost) = HitPoints.TakeDamage(result.Final, damage.KnockOutIfDropped);
                result.AbsorbedByTemporaryHitPoints = absorbed;
                result.HitPointsLost = lost;
                if (ReviveHitPoints > 0 && HitPoints.State == LifeState.Dead && (damage.Types & ReviveBlockedBy) == DamageTypes.None
                    && HitPoints.KnockOutFromDead())
                {
                    RevivePending = true;
                    _prone = true;
                    DamageNotes.Add($"{Id} falls unconscious; it returns to life at the start of its next turn unless fire or acid finishes it.");
                }
                // Knockout: "If the unconscious target takes any damage, it is no longer unconscious."
                _effects.RemoveAll(e => e.EndsOnDamage);
                if (before == LifeState.Conscious
                    && (HitPoints.State == LifeState.Dying || HitPoints.State == LifeState.KnockedOut))
                    _prone = true; // unconscious: falls prone if possible (02 §8)
            }
            // Zombie weakness: "A critical hit automatically reduces the zombie to 0 hit points" (MV p. 293).
            if (damage.Critical && CriticalHitKills && HitPoints.State != LifeState.Dead && !(damage.FromMiss && IsMinion))
            {
                HitPoints.TakeDamage(HitPoints.Current + HitPoints.Temporary);
                DamageNotes.Add($"{Id} is reduced to 0 hit points by the critical hit.");
            }
            // Deathless hunger: "The zombie is reduced to 0 hit points, but not by a critical hit ... On a 15 or higher, the
            // zombie is instead reduced to 1 hit point" (MV p. 293; no action, encounter).
            else if (result.Final > 0 && HitPoints.State == LifeState.Dead && !damage.Critical && SurvivePowerId != null
                     && DeathRandom != null && Powers.IsRegistered(SurvivePowerId) && Powers.TryUse(SurvivePowerId))
            {
                int roll = DeathRandom.NextInclusive(1, 20);
                bool lives = roll >= SurviveOn && HitPoints.ReturnFromZero(1);
                DamageNotes.Add($"{Id} rolls {roll} for its {PowerDefinitions.FirstOrDefault(p => p.Id == SurvivePowerId)?.Name ?? "last chance"}: "
                                + (lives ? "it is at 1 hit point instead." : "it falls."));
            }
            if (result.Final > 0) RacesInCombat.OnDamaged(this, bloodiedBefore, stateBefore, damage, result);
            DestinyFeatures.OnDamaged(this, stateBefore, DamageNotes);
            PrimalFeatures.OnDamaged(this, stateBefore, DamageNotes);
            return result;
        }

        /// <summary>Damage taken for a protected ally (divine bodyguard): no resistance, vulnerability or immunity applies to it.</summary>
        internal void TakeSharedDamage(int amount)
        {
            if (amount <= 0) return;
            TimesDamaged++;
            var before = HitPoints.State;
            bool bloodiedBefore = HitPoints.IsBloodied;
            HitPoints.TakeDamage(amount);
            RacesInCombat.OnDamaged(this, bloodiedBefore, before, new DamageInstance(amount, DamageTypes.None, DamageSource.Other), new DamageResult());
            DestinyFeatures.OnDamaged(this, before, DamageNotes);
            if (before == LifeState.Conscious && (HitPoints.State == LifeState.Dying || HitPoints.State == LifeState.KnockedOut)) _prone = true;
        }

        /// <summary>Healing, with the dying rules in <see cref="HitPoints.Heal"/>. The creature stays prone.</summary>
        public int Heal(int amount) => HitPoints.Heal(amount);

        /// <summary>Ongoing damage that applies now: all types apply; for the same type only the highest.</summary>
        public IReadOnlyList<OngoingDamage> ActiveOngoingDamage()
        {
            var best = new Dictionary<DamageTypes, int>();
            foreach (var e in _effects)
            foreach (var o in e.Ongoing)
                if (!best.TryGetValue(o.Types, out int cur) || o.Amount > cur)
                    best[o.Types] = o.Amount;
            return best.Select(kv => new OngoingDamage(kv.Value, kv.Key)).ToList();
        }

        internal List<Effect> EffectList => _effects;
    }

    /// <summary>Mob rule's numbers: a power bonus to all defenses while at least <see cref="Others"/> creatures of the same stat block are within <see cref="Within"/> squares.</summary>
    public sealed class MobRule
    {
        public int Within { get; set; }
        public int Others { get; set; }
        public int Bonus { get; set; }
    }
}
