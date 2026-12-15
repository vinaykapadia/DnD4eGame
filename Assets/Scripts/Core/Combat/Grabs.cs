using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Monster grabs and escaping them. Ref: 02_combat_and_conditions.md §8 "Grabbed" (RC pp. 229–235): immobilized; ends if
    /// the grabber can't take actions or the target ends up out of the grab's range; §9 "Escape (RC p. 243)": a move action,
    /// Acrobatics or Athletics against the effect's DC, or else Acrobatics vs. the grabber's Reflex or Athletics vs. its
    /// Fortitude; +2 per extra grabber (max +8); success ends it and the creature can shift 1 square.
    /// A monster's grab ("grabs the target (escape DC 12)") has no Sustain line, so it lasts until one of those ends it.
    /// </summary>
    public static class Grabs
    {
        public static IEnumerable<Effect> GrabsOn(Combatant c) => c.Effects.Where(e => e.Grab);

        public static bool HasGrabbed(BattleGrid grid, Combatant grabber) =>
            grid.Combatants.Any(c => GrabsOn(c).Any(e => e.SourceId == grabber.Id));

        public static void Grab(Combatant grabber, Combatant target, int escapeDc, string turnId, PowerZone byZone = null)
        {
            foreach (var old in GrabsOn(target).Where(e => e.SourceId == grabber.Id && (e.GrabZoneId == null) == (byZone == null)).ToList()) target.RemoveEffect(old);
            target.AddEffect(new Effect("Grabbed", grabber.Id, DurationKind.UntilRemoved)
                { Grab = true, EscapeDc = escapeDc, GrabZoneId = byZone?.Id, OriginZoneId = byZone?.Id }.With(Condition.Grabbed), turnId);
        }

        /// <summary>Creatures a conjuration holds (Bigby's icy grasp).</summary>
        public static List<Combatant> HeldBy(BattleGrid grid, PowerZone z) =>
            grid.Combatants.Where(c => GrabsOn(c).Any(e => e.GrabZoneId == z.Id)).ToList();

        /// <summary>"You can end the grab as a free action": the creatures the conjuration holds are let go.</summary>
        public static List<Combatant> Release(BattleGrid grid, PowerZone z)
        {
            var held = HeldBy(grid, z);
            foreach (var c in held)
                foreach (var e in GrabsOn(c).Where(e => e.GrabZoneId == z.Id).ToList()) c.RemoveEffect(e);
            return held;
        }

        /// <summary>Ends grabs whose grabber is gone, can't take actions, or is no longer next to the grabbed creature.</summary>
        public static List<string> Check(BattleGrid grid, IEnumerable<Combatant> everyone)
        {
            var all = everyone.ToList();
            var log = new List<string>();
            foreach (var c in all)
            foreach (var e in GrabsOn(c).ToList())
            {
                var grabber = all.FirstOrDefault(x => x.Id == e.SourceId);
                // A conjuration's grab ends with the conjuration, or when it is no longer next to the creature (02 §8 "Grabbed").
                var zone = e.GrabZoneId == null ? null : grid.Zones.FirstOrDefault(z => z.Id == e.GrabZoneId);
                if (e.GrabZoneId != null)
                {
                    string zwhy = zone == null ? "the conjuration is gone"
                        : grabber == null || grabber.HitPoints.State != LifeState.Conscious || !grabber.Conditions.CanTakeActions ? "its creator can't act"
                        : !grid.IsPlaced(c) || c.HitPoints.State == LifeState.Dead || !GridGeometry.Adjacent(grid.SpaceOf(c), zone.Area) ? "they are no longer adjacent"
                        : null;
                    if (zwhy == null) continue;
                    c.RemoveEffect(e);
                    log.Add($"{c.Id} is no longer grabbed ({zwhy}).");
                    continue;
                }
                string why = grabber == null || grabber.HitPoints.State != LifeState.Conscious ? "the grabber is down"
                    : !grabber.Conditions.CanTakeActions ? $"{grabber.Id} can't take actions"
                    : !grid.IsPlaced(c) || !grid.IsPlaced(grabber) || c.HitPoints.State == LifeState.Dead
                      || !GridGeometry.Adjacent(grid.SpaceOf(c), grid.SpaceOf(grabber)) ? "they are no longer adjacent"
                    : null;
                if (why == null) continue;
                c.RemoveEffect(e);
                log.Add($"{c.Id} is no longer grabbed ({why}).");
            }
            return log;
        }

        /// <summary>The DC and the skill used for an escape: the one with the better chance (the escaper's choice).</summary>
        public static (int Dc, string Skill, int Modifier)? EscapeCheck(IReadOnlyList<Combatant> everyone, Combatant c)
        {
            var grabs = GrabsOn(c).ToList();
            if (grabs.Count == 0) return null;
            (int, string, int)? best = null;
            foreach (var skill in new[] { "Acrobatics", "Athletics" })
            {
                int dc = grabs.Max(e =>
                {
                    if (e.EscapeDc > 0) return e.EscapeDc;
                    var g = everyone.FirstOrDefault(x => x.Id == e.SourceId);
                    if (g == null) return 0;
                    return skill == "Acrobatics" ? g.Defense(Content.DefenseKind.Reflex) : g.Defense(Content.DefenseKind.Fortitude);
                }) + Math.Min(8, 2 * (grabs.Count - 1));
                int mod = c.Skill(skill);
                if (best == null || mod - dc > best.Value.Item3 - best.Value.Item1) best = (dc, skill, mod);
            }
            return best;
        }

        /// <summary>Rolls the escape. On a success the grabs end; the caller offers the 1-square shift.</summary>
        public static (bool Escaped, string Log) Escape(IReadOnlyList<Combatant> everyone, Combatant c, IRandomProvider random)
        {
            var check = EscapeCheck(everyone, c);
            if (check == null) return (false, $"{c.Id} isn't grabbed.");
            int natural = random.NextInclusive(1, 20);
            int total = natural + check.Value.Modifier;
            bool ok = total >= check.Value.Dc;
            if (ok) foreach (var e in GrabsOn(c).ToList()) c.RemoveEffect(e);
            return (ok, $"{c.Id} tries to escape: {check.Value.Skill} d20 {natural} {check.Value.Modifier:+0;-0} = {total} against DC {check.Value.Dc}: {(ok ? "escapes" : "still grabbed")}.");
        }
    }
}
