using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Point buy (Brief 07 D3). Ref: 00_creation_powers_hybrid_multiclass.md "Generating Ability Scores (RC pp. 77–78)",
    /// Method 2: start with 8, 10, 10, 10, 10, 10 and spend 22 points; an 8 costs 1 to raise to 9 or 2 to raise to 10 and
    /// must reach 10 before improving further. Every sample array in that section costs exactly 22 by this reading.
    /// </summary>
    public static class PointBuy
    {
        public const int Budget = 22;
        public const int Maximum = 18;

        private static readonly int[] CostFrom10 = { 0, 1, 2, 3, 5, 7, 9, 12, 16 }; // 10..18

        /// <summary>Cost of raising a starting 10 to <paramref name="score"/> (10–18).</summary>
        public static int Cost(int score)
        {
            if (score < 10 || score > Maximum) throw new ArgumentOutOfRangeException(nameof(score));
            return CostFrom10[score - 10];
        }

        /// <summary>
        /// Points spent on these six scores, or null if no point-buy start can reach them. At most one score may be
        /// below 10 (the starting 8, left at 8 or raised to 9). With none below 10, the 8 was raised to 10 or higher,
        /// which costs 2 more than a starting 10 would.
        /// </summary>
        public static int? Spent(IReadOnlyCollection<int> scores)
        {
            if (scores == null || scores.Count != 6) return null;
            if (scores.Any(s => s < 8 || s > Maximum)) return null;
            var low = scores.Where(s => s < 10).ToList();
            if (low.Count > 1) return null;
            int sum = scores.Where(s => s >= 10).Sum(Cost);
            return low.Count == 1 ? sum + (low[0] - 8) : sum + 2;
        }

        public static int? Spent(Dictionary<Ability, int> scores) =>
            scores == null || scores.Count != 6 || Enum.GetValues(typeof(Ability)).Cast<Ability>().Any(a => !scores.ContainsKey(a))
                ? null
                : Spent(scores.Values.ToList());

        public static Dictionary<Ability, int> Start() => new Dictionary<Ability, int>
        {
            // Which score starts at 8 is the player's; a new hero starts with Constitution at 8 (user's request, Brief 10 F1).
            [Ability.Strength] = 10, [Ability.Constitution] = 8, [Ability.Dexterity] = 10,
            [Ability.Intelligence] = 10, [Ability.Wisdom] = 10, [Ability.Charisma] = 10,
        };
    }

    /// <summary>A number with the pieces it is made of, for the character sheet ("where it comes from", Brief 07 §3.3).</summary>
    public sealed class SheetValue
    {
        public int Base { get; }
        public string BaseLabel { get; }
        public ModifierSet Modifiers { get; } = new ModifierSet();
        public int Total => Base + Modifiers.Total;

        public SheetValue(int @base, string baseLabel)
        {
            Base = @base;
            BaseLabel = baseLabel;
        }

        public SheetValue Add(int value, BonusType type, string source)
        {
            if (value != 0) Modifiers.Add(value, type, source);
            return this;
        }

        public override string ToString() =>
            $"{Total} = {Base} ({BaseLabel})" + string.Concat(Modifiers.All.Select(m => " " + m));
    }

    public sealed class SkillLine
    {
        public SkillDefinition Skill { get; set; }
        public bool Trained { get; set; }
        public SheetValue Value { get; set; }
    }

    /// <summary>
    /// A character's numbers, derived from its <see cref="CharacterBuild"/>. Ref: 00_creation "Filling in the Numbers (RC pp. 79–80)";
    /// 01 §3 "Skill Check Modifier (RC pp. 123–125)"; each class's traits table; each race's traits table.
    /// Missing references are skipped here; <see cref="CharacterRules.Validate"/> reports them.
    /// </summary>
    public sealed class CharacterSheet
    {
        public CharacterBuild Build { get; private set; }
        public RaceDefinition Race { get; private set; }
        public ClassDefinition Class { get; private set; }
        public int Level => Build.Level;
        public int HalfLevel => RulesMath.FloorDiv(Build.Level, 2);

        public Dictionary<Ability, int> Scores { get; } = new Dictionary<Ability, int>();
        public int Modifier(Ability a) => RulesMath.AbilityModifier(Scores.TryGetValue(a, out var v) ? v : 10);

        public HashSet<ClassFeature> Features { get; } = new HashSet<ClassFeature>();
        /// <summary>Features counted only as prerequisites (PHB p. 208: a multiclass feat makes you count as a member).</summary>
        public HashSet<ClassFeature> PrerequisiteFeatures { get; } = new HashSet<ClassFeature>();
        public bool Qualifies(ClassFeature feature) => Features.Contains(feature) || PrerequisiteFeatures.Contains(feature);
        /// <summary>The class a multiclass feat dabbles in, or null.</summary>
        public string SecondClass { get; internal set; }
        public bool IsMember(string classId) => classId == Build.Class || (SecondClass != null && classId == SecondClass);
        /// <summary>Powers a feat lets the hero use less often than their class does.</summary>
        public Dictionary<string, Combat.PowerUsage> UsageOverrides { get; } = new Dictionary<string, Combat.PowerUsage>();
        /// <summary>The powers as they would be without the power-swap feats.</summary>
        public List<string> PowersBeforeSwaps { get; } = new List<string>();
        /// <summary>The implements the hero can use: its class's and a multiclass feat's.</summary>
        public HashSet<string> ImplementIds { get; } = new HashSet<string>();
        public ParagonPathDefinition ParagonPath { get; private set; }
        public EpicDestinyDefinition EpicDestiny { get; private set; }
        /// <summary>Every feat the character has: chosen ones and bonus feats from race options and class features.</summary>
        public List<FeatPick> Feats { get; } = new List<FeatPick>();
        public List<FeatDefinition> FeatDefinitions { get; } = new List<FeatDefinition>();
        /// <summary>Every power id the character has, granted and chosen.</summary>
        public List<string> Powers { get; } = new List<string>();
        public HashSet<string> TrainedSkills { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> ArmorProficiencies { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> ShieldProficiencies { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public ArmorDefinition Armor { get; private set; }
        public ShieldDefinition Shield { get; private set; }
        public WeaponDefinition MainWeapon { get; private set; }
        public WeaponDefinition OffHandWeapon { get; private set; }
        public WeaponDefinition RangedWeapon { get; private set; }
        public ImplementDefinition Implement { get; private set; }

        public SheetValue HitPoints { get; private set; }
        public SheetValue HealingSurges { get; private set; }
        public int SurgeValueBonus { get; private set; }
        public Dictionary<DefenseKind, SheetValue> Defenses { get; } = new Dictionary<DefenseKind, SheetValue>();
        public SheetValue Initiative { get; private set; }
        public SheetValue Speed { get; private set; }
        public int SaveBonus { get; private set; }
        public List<SkillLine> Skills { get; } = new List<SkillLine>();
        public Vision Vision { get; private set; }
        /// <summary>The magic items the hero has on, by slot.</summary>
        public Dictionary<string, MagicItem> Magic { get; } = new Dictionary<string, MagicItem>();
        /// <summary>The magic implement's enhancement bonus, or 0.</summary>
        public MagicItem MagicImplement => Magic.TryGetValue(ItemSlots.Implement, out var i) ? i : null;
        /// <summary>Wizard: the daily and utility spells prepared (PHB p. 158): as many of each as the hero uses a day, with
        /// no spell twice. Empty for other classes.</summary>
        public List<string> PreparedSpells { get; } = new List<string>();
        public double GoldSpent { get; private set; }

        private readonly ContentLibrary _lib;
        private CharacterHistory _history;

        private CharacterSheet(ContentLibrary lib) => _lib = lib;

        public bool IsProficientWith(WeaponDefinition w)
        {
            if (w == null) return false;
            if (w.Category == WeaponCategory.Improvised) return true;
            if (_weaponIds.Contains(w.Id)) return true;
            string cat = w.Category == WeaponCategory.Simple ? "simple" : w.Category == WeaponCategory.Military ? "military" : "superior";
            return _weaponCategories.Contains($"{cat}-{(w.Ranged ? "ranged" : "melee")}")
                   || w.Groups.Any(g => _weaponGroups.Contains(g));
        }

        private readonly HashSet<string> _weaponIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _weaponCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _weaponGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool HasFeat(string id) => Feats.Any(f => f.Id == id);
        public int FeatAmount(FeatEffectKind kind) =>
            EffectsOf(kind).Select(x => x.effect.AmountAt(Level)).DefaultIfEmpty(0).Max();

        /// <summary>Every effect of the given kind from the character's feats, with the pick it came from.</summary>
        public IEnumerable<(FeatEffect effect, FeatPick pick, FeatDefinition feat)> EffectsOf(FeatEffectKind kind)
        {
            for (int i = 0; i < Feats.Count && i < FeatDefinitions.Count; i++)
            {
                var def = FeatDefinitions[i];
                if (def == null) continue;
                foreach (var e in def.Effects.Where(e => e.Kind == kind)) yield return (e, Feats[i], def);
            }
        }

        public BackgroundDefinition Background { get; private set; }

        /// <summary>The skills the hero may train as class skills: the class list, and the background's if it adds one.</summary>
        public IEnumerable<string> ClassSkillList
        {
            get
            {
                var list = Class?.ClassSkills ?? new List<string>();
                return Background != null && Build.BackgroundAddsClassSkill && Build.BackgroundSkill != null && !list.Contains(Build.BackgroundSkill)
                    ? list.Concat(new[] { Build.BackgroundSkill }) : list;
            }
        }

        /// <summary>The skills a background can be taken for by this hero.</summary>
        public static IReadOnlyList<string> BackgroundSkills(BackgroundDefinition background, ContentLibrary lib) =>
            background.Skills.Count > 0 ? background.Skills
                : lib.Races.SelectMany(r => r.SkillBonuses.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList();

        public static CharacterSheet Compute(CharacterBuild build, ContentLibrary lib)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            if (lib == null) throw new ArgumentNullException(nameof(lib));
            var s = new CharacterSheet(lib) { Build = build, _history = CharacterHistory.Of(build) };
            s.Race = lib.TryRace(build.Race);
            s.Class = lib.TryClass(build.Class);
            s.Background = lib.TryBackground(build.Background);
            s.ComputeScores();
            s.ComputeFeaturesFeatsPowers();
            s.ComputeProficiencies();
            s.ComputeGear();
            s.ComputeSkills();
            s.ComputeNumbers();
            s.ComputePrepared();
            return s;
        }

        private void ComputeScores()
        {
            foreach (Ability a in Enum.GetValues(typeof(Ability)))
                Scores[a] = Build.AbilityScores.TryGetValue(a, out var v) ? v : 10;
            // Level increases (RC pp. 85–87): +1 to two scores, and +1 to all at 11th and 21st.
            foreach (var a in _history.Increases) Scores[a] += 1;
            int all = _lib.Advancement?.AllAbilityLevels.Count(l => l <= Level) ?? 0;
            foreach (Ability a in Enum.GetValues(typeof(Ability))) Scores[a] += all;
            // Divine Spark: "increase two ability scores of your choice by 2 each" (Demigod, PHB p. 174).
            if (_history.EpicDestiny == "demigod")
                foreach (var id in new[] { "divine-spark-1", "divine-spark-2" })
                    if (_history.PathChoices.TryGetValue(id, out var picked) && Enum.TryParse(picked, out Ability spark)) Scores[spark] += 2;
            if (Race == null) return;
            // Racial ability bonuses: +2 to the fixed ability and +2 to the chosen one (01a_races.md "Race Summary Table", 08/2012 errata).
            if (Race.FixedAbility != null) Scores[Race.FixedAbility.Value] += 2;
            if (Build.RacialAbility != null && Race.AbilityOptions.Contains(Build.RacialAbility.Value)
                && Build.RacialAbility != Race.FixedAbility)
                Scores[Build.RacialAbility.Value] += 2;
            Vision = Race.Vision;
        }

        private void ComputeFeaturesFeatsPowers()
        {
            if (Class != null)
            {
                foreach (var f in Class.Features) Features.Add(f);
                foreach (var i in Class.Implements) ImplementIds.Add(i);
                Powers.AddRange(Class.FeaturePowers.Where(id => !(Class.FeaturePowerLevels.TryGetValue(id, out var from) && from > Level)));
                foreach (var id in Class.BonusFeats) Feats.Add(new FeatPick { Id = id });
                foreach (var choice in Class.FeatureChoices)
                {
                    if (!Build.ClassOptions.TryGetValue(choice.Id, out var optId)) continue;
                    var opt = choice.Options.FirstOrDefault(o => o.Id == optId);
                    if (opt == null) continue;
                    foreach (var f in opt.Features) Features.Add(f);
                    Powers.AddRange(opt.Powers);
                    foreach (var id in opt.BonusFeats) Feats.Add(new FeatPick { Id = id });
                }
            }
            if (Race != null)
            {
                Powers.AddRange(Race.Powers);
                var opt = Race.Options.FirstOrDefault(o => o.Id == Build.RaceOption);
                if (opt?.Power != null) Powers.Add(opt.Power);
            }
            // A paragon path's features at 11th and 16th level and its powers at their own levels (PHB p. 26).
            ParagonPath = _lib.TryParagonPath(_history.ParagonPath);
            if (ParagonPath != null)
            {
                foreach (var f in ParagonPath.Features.Where(f => f.Level <= Level)) Features.Add(f.Feature);
                Powers.AddRange(_lib.Powers.Where(p => p.Owner == ParagonPath.Id && p.Level <= Level)
                    .OrderBy(p => p.Level).Select(p => p.Id));
            }
            // An epic destiny's features at 21st, 24th, 26th and 30th level and its powers at their own levels (PHB p. 172).
            EpicDestiny = _lib.TryEpicDestiny(_history.EpicDestiny);
            if (EpicDestiny != null)
            {
                foreach (var f in EpicDestiny.Features.Where(f => f.Level <= Level)) Features.Add(f.Feature);
                // Seeking Destiny: the 24th-level feature of another destiny (Eternal Seeker, PHB p. 175).
                if (Features.Contains(ClassFeature.SeekingDestiny) && _history.PathChoices.TryGetValue("seeking-destiny", out var other)
                    && _lib.TryEpicDestiny(other) is EpicDestinyDefinition sought)
                    foreach (var f in sought.Features.Where(f => f.Level == 24)) Features.Add(f.Feature);
                Powers.AddRange(_lib.Powers.Where(p => p.Owner == EpicDestiny.Id && p.Level <= Level)
                    .OrderBy(p => p.Level).Select(p => p.Id));
            }
            foreach (var f in _history.Feats) Feats.Add(f);
            foreach (var f in Feats) FeatDefinitions.Add(_lib.TryFeat(f.Id));
            // Second Implement: "you gain a second Arcane Implement Mastery class feature".
            var second = Feats.FirstOrDefault(f => f.Id == "second-implement");
            var mastery = second == null ? null : FeatRules.ImplementChoices(this).FirstOrDefault(o => o.Id == second.Choice);
            if (mastery != null) foreach (var f in mastery.Features) Features.Add(f);
            foreach (var p in _history.Powers)
                if (!Powers.Contains(p)) Powers.Add(p);
            MulticlassRules.Apply(this, _lib);
        }

        private void ComputeProficiencies()
        {
            if (Class != null)
            {
                foreach (var a in Class.ArmorProficiencies) ArmorProficiencies.Add(a);
                foreach (var a in Class.ShieldProficiencies) ShieldProficiencies.Add(a);
                foreach (var w in Class.WeaponProficiencies)
                {
                    if (w.EndsWith("-melee", StringComparison.Ordinal) || w.EndsWith("-ranged", StringComparison.Ordinal)) _weaponCategories.Add(w);
                    else _weaponIds.Add(w);
                }
            }
            if (Race != null) foreach (var w in Race.WeaponProficiencies) _weaponIds.Add(w);
            // Angelic avenger Weapon Training: "proficiency with one heavy blade of your choice".
            if (Features.Contains(ClassFeature.AngelicWeaponTraining) && _history.PathChoices.TryGetValue("weapon", out var blade))
                _weaponIds.Add(blade);
            foreach (var (e, pick, _) in EffectsOf(FeatEffectKind.ArmorProficiency)) ArmorProficiencies.Add(e.Proficiency);
            foreach (var (e, pick, _) in EffectsOf(FeatEffectKind.ShieldProficiency)) ShieldProficiencies.Add(e.Proficiency);
            foreach (var (e, pick, _) in EffectsOf(FeatEffectKind.WeaponProficiency))
            {
                if (e.UsesChoice && pick.Choice != null) _weaponIds.Add(pick.Choice);
                foreach (var g in e.WeaponGroups) _weaponGroups.Add(g);
                foreach (var w in e.Weapons) _weaponIds.Add(w);
            }
        }

        private void ComputeGear()
        {
            Armor = _lib.TryArmor(Build.Armor);
            Shield = _lib.TryShield(Build.Shield);
            MainWeapon = _lib.TryWeapon(Build.MainWeapon);
            OffHandWeapon = _lib.TryWeapon(Build.OffHandWeapon);
            RangedWeapon = _lib.TryWeapon(Build.RangedWeapon);
            Implement = _lib.TryImplement(Build.Implement);
            Gear = (Build.Gear ?? new List<string>()).Select(id => _lib.TryGear(id)).Where(g => g != null).ToList();
            GoldSpent = (Armor?.PriceGp ?? 0) + (Shield?.PriceGp ?? 0) + (MainWeapon?.PriceGp ?? 0)
                        + (OffHandWeapon?.PriceGp ?? 0) + (RangedWeapon?.PriceGp ?? 0) + (Implement?.PriceGp ?? 0)
                        + Gear.Sum(g => g.PriceGp ?? 0);
            ComputeMagic();
        }

        /// <summary>Magic items override the mundane gear bought at creation (which still counts for its price).</summary>
        private void ComputeMagic()
        {
            foreach (var slot in ItemSlots.All)
            {
                if (Build.Magic == null || !Build.Magic.TryGetValue(slot, out var key)) continue;
                var item = MagicItem.Parse(key, _lib);
                if (item == null || !ItemSlots.For(item).Contains(slot)) continue;
                Magic[slot] = item;
                if (slot == ItemSlots.Main) MainWeapon = item.EnchantedWeapon();
                else if (slot == ItemSlots.OffHand) OffHandWeapon = item.EnchantedWeapon();
                else if (slot == ItemSlots.Ranged) RangedWeapon = item.EnchantedWeapon();
                else if (slot == ItemSlots.Armor) Armor = item.BaseArmor;
                else if (slot == ItemSlots.Implement) Implement = _lib.TryImplement(item.Definition.Implement);
            }
        }

        /// <summary>Adventuring gear carried (known ids only).</summary>
        public List<GearDefinition> Gear { get; private set; } = new List<GearDefinition>();

        /// <summary>
        /// The bonus carried gear gives to one use of a skill, such as +2 to Thievery to open a lock with thieves' tools.
        /// Several items don't add: the best one counts.
        /// Ref: 06_equipment_and_magic_items/01_mundane_equipment.md "Thieves' Tools"; 01_core_mechanics_and_skills.md Thievery.
        /// </summary>
        public int SkillUseBonus(string skillId, string use) =>
            Gear.Select(g => g.SkillUseBonuses != null && g.SkillUseBonuses.TryGetValue(skillId, out var uses) && uses.TryGetValue(use, out var v) ? v : 0)
                .DefaultIfEmpty(0).Max();

        private void ComputePrepared()
        {
            if (!Features.Contains(ClassFeature.Spellbook) || _lib.Advancement == null) return;
            var book = Powers.Select(_lib.TryPower).Where(p => p != null && p.Owner == Build.Class && p.Level >= 1
                && (p.Kind == PowerKind.Utility || (p.Kind == PowerKind.Attack && p.Usage == Combat.PowerUsage.Daily))).ToList();
            void Fill(PowerKind kind, int slots)
            {
                var mine = book.Where(p => p.Kind == kind).ToList();
                // The player's choice, else the 1st-level daily picked at creation; then the highest-level spells.
                var chosen = Build.PreparedSpells.Count > 0 ? Build.PreparedSpells : new List<string> { Build.PreparedDaily };
                var ids = chosen.Distinct().Where(id => mine.Any(p => p.Id == id))
                    .Concat(mine.OrderByDescending(p => p.Unsupported == null).ThenByDescending(p => p.Level).ThenBy(p => p.Name, StringComparer.Ordinal).Select(p => p.Id))
                    .Distinct().Take(slots);
                PreparedSpells.AddRange(ids);
            }
            Fill(PowerKind.Attack, _lib.Advancement.DailySlots(Level));
            Fill(PowerKind.Utility, _lib.Advancement.UtilitySlots(Level));
        }

        /// <summary>The armor check penalty of the armor and shield worn (RC p. 123; both are negative numbers).</summary>
        public int ArmorCheckPenalty =>
            // Armor Specialization (chainmail, hide): the armor's check penalty is 1 less.
            Math.Min(0, (Armor?.CheckPenalty ?? 0) + (ArmorSpecialized("chain") || ArmorSpecialized("hide") ? 1 : 0)) + (Shield?.CheckPenalty ?? 0);

        private bool ArmorSpecialized(string kind) =>
            Armor != null && Armor.Kind == kind && HasFeat("armor-specialization-" + (kind == "chain" ? "chainmail" : kind));

        private void ComputeSkills()
        {
            if (Class != null) foreach (var k in Class.FixedSkills) TrainedSkills.Add(k);
            foreach (var k in _history.Skills) TrainedSkills.Add(k);
            foreach (var (e, pick, _) in EffectsOf(FeatEffectKind.SkillTraining))
                if (pick.Choice != null) TrainedSkills.Add(pick.Choice);
            for (int i = 0; i < Feats.Count && i < FeatDefinitions.Count; i++)
                if (FeatDefinitions[i]?.Multiclass is MulticlassGrant grant && MulticlassRules.Parse(grant, Feats[i].Choice).Skill is string dabbled)
                    TrainedSkills.Add(dabbled);

            int untrainedFeat = FeatAmount(FeatEffectKind.UntrainedSkillBonus);
            foreach (var skill in _lib.Skills.OrderBy(k => k.Name, StringComparer.Ordinal))
            {
                bool trained = TrainedSkills.Contains(skill.Id);
                var v = new SheetValue(HalfLevel, "½ level");
                v.Add(Modifier(skill.Ability), BonusType.Untyped, $"{skill.Ability} modifier");
                if (trained) v.Add(5, BonusType.Untyped, "trained");
                if (skill.ArmorCheckPenalty) v.Add(ArmorCheckPenalty, BonusType.Untyped, "armor check penalty");
                if (Race != null && Race.SkillBonuses.TryGetValue(skill.Id, out var rb)) v.Add(rb, BonusType.Racial, Race.Name);
                if (Background != null && !Build.BackgroundAddsClassSkill && Build.BackgroundSkill == skill.Id)
                    v.Add(2, BonusType.Untyped, $"{Background.Name} background");
                foreach (var (e, pick, def) in EffectsOf(FeatEffectKind.SkillBonus))
                    if ((e.UsesChoice && pick.Choice == skill.Id) || e.Skills.Contains(skill.Id))
                        v.Add(e.AmountAt(Level), BonusType.Feat, def.Name);
                if (Features.Contains(ClassFeature.SkillfulInfiltrator) && (skill.Id == "acrobatics" || skill.Id == "athletics" || skill.Id == "stealth"))
                    v.Add(2, BonusType.Untyped, "Skillful Infiltrator");
                if (!trained && untrainedFeat > 0) v.Add(untrainedFeat, BonusType.Feat, "untrained skills");
                foreach (var item in Magic.Values.Where(i => i.Definition.Skills.Contains(skill.Id)))
                    v.Add(item.Enhancement, BonusType.Item, item.Name);
                Skills.Add(new SkillLine { Skill = skill, Trained = trained, Value = v });
            }
        }

        private void ComputeNumbers()
        {
            // Hit points and surges (class traits table; RC p. 79).
            int con = Scores[Ability.Constitution];
            int conMod = Modifier(Ability.Constitution);
            HitPoints = new SheetValue(Class?.HitPointsAtFirstLevel ?? 0, $"{Class?.Name} at 1st level")
                .Add(con, BonusType.Untyped, "Constitution score")
                .Add((Class?.HitPointsPerLevel ?? 0) * (Level - 1), BonusType.Untyped, "levels after 1st");
            foreach (var (e, _, def) in EffectsOf(FeatEffectKind.HitPoints)) HitPoints.Add(e.AmountAt(Level), BonusType.Untyped, def.Name);
            HealingSurges = new SheetValue(Class?.HealingSurgesPerDay ?? 0, $"{Class?.Name}")
                .Add(conMod, BonusType.Untyped, "Constitution modifier");
            foreach (var (e, _, def) in EffectsOf(FeatEffectKind.HealingSurges)) HealingSurges.Add(e.AmountAt(Level), BonusType.Untyped, def.Name);
            if (Race != null && Race.Has(RaceTrait.DraconicHeritage)) SurgeValueBonus = conMod;
            // Paragon path features: Battlehoned (pathfinder), Tough as Nails (combat veteran).
            if (Features.Contains(ClassFeature.Battlehoned)) HealingSurges.Add(2, BonusType.Untyped, "Battlehoned");
            if (Features.Contains(ClassFeature.ToughAsNails))
            {
                HealingSurges.Add(1, BonusType.Untyped, "Tough as Nails");
                SurgeValueBonus += conMod;
            }
            // Dwarven Durability: the surges come from the feat's effect; the surge value gains the Constitution modifier.
            if (HasFeat("dwarven-durability")) SurgeValueBonus += conMod;

            // Defenses (RC p. 79): 10 + ½ level + the better ability of each pair + armor, shield, class, racial, feat.
            bool lightOrNone = Armor == null || !Armor.Heavy;
            int shieldBonus = Shield?.Bonus ?? 0;
            int Better(Ability a, Ability b) => Math.Max(Modifier(a), Modifier(b));
            var ac = new SheetValue(10 + HalfLevel, "10 + ½ level")
                .Add(Armor?.Bonus ?? 0, BonusType.Armor, Armor?.Name)
                .Add(shieldBonus, BonusType.Shield, Shield?.Name);
            if (lightOrNone)
            {
                // Guardian Might (PHB2 p. 153): the warden uses Constitution (Earthstrength) or Wisdom (Wildblood) too, out of heavy armor.
                int acAbility = Better(Ability.Dexterity, Ability.Intelligence);
                string acName = "Dexterity or Intelligence";
                if (Features.Contains(ClassFeature.Earthstrength) && Modifier(Ability.Constitution) > acAbility) { acAbility = Modifier(Ability.Constitution); acName = "Constitution (Earthstrength)"; }
                if (Features.Contains(ClassFeature.Wildblood) && Modifier(Ability.Wisdom) > acAbility) { acAbility = Modifier(Ability.Wisdom); acName = "Wisdom (Wildblood)"; }
                // Draconic Resilience (sorcerer.md "Dragon Magic (PHB2 p. 137)"): Strength also counts.
                if (Features.Contains(ClassFeature.DragonMagic) && Modifier(Ability.Strength) > acAbility) { acAbility = Modifier(Ability.Strength); acName = "Strength (Draconic Resilience)"; }
                ac.Add(acAbility, BonusType.Untyped, acName);
            }
            // Staff of Defense: +1 AC while wielding a staff (wizard_part1of2.md "Wizard Class Features (PHB p. 157–158)").
            if (Features.Contains(ClassFeature.StaffOfDefense) && Implement?.Id == "staff")
                ac.Add(1, BonusType.Untyped, "Staff of Defense");
            // Pit fighter Armor Optimization and tactical warpriest Warpriest's Training.
            if (Features.Contains(ClassFeature.ArmorOptimization) && Armor != null) ac.Add(1, BonusType.Untyped, "Armor Optimization");
            if (Features.Contains(ClassFeature.WarpriestsTraining) && Armor != null && Armor.Heavy)
                ac.Add(1, BonusType.Untyped, "Warpriest's Training");
            // Armor of Faith: +3 AC in cloth or no armor without a shield (+1 more with Improved Armor of Faith).
            if (Features.Contains(ClassFeature.ArmorOfFaith) && (Armor == null || Armor.Kind == "cloth") && Shield == null)
                ac.Add(HasFeat("improved-armor-of-faith") ? 4 : 3, BonusType.Untyped, "Armor of Faith");
            if (ArmorSpecialized("chain") || ArmorSpecialized("hide") || ArmorSpecialized("plate") || ArmorSpecialized("scale"))
                ac.Add(1, BonusType.Feat, "Armor Specialization");
            Defenses[DefenseKind.AC] = ac;
            // Barbarian Agility (PHB2 p. 49): +1 AC and Reflex out of heavy armor, +2 at 11th level, +3 at 21st.
            int agility = Features.Contains(ClassFeature.BarbarianAgility) && lightOrNone ? (Level >= 21 ? 3 : Level >= 11 ? 2 : 1) : 0;
            if (agility > 0) ac.Add(agility, BonusType.Untyped, "Barbarian Agility");
            Defenses[DefenseKind.Fortitude] = new SheetValue(10 + HalfLevel, "10 + ½ level")
                .Add(Better(Ability.Strength, Ability.Constitution), BonusType.Untyped, "Strength or Constitution");
            Defenses[DefenseKind.Reflex] = new SheetValue(10 + HalfLevel, "10 + ½ level")
                .Add(Better(Ability.Dexterity, Ability.Intelligence), BonusType.Untyped, "Dexterity or Intelligence")
                .Add(shieldBonus, BonusType.Shield, Shield?.Name)
                .Add(agility, BonusType.Untyped, "Barbarian Agility");
            Defenses[DefenseKind.Will] = new SheetValue(10 + HalfLevel, "10 + ½ level")
                .Add(Better(Ability.Wisdom, Ability.Charisma), BonusType.Untyped, "Wisdom or Charisma");
            // Shield Specialization: +1 to AC and Reflex with a shield you are proficient with.
            if (Shield != null && HasFeat("shield-specialization") && ShieldProficiencies.Contains(Shield.Heavy ? "heavy" : "light"))
            {
                ac.Add(1, BonusType.Feat, "Shield Specialization");
                Defenses[DefenseKind.Reflex].Add(1, BonusType.Feat, "Shield Specialization");
            }
            foreach (var kv in Defenses)
            {
                if (Class != null && Class.DefenseBonuses.TryGetValue(kv.Key, out var cb)) kv.Value.Add(cb, BonusType.Untyped, Class.Name);
                if (Race != null && Race.DefenseBonuses.TryGetValue(kv.Key, out var rb)) kv.Value.Add(rb, BonusType.Racial, Race.Name);
            }

            // Initiative (RC p. 80): ½ level + Dexterity modifier + other modifiers.
            Initiative = new SheetValue(HalfLevel, "½ level").Add(Modifier(Ability.Dexterity), BonusType.Untyped, "Dexterity modifier");
            foreach (var (e, _, def) in EffectsOf(FeatEffectKind.Initiative)) Initiative.Add(e.AmountAt(Level), BonusType.Feat, def.Name);

            // Speed: the race's speed, minus the armor's speed penalty (dwarves ignore it: Encumbered Speed).
            Speed = new SheetValue(Race?.Speed ?? 6, Race?.Name ?? "no race");
            if (HasFeat("fleet-footed")) Speed.Add(1, BonusType.Feat, "Fleet-Footed");
            if (Features.Contains(ClassFeature.WildrunnersSwiftness)) Speed.Add(1, BonusType.Untyped, "Wildrunner’s Swiftness");
            if (Armor != null && Armor.SpeedPenalty != 0 && !(Race?.Has(RaceTrait.EncumberedSpeed) ?? false) && !ArmorSpecialized("scale"))
                Speed.Add(Armor.SpeedPenalty, BonusType.Untyped, Armor.Name);

            // Magic armor adds its enhancement bonus to AC, a neck item to Fortitude, Reflex and Will (RC pp. 281–284).
            if (Magic.TryGetValue(ItemSlots.Armor, out var armor)) Defenses[DefenseKind.AC].Add(armor.Enhancement, BonusType.Enhancement, armor.Name);
            if (Magic.TryGetValue(ItemSlots.Neck, out var neck))
                foreach (var d in new[] { DefenseKind.Fortitude, DefenseKind.Reflex, DefenseKind.Will })
                    Defenses[d].Add(neck.Enhancement, BonusType.Enhancement, neck.Name);

            SaveBonus = FeatAmount(FeatEffectKind.SaveBonus);
            if (EffectsOf(FeatEffectKind.LowLightVision).Any() && Vision == Vision.Normal) Vision = Vision.LowLight;
        }
    }

    /// <summary>
    /// Checks a <see cref="CharacterBuild"/> against the creation rules (Brief 07 §3.1). Returns every problem, so the
    /// creation screen can show what is still missing. An empty list means the character is legal.
    /// </summary>
    public static class CharacterRules
    {
        public const double StartingGold = 100; // 00_creation "Starting Skills, Feats, Powers, Equipment (PHB p. 18)"

        public static List<string> Validate(CharacterBuild b, ContentLibrary lib)
        {
            var problems = new List<string>();
            if (b == null) throw new ArgumentNullException(nameof(b));
            var full = b;
            // Magic items are found or bought later; creation is checked on the mundane gear.
            if (b.Magic != null && b.Magic.Count > 0) { full = b.Copy(); full.Magic.Clear(); b = full; }
            // Creation rules apply to the 1st-level choices; each later level is checked against the hero as it was then.
            if (full.Level != 1) b = full.At(1);
            var sheet = CharacterSheet.Compute(b, lib);
            var race = sheet.Race;
            var cls = sheet.Class;
            if (string.IsNullOrWhiteSpace(b.Name)) problems.Add("Give the character a name.");
            int open = lib.Advancement?.OpenLevel ?? 1;
            bool levelsOk = full.Level >= 1 && full.Level <= open && full.Levels.Count == full.Level - 1
                            && full.Levels.Select((l, i) => l.Level == i + 2).All(x => x);
            if (!levelsOk) problems.Add($"Characters can be levels 1 to {open}, with the choices for every level after 1st.");
            if (race == null) problems.Add(b.Race == null ? "Choose a race." : $"Unknown race '{b.Race}'.");
            if (cls == null) problems.Add(b.Class == null ? "Choose a class." : $"Unknown class '{b.Class}'.");

            CheckAbilities(b, race, problems);
            if (race != null) CheckRaceOption(b, race, lib, problems);
            if (cls != null) CheckClassOptions(b, cls, problems);
            if (cls != null && race != null) CheckSkills(b, sheet, problems);
            CheckBackground(b, sheet, lib, problems);
            if (cls != null && race != null) CheckFeats(b, sheet, lib, problems);
            if (cls != null && race != null) CheckPowers(b, sheet, lib, problems);
            if (cls != null) CheckGear(b, sheet, problems);
            if (cls != null) CheckDeity(b, cls, lib, problems);
            if (levelsOk && cls != null && race != null)
                for (int level = 2; level <= full.Level; level++)
                    LevelRules.Check(full.At(level - 1), full.Levels[level - 2], lib, problems);
            return problems;
        }

        private static void CheckAbilities(CharacterBuild b, RaceDefinition race, List<string> problems)
        {
            var spent = PointBuy.Spent(b.AbilityScores);
            if (spent == null)
                problems.Add("Ability scores must come from point buy: six scores of 8–18, starting from 8, 10, 10, 10, 10, 10 (only the 8 may stay below 10).");
            else if (spent != PointBuy.Budget)
                problems.Add($"Point buy: {spent} of {PointBuy.Budget} points spent.");
            if (race == null) return;
            if (b.RacialAbility == null) problems.Add($"Choose where the {race.Name}'s +2 goes.");
            else if (!race.AbilityOptions.Contains(b.RacialAbility.Value) || b.RacialAbility == race.FixedAbility)
                problems.Add($"A {race.Name} can't put the +2 in {b.RacialAbility}.");
        }

        private static void CheckRaceOption(CharacterBuild b, RaceDefinition race, ContentLibrary lib, List<string> problems)
        {
            if (race.Options.Count == 0)
            {
                if (b.RaceOption != null) problems.Add($"A {race.Name} has no racial options.");
                return;
            }
            var opt = race.Options.FirstOrDefault(o => o.Id == b.RaceOption);
            if (opt == null)
            {
                problems.Add($"Choose a {race.Name} trait: {string.Join(" or ", race.Options.Select(o => o.Name))}.");
                return;
            }
            if (opt.Grant == RaceOptionGrant.OtherClassAtWillAsEncounter)
            {
                var p = lib.TryPower(b.DilettantePower);
                if (p == null) problems.Add("Dilettante: choose a 1st-level at-will attack power from another class.");
                else if (p.Kind != PowerKind.Attack || p.Level != 1 || p.Usage != Combat.PowerUsage.AtWill || p.Owner == b.Class
                         || lib.TryClass(p.Owner) == null)
                    problems.Add($"Dilettante: {p.Name} isn't a 1st-level at-will attack power of another class.");
            }
            else if (b.DilettantePower != null)
            {
                problems.Add("Only a half-elf with Dilettante takes another class's power.");
            }
        }

        private static void CheckClassOptions(CharacterBuild b, ClassDefinition cls, List<string> problems)
        {
            foreach (var choice in cls.FeatureChoices)
            {
                if (!b.ClassOptions.TryGetValue(choice.Id, out var opt) || choice.Options.All(o => o.Id != opt))
                    problems.Add($"Choose {choice.Name}: {string.Join(" or ", choice.Options.Select(o => o.Name))}.");
            }
            // Dragon Soul: acid, cold, fire, lightning, poison or thunder (sorcerer.md "Dragon Magic (PHB2 p. 137)").
            if (cls.Id == "sorcerer" && b.ClassOptions.TryGetValue("spell-source", out var source) && source == "dragon"
                && b.ClassOptions.TryGetValue("soul", out var soul) && !SorcererRules.DragonSoulTypes.Contains(soul))
                problems.Add("Dragon Soul is acid, cold, fire, lightning, poison or thunder.");
            foreach (var key in b.ClassOptions.Keys.Where(k => cls.FeatureChoices.All(c => c.Id != k)))
                problems.Add($"{cls.Name} has no choice '{key}'.");
        }

        private static void CheckBackground(CharacterBuild b, CharacterSheet sheet, ContentLibrary lib, List<string> problems)
        {
            if (b.Background == null) return;
            var bg = lib.TryBackground(b.Background);
            if (bg == null) { problems.Add($"Unknown background '{b.Background}'."); return; }
            if (bg.Races.Count > 0 && !bg.Races.Contains(b.Race)) problems.Add($"{bg.Name} isn't a background for this race.");
            if (b.BackgroundSkill == null || !CharacterSheet.BackgroundSkills(bg, lib).Contains(b.BackgroundSkill))
                problems.Add($"Choose a skill for the {bg.Name} background.");
        }

        private static void CheckSkills(CharacterBuild b, CharacterSheet sheet, List<string> problems)
        {
            var cls = sheet.Class;
            var race = sheet.Race;
            if (b.Skills.Distinct().Count() != b.Skills.Count) problems.Add("A skill is listed twice.");
            foreach (var k in b.Skills.Where(k => cls.FixedSkills.Contains(k)))
                problems.Add($"{k} is already trained by the class.");
            int want = cls.SkillChoiceGroups.Count + cls.ExtraSkills + race.BonusClassSkills + race.BonusAnySkills;
            var chosen = b.Skills.Distinct().Where(k => !cls.FixedSkills.Contains(k)).ToList();
            if (chosen.Count != want) problems.Add($"Choose {want} trained skills ({chosen.Count} chosen).");
            int outside = chosen.Count(k => !sheet.ClassSkillList.Contains(k));
            if (outside > race.BonusAnySkills)
                problems.Add(race.BonusAnySkills > 0
                    ? $"Only {race.BonusAnySkills} trained skill can come from outside the {cls.Name} skill list."
                    : $"Trained skills must come from the {cls.Name} skill list.");
            foreach (var group in cls.SkillChoiceGroups)
                if (!group.Any(k => chosen.Contains(k)))
                    problems.Add($"Train {string.Join(" or ", group)}.");
        }

        private static void CheckFeats(CharacterBuild b, CharacterSheet sheet, ContentLibrary lib, List<string> problems)
        {
            int want = 1 + sheet.Race.BonusFeats; // PHB p. 18: one feat, humans two
            if (b.Feats.Count != want) problems.Add($"Choose {want} feat{(want > 1 ? "s" : "")} ({b.Feats.Count} chosen).");
            var seen = new HashSet<string>();
            foreach (var pick in b.Feats)
            {
                var feat = lib.TryFeat(pick.Id);
                if (feat == null)
                {
                    problems.Add($"Unknown feat '{pick.Id}'.");
                    continue;
                }
                bool duplicate = sheet.Feats.Count(f => f.Id == pick.Id && f.Choice == pick.Choice) > 1
                                 || (!feat.Repeatable && sheet.Feats.Count(f => f.Id == pick.Id) > 1);
                if (duplicate && seen.Add(pick.Id)) problems.Add($"{feat.Name} can't be taken twice{(feat.Repeatable ? " for the same choice" : "")}.");
                if (!FeatRules.Supported(feat))
                {
                    problems.Add($"{feat.Name} isn't available yet ({feat.Unsupported}).");
                    continue;
                }
                var why = FeatRules.Unmet(feat, pick, sheet, lib);
                if (why != null) problems.Add($"{feat.Name}: {why}");
            }
        }

        private static void CheckPowers(CharacterBuild b, CharacterSheet sheet, ContentLibrary lib, List<string> problems)
        {
            var cls = sheet.Class;
            var race = sheet.Race;
            var raceOpt = race.Options.FirstOrDefault(o => o.Id == b.RaceOption);
            int atWills = cls.AtWillPicks + (raceOpt?.Grant == RaceOptionGrant.BonusClassAtWill ? 1 : 0);
            int dailies = cls.DailyPicks + (cls.Features.Contains(ClassFeature.Spellbook) && sheet.HasFeat("expanded-spellbook") ? 1 : 0);
            var granted = new HashSet<string>(sheet.PowersBeforeSwaps.Except(b.Powers));
            var chosen = new List<PowerDefinition>();
            foreach (var id in b.Powers.Distinct())
            {
                if (id == b.DilettantePower) continue;
                var p = lib.TryPower(id);
                if (p == null) problems.Add($"Unknown power '{id}'.");
                else if (granted.Contains(id)) problems.Add($"{p.Name} is already granted.");
                else if (p.Owner != cls.Id || p.Kind != PowerKind.Attack || p.Level != 1)
                    problems.Add($"{p.Name} isn't a 1st-level {cls.Name} attack power.");
                else chosen.Add(p);
            }
            if (b.Powers.Distinct().Count() != b.Powers.Count) problems.Add("A power is listed twice.");
            if (b.DilettantePower != null && !b.Powers.Contains(b.DilettantePower)) problems.Add("List the Dilettante power with the other powers.");
            void Count(Combat.PowerUsage usage, int want, string what)
            {
                int n = chosen.Count(p => p.Usage == usage);
                if (n != want) problems.Add($"Choose {want} {what} ({n} chosen).");
            }
            Count(Combat.PowerUsage.AtWill, atWills, atWills == 1 ? "at-will attack power" : "at-will attack powers");
            Count(Combat.PowerUsage.Encounter, cls.EncounterPicks, "encounter attack power");
            Count(Combat.PowerUsage.Daily, dailies, dailies == 1 ? "daily attack power" : "daily attack powers");
            if (cls.Features.Contains(ClassFeature.Spellbook))
            {
                if (b.PreparedDaily == null || !chosen.Any(p => p.Id == b.PreparedDaily && p.Usage == Combat.PowerUsage.Daily))
                    problems.Add("Prepare one of the daily spells in your spellbook.");
            }
            else if (b.PreparedDaily != null)
            {
                problems.Add("Only wizards prepare daily spells.");
            }

            foreach (var id in sheet.Powers) LevelRules.CheckPowerChoice(b, id, lib, problems);
        }

        private static void CheckGear(CharacterBuild b, CharacterSheet sheet, List<string> problems)
        {
            bool small = sheet.Race?.Has(RaceTrait.Small) ?? false;
            if (b.Armor != null && sheet.Armor == null) problems.Add($"Unknown armor '{b.Armor}'.");
            if (sheet.Armor != null)
            {
                if (sheet.Armor.PriceGp == null) problems.Add($"{sheet.Armor.Name} can't be bought at 1st level.");
                if (!sheet.ArmorProficiencies.Contains(sheet.Armor.Kind)) problems.Add($"Not proficient with {sheet.Armor.Name}.");
            }
            if (b.Shield != null && sheet.Shield == null) problems.Add($"Unknown shield '{b.Shield}'.");
            if (sheet.Shield != null && !sheet.ShieldProficiencies.Contains(sheet.Shield.Heavy ? "heavy" : "light"))
                problems.Add($"Not proficient with a {sheet.Shield.Name.ToLowerInvariant()}.");
            if (b.MainWeapon != null && sheet.MainWeapon == null) problems.Add($"Unknown weapon '{b.MainWeapon}'.");
            if (b.OffHandWeapon != null && sheet.OffHandWeapon == null) problems.Add($"Unknown weapon '{b.OffHandWeapon}'.");
            if (b.RangedWeapon != null && sheet.RangedWeapon == null) problems.Add($"Unknown weapon '{b.RangedWeapon}'.");
            if (b.Implement != null && sheet.Implement == null) problems.Add($"Unknown implement '{b.Implement}'.");
            foreach (var g in (b.Gear ?? new List<string>()).Where(g => sheet.Gear.All(k => k.Id != g))) problems.Add($"Unknown gear '{g}'.");

            var main = sheet.MainWeapon;
            bool twoHands = main != null && (main.TwoHanded || b.WieldTwoHanded);
            if (main != null && main.Ranged) problems.Add("Put ranged weapons in the ranged slot; the main weapon is for melee.");
            if (b.WieldTwoHanded && (main == null || !main.HasProperty("Versatile")))
                problems.Add("Only a versatile weapon can be held in two hands by choice.");
            // Small creatures: no two-handed weapons unless they have the small property (01a_races.md "Halfling (HOFL p. 266)").
            foreach (var w in new[] { main, sheet.RangedWeapon }.Where(w => w != null))
                if (small && w.TwoHanded && !w.HasProperty("Small"))
                    problems.Add($"A Small creature can't use a {w.Name.ToLowerInvariant()}.");
            if (sheet.Shield != null && (twoHands || sheet.OffHandWeapon != null))
                problems.Add("A shield needs a free hand.");
            if (sheet.OffHandWeapon != null)
            {
                if (main == null || twoHands) problems.Add("An off-hand weapon needs a one-handed main weapon.");
                bool twoBlade = sheet.Features.Contains(ClassFeature.TwoBladeFightingStyle);
                // Ranger Two-Blade Fighting Style: a one-handed weapon in the off hand (ranger.md PHB p. 104).
                if (!sheet.OffHandWeapon.HasProperty("Off-hand") && !(twoBlade && !sheet.OffHandWeapon.TwoHanded && !sheet.OffHandWeapon.Ranged))
                    problems.Add($"A {sheet.OffHandWeapon.Name.ToLowerInvariant()} isn't an off-hand weapon.");
            }
            if (sheet.RangedWeapon != null && !sheet.RangedWeapon.Ranged && sheet.RangedWeapon.NormalRange == null)
                problems.Add($"A {sheet.RangedWeapon.Name.ToLowerInvariant()} isn't a ranged or thrown weapon.");
            if (sheet.Implement != null && !sheet.ImplementIds.Contains(sheet.Implement.Id))
                problems.Add($"A {sheet.Class.Name} can't use a {sheet.Implement.Name.ToLowerInvariant()} as an implement.");
            foreach (var w in new[] { main, sheet.OffHandWeapon, sheet.RangedWeapon })
                if (w != null && w.PriceGp == null) problems.Add($"A {w.Name.ToLowerInvariant()} can't be bought.");
            if (sheet.GoldSpent > StartingGold + 1e-9) problems.Add($"The gear costs {sheet.GoldSpent} gp; the budget is {StartingGold} gp.");
        }

        private static void CheckDeity(CharacterBuild b, ClassDefinition cls, ContentLibrary lib, List<string> problems)
        {
            var deity = lib.TryDeity(b.Deity);
            if (b.Deity != null && deity == null) problems.Add($"Unknown deity '{b.Deity}'.");
            switch (cls.DeityRule)
            {
                case DeityRule.Compatible:
                    // cleric.md "Clerics and Deities (PHB p. 61–62)".
                    if (deity == null) problems.Add($"A {cls.Name.ToLowerInvariant()} must choose a deity.");
                    else if (!Compatible(b.Alignment, deity.Alignment))
                        problems.Add($"A {Name(b.Alignment)} {cls.Name.ToLowerInvariant()} can't serve {deity.Name} ({Name(deity.Alignment)}).");
                    break;
                case DeityRule.Identical:
                    // paladin.md "Paladins and Deities (PHB p. 90–91)".
                    if (b.Alignment == Alignment.Evil || b.Alignment == Alignment.ChaoticEvil)
                        problems.Add($"Evil and chaotic evil {cls.Name.ToLowerInvariant()}s are villains, not player characters.");
                    if (deity == null) problems.Add($"A {cls.Name.ToLowerInvariant()} must choose a deity.");
                    else if (deity.Alignment != b.Alignment)
                        problems.Add($"A {cls.Name.ToLowerInvariant()}'s alignment must match {deity.Name}'s ({Name(deity.Alignment)}).");
                    break;
            }
        }

        /// <summary>Good serves good, lawful good serves lawful good; unaligned deities accept anyone and an unaligned
        /// cleric can serve any deity. The PHB example rules out good clerics of lawful good deities and the reverse.</summary>
        public static bool Compatible(Alignment character, Alignment deity) =>
            deity == Alignment.Unaligned || character == Alignment.Unaligned || character == deity;

        public static string Name(Alignment a) => a switch
        {
            Alignment.LawfulGood => "lawful good",
            Alignment.ChaoticEvil => "chaotic evil",
            _ => a.ToString().ToLowerInvariant(),
        };
    }

    /// <summary>Paragon path prerequisites (each path's "Prerequisite" line).</summary>
    public static class ParagonRules
    {
        /// <summary>Null if the character qualifies for the path, otherwise what is missing.</summary>
        public static string Unmet(ParagonPathDefinition path, CharacterSheet sheet, ContentLibrary lib)
        {
            // A multiclass feat qualifies for the class's paragon paths, not its epic destinies (PHB p. 208).
            if (path.Class != null && path.Class != sheet.Build.Class && (path is EpicDestinyDefinition || !sheet.IsMember(path.Class)))
                return $"needs the {path.Class} class";
            if (path is EpicDestinyDefinition epic)
            {
                if (epic.AnyAbility.Count > 0 && !epic.AnyAbility.Any(kv => sheet.Scores[kv.Key] >= kv.Value))
                    return $"needs {string.Join(" or ", epic.AnyAbility.Select(kv => $"{kv.Key} {kv.Value}"))}";
                if (epic.AnyTrainedSkill.Count > 0 && !epic.AnyTrainedSkill.Any(sheet.TrainedSkills.Contains))
                    return $"needs training in {string.Join(" or ", epic.AnyTrainedSkill)}";
            }
            if (path.RequiredTrainedSkill != null && !sheet.TrainedSkills.Contains(path.RequiredTrainedSkill))
                return $"needs training in {path.RequiredTrainedSkill}";
            if (path.PowerSource != null && sheet.Class?.PowerSource != path.PowerSource)
                return $"needs a {path.PowerSource.ToLowerInvariant()} class";
            foreach (var f in path.RequiredFeatures)
                if (!sheet.Qualifies(f)) return $"needs {f}";
            if (path.RequiredWeapon != null && lib.TryWeapon(path.RequiredWeapon) is WeaponDefinition w && !sheet.IsProficientWith(w))
                return $"needs proficiency with the {w.Name.ToLowerInvariant()}";
            if (path.RequiredWeaponGroup != null && !lib.Weapons.Any(x => InGroup(x, path.RequiredWeaponGroup) && sheet.IsProficientWith(x)))
                return $"needs proficiency with a {path.RequiredWeaponGroup.ToLowerInvariant()}";
            if (path.RequiredArmor.Count > 0 && !path.RequiredArmor.Any(a => sheet.ArmorProficiencies.Contains(a)))
                return "needs proficiency with heavy armor";
            return null;
        }

        private static bool InGroup(WeaponDefinition w, string group) =>
            w.Groups.Any(g => string.Equals(g, group, StringComparison.OrdinalIgnoreCase));

        /// <summary>The destiny choices asked at <paramref name="level"/> (those with no level are asked at 21st).</summary>
        public static IEnumerable<ParagonChoice> DueChoices(EpicDestinyDefinition destiny, int level) =>
            destiny.Choices.Where(c => (c.Level == 0 ? LevelUpPlan.EpicLevel : c.Level) == level);

        /// <summary>The answers a path choice allows. <paramref name="sheet"/> is needed for choices that depend on the hero.</summary>
        public static List<string> Options(ParagonChoice choice, ContentLibrary lib, CharacterSheet sheet = null)
        {
            switch (choice.From)
            {
                case ParagonChoice.FromAbilities:
                    return Enum.GetNames(typeof(Ability)).ToList();
                case ParagonChoice.FromDailyAttacks:
                    return sheet == null ? new List<string>() : sheet.Powers.Select(lib.TryPower)
                        .Where(p => p != null && p.Kind == PowerKind.Attack && p.Usage == Combat.PowerUsage.Daily && p.Unsupported == null)
                        .OrderByDescending(p => p.Level).ThenBy(p => p.Name, StringComparer.Ordinal).Select(p => p.Id).ToList();
                case ParagonChoice.FromDestinyFeatures:
                    return sheet == null ? new List<string>() : lib.EpicDestinies
                        .Where(d => d.Id != sheet.EpicDestiny?.Id && d.Features.Any(f => f.Level == 24) && Unmet(d, sheet, lib) == null)
                        .Select(d => d.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();
            }
            return choice.Weapons == null ? choice.Options.ToList()
                : lib.Weapons.Where(w => !w.Ranged && (choice.Weapons == "Melee" || InGroup(w, choice.Weapons)))
                    .Select(w => w.Id).OrderBy(id => id, StringComparer.Ordinal).ToList();
        }

        /// <summary>A default answer: the weapon the hero holds if it is allowed, else the first option.</summary>
        public static string Default(ParagonChoice choice, CharacterSheet sheet, ContentLibrary lib)
        {
            var options = Options(choice, lib);
            return options.Contains(sheet.Build.MainWeapon) ? sheet.Build.MainWeapon : options.FirstOrDefault();
        }
    }

    /// <summary>Feat prerequisites (PHB p. 193: "you must meet a feat's prerequisites when you choose it").</summary>
    public static class FeatRules
    {
        /// <summary>Null if the character qualifies for the feat with this pick, otherwise what is missing.</summary>
        public static string Unmet(FeatDefinition feat, FeatPick pick, CharacterSheet sheet, ContentLibrary lib, bool checkSwap = true)
        {
            var pre = feat.Prerequisites ?? new FeatPrerequisites();
            if (sheet.Level < pre.MinLevel) return $"needs level {pre.MinLevel}";
            if (pre.Races.Count > 0)
            {
                var race = sheet.Build.Race;
                // Half-elf Dual Heritage: elf and human feats too (01a_races.md "Half-Elf (HOFK p. 252)").
                bool dual = sheet.Race?.Has(RaceTrait.DualHeritage) ?? false;
                if (!pre.Races.Contains(race) && !(dual && pre.Races.Any(r => r == "elf" || r == "human")))
                    return $"needs {string.Join(" or ", pre.Races)}";
            }
            if (pre.Classes.Count > 0 && !pre.Classes.Any(sheet.IsMember)) return $"needs {string.Join(" or ", pre.Classes)}";
            foreach (var f in pre.Features)
                if (!sheet.Qualifies(f)) return $"needs {f}";
            if (feat.Multiclass != null)
            {
                // PHB p. 208: not your own class, and only one second class.
                if (feat.Multiclass.Class == sheet.Build.Class) return "is for other classes";
                var other = sheet.FeatDefinitions.FirstOrDefault(f => f?.Multiclass != null && f.Id != feat.Id);
                if (other != null) return $"can't be taken with {other.Name}: only one second class";
            }
            if (pre.AnyMulticlass && sheet.SecondClass == null) return "needs a class-specific multiclass feat";
            foreach (var kv in pre.Abilities)
                if (sheet.Scores[kv.Key] < kv.Value) return $"needs {kv.Key} {kv.Value}";
            if (pre.AnyAbility.Count > 0 && !pre.AnyAbility.Any(kv => sheet.Scores[kv.Key] >= kv.Value))
                return $"needs {string.Join(" or ", pre.AnyAbility.Select(kv => $"{kv.Key} {kv.Value}"))}";
            if (pre.TrainedSkills.Count > 0)
            {
                var skills = pre.TrainedSkills.Select(k => k == "chosen" ? pick.Choice : k).ToList();
                if (!skills.Any(k => k != null && sheet.TrainedSkills.Contains(k))) return $"needs training in {string.Join(" or ", skills)}";
            }
            foreach (var p in pre.Powers)
                if (!sheet.Powers.Contains(p)) return $"needs the {lib.TryPower(p)?.Name ?? p} power";
            foreach (var f in pre.Feats)
                if (!sheet.HasFeat(f)) return $"needs the {lib.TryFeat(f)?.Name ?? f} feat";
            if (pre.ArmorProficiencies.Count > 0 && !pre.ArmorProficiencies.Any(a => sheet.ArmorProficiencies.Contains(a)))
                return $"needs proficiency with {string.Join(" or ", pre.ArmorProficiencies)} armor";
            if (pre.ShieldProficiencies.Count > 0 && !pre.ShieldProficiencies.Any(a => sheet.ShieldProficiencies.Contains(a)))
                return $"needs proficiency with {string.Join(" or ", pre.ShieldProficiencies)} shields";
            if (pre.Deity != null && sheet.Build.Deity != pre.Deity) return $"must worship {lib.TryDeity(pre.Deity)?.Name ?? pre.Deity}";

            switch (feat.Choice)
            {
                case FeatChoiceKind.Multiclass:
                    var problem = MulticlassRules.ChoiceProblem(feat.Multiclass, pick, lib);
                    if (problem != null) return problem;
                    break;
                case FeatChoiceKind.PowerSwap:
                    if (checkSwap && MulticlassRules.SwapProblem(feat.Swap.Value, pick.Choice, sheet.Build.Class, sheet.SecondClass,
                            sheet.PowersBeforeSwaps, lib) is string swapWhy)
                        return swapWhy;
                    break;
                case FeatChoiceKind.None:
                    if (pick.Choice != null) return "takes no choice";
                    break;
                case FeatChoiceKind.Skill:
                    if (lib.Skills.All(k => k.Id != pick.Choice)) return "choose a skill";
                    break;
                case FeatChoiceKind.TrainedSkill:
                    if (pick.Choice == null || !sheet.TrainedSkills.Contains(pick.Choice)) return "choose a skill you are trained in";
                    break;
                case FeatChoiceKind.ImplementMastery:
                    if (!ImplementChoices(sheet).Any(o => o.Id == pick.Choice)) return "choose a second implement mastery";
                    break;
                case FeatChoiceKind.Weapon:
                    if (lib.Weapons.All(w => w.Id != pick.Choice)) return "choose a weapon";
                    break;
                case FeatChoiceKind.WeaponGroup:
                    if (pick.Choice == null || !lib.Weapons.Any(w => w.Groups.Any(g => string.Equals(g, pick.Choice, StringComparison.OrdinalIgnoreCase))))
                        return "choose a weapon group";
                    break;
            }
            return null;
        }

        /// <summary>The implement masteries a wizard didn't take at 1st level.</summary>
        public static IEnumerable<FeatureOption> ImplementChoices(CharacterSheet sheet) =>
            sheet.Class?.FeatureChoices.Where(c => c.Id == "implement-mastery")
                .SelectMany(c => c.Options.Where(o => !sheet.Build.ClassOptions.TryGetValue(c.Id, out var taken) || taken != o.Id))
            ?? Enumerable.Empty<FeatureOption>();

        /// <summary>Whether every effect of the feat is one the engine implements (Brief 07 D5).</summary>
        public static bool Supported(FeatDefinition feat) => feat.Unsupported == null;
    }
}
