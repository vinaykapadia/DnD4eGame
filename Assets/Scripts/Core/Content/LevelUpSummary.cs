using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// What changes between two builds of a hero, for the level-up screen's review (Brief 12 §4.4): every changed number
    /// old → new, what was gained or given up, and what improved by itself.
    /// </summary>
    public static class LevelUpSummary
    {
        public static List<string> Changes(CharacterBuild before, CharacterBuild after, ContentLibrary lib)
        {
            var a = CharacterSheet.Compute(before, lib);
            var b = CharacterSheet.Compute(after, lib);
            var lines = new List<string>();

            void Number(string label, int old, int now)
            {
                if (old != now) lines.Add($"{label} {old} → {now}");
            }

            Number("Level", before.Level, after.Level);
            foreach (Ability ability in Enum.GetValues(typeof(Ability)))
                Number(ability.ToString(), a.Scores[ability], b.Scores[ability]);
            Number("Hit points", a.HitPoints.Total, b.HitPoints.Total);
            Number("Healing surges", a.HealingSurges.Total, b.HealingSurges.Total);
            Number("Surge value", a.HitPoints.Total / 4 + a.SurgeValueBonus, b.HitPoints.Total / 4 + b.SurgeValueBonus);
            foreach (var defense in b.Defenses.Keys)
                Number(defense.ToString(), a.Defenses[defense].Total, b.Defenses[defense].Total);
            Number("Initiative", a.Initiative.Total, b.Initiative.Total);
            Number("Speed", a.Speed.Total, b.Speed.Total);
            Number("Saving throw bonus", a.SaveBonus, b.SaveBonus);
            // Attack rolls rise with half the level (RC pp. 79–80).
            Number("Attack rolls from level", before.Level / 2, after.Level / 2);

            foreach (var line in b.Skills)
            {
                var old = a.Skills.FirstOrDefault(x => x.Skill.Id == line.Skill.Id);
                if (old != null && old.Trained != line.Trained)
                    lines.Add($"{line.Skill.Name} {(line.Trained ? "trained" : "no longer trained")} ({old.Value.Total:+0;-0} → {line.Value.Total:+0;-0})");
            }
            int skills = b.Skills.Count(line => a.Skills.Any(x => x.Skill.Id == line.Skill.Id && x.Trained == line.Trained && x.Value.Total != line.Value.Total));
            if (skills > 0) lines.Add($"{skills} other skill modifiers change.");

            if (CharacterHistory.Of(before).ParagonPath == null && CharacterHistory.Of(after).ParagonPath == MulticlassRules.ParagonMulticlass)
                lines.Add($"{MulticlassRules.ParagonMulticlassName}: powers of the {b.SecondClass} class instead of a paragon path");

            if (b.ParagonPath != null)
            {
                if (a.ParagonPath == null) lines.Add($"Paragon path: {b.ParagonPath.Name}");
                foreach (var f in b.ParagonPath.Features.Where(f => f.Level > before.Level && f.Level <= after.Level))
                    lines.Add($"Path feature: {f.Name}");
            }

            if (b.EpicDestiny != null)
            {
                if (a.EpicDestiny == null) lines.Add($"Epic destiny: {b.EpicDestiny.Name}");
                foreach (var f in b.EpicDestiny.Features.Where(f => f.Level > before.Level && f.Level <= after.Level))
                    lines.Add($"Destiny feature: {f.Name}");
            }

            foreach (var pick in b.Feats.Where(f => !a.Feats.Any(x => x.Id == f.Id && x.Choice == f.Choice)))
                lines.Add($"New feat: {FeatName(pick, lib)}");
            foreach (var pick in a.Feats.Where(f => !b.Feats.Any(x => x.Id == f.Id && x.Choice == f.Choice)))
                lines.Add($"Feat given up: {FeatName(pick, lib)}");
            foreach (var id in b.Powers.Except(a.Powers))
                lines.Add($"New power: {lib.TryPower(id)?.Name ?? id}" + (lib.TryPower(id)?.Unsupported != null ? " (not yet usable in combat)" : ""));
            foreach (var id in a.Powers.Except(b.Powers))
                lines.Add($"Power given up: {lib.TryPower(id)?.Name ?? id}");

            foreach (var p in b.Powers.Intersect(a.Powers).Select(lib.TryPower).Where(p => p != null))
                foreach (var s in p.Scaling.Where(s => s.Level > before.Level && s.Level <= after.Level))
                    lines.Add($"{p.Name} improves" + (s.Dice != null ? $": {s.Dice}" : s.WeaponDice > 0 ? $": {s.WeaponDice}[W]" : "."));
            return lines;
        }

        private static string FeatName(FeatPick pick, ContentLibrary lib) =>
            (lib.TryFeat(pick.Id)?.Name ?? pick.Id)
            + (pick.Choice != null ? $" ({MulticlassRules.Label(lib.TryFeat(pick.Id), pick.Choice, lib)})" : "");
    }
}
