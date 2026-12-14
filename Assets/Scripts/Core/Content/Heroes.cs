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
            c.Implement = sheet.Implement?.Id;
            foreach (var kv in build.PowerChoices) c.PowerChoices[kv.Key] = kv.Value;

            // Every creature has the basic attacks (02_combat "Basic Attacks (RC pp. 238–239)"). A wizard brings only the
            // prepared daily spell (Brief 07 G4). Dilettante's power is used as an encounter power (half-elf, PHB p. 41).
            var ids = new[] { MeleeBasicAttack, RangedBasicAttack }
                .Concat(sheet.Powers)
                .Where(id => !(sheet.Features.Contains(ClassFeature.Spellbook) && IsUnpreparedDaily(id, build, library)))
                .Distinct();
            foreach (var id in ids)
            {
                var p = library.TryPower(id);
                if (p == null || p.Unsupported != null) continue; // powers the engine can't run yet stay off the power bar (Brief 07 §6.3)
                var usage = id == build.DilettantePower ? PowerUsage.Encounter : p.Usage;
                c.PowerDefinitions.Add(p);
                c.Powers.Register(p.Id, usage, p.RechargeOn.ToArray());
                if (p.UsesPerEncounter > 0) c.Powers.SetUsesPerEncounter(p.Id, p.UsesPerEncounter);
                if (p.OncePerRound) c.Powers.SetOncePerRound(p.Id);
                if (p.OncePerTurn) c.Powers.SetOncePerTurn(p.Id);
                if (p.UsesAbility != null) c.Powers.SetUsesPerEncounter(p.Id, Math.Max(1, c.AbilityModifier(p.UsesAbility.Value)));
                if (p.ChannelDivinity) c.Powers.SetGroup(p.Id, "channel-divinity");
            }
            return c;
        }

        private static bool IsUnpreparedDaily(string id, CharacterBuild build, ContentLibrary library)
        {
            var p = library.TryPower(id);
            return p != null && p.Owner == build.Class && p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Daily && id != build.PreparedDaily;
        }
    }
}
