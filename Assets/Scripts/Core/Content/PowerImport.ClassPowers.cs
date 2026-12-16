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
            if (ReadSlideThenAttack(t, def)) return true;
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
            if (Regex.IsMatch(t, @"^You and one willing ally$", I)) return new TargetDefinition { Kind = TargetKind.Ally, Count = 1 };
            if (Regex.IsMatch(t, @"^The attacking creature$", I)) return new TargetDefinition { Kind = TargetKind.Enemy, Count = 1 };
            // Come and get it; benign transposition.
            if (Regex.IsMatch(t, @"^Each enemy you can see in the burst$", I)) return new TargetDefinition { Kind = TargetKind.EachEnemy };
            var within = Regex.Match(t, $@"^One ally within a number of squares equal to your (?<a>{AbilityWord}) modifier$", I);
            if (within.Success) return new TargetDefinition { Kind = TargetKind.Ally, Count = 1, WithinAbility = Ab(within, "a") };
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
            // Iron dragon charge.
            if (Regex.IsMatch(plain, @"^You must charge as part of this attack$", I))
            {
                def.Maneuver = new ManeuverDefinition { Before = true, Speed = true, Charge = true };
                return true;
            }
            // One stands alone.
            var alone = Regex.Match(plain, @"^You cannot use this power if any allies are within (?<n>\d+) squares of you$", I);
            if (alone.Success)
            {
                def.NoAlliesWithin = Int(alone.Groups["n"]);
                return true;
            }
            // Close quarters: creature cover isn't modelled, so allies of the target already attack the rogue without penalty.
            if (Regex.IsMatch(plain, @"^Allies of the target creature can attack you without penalty$", I)) return true;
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
            var utility = ReadUtilitySentence(t, def, steps);
            if (utility != null) return utility;
            var lastPowers = ReadLastPowersSentence(t, def, steps);
            if (lastPowers != null) return lastPowers;
            var curse = ReadCurse(t, steps);
            if (curse != null) return curse;
            var ally = ReadWarlordSentence(t, def, steps);
            if (ally != null) return ally;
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

        /// <summary>
        /// Warlock curses with a minor action follow-up (warlock.md PHB pp. 134-135: curse of the bloody fangs, crown of madness,
        /// curse of the black frost, summons of khirad). The first sentence makes the curse's hook step; the next sentences fill in
        /// what the follow-up does. Returns an empty list when a sentence only changed the hook step read before it.
        /// </summary>
        private static List<EffectStep> ReadCurse(string t, List<EffectStep> steps)
        {
            Match m;
            var prev = steps.LastOrDefault();
            bool afterCurse = prev != null && prev.Kind == StepKind.Hook && prev.Hook == EffectHook.MinorActionPower;
            EffectStep Curse() => new EffectStep { Kind = StepKind.Hook, Hook = EffectHook.MinorActionPower, Applies = StepTarget.Target, Duration = DurationKind.SaveEnds };
            if (Regex.IsMatch(t, @"^the target is subjected to (?:bloody fangs|madness) \(save ends\)$", I))
                return new List<EffectStep> { Curse() };
            m = Regex.Match(t, $@"^the first time the target moves on each of its turns it takes (?<d>\d+d\d+) (?<t>{TypeWord}) damage \(save ends\)$", I);
            if (m.Success)
            {
                var c = Curse();
                c.Dice = m.Groups["d"].Value;
                c.Types = Types(m.Groups["t"]);
                return new List<EffectStep> { c };
            }
            m = Regex.Match(t, @"^until the effect ends, you can use a minor action once per round, starting on your next turn, to (?<what>.+)$", I);
            if (m.Success && afterCurse)
            {
                string what = m.Groups["what"].Value;
                var both = Regex.Match(what, @"^deal (?<d>\d+d\d+) damage to the target and each of your enemies adjacent to it$", I);
                if (both.Success)
                {
                    prev.Steps.Add(new EffectStep { Kind = StepKind.Damage, Dice = both.Groups["d"].Value });
                    prev.Steps.Add(new EffectStep { Kind = StepKind.Damage, Dice = both.Groups["d"].Value, Applies = StepTarget.EnemiesAdjacentToTarget });
                    return new List<EffectStep>();
                }
                var one = Regex.Match(what, $@"^deal (?<n>\d+) (?<t>{TypeWord}) damage to the target$", I);
                if (one.Success)
                {
                    prev.Steps.Add(new EffectStep { Kind = StepKind.Damage, Flat = Int(one.Groups["n"]), Types = Types(one.Groups["t"]) });
                    return new List<EffectStep>();
                }
                if (Regex.IsMatch(what, @"^cause the target to make a melee basic attack as a free action against one of its adjacent allies of your choice$", I))
                {
                    prev.Steps.Add(new EffectStep { Kind = StepKind.ForcedBasicAttack });
                    return new List<EffectStep>();
                }
                return null;
            }
            m = Regex.Match(t, $@"^until the end of the encounter, once per round as a minor action, starting on your next turn, you can make an? (?<a>{AbilityWord}) vs\. (?<d>AC|Fortitude|Reflex|Will) attack against the target if it is within range but not necessarily within line of sight$", I);
            if (m.Success)
            {
                var c = Curse();
                c.Duration = DurationKind.EndOfEncounter;
                c.Ability = Ab(m, "a");
                c.Defense = ParseDefense(m.Groups["d"].Value);
                return new List<EffectStep> { c };
            }
            m = Regex.Match(t, @"^on a hit, you teleport the target to an unoccupied square within (?<n>\d+) squares of you$", I);
            if (m.Success && afterCurse && prev.Defense != null)
            {
                prev.Steps.Add(new EffectStep { Kind = StepKind.TeleportTarget, Distance = Int(m.Groups["n"]) });
                return new List<EffectStep>();
            }
            if (Regex.IsMatch(t, @"^on a miss, the effect ends$", I) && afterCurse && prev.Defense != null)
            {
                prev.Otherwise.Add(new EffectStep { Kind = StepKind.EndCurse });
                return new List<EffectStep>();
            }
            return null;
        }

        private static int CountWord(string w) =>
            new[] { "one", "two", "three", "four", "five", "six" }.ToList().IndexOf(w.ToLowerInvariant()) + 1;

        /// <summary>
        /// Warlord ally-action powers and the other class powers whose lines need a step or two of their own (warlord.md PHB pp.
        /// 146-149; warlock.md PHB pp. 134-136). Returns an empty list when a sentence only changed a step read before it, null when
        /// the sentence isn't one of these.
        /// </summary>
        private static List<EffectStep> ReadWarlordSentence(string t, PowerDefinition def, List<EffectStep> steps)
        {
            Match m;
            var prev = steps.LastOrDefault();
            // Get over here (fighter.md PHB p. 78).
            m = Regex.Match(t, @"^you slide the target (?<n>\d+) squares to a square that is adjacent to you$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Slide, Distance = Int(m.Groups["n"]), EndsAdjacentToUser = true } };
            // Spectral ram's Miss line (wizard_part1of2.md PHB p. 163).
            m = Regex.Match(t, @"^you push the target up to (?<n>\d+) squares$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.Push, Distance = Int(m.Groups["n"]) } };
            // Ignoble escape (rogue.md PHB p. 120).
            if (Regex.IsMatch(t, @"^if you are marked, end that condition$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.EndMarked, Applies = StepTarget.User } };
            // Divine power (cleric.md PHB p. 66).
            m = Regex.Match(t, @"^until the end of the encounter, you gain regeneration (?<r>\d+) while you are bloodied, and you and each ally within the burst gain a \+(?<n>\d+) power bonus to AC$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.Regeneration, Applies = StepTarget.User, Amount = Int(m.Groups["r"]), When = StepCondition.UserBloodied, Duration = DurationKind.EndOfEncounter },
                    new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.UserAndAlliesInArea, Defense = DefenseKind.AC, Amount = Int(m.Groups["n"]),
                        PowerBonus = true, Duration = DurationKind.EndOfEncounter },
                };
            // Hold the line.
            m = Regex.Match(t, @"^until the end of your next turn, allies adjacent to you gain a \+(?<n>\d+) power bonus to AC and cannot be pulled, pushed, or slid$", I);
            if (m.Success)
                return new List<EffectStep>
                {
                    new EffectStep { Kind = StepKind.DefenseModifier, Applies = StepTarget.Allies, Within = 1, Defense = DefenseKind.AC, Amount = Int(m.Groups["n"]),
                        PowerBonus = true, Duration = DurationKind.EndOfNextTurn },
                    new EffectStep { Kind = StepKind.NoForcedMovement, Applies = StepTarget.Allies, Within = 1, Duration = DurationKind.EndOfNextTurn },
                };
            // Turning point: the Hit line and the Miss line.
            m = Regex.Match(t, @"^you or one ally within (?<n>\d+) squares(?: of you)? makes a saving throw(?<against> against one effect that the target caused and that a save can end)?$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SavingThrow, Applies = StepTarget.UserOrOneAlly, Within = Int(m.Groups["n"]),
                    AgainstTarget = m.Groups["against"].Success } };
            // Surprise attack.
            m = Regex.Match(t, @"^an ally within (?<n>\d+) squares of you makes a basic attack with combat advantage as a free action against a target of his or her choice$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.AllyFreeBasicAttack, Applies = StepTarget.OneAlly, Within = Int(m.Groups["n"]) } };
            // Surround foe.
            m = Regex.Match(t, @"^you slide one ally adjacent to the target up to (?<n>\d+) squares to another square adjacent to the target$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.SlideAllyAroundTarget, Applies = StepTarget.AllyAdjacentToTarget, Distance = Int(m.Groups["n"]) } };
            if (Regex.IsMatch(t, @"^you can slide the ally through the target['’]s space$", I) && prev != null && prev.Kind == StepKind.SlideAllyAroundTarget)
                return new List<EffectStep>();
            // White raven strike.
            m = Regex.Match(t, @"^one or two allies within (?<n>\d+) squares gain (?<t>\d+) temporary hit points$", I);
            if (m.Success)
                return new List<EffectStep> { new EffectStep { Kind = StepKind.TemporaryHitPoints, Applies = StepTarget.OneAlly, Within = Int(m.Groups["n"]),
                    Count = 2, Amount = Int(m.Groups["t"]) } };
            m = Regex.Match(t, $@"^if you dropped the target to 0 hit points or fewer with this attack, add your (?<a>{AbilityWord}) modifier to the temporary hit points your allies gain$", I);
            if (m.Success && prev != null && prev.Kind == StepKind.TemporaryHitPoints)
            {
                prev.Ability = Ab(m, "a");
                prev.ExtraIfTargetDropped = true;
                return new List<EffectStep>();
            }
            // Ease suffering.
            if (Regex.IsMatch(t, @"^allies ignore ongoing damage on any turn they start adjacent to you, neither taking ongoing damage nor making saving throws to end it$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.IgnoreOngoingNearUser, Applies = StepTarget.User } };
            if (Regex.IsMatch(t, @"^this effect persists until the end of the encounter or for 5 minutes$", I) && prev != null && prev.Kind == StepKind.IgnoreOngoingNearUser)
                return new List<EffectStep>();
            // Fey switch.
            if (Regex.IsMatch(t, @"^you and your ally trade spaces$", I))
                return new List<EffectStep> { new EffectStep { Kind = StepKind.TeleportSwap } };
            // Warlock's leap: the first sentence is a plain teleport.
            if (Regex.IsMatch(t, @"^you do not need line of sight to the destination, but if you attempt to teleport to a space you can['’]t occupy, you don['’]t move$", I))
            {
                var tp = steps.LastOrDefault(s => s.Kind == StepKind.Teleport);
                if (tp == null) return null;
                tp.NoSight = true;
                return new List<EffectStep>();
            }
            // Thief of five fates.
            m = Regex.Match(t, @"^until the effect ends, the target takes a [–-](?<n>\d+) penalty to attack rolls and saving throws, and gains vulnerable (?<v>\d+) to all damage$", I);
            if (m.Success && prev != null && prev.Kind == StepKind.FateCurse)
            {
                prev.Amount = Int(m.Groups["n"]);
                prev.Flat = Int(m.Groups["v"]);
                return new List<EffectStep>();
            }
            m = Regex.Match(t, @"^the effect ends after (?<c>\w+) instances of the target making an attack roll, making a saving throw, or taking damage$", I);
            if (m.Success && prev != null && prev.Kind == StepKind.FateCurse)
            {
                prev.Count = CountWord(m.Groups["c"].Value);
                return new List<EffectStep>();
            }
            m = Regex.Match(t, @"^in addition, the target is subjected to the curse of five fates, but it ends after (?<c>\w+) instances$", I);
            var fates = def.Hit.FirstOrDefault(s => s.Kind == StepKind.FateCurse);
            if (m.Success && fates != null)
            {
                var weaker = fates.Copy();
                weaker.Count = CountWord(m.Groups["c"].Value);
                return new List<EffectStep> { weaker };
            }
            return null;
        }
    }
}
