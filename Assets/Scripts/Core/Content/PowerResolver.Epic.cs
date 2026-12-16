using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// The pieces the epic tier's powers need (levels 21-30). Ref: Docs/RulesCorpus/04_character_creation_and_classes, the class
    /// files' level 22-29 power entries; each power's own text is in Assets/Content/powers.
    /// </summary>
    public static partial class PowerResolver
    {
        /// <summary>A free square next to <paramref name="to"/> for <paramref name="who"/>, within <paramref name="reach"/> squares of where it is.</summary>
        internal static GridPos? SquareNextTo(BattleGrid grid, Combatant who, Combatant to, int reach)
        {
            if (!grid.IsPlaced(who) || !grid.IsPlaced(to)) return null;
            var there = grid.SpaceOf(to);
            var here = grid.PositionOf(who);
            int side = who.Size.SpaceSide();
            GridPos? best = null;
            int bestDistance = int.MaxValue;
            for (int x = there.X - side; x <= there.Right + 1; x++)
                for (int y = there.Y - side; y <= there.Bottom + 1; y++)
                {
                    var pos = new GridPos(x, y);
                    var space = BattleGrid.SpaceAt(who, pos);
                    if (!grid.InBounds(space) || space.Overlaps(there) || grid.AnyBlocking(space) || grid.OccupantsOf(space, who).Any()) continue;
                    if (!GridGeometry.Adjacent(space, there)) continue;
                    int d = Math.Max(Math.Abs(pos.X - here.X), Math.Abs(pos.Y - here.Y));
                    if (d <= reach && d < bestDistance) { best = pos; bestDistance = d; }
                }
            return best;
        }

        private sealed partial class Context
        {
            /// <summary>
            /// Interrupts answered with an attack of their own (weave a web of steel, defy death, moving target, deific vengeance).
            /// Returns true when the triggering attack was turned onto another creature or has no effect.
            /// </summary>
            private bool Countered(Combatant target, TargetResult tr, ref AttackRollResult roll, AttackDefinition attack, List<EffectStep> hit,
                List<EffectStep> miss, AttackKind kind, GridRect? origin, bool offHand, int attackIndex)
            {
                if (target.IsAllyOf(_user)) return false;
                bool direct = kind == AttackKind.Melee || kind == AttackKind.Ranged;
                foreach (var owner in _grid.Combatants.Where(o => !o.IsAllyOf(_user) && o.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(o) && o.Id != _turnId).ToList())
                {
                    foreach (var p in owner.PowerDefinitions.Where(p => p.Trigger == TriggerKind.CounterMeleeHit || p.Trigger == TriggerKind.CounterAllyAttacked
                                 || p.Trigger == TriggerKind.CounterAttacked).ToList())
                    {
                        var steps = p.Hit.Concat(p.Miss).Concat(p.Effect).Where(s => s.Kind == StepKind.AttackInterrupt).ToList();
                        bool fire =
                            p.Trigger == TriggerKind.CounterMeleeHit ? owner == target && kind == AttackKind.Melee && roll.IsHit
                            : p.Trigger == TriggerKind.CounterAllyAttacked ? owner != target && target.IsAllyOf(owner) && roll.IsHit
                            : owner == target && (direct || p.Range.Kind == RangeKind.Ranged)
                              && (p.Range.Kind != RangeKind.Ranged || Targeting.Range(_grid, _grid.SpaceOf(owner), _grid.SpaceOf(_user)) <= p.Range.Distance);
                        if (!fire || !CanOffer(owner, p)) continue;
                        GridPos? moveTo = null;
                        var move = steps.FirstOrDefault(s => s.Interrupt == AttackInterruptKind.MoveAdjacent);
                        if (move != null && !GridGeometry.Adjacent(_grid.SpaceOf(owner), _grid.SpaceOf(_user)))
                        {
                            moveTo = SquareNextTo(_grid, owner, _user, owner.Speed * Math.Max(1, move.SpeedTimes));
                            if (moveTo == null) continue;
                        }
                        var before = _grid.PositionOf(owner);
                        if (moveTo != null) _grid.Place(owner, moveTo.Value);
                        if (CheckUse(_grid, owner, p, new[] { _user }) != null) { _grid.Place(owner, before); continue; }
                        if (!(ChoicesOf(owner) is IPowerChoices choices)
                            || !choices.UseFeature(owner, $"{p.Name}: answer {_user.Id}'s attack on {target.Id}?")) { _grid.Place(owner, before); continue; }
                        if (p.Action == PowerAction.ImmediateInterrupt || p.Action == PowerAction.ImmediateReaction) owner.ImmediateActionAvailable = false;
                        if (owner.Powers.IsRegistered(p.Id)) owner.Powers.TryUse(p.Id);
                        var sub = Resolve(_grid, owner, p, new[] { _user }, _random, choices, _turnId,
                            new ResolveOptions { TriggerSubject = target, ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                        foreach (var line in sub.Log.Lines) Log.Add(line);
                        if (_user.HitPoints.State != LifeState.Conscious) { Log.Add($"{_user.Id}'s attack is lost."); return true; }
                        var attacks = sub.Targets.Where(t => t.Roll != null).ToList();
                        bool any = attacks.Any(t => t.Hit);
                        if (steps.Any(s => s.Interrupt == AttackInterruptKind.NegateIfAllHit) && attacks.Count > 0 && attacks.All(t => t.Hit))
                        {
                            tr.Roll = roll;
                            Log.Add($"{_user.Id}'s attack misses.");
                            return true;
                        }
                        if (any && steps.Any(s => s.Interrupt == AttackInterruptKind.Negate))
                        {
                            tr.Roll = roll;
                            Log.Add($"{_user.Id}'s attack misses {target.Id}.");
                            return true;
                        }
                        if (any && steps.Any(s => s.Interrupt == AttackInterruptKind.Redirect))
                        {
                            var others = _grid.Combatants.Where(c => c != owner && c != _user && c.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(c)
                                && Targeting.Range(_grid, _grid.SpaceOf(owner), _grid.SpaceOf(c)) <= 2).ToList();
                            var victim = others.Count == 0 ? null : others.Count == 1 ? others[0] : choices.ChooseCreature(owner, others) ?? others[0];
                            if (victim != null)
                            {
                                Log.Add($"{_user.Id} attacks {victim.Id} instead.");
                                tr.Target = victim;
                                AttackTarget(victim, tr, attack, hit, miss, kind, origin, offHand, roll.Natural, attackIndex, redirected: true);
                                return true;
                            }
                        }
                        if (!any && steps.Any(s => s.Interrupt == AttackInterruptKind.HalveDamageOnMiss)) _halved = true;
                        return false;
                    }
                }
                return false;
            }

            /// <summary>The attack being resolved does half damage (moving target and defy death, missed).</summary>
            private bool _halved;

            /// <summary>Dance of death: the creature's melee attack against its maker goes to another creature the maker chooses.</summary>
            private bool Misdirected(Combatant target, TargetResult tr, AttackDefinition attack, List<EffectStep> hit, List<EffectStep> miss,
                AttackKind kind, GridRect? origin, bool offHand, int attackIndex)
            {
                if (kind != AttackKind.Melee) return false;
                var turned = _user.Effects.FirstOrDefault(e => e.MisdirectId == target.Id);
                if (turned == null) return false;
                var maker = _grid.Combatants.FirstOrDefault(c => c.Id == target.Id);
                var others = _grid.Combatants.Where(c => c != target && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                    && (c == _user || Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= 1)).ToList();
                if (others.Count == 0 || maker == null || !(ChoicesOf(maker) is IPowerChoices choices)
                    || !choices.UseFeature(maker, $"Turn {_user.Id}'s attack onto another creature (it can be itself)?")) return false;
                var victim = others.Count == 1 ? others[0] : choices.ChooseCreature(maker, others) ?? others[0];
                Log.Add($"{_user.Id} attacks {victim.Id} instead ({turned.Name}).");
                tr.Target = victim;
                AttackTarget(victim, tr, attack, hit, miss, kind, origin, offHand, null, attackIndex, redirected: true);
                return true;
            }

            /// <summary>The epic tier's status steps.</summary>
            private void ApplyEpic(EffectStep step, Combatant who, Combatant target)
            {
                if (who == null) return;
                switch (step.Kind)
                {
                    case StepKind.OnlyBasicAttacks:
                        Add(who, step, "only basic attacks", e => e.OnlyBasicAttacks = true);
                        Log.Add($"{who.Id} can only make basic attacks ({step.Duration}).");
                        break;
                    case StepKind.OffHandFollowUp:
                        Add(who, step, "follow-up blows", e => { e.OffHandFollowUp = true; e.Beneficial = true; });
                        break;
                    case StepKind.DoomSave:
                    {
                        var saveEnds = who.Effects.Where(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial).ToList();
                        if (saveEnds.Count == 0) { Log.Add($"{who.Id} has no effect a save can end."); break; }
                        int pick = saveEnds.Count == 1 ? 0 : _choices?.ChooseOption(_user, $"{_power.Name}: which effect's next save fails?", saveEnds.Select(e => e.Name).ToList()) ?? 0;
                        var chosen = saveEnds[Math.Max(0, Math.Min(saveEnds.Count - 1, pick))];
                        chosen.FailNextSave = true;
                        Log.Add($"{who.Id} will fail its next save against {chosen.Name}.");
                        break;
                    }
                    case StepKind.ExtraStandardActions:
                        _outcome.ExtraActions += Math.Max(1, step.Count);
                        break;
                    case StepKind.Entomb:
                    {
                        var e = new Effect(EffectName("entombed"), _user.Id, step.Duration, Holder(step, who))
                            { Untargetable = true, UntargetableExceptId = _user.Id, CannotAttack = true, SustainDamage = step.SustainDamage };
                        e.Conditions.AddRange(step.Conditions);
                        who.AddEffect(e, _turnId);
                        Log.Add($"{who.Id} is cut off from everyone but {_user.Id} ({step.Duration}).");
                        break;
                    }
                    case StepKind.ClearSaveEnds:
                        foreach (var e in who.Effects.Where(x => x.Duration == DurationKind.SaveEnds && !x.Beneficial).ToList())
                        {
                            who.RemoveEffect(e);
                            Log.Add($"{e.Name} is removed from {who.Id}.");
                        }
                        break;
                    case StepKind.ClearPenalties:
                        foreach (var e in who.Effects.Where(x => !x.Beneficial && (x.AttackModifier < 0 || x.DefenseModifier < 0)).ToList())
                        {
                            if (e.AttackModifier < 0) e.AttackModifier = 0;
                            if (e.DefenseModifier < 0) e.DefenseModifier = 0;
                            Log.Add($"{who.Id} loses the penalty from {e.Name}.");
                        }
                        break;
                    case StepKind.GiftOfLife:
                    {
                        if (who == _user) break;
                        int half = _user.HitPoints.Maximum / 2;
                        int taken;
                        if (who.HitPoints.State == LifeState.Dead)
                        {
                            if (!who.HitPoints.ReturnToLife()) break;
                            taken = half;
                            Log.Add($"{who.Id} returns to life at 0 hit points.");
                        }
                        else
                        {
                            taken = Math.Min(half, who.HitPoints.Maximum - Math.Max(0, who.HitPoints.Current));
                            if (taken <= 0) break;
                            int was = Math.Max(0, who.HitPoints.Current);
                            who.Heal(taken);
                            Log.Add($"{who.Id} regains {who.HitPoints.Current - was} hit points.");
                        }
                        _user.HitPoints.TakeDamage(taken); // "You can't avoid or reduce this damage in any way."
                        Log.Add($"{_user.Id} takes {taken} damage.");
                        break;
                    }
                    case StepKind.Martyr:
                        Add(who, step, $"damage goes to {_user.Id}", e => e.MartyrId = _user.Id);
                        Log.Add($"{_user.Id} takes the damage {who.Id} deals to others ({step.Duration}).");
                        break;
                    case StepKind.Backlash:
                        Add(who, step, "backlash", e => { e.Backlash = step.Amount == 2 ? 2 : 1; e.OwnSavePenalty = step.SavePenalty; });
                        Log.Add($"{who.Id} suffers its own attacks ({step.Duration}).");
                        break;
                    case StepKind.TakeTargetsPlace:
                    {
                        if (!_grid.IsPlaced(who) || !_grid.IsPlaced(_user)) break;
                        var left = _grid.PositionOf(who);
                        TeleportTarget(step, who);
                        if (_grid.PositionOf(who) != left && !_grid.OccupantsOf(BattleGrid.SpaceAt(_user, left), _user).Any()
                            && _grid.InBounds(BattleGrid.SpaceAt(_user, left)))
                        {
                            _grid.Place(_user, left);
                            Log.Add($"{_user.Id} teleports to {left}.");
                        }
                        break;
                    }
                    case StepKind.MisdirectMelee:
                        Add(who, step, "turned blows", e => e.MisdirectId = _user.Id);
                        break;
                    case StepKind.ForestGhost:
                        Add(who, step, "unseen in cover", e => { e.ForestGhost = true; e.Beneficial = true; });
                        break;
                    case StepKind.AttackersRollTwice:
                        Add(who, step, "attackers roll twice", e => { e.AttackersRollTwice = true; e.Beneficial = true; });
                        break;
                    case StepKind.HalveDamageFromTarget:
                        if (target == null) break;
                        Add(_user, step, $"half damage from {target.Id}", e => { e.HalveFromId = target.Id; e.Beneficial = true; });
                        break;
                    case StepKind.ChargeDamageBonus:
                        Add(who, step, "charge damage", e => { e.ChargeDamage = step.Amount + StepAbilityModifier(step); e.Beneficial = true; });
                        break;
                    case StepKind.CritsRally:
                        Add(who, step, "relentless", e => { e.CritsRally = true; e.Beneficial = true; });
                        break;
                    case StepKind.ExtraWeaponDice:
                        Add(who, step, "extra weapon die", e => { e.ExtraWeaponDie = true; e.Beneficial = true; });
                        break;
                    case StepKind.RegainArcanePower:
                    {
                        var spent = who.PowerDefinitions.Where(p => p.Id != _power.Id && p.HasKeyword("Arcane") && p.Usage != PowerUsage.AtWill
                            && who.Powers.IsRegistered(p.Id) && !who.Powers.IsAvailable(p.Id)).ToList();
                        if (spent.Count == 0) { Log.Add($"{who.Id} has no arcane power to regain."); break; }
                        int pick = spent.Count == 1 ? 0 : _choices?.ChooseOption(_user, $"{_power.Name}: regain which power?", spent.Select(p => p.Name).ToList()) ?? 0;
                        var back = spent[Math.Max(0, Math.Min(spent.Count - 1, pick))];
                        who.Powers.Recharge(back.Id);
                        Log.Add($"{who.Id} regains {back.Name}.");
                        break;
                    }
                    case StepKind.EpicTrick:
                    {
                        var options = new[] { "Regain all hit points and healing surges", "Save against every effect", "Recover encounter powers", "Recover daily powers" };
                        int pick = _choices?.ChooseOption(_user, $"{_power.Name}:", options) ?? 0;
                        var kept = who.PowerDefinitions.Where(p => p.Id != _power.Id && who.Powers.IsRegistered(p.Id)).ToList();
                        if (pick == 1)
                            foreach (var e in who.Effects.Where(x => x.Duration == DurationKind.SaveEnds && !x.Beneficial).ToList())
                            {
                                who.RemoveEffect(e);
                                Log.Add($"{who.Id} saves against {e.Name}.");
                            }
                        else if (pick == 2 || pick == 3)
                        {
                            var usage = pick == 2 ? PowerUsage.Encounter : PowerUsage.Daily;
                            foreach (var p in kept.Where(p => p.Usage == usage)) who.Powers.Recharge(p.Id);
                            Log.Add($"{who.Id} recovers its {(pick == 2 ? "encounter" : "daily")} powers.");
                        }
                        else
                        {
                            who.HitPoints.RestoreSurges();
                            who.Heal(who.HitPoints.Maximum);
                            Log.Add($"{who.Id} regains all hit points and healing surges.");
                        }
                        break;
                    }
                    case StepKind.Banish:
                    {
                        if (!_grid.IsPlaced(who) || who.HitPoints.State == LifeState.Dead || who.Effects.Any(e => e.Banished)) break;
                        var gone = new Effect(EffectName("gone"), _user.Id, DurationKind.EndOfEncounter, who.Id)
                        {
                            Banished = true, BanishOrigin = _grid.PositionOf(who), ReturnsOnOwnTurn = step.TargetsTurn,
                            // Counted down at the end of each of the user's turns, this one included.
                            BanishTurns = step.TargetsTurn || step.MazeCheck ? 0 : Math.Max(1, step.Count) + 1,
                            MazeDc = step.MazeCheck ? _user.Defense(DefenseKind.Will) : 0,
                            ReturnsProneStunned = step.Conditions.Contains(Condition.Stunned),
                        };
                        who.AddEffect(gone, _turnId);
                        _grid.Remove(who);
                        Log.Add($"{who.Id} is removed from play.");
                        break;
                    }
                }
            }

            private void Add(Combatant who, EffectStep step, string what, Action<Effect> set)
            {
                var e = new Effect(EffectName(what), _user.Id, step.Duration, Holder(step, who)) { SustainDamage = step.SustainDamage };
                set(e);
                who.AddEffect(e, _turnId);
            }
        }
    }
}
