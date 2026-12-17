using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// The avenger's powers and features in an attack. Ref: Docs/RulesCorpus/04_character_creation_and_classes/04_classes_divine/avenger.md
    /// "Avenger Class Features (PHB2 p. 32)" and the PHB2 power entries; each power's own text is in Assets/Content/powers/avenger.json.
    /// </summary>
    public static partial class PowerResolver
    {
        private sealed partial class Context
        {
            /// <summary>Divine guidance, and the sigil of carceri's automatic misses, after an attack roll.</summary>
            private AttackRollResult AvengerAfterRoll(Combatant target, TargetResult tr, AttackRollResult roll)
            {
                var caged = AvengerFeatures.Hold(_user, AvengerTrick.Carceri);
                if (caged != null && roll.IsHit && _grid.IsPlaced(_user) && _grid.IsPlaced(target)
                    && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(target)) > 5)
                {
                    Log.Add($"{_user.Id} can't reach {target.Id} from within the sigil: the attack misses.");
                    return new AttackRollResult(roll.Natural, tr.AttackBonus, tr.Defense, roll.CriticalRangeMin, AttackOutcome.Miss);
                }
                // Protected Isolation: +1 AC while adjacent to the oath target (PHB2 p. 191).
                if (roll.IsHit && !roll.AutomaticHit && tr.Defense >= roll.Total && target.HasFeat("protected-isolation")
                    && AvengerFeatures.OathTarget(target) is string close && NextTo(target, close) && _power.Attack?.Defense == DefenseKind.AC)
                    return AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense + 1, CritMin(target));
                // Blood Oath: +1 to all defenses against the oath target (PHB2 p. 45). Immortal Foe: immortals take -2 (p. 175).
                int ward = (target.Has(ClassFeature.BloodOath) && AvengerFeatures.OathTarget(target) == _user.Id ? 1 : 0)
                    + (target.Has(ClassFeature.ImmortalFoe) && Immortal(_user) ? 2 : 0);
                if (roll.IsHit && !roll.AutomaticHit && ward > 0 && roll.Total < tr.Defense + ward)
                    return AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense + ward, CritMin(target));
                if (roll.IsHit || target.IsAllyOf(_user) || !_grid.IsPlaced(_user)) return roll;
                foreach (var avenger in _grid.Combatants.Where(a => a != _user && a.IsAllyOf(_user) && a.HitPoints.State == LifeState.Conscious
                             && _grid.IsPlaced(a) && AvengerFeatures.OathTarget(a) == target.Id && a.Id != _turnId).ToList())
                {
                    if (Targeting.Range(_grid, _grid.SpaceOf(avenger), _grid.SpaceOf(_user)) > 10) continue;
                    var guidance = avenger.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.AllyAttacksOathTarget && CanOffer(avenger, p));
                    if (guidance == null) continue;
                    if (!(ChoicesOf(avenger) is IPowerChoices guide)
                        || !guide.UseFeature(avenger, $"{guidance.Name}: {_user.Id} makes a second attack roll against {target.Id} ({roll.Total} missed; immediate interrupt)?")) continue;
                    avenger.ImmediateActionAvailable = false;
                    if (avenger.Powers.IsRegistered(guidance.Id)) avenger.Powers.TryUse(guidance.Id);
                    var second = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    Log.Add($"{avenger.Id} uses {guidance.Name}: {_user.Id} rolls again ({second.Natural}).");
                    return second.Total > roll.Total || second.IsHit ? second : roll;
                }
                return roll;
            }

            /// <summary>What an attack sets off for avengers: censure of retribution, auras, bonds and the oath's sigils.</summary>
            private void AvengerAfterAttack(Combatant target, TargetResult tr, AttackRollResult roll, AttackKind kind, List<EffectStep> hit)
            {
                if (target == _user || target.IsAllyOf(_user)) return;
                bool melee = kind == AttackKind.Melee;

                // Bone Crusher: a daily attack power's hit gives -2 AC until the end of the user's next turn (PHB2 p. 44).
                if (roll.IsHit && _user.Has(ClassFeature.BoneCrusher) && _power.Usage == PowerUsage.Daily && target.HitPoints.State != LifeState.Dead)
                    target.AddEffect(new Effect("Bone Crusher (-2 AC)", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                        { DefenseModifier = -2, DefenseOnly = DefenseKind.AC }, _turnId);

                // Bloodied Might: the first time bloodied, radiant visage comes back (PHB2 p. 46).
                if (target.Has(ClassFeature.BloodiedMight) && target.HitPoints.IsBloodied && !target.Effects.Any(x => x.Name == "Bloodied Might used"))
                {
                    target.AddEffect(new Effect("Bloodied Might used", target.Id, DurationKind.EndOfEncounter) { Beneficial = true }, _turnId);
                    const string visage = "unveiled-visage-radiant-visage";
                    if (target.Powers.IsRegistered(visage) && !target.Powers.IsAvailable(visage))
                    {
                        target.Powers.Recharge(visage);
                        Log.Add($"{target.Id} regains Radiant Visage (Bloodied Might).");
                    }
                }

                // Censure of Retribution: a hit from any enemy but the oath target builds a damage bonus against it (cumulative).
                if (roll.IsHit && target.Has(ClassFeature.CensureOfRetribution) && AvengerFeatures.OathTarget(target) is string sworn && sworn != _user.Id)
                {
                    int bonus = Math.Max(0, target.AbilityModifier(Ability.Intelligence));
                    if (bonus > 0)
                    {
                        target.AddEffect(new Effect("Censure of Retribution", target.Id, DurationKind.EndOfNextTurn, target.Id)
                            { DamageModifier = bonus, AgainstId = sworn, ModifierType = BonusType.Untyped, Beneficial = true }, _turnId);
                        Log.Add($"{target.Id} gains +{bonus} damage against {sworn} (Censure of Retribution).");
                    }
                }

                // Guaranteed Retribution: and +1 to attack rolls against it (PHB2 p. 185, errata: untyped).
                if (roll.IsHit && target.HasFeat("guaranteed-retribution") && AvengerFeatures.OathTarget(target) is string marked && marked != _user.Id)
                {
                    foreach (var old in target.Effects.Where(x => x.Name == "Guaranteed Retribution").ToList()) target.RemoveEffect(old);
                    target.AddEffect(new Effect("Guaranteed Retribution", target.Id, DurationKind.EndOfNextTurn, target.Id)
                        { AttackModifier = 1, AgainstId = marked, Beneficial = true }, _turnId);
                }

                // Invigorating Pursuit: hitting the oath target with a charge gives +2 AC and damage (PHB2 p. 187).
                if (roll.IsHit && _options != null && _options.Charge && _user.HasFeat("invigorating-pursuit") && AvengerFeatures.OathTarget(_user) == target.Id)
                    _user.AddEffect(new Effect("Invigorating Pursuit", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                        { DefenseModifier = 2, DefenseOnly = DefenseKind.AC, DamageModifier = 2, Beneficial = true }, _turnId);

                // Avalanche Action: the action point's hits push the target Intelligence-modifier squares.
                if (roll.IsHit && _user.Effects.FirstOrDefault(x => x.Avenger?.Trick == AvengerTrick.Avalanche) is Effect slide
                    && slide.Avenger.Amount > 0 && target.HitPoints.State != LifeState.Dead)
                    ForcedMove(new EffectStep { Kind = StepKind.Push, Distance = slide.Avenger.Amount }, target);

                // Effects the avenger (the target of this attack) is holding.
                foreach (var e in target.Effects.Where(x => x.Avenger != null).ToList())
                {
                    var h = e.Avenger;
                    if (h.Trick == AvengerTrick.BondRadiant && !h.Flag && h.OtherId != _user.Id)
                    {
                        h.Flag = true;
                        Burn(h.OtherId, h.Amount, DamageTypes.Radiant, e.Name);
                    }
                    else if (h.Trick == AvengerTrick.AuraAttackedOrEndsAdjacent || h.Trick == AvengerTrick.AuraFury && melee)
                        Burn(_user.Id, h.Amount, h.Types, e.Name);
                    else if (h.Trick == AvengerTrick.SacredDuel && roll.IsHit && h.OtherId != _user.Id)
                        Burn(h.OtherId, h.Amount, h.Types, e.Name);
                }

                // The attacker is the one an avenger's effect watches.
                foreach (var e in _user.Effects.Where(x => x.Avenger != null && x.Avenger.OtherId == target.Id && x.Avenger.Trick == AvengerTrick.OnAttacksMe).ToList())
                {
                    _user.RemoveEffect(e);
                    var stunned = new Effect(e.Name, target.Id, DurationKind.EndOfNextTurn, _user.Id).With(e.Avenger.Conditions);
                    _user.AddEffect(stunned, _turnId);
                    Log.Add($"{_user.Id} is {string.Join(", ", e.Avenger.Conditions).ToLowerInvariant()} ({e.Name}).");
                }

                // Sacred duel ends when the avenger attacks anyone else.
                foreach (var e in _user.Effects.Where(x => x.Avenger?.Trick == AvengerTrick.SacredDuel && x.Avenger.OtherId != target.Id).ToList())
                    _user.RemoveEffect(e);

                // Sigil of damnation: an avenger encounter attack that misses the target still deals half damage.
                if (!roll.IsHit && _power.Owner == "avenger" && _power.Usage == PowerUsage.Encounter
                    && _user.Effects.Any(x => x.Avenger?.Trick == AvengerTrick.DamnationHalf && x.Avenger.OtherId == target.Id))
                    Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.HalfDamage } }, target, crit: false, fromMiss: true);

                // Wrath of the divine: "An enemy scores a critical hit against you".
                if (roll.Outcome == AttackOutcome.CriticalHit && AvengerFeatures.OathTarget(target) is string oathed)
                {
                    var foe = _grid.Combatants.FirstOrDefault(c => c.Id == oathed && c.HitPoints.State != LifeState.Dead);
                    var wrath = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.EnemyCritsYou && CanOffer(target, p));
                    int dealt = tr.Damage.Sum(d => d.Final);
                    if (foe != null && wrath != null && dealt > 0 && _grid.IsPlaced(foe) && _grid.IsPlaced(target)
                        && Targeting.Range(_grid, _grid.SpaceOf(target), _grid.SpaceOf(foe)) <= 10
                        && ChoicesOf(target) is IPowerChoices angry && angry.UseFeature(target, $"{wrath.Name}: {foe.Id} takes {dealt} radiant damage?"))
                    {
                        target.ImmediateActionAvailable = false;
                        if (target.Powers.IsRegistered(wrath.Id)) target.Powers.TryUse(wrath.Id);
                        Burn(foe.Id, dealt, DamageTypes.Radiant, wrath.Name);
                    }
                }
            }

            private static bool Immortal(Combatant c) => c.Keywords.Any(k => string.Equals(k, "immortal", StringComparison.OrdinalIgnoreCase));

            private bool NextTo(Combatant c, string otherId) =>
                _grid.IsPlaced(c) && _grid.Combatants.FirstOrDefault(x => x.Id == otherId) is Combatant o && _grid.IsPlaced(o)
                && GridGeometry.Adjacent(_grid.SpaceOf(c), _grid.SpaceOf(o));

            private void Burn(string id, int amount, DamageTypes types, string why)
            {
                var victim = _grid.Combatants.FirstOrDefault(c => c.Id == id && c.HitPoints.State != LifeState.Dead);
                if (victim == null || amount <= 0) return;
                var r = victim.TakeDamage(new DamageInstance(amount, types, DamageSource.Other));
                Log.Add($"{victim.Id} takes {r.Final} damage ({why}).");
            }

            /// <summary>Attack bonuses printed on an avenger power's Attack line.</summary>
            private void AvengerAttackBonus(Combatant target, TargetResult tr, List<(int Value, string Why)> parts)
            {
                int bonus = 0;
                if (_power.Id == "avenger-whirling-blades" && NoEnemyNextTo(target)) bonus = 2;
                else if (_power.Id == "avenger-death-stroke" && NoEnemyNextTo(target)) bonus = 4;
                else if (_power.Id == "avenger-inevitable-end" && _user.Has(ClassFeature.CensureOfPursuit))
                    bonus = Math.Max(0, _user.AbilityModifier(Ability.Dexterity));
                if (bonus == 0) return;
                tr.AttackBonus += bonus;
                parts.Add((bonus, _power.Name));
            }

            /// <summary>"If no enemy is adjacent to the target."</summary>
            private bool NoEnemyNextTo(Combatant target) => _grid.IsPlaced(target) && !_grid.Combatants.Any(c => c != target && c != _user
                && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                && GridGeometry.Adjacent(_grid.SpaceOf(c), _grid.SpaceOf(target)));

            /// <summary>Oath of consuming light and temple of light: extra dice on the avenger's hits against the target.</summary>
            private int AvengerExtraDamage(Combatant target, bool crit, List<string> notes)
            {
                int total = 0;
                foreach (var e in target.Effects.Where(x => x.Avenger?.Trick == AvengerTrick.DivineExtra && x.Avenger.OtherId == _user.Id))
                {
                    var dice = DiceExpression.Parse(e.Avenger.Dice);
                    int rolled = crit ? dice.Maximum : dice.Roll(_random).Total;
                    total += rolled;
                    notes.Add($"+{rolled} {e.Name}");
                }
                if (_user.Has(ClassFeature.FinishingTechnique) && _combatAdvantage && target.HitPoints.IsBloodied)
                {
                    var die = DiceExpression.Parse("1d6");
                    int rolled = crit ? die.Maximum : die.Roll(_random).Total;
                    total += rolled;
                    notes.Add($"+{rolled} Finishing Technique");
                }
                if (_user.Has(ClassFeature.ImmortalFoe) && Immortal(target))
                {
                    int wis = Math.Max(0, _user.AbilityModifier(Ability.Wisdom));
                    total += wis;
                    notes.Add($"+{wis} Immortal Foe");
                }
                var next = _user.Effects.FirstOrDefault(x => x.Avenger?.Trick == AvengerTrick.NextDamage && x.Avenger.OtherId == target.Id);
                if (next != null)
                {
                    total += next.Avenger.Amount;
                    notes.Add($"+{next.Avenger.Amount} {next.Name}");
                    _user.RemoveEffect(next);
                }
                return total;
            }

            /// <summary>Bloodthirsty Hammer: a bloodied creature can be moved 2 squares farther (PHB2 p. 44).</summary>
            private EffectStep Bloodthirsty(EffectStep step, Combatant who)
            {
                if (who == null || !who.HitPoints.IsBloodied || !_user.Has(ClassFeature.BloodthirstyHammer)) return step;
                var longer = step.Copy();
                longer.Distance += 2;
                return longer;
            }

            /// <summary>Applies one of the avenger's special steps.</summary>
            private void ApplyAvenger(EffectStep step, Combatant who, Combatant target)
            {
                if (who == null) return;
                // A rider amount of -1: "Censure of ...: <the whole effect>", only with that censure.
                if (step.Rider?.Amount == -1 && !_user.Has(step.Rider.Feature)) return;
                // "Censure of Retribution: the radiant damage equals 5 + your Intelligence modifier": the rider adds the ability.
                int amount = step.Amount + (step.Ability != null ? Math.Max(0, _user.AbilityModifier(step.Ability.Value)) : 0)
                    + (step.Rider?.ExtraAbility != null && _user.Has(step.Rider.Feature) ? Math.Max(0, _user.AbilityModifier(step.Rider.ExtraAbility.Value)) : 0);
                var types = step.Types;

                // An effect held by the avenger about the target.
                void OnUser(AvengerTrick trick, string what, string other = null)
                {
                    foreach (var old in _user.Effects.Where(x => x.Avenger?.Trick == trick && x.Name == EffectName(what)).ToList()) _user.RemoveEffect(old);
                    _user.AddEffect(new Effect(EffectName(what), _user.Id, step.Duration, _user.Id)
                    {
                        Beneficial = true,
                        Avenger = new AvengerHold { Trick = trick, OtherId = other ?? target?.Id, Amount = amount, Types = types, Dice = step.Dice, Conditions = step.Conditions.ToArray(), PowerId = _power.Id },
                    }, _turnId);
                }
                // An effect on the target itself (a save ends it, or it runs out at the end of the target's turn).
                void OnTarget(AvengerTrick trick, string what)
                {
                    if (target == null || target.HitPoints.State == LifeState.Dead) return;
                    target.AddEffect(new Effect(EffectName(what), _user.Id, step.Duration, Holder(step, target))
                    {
                        Avenger = new AvengerHold { Trick = trick, OtherId = _user.Id, Amount = amount, Types = types, Dice = step.Dice, Conditions = step.Conditions.ToArray(), PowerId = _power.Id },
                    }, _turnId);
                }

                switch (step.Trick)
                {
                    case AvengerTrick.Crusade:
                        if (AvengerFeatures.OathTarget(_user) is string crusade)
                            who.AddEffect(new Effect(EffectName("sworn crusade"), _user.Id, step.Duration, _user.Id)
                                { Beneficial = true, Avenger = new AvengerHold { Trick = AvengerTrick.Crusade, OtherId = crusade } }, _turnId);
                        break;
                    case AvengerTrick.SetOath:
                        AvengerFeatures.SwearOath(_user, who, _turnId);
                        Log.Add($"{_user.Id} swears an oath of enmity against {who.Id}.");
                        // Onslaught of Enmity: shift 2 squares closer to the target (PHB2 p. 191).
                        if (_user.HasFeat("onslaught-of-enmity") && _grid.IsPlaced(who) && !NextTo(_user, who.Id))
                            Shift(new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = 2, EndsAdjacentToTarget = false, Optional = true }, who, _user);
                        break;
                    case AvengerTrick.AuraAttackedOrEndsAdjacent:
                    case AvengerTrick.AuraEndsAdjacent:
                    case AvengerTrick.AuraFury:
                        OnUser(step.Trick, "aura");
                        break;
                    case AvengerTrick.AuraAroundTarget:
                        OnUser(step.Trick, "halo");
                        break;
                    case AvengerTrick.BondShift:
                    case AvengerTrick.InevitableEnd:
                    case AvengerTrick.MoveOrBurn:
                    case AvengerTrick.DeathAura:
                    case AvengerTrick.DivineExtra:
                    case AvengerTrick.Carceri:
                    case AvengerTrick.WindsSlide:
                        OnTarget(step.Trick, step.Trick == AvengerTrick.Carceri ? "sigil" : "bond");
                        break;
                    case AvengerTrick.OnAttacksMe:
                        OnTarget(step.Trick, "shield of the avenger");
                        break;
                    case AvengerTrick.BondRadiant:
                    case AvengerTrick.Pursue:
                    case AvengerTrick.FinalDuel:
                    case AvengerTrick.SacredDuel:
                    case AvengerTrick.DamnationHalf:
                    case AvengerTrick.NextDamage:
                        OnUser(step.Trick, "oath");
                        break;
                    case AvengerTrick.TeleportAdjacent:
                        if (target == null || !_grid.IsPlaced(_user) || !_grid.IsPlaced(target) || _grid.SpaceOf(_user).X < 0) break;
                        var square = SquareNextTo(_grid, _user, target, 50);
                        if (square != null)
                        {
                            _grid.Place(_user, square.Value);
                            Log.Add($"{_user.Id} teleports next to {target.Id}.");
                        }
                        break;
                    case AvengerTrick.SecondTakesSame:
                    {
                        int dealt = _outcome.Targets.LastOrDefault(t => t.Target == target)?.Damage.Sum(d => d.Rolled) ?? 0;
                        if (dealt <= 0 || !_grid.IsPlaced(_user)) break;
                        var others = _grid.Combatants.Where(c => c != target && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)).ToList();
                        if (others.Count == 0) break;
                        var second = others.Count == 1 ? others[0] : _choices?.ChooseCreature(_user, others) ?? others[0];
                        Burn(second.Id, dealt, DamageTypes.Psychic, _power.Name);
                        break;
                    }
                }
            }
        }
    }
}
