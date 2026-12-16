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
            // than damage types (disease, charm, fear...) are kept as keywords; only disease acts on them so far.
            foreach (var kv in m.Resist) c.Traits.Resist(DamageTypeOf(kv.Key), kv.Value);
            foreach (var kv in m.Vulnerable) c.Traits.Vulnerable(DamageTypeOf(kv.Key), kv.Value);
            foreach (var i in m.Immune)
                if (TryDamageType(i, out var t)) c.Traits.Immune(t);
                else c.ImmuneKeywords.Add(i.Trim());
            // Skills for escaping, hiding and finding the hidden: as listed, otherwise the ability modifier + one-half level
            // (01 §3 "Skill Check Modifier (RC pp. 123–125)"); Perception is always listed.
            c.SkillModifiers["Perception"] = m.Perception;
            foreach (var (skill, ability) in new[] { ("Acrobatics", Ability.Dexterity), ("Athletics", Ability.Strength), ("Stealth", Ability.Dexterity) })
                c.SkillModifiers[skill] = m.Skills.TryGetValue(skill, out var listed) ? listed
                    : Rules.RulesMath.AbilityModifier(m.AbilityScores.TryGetValue(ability, out var score) ? score : 10) + m.Level / 2;
            foreach (var p in m.Powers.Where(p => p.Trigger == TriggerKind.ReducedToZeroNotByCrit))
            {
                c.SurvivePowerId = p.Id;
                c.SurviveOn = p.Effect.FirstOrDefault(st => st.Kind == StepKind.SurviveOnRoll)?.Amount ?? 21;
            }
            // Senses (01 "Vision and Light"): darkvision sees in darkness, low-light vision in dim light.
            if (m.Senses.Any(s => s.IndexOf("darkvision", StringComparison.OrdinalIgnoreCase) >= 0)) c.Vision = Vision.Darkvision;
            else if (m.Senses.Any(s => s.IndexOf("low-light", StringComparison.OrdinalIgnoreCase) >= 0)) c.Vision = Vision.LowLight;
            foreach (var t in m.Traits)
            {
                if (t.Kind == MonsterTraitKind.CriticalHitKills) c.CriticalHitKills = true;
                if (t.Kind == MonsterTraitKind.Sniper) c.Sniper = true;
                if (t.Kind == MonsterTraitKind.BeastHitTemporaryHitPoints) c.ExhortationTemporaryHitPoints = t.Amount;
                if (t.Kind == MonsterTraitKind.ThreateningReach) c.ThreateningReach = true;
                if (t.Kind == MonsterTraitKind.Bushwhack) c.BushwhackBonus = t.Amount;
                if (t.Kind == MonsterTraitKind.PackHarrier) c.PackHarrier = true;
                if (t.Kind == MonsterTraitKind.Ambusher) c.Ambusher = true;
                if (t.Kind == MonsterTraitKind.Devour) c.DevourDamage = DnD4e.Core.Rules.DiceExpression.Parse(t.Dice);
                if (t.Kind == MonsterTraitKind.RechargeWhenFirstBloodied) c.RechargeWhenFirstBloodied = t.PowerId;
                if (t.Kind == MonsterTraitKind.ArchersMobility) c.ArchersMobility = t.Amount;
                if (t.Kind == MonsterTraitKind.SavageDemise) c.SavageDemise = true;
                if (t.Kind == MonsterTraitKind.WildStep) c.WildStep = true;
                if (t.Kind == MonsterTraitKind.WeakenedParalysis) c.WeakenedParalysis = true;
                if (t.Kind == MonsterTraitKind.ReactiveSave) c.ReactiveSave = true;
                if (t.Kind == MonsterTraitKind.ChargeSpeed) c.ChargeSpeedBonus = t.Amount;
                if (t.Kind == MonsterTraitKind.BloodiedAccuracy) c.BloodiedAttackBonus = t.Amount;
                if (t.Kind == MonsterTraitKind.Regeneration)
                {
                    c.RegenerationTrait = t.Amount;
                    c.RegenerationStoppedBy = TypesOf(t.Types);
                }
                if (t.Kind == MonsterTraitKind.ReviveAfterDeath)
                {
                    c.ReviveHitPoints = t.Amount;
                    c.ReviveBlockedBy = TypesOf(t.Types);
                }
                if (t.Kind == MonsterTraitKind.AttackPenaltyAura) { c.AttackPenaltyAura = t.Amount; c.AttackPenaltyAuraRadius = Math.Max(1, t.Within); }
                if (t.Kind == MonsterTraitKind.AllyAcAura) { c.AllyAcAura = t.Amount; c.AllyAcAuraRadius = Math.Max(1, t.Within); }
                if (t.Kind == MonsterTraitKind.SlowAura) c.SlowAuraRadius = Math.Max(1, t.Within);
                if (t.Kind == MonsterTraitKind.RechargeWhenAllyDrops) c.RechargeWhenAllyDrops = t.PowerId;
                if (t.Kind == MonsterTraitKind.RechargeWhenPowerUsed) c.RechargeWhenPowerUsed.Add((t.WhenPowerId, t.PowerId));
                if (t.Kind == MonsterTraitKind.DeathBurst) c.DeathBurstPowerId = t.PowerId;
                if (t.Kind == MonsterTraitKind.FlammableCorpus) c.FlammableCorpus = t.Amount;
                if (t.Kind == MonsterTraitKind.NoMercy) c.NoMercy = true;
                if (t.Kind == MonsterTraitKind.BerserkFlailing) c.BerserkFlailing = t.Amount;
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

        /// <summary>The damage types in a list such as "Fire, Acid".</summary>
        private static DamageTypes TypesOf(string list)
        {
            var all = DamageTypes.None;
            foreach (var part in (list ?? "").Split(','))
                if (TryDamageType(part, out var t)) all |= t;
            return all;
        }

        /// <summary>A single damage type by name ("necrotic", "Radiant").</summary>
        public static bool TryDamageType(string name, out DamageTypes type) =>
            Enum.TryParse(name?.Trim(), ignoreCase: true, out type) && type.IsSingle();

        private static DamageTypes DamageTypeOf(string name) =>
            TryDamageType(name, out var t) ? t : throw new ArgumentException($"Not a damage type: '{name}'");
    }
}
