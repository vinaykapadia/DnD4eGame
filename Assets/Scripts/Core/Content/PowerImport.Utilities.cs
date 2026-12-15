using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Readers for the rogue and wizard powers of levels 2-10 that hide, disguise or ward a creature (rogue.md PHB pp. 119-122;
    /// wizard_part1of2.md PHB pp. 162-164): knockout, walking wounded, clever riposte, deadly positioning, fleeting ghost, chameleon,
    /// certain freedom, shadow stride, invisibility, blur, mirror image and resistance. Each reader returns null when the text
    /// isn't one of its sentences, and an empty list when the sentence only explains a step read before it.
    /// </summary>
    public static partial class PowerImport
    {
        private static readonly DamageTypes[] ResistableTypes =
        {
            DamageTypes.Acid, DamageTypes.Cold, DamageTypes.Fire, DamageTypes.Force, DamageTypes.Lightning,
            DamageTypes.Necrotic, DamageTypes.Poison, DamageTypes.Psychic, DamageTypes.Radiant, DamageTypes.Thunder,
        };

        /// <summary>Deadly positioning's attack line: "You slide the target 3 squares to a square adjacent to you, and then make a Dexterity vs. AC attack."</summary>
        private static bool ReadSlideThenAttack(string text, PowerDefinition def)
        {
            var m = Regex.Match(text.Trim().TrimEnd('.'), $@"^You slide the target (?<n>\d+) squares to a square adjacent to you, and then make an? (?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) attack$", I);
            if (!m.Success) return false;
            def.Attack = new AttackDefinition { Ability = Ab(m, "a"), Defense = ParseDefense(m.Groups["d"].Value) };
            def.BeforeAttack.Add(new EffectStep { Kind = StepKind.Slide, Applies = StepTarget.Target, Distance = Int(m.Groups["n"]), EndsAdjacentToUser = true });
            return true;
        }

        /// <summary>A clause (part of a Hit or Miss sentence) of these powers.</summary>
        private static List<EffectStep> ReadUtilityClause(string c)
        {
            // Knockout.
            if (Regex.IsMatch(c, @"^the target is knocked unconscious \(save ends\)$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Condition, Conditions = { Condition.Unconscious }, Duration = DurationKind.SaveEnds, EndsOnDamage = true } };
            return null;
        }

        /// <summary>A whole sentence of these powers.</summary>
        private static List<EffectStep> ReadUtilitySentence(string t, PowerDefinition def, List<EffectStep> steps)
        {
            Match m;
            var none = new List<EffectStep>();
            // Knockout: "If the unconscious target takes any damage, it is no longer unconscious."
            if (Regex.IsMatch(t, @"^if the unconscious target takes any damage, it is no longer unconscious$", I)) return none;
            // Walking wounded.
            if (Regex.IsMatch(t, @"^until the end of the encounter, if the target moves more than half its speed in a single action, it falls prone at the end of its movement$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.ProneIfMovesFar, Applies = StepTarget.Target, Duration = DurationKind.EndOfEncounter } };
            // Clever riposte.
            if (Regex.IsMatch(t, $@"^until the end of the encounter, the target takes damage equal to your (?<a>{AbilityWord}) modifier each time it attacks you, and you can shift 1 square as an immediate reaction after such an attack$", I))
            {
                m = Regex.Match(t, $@"your (?<a>{AbilityWord}) modifier", I);
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.DamagedWhenAttacksHookCreature, Applies = StepTarget.Target,
                    Ability = Ab(m, "a"), Duration = DurationKind.EndOfEncounter } };
            }
            // Deadly positioning.
            if (Regex.IsMatch(t, @"^until the end of the encounter, as long as you are adjacent to the target, you slide the target 1 square before making a melee attack against it$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.SlidesTargetBeforeMeleeAttack, Applies = StepTarget.User,
                    Distance = 1, Duration = DurationKind.EndOfEncounter } };
            // Fleeting ghost: the move comes first, then the check.
            if (Regex.IsMatch(t, @"^you can move your speed and make a Stealth check$", I))
            {
                def.Maneuver = new ManeuverDefinition { Speed = true, Before = true };
                return new List<EffectStep> { new EffectStep { Kind = StepKind.StealthCheck, Applies = StepTarget.User } };
            }
            if (Regex.IsMatch(t, @"^you do not take the normal penalty from movement on this check$", I)) return none;
            // Shadow stride: the check comes first, then the move to a sheltered square.
            if (Regex.IsMatch(t, @"^make a Stealth check and then move up to your speed to a square where you have cover or concealment$", I))
            {
                def.Maneuver = new ManeuverDefinition { Speed = true, After = true, EndsInShelter = true };
                return new List<EffectStep> { new EffectStep { Kind = StepKind.StealthCheck, Applies = StepTarget.User, Stride = true } };
            }
            if (Regex.IsMatch(t, @"^(?:you take no penalty to the check if you move more than 2 squares|unless the check fails to beat an enemy['’]s passive Perception, you remain hidden during the move, even if you have no cover or concealment during it)$", I))
                return none;
            // Chameleon: the Stealth check is made when the power is offered (Stealth.Check); these sentences only describe it.
            if (def.Trigger == TriggerKind.HiddenLosesCover)
            {
                if (Regex.IsMatch(t, @"^make a Stealth check$", I))
                    return new List<EffectStep> { new EffectStep { Kind = StepKind.StealthCheck, Applies = StepTarget.User } };
                if (Regex.IsMatch(t, @"^until the end of your next turn, you remain hidden if a creature that has a clear line of sight to you does not beat your check result with its Perception check$", I)
                    || Regex.IsMatch(t, @"^if at the end of your turn you do not have cover or concealment against a creature, that creature automatically notices you$", I))
                    return none;
            }
            // Certain freedom.
            if (Regex.IsMatch(t, @"^you automatically succeed on an Acrobatics check to escape from a grab or to escape from restraints$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.EscapeGrab, Applies = StepTarget.User } };
            // Invisibility.
            if (Regex.IsMatch(t, @"^the target is invisible until the end of your next turn$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Invisible, Applies = StepTarget.Target, Duration = DurationKind.EndOfNextTurn } };
            if (Regex.IsMatch(t, @"^if the target attacks, the target becomes visible$", I)) return none;
            // Blur.
            m = Regex.Match(t, @"^until the end of the encounter, you gain a \+(?<n>\d+) power bonus to all defenses, and enemies (?<d>\d+) or more squares away from you cannot see you$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Amount = Int(m.Groups["n"]), PowerBonus = true, Duration = DurationKind.EndOfEncounter },
                    new EffectStep { Kind = StepKind.UnseenBeyond, Applies = StepTarget.User, Distance = Int(m.Groups["d"]), Duration = DurationKind.EndOfEncounter },
                };
            // Mirror image.
            m = Regex.Match(t, @"^(?<w>three|two|four) duplicate images of yourself appear in your space, and you gain a \+(?<n>\d+) power bonus to AC$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.MirrorImage, Applies = StepTarget.User, Count = CountWord(m.Groups["w"].Value),
                    Amount = Int(m.Groups["n"]), Duration = DurationKind.EndOfEncounter } };
            if (Regex.IsMatch(t, @"^(?:each time an attack misses you, one of your duplicate images disappears and the bonus granted by this power decreases by 2|when the bonus reaches 0, all your images are gone and the power ends|otherwise, the effect lasts for 1 hour)$", I))
                return none;
            // Resistance.
            m = Regex.Match(t, $@"^against a particular damage type chosen by you, the target gains resistance equal to your level \+ your (?<a>{AbilityWord}) modifier until the end of the encounter or for 5 minutes$", I);
            if (m.Success)
            {
                var step = new EffectStep { Kind = StepKind.GainResistance, Applies = StepTarget.Target, Ability = Ab(m, "a"), Duration = DurationKind.EndOfEncounter };
                foreach (var type in ResistableTypes) step.Options.Add(new EffectStep { Kind = StepKind.GainResistance, Types = type });
                return new List<EffectStep> { step };
            }
            if (Regex.IsMatch(t, @"^choose the damage type from the following list: (?:\w+, )+or \w+$", I)) return none;
            return null;
        }
    }
}
