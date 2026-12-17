using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// All loaded content, looked up by id. <see cref="Add"/> validates each entry and records problems in
    /// <see cref="Errors"/> instead of throwing, so a test can report every problem at once.
    /// </summary>
    public sealed class ContentLibrary
    {
        /// <summary>Monster math eras that may be loaded (Brief 05 §4 D5).</summary>
        public const string UpdatedMathEra = "MM3/MV";

        private readonly Dictionary<string, WeaponDefinition> _weapons = new Dictionary<string, WeaponDefinition>();
        private readonly Dictionary<string, ArmorDefinition> _armor = new Dictionary<string, ArmorDefinition>();
        private readonly Dictionary<string, ShieldDefinition> _shields = new Dictionary<string, ShieldDefinition>();
        private readonly Dictionary<string, ImplementDefinition> _implements = new Dictionary<string, ImplementDefinition>();
        private readonly Dictionary<string, GearDefinition> _gear = new Dictionary<string, GearDefinition>();
        private readonly Dictionary<string, PowerDefinition> _powers = new Dictionary<string, PowerDefinition>();
        private readonly Dictionary<string, MonsterDefinition> _monsters = new Dictionary<string, MonsterDefinition>();
        private readonly Dictionary<string, DiseaseDefinition> _diseases = new Dictionary<string, DiseaseDefinition>();
        private readonly Dictionary<string, ClassDefinition> _classes = new Dictionary<string, ClassDefinition>();
        private readonly Dictionary<string, CharacterBuild> _heroes = new Dictionary<string, CharacterBuild>();
        private readonly Dictionary<string, RaceDefinition> _races = new Dictionary<string, RaceDefinition>();
        private readonly Dictionary<string, BackgroundDefinition> _backgrounds = new Dictionary<string, BackgroundDefinition>();
        private readonly Dictionary<string, ParagonPathDefinition> _paragonPaths = new Dictionary<string, ParagonPathDefinition>();
        private readonly Dictionary<string, FeatDefinition> _feats = new Dictionary<string, FeatDefinition>();
        private readonly Dictionary<string, SkillDefinition> _skills = new Dictionary<string, SkillDefinition>();
        private readonly Dictionary<string, DeityDefinition> _deities = new Dictionary<string, DeityDefinition>();
        private readonly Dictionary<string, MapDefinition> _maps = new Dictionary<string, MapDefinition>();
        private readonly Dictionary<string, EncounterDefinition> _encounters = new Dictionary<string, EncounterDefinition>();
        private readonly Dictionary<string, Exploration.LevelDefinition> _levels = new Dictionary<string, Exploration.LevelDefinition>();
        private readonly Dictionary<string, MagicItemDefinition> _items = new Dictionary<string, MagicItemDefinition>();
        private readonly List<string> _errors = new List<string>();

        public IReadOnlyList<string> Errors => _errors;
        /// <summary>The levelling tables (Brief 12), or null if no content file has them.</summary>
        public AdvancementDefinition Advancement { get; private set; }
        public IEnumerable<WeaponDefinition> Weapons => _weapons.Values;
        public IEnumerable<ArmorDefinition> Armor => _armor.Values;
        public IEnumerable<ShieldDefinition> Shields => _shields.Values;
        public IEnumerable<ImplementDefinition> Implements => _implements.Values;
        public IEnumerable<GearDefinition> Gear => _gear.Values;
        public IEnumerable<MagicItemDefinition> Items => _items.Values;
        public MagicItemDefinition TryItem(string id) => Find(_items, id);
        /// <summary>Stand-alone powers (class powers). Monster powers live on their monster.</summary>
        public IEnumerable<PowerDefinition> Powers => _powers.Values;
        public IEnumerable<MonsterDefinition> Monsters => _monsters.Values;

        public WeaponDefinition Weapon(string id) => Get(_weapons, id, "weapon");
        public ArmorDefinition ArmorById(string id) => Get(_armor, id, "armor");
        public ShieldDefinition Shield(string id) => Get(_shields, id, "shield");
        public ImplementDefinition Implement(string id) => Get(_implements, id, "implement");
        public PowerDefinition Power(string id) => Get(_powers, id, "power");
        public MonsterDefinition Monster(string id) => Get(_monsters, id, "monster");
        public MonsterDefinition TryMonster(string id) => Find(_monsters, id);
        public IEnumerable<DiseaseDefinition> Diseases => _diseases.Values;
        public DiseaseDefinition Disease(string id) => Get(_diseases, id, "disease");
        private readonly Dictionary<string, RitualDefinition> _rituals = new Dictionary<string, RitualDefinition>();
        public IEnumerable<RitualDefinition> Rituals => _rituals.Values.OrderBy(r => r.Level).ThenBy(r => r.Name, System.StringComparer.Ordinal);
        public RitualDefinition Ritual(string id) => Get(_rituals, id, "ritual");
        public ClassDefinition Class(string id) => Get(_classes, id, "class");
        public CharacterBuild Hero(string id) => Get(_heroes, id, "hero");
        public RaceDefinition Race(string id) => Get(_races, id, "race");
        public FeatDefinition Feat(string id) => Get(_feats, id, "feat");
        public IEnumerable<RaceDefinition> Races => _races.Values;
        public IEnumerable<BackgroundDefinition> Backgrounds => _backgrounds.Values;
        public BackgroundDefinition TryBackground(string id) => id == null ? null : Find(_backgrounds, id);
        public IEnumerable<FeatDefinition> Feats => _feats.Values;
        public IEnumerable<SkillDefinition> Skills => _skills.Values;
        public IEnumerable<DeityDefinition> Deities => _deities.Values;

        // Lookups that return null for a missing or null id (character creation checks report those).
        public RaceDefinition TryRace(string id) => Find(_races, id);
        public ClassDefinition TryClass(string id) => Find(_classes, id);
        public FeatDefinition TryFeat(string id) => Find(_feats, id);
        public ParagonPathDefinition TryParagonPath(string id) => Find(_paragonPaths, id);
        public IEnumerable<ParagonPathDefinition> ParagonPaths => _paragonPaths.Values;
        private readonly Dictionary<string, EpicDestinyDefinition> _epicDestinies = new Dictionary<string, EpicDestinyDefinition>();
        public EpicDestinyDefinition TryEpicDestiny(string id) => Find(_epicDestinies, id);
        public IEnumerable<EpicDestinyDefinition> EpicDestinies => _epicDestinies.Values;
        public PowerDefinition TryPower(string id) => Find(_powers, id);
        public ArmorDefinition TryArmor(string id) => Find(_armor, id);
        public ShieldDefinition TryShield(string id) => Find(_shields, id);
        public WeaponDefinition TryWeapon(string id) => Find(_weapons, id);
        public ImplementDefinition TryImplement(string id) => Find(_implements, id);
        public GearDefinition TryGear(string id) => Find(_gear, id);
        public DeityDefinition TryDeity(string id) => Find(_deities, id);
        public SkillDefinition TrySkill(string id) => Find(_skills, id);

        private static T Find<T>(Dictionary<string, T> map, string id) where T : class =>
            id != null && map.TryGetValue(id, out var v) ? v : null;
        public MapDefinition Map(string id) => Get(_maps, id, "map");
        public EncounterDefinition Encounter(string id) => Get(_encounters, id, "encounter");
        public Exploration.LevelDefinition Level(string id) => Get(_levels, id, "level");
        public IEnumerable<Exploration.LevelDefinition> Levels => _levels.Values;
        public IEnumerable<ClassDefinition> Classes => _classes.Values;
        public IEnumerable<CharacterBuild> Heroes => _heroes.Values;
        public IEnumerable<MapDefinition> Maps => _maps.Values;
        public IEnumerable<EncounterDefinition> Encounters => _encounters.Values;

        /// <summary>
        /// Checks references between entries (a hero's class and powers, an encounter's map and creatures). Call it
        /// after every file has been added; the loader does.
        /// </summary>
        public void CheckReferences()
        {
            foreach (var r in Races)
            {
                string w = $"race {r.Id}";
                foreach (var p in r.Powers.Concat(r.Options.Where(o => o.Power != null).Select(o => o.Power)).Where(p => !_powers.ContainsKey(p)))
                    _errors.Add($"{w}: unknown power '{p}'");
                foreach (var k in r.SkillBonuses.Keys.Where(k => !_skills.ContainsKey(k))) _errors.Add($"{w}: unknown skill '{k}'");
                foreach (var x in r.WeaponProficiencies.Where(x => !_weapons.ContainsKey(x))) _errors.Add($"{w}: unknown weapon '{x}'");
            }
            foreach (var c in Classes)
            {
                string w = $"class {c.Id}";
                var powers = c.FeaturePowers.Concat(c.FeatureChoices.SelectMany(fc => fc.Options).SelectMany(o => o.Powers));
                foreach (var p in powers.Where(p => !_powers.ContainsKey(p))) _errors.Add($"{w}: unknown power '{p}'");
                var feats = c.BonusFeats.Concat(c.FeatureChoices.SelectMany(fc => fc.Options).SelectMany(o => o.BonusFeats));
                foreach (var f in feats.Where(f => !_feats.ContainsKey(f))) _errors.Add($"{w}: unknown feat '{f}'");
                var skills = c.ClassSkills.Concat(c.FixedSkills).Concat(c.SkillChoiceGroups.SelectMany(g => g));
                foreach (var k in skills.Where(k => !_skills.ContainsKey(k))) _errors.Add($"{w}: unknown skill '{k}'");
                foreach (var i in c.Implements.Where(i => !_implements.ContainsKey(i))) _errors.Add($"{w}: unknown implement '{i}'");
            }
            foreach (var f in Feats)
            {
                string w = $"feat {f.Id}";
                foreach (var p in f.Prerequisites.Powers.Where(p => !_powers.ContainsKey(p))) _errors.Add($"{w}: unknown power '{p}'");
                foreach (var x in f.Prerequisites.Feats.Where(x => !_feats.ContainsKey(x))) _errors.Add($"{w}: unknown feat '{x}'");
                foreach (var x in f.Prerequisites.Races.Where(x => !_races.ContainsKey(x))) _errors.Add($"{w}: unknown race '{x}'");
                foreach (var x in f.Prerequisites.Classes.Where(x => !_classes.ContainsKey(x))) _errors.Add($"{w}: unknown class '{x}'");
                if (f.GrantsPower != null && !_powers.ContainsKey(f.GrantsPower)) _errors.Add($"{w}: unknown granted power '{f.GrantsPower}'");
                if ((f.Choice == FeatChoiceKind.Multiclass) && f.Multiclass == null) _errors.Add($"{w}: a multiclass choice needs a multiclass grant");
                if ((f.Choice == FeatChoiceKind.PowerSwap) != (f.Swap != null)) _errors.Add($"{w}: a power-swap feat needs its slot and choice");
                if (f.Multiclass is MulticlassGrant grant)
                {
                    if (!_classes.ContainsKey(grant.Class ?? "")) _errors.Add($"{w}: unknown class '{grant.Class}'");
                    if (grant.Skill != null && !_skills.ContainsKey(grant.Skill)) _errors.Add($"{w}: unknown skill '{grant.Skill}'");
                    if (grant.Power != null && !_powers.ContainsKey(grant.Power)) _errors.Add($"{w}: unknown power '{grant.Power}'");
                    foreach (var i in grant.Implements.Where(i => !_implements.ContainsKey(i))) _errors.Add($"{w}: unknown implement '{i}'");
                }
                if (FeatRules.Supported(f) && f.Effects.Count == 0) _errors.Add($"{w}: a supported feat needs effects");
            }
            // The two shifter lineages are two races whose powers the corpus files under "Shifter".
            foreach (var p in Powers.Where(p => !string.IsNullOrEmpty(p.Owner)))
                if (!_classes.ContainsKey(p.Owner) && !_races.ContainsKey(p.Owner) && p.Owner != "shifter" && !PowerSelection.PhbPaths.Concat(PowerSelection.PhbDestinies).Concat(PowerSelection.Phb2Paths).Concat(PowerSelection.Phb2Destinies).Any(n => PowerImport.Slug(n) == p.Owner))
                    _errors.Add($"power {p.Id}: unknown owner '{p.Owner}'");
            foreach (var h in Heroes)
            {
                // Example heroes must be legal characters (Brief 07 §3.2).
                foreach (var problem in CharacterRules.Validate(h, this)) _errors.Add($"hero {h.Id}: {problem}");
                if (string.IsNullOrWhiteSpace(h.Design)) _errors.Add($"hero {h.Id}: needs a design note");
            }
            foreach (var e in Encounters)
            {
                string w = $"encounter {e.Id}";
                if (!_maps.TryGetValue(e.Map ?? "", out var map))
                {
                    _errors.Add($"{w}: unknown map '{e.Map}'");
                    continue;
                }
                foreach (var p in e.Heroes.Where(p => p.Id != null && !_heroes.ContainsKey(p.Id))) _errors.Add($"{w}: unknown hero '{p.Id}'");
                foreach (var p in e.Monsters.Where(p => !_monsters.ContainsKey(p.Id))) _errors.Add($"{w}: unknown monster '{p.Id}'");
                var used = new HashSet<(int, int)>();
                foreach (var p in e.Heroes.Concat(e.Monsters))
                {
                    bool inside = p.Y >= 0 && p.Y < map.Height && p.X >= 0 && p.X < map.Rows[p.Y].Length;
                    if (!inside || MapDefinition.Cell(map.Rows[p.Y][p.X]).Blocking)
                        _errors.Add($"{w}: {p.Id ?? "hero slot"} at ({p.X},{p.Y}) is off the map or in a wall");
                    else if (!used.Add((p.X, p.Y)))
                        _errors.Add($"{w}: two creatures at ({p.X},{p.Y})");
                }
                if (string.IsNullOrWhiteSpace(e.Design)) _errors.Add($"{w}: needs a design note");
            }
            foreach (var i in Items)
            {
                string w = $"item {i.Id}";
                if (i.Power != null && !_powers.ContainsKey(i.Power)) _errors.Add($"{w}: unknown power '{i.Power}'");
                if (i.Category == ItemCategory.Implement && !_implements.ContainsKey(i.Implement ?? "")) _errors.Add($"{w}: unknown implement '{i.Implement}'");
                foreach (var k in i.Skills.Where(k => !_skills.ContainsKey(k))) _errors.Add($"{w}: unknown skill '{k}'");
                if (i.Level < 1 || i.Level > 10 || i.MaxLevel > 10) _errors.Add($"{w}: levels must be 1 to 10");
            }
            foreach (var l in Levels) _errors.AddRange(Exploration.LevelChecks.Problems(l, this));
            // Monster attacks that expose their target to a disease name one in the content.
            foreach (var m in Monsters)
            foreach (var p in m.Powers)
            foreach (var step in AllSteps(p.BeforeAttack.Concat(p.Hit).Concat(p.Miss).Concat(p.Effect).Concat(p.ByHits.SelectMany(b => b.Steps))))
            {
                if (step.Kind != StepKind.Disease) continue;
                if (step.Disease != null && _diseases.TryGetValue(step.Disease, out var d)) step.DiseaseDefinition = d;
                else _errors.Add($"monster {m.Id} power {p.Id}: unknown disease '{step.Disease}'");
            }
        }

        private static IEnumerable<EffectStep> AllSteps(IEnumerable<EffectStep> steps)
        {
            foreach (var s in steps)
            {
                yield return s;
                foreach (var x in AllSteps(s.Steps.Concat(s.Otherwise).Concat(s.Options))) yield return x;
            }
        }

        /// <summary>Every entry with a source citation, for the citation check.</summary>
        public IEnumerable<(string what, SourceRef source)> Citations()
        {
            if (Advancement != null)
            {
                yield return ("advancement", Advancement.Source);
                foreach (var s in Advancement.SuggestedFeats) yield return ($"suggested feats {s.Class}", s.Source);
            }
            foreach (var w in Weapons) yield return ($"weapon {w.Id}", w.Source);
            foreach (var a in Armor) yield return ($"armor {a.Id}", a.Source);
            foreach (var s in Shields) yield return ($"shield {s.Id}", s.Source);
            foreach (var i in Implements) yield return ($"implement {i.Id}", i.Source);
            foreach (var g in Gear) yield return ($"gear {g.Id}", g.Source);
            foreach (var p in Powers) yield return ($"power {p.Id}", p.Source);
            foreach (var c in Classes) yield return ($"class {c.Id}", c.Source);
            foreach (var r in Races) yield return ($"race {r.Id}", r.Source);
            foreach (var b in Backgrounds) yield return ($"background {b.Id}", b.Source);
            foreach (var f in Feats) yield return ($"feat {f.Id}", f.Source);
            foreach (var k in Skills) yield return ($"skill {k.Id}", k.Source);
            foreach (var d in Deities) yield return ($"deity {d.Id}", d.Source);
            foreach (var i in Items) yield return ($"item {i.Id}", i.Source);
            foreach (var i in Implements.Where(i => i.PriceSource != null)) yield return ($"implement {i.Id} price", i.PriceSource);
            foreach (var g in Gear.Where(g => g.PriceSource != null)) yield return ($"gear {g.Id} price", g.PriceSource);
            foreach (var d in Diseases) yield return ($"disease {d.Id}", d.Source);
            foreach (var r in Rituals) yield return ($"ritual {r.Id}", r.Source);
            foreach (var m in Monsters)
            {
                yield return ($"monster {m.Id}", m.Source);
                foreach (var p in m.Powers) yield return ($"monster {m.Id} power {p.Id}", p.Source ?? m.Source);
            }
        }

        /// <summary>Records a problem found outside <see cref="Add"/> (for example a file that isn't valid JSON).</summary>
        public void AddError(string error) => _errors.Add(error);

        public void Add(ContentFile file, string fileName)
        {
            if (file == null) throw new ArgumentNullException(nameof(file));
            string where = fileName ?? "(content)";
            if (file.Advancement != null)
            {
                if (Advancement != null) _errors.Add($"{where}: a second advancement table");
                else CheckAdvancement(Advancement = file.Advancement, where);
            }
            foreach (var w in file.Weapons ?? new List<WeaponDefinition>())
            {
                if (Put(_weapons, w.Id, w, where, "weapon")) CheckWeapon(w, where);
            }
            foreach (var a in file.Armor ?? new List<ArmorDefinition>())
                if (Put(_armor, a.Id, a, where, "armor")) RequireSource(a.Source, $"armor {a.Id}", where);
            foreach (var s in file.Shields ?? new List<ShieldDefinition>())
                if (Put(_shields, s.Id, s, where, "shield")) RequireSource(s.Source, $"shield {s.Id}", where);
            foreach (var i in file.Implements ?? new List<ImplementDefinition>())
                if (Put(_implements, i.Id, i, where, "implement")) RequireSource(i.Source, $"implement {i.Id}", where);
            foreach (var i in file.Items ?? new List<MagicItemDefinition>())
                if (Put(_items, i.Id, i, where, "item")) RequireSource(i.Source, $"item {i.Id}", where);
            foreach (var g in file.Gear ?? new List<GearDefinition>())
                if (Put(_gear, g.Id, g, where, "gear")) RequireSource(g.Source, $"gear {g.Id}", where);
            foreach (var p in file.Powers ?? new List<PowerDefinition>())
                if (Put(_powers, p.Id, p, where, "power")) CheckPower(p, $"power {p.Id}", where, requireSource: true);
            foreach (var r in file.Rituals ?? new List<RitualDefinition>())
                if (Put(_rituals, r.Id, r, where, "ritual"))
                {
                    RequireSource(r.Source, $"ritual {r.Id}", where);
                    if (r.Level < 1 || r.Minutes < 1 || r.PriceGp < 0 || r.ComponentGp < 0 || r.KeySkills.Count == 0)
                        _errors.Add($"{where}: ritual {r.Id}: needs a level, a time, costs and a key skill");
                }
            foreach (var d in file.Diseases ?? new List<DiseaseDefinition>())
                if (Put(_diseases, d.Id, d, where, "disease")) CheckDisease(d, where);
            foreach (var m in file.Monsters ?? new List<MonsterDefinition>())
                if (Put(_monsters, m.Id, m, where, "monster")) CheckMonster(m, where);
            foreach (var c in file.Classes ?? new List<ClassDefinition>())
                if (Put(_classes, c.Id, c, where, "class")) RequireSource(c.Source, $"class {c.Id}", where);
            foreach (var h in file.Heroes ?? new List<CharacterBuild>())
                Put(_heroes, h.Id, h, where, "hero");
            foreach (var r in file.Races ?? new List<RaceDefinition>())
                if (Put(_races, r.Id, r, where, "race")) RequireSource(r.Source, $"race {r.Id}", where);
            foreach (var b in file.Backgrounds ?? new List<BackgroundDefinition>())
                if (Put(_backgrounds, b.Id, b, where, "background")) RequireSource(b.Source, $"background {b.Id}", where);
            foreach (var p in file.ParagonPaths ?? new List<ParagonPathDefinition>())
                if (Put(_paragonPaths, p.Id, p, where, "paragon path")) RequireSource(p.Source, $"paragon path {p.Id}", where);
            foreach (var p in file.EpicDestinies ?? new List<EpicDestinyDefinition>())
                if (Put(_epicDestinies, p.Id, p, where, "epic destiny")) RequireSource(p.Source, $"epic destiny {p.Id}", where);
            foreach (var f in file.Feats ?? new List<FeatDefinition>())
                if (Put(_feats, f.Id, f, where, "feat")) RequireSource(f.Source, $"feat {f.Id}", where);
            foreach (var k in file.Skills ?? new List<SkillDefinition>())
                if (Put(_skills, k.Id, k, where, "skill")) RequireSource(k.Source, $"skill {k.Id}", where);
            foreach (var d in file.Deities ?? new List<DeityDefinition>())
                if (Put(_deities, d.Id, d, where, "deity")) RequireSource(d.Source, $"deity {d.Id}", where);
            foreach (var m in file.Maps ?? new List<MapDefinition>())
            {
                if (!Put(_maps, m.Id, m, where, "map")) continue;
                if (m.Rows.Count == 0) _errors.Add($"{where}: map {m.Id} has no rows");
                foreach (var ch in m.Rows.SelectMany(r => r).Distinct().Where(ch => !MapDefinition.KnownSymbol(ch)))
                    _errors.Add($"{where}: map {m.Id} uses unknown symbol '{ch}'");
                if (string.IsNullOrWhiteSpace(m.Design)) _errors.Add($"{where}: map {m.Id} needs a design note");
            }
            foreach (var e in file.Encounters ?? new List<EncounterDefinition>())
                Put(_encounters, e.Id, e, where, "encounter");
            foreach (var l in file.Levels ?? new List<Exploration.LevelDefinition>())
                if (Put(_levels, l.Id, l, where, "level") && string.IsNullOrWhiteSpace(l.Design))
                    _errors.Add($"{where}: level {l.Id} needs a design note");
        }

        private bool Put<T>(Dictionary<string, T> map, string id, T value, string where, string kind)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                _errors.Add($"{where}: a {kind} has no id");
                return false;
            }
            if (map.ContainsKey(id))
            {
                _errors.Add($"{where}: duplicate {kind} id '{id}'");
                return false;
            }
            map[id] = value;
            return true;
        }

        private static T Get<T>(Dictionary<string, T> map, string id, string kind) =>
            map.TryGetValue(id, out var v) ? v : throw new KeyNotFoundException($"No {kind} with id '{id}'.");

        private void RequireSource(SourceRef s, string what, string where)
        {
            if (s == null || string.IsNullOrWhiteSpace(s.File) || string.IsNullOrWhiteSpace(s.Heading))
                _errors.Add($"{where}: {what} has no source citation");
        }

        private void CheckAdvancement(AdvancementDefinition a, string where)
        {
            RequireSource(a.Source, "advancement", where);
            if (a.Experience.Count < a.OpenLevel || a.OpenLevel < 1) _errors.Add($"{where}: the XP table doesn't reach level {a.OpenLevel}");
            for (int i = 1; i < a.Experience.Count; i++)
                if (a.Experience[i] <= a.Experience[i - 1]) _errors.Add($"{where}: XP for level {i + 1} must be above level {i}");
        }

        private void CheckWeapon(WeaponDefinition w, string where)
        {
            RequireSource(w.Source, $"weapon {w.Id}", where);
            if (!Rules.DiceExpression.TryParse(w.Damage ?? "", out _))
                _errors.Add($"{where}: weapon {w.Id} damage '{w.Damage}' isn't a dice expression");
            if ((w.NormalRange == null) != (w.LongRange == null))
                _errors.Add($"{where}: weapon {w.Id} needs both normal and long range, or neither");
        }

        /// <summary>Immunities that aren't damage types (02 §7 "Immunity"; 02b "immune"), plus disease.</summary>
        private static readonly HashSet<string> ImmunityKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "charm", "disease", "fear", "illusion", "poison", "sleep" };

        private void CheckDisease(DiseaseDefinition d, string where)
        {
            string w = $"{where}: disease {d.Id}";
            RequireSource(d.Source, $"disease {d.Id}", where);
            if (d.Stages.Count == 0) _errors.Add($"{w}: needs stages");
            if (d.StartStage < 1 || d.StartStage > d.FinalStage) _errors.Add($"{w}: start stage out of range");
            for (int i = 1; i <= d.FinalStage; i++)
                if (d.Stage(i) == null) _errors.Add($"{w}: no stage {i}");
            if (d.ImproveDc <= d.MaintainDc) _errors.Add($"{w}: the improve DC must be above the maintain DC");
        }

        private void CheckMonster(MonsterDefinition m, string where)
        {
            string what = $"monster {m.Id}";
            RequireSource(m.Source, what, where);
            if (m.MathEra != UpdatedMathEra)
                _errors.Add($"{where}: {what} is '{m.MathEra}'; only {UpdatedMathEra} monsters are loaded (Brief 05 D5)");
            if (m.Level < 1) _errors.Add($"{where}: {what} has no level");
            if (m.HitPoints < 1) _errors.Add($"{where}: {what} has no hit points");
            if (m.Speed < 1) _errors.Add($"{where}: {what} has no speed");
            if (m.Defenses == null || m.Defenses.AC < 1) _errors.Add($"{where}: {what} has no defenses");
            foreach (var kv in (m.Resist ?? new Dictionary<string, int>()).Concat(m.Vulnerable ?? new Dictionary<string, int>()))
                if (!MonsterFactory.TryDamageType(kv.Key, out _) || kv.Value < 1)
                    _errors.Add($"{where}: {what} resistance or vulnerability '{kv.Key} {kv.Value}' isn't a damage type and amount");
            foreach (var i in m.Immune ?? new List<string>())
                if (!MonsterFactory.TryDamageType(i, out _) && !ImmunityKeywords.Contains(i))
                    _errors.Add($"{where}: {what} immunity '{i}' isn't a damage type or an immunity keyword");
            foreach (var t in m.Traits ?? new List<MonsterTrait>())
                if (string.IsNullOrWhiteSpace(t.Name) || string.IsNullOrWhiteSpace(t.Text))
                    _errors.Add($"{where}: {what} has a trait without a name or text");
            var ids = new HashSet<string>();
            foreach (var p in m.Powers ?? new List<PowerDefinition>())
            {
                if (!ids.Add(p.Id ?? "")) _errors.Add($"{where}: {what} has two powers with id '{p.Id}'");
                CheckPower(p, $"{what} power {p.Id}", where, requireSource: false);
                if (p.Attack != null && p.Attack.Bonus == null)
                    _errors.Add($"{where}: {what} power {p.Id} needs its printed attack bonus (Brief 05 D6)");
            }
        }

        private void CheckPower(PowerDefinition p, string what, string where, bool requireSource)
        {
            if (string.IsNullOrWhiteSpace(p.Id)) _errors.Add($"{where}: {what} has no id");
            if (string.IsNullOrWhiteSpace(p.Name)) _errors.Add($"{where}: {what} has no name");
            if (requireSource) RequireSource(p.Source, what, where);
            if (p.Usage == PowerUsage.RechargeDice && (p.RechargeOn == null || p.RechargeOn.Count == 0))
                _errors.Add($"{where}: {what} is a recharge power without die results");
            if (p.IsTriggered && p.Trigger == TriggerKind.None && p.Unsupported == null)
                _errors.Add($"{where}: {what} is a triggered power without a trigger");
            if (p.Range == null) _errors.Add($"{where}: {what} has no range");
            if (p.Attack != null && p.Attack.Bonus == null && p.Attack.Ability == null && p.Attack.AbilityOptions.Count == 0 && p.Unsupported == null)
                _errors.Add($"{where}: {what} attack needs a bonus or an ability");
            if (p.Attack == null && (p.Hit.Count > 0 || p.Miss.Count > 0))
                _errors.Add($"{where}: {what} has Hit or Miss lines but no attack");
            foreach (var s in p.ByHits.SelectMany(b => b.Steps)) CheckStep(s, what + " by hits", where, inMiss: false);
            if (p.Attack == null && p.Effect.Count == 0 && p.Maneuver == null && p.Unsupported == null)
                _errors.Add($"{where}: {what} does nothing");
            foreach (var s in p.Hit) CheckStep(s, what + " hit", where, inMiss: false);
            foreach (var s in p.Miss) CheckStep(s, what + " miss", where, inMiss: true);
            foreach (var s in p.Effect) CheckStep(s, what + " effect", where, inMiss: false);
            bool makesSecondary = p.Hit.Concat(p.Miss).Concat(p.Effect).Any(s => s.Kind == StepKind.SecondaryAttack);
            if (makesSecondary && p.Secondary?.Attack == null && p.Unsupported == null)
                _errors.Add($"{where}: {what} makes a secondary attack it doesn't define");
            if (p.Secondary != null)
            {
                foreach (var s in p.Secondary.Hit) CheckStep(s, what + " secondary hit", where, inMiss: false);
                foreach (var s in p.Secondary.Miss) CheckStep(s, what + " secondary miss", where, inMiss: true);
                foreach (var s in p.Secondary.Effect) CheckStep(s, what + " secondary effect", where, inMiss: false);
            }
        }

        private void CheckStep(EffectStep s, string what, string where, bool inMiss)
        {
            if (s == null)
            {
                _errors.Add($"{where}: {what} has an empty step");
                return;
            }
            switch (s.Kind)
            {
                case StepKind.Damage:
                    if (string.IsNullOrEmpty(s.Dice) && s.WeaponDice == 0 && s.Flat == 0 && s.Ability == null && s.AbilityOptions.Count == 0)
                        _errors.Add($"{where}: {what} damage step deals nothing");
                    if (!string.IsNullOrEmpty(s.Dice) && !Rules.DiceExpression.TryParse(s.Dice, out _))
                        _errors.Add($"{where}: {what} dice '{s.Dice}' isn't a dice expression");
                    break;
                case StepKind.HalfDamage:
                    if (!inMiss) _errors.Add($"{where}: {what} half damage belongs on a Miss line");
                    break;
                case StepKind.OngoingDamage:
                    if (s.Amount < 1) _errors.Add($"{where}: {what} ongoing damage needs an amount");
                    break;
                case StepKind.Condition:
                    if ((s.Conditions == null || s.Conditions.Count == 0) && !s.CombatAdvantageToUser && !s.InvisibleToTarget
                        && !s.GrantsCombatAdvantage && s.AttackVulnerability == 0 && s.HealingPowerBonus == 0 && s.DefensePenalty == 0 && s.SustainDamage == 0) _errors.Add($"{where}: {what} names no condition");
                    if (s.OnFirstFailedSave.Count > 0 && s.Duration != DurationKind.SaveEnds)
                        _errors.Add($"{where}: {what} changes on a failed save but isn't save ends");
                    break;
                case StepKind.SpendHealingSurge:
                    if (!string.IsNullOrEmpty(s.Dice) && !Rules.DiceExpression.TryParse(s.Dice, out _))
                        _errors.Add($"{where}: {what} dice '{s.Dice}' isn't a dice expression");
                    break;
                case StepKind.AttackModifier:
                case StepKind.DefenseModifier:
                case StepKind.DamageModifier:
                case StepKind.TemporaryHitPoints:
                    if (s.Amount == 0 && s.Ability == null && s.Rider == null && !s.PlusSurgeValue) _errors.Add($"{where}: {what} needs an amount");
                    break;
                case StepKind.Push:
                case StepKind.Pull:
                case StepKind.Slide:
                case StepKind.Shift:
                    if (s.Distance < 1 && !s.IntoVacatedSquare && s.DistanceAbility == null && s.SpeedTimes < 1 && s.Rider == null) _errors.Add($"{where}: {what} needs a distance");
                    break;
                case StepKind.RollTable:
                    if (s.Die < 2 || s.Entries == null || s.Entries.Count == 0)
                    {
                        _errors.Add($"{where}: {what} roll table needs a die and entries");
                        break;
                    }
                    for (int r = 1; r <= s.Die; r++)
                        if (s.Entries.Count(e => r >= e.Min && r <= e.Max) != 1)
                            _errors.Add($"{where}: {what} roll table result {r} matches {s.Entries.Count(e => r >= e.Min && r <= e.Max)} entries");
                    foreach (var e in s.Entries)
                    foreach (var inner in e.Steps)
                        CheckStep(inner, what + " table", where, inMiss);
                    break;
                case StepKind.Conditional:
                    if (s.When == null) _errors.Add($"{where}: {what} conditional has no condition");
                    foreach (var inner in s.Steps.Concat(s.Otherwise)) CheckStep(inner, what + " conditional", where, inMiss);
                    break;
            }
        }
    }
}
