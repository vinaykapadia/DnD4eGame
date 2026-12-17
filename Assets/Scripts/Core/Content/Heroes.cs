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
        /// <summary>The bull rush default attack power (Ref: 02_combat_and_conditions.md "Bull Rush (RC p. 239)").</summary>
        public const string BullRush = "bull-rush";
        /// <summary>Drinking a potion of healing, and giving one to an adjacent ally (02 §9: "Administer a potion").</summary>
        public const string DrinkPotion = "drink-potion-of-healing";
        public const string AdministerPotion = "administer-potion-of-healing";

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
            foreach (var kv in CharacterHistory.Of(build).PathChoices) c.PathChoices[kv.Key] = kv.Value;
            // Student of the Sword's weapon category, read by the combat engine.
            for (int i = 0; i < sheet.Feats.Count && i < sheet.FeatDefinitions.Count; i++)
                if (sheet.FeatDefinitions[i]?.Multiclass is MulticlassGrant grant && grant.Option == MulticlassOption.WeaponCategory)
                    c.PathChoices[MulticlassRules.SwordChoice] = MulticlassRules.Parse(grant, sheet.Feats[i].Choice).Option;
            SetFeats(c, sheet);
            ApplyRaceTraits(c, sheet);
            ApplyClassTraits(c, sheet);
            ApplyItems(c, build, sheet);
            c.Implement = sheet.Implement?.Id;
            foreach (var kv in build.PowerChoices) c.PowerChoices[kv.Key] = kv.Value;

            RegisterPowers(c, build, sheet, library);
            DestinyFeatures.Register(c);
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
            c.HealSkill = fresh.HealSkill;
            c.BaseDefenses = fresh.BaseDefenses;
            foreach (var kv in fresh.AbilityScores) c.AbilityScores[kv.Key] = kv.Value;
            foreach (var kv in fresh.SkillModifiers) c.SkillModifiers[kv.Key] = kv.Value;
            foreach (var kv in fresh.PowerChoices) c.PowerChoices[kv.Key] = kv.Value;
            c.Feats.Clear();
            SetFeats(c, sheet);
            ApplyRaceTraits(c, sheet); // fire resistance grows with level; same-type resistance keeps the highest
            ApplyClassTraits(c, sheet);
            ApplyItems(c, build, sheet);
            c.Implement = sheet.Implement?.Id;
            // Paragon path features arrive with levels.
            c.Features.Clear();
            foreach (var f in fresh.Features) c.Features.Add(f);
            c.PathChoices.Clear();
            foreach (var kv in fresh.PathChoices) c.PathChoices[kv.Key] = kv.Value;
            c.PowerDefinitions.Clear();
            RegisterPowers(c, build, sheet, library);
            DestinyFeatures.Register(c);
        }

        /// <summary>
        /// Brings the weapons in a hero's hands and pack in line with a change of equipment, keeping other weapons it has picked
        /// up. <paramref name="before"/> is the build the hero had.
        /// </summary>
        public static void ChangeGear(Combatant c, CharacterBuild before, CharacterBuild after, ContentLibrary library)
        {
            var old = Create(before, library, c.Side, c.Id);
            var extra = new[] { c.MainWeapon, c.OffHandWeapon }.Concat(c.Stowed).Where(w => w != null).ToList();
            foreach (var w in new[] { old.MainWeapon, old.OffHandWeapon }.Concat(old.Stowed).Where(w => w != null))
            {
                var same = extra.FirstOrDefault(x => x.SaveKey == w.SaveKey);
                if (same != null) extra.Remove(same);
            }
            Refresh(c, after, library);
            var fresh = Create(after, library, c.Side, c.Id);
            c.MainWeapon = fresh.MainWeapon;
            c.OffHandWeapon = fresh.OffHandWeapon;
            c.LoadedWeapon = null;
            c.Stowed.Clear();
            c.Stowed.AddRange(fresh.Stowed);
            c.Stowed.AddRange(extra);
            Hands.Regrip(c);
        }

        /// <summary>The worn items' resistances and potions, and what the combat engine needs to know about them.</summary>
        private static void ApplyItems(Combatant c, CharacterBuild build, CharacterSheet sheet)
        {
            c.Vision = sheet.Vision;
            // A hero carrying a light source has it lit (the brightest one).
            c.LightRadius = sheet.Gear.Select(g => g.LightRadius).DefaultIfEmpty(0).Max();
            c.MagicItems.Clear();
            c.MagicItems.AddRange(sheet.Magic.Values);
            c.Potions = build.Potions;
            c.Traits.ClearItemResistances();
            foreach (var item in sheet.Magic.Values)
                foreach (var r in item.Definition.Resists)
                    c.Traits.ResistFromItem(r.Type, r.Amount + r.PerEnhancement * item.Enhancement);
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
        /// The sorcerer's Dragon Soul and Wild Soul: resist 5 (10 at 11th level, 15 at 21st) to the chosen damage type, which the
        /// sorcerer's arcane powers also ignore up to that value. Ref: Docs/RulesCorpus/04_character_creation_and_classes/03_classes_arcane/sorcerer.md
        /// "Dragon Magic (PHB2 p. 137)", "Wild Magic (PHB2 p. 137)".
        /// </summary>
        private static void ApplyClassTraits(Combatant c, CharacterSheet sheet)
        {
            if (!sheet.Features.Contains(ClassFeature.SpellSource) || !sheet.Build.ClassOptions.TryGetValue("soul", out var soul)) return;
            if (!Enum.TryParse<DamageTypes>(soul, true, out var type) || type == DamageTypes.None) return;
            c.Traits.Resist(type, SorcererRules.SoulResistance(sheet.Level, c.HasFeat("improved-dragon-soul") && sheet.Features.Contains(ClassFeature.DragonMagic)));
            c.PathChoices[SorcererRules.SoulChoice] = soul;
        }

        /// <summary>
        /// Racial traits that change how a combatant takes damage. Tiefling Fire Resistance: fire resistance equal to
        /// 5 + one-half level. Ref: 04_character_creation_and_classes/01a_races.md "Tiefling (HOFK p. 270)" Racial Traits.
        /// </summary>
        private static void ApplyRaceTraits(Combatant c, CharacterSheet sheet)
        {
            if (sheet.Race == null) return;
            if (sheet.Race.Has(RaceTrait.FireResistance))
                c.Traits.Resist(DamageTypes.Fire, 5 + sheet.Level / 2);
            if (sheet.Race.Has(RaceTrait.AstralResistance))
            {
                c.Traits.Resist(DamageTypes.Necrotic, 5 + sheet.Level / 2);
                c.Traits.Resist(DamageTypes.Radiant, 5 + sheet.Level / 2);
            }
            if (sheet.Race.Has(RaceTrait.ImmortalOrigin)) c.Keywords.Add("immortal");
            // Fey Origin and Wild Step (01a_races.md "Eladrin", "Elf").
            if (sheet.Race.Has(RaceTrait.FeyOrigin)) c.Keywords.Add("fey");
            if (sheet.Race.Has(RaceTrait.WildStep)) c.WildStep = true;
            // Dragonborn Fury: "While you are bloodied, you gain a +1 racial bonus to attack rolls" (01a_races.md "Dragonborn").
            if (sheet.Race.Has(RaceTrait.DragonbornFury)) c.BloodiedAttackBonus = 1;
            c.RaceTraits.Clear();
            foreach (var t in sheet.Race.Traits) c.RaceTraits.Add(t);
            c.HasRacialStealthBonus = sheet.Race.SkillBonuses.ContainsKey("stealth");
        }

        private static void RegisterPowers(Combatant c, CharacterBuild build, CharacterSheet sheet, ContentLibrary library)
        {
            // Every creature has the basic attacks (02_combat "Basic Attacks (RC pp. 238–239)"). A wizard brings only the
            // prepared daily and utility spells (PHB p. 158). Dilettante's power is used as an encounter power (half-elf,
            // PHB p. 41).
            var ids = new[] { MeleeBasicAttack, RangedBasicAttack, BullRush }
                .Concat(sheet.Powers)
                .Concat(sheet.Powers.Select(id => id + "-granted").Where(id => library.TryPower(id) != null))
                .Concat(sheet.FeatDefinitions.Where(f => f.GrantsPower != null).Select(f => f.GrantsPower))
                .Where(id => !IsUnprepared(id, build, sheet, library))
                .Concat(sheet.Magic.Values.Where(i => i.Definition.Power != null).Select(i => i.Definition.Power))
                .Concat(build.Potions > 0 ? new[] { DrinkPotion, AdministerPotion } : new string[0])
                .Distinct();
            foreach (var item in sheet.Magic.Values.Where(i => i.Definition.OnHit != null))
                if (!c.Powers.IsRegistered(item.OnHitId)) c.Powers.Register(item.OnHitId, PowerUsage.Daily);
            foreach (var id in ids)
            {
                var p = library.TryPower(id);
                if (p == null || p.Unsupported != null) continue; // powers the engine can't run yet stay off the power bar (Brief 07 §6.3)
                // Archspell: the chosen daily attack spell is cast as an encounter spell (Archmage, PHB p. 174).
                bool overridden = sheet.UsageOverrides.TryGetValue(id, out var limited);
                var usage = overridden ? limited : id == build.DilettantePower
                            || (sheet.Features.Contains(ClassFeature.Archspell)
                                && CharacterHistory.Of(build).PathChoices.TryGetValue("archspell", out var arch) && arch == id)
                    ? PowerUsage.Encounter : p.Usage;
                c.PowerDefinitions.Add(p.ForLevel(c.Level));
                if (c.Powers.IsRegistered(p.Id))
                {
                    // A level-up may have raised the ability that counts the uses.
                    if (p.UsesAbility != null) c.Powers.SetUsesPerEncounter(p.Id, Math.Max(1, c.AbilityModifier(p.UsesAbility.Value)));
                    continue;
                }
                c.Powers.Register(p.Id, usage, p.RechargeOn.ToArray());
                if (p.UsesPerEncounter > 0 && !overridden) c.Powers.SetUsesPerEncounter(p.Id, p.UsesPerEncounter);
                if (p.UsesPerDay > 0) c.Powers.SetUsesPerDay(p.Id, p.UsesPerDay);
                if (p.OncePerRound) c.Powers.SetOncePerRound(p.Id);
                if (p.OncePerTurn) c.Powers.SetOncePerTurn(p.Id);
                if (p.UsesAbility != null) c.Powers.SetUsesPerEncounter(p.Id, Math.Max(1, c.AbilityModifier(p.UsesAbility.Value)));
                // Manifest the Divine: each Channel Divinity power once per encounter (PHB2 p. 175).
                if (p.ChannelDivinity && !c.Has(ClassFeature.ManifestTheDivine)) c.Powers.SetGroup(p.Id, "channel-divinity");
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
