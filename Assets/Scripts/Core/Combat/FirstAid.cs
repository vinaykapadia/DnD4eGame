using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>What a first aid check tries to do (Heal, RC pp. 145–146).</summary>
    public enum FirstAidTask
    {
        /// <summary>DC 10: the subject uses an available second wind without an action, without its defense bonus.</summary>
        SecondWind,
        /// <summary>DC 15: the subject makes a saving throw now.</summary>
        SaveNow,
        /// <summary>DC 15: the subject gains +2 to a saving throw at the end of its next turn.</summary>
        SaveBonus,
        /// <summary>DC 15: the dying subject stops making death saves until it takes damage.</summary>
        Stabilize,
    }

    /// <summary>
    /// First aid, the one skill check used in combat (Brief 09 P6): a standard action on an adjacent ally, a Heal check
    /// against the task's DC. Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §"Heal (Wisdom) (RC pp. 145–146)".
    /// </summary>
    public static class FirstAid
    {
        public static int Dc(FirstAidTask task) => task == FirstAidTask.SecondWind ? 10 : 15;

        public static string Describe(FirstAidTask task) => task switch
        {
            FirstAidTask.SecondWind => "Second wind (DC 10)",
            FirstAidTask.SaveNow => "Saving throw now (DC 15)",
            FirstAidTask.SaveBonus => "+2 to its next saving throw (DC 15)",
            _ => "Stabilize (DC 15)",
        };

        /// <summary>The tasks that would do something for <paramref name="subject"/> now.</summary>
        public static List<FirstAidTask> Tasks(Combatant subject)
        {
            var list = new List<FirstAidTask>();
            if (subject.HitPoints.NeedsDeathSave) list.Add(FirstAidTask.Stabilize);
            if (Encounter.SecondWindAllowed(subject)) list.Add(FirstAidTask.SecondWind);
            if (ClassFeatures.WorstSaveEndsEffect(subject) != null)
            {
                list.Add(FirstAidTask.SaveNow);
                list.Add(FirstAidTask.SaveBonus);
            }
            return list;
        }

        /// <summary>Why <paramref name="healer"/> can't give <paramref name="subject"/> first aid, or null if it can.</summary>
        public static string Problem(BattleGrid grid, Combatant healer, Combatant subject)
        {
            if (healer.HealSkill == null) return $"{healer.Id} can't give first aid";
            if (subject == healer) return "first aid is for someone else";
            if (!subject.IsAllyOf(healer)) return $"{subject.Id} isn't an ally";
            if (subject.HitPoints.IsDead) return $"{subject.Id} is dead";
            if (!grid.IsPlaced(subject) || !GridGeometry.Adjacent(grid.SpaceOf(healer), grid.SpaceOf(subject)))
                return $"{subject.Id} isn't adjacent";
            if (Tasks(subject).Count == 0) return $"{subject.Id} doesn't need first aid";
            return null;
        }

        /// <summary>
        /// Makes the Heal check (d20 <paramref name="natural"/> + Heal) and, if it meets the DC, applies the task.
        /// Returns whether it succeeded.
        /// </summary>
        public static bool Apply(Combatant healer, Combatant subject, FirstAidTask task, int natural, IRandomProvider random,
            List<string> log, Func<Combatant, string, bool> ask = null)
        {
            if (healer.HealSkill == null) throw new InvalidOperationException($"{healer.Id} can't give first aid.");
            int total = natural + healer.HealSkill.Value;
            int dc = Dc(task);
            bool ok = total >= dc;
            log.Add($"{healer.Id} gives {subject.Id} first aid ({Describe(task)}): Heal d20 {natural} + {healer.HealSkill.Value} = {total}: {(ok ? "success" : "failure")}.");
            if (!ok) return false;
            switch (task)
            {
                case FirstAidTask.SecondWind:
                {
                    int before = subject.HitPoints.Current;
                    Encounter.ApplySecondWind(subject, defenseBonus: false);
                    log.Add($"{subject.Id} uses its second wind and regains {subject.HitPoints.Current - Math.Max(0, before)} hit points.");
                    break;
                }
                case FirstAidTask.SaveNow:
                {
                    var effect = ClassFeatures.WorstSaveEndsEffect(subject);
                    if (effect != null)
                    {
                        var t = new TurnLog();
                        TurnBoundaries.MakeSavingThrow(subject, effect, Dice.RollD20(random), t, endOfTurn: false, ask: ask);
                        log.AddRange(t.Lines);
                    }
                    break;
                }
                case FirstAidTask.SaveBonus:
                {
                    // The +2 goes on the save against the most hampering effect, at the end of the subject's next turn (Brief 09 §5).
                    var effect = ClassFeatures.WorstSaveEndsEffect(subject);
                    if (effect != null)
                    {
                        effect.NextSaveModifier += 2;
                        log.Add($"{subject.Id} gets +2 to its next saving throw against {effect.Name}.");
                    }
                    break;
                }
                case FirstAidTask.Stabilize:
                    subject.HitPoints.Stabilize();
                    log.Add($"{subject.Id} is stabilized and stops making death saves.");
                    break;
            }
            return true;
        }
    }
}
