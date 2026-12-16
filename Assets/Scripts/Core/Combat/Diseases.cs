using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>A disease a creature has, at a stage.</summary>
    public sealed class DiseaseState
    {
        public DiseaseDefinition Definition { get; }
        public int Stage { get; set; }
        public DiseaseState(DiseaseDefinition definition, int stage) { Definition = definition; Stage = stage; }
        public DiseaseStage Current => Definition.Stage(Stage);
        public override string ToString() => $"{Definition.Name} (stage {Stage})";
    }

    /// <summary>
    /// Disease exposure, infection and progression. Ref: 01_core_mechanics_and_skills.md §7 "Disease (RC pp. 184–185)";
    /// 02 §7 saving throws (10 or higher succeeds).
    /// Readings where the corpus leaves the game to decide: a stage's lost healing surges are lost on reaching the stage and
    /// again after each extended rest while the creature stays at it ("while affected by stage 1, the target loses a
    /// healing surge"); a stage that replaces another doesn't take more surges for the surges already lost.
    /// </summary>
    public static class Diseases
    {
        /// <summary>
        /// The end of the encounter: every exposed creature that is still alive saves once per disease (several exposures
        /// to one disease need one save); a failure infects it at the disease's starting stage.
        /// </summary>
        public static List<string> EndOfEncounter(IEnumerable<Combatant> everyone, IRandomProvider random)
        {
            var log = new List<string>();
            foreach (var c in everyone)
            {
                foreach (var d in c.DiseaseExposures.ToList())
                {
                    if (c.HitPoints.State == LifeState.Dead || c.Diseases.Any(x => x.Definition == d)) continue;
                    int natural = random.NextInclusive(1, 20);
                    int total = natural + c.SaveBonus - c.DeathPenalty;
                    if (total >= 10)
                    {
                        log.Add($"{c.Id} saves against {d.Name} (d20 {natural}{(c.SaveBonus != 0 ? $" {c.SaveBonus:+0;-0}" : "")}).");
                        continue;
                    }
                    var state = new DiseaseState(d, d.StartStage);
                    c.Diseases.Add(state);
                    log.Add($"{c.Id} fails a saving throw against {d.Name} (d20 {natural}) and contracts it: stage {state.Stage}. {state.Current?.Text}");
                    Apply(c, state);
                }
                c.DiseaseExposures.Clear();
            }
            return log;
        }

        /// <summary>
        /// After an extended rest (with surges restored): an Endurance check for each disease below its final stage, then the
        /// stage's effects again.
        /// </summary>
        public static List<string> AfterExtendedRest(Combatant c, IRandomProvider random)
        {
            var log = new List<string>();
            foreach (var state in c.Diseases.ToList())
            {
                var d = state.Definition;
                int before = state.Stage;
                if (state.Stage > 0 && state.Stage < d.FinalStage)
                {
                    int modifier = c.Skill(d.CheckSkill);
                    int natural = random.NextInclusive(1, 20);
                    int total = natural + modifier;
                    state.Stage += total >= d.ImproveDc ? -1 : total >= d.MaintainDc ? 0 : 1;
                    log.Add($"{c.Id} makes a {d.CheckSkill} check against {d.Name}: d20 {natural} {modifier:+0;-0} = {total} "
                            + $"(DC {d.MaintainDc} to hold, {d.ImproveDc} to improve): "
                            + (state.Stage < before ? "it gets better" : state.Stage > before ? "it gets worse" : "no change")
                            + (state.Stage == 0 ? "; recovered." : $"; stage {state.Stage}. {state.Current?.Text}"));
                }
                if (state.Stage <= 0) c.Diseases.Remove(state);
                Apply(c, state.Stage > 0 ? state : null);
            }
            Refresh(c);
            return log;
        }

        /// <summary>The effects of reaching a stage, or of a stage after an extended rest restored the surges: lost healing surges, and whether the creature can regain hit points.</summary>
        private static void Apply(Combatant c, DiseaseState state)
        {
            if (state?.Current != null && state.Current.SurgesLost != 0) c.HitPoints.LoseSurges(state.Current.SurgesLost);
            Refresh(c);
        }

        /// <summary>Sets the "can't regain hit points" flag from the creature's disease stages.</summary>
        public static void Refresh(Combatant c) =>
            c.HitPoints.CannotRegainHitPoints = c.Diseases.Any(x => x.Current?.CannotRegainHitPoints == true);
    }
}
