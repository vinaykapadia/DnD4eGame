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
            foreach (var p in m.Powers)
            {
                c.PowerDefinitions.Add(p);
                c.Powers.Register(p.Id, p.Usage, p.RechargeOn.ToArray());
                if (p.UsesPerEncounter > 0) c.Powers.SetUsesPerEncounter(p.Id, p.UsesPerEncounter);
            }
            return c;
        }
    }
}
