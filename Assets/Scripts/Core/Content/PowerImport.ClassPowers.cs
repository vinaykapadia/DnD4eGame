using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DnD4e.Core.Combat;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Readers for the lines of the PHB level 2-10 class powers that the general readers in <see cref="PowerImport"/> don't
    /// cover: ranger multi-attack powers, trigger and interrupt utilities, warlock curses and warlord ally actions.
    /// Each returns null or false when a line isn't one of its patterns, so the caller reports a gap as before.
    /// </summary>
    public static partial class PowerImport
    {
        private static Ability Ab(Match m, string g) => ParseAbility(m.Groups[g].Value);

        /// <summary>Attack lines that also say something about movement, cover or opportunity attacks.</summary>
        private static bool ReadAttackSpecial(string text, PowerDefinition def)
        {
            string t = text.Trim().TrimEnd('.');
            Match m;
            // Hawk's talon (ranger.md): a power bonus equal to Wisdom, and cover and partial concealment don't count.
            m = Regex.Match(t, $@"^(?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) \(melee\) or (?<b>{AbilityWord}) vs\. (?:AC|Fortitude|Reflex|Will) \(ranged\)\. Gain a power bonus to this attack equal to your (?<p>{AbilityWord}) modifier\. Ignore any penalties from cover or concealment \(but not superior cover or total concealment\)$", I);
            if (m.Success)
            {
                def.Attack = new AttackDefinition { Ability = Ab(m, "a"), RangedAbility = Ab(m, "b"), Defense = ParseDefense(m.Groups["d"].Value),
                    PowerBonusAbility = Ab(m, "p"), IgnoreCover = true };
                return true;
            }
            // Close quarters shot.
            m = Regex.Match(t, $@"^(?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will)\. This attack does not provoke opportunity attacks$", I);
            if (m.Success)
            {
                def.Attack = new AttackDefinition { Ability = Ab(m, "a"), Defense = ParseDefense(m.Groups["d"].Value), NoOpportunity = true };
                return true;
            }
            // Two-wolf pounce.
            m = Regex.Match(t, $@"^(?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will), two attacks \(main weapon and off-hand weapon\)$", I);
            if (m.Success)
            {
                def.Attack = new AttackDefinition { Ability = Ab(m, "a"), Defense = ParseDefense(m.Groups["d"].Value), Attacks = 2 };
                return true;
            }
            // Attacks on the run: the move comes before or after the two attacks (the corpus lets it split them; see the notes).
            m = Regex.Match(t, $@"^You can move your speed\. At any point during your move, you can make two (?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) attacks with a melee weapon or two (?<b>{AbilityWord}) vs\. (?:AC|Fortitude|Reflex|Will) attacks with a ranged weapon$", I);
            if (m.Success)
            {
                def.Attack = new AttackDefinition { Ability = Ab(m, "a"), RangedAbility = Ab(m, "b"), Defense = ParseDefense(m.Groups["d"].Value), Attacks = 2 };
                def.Maneuver = new ManeuverDefinition { Speed = true, Before = true, After = true };
                return true;
            }
            return false;
        }

        private static TargetDefinition ReadTargetSpecial(string t)
        {
            if (Regex.IsMatch(t, @"^The attacking creature$", I)) return new TargetDefinition { Kind = TargetKind.Enemy, Count = 1 };
            if (Regex.IsMatch(t, @"^One creature that is your quarry$", I))
                return new TargetDefinition { Kind = TargetKind.Creature, Count = 1, QuarryOnly = true };
            return null;
        }

        /// <summary>Special lines of ranger powers: shifts between attacks, moves that don't provoke.</summary>
        private static bool ReadSpecialSpecial(string plain, PowerDefinition def)
        {
            var m = Regex.Match(plain, $@"^After the first or the second attack, you can shift a number of squares equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
            {
                def.AfterEachAttack.Add(new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Int(m.Groups["n"]),
                    DistanceAbility = Ab(m, "a"), Optional = true, OnceInPower = true });
                return true;
            }
            if (Regex.IsMatch(plain, @"^Before or after these attacks, you can move your speed without provoking opportunity attacks$", I))
            {
                def.Maneuver = new ManeuverDefinition { Speed = true, Before = true, After = true, NoOpportunity = true };
                return true;
            }
            return false;
        }

        /// <summary>
        /// Whole Hit, Miss or Effect sentences of the class powers: damage that differs between the first and the second
        /// attack, per-hit riders of two-attack powers. <paramref name="steps"/> are the steps read so far.
        /// </summary>
        private static List<EffectStep> ReadSentenceSpecial(string s, PowerDefinition def, List<EffectStep> steps)
        {
            string t = s.Trim().TrimEnd('.');
            Match m;
            // "2[W] + Strength modifier damage (main weapon) and 1[W] + Strength modifier damage (off-hand weapon)", "(first shot) ... (second shot)".
            m = Regex.Match(t, @"^(?<a>.+? damage) \((?:main weapon|first shot)\) and (?<b>.+? damage) \((?:off-hand weapon|second shot)\)$", I);
            if (m.Success)
            {
                var first = ReadSingle(m.Groups["a"].Value);
                var second = ReadSingle(m.Groups["b"].Value);
                if (first == null || second == null) return null;
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Conditional, When = StepCondition.FirstAttack, Steps = { first }, Otherwise = { second } } };
            }
            m = Regex.Match(t, @"^with each hit, you push the target (?<n>\d+) squares?$", I);
            if (m.Success) return new List<EffectStep> { new EffectStep { Kind = StepKind.Push, Distance = Int(m.Groups["n"]) } };
            // Thundertusk boar strike: the push of the second hit grows when both attacks hit the same target.
            m = Regex.Match(t, $@"^if both attacks hit the same target, you push the target a number of squares equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success && steps.Count > 0 && steps[steps.Count - 1].Kind == StepKind.Push)
            {
                var small = steps[steps.Count - 1];
                steps.RemoveAt(steps.Count - 1);
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Conditional, When = StepCondition.BothAttacksHitSameTarget,
                    Steps = { new EffectStep { Kind = StepKind.Push, Distance = Int(m.Groups["n"]), DistanceAbility = Ab(m, "a") } }, Otherwise = { small } } };
            }
            // Frenzied skirmish.
            m = Regex.Match(t, @"^if an attack hits, the target is (?<c>dazed) until the end of your next turn$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Condition, Conditions = { ParseCondition(m.Groups["c"].Value) }, Duration = DurationKind.EndOfNextTurn } };
            m = Regex.Match(t, @"^if both attacks hit the same target, it is dazed and (?<c>slowed) until the end of your next turn$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Conditional, When = StepCondition.BothAttacksHitSameTarget,
                    Steps = { new EffectStep { Kind = StepKind.Condition, Conditions = { ParseCondition(m.Groups["c"].Value) }, Duration = DurationKind.EndOfNextTurn } } } };
            // Two-wolf pounce.
            // "You can shift a number of squares equal to 1 + your Wisdom modifier" (yield ground, weave through the fray).
            m = Regex.Match(t, $@"^(?<who>you|the ally) can shift a number of squares equal to (?:(?<n>\d+) \+ )?your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Shift, Applies = m.Groups["who"].Value.ToLowerInvariant() == "you" ? StepTarget.User : StepTarget.TriggerSubject,
                    Distance = m.Groups["n"].Success ? Int(m.Groups["n"]) : 0, DistanceAbility = Ab(m, "a"), Optional = true } };
            // "Gain a +2 power bonus to all defenses until the end of your next turn": the subject "you" is left out.
            if (Regex.IsMatch(t, @"^gain a [+–-]\d+ ", I))
            {
                var read = ReadClause("you " + t);
                if (read != null) return read;
            }
            // "The targets take ongoing 5 fire damage (save ends)" (avernian eruption): the plural of the single-target wording.
            m = Regex.Match(t, @"^the targets take (?<rest>ongoing .*)$", I);
            if (m.Success)
            {
                var read = ReadClause("the target takes " + m.Groups["rest"].Value);
                if (read != null) return read;
            }
            // Unbalancing parry.
            m = Regex.Match(t, @"^you slide the enemy (?<n>\d+) squares into a square adjacent to you and gain combat advantage against it until the end of your next turn$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.Slide, Distance = Int(m.Groups["n"]), EndsAdjacentToUser = true },
                    new EffectStep { Kind = StepKind.Condition, CombatAdvantageToUser = true, Duration = DurationKind.EndOfNextTurn },
                };
            // Inspiring reaction, crescendo of violence.
            m = Regex.Match(t, $@"^you or the ally can spend a healing surge and regain additional hit points equal to your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SpendHealingSurge, Applies = StepTarget.TriggerSubject, Ability = Ab(m, "a") } };
            m = Regex.Match(t, $@"^the ally gains temporary hit points equal to your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.TemporaryHitPoints, Applies = StepTarget.TriggerSubject, Ability = Ab(m, "a") } };
            // Interrupts that change the triggering attack (fighter, paladin, ranger, warlock powers).
            EffectStep Interrupt(AttackInterruptKind k, int amount = 0, Ability? ab = null) =>
                new EffectStep { Kind = StepKind.AttackInterrupt, Applies = StepTarget.User, Interrupt = k, Amount = amount, Ability = ab };
            if (Regex.IsMatch(t, @"^cancel the combat advantage you were about to grant to the attack$", I))
                return new List<EffectStep> { Interrupt(AttackInterruptKind.CancelCombatAdvantage) };
            m = Regex.Match(t, $@"^reduce the damage from the attack by (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success) return new List<EffectStep> { Interrupt(AttackInterruptKind.ReduceDamage, Int(m.Groups["n"]), Ab(m, "a")) };
            if (Regex.IsMatch(t, @"^(?:you take no damage from the attack that just hit you|reduce the attack['’]s damage to 0)$", I))
                return new List<EffectStep> { Interrupt(AttackInterruptKind.NoDamage) };
            if (Regex.IsMatch(t, @"^(?:if the attack targets other creatures, they take damage as normal|this power does not change other effects the attack might cause)$", I))
                return new List<EffectStep>();
            m = Regex.Match(t, @"^however, you are stunned and take a [–-](?<n>\d+) penalty to all defenses until the end of your next turn$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.Condition, Applies = StepTarget.User, Conditions = { Condition.Stunned }, Duration = DurationKind.EndOfNextTurn },
                    new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Amount = -Int(m.Groups["n"]), Duration = DurationKind.EndOfNextTurn },
                };
            if (Regex.IsMatch(t, @"^you are hit by the attack instead$", I))
                return new List<EffectStep> { Interrupt(AttackInterruptKind.TakeHitInstead) };
            if (Regex.IsMatch(t, @"^a close attack or an area attack targeting you automatically hits you, and any of your allies who are also hit take only half damage$", I))
                return new List<EffectStep> { Interrupt(AttackInterruptKind.AutoHitAndHalveAllies) };
            m = Regex.Match(t, $@"^the target takes a penalty to its attack roll for the triggering attack equal to (?<n>\d+) \+ your (?<a>{AbilityWord}) modifier$", I);
            if (m.Success) return new List<EffectStep> { Interrupt(AttackInterruptKind.PenalizeAttack, Int(m.Groups["n"]), Ab(m, "a")) };
            m = Regex.Match(t, @"^gain a \+(?<n>\d+) power bonus to your (?<d>AC|Fortitude|Reflex|Will) defense against the triggering attack$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.User, Defense = ParseDefense(m.Groups["d"].Value),
                    Amount = Int(m.Groups["n"]), PowerBonus = true, ThisAttackOnly = true, Duration = DurationKind.EndOfTurn } };
            m = Regex.Match(t, @"^the ally gains a \+(?<n>\d+) power bonus to (?<d>AC|Fortitude|Reflex|Will) until the end of your next turn$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.TriggerSubject, Defense = ParseDefense(m.Groups["d"].Value),
                    Amount = Int(m.Groups["n"]), PowerBonus = true, Duration = DurationKind.EndOfNextTurn } };
            if (Regex.IsMatch(t, @"^reroll the attack roll, skill check, ability check, or saving throw, using the higher of the two results$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.RollReaction, Applies = StepTarget.User, TakeHigher = true } };
            m = Regex.Match(t, @"^after attacking the primary target, you can shift (?<n>\d+) squares? and make a secondary attack$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Int(m.Groups["n"]), Optional = true },
                    new EffectStep { Kind = StepKind.SecondaryAttack } };
            return null;
        }
    }
}
