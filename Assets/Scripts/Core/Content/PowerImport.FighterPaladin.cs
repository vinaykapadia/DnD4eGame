using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Readers for the PHB level 2-10 fighter and paladin powers whose lines the general readers don't cover: sudden surge, into the
    /// fray, come and get it, rain of steel, battle awareness, stalwart guard, divine bodyguard, benign transposition, one stands
    /// alone, crown of glory and radiant pulse (fighter.md PHB pp. 79-84; paladin.md PHB pp. 92-98). Each returns null or false when a
    /// line isn't one of its patterns, so the caller reports a gap as before.
    /// </summary>
    public static partial class PowerImport
    {
        /// <summary>Effect lines that are a move of the user's own: sudden surge (after the attack) and into the fray.</summary>
        private static bool ReadManeuverEffect(string text, PowerDefinition def)
        {
            string t = Regex.Replace(text.Trim(), @"\s+", " ").TrimEnd('.');
            var m = Regex.Match(t, $@"^Move a number of squares equal to your (?<a>{AbilityWord}) modifier \(minimum 1\)$", I);
            if (m.Success && def.Attack != null)
            {
                def.Maneuver = new ManeuverDefinition { DistanceAbility = Ab(m, "a"), MinimumOne = true, After = true };
                return true;
            }
            m = Regex.Match(t, @"^You can move (?<n>\d+) squares, as long as you can end your move adjacent to an enemy$", I);
            if (m.Success && def.Attack == null)
            {
                def.Maneuver = new ManeuverDefinition { Distance = Int(m.Groups["n"]), After = true, EndAdjacentToEnemy = true };
                return true;
            }
            return false;
        }

        /// <summary>Sentences of the fighter and paladin powers listed above; empty list when a sentence only changed a step read before it.</summary>
        private static List<EffectStep> ReadFighterPaladinSentence(string s, PowerDefinition def, List<EffectStep> steps)
        {
            string t = s.Trim().TrimEnd('.');
            var prev = steps.LastOrDefault();
            Match m;
            // Come and get it.
            m = Regex.Match(t, @"^you pull the target up to (?<n>\d+) squares, but only if it can end the pull adjacent to you$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Pull, Distance = Int(m.Groups["n"]), EndsAdjacentToUser = true } };
            m = Regex.Match(t, @"^if the target is adjacent to you after the pull, it takes (?<w>\d)\[W\] damage$", I);
            if (m.Success && prev != null && prev.Kind == StepKind.Pull)
            {
                prev.Steps.Add(new EffectStep { Kind = StepKind.Damage, WeaponDice = Int(m.Groups["w"]) });
                return new List<EffectStep>();
            }
            // Shadow form (warlock.md PHB p. 136).
            if (Regex.IsMatch(t, @"^you assume a shadowy form until the end of the encounter or for 5 minutes$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.ShadowForm, Applies = StepTarget.User } };
            m = Regex.Match(t, @"^in this form you are insubstantial, gain fly (?<n>\d+), and can't take standard actions$", I);
            if (m.Success && prev != null && prev.Kind == StepKind.ShadowForm) { prev.Amount = Int(m.Groups["n"]); return new List<EffectStep>(); }
            if (Regex.IsMatch(t, @"^reverting to your normal form is a minor action$", I) && prev != null && prev.Kind == StepKind.ShadowForm) return new List<EffectStep>();
            // Knight's move.
            if (Regex.IsMatch(t, @"^the target takes a move action as a free action$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AllyMove, Applies = StepTarget.Target } };
            // Villain's nightmare (the leading "until the end of the encounter" is moved to the end by the sentence reader).
            if (Regex.IsMatch(t, @"^(?:until the end of the encounter, )?when you are adjacent to the target and it walks or runs, you can cancel that movement as an immediate interrupt(?: until the end of the encounter)?$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.CancelMovement, Applies = StepTarget.User, Duration = DurationKind.EndOfEncounter } };
            // Guide the charge.
            m = Regex.Match(t, $@"^if the ally hits, he or she adds your (?<a>{AbilityWord}) modifier to the damage roll and pushes the attack's target (?<n>\d+) squares$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.ChargeBoost, Applies = StepTarget.Target, Ability = ParseAbility(m.Groups["a"].Value), Distance = Int(m.Groups["n"]) } };
            m = Regex.Match(t, @"^the ally can shift (?<n>\d+) squares to remain adjacent to the target$", I);
            if (m.Success && prev != null && prev.Kind == StepKind.ChargeBoost) { prev.Amount = Int(m.Groups["n"]); return new List<EffectStep>(); }
            // Iron dragon charge.
            m = Regex.Match(t, @"^(?:until the end of the encounter, )?as an immediate reaction, an ally of your choice within (?<n>\d+) squares of you can charge a target that you charge(?: until the end of the encounter)?$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AlliesMayCharge, Applies = StepTarget.User, Within = Int(m.Groups["n"]), Duration = DurationKind.EndOfEncounter } };
            // Knock them down.
            m = Regex.Match(t, @"^every ally within (?<w>\d+) squares of you can move (?<n>\d+) squares and make a melee basic attack against one target of his or her choice as a free action$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AllyMoveAndAttack, Applies = StepTarget.User, Within = Int(m.Groups["w"]), Distance = Int(m.Groups["n"]) } };
            if (Regex.IsMatch(t, @"^these attacks deal no damage but knock a target prone on a hit$", I) && prev != null && prev.Kind == StepKind.AllyMoveAndAttack)
                return new List<EffectStep>();
            // Crown of glory: a sustained aura around the paladin.
            if (Regex.IsMatch(t, @"^any enemy that starts its turn adjacent to you is slowed until the end of your next turn$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Zone, Zone = new ZoneDefinition
                {
                    Name = "crown of glory", Anchor = ZoneAnchor.Owner,
                    AuraCondition = new EffectStep { Kind = StepKind.Condition, Conditions = { Condition.Slowed }, Duration = DurationKind.EndOfNextTurn },
                } } };
            // Rain of steel.
            m = Regex.Match(t, @"^any enemy that starts its turn adjacent to you takes (?<w>\d)\[W\] damage, as long as you are able to make opportunity attacks$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.StartsTurnAdjacentDamage, Applies = StepTarget.User,
                    WeaponDice = Int(m.Groups["w"]), RequiresOpportunity = true, Duration = DurationKind.EndOfEncounter } };
            // Battle awareness.
            m = Regex.Match(t, @"^you gain a \+(?<n>\d+) bonus to your initiative check$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.InitiativeBonus, Applies = StepTarget.User, Amount = Int(m.Groups["n"]) } };
            if (Regex.IsMatch(t, @"^use this power after rolling your initiative$", I))
            {
                def.Trigger = TriggerKind.InitiativeRolled;
                return new List<EffectStep>();
            }
            // Stalwart guard.
            m = Regex.Match(t, @"^any ally gains a \+(?<n>\d+) shield bonus to AC while adjacent to you$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AdjacentAllyDefense, Applies = StepTarget.User, Amount = Int(m.Groups["n"]),
                    Defense = DefenseKind.AC, Duration = DurationKind.EndOfEncounter } };
            m = Regex.Match(t, @"^if you are using a shield, the bonus increases to \+(?<n>\d+) and applies to Reflex defense as well$", I);
            if (m.Success && prev != null && prev.Kind == StepKind.AdjacentAllyDefense)
            {
                prev.ShieldAmount = Int(m.Groups["n"]);
                return new List<EffectStep>();
            }
            // Divine bodyguard: the ally is the power's target.
            if (Regex.IsMatch(t, @"^choose an ally within \d+ squares of you$", I))
            {
                def.Target = new TargetDefinition { Kind = TargetKind.Ally, Count = 1 };
                return new List<EffectStep>();
            }
            if (Regex.IsMatch(t, @"^you take half that ally['’]s damage until the end of the encounter or until you end the effect as a free action$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Bodyguard, Applies = StepTarget.Target, Duration = DurationKind.EndOfEncounter } };
            if (Regex.IsMatch(t, @"^no power or effect can reduce the damage you take from this power$", I))
                return new List<EffectStep>();
            // Benign transposition.
            if (Regex.IsMatch(t, @"^you and the target swap places$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.TeleportSwap, Applies = StepTarget.Target } };
            if (Regex.IsMatch(t, @"^if an enemy is now within your melee reach, you can make a secondary attack against it$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SecondaryAttack } };
            // One stands alone: "The targets are weakened (save ends)".
            m = Regex.Match(t, @"^the targets are (?<rest>.+)$", I);
            if (m.Success)
            {
                var read = ReadClause("the target is " + m.Groups["rest"].Value);
                if (read != null) return read;
            }
            return null;
        }
    }
}
