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
        private readonly Dictionary<string, PowerDefinition> _powers = new Dictionary<string, PowerDefinition>();
        private readonly Dictionary<string, MonsterDefinition> _monsters = new Dictionary<string, MonsterDefinition>();
        private readonly Dictionary<string, ClassDefinition> _classes = new Dictionary<string, ClassDefinition>();
        private readonly Dictionary<string, HeroDefinition> _heroes = new Dictionary<string, HeroDefinition>();
        private readonly Dictionary<string, MapDefinition> _maps = new Dictionary<string, MapDefinition>();
        private readonly Dictionary<string, EncounterDefinition> _encounters = new Dictionary<string, EncounterDefinition>();
        private readonly List<string> _errors = new List<string>();

        public IReadOnlyList<string> Errors => _errors;
        public IEnumerable<WeaponDefinition> Weapons => _weapons.Values;
        public IEnumerable<ArmorDefinition> Armor => _armor.Values;
        public IEnumerable<ShieldDefinition> Shields => _shields.Values;
        public IEnumerable<ImplementDefinition> Implements => _implements.Values;
        /// <summary>Stand-alone powers (class powers). Monster powers live on their monster.</summary>
        public IEnumerable<PowerDefinition> Powers => _powers.Values;
        public IEnumerable<MonsterDefinition> Monsters => _monsters.Values;

        public WeaponDefinition Weapon(string id) => Get(_weapons, id, "weapon");
        public ArmorDefinition ArmorById(string id) => Get(_armor, id, "armor");
        public ShieldDefinition Shield(string id) => Get(_shields, id, "shield");
        public ImplementDefinition Implement(string id) => Get(_implements, id, "implement");
        public PowerDefinition Power(string id) => Get(_powers, id, "power");
        public MonsterDefinition Monster(string id) => Get(_monsters, id, "monster");
        public ClassDefinition Class(string id) => Get(_classes, id, "class");
        public HeroDefinition Hero(string id) => Get(_heroes, id, "hero");
        public MapDefinition Map(string id) => Get(_maps, id, "map");
        public EncounterDefinition Encounter(string id) => Get(_encounters, id, "encounter");
        public IEnumerable<ClassDefinition> Classes => _classes.Values;
        public IEnumerable<HeroDefinition> Heroes => _heroes.Values;
        public IEnumerable<MapDefinition> Maps => _maps.Values;
        public IEnumerable<EncounterDefinition> Encounters => _encounters.Values;

        /// <summary>
        /// Checks references between entries (a hero's class and powers, an encounter's map and creatures). Call it
        /// after every file has been added; the loader does.
        /// </summary>
        public void CheckReferences()
        {
            foreach (var h in Heroes)
            {
                string w = $"hero {h.Id}";
                if (!_classes.ContainsKey(h.Class ?? "")) _errors.Add($"{w}: unknown class '{h.Class}'");
                if (h.Weapon != null && !_weapons.ContainsKey(h.Weapon)) _errors.Add($"{w}: unknown weapon '{h.Weapon}'");
                if (h.Armor != null && !_armor.ContainsKey(h.Armor)) _errors.Add($"{w}: unknown armor '{h.Armor}'");
                if (h.Shield != null && !_shields.ContainsKey(h.Shield)) _errors.Add($"{w}: unknown shield '{h.Shield}'");
                foreach (var p in h.Powers.Where(p => !_powers.ContainsKey(p))) _errors.Add($"{w}: unknown power '{p}'");
                if (h.BaseSpeed <= 0) _errors.Add($"{w}: no base speed");
                if (string.IsNullOrWhiteSpace(h.Design)) _errors.Add($"{w}: needs a design note");
            }
            foreach (var e in Encounters)
            {
                string w = $"encounter {e.Id}";
                if (!_maps.TryGetValue(e.Map ?? "", out var map))
                {
                    _errors.Add($"{w}: unknown map '{e.Map}'");
                    continue;
                }
                foreach (var p in e.Heroes.Where(p => !_heroes.ContainsKey(p.Id))) _errors.Add($"{w}: unknown hero '{p.Id}'");
                foreach (var p in e.Monsters.Where(p => !_monsters.ContainsKey(p.Id))) _errors.Add($"{w}: unknown monster '{p.Id}'");
                var used = new HashSet<(int, int)>();
                foreach (var p in e.Heroes.Concat(e.Monsters))
                {
                    bool inside = p.Y >= 0 && p.Y < map.Height && p.X >= 0 && p.X < map.Rows[p.Y].Length;
                    if (!inside || MapDefinition.Cell(map.Rows[p.Y][p.X]).Blocking)
                        _errors.Add($"{w}: {p.Id} at ({p.X},{p.Y}) is off the map or in a wall");
                    else if (!used.Add((p.X, p.Y)))
                        _errors.Add($"{w}: two creatures at ({p.X},{p.Y})");
                }
                if (string.IsNullOrWhiteSpace(e.Design)) _errors.Add($"{w}: needs a design note");
            }
        }

        /// <summary>Every entry with a source citation, for the citation check.</summary>
        public IEnumerable<(string what, SourceRef source)> Citations()
        {
            foreach (var w in Weapons) yield return ($"weapon {w.Id}", w.Source);
            foreach (var a in Armor) yield return ($"armor {a.Id}", a.Source);
            foreach (var s in Shields) yield return ($"shield {s.Id}", s.Source);
            foreach (var i in Implements) yield return ($"implement {i.Id}", i.Source);
            foreach (var p in Powers) yield return ($"power {p.Id}", p.Source);
            foreach (var c in Classes) yield return ($"class {c.Id}", c.Source);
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
            foreach (var p in file.Powers ?? new List<PowerDefinition>())
                if (Put(_powers, p.Id, p, where, "power")) CheckPower(p, $"power {p.Id}", where, requireSource: true);
            foreach (var m in file.Monsters ?? new List<MonsterDefinition>())
                if (Put(_monsters, m.Id, m, where, "monster")) CheckMonster(m, where);
            foreach (var c in file.Classes ?? new List<ClassDefinition>())
                if (Put(_classes, c.Id, c, where, "class")) RequireSource(c.Source, $"class {c.Id}", where);
            foreach (var h in file.Heroes ?? new List<HeroDefinition>())
                Put(_heroes, h.Id, h, where, "hero");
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

        private void CheckWeapon(WeaponDefinition w, string where)
        {
            RequireSource(w.Source, $"weapon {w.Id}", where);
            if (!Rules.DiceExpression.TryParse(w.Damage ?? "", out _))
                _errors.Add($"{where}: weapon {w.Id} damage '{w.Damage}' isn't a dice expression");
            if ((w.NormalRange == null) != (w.LongRange == null))
                _errors.Add($"{where}: weapon {w.Id} needs both normal and long range, or neither");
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
            if (p.IsTriggered && p.Trigger == TriggerKind.None)
                _errors.Add($"{where}: {what} is a triggered power without a trigger");
            if (p.Range == null) _errors.Add($"{where}: {what} has no range");
            if (p.Attack != null && p.Attack.Bonus == null && p.Attack.Ability == null)
                _errors.Add($"{where}: {what} attack needs a bonus or an ability");
            if (p.Attack == null && (p.Hit.Count > 0 || p.Miss.Count > 0))
                _errors.Add($"{where}: {what} has Hit or Miss lines but no attack");
            if (p.Attack == null && p.Effect.Count == 0)
                _errors.Add($"{where}: {what} does nothing");
            foreach (var s in p.Hit) CheckStep(s, what + " hit", where, inMiss: false);
            foreach (var s in p.Miss) CheckStep(s, what + " miss", where, inMiss: true);
            foreach (var s in p.Effect) CheckStep(s, what + " effect", where, inMiss: false);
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
                    if (string.IsNullOrEmpty(s.Dice) && s.WeaponDice == 0 && s.Flat == 0 && s.Ability == null)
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
                    if (s.Conditions == null || s.Conditions.Count == 0) _errors.Add($"{where}: {what} names no condition");
                    break;
                case StepKind.AttackModifier:
                case StepKind.DefenseModifier:
                case StepKind.TemporaryHitPoints:
                    if (s.Amount == 0) _errors.Add($"{where}: {what} needs an amount");
                    break;
                case StepKind.Push:
                case StepKind.Pull:
                case StepKind.Slide:
                case StepKind.Shift:
                    if (s.Distance < 1 && !s.IntoVacatedSquare) _errors.Add($"{where}: {what} needs a distance");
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
