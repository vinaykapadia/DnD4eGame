using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// Barbarian and warden features, rages and guardian forms in an attack. Ref: Docs/RulesCorpus/
    /// 04_character_creation_and_classes/05_classes_primal_psionic_shadow/barbarian.md "Barbarian (PHB2 pp. 48–65)" and
    /// warden.md "Warden (PHB2 pp. 152–169)"; each power's own text is in Assets/Content/powers.
    /// </summary>
    public static partial class PowerResolver
    {
        private sealed partial class Context
        {
            /// <summary>Who was up and unbloodied before this use of the power touched them.</summary>
            private readonly Dictionary<Combatant, (LifeState State, bool Bloodied)> _before = new Dictionary<Combatant, (LifeState, bool)>();

            /// <summary>The level of the rage power rage strike expended.</summary>
            private int _rageStrikeLevel;

            private bool Melee => _power.Range?.AttackKind == AttackKind.Melee;

            private int Apart(Combatant a, Combatant b) => Targeting.Range(_grid, _grid.SpaceOf(a), _grid.SpaceOf(b));

            private IEnumerable<Combatant> EnemiesBeside(Combatant c, int within = 1) =>
                _grid.Combatants.Where(x => !x.IsAllyOf(c) && x != c && x.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(x)
                                            && Apart(c, x) <= within).ToList();

            private void PrimalAttackBonus(Combatant target, TargetResult tr, List<(int Value, string Why)> parts)
            {
                _before[target] = (target.HitPoints.State, target.HitPoints.IsBloodied);
                void Add(int value, string why)
                {
                    if (value == 0) return;
                    tr.AttackBonus += value;
                    parts.Add((value, why));
                }
                foreach (var e in _user.Effects.Where(x => x.Primal != null).ToList())
                {
                    var h = e.Primal;
                    switch (h.Def.Trick)
                    {
                        case PrimalTrick.AttackWithAdvantage: if (_combatAdvantage) Add(h.Amount, e.Name); break;
                        case PrimalTrick.AttackVsMarked: if (target.MarkedBy == _user.Id) Add(h.Amount, e.Name); break;
                        case PrimalTrick.AttackVsWeakened:
                            if (target.HitPoints.IsBloodied || target.ActiveOngoingDamage().Count > 0) Add(h.Amount, e.Name);
                            break;
                        case PrimalTrick.ChargeAttack: if (_options != null && _options.Charge) Add(h.Amount, e.Name); break;
                        case PrimalTrick.AttackPerBloodied:
                            if (_grid.IsPlaced(_user))
                                Add(_grid.Combatants.Count(c => c != _user && _grid.IsPlaced(c) && c.HitPoints.IsBloodied
                                                                && c.HitPoints.State != LifeState.Dead && Apart(_user, c) <= 3), e.Name);
                            break;
                        case PrimalTrick.AttackPerEnemy:
                            Add(_grid.Combatants.Count(c => !c.IsAllyOf(_user) && _grid.IsPlaced(c) && c.HitPoints.State == LifeState.Conscious), e.Name);
                            break;
                    }
                }
                // Wildblood: a marked enemy's extra penalty against anyone but the warden who used second wind.
                foreach (var e in PrimalFeatures.Holds(_user, PrimalTrick.PenaltyVsOthers))
                    if (e.SourceId != target.Id && _user.MarkedBy == e.SourceId) Add(-e.Primal.Amount, e.Name);
            }

            /// <summary>Extra damage on a hit from rages, forms and stances.</summary>
            private int PrimalExtraDamage(Combatant target, bool crit, List<string> notes)
            {
                int total = 0;
                void Add(int value, string why)
                {
                    if (value <= 0) return;
                    total += value;
                    notes.Add($"+{value} {why}");
                }
                bool atWill = _power.Kind == PowerKind.Attack && _power.Usage == PowerUsage.AtWill;
                // Deadly Rage (PHB2 p. 184): +1 damage while raging, +2 at 11th level, +3 at 21st.
                if (_user.HasFeat("deadly-rage") && PrimalFeatures.Raging(_user)) Add(_user.Level >= 21 ? 3 : _user.Level >= 11 ? 2 : 1, "Deadly Rage");
                foreach (var e in _user.Effects.Where(x => x.Primal != null).ToList())
                {
                    var h = e.Primal;
                    if (h.Def.MeleeOnly && !Melee) continue;
                    switch (h.Def.Trick)
                    {
                        case PrimalTrick.Damage: Add(h.Amount, e.Name); break;
                        case PrimalTrick.DamageVsBloodied: if (target.HitPoints.IsBloodied) Add(h.Amount, e.Name); break;
                        case PrimalTrick.BloodiedBoost:
                            if (Melee && (target.HitPoints.IsBloodied || _user.HitPoints.IsBloodied)) Add(h.Amount, e.Name);
                            break;
                        case PrimalTrick.AtWillDamage: if (atWill) Add(h.Amount, e.Name); break;
                        case PrimalTrick.AtWillWeaponDie:
                            if (atWill && _weapon != null && _weapon.Damage != null)
                            {
                                var die = DiceExpression.Parse(_weapon.Damage);
                                Add(crit ? die.Maximum : die.Roll(_random).Total, e.Name);
                            }
                            break;
                        case PrimalTrick.DamageVsAdjacentAtStart:
                            if (h.Adjacent != null && h.Adjacent.Contains(target.Id)) Add(h.Amount, e.Name);
                            break;
                        case PrimalTrick.OnHitProne: if (Melee && target.Conditions.Has(Condition.Prone)) Add(h.Amount, e.Name); break;
                    }
                }
                return total;
            }

            /// <summary>What an attack sets off: rages, guardian forms, rampage and feral might.</summary>
            private void PrimalAfterAttack(Combatant target, TargetResult tr, AttackRollResult roll, AttackKind kind)
            {
                if (target == _user || target.IsAllyOf(_user)) return;
                bool melee = kind == AttackKind.Melee;
                var before = _before.TryGetValue(target, out var b) ? b : (State: target.HitPoints.State, Bloodied: target.HitPoints.IsBloodied);
                bool dropped = before.State == LifeState.Conscious && target.HitPoints.State != LifeState.Conscious;

                if (roll.IsHit) PrimalOnHit(target, melee);
                else if (_user.Effects.Any(e => e.Primal?.Def.Trick == PrimalTrick.MissStrike)
                         && PrimalFeatures.OncePerRound(_user, "Miss strike", _turnId))
                    FreeStrike(_user, null, "a miss");

                // The attacker hit or missed a creature holding thorns or a counter.
                if (roll.IsHit && melee)
                    foreach (var e in PrimalFeatures.Holds(target, PrimalTrick.Thorns))
                    {
                        Burn(_user.Id, e.Primal.Amount, e.Primal.Def.Types, e.Name);
                        if (e.Primal.Def.Prone && _user.HitPoints.State == LifeState.Conscious) _user.SetProne(true);
                    }
                if (_grid.IsPlaced(_user) && _grid.IsPlaced(target) && Apart(target, _user) <= 1
                    && target.Effects.Any(e => e.Primal?.Def.Trick == PrimalTrick.Counter) && target.ImmediateActionAvailable
                    && target.Id != _turnId && target.HitPoints.State == LifeState.Conscious && target.MeleeBasicAttack != null)
                {
                    target.ImmediateActionAvailable = false;
                    FreeStrike(target, _user, "an immediate reaction");
                }

                // Thaneborn Triumph's bonus is for one attack against the bloodied enemy.
                var thane = target.Effects.FirstOrDefault(e => e.Name == "Thaneborn Triumph" && e.SourceId != null);
                if (thane != null) target.RemoveEffect(thane);
                if (_user.Has(ClassFeature.ThanebornTriumph) && !before.Bloodied && target.HitPoints.IsBloodied
                    && target.HitPoints.State == LifeState.Conscious && _user.AbilityModifier(Ability.Charisma) > 0)
                {
                    target.AddEffect(new Effect("Thaneborn Triumph", _user.Id, DurationKind.EndOfEncounter)
                        { BonusToAttacksAgainst = _user.AbilityModifier(Ability.Charisma) }, _turnId);
                }

                // Rampage: once a round, a critical hit with a barbarian attack power grants a free melee basic attack.
                if (roll.Outcome == AttackOutcome.CriticalHit && _user.Has(ClassFeature.Rampage) && _power.Owner == "barbarian"
                    && PrimalFeatures.OncePerRound(_user, "Rampage", _turnId))
                    FreeStrike(_user, null, "rampage");

                if (dropped) PrimalOnDrop();
            }

            private void PrimalOnHit(Combatant target, bool melee)
            {
                bool alive = target.HitPoints.State == LifeState.Conscious;
                foreach (var e in _user.Effects.Where(x => x.Primal != null).ToList())
                {
                    var h = e.Primal;
                    if (h.Def.MeleeOnly && !melee) continue;
                    switch (h.Def.Trick)
                    {
                        case PrimalTrick.OnHitTemporaryHitPoints:
                            _user.HitPoints.GainTemporary(h.Amount);
                            Log.Add($"{_user.Id} gains {h.Amount} temporary hit points ({e.Name}).");
                            break;
                        case PrimalTrick.OnHitProne:
                            if (melee && alive && !target.Conditions.Has(Condition.Prone)) { target.SetProne(true); Log.Add($"{target.Id} is knocked prone ({e.Name})."); }
                            break;
                        case PrimalTrick.ProneWithAdvantage:
                            if (melee && alive && _combatAdvantage && !target.Conditions.Has(Condition.Prone)) { target.SetProne(true); Log.Add($"{target.Id} is knocked prone ({e.Name})."); }
                            break;
                        case PrimalTrick.ChargeProne:
                            if (alive && _options != null && _options.Charge) { target.SetProne(true); Log.Add($"{target.Id} is knocked prone ({e.Name})."); }
                            break;
                        case PrimalTrick.OnHitPush:
                            if (melee && alive)
                            {
                                ForcedMove(new EffectStep { Kind = StepKind.Push, Distance = 2 }, target);
                                if (NextToWall(target)) Burn(target.Id, h.Amount, DamageTypes.None, e.Name);
                            }
                            break;
                        case PrimalTrick.OnHitSlide:
                            if (melee && alive) ForcedMove(new EffectStep { Kind = StepKind.Slide, Distance = 2 }, target);
                            break;
                        case PrimalTrick.AtWillPush:
                            if (alive && _power.Kind == PowerKind.Attack && _power.Usage == PowerUsage.AtWill && !_power.Hit.Any(s => s.Kind == StepKind.Push))
                                ForcedMove(new EffectStep { Kind = StepKind.Push, Distance = 1 }, target);
                            break;
                        case PrimalTrick.Splash:
                            if (melee && PrimalFeatures.OncePerRound(_user, "Splash", _turnId) && _grid.IsPlaced(target))
                                foreach (var foe in _grid.Combatants.Where(c => !c.IsAllyOf(_user) && c != target && _grid.IsPlaced(c)
                                             && c.HitPoints.State == LifeState.Conscious && Apart(c, target) <= 1).ToList())
                                    Burn(foe.Id, h.Amount, h.Def.Types, e.Name);
                            break;
                    }
                }
            }

            private bool NextToWall(Combatant c)
            {
                if (!_grid.IsPlaced(c)) return false;
                var space = _grid.SpaceOf(c);
                for (int x = space.X - 1; x <= space.X + space.Width; x++)
                for (int y = space.Y - 1; y <= space.Y + space.Height; y++)
                {
                    var at = new GridPos(x, y);
                    if (!_grid.InBounds(at) || _grid[at].Blocking) return true;
                }
                return false;
            }

            private void PrimalOnDrop()
            {
                if (_user.Has(ClassFeature.RagebloodVigor))
                {
                    int amount = (_user.Level >= 21 ? 10 : _user.Level >= 11 ? 5 : 0) + (_user.HasFeat("improved-rageblood-vigor") ? 5 : 0)
                        + Math.Max(0, _user.AbilityModifier(Ability.Constitution));
                    _user.HitPoints.GainTemporary(amount);
                    Log.Add($"{_user.Id} gains {amount} temporary hit points (Rageblood Vigor).");
                }
                if (_user.Effects.Any(e => e.Primal?.Def.Trick == PrimalTrick.KillStrike)
                    && PrimalFeatures.OncePerRound(_user, "Kill strike", _turnId))
                    FreeStrike(_user, null, "a fallen enemy");
                var roar = _user.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.YouDropEnemy && p.Effect.Any(s => s.Kind == StepKind.DefenseModifier));
                if (roar != null && CanOffer(_user, roar) && _grid.IsPlaced(_user))
                {
                    var foes = EnemiesBeside(_user, roar.Range.Size).ToList();
                    if (foes.Count > 0 && ChoicesOf(_user) is IPowerChoices pick
                        && pick.UseFeature(_user, $"{roar.Name}: {foes.Count} enemies take -2 to all defenses?"))
                    {
                        if (_user.Powers.IsRegistered(roar.Id)) _user.Powers.TryUse(roar.Id);
                        foreach (var foe in foes)
                            foe.AddEffect(new Effect($"{roar.Name} (-2 defenses)", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                                { DefenseModifier = -2 }, _turnId);
                        Log.Add($"{_user.Id} uses {roar.Name}.");
                    }
                }
                // Swift charge: the session carries the charge out once this attack is over.
                var rush = _user.PowerDefinitions.FirstOrDefault(p => p.Id == "barbarian-swift-charge");
                if (rush != null && CanOffer(_user, rush) && !_user.Effects.Any(e => e.Name == PrimalSwiftCharge))
                    _user.AddEffect(new Effect(PrimalSwiftCharge, _user.Id, DurationKind.EndOfTurn, _user.Id) { Beneficial = true }, _turnId);
            }

            /// <summary>A melee basic attack as a free action or reaction, against <paramref name="victim"/> or the weakest enemy in reach.</summary>
            private void FreeStrike(Combatant who, Combatant victim, string why)
            {
                var basic = who.MeleeBasicAttack;
                if (basic == null || who.HitPoints.State != LifeState.Conscious || !who.Conditions.CanTakeActions) return;
                if (victim == null)
                    victim = _grid.Combatants.Where(c => !c.IsAllyOf(who) && c != who && c.HitPoints.State == LifeState.Conscious
                                                         && CheckUse(_grid, who, basic, new[] { c }) == null)
                        .OrderBy(c => c.HitPoints.Current).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();
                if (victim == null || CheckUse(_grid, who, basic, new[] { victim }) != null) return;
                var sub = Resolve(_grid, who, basic, new[] { victim }, _random, ChoicesOf(who) ?? _choices, _turnId,
                    new ResolveOptions { ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                if (!sub.Used) return;
                sub.Log.Insert(0, $"{who.Id} makes a melee basic attack against {victim.Id} ({why}).");
                _outcome.FollowUps.Add(new FollowUpAttack { User = who, Outcome = sub });
            }

            private void ApplyPrimal(EffectStep step, Combatant who)
            {
                if (who == null || step.Primal == null) return;
                if (step.Primal.Trick == PrimalTrick.RageStrike) { RageStrike(step, who); return; }
                if (step.Primal.Trick == PrimalTrick.DamagePerAdjacentEnemy)
                {
                    int adjacent = _grid.Combatants.Count(c => c != _user && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                        && GridGeometry.Adjacent(_grid.SpaceOf(_user), _grid.SpaceOf(c)));
                    if (adjacent > 0) Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.Damage, Flat = adjacent * step.Primal.Amount } }, who, crit: false, fromMiss: false);
                    return;
                }
                var duration = step.Duration == DurationKind.SaveEnds ? DurationKind.EndOfEncounter : step.Duration;
                PrimalFeatures.Start(who, step.Primal, _power.Id, _power.Name, duration, _turnId);
            }

            /// <summary>"Damage depends on the level of the rage power you expend" (rage strike, PHB2 p. 50 with errata).</summary>
            private void RageStrike(EffectStep step, Combatant target)
            {
                if (_rageStrikeLevel == 0)
                {
                    var rages = _user.PowerDefinitions.Where(p => p.Owner == "barbarian" && p.Usage == PowerUsage.Daily
                            && p.Keywords.Any(k => string.Equals(k, "Rage", StringComparison.OrdinalIgnoreCase))
                            && _user.Powers.IsRegistered(p.Id) && _user.Powers.IsAvailable(p.Id))
                        .OrderBy(p => p.Level).ToList();
                    if (rages.Count == 0) return;
                    int pick = 0;
                    if (rages.Count > 1 && ChoicesOf(_user) is IPowerChoices chooser)
                        pick = chooser.ChooseOption(_user, "Rage Strike: which rage power do you expend?", rages.Select(p => p.Name).ToList());
                    var spent = rages[Math.Max(0, Math.Min(rages.Count - 1, pick))];
                    _user.Powers.TryUse(spent.Id);
                    _rageStrikeLevel = spent.Level;
                    Log.Add($"{_user.Id} expends {spent.Name}.");
                }
                int dice = _rageStrikeLevel >= 29 ? 9 : _rageStrikeLevel >= 25 ? 8 : _rageStrikeLevel >= 19 ? 7 : _rageStrikeLevel >= 15 ? 6
                    : _rageStrikeLevel >= 9 ? 5 : _rageStrikeLevel >= 5 ? 4 : 3;
                var damage = new EffectStep { Kind = StepKind.Damage, WeaponDice = dice, Ability = Ability.Strength };
                if (step.Primal.Amount == 1)
                {
                    var saved = _hitSteps;
                    _hitSteps = new List<EffectStep> { damage };
                    Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.HalfDamage } }, target, crit: false, fromMiss: true);
                    _hitSteps = saved;
                }
                else Apply(new List<EffectStep> { damage }, target, crit: _critical, fromMiss: false);
            }

            private const string PrimalSwiftCharge = "Swift Charge ready";
        }
    }
}
