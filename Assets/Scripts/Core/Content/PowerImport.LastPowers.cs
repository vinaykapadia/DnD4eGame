using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Readers for the last PHB level 1-10 powers that didn't run: the ranger's expeditious stride, open the range and undaunted
    /// stride (ranger.md PHB pp. 108-109), the cleric's rune of peace, weapon of the gods and astral refuge (cleric.md PHB pp. 65-67),
    /// the rogue's close quarters (rogue.md PHB p. 122) and the wizard's arcane gate (wizard_part1of2.md PHB p. 163).
    /// A reader returns null when the text isn't one of its sentences, and an empty list when the sentence only explains a step.
    /// </summary>
    public static partial class PowerImport
    {
        private static List<EffectStep> ReadLastPowersSentence(string t, PowerDefinition def, List<EffectStep> steps)
        {
            Match m;
            var none = new List<EffectStep>();
            // Expeditious stride.
            m = Regex.Match(t, @"^until the end of your next turn, your speed increases by (?<n>\d+), and when you shift, you can shift (?<s>\d+) additional squares?$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.SpeedModifier, Applies = StepTarget.User, Amount = Int(m.Groups["n"]), Duration = DurationKind.EndOfNextTurn },
                    new EffectStep { Kind = StepKind.ShiftBonus, Applies = StepTarget.User, Amount = Int(m.Groups["s"]), Duration = DurationKind.EndOfNextTurn },
                };
            // Undaunted stride (a stance: it lasts for the encounter).
            if (Regex.IsMatch(t, @"^your movement is not hindered by difficult terrain$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.IgnoreDifficultTerrain, Applies = StepTarget.User, Duration = DurationKind.EndOfEncounter } };
            // Open the range.
            m = Regex.Match(t, $@"^you can shift (?<s>\d+) square and then move a number of squares equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Int(m.Groups["s"]), Optional = true },
                    new EffectStep { Kind = StepKind.FreeMove, Applies = StepTarget.User, Distance = Int(m.Groups["n"]), DistanceAbility = Ab(m, "a"), Optional = true },
                };
            if (Regex.IsMatch(t, @"^you can['’]t end your move adjacent to the triggering enemy$", I) && steps.Count > 0 && steps[steps.Count - 1].Kind == StepKind.FreeMove)
            {
                steps[steps.Count - 1].NotAdjacentToTrigger = true;
                return none;
            }
            // Rune of peace's miss.
            if (Regex.IsMatch(t, @"^the target cannot attack you until the end of your next turn$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.CannotAttack, Applies = StepTarget.Target, AgainstUser = true, Duration = DurationKind.EndOfNextTurn } };
            // Weapon of the gods.
            m = Regex.Match(t, $@"^until the end of the encounter, all attacks made with the weapon deal an extra (?<d>\d+d\d+) (?<t>{TypeWord}) damage$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.WeaponBlessing, Applies = StepTarget.Target, Dice = m.Groups["d"].Value, Types = Types(m.Groups["t"]),
                    Duration = DurationKind.EndOfEncounter } };
            m = Regex.Match(t, @"^when the weapon hits an enemy, the enemy takes a [–-](?<n>\d+) penalty to AC until the end of the weapon wielder['’]s next turn$", I);
            if (m.Success && steps.Count > 0 && steps[steps.Count - 1].Kind == StepKind.WeaponBlessing)
            {
                steps[steps.Count - 1].Amount = Int(m.Groups["n"]);
                return none;
            }
            // Astral refuge.
            m = Regex.Match(t, @"^the target is whisked away to a place of safety in the Astral Sea for (?<n>\d+) rounds$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AstralRefuge, Applies = StepTarget.Target, Count = Int(m.Groups["n"]), Duration = DurationKind.EndOfEncounter } };
            if (Regex.IsMatch(t, @"^(?:while there, the target can spend a healing surge each round but cannot take any other actions|at the end of the effect, the target reappears in the space he or she left or, if the space is not vacant, in the nearest unoccupied space)$", I))
                return none;
            // Close quarters: the move into a big creature's space (the power is Personal, but it needs an adjacent enemy to enter).
            if (Regex.IsMatch(t, @"^Move into the space of an adjacent creature larger than you and at least Large in size\. \(It gets its usual opportunity attack against you as you leave an adjacent square\.\) You gain combat advantage against the creature, and it takes a [–-]4 penalty to attack rolls against you$", I))
            {
                def.Range = new RangeDefinition { Kind = RangeKind.Melee, Distance = 1 };
                def.Target = new TargetDefinition { Kind = TargetKind.Enemy, Count = 1 };
                return new List<EffectStep> { new EffectStep { Kind = StepKind.ShareSpace, Applies = StepTarget.Target } };
            }
            if (Regex.IsMatch(t, @"^When the creature moves, you move along with it, staying in the same portion of the creature['’]s space$", I)
                || Regex.IsMatch(t, @"^The creature can make a Strength or Dexterity vs\. Reflex attack \(as a standard action with no penalty\) to slide you 1 square into an adjacent square and end this effect$", I))
                return none;
            // Arcane gate.
            if (Regex.IsMatch(t, @"^You create a dimensional rift between the two target squares that lasts until the end of your next turn$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Zone, Applies = StepTarget.User, Zone = new ZoneDefinition
                    { Conjuration = true, Portal = true, Count = 2, Name = "rift end", Lasts = ZoneLasts.EndOfYourNextTurn } } };
            if (Regex.IsMatch(t, @"^(?:Any creature that enters one of the target squares can move to the other target square as if it were adjacent to that square|A creature cannot pass through the rift if either square is occupied by another creature)$", I))
                return none;
            return null;
        }

        /// <summary>A clause of a Hit or Miss sentence of these powers.</summary>
        private static List<EffectStep> ReadLastPowersClause(string c)
        {
            // Rune of peace's hit.
            if (Regex.IsMatch(c, @"^the target cannot attack \(save ends\)$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.CannotAttack, Applies = StepTarget.Target, Duration = DurationKind.SaveEnds } };
            return null;
        }

        /// <summary>The Target line of these powers.</summary>
        private static TargetDefinition ReadLastPowersTarget(string t)
        {
            // Weapon of the gods: a weapon held by you or an ally (the creature that holds it is the target).
            if (Regex.IsMatch(t, @"^One held weapon$", I)) return new TargetDefinition { Kind = TargetKind.SelfOrAlly };
            if (Regex.IsMatch(t, @"^Two unoccupied squares$", I)) return new TargetDefinition { Kind = TargetKind.None };
            return null;
        }
    }
}
