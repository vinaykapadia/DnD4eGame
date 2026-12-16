using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Hiding in combat. Ref: 01_core_mechanics_and_skills.md §3 "Stealth (RC pp. 152–154)" and "Perception (RC pp. 150–151)";
    /// "Opposed Checks, Taking 10, Passive Checks (RC pp. 127–128)" for ties; 02b glossary "invisibility".
    /// Being hidden from a creature is an effect on that creature (the observer): it can't see the hider
    /// (<see cref="Effect.CannotSeeId"/>), so the hider has total concealment and combat advantage against it and doesn't
    /// provoke its opportunity attacks; <see cref="Effect.HiddenStealth"/> holds the Stealth result its Perception opposes.
    /// Only terrain gives the cover or concealment hiding needs ("other creatures can't provide it").
    /// Choices made where the corpus leaves the game to decide: an attacker always knows which square it targets, so an
    /// attack against a hidden creature takes the -5 of total concealment rather than a guess of its square; the Listen
    /// and Spot modifiers are not applied (in battle the listen DC is 0).
    /// </summary>
    public static class Stealth
    {
        public const string EffectName = "Hidden";

        private static IEnumerable<Effect> HideEffects(Combatant observer) =>
            observer.Effects.Where(e => e.HiddenStealth != null);

        /// <summary>The creatures hidden from this observer.</summary>
        public static IEnumerable<string> HiddenFrom(Combatant observer) =>
            HideEffects(observer).Select(e => e.CannotSeeId).Distinct();

        /// <summary>Whether the hider is hidden from the observer.</summary>
        public static bool IsHiddenFrom(Combatant hider, Combatant observer) =>
            HideEffects(observer).Any(e => e.CannotSeeId == hider.Id);

        /// <summary>The enemies the hider is hidden from.</summary>
        public static IEnumerable<Combatant> HiddenFromWhom(IEnumerable<Combatant> everyone, Combatant hider) =>
            everyone.Where(o => o != hider && IsHiddenFrom(hider, o));

        /// <summary>Whether the hider is hidden from at least one enemy.</summary>
        public static bool IsHidden(IEnumerable<Combatant> everyone, Combatant hider) => HiddenFromWhom(everyone, hider).Any();

        /// <summary>Cover and concealment from terrain only, as the observer sees the hider; out of sight counts as total.</summary>
        public static (CoverLevel Cover, ConcealmentLevel Concealment) Shelter(BattleGrid grid, Combatant observer, Combatant hider)
        {
            var from = grid.SpaceOf(observer);
            var to = grid.SpaceOf(hider);
            if (!observer.Conditions.CanSee || !GridGeometry.LineOfSight(grid, from, to)) return (CoverLevel.None, ConcealmentLevel.Total);
            var cover = Targeting.Cover(grid, observer, from, hider, AttackKind.Melee);
            bool adjacent = GridGeometry.Adjacent(from, to);
            var best = ConcealmentLevel.Total;
            foreach (var p in to.Squares())
            {
                ConcealmentLevel level;
                switch (grid.ObscurementFor(observer, p))
                {
                    case Obscurement.None: level = ConcealmentLevel.None; break;
                    case Obscurement.Light: level = ConcealmentLevel.Partial; break;
                    case Obscurement.Heavy: level = adjacent ? ConcealmentLevel.Partial : ConcealmentLevel.Total; break;
                    default: level = ConcealmentLevel.Total; break;
                }
                if (level < best) best = level;
            }
            return (cover, best);
        }

        /// <summary>Becoming hidden needs superior cover or total concealment (or being out of the observer's sight).</summary>
        public static bool CanBecomeHidden(BattleGrid grid, Combatant observer, Combatant hider)
        {
            var (cover, concealment) = Shelter(grid, observer, hider);
            return cover == CoverLevel.Superior || concealment == ConcealmentLevel.Total;
        }

        /// <summary>Remaining hidden needs at least partial cover or partial concealment.</summary>
        public static bool CanRemainHidden(BattleGrid grid, Combatant observer, Combatant hider)
        {
            var (cover, concealment) = Shelter(grid, observer, hider);
            return cover != CoverLevel.None || concealment != ConcealmentLevel.None;
        }

        /// <summary>The enemies a creature could try to hide from where it stands.</summary>
        public static IEnumerable<Combatant> HideCandidates(BattleGrid grid, IEnumerable<Combatant> everyone, Combatant hider) =>
            everyone.Where(o => o != hider && !o.IsAllyOf(hider) && o.HitPoints.State != LifeState.Dead && grid.IsPlaced(o)
                                && CanBecomeHidden(grid, o, hider));

        /// <summary>The Stealth penalty for the squares moved: more than 2: -5; running: -10.</summary>
        public static int MovePenalty(int squaresMoved, bool ran) => ran ? -10 : squaresMoved > 2 ? -5 : 0;

        /// <summary>
        /// A Stealth check at the end of a move, against each enemy's passive Perception. Enemies it beats, and that the
        /// hider has superior cover or total concealment from, lose sight of it; all others see it.
        /// </summary>
        public static List<string> Hide(BattleGrid grid, IReadOnlyList<Combatant> everyone, Combatant hider, int squaresMoved,
            IRandomProvider random, bool ran = false)
        {
            var log = new List<string>();
            if (!grid.IsPlaced(hider)) return log;
            int modifier = hider.Skill("Stealth") + RacesInCombat.StealthBonus(grid, everyone, hider);
            int penalty = !ran && hider.HasFeat("secret-stride") ? 0 : MovePenalty(squaresMoved, ran);
            int natural = random.NextInclusive(1, 20);
            int result = natural + modifier + penalty;
            var hiddenFrom = new List<string>();
            var seenBy = new List<string>();
            foreach (var o in everyone)
            {
                if (o == hider || o.IsAllyOf(hider) || o.HitPoints.State == LifeState.Dead || !grid.IsPlaced(o)) continue;
                Unhide(hider, o);
                if (CanBecomeHidden(grid, o, hider)
                    && SkillChecksStaysHidden(result, modifier, o.PassivePerception, o.Skill("Perception")))
                {
                    o.AddEffect(new Effect(EffectName, hider.Id, DurationKind.UntilRemoved) { CannotSeeId = hider.Id, HiddenStealth = result, HiddenAttackRolls = hider.AttackRollCount, HiddenRevealingAttacks = hider.RevealingAttackCount }, null);
                    hiddenFrom.Add(o.Id);
                }
                else seenBy.Add(o.Id);
            }
            string pen = penalty != 0 ? $" {penalty:+0;-0} for moving" : "";
            log.Add($"{hider.Id} tries to hide: Stealth d20 {natural} {modifier:+0;-0}{pen} = {result}. "
                    + (hiddenFrom.Count > 0 ? $"Hidden from {string.Join(", ", hiddenFrom)}." : "Not hidden from anyone.")
                    + (hiddenFrom.Count > 0 && seenBy.Count > 0 ? $" Still seen by {string.Join(", ", seenBy)}." : ""));
            return log;
        }

        /// <summary>
        /// Shadow stride: a Stealth check with no penalty for the coming move, against every enemy the creature is hidden from. An enemy
        /// whose passive Perception it beats stays unable to see it, with or without cover; the others find it.
        /// </summary>
        public static List<string> Stride(BattleGrid grid, IReadOnlyList<Combatant> everyone, Combatant hider, IRandomProvider random)
        {
            var log = new List<string>();
            var observers = HiddenFromWhom(everyone, hider).ToList();
            int modifier = hider.Skill("Stealth");
            int natural = random.NextInclusive(1, 20);
            int result = natural + modifier;
            var found = new List<string>();
            foreach (var o in observers)
            {
                if (SkillChecksStaysHidden(result, modifier, o.PassivePerception, o.Skill("Perception")))
                    foreach (var e in HideEffects(o).Where(e => e.CannotSeeId == hider.Id)) e.HiddenStealth = result;
                else
                {
                    Unhide(hider, o);
                    found.Add(o.Id);
                }
            }
            log.Add($"{hider.Id} slips from shadow to shadow: Stealth d20 {natural} {modifier:+0;-0} = {result}."
                    + (found.Count > 0 ? $" Found by {string.Join(", ", found)}." : " Stays hidden."));
            return log;
        }

        /// <summary>
        /// Chameleon: the hider makes a Stealth check when it would lose its cover or concealment. It stays hidden from each observer
        /// whose passive Perception the check beats, until the end of its next turn (<see cref="Effect.ChameleonTurns"/>).
        /// </summary>
        private static void UseChameleon(Combatant hider, List<(Combatant Observer, Effect Hide)> lost, bool onOwnTurn, IRandomProvider random, List<string> log)
        {
            int modifier = hider.Skill("Stealth");
            int natural = random.NextInclusive(1, 20);
            int result = natural + modifier;
            var kept = new List<string>();
            var found = new List<string>();
            foreach (var (o, e) in lost)
            {
                if (SkillChecksStaysHidden(result, modifier, o.PassivePerception, o.Skill("Perception")))
                {
                    e.HiddenStealth = result;
                    e.ChameleonTurns = onOwnTurn ? 2 : 1;
                    kept.Add(o.Id);
                }
                else
                {
                    o.RemoveEffect(e);
                    found.Add(o.Id);
                }
            }
            log.Add($"{hider.Id} blends in (chameleon): Stealth d20 {natural} {modifier:+0;-0} = {result}."
                    + (kept.Count > 0 ? $" Stays hidden from {string.Join(", ", kept)}." : "")
                    + (found.Count > 0 ? $" {string.Join(", ", found)} notices it." : ""));
        }

        /// <summary>
        /// The end of the hider's turn: a creature that used chameleon and has no cover or concealment against an observer is
        /// noticed by it; the chameleon lapses at the end of its next turn.
        /// </summary>
        public static List<string> ChameleonEndOfTurn(BattleGrid grid, IEnumerable<Combatant> everyone, Combatant hider)
        {
            var log = new List<string>();
            foreach (var o in everyone)
            foreach (var e in HideEffects(o).Where(x => x.CannotSeeId == hider.Id && x.ChameleonTurns > 0).ToList())
            {
                if (e.ChameleonTurns == 2) { e.ChameleonTurns = 1; continue; }
                e.ChameleonTurns = 0;
                if (grid.IsPlaced(o) && grid.IsPlaced(hider) && !CanRemainHidden(grid, o, hider))
                {
                    o.RemoveEffect(e);
                    log.Add($"{hider.Id} has no cover or concealment from {o.Id} at the end of its turn and is noticed.");
                }
            }
            return log;
        }

        /// <summary>
        /// A hidden creature moved more than 2 squares: a new Stealth check (-5, or -10 running); any passive Perception that
        /// beats it finds the creature. Its other hiding stays at the new result.
        /// </summary>
        public static List<string> Moved(BattleGrid grid, IReadOnlyList<Combatant> everyone, Combatant hider, int squaresMoved,
            bool ran, IRandomProvider random)
        {
            var log = new List<string>();
            if (MovePenalty(squaresMoved, ran) == 0 || (!ran && hider.HasFeat("secret-stride"))) return log;
            var observers = HiddenFromWhom(everyone, hider).ToList();
            if (observers.Count == 0) return log;
            int modifier = hider.Skill("Stealth");
            int natural = random.NextInclusive(1, 20);
            int result = natural + modifier + MovePenalty(squaresMoved, ran);
            var found = new List<string>();
            foreach (var o in observers)
            {
                if (SkillChecksStaysHidden(result, modifier, o.PassivePerception, o.Skill("Perception")))
                    foreach (var e in HideEffects(o).Where(e => e.CannotSeeId == hider.Id)) e.HiddenStealth = result;
                else
                {
                    Unhide(hider, o);
                    found.Add(o.Id);
                }
            }
            log.Add($"{hider.Id} moves {squaresMoved} squares while hidden: Stealth d20 {natural} {modifier:+0;-0} {MovePenalty(squaresMoved, ran):+0;-0} = {result}."
                    + (found.Count > 0 ? $" Found by {string.Join(", ", found)}." : " Stays hidden."));
            return log;
        }

        /// <summary>Find a hidden creature: a Perception check (minor action) opposed by each hidden creature's Stealth result.</summary>
        public static List<string> Find(BattleGrid grid, IReadOnlyList<Combatant> everyone, Combatant observer, IRandomProvider random)
        {
            var log = new List<string>();
            int modifier = observer.Skill("Perception");
            int natural = random.NextInclusive(1, 20);
            int result = natural + modifier;
            var found = new List<string>();
            var missed = new List<string>();
            foreach (var e in HideEffects(observer).ToList())
            {
                var hider = everyone.FirstOrDefault(x => x.Id == e.CannotSeeId);
                int stealthModifier = hider?.Skill("Stealth") ?? 0;
                // Opposed check: the higher result wins; on a tie, the higher modifier (RC pp. 127–128).
                bool finds = result > e.HiddenStealth.Value || (result == e.HiddenStealth.Value && modifier > stealthModifier);
                if (finds)
                {
                    observer.RemoveEffect(e);
                    found.Add(e.CannotSeeId);
                }
                else missed.Add(e.CannotSeeId);
            }
            log.Add($"{observer.Id} searches: Perception d20 {natural} {modifier:+0;-0} = {result}. "
                    + (found.Count > 0 ? $"Finds {string.Join(", ", found)}." : "Finds no one.")
                    + (missed.Count > 0 && found.Count > 0 ? $" {string.Join(", ", missed)} stays hidden." : ""));
            return log;
        }

        /// <summary>
        /// After each action: hiding ends for a hider that attacked since it hid (a sniper's ranged miss excepted), that
        /// fell unconscious or died, or that lost all cover and concealment from the observer.
        /// </summary>
        public static List<string> Check(BattleGrid grid, IEnumerable<Combatant> everyone, Func<Combatant, bool> useChameleon = null,
            IRandomProvider random = null, Combatant active = null)
        {
            var all = everyone.ToList();
            var log = new List<string>();
            // Invisibility: the creature shows itself by attacking.
            foreach (var o in all)
            foreach (var e in o.Effects.Where(x => x.EndsWhenSeenAttacking).ToList())
            {
                var unseen = all.FirstOrDefault(x => x.Id == e.CannotSeeId);
                if (unseen != null && unseen.AttackRollCount <= e.HiddenAttackRolls) continue;
                o.RemoveEffect(e);
                if (unseen != null) log.Add($"{unseen.Id} attacked and is no longer invisible to {o.Id}.");
            }
            // Chameleon: a hider that loses its cover or concealment can make a Stealth check as an interrupt.
            if (useChameleon != null && random != null)
            {
                var lost = new Dictionary<Combatant, List<(Combatant, Effect)>>();
                foreach (var o in all)
                foreach (var e in HideEffects(o).Where(x => x.ChameleonTurns == 0))
                {
                    var hider = all.FirstOrDefault(x => x.Id == e.CannotSeeId);
                    if (hider == null || hider.HitPoints.State != LifeState.Conscious || !grid.IsPlaced(hider) || o.HitPoints.State == LifeState.Dead || !grid.IsPlaced(o)
                        || AttackedSinceHiding(hider, e) || CanRemainHidden(grid, o, hider)) continue;
                    if (!lost.TryGetValue(hider, out var list)) lost[hider] = list = new List<(Combatant, Effect)>();
                    list.Add((o, e));
                }
                foreach (var kv in lost)
                    if (useChameleon(kv.Key)) UseChameleon(kv.Key, kv.Value, kv.Key == active, random, log);
            }
            foreach (var o in all)
            foreach (var e in HideEffects(o).ToList())
            {
                var hider = all.FirstOrDefault(x => x.Id == e.CannotSeeId);
                string why = hider == null || hider.HitPoints.State != LifeState.Conscious || !grid.IsPlaced(hider) ? "down"
                    : o.HitPoints.State == LifeState.Dead || !grid.IsPlaced(o) ? "gone"
                    : AttackedSinceHiding(hider, e) ? "attacked"
                    : e.ChameleonTurns == 0 && !CanRemainHidden(grid, o, hider) ? "lost cover"
                    : null;
                if (why == null) continue;
                o.RemoveEffect(e);
                if (why == "attacked") log.Add($"{hider.Id} attacked and is no longer hidden from {o.Id}.");
                else if (why == "lost cover") log.Add($"{hider.Id} has no cover or concealment from {o.Id} and is no longer hidden from it.");
            }
            return log;
        }

        private static bool AttackedSinceHiding(Combatant hider, Effect e)
        {
            int revealing = hider.RevealingAttackCount - e.HiddenRevealingAttacks;
            int any = hider.AttackRollCount - e.HiddenAttackRolls;
            return hider.Sniper ? revealing > 0 : any > 0;
        }

        private static void Unhide(Combatant hider, Combatant observer)
        {
            foreach (var old in HideEffects(observer).Where(e => e.CannotSeeId == hider.Id).ToList()) observer.RemoveEffect(old);
        }

        private static bool SkillChecksStaysHidden(int stealthResult, int stealthModifier, int passivePerception, int perceptionModifier)
        {
            if (stealthResult != passivePerception) return stealthResult > passivePerception;
            return perceptionModifier <= stealthModifier;
        }
    }
}
