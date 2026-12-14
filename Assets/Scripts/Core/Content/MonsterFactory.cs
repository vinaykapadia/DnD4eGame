using System;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Builds a <see cref="Combatant"/> from a monster stat block, using the printed numbers (Brief 05 §4 D6).
    /// Monsters of the same stat block share an initiative group (Brief 03 §4 D2).
    /// </summary>
    public static class MonsterFactory
    {
        public static Combatant Create(MonsterDefinition m, string instanceId, string side = "monsters")
        {
            if (m == null) throw new ArgumentNullException(nameof(m));
            var c = new Combatant(instanceId ?? m.Id, new HitPoints(m.HitPoints, isAdventurer: false), m.Minion)
            {
                Side = side,
                GroupKey = m.Id,
                DefinitionId = m.Id,
                Level = m.Level,
                Role = m.Role ?? "",
                InitiativeModifier = m.Initiative,
                DexterityScore = m.AbilityScores.TryGetValue(Ability.Dexterity, out var dex) ? dex : 10,
                Size = m.Size,
                Speed = m.Speed,
                Reach = Math.Max(1, m.Reach),
                BaseDefenses = new DefenseValues
                {
                    AC = m.Defenses.AC,
                    Fortitude = m.Defenses.Fortitude,
                    Reflex = m.Defenses.Reflex,
                    Will = m.Defenses.Will,
                },
            };
            foreach (var kv in m.AbilityScores) c.AbilityScores[kv.Key] = kv.Value;
            foreach (var k in new[] { m.Origin, m.Type }.Concat(m.Keywords).Where(k => !string.IsNullOrWhiteSpace(k))) c.Keywords.Add(k.Trim());
            // Resist, Vulnerable and Immune lines (02 §7 "Damage (RC pp. 222–226)", "Immunity"). Keyword immunities other
            // than damage types (disease, charm, fear...) have nothing to act on yet: no diseases, and the heroes' powers
            // with those keywords aren't used against monsters with such immunities so far.
            foreach (var kv in m.Resist) c.Traits.Resist(DamageTypeOf(kv.Key), kv.Value);
            foreach (var kv in m.Vulnerable) c.Traits.Vulnerable(DamageTypeOf(kv.Key), kv.Value);
            foreach (var i in m.Immune)
                if (TryDamageType(i, out var t)) c.Traits.Immune(t);
            foreach (var t in m.Traits)
            {
                if (t.Kind == MonsterTraitKind.ThreateningReach) c.ThreateningReach = true;
                if (t.Kind == MonsterTraitKind.MobRule) c.MobRule = new MobRule { Within = t.Within, Others = t.Count, Bonus = t.Amount };
            }
            foreach (var p in m.Powers)
            {
                c.PowerDefinitions.Add(p);
                c.Powers.Register(p.Id, p.Usage, p.RechargeOn.ToArray());
                if (p.UsesPerEncounter > 0) c.Powers.SetUsesPerEncounter(p.Id, p.UsesPerEncounter);
            }
            return c;
        }

        /// <summary>A single damage type by name ("necrotic", "Radiant").</summary>
        public static bool TryDamageType(string name, out DamageTypes type) =>
            Enum.TryParse(name?.Trim(), ignoreCase: true, out type) && type.IsSingle();

        private static DamageTypes DamageTypeOf(string name) =>
            TryDamageType(name, out var t) ? t : throw new ArgumentException($"Not a damage type: '{name}'");
    }
}
