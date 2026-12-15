using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Readers for the big conjurations and dispel magic (Brief 13): Bigby's icy grasp (wizard_part1of2.md), astral defenders and
    /// knights of unyielding valor (cleric.md), and dispel magic (wizard_part1of2.md). Each returns false or null when a line
    /// isn't one of its patterns, so the general readers go on as before.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §5 "Conjuration (RC p. 117)", "Zone (RC p. 121)".
    /// </summary>
    public static partial class PowerImport
    {
        private static readonly Dictionary<string, int> CountWords = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            { ["two"] = 2, ["three"] = 3, ["four"] = 4, ["five"] = 5 };

        /// <summary>"One conjuration or zone" (dispel magic).</summary>
        private static TargetDefinition ReadConjurationTarget(string t) =>
            Regex.IsMatch(t, @"^One conjuration or zone$", I) ? new TargetDefinition { Kind = TargetKind.ConjurationOrZone, Count = 1 } : null;

        /// <summary>"Intelligence vs. the Will defense of the creator of the conjuration or the zone" (dispel magic).</summary>
        private static bool ReadDispelAttack(string text, PowerDefinition def)
        {
            var m = Regex.Match(text.Trim().TrimEnd('.'), $@"^(?<a>{AbilityWord}) vs\. the (?<d>AC|Fortitude|Reflex|Will) defense of the creator of the conjuration or the zone$", I);
            if (!m.Success) return false;
            def.Attack = new AttackDefinition { Ability = Ab(m, "a"), Defense = ParseDefense(m.Groups["d"].Value) };
            return true;
        }

        /// <summary>
        /// The Effect line of Bigby's icy grasp, astral defenders or knights of unyielding valor: a <see cref="StepKind.Zone"/> step
        /// holding the conjurations. False if the line is none of them.
        /// </summary>
        private static bool ReadBigConjuration(IReadOnlyList<string> sentences, PowerDefinition def, List<string> gaps)
        {
            Match m;
            var zone = new ZoneDefinition { Conjuration = true };
            string first = sentences[0];
            if ((m = Regex.Match(first, @"^You conjure a 5-foot-tall (?<n>hand of ice) in an unoccupied square within range$", I)).Success)
            {
                zone.Name = m.Groups["n"].Value.ToLowerInvariant();
                zone.IdleWhileHolding = true;
            }
            else if ((m = Regex.Match(first, @"^You conjure (?<c>two|three|four|five) (?<n>[a-z ]+?), each occupying 1 square within range$", I)).Success)
            {
                zone.Count = CountWords[m.Groups["c"].Value];
                string name = m.Groups["n"].Value.ToLowerInvariant();
                zone.Name = name.EndsWith("s", StringComparison.Ordinal) ? name.Substring(0, name.Length - 1) : name;
            }
            else return false;

            foreach (var s in sentences.Skip(1))
            {
                Match n;
                if (Regex.IsMatch(s, @"^The hand lasts until the end of your next turn$", I)) zone.Lasts = ZoneLasts.Sustained;
                else if (Regex.IsMatch(s, @"^When the hand appears, it immediately makes the following attack$", I)) zone.AttacksWhenCreated = true;
                else if ((n = Regex.Match(s, @"^While the hand persists and doesn't have a creature grabbed, you can use a (?<a>standard|move|minor) action to command it to make the attack again or a (?<b>standard|move|minor) action to move it up to (?<d>\d+) squares$", I)).Success)
                {
                    zone.AttackAction = (PowerAction)Enum.Parse(typeof(PowerAction), n.Groups["a"].Value, true);
                    zone.MoveAction = (PowerAction)Enum.Parse(typeof(PowerAction), n.Groups["b"].Value, true);
                    zone.MoveDistance = Int(n.Groups["d"]);
                }
                // Astral defenders.
                else if ((n = Regex.Match(s, $@"^The conjured [a-z ]+ don't attack normally, but whenever an opportunity attack would be provoked from a conjured [a-z ]+, the [a-z ]+ makes an? (?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) attack$", I)).Success)
                {
                    zone.AttackOnProvoke = true;
                    zone.EndAdjacentAttack = new AttackDefinition { Ability = Ab(n, "a"), Defense = ParseDefense(n.Groups["d"].Value) };
                }
                else if ((n = Regex.Match(s, $@"^On a hit, the attack deals (?<d>\d+d\d+) \+ (?<a>{AbilityWord}) modifier (?<t>{TypeWord}) damage$", I)).Success && zone.AttackOnProvoke)
                    zone.EndAdjacentHit = new EffectStep { Kind = StepKind.Damage, Dice = n.Groups["d"].Value, Ability = Ab(n, "a"), Types = Types(n.Groups["t"]) };
                else if ((n = Regex.Match(s, @"^You can move one [a-z ]+ or both a total of (?<d>\d+) squares as a move action$", I)).Success)
                {
                    zone.MoveDistance = Int(n.Groups["d"]);
                    zone.MoveGroupTotal = true;
                }
                else if (Regex.IsMatch(s, @"^Creatures can move through the spaces occupied by the [a-z ]+$", I)) zone.PassThrough = true;
                else if (Regex.IsMatch(s, @"^The [a-z ]+ last until the end of the encounter$", I)) zone.Lasts = ZoneLasts.Encounter;
                // Knights of unyielding valor.
                else if ((n = Regex.Match(s, @"^As a move action, you can move any of the (?<n>[a-z]+?)s? (?<d>\d+) squares$", I)).Success)
                {
                    zone.MoveDistance = Int(n.Groups["d"]);
                    zone.Name = Regex.Replace(zone.Name ?? "", @"\w+$", n.Groups["n"].Value.ToLowerInvariant()); // "ghostly warrior" -> "ghostly knight"
                }
                else if (Regex.IsMatch(s, @"^They can't attack or be attacked or damaged, and they last until the end of the encounter$", I)) zone.Lasts = ZoneLasts.Encounter;
                else if (Regex.IsMatch(s, @"^Enemies can't enter a square occupied by a conjured [a-z ]+, but allies can move through the [a-z' ]+ spaces as if the [a-z ]+ were allies$", I))
                {
                    zone.BlocksEnemies = true;
                    zone.PassThrough = true;
                }
                else if (Regex.IsMatch(s, @"^The conjured [a-z ]+ grant cover to allies but not enemies$", I)) zone.CoverForAllies = true;
                else gaps.Add($"effect: '{s}'");
            }
            if (zone.AttackOnProvoke && zone.EndAdjacentHit == null) gaps.Add("effect: the soldiers' opportunity attack deals no damage");
            def.Effect.Add(new EffectStep { Kind = StepKind.Zone, Applies = StepTarget.User, Zone = zone });
            return true;
        }

        /// <summary>
        /// A line of Bigby's icy grasp's or dispel magic's Hit or Sustain text that only sets a flag on the power's conjuration
        /// (or on dispel magic): the steps it reads (possibly none), or null if it isn't one of them.
        /// </summary>
        private static List<EffectStep> ReadConjurationSentence(string s, PowerDefinition def)
        {
            var zone = def.Effect.FirstOrDefault(x => x.Kind == StepKind.Zone)?.Zone;
            if (zone != null && Regex.IsMatch(s, @"^The hand uses your Fortitude or Reflex if the target attempts to escape$", I)) return new List<EffectStep>(); // the default escape DC (Grabs.EscapeCheck)
            if (zone != null && Regex.IsMatch(s, @"^You can end the grab as a free action$", I))
            {
                zone.ReleaseAsFree = true;
                return new List<EffectStep>();
            }
            if (def.Target.Kind == TargetKind.ConjurationOrZone)
            {
                if (Regex.IsMatch(s, @"^The conjuration or the zone is destroyed$", I)) return new List<EffectStep> { new EffectStep { Kind = StepKind.DispelZone, Applies = StepTarget.User } };
                if (Regex.IsMatch(s, @"^All its effects end, including those that normally last until a target saves$", I)) return new List<EffectStep>();
            }
            return null;
        }

        /// <summary>"the hand grabs the target": the conjuration grabs, not the user.</summary>
        private static List<EffectStep> ReadConjurationGrab(string clause) =>
            Regex.IsMatch(clause, @"^the hand grabs the target$", I)
                ? new List<EffectStep> { new EffectStep { Kind = StepKind.Grab, Applies = StepTarget.Target, ByConjuration = true } } : null;

        /// <summary>
        /// "The hand persists until the end of your next turn, and a creature grabbed by the hand takes 1d8 + Intelligence modifier cold
        /// damage" (Bigby's icy grasp, Sustain Minor).
        /// </summary>
        private static bool ReadConjurationSustain(string s, ZoneDefinition zone)
        {
            var m = Regex.Match(s, $@"^The hand persists until the end of your next turn, and a creature grabbed by the hand takes (?<d>\d+d\d+) \+ (?<a>{AbilityWord}) modifier (?<t>{TypeWord}) damage$", I);
            if (!m.Success) return false;
            zone.SustainGrabDamage = new EffectStep { Kind = StepKind.Damage, Dice = m.Groups["d"].Value, Ability = Ab(m, "a"), Types = Types(m.Groups["t"]) };
            return true;
        }
    }
}
