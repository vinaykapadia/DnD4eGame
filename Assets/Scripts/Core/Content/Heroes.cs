using System;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Turns a <see cref="CharacterBuild"/> into a combatant, using the numbers <see cref="CharacterSheet"/> derives.
    /// Ref: 00_creation_powers_hybrid_multiclass.md "Filling in the Numbers (RC pp. 79–80)"; each class's traits table.
    /// </summary>
    public static class HeroFactory
    {
        public const string MeleeBasicAttack = "melee-basic-attack";
        public const string RangedBasicAttack = "ranged-basic-attack";

        public static Combatant Create(CharacterBuild build, ContentLibrary library, string side = "party", string instanceId = null)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            if (library == null) throw new ArgumentNullException(nameof(library));
            var sheet = CharacterSheet.Compute(build, library);
            if (sheet.Class == null) throw new ArgumentException($"hero {build.Id}: unknown class '{build.Class}'");
            if (sheet.Race == null) throw new ArgumentException($"hero {build.Id}: unknown race '{build.Race}'");

            var hp = new HitPoints(sheet.HitPoints.Total, isAdventurer: true, sheet.HealingSurges.Total)
            {
                SurgeValueBonus = sheet.SurgeValueBonus,
            };
            var c = new Combatant(instanceId ?? build.Id, hp)
            {
                Side = side,
                DefinitionId = build.Id,
                Level = build.Level,
                Role = sheet.Class.Role ?? "",
                Size = sheet.Race.Size,
                DexterityScore = sheet.Scores[Ability.Dexterity],
                Shield = sheet.Shield,
                InitiativeModifier = sheet.Initiative.Total,
                Speed = Math.Max(1, sheet.Speed.Total),
                SaveBonus = sheet.SaveBonus,
                EnhancementBonus = sheet.EnhancementBonus,
            };
            // Weapons in hand at the start of a fight: the melee weapons, or the ranged weapon (Brief 08 G11). The rest are
            // stowed, ready to draw. A shield stays on the arm; a two-handed ranged weapon can't be held with a shield, so a
            // hero with a shield starts with its melee weapons.
            c.PrefersTwoHanded = build.WieldTwoHanded;
            c.Improvised = new ImprovisedWeapons
            {
                OneHanded = library.TryWeapon("improvised-one-handed"),
                TwoHanded = library.TryWeapon("improvised-two-handed"),
                Unarmed = library.TryWeapon("unarmed-attack"),
            };
            var shot = sheet.RangedWeapon;
            bool startRanged = shot != null && (build.StartWithRangedWeapon || sheet.MainWeapon == null) && (sheet.Shield == null || !shot.TwoHanded);
            if (startRanged)
            {
                c.MainWeapon = shot;
                if (sheet.MainWeapon != null) c.Stowed.Add(sheet.MainWeapon);
                if (sheet.OffHandWeapon != null) c.Stowed.Add(sheet.OffHandWeapon);
            }
            else
            {
                c.MainWeapon = sheet.MainWeapon;
                c.OffHandWeapon = sheet.OffHandWeapon;
                if (shot != null) c.Stowed.Add(shot);
            }
            Hands.Regrip(c);
            foreach (var kv in sheet.Scores) c.AbilityScores[kv.Key] = kv.Value;
            c.HealSkill = sheet.Skills.FirstOrDefault(s => s.Skill.Id == "heal")?.Value.Total;
            foreach (var s in sheet.Skills) c.SkillModifiers[s.Skill.Name ?? s.Skill.Id] = s.Value.Total;
            c.BaseDefenses = new DefenseValues
            {
                AC = sheet.Defenses[DefenseKind.AC].Total,
                Fortitude = sheet.Defenses[DefenseKind.Fortitude].Total,
                Reflex = sheet.Defenses[DefenseKind.Reflex].Total,
                Will = sheet.Defenses[DefenseKind.Will].Total,
            };
            foreach (var f in sheet.Features) c.Features.Add(f);
            SetFeats(c, sheet);
            ApplyRaceTraits(c, sheet);
            c.Implement = sheet.Implement?.Id;
            foreach (var kv in build.PowerChoices) c.PowerChoices[kv.Key] = kv.Value;

            RegisterPowers(c, build, sheet, library);
            return c;
        }

        /// <summary>
        /// Brings a hero already in the world up to its build (after a level-up or preparing spells). Hit points rise by
        /// the hit points gained and new healing surges are added to the remaining ones (Brief 12 §6 L3); new powers are
        /// ready at once ("new capabilities are usable as soon as the level is gained", RC pp. 85–87).
        /// </summary>
        public static void Refresh(Combatant c, CharacterBuild build, ContentLibrary library)
        {
            var fresh = Create(build, library, c.Side, c.Id);
            var sheet = CharacterSheet.Compute(build, library);
            c.Level = fresh.Level;
            c.HitPoints.ChangeMaximum(fresh.HitPoints.Maximum, fresh.HitPoints.SurgesPerDay);
            c.HitPoints.SurgeValueBonus = fresh.HitPoints.SurgeValueBonus;
            c.DexterityScore = fresh.DexterityScore;
            c.InitiativeModifier = fresh.InitiativeModifier;
            c.Speed = fresh.Speed;
            c.SaveBonus = fresh.SaveBonus;
            c.EnhancementBonus = fresh.EnhancementBonus;
            c.HealSkill = fresh.HealSkill;
            c.BaseDefenses = fresh.BaseDefenses;
            foreach (var kv in fresh.AbilityScores) c.AbilityScores[kv.Key] = kv.Value;
            foreach (var kv in fresh.SkillModifiers) c.SkillModifiers[kv.Key] = kv.Value;
            foreach (var kv in fresh.PowerChoices) c.PowerChoices[kv.Key] = kv.Value;
            c.Feats.Clear();
            SetFeats(c, sheet);
            ApplyRaceTraits(c, sheet); // fire resistance grows with level; same-type resistance keeps the highest
            c.PowerDefinitions.Clear();
            RegisterPowers(c, build, sheet, library);
        }

        private static void SetFeats(Combatant c, CharacterSheet sheet)
        {
            c.Feats.Clear();
            c.FeatDefinitions.Clear();
            for (int i = 0; i < sheet.Feats.Count && i < sheet.FeatDefinitions.Count; i++)
            {
                c.Feats.Add(sheet.Feats[i]);
                c.FeatDefinitions.Add(sheet.FeatDefinitions[i]);
            }
        }

        /// <summary>
        /// Racial traits that change how a combatant takes damage. Tiefling Fire Resistance: fire resistance equal to
        /// 5 + one-half level. Ref: 04_character_creation_and_classes/01a_races.md "Tiefling (HOFK p. 270)" Racial Traits.
        /// </summary>
        private static void ApplyRaceTraits(Combatant c, CharacterSheet sheet)
        {
            if (sheet.Race != null && sheet.Race.Has(RaceTrait.FireResistance))
                c.Traits.Resist(DamageTypes.Fire, 5 + sheet.Level / 2);
        }

        private static void RegisterPowers(Combatant c, CharacterBuild build, CharacterSheet sheet, ContentLibrary library)
        {
            // Every creature has the basic attacks (02_combat "Basic Attacks (RC pp. 238–239)"). A wizard brings only the
            // prepared daily and utility spells (PHB p. 158). Dilettante's power is used as an encounter power (half-elf,
            // PHB p. 41).
            var ids = new[] { MeleeBasicAttack, RangedBasicAttack }
                .Concat(sheet.Powers)
                .Concat(sheet.FeatDefinitions.Where(f => f.GrantsPower != null).Select(f => f.GrantsPower))
                .Where(id => !IsUnprepared(id, build, sheet, library))
                .Distinct();
            foreach (var id in ids)
            {
                var p = library.TryPower(id);
                if (p == null || p.Unsupported != null) continue; // powers the engine can't run yet stay off the power bar (Brief 07 §6.3)
                var usage = id == build.DilettantePower ? PowerUsage.Encounter : p.Usage;
                c.PowerDefinitions.Add(p);
                if (c.Powers.IsRegistered(p.Id))
                {
                    // A level-up may have raised the ability that counts the uses.
                    if (p.UsesAbility != null) c.Powers.SetUsesPerEncounter(p.Id, Math.Max(1, c.AbilityModifier(p.UsesAbility.Value)));
                    continue;
                }
                c.Powers.Register(p.Id, usage, p.RechargeOn.ToArray());
                if (p.UsesPerEncounter > 0) c.Powers.SetUsesPerEncounter(p.Id, p.UsesPerEncounter);
                if (p.OncePerRound) c.Powers.SetOncePerRound(p.Id);
                if (p.OncePerTurn) c.Powers.SetOncePerTurn(p.Id);
                if (p.UsesAbility != null) c.Powers.SetUsesPerEncounter(p.Id, Math.Max(1, c.AbilityModifier(p.UsesAbility.Value)));
                if (p.ChannelDivinity) c.Powers.SetGroup(p.Id, "channel-divinity");
            }
        }

        private static bool IsUnprepared(string id, CharacterBuild build, CharacterSheet sheet, ContentLibrary library)
        {
            if (!sheet.Features.Contains(ClassFeature.Spellbook)) return false;
            var p = library.TryPower(id);
            return p != null && p.Owner == build.Class && p.Level >= 1
                   && (p.Kind == PowerKind.Utility || (p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Daily))
                   && !sheet.PreparedSpells.Contains(id);
        }
    }
}
