using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Runs one combat encounter: initiative, the surprise round, turns and rounds, the action economy, triggered-action
    /// limits, action points, delay, ready, second wind and total defense.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §1, §2, §9; 10_runtime/01_gm_procedure.md "Each Turn";
    /// Docs/Briefs/03_initiative_and_turn_actions.md.
    /// </summary>
    public sealed class Encounter
    {
        public const string SurprisedEffectName = "Surprised";
        public const string SecondWindEffectName = "Second wind";
        public const string TotalDefenseEffectName = "Total defense";

        /// <summary>Asks a creature's side a yes/no question outside a power (heroic effort after a failed saving throw).</summary>
        public Func<Combatant, string, bool> AskFeature { get; set; }

        private readonly List<Combatant> _combatants;
        private readonly IRandomProvider _random;

        public InitiativeTracker Initiative { get; } = new InitiativeTracker();
        public IReadOnlyList<Combatant> Combatants => _combatants;
        public Combatant Active => Initiative.Current;
        public ActionBudget Budget { get; private set; }
        public int Round => Initiative.Round;
        public bool InSurpriseRound => Initiative.InSurpriseRound;
        public bool IsOver { get; private set; }
        public const string RunningEffectName = "Running";
        /// <summary>The battle grid, if the encounter is played on one.</summary>
        public BattleGrid Grid { get; set; }

        private int _knownRound;
        private bool _knownSurprise;

        public Encounter(IEnumerable<Combatant> combatants, IRandomProvider random)
        {
            _combatants = combatants?.ToList() ?? throw new ArgumentNullException(nameof(combatants));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Rolls initiative. Surprised creatures get the surprised condition until the surprise round ends (Brief 03 §4 D6).</summary>
        public void Start(IEnumerable<Combatant> surprised = null)
        {
            var surprisedList = surprised?.ToList() ?? new List<Combatant>();
            foreach (var c in _combatants)
            {
                c.Feature.Reset();
                c.CursedBy = null;
                c.HasActed = false;
            }
            // Combat Leader: +2 power bonus to initiative (warlord.md PHB p. 144), for this roll only.
            // Group Insight (the half-elf feat) adds +1 to nearby allies' initiative the same way.
            var leader = _combatants.ToDictionary(c => c, c => ClassFeatures.CombatLeaderBonus(Grid, c) + FeatsInCombat.GroupInsightInitiative(Grid, c));
            foreach (var kv in leader) kv.Key.InitiativeModifier += kv.Value;
            Initiative.Roll(_combatants, _random, surprisedList);
            foreach (var kv in leader) kv.Key.InitiativeModifier -= kv.Value;
            foreach (var c in _combatants)
            {
                c.ActionPoints.NewEncounter();
                c.ImmediateActionAvailable = true;
                c.OpportunityActionUsedThisTurn = false;
            }
            if (Initiative.InSurpriseRound)
                foreach (var c in surprisedList)
                    c.AddEffect(new Effect(SurprisedEffectName, null, DurationKind.UntilRemoved).With(Condition.Surprised), null);
            _knownRound = Round;
            _knownSurprise = InSurpriseRound;
        }

        /// <summary>Creatures that join between turns: they roll initiative and take their turns from now on (Brief 11 E7).</summary>
        public void Join(IEnumerable<Combatant> newcomers)
        {
            var list = newcomers.Where(c => !_combatants.Contains(c)).ToList();
            if (list.Count == 0) return;
            foreach (var c in list)
            {
                c.Feature.Reset();
                c.CursedBy = null;
                c.HasActed = false;
                c.ActionPoints.NewEncounter();
                c.ImmediateActionAvailable = true;
                c.OpportunityActionUsedThisTurn = false;
            }
            _combatants.AddRange(list);
            Initiative.Join(list, _random);
        }

        /// <summary>A creature leaves the fight between turns (fled or surrendered, Brief 11 E8): off the grid and out of the order.</summary>
        public void Leave(Combatant c)
        {
            Initiative.Remove(c);
            _combatants.Remove(c);
            if (Grid != null && Grid.IsPlaced(c)) Grid.Remove(c);
        }

        public IReadOnlyList<Combatant> CandidatesForNextTurn() => Initiative.CandidatesForNextTurn();

        /// <summary>
        /// Begins the next turn (optionally choosing among consecutive allies). Runs the start of turn:
        /// immediate action back, opportunity actions reset for everyone, effects that end, ongoing damage,
        /// regeneration (Brief 02), recharge rolls. A creature resuming a delayed turn skips this (it already happened).
        /// </summary>
        public TurnLog BeginTurn(Combatant chosen = null)
        {
            if (IsOver) throw new InvalidOperationException("The encounter is over.");
            bool resuming = Initiative.BeginTurn(chosen);
            var c = Active;
            var log = new TurnLog();
            SyncRound(log);
            ResumedTurn = resuming;
            if (_paused.TryGetValue(c, out var paused))
            {
                // Picking up a paused turn (Brief 09 §6): the same turn goes on, so nothing of the start of a turn happens
                // again, and the actions left and what has been used "this turn" come back as they were.
                _paused.Remove(c);
                paused.Restore();
                Budget = paused.Budget;
                ResumedTurn = true;
                log.Add($"{c.Id} goes on with its turn.");
                return log;
            }
            foreach (var x in _combatants)
            {
                x.OpportunityActionUsedThisTurn = false;
                x.Feature.AnyTurnStarts();
                x.Powers.NewTurn();
            }
            c.HasActed = true; // rogue First Strike
            if (!resuming)
            {
                c.Feature.QuarryDamageDealt = false; // Hunter's Quarry: again from the start of your next turn
                // Fate of the Void: the bonuses earned since the last turn apply to one d20 roll this turn (G3).
                if (c.Feature.FateOfTheVoid > 0)
                {
                    c.AddEffect(new Effect("Fate of the Void", c.Id, DurationKind.EndOfTurn, c.Id) { NextRollBonus = c.Feature.FateOfTheVoid, Beneficial = true }, c.Id);
                    log.Add($"{c.Id} has +{c.Feature.FateOfTheVoid} to its next attack roll or saving throw this turn (Fate of the Void).");
                    c.Feature.FateOfTheVoid = 0;
                }
                c.Feature.TurnStart = Grid != null && Grid.IsPlaced(c) ? Grid.PositionOf(c) : (GridPos?)null;
            }

            if (resuming)
            {
                log.Add($"{c.Id} acts after delaying.");
            }
            else
            {
                c.ImmediateActionAvailable = true;
                c.Feature.MemoryLocked = false;
                foreach (var x in _combatants) x.CurrentTurnId = c.Id;
                c.HasReadiedAction = false; // an unused readied action lapses
                c.SquaresShiftedThisTurn = 0;
                c.AttackedThisTurn = false;
                foreach (var line in TurnBoundaries.StartOfTurn(c, _combatants).Lines) log.Add(line);
                foreach (var p in c.Powers.RollRecharges(_random)) log.Add($"{c.Id} recharges {p}.");
                // "Recharge when first bloodied" (MV Bear Grab): noticed at the start of the creature's next turn, the first time
                // it can use the power again; nothing in between depends on the moment.
                if (c.RechargeWhenFirstBloodied != null && !c.BloodiedRechargeDone && c.HitPoints.IsBloodied)
                {
                    c.BloodiedRechargeDone = true;
                    c.Powers.Recharge(c.RechargeWhenFirstBloodied);
                    log.Add($"{c.Id} is bloodied: {c.RechargeWhenFirstBloodied} recharges.");
                }
                // Stench of Death (MM3 Ghast): a living creature that starts its turn in the aura is slowed.
                foreach (var line in Auras.SlowAtTurnStart(Grid, c)) log.Add(line);
                // Berserk flailing (MV Orc Rampager): while bloodied, an enemy that starts its turn adjacent to the orc takes damage.
                if (Grid != null && Grid.IsPlaced(c))
                    foreach (var o in _combatants.Where(x => x.BerserkFlailing > 0 && !x.IsAllyOf(c) && x.HitPoints.State == LifeState.Conscious
                                                              && x.HitPoints.IsBloodied && x.Conditions.CanTakeImmediateOrOpportunityActions
                                                              && Grid.IsPlaced(x) && GridGeometry.Adjacent(Grid.SpaceOf(x), Grid.SpaceOf(c))).ToList())
                    {
                        var r = c.TakeDamage(new DamageInstance(o.BerserkFlailing, DamageTypes.None, DamageSource.Other));
                        log.Add($"{c.Id} starts its turn next to {o.Id} and takes {r.Final} damage (berserk flailing).");
                    }
                // Devour (MV Bear): "any creature grabbed by the bear at the start of the bear's turn takes 1d8 + 5 damage."
                if (c.DevourDamage != null && Grid != null)
                    foreach (var held in _combatants.Where(x => x != c && !x.HitPoints.IsDead && Grabs.GrabsOn(x).Any(e => e.SourceId == c.Id)).ToList())
                    {
                        var roll = c.DevourDamage.Value.Roll(_random);
                        var r = held.TakeDamage(new DamageInstance(roll.Total, DamageTypes.None, DamageSource.Other));
                        log.Add($"{held.Id} takes {r.Final} damage from {c.Id}'s devour (rolled {roll.Total}).");
                    }
            }
            Budget = new ActionBudget(c.Conditions, InSurpriseRound);
            if (c.NoStandardActions) Budget.ForbidStandard();
            if (!resuming)
            {
                foreach (var e in c.Effects.Where(x => x.StartDamageDice != null).ToList())
                {
                    int rolled = DiceExpression.Parse(e.StartDamageDice).Roll(_random).Total;
                    var taken = c.TakeDamage(new DamageInstance(rolled, e.StartDamageTypes, DamageSource.Other));
                    log.Add($"{c.Id} takes {taken.Final} damage from {e.Name}.");
                }
                if (Grid != null && Grid.IsPlaced(c))
                    foreach (var holder in _combatants.Where(x => x != c && x.HitPoints.State != LifeState.Dead && Grid.IsPlaced(x)).ToList())
                        foreach (var e in holder.Effects.Where(x => x.StartAuraDice != null || x.StartAuraHeals > 0).ToList())
                        {
                            int apart = Targeting.Range(Grid, Grid.SpaceOf(holder), Grid.SpaceOf(c));
                            if (e.StartAuraDice != null && c.IsAllyOf(holder) && apart <= Math.Max(1, e.StartAuraWithin))
                            {
                                var burn = c.TakeDamage(new DamageInstance(DiceExpression.Parse(e.StartAuraDice).Roll(_random).Total, e.StartAuraTypes, DamageSource.Other));
                                log.Add($"{c.Id} takes {burn.Final} damage near {holder.Id} ({e.Name}).");
                            }
                            if (e.StartAuraHeals > 0 && !c.IsAllyOf(holder) && apart <= 1 && c.HitPoints.State != LifeState.Dead)
                            {
                                int before = Math.Max(0, c.HitPoints.Current);
                                c.Heal(e.StartAuraHeals);
                                if (c.HitPoints.Current > before) log.Add($"{c.Id} regains {c.HitPoints.Current - before} hit points near {holder.Id} ({e.Name}).");
                            }
                        }
                // Garrote grip: keeping it on is a minor action; the third time the held creature falls unconscious.
                foreach (var held in _combatants.Where(x => x != c && x.HitPoints.State == LifeState.Conscious).ToList())
                    foreach (var e in held.Effects.Where(x => x.GarroteTurns >= 0 && x.Grab && x.SourceId == c.Id).ToList())
                    {
                        if (!Budget.TryTake(ActionType.Minor)) continue;
                        if (++e.GarroteTurns < 3) continue;
                        held.AddEffect(new Effect("choked out", c.Id, DurationKind.UntilRemoved) { EndsOnDamage = true }.With(Condition.Unconscious), c.Id);
                        held.SetProne(true);
                        log.Add($"{held.Id} falls unconscious in {c.Id}'s garrote.");
                    }
                foreach (var holder in _combatants)
                    foreach (var e in holder.Effects.Where(x => x.EndsWhenBloodied && holder.HitPoints.IsBloodied
                                 || x.EndsWhenNotMarkedBy != null && holder.MarkedBy != x.EndsWhenNotMarkedBy).ToList())
                        holder.RemoveEffect(e);
                foreach (var e in c.Effects.Where(x => x.HealAllyOnHit)) e.HealedThisTurn = false;
                foreach (var e in c.Effects.Where(x => x.LosesMinorAction).ToList())
                {
                    c.RemoveEffect(e);
                    if (Budget.TryTake(ActionType.Minor)) log.Add($"{c.Id} spends a minor action picking up what it dropped.");
                }
            }
            return log;
        }

        /// <summary>Whether the turn that began last picks up an earlier one (after a delay or a pause), so its start already happened.</summary>
        public bool ResumedTurn { get; private set; }

        private readonly Dictionary<Combatant, PausedTurn> _paused = new Dictionary<Combatant, PausedTurn>();

        /// <summary>A turn stopped partway (Brief 09 §6): its actions left and everyone's once-per-turn uses during it.</summary>
        private sealed class PausedTurn
        {
            public ActionBudget Budget;
            private readonly List<(Combatant c, bool oa, bool quarry, bool curse, bool curseDamage, bool sneak, HashSet<string> powers)> _flags =
                new List<(Combatant, bool, bool, bool, bool, bool, HashSet<string>)>();

            public PausedTurn(ActionBudget budget, IEnumerable<Combatant> all)
            {
                Budget = budget;
                foreach (var x in all)
                    _flags.Add((x, x.OpportunityActionUsedThisTurn, x.Feature.QuarryDesignatedThisTurn, x.Feature.CurseDesignatedThisTurn,
                        x.Feature.CurseDamageThisTurn, x.Feature.SneakAttackThisTurn, x.Powers.UsedThisTurnIds()));
            }

            public void Restore()
            {
                foreach (var (x, oa, quarry, curse, curseDamage, sneak, powers) in _flags)
                {
                    x.OpportunityActionUsedThisTurn = oa;
                    x.Feature.QuarryDesignatedThisTurn = quarry;
                    x.Feature.CurseDesignatedThisTurn = curse;
                    x.Feature.CurseDamageThisTurn = curseDamage;
                    x.Feature.SneakAttackThisTurn = sneak;
                    x.Powers.SetUsedThisTurn(powers);
                }
            }
        }

        /// <summary>Whether <paramref name="c"/> has a turn paused this round (Brief 09 §6).</summary>
        public bool IsPaused(Combatant c) => _paused.ContainsKey(c);

        /// <summary>
        /// The active creature stops partway through its turn so an ally next to it in the order can act; it picks the
        /// turn up later with <see cref="BeginTurn"/> (Brief 09 §6, a house rule extending Brief 03 D1).
        /// </summary>
        public void PauseTurn()
        {
            RequireTurn();
            _paused[Active] = new PausedTurn(Budget, _combatants);
            Budget = null;
            Initiative.Pause();
        }

        public bool TakeAction(ActionType type)
        {
            RequireTurn();
            return Budget.TryTake(type);
        }

        /// <summary>Uses a power on the active creature's turn: needs the action and an unexpended use.</summary>
        public bool UsePower(string powerId, ActionType action, bool isAttack = true)
        {
            RequireTurn();
            var c = Active;
            if (!c.Powers.IsAvailable(powerId)) return false;
            if (action == ActionType.Free && isAttack)
            {
                if (!Budget.CanAct || !Budget.TryFreeActionAttack()) return false;
            }
            else if (!Budget.TryTake(action))
            {
                return false;
            }
            return c.Powers.TryUse(powerId);
        }

        /// <summary>Uses a triggered power (immediate or opportunity) for a creature that isn't the active one.</summary>
        public bool UseTriggeredPower(Combatant user, string powerId, ActionType action)
        {
            if (!user.Powers.IsAvailable(powerId)) return false;
            bool ok = action == ActionType.Immediate ? UseImmediateAction(user)
                : action == ActionType.Opportunity ? UseOpportunityAction(user)
                : throw new ArgumentException("Use Immediate or Opportunity.", nameof(action));
            return ok && user.Powers.TryUse(powerId);
        }

        /// <summary>Immediate actions: only on another creature's turn, once per round (02 §2).</summary>
        public bool UseImmediateAction(Combatant c)
        {
            if (c == null || c == Active || !c.ImmediateActionAvailable) return false;
            if (c.HitPoints.IsDead || !c.Conditions.CanTakeImmediateOrOpportunityActions) return false;
            c.ImmediateActionAvailable = false;
            return true;
        }

        public bool CanUseOpportunityAction(Combatant c) =>
            c != null && c != Active && !c.OpportunityActionUsedThisTurn && !c.HitPoints.IsDead
            && c.Conditions.CanTakeImmediateOrOpportunityActions;

        /// <summary>Opportunity actions: only on another creature's turn, once per turn (02 §2).</summary>
        public bool UseOpportunityAction(Combatant c)
        {
            if (c == null || c == Active || c.OpportunityActionUsedThisTurn) return false;
            if (c.HitPoints.IsDead || !c.Conditions.CanTakeImmediateOrOpportunityActions) return false;
            c.OpportunityActionUsedThisTurn = true;
            return true;
        }

        /// <summary>
        /// Spends an action point (free action, own turn, never in the surprise round) for an extra standard, move
        /// or minor action. Refused while limited to one action, since the extra action would count against it (Brief 03 §4 D3).
        /// </summary>
        public bool SpendActionPoint(ActionType extra)
        {
            RequireTurn();
            if (extra != ActionType.Standard && extra != ActionType.Move && extra != ActionType.Minor)
                throw new ArgumentException("An action point gives a standard, move or minor action.", nameof(extra));
            if (!Budget.CanAct || Budget.SingleActionLimit || Budget.OnlyFreeActions) return false;
            if (!Active.ActionPoints.TrySpend(Round, InSurpriseRound)) return false;
            Budget.AddExtraAction(extra);
            // Veteran's armor (HOFL p. 345): +1 item bonus to attack rolls and all defenses until the end of your next turn.
            int veteran = Active.MagicItems.Select(i => i.Definition.ActionPointBonus).DefaultIfEmpty(0).Max();
            if (veteran > 0)
                Active.AddEffect(new Effect("veteran's armor", Active.Id, DurationKind.EndOfNextTurn)
                    { DefenseModifier = veteran, AttackModifier = veteran, ModifierType = BonusType.Item, Beneficial = true }, Active.Id);
            return true;
        }

        /// <summary>
        /// Second wind: standard action, once per encounter (back after a rest); spend a healing surge and gain +2 to all
        /// defenses until the start of your next turn (02 §9). Needs a surge to spend.
        /// </summary>
        public bool SecondWind()
        {
            RequireTurn();
            var c = Active;
            if (!SecondWindAllowed(c)) return false;
            if (!Budget.TryTake(ActionType.Standard)) return false;
            ApplySecondWind(c);
            return true;
        }

        /// <summary>Once per encounter, with a healing surge left (02 §9 Second Wind).</summary>
        public static bool SecondWindAllowed(Combatant c) => c.CanSecondWind && !c.SecondWindUsed && c.HitPoints.SurgesRemaining > 0;

        /// <summary>Second wind's effect: spend a surge, +2 to all defenses until the start of your next turn (02 §9).</summary>
        public static void ApplySecondWind(Combatant c, bool defenseBonus = true)
        {
            c.HitPoints.HealWithSurge();
            if (c.HasFeat("improved-second-wind")) c.Heal(5);
            c.SecondWindUsed = true;
            // Granted by first aid, second wind gives no defense bonus (01 §3 Heal, Brief 09).
            if (defenseBonus) c.AddEffect(new Effect(SecondWindEffectName, c.Id, DurationKind.StartOfNextTurn)
                { DefenseModifier = 2, Beneficial = true }, c.Id);
            DefensiveStance(c);
        }

        /// <summary>Defensive weapon (HOFL p. 346): its enhancement bonus as an item bonus to all defenses.</summary>
        private static void DefensiveStance(Combatant c)
        {
            if (c.DefensiveStanceBonus > 0)
                c.AddEffect(new Effect("defensive weapon", c.Id, DurationKind.StartOfNextTurn)
                    { DefenseModifier = c.DefensiveStanceBonus, ModifierType = BonusType.Item, Beneficial = true }, c.Id);
        }

        /// <summary>Total defense: standard action; +2 to all defenses until the start of your next turn (02 §9).</summary>
        public bool TotalDefense()
        {
            RequireTurn();
            var c = Active;
            if (!Budget.TryTake(ActionType.Standard)) return false;
            c.AddEffect(new Effect(TotalDefenseEffectName, c.Id, DurationKind.StartOfNextTurn)
                { DefenseModifier = 2, Beneficial = true }, c.Id);
            DefensiveStance(c);
            return true;
        }

        /// <summary>Ready an action: a standard action (02 §9).</summary>
        public bool ReadyAction()
        {
            RequireTurn();
            if (!Budget.TryTake(ActionType.Standard)) return false;
            Active.HasReadiedAction = true;
            return true;
        }

        /// <summary>Takes a readied action (an immediate reaction); the readier's initiative moves to just before the trigger.</summary>
        public bool TakeReadiedAction(Combatant readier, Combatant trigger)
        {
            if (readier == null || trigger == null) throw new ArgumentNullException();
            if (!readier.HasReadiedAction) return false;
            if (!UseImmediateAction(readier)) return false;
            readier.HasReadiedAction = false;
            Initiative.MoveBefore(readier, trigger);
            return true;
        }

        /// <summary>
        /// Delay: a free action as the turn starts, before any other action. Sustained effects the creature made end, and
        /// end-of-turn effects that help it or its allies end now (02 §9 Delay; Brief 03 §4 D4). Saves and harmful end-of-turn
        /// effects wait until after it acts.
        /// </summary>
        public TurnLog Delay()
        {
            RequireTurn();
            var c = Active;
            if (Budget.ActionsTaken > 0) throw new InvalidOperationException("Delay before taking any action.");
            var log = new TurnLog();
            foreach (var target in _combatants)
            foreach (var e in target.EffectList.Where(x => x.DurationCreatureId == c.Id).ToList())
            {
                bool endsNow = e.Duration == DurationKind.Sustain
                               || (e.Beneficial && target.IsAllyOf(c)
                                   && (e.Duration == DurationKind.EndOfTurn
                                       || (e.Duration == DurationKind.EndOfNextTurn && e.BoundariesToSkip == 0)));
                if (endsNow)
                {
                    target.RemoveEffect(e);
                    log.Add($"{e.Name} ends on {target.Id} ({c.Id} delays).");
                }
            }
            Budget = null;
            log.Add($"{c.Id} delays.");
            Initiative.Delay();
            SyncRound(log);
            return log;
        }

        public void ReturnFromDelay(Combatant c) => Initiative.ReturnFromDelay(c);

        /// <summary>Ends the active creature's turn: saving throws, death save, effects ending (Brief 02), then the next creature.</summary>
        // ---- Movement on the grid (Brief 04) ----

        /// <summary>
        /// The active creature moves along <paramref name="path"/> (its origin square after each step). Walk, shift, run,
        /// crawl and squeeze take a move action; charge takes the standard action and afterwards only free actions remain
        /// (the charge's attack is resolved by the caller). A double move takes two move actions and adds the allowances.
        /// Opportunity attacks are offered in order before the mover leaves each square; <paramref name="opportunityAttack"/>
        /// resolves one and returns true if it stops the move (prone, immobilized, stunned, dropped). The action is spent
        /// even then. Ref: 02 §3; 02 §9; 10_runtime/01 Each Turn step 2a.
        /// </summary>
        public MoveResult Move(IReadOnlyList<GridPos> path, MoveMode mode, Combatant chargeTarget = null,
            bool doubleMove = false, Func<ProvokedAttack, bool> opportunityAttack = null) =>
            MoveAsking(path, mode, chargeTarget, doubleMove,
                opportunityAttack == null ? (Func<ProvokedAttack, bool?>)null : oa => opportunityAttack(oa));

        /// <summary>
        /// As <see cref="Move"/>, but <paramref name="opportunityAttack"/> may decline: it returns null if the enemy
        /// doesn't take the attack (its opportunity action stays unused), true if the attack stops the move, false otherwise.
        /// </summary>
        public MoveResult MoveAsking(IReadOnlyList<GridPos> path, MoveMode mode, Combatant chargeTarget,
            bool doubleMove, Func<ProvokedAttack, bool?> opportunityAttack)
        {
            RequireTurn();
            RequireGrid();
            var c = Active;
            if (doubleMove && mode == MoveMode.Charge) throw new ArgumentException("A charge isn't a move action.", nameof(doubleMove));
            var result = Movement.Validate(Grid, c, path, mode, chargeTarget, doubleMove ? Movement.Allowance(c, mode) : 0);
            if (!result.Legal) return result;

            var saved = Budget.Save();
            if (mode == MoveMode.Shift && !doubleMove && c.Feature.ShiftAsMinor && Budget.TryTake(ActionType.Minor))
                return Carry(c, path, mode, result, opportunityAttack);
            bool paid = mode == MoveMode.Charge
                ? Budget.TryTake(ActionType.Standard)
                : Budget.TryTake(ActionType.Move) && (!doubleMove || Budget.TryTake(ActionType.Move));
            if (!paid)
            {
                Budget.Restore(saved);
                return new MoveResult { Legal = false, Reason = "no action left for that move" };
            }
            return Carry(c, path, mode, result, opportunityAttack);
        }

        /// <summary>
        /// Movement a power grants the active creature as part of using it ("shift 1 square before or after you attack",
        /// "move 2 squares before the attack"): no action is spent, and <paramref name="distance"/> replaces its speed.
        /// A move (not a shift) provokes opportunity attacks as usual.
        /// </summary>
        public MoveResult PowerMove(IReadOnlyList<GridPos> path, MoveMode mode, int distance, Func<ProvokedAttack, bool?> opportunityAttack,
            Combatant chargeTarget = null)
        {
            RequireTurn();
            RequireGrid();
            var c = Active;
            if (path.Count > distance) return new MoveResult { Legal = false, Reason = $"at most {distance} squares" };
            var result = Movement.Validate(Grid, c, path, mode, chargeTarget, distance - Movement.Allowance(c, mode));
            if (!result.Legal) return result;
            return Carry(c, path, mode, result, opportunityAttack, endsActions: false);
        }

        /// <summary>
        /// A creature's own movement that another creature's power causes (cause fear's flight): a walk of its speed +
        /// <paramref name="extraSquares"/>, on anyone's turn, spending none of its actions; it provokes opportunity attacks.
        /// </summary>
        public MoveResult MoveOther(Combatant c, IReadOnlyList<GridPos> path, int extraSquares, Func<ProvokedAttack, bool?> opportunityAttack,
            MoveMode mode = MoveMode.Walk, Combatant chargeTarget = null)
        {
            RequireGrid();
            var result = Movement.Validate(Grid, c, path, mode, chargeTarget, extraSquares);
            if (!result.Legal) return result;
            return Carry(c, path, mode, result, opportunityAttack, endsActions: false);
        }

        private MoveResult Carry(Combatant c, IReadOnlyList<GridPos> path, MoveMode mode, MoveResult result,
            Func<ProvokedAttack, bool?> opportunityAttack, bool endsActions = true)
        {
            if (mode == MoveMode.Squeeze) c.Squeezing = true;
            var start = Grid.PositionOf(c);
            int stepsTaken = path.Count;
            foreach (var oa in result.Provoked)
            {
                if (opportunityAttack == null || (oa.Zone == null && !CanUseOpportunityAction(oa.Attacker))) continue;
                // The attack happens before the mover leaves the square it reached (10_runtime/01 step 2a).
                Grid.Place(c, oa.StepIndex == 0 ? start : path[oa.StepIndex - 1]);
                var answer = opportunityAttack(oa);
                if (answer == null) continue;
                if (oa.Zone == null) UseOpportunityAction(oa.Attacker); // a conjured soldier's attack isn't its owner's opportunity action
                if (answer == false) continue;
                result.Stopped = true;
                stepsTaken = oa.StepIndex;
                result.End = oa.StepIndex == 0 ? start : path[oa.StepIndex - 1];
                break;
            }
            Grid.Place(c, result.End);
            var taken = path.Take(stepsTaken).ToList();
            if (mode == MoveMode.Shift) c.SquaresShiftedThisTurn += taken.Count;
            result.Triggers.AddRange(PowerResolver.MovementTriggers(Grid, c, start, taken, mode == MoveMode.Shift));

            if (mode == MoveMode.Run)
                c.AddEffect(new Effect(RunningEffectName, c.Id, DurationKind.StartOfNextTurn)
                    { AttackModifier = -5, GrantsCombatAdvantage = true }, c.Id);
            if (mode == MoveMode.Charge && endsActions) Budget.OnlyFreeActionsRemain();
            return result;
        }

        /// <summary>Stand up: move action; ends prone, shifting out of a shared space if needed (02 §9 Stand Up).</summary>
        public bool StandUp()
        {
            RequireTurn();
            RequireGrid();
            var c = Active;
            if (!c.Conditions.Has(Condition.Prone) || !Budget.CanTake(ActionType.Move)) return false;
            var pos = Movement.StandUpPosition(Grid, c);
            if (pos == null) return false;
            Budget.TryTake(ActionType.Move);
            c.SetProne(false);
            Grid.Place(c, pos.Value);
            return true;
        }

        /// <summary>
        /// Stop squeezing: free action; the new space must contain the old one and be free (02 §9 Squeeze).
        /// <paramref name="newOrigin"/> defaults to the current origin.
        /// </summary>
        public bool EndSqueeze(GridPos? newOrigin = null)
        {
            RequireTurn();
            RequireGrid();
            var c = Active;
            if (!c.Squeezing || !Budget.CanTake(ActionType.Free)) return false;
            var old = Grid.SpaceOf(c);
            c.Squeezing = false;
            var origin = newOrigin ?? Grid.PositionOf(c);
            var space = BattleGrid.SpaceAt(c, origin);
            if (!space.ContainsRect(old) || !Grid.InBounds(space) || Grid.AnyBlocking(space) || Grid.OccupantsOf(space, c).Any())
            {
                c.Squeezing = true;
                return false;
            }
            Grid.Place(c, origin);
            return true;
        }

        // ---- Powers defined as data (Brief 05) ----

        /// <summary>
        /// The active creature uses a power from its <see cref="Combatant.PowerDefinitions"/>: checks targets and range,
        /// spends the action and the use, then resolves it. Triggered powers go through <see cref="UseTriggeredPower(TriggerOffer, IReadOnlyList{Combatant}, IPowerChoices)"/>.
        /// </summary>
        public PowerOutcome UsePower(PowerDefinition power, IReadOnlyList<Combatant> targets, IPowerChoices choices = null,
            ResolveOptions options = null)
        {
            RequireTurn();
            RequireGrid();
            var c = Active;
            if (power == null) throw new ArgumentNullException(nameof(power));
            if (power.IsTriggered) throw new ArgumentException("Use UseTriggeredPower for triggered powers.", nameof(power));
            targets = targets ?? Array.Empty<Combatant>();
            if (!c.Powers.IsRegistered(power.Id)) c.Powers.Register(power.Id, power.Usage, power.RechargeOn.ToArray());
            if (!c.Powers.IsAvailable(power.Id)) return Refused("the power is expended");
            var why = PowerResolver.CheckUse(Grid, c, power, targets, options?.Area, null, options?.TargetZone);
            if (why != null) return Refused(why);

            var action = ToActionType(power.Action);
            bool paid = action == ActionType.Free && power.Attack != null
                ? Budget.CanAct && Budget.TryFreeActionAttack()
                : Budget.TryTake(action);
            if (!paid) return Refused($"no {action.ToString().ToLowerInvariant()} action left");
            c.Powers.TryUse(power.Id);
            return PowerResolver.Resolve(Grid, c, power, targets, _random, choices, c.Id, options);
        }

        /// <summary>Uses an offered triggered power: spends the immediate or opportunity action and the use, then resolves it.</summary>
        public PowerOutcome UseTriggeredPower(TriggerOffer offer, IReadOnlyList<Combatant> targets, IPowerChoices choices = null,
            ResolveOptions options = null)
        {
            RequireGrid();
            if (offer == null) throw new ArgumentNullException(nameof(offer));
            var power = offer.Power;
            var action = power.Action == PowerAction.Opportunity ? ActionType.Opportunity : ActionType.Immediate;
            targets = targets ?? Array.Empty<Combatant>();
            var why = PowerResolver.CheckUse(Grid, offer.Owner, power, targets, options?.Area);
            if (why != null) return Refused(why);
            // A triggered free action (infernal wrath) needs only an unexpended use.
            bool free = power.Action == PowerAction.Free;
            if (free ? !offer.Owner.Powers.TryUse(power.Id) : !UseTriggeredPower(offer.Owner, power.Id, action))
                return Refused("no triggered action available");
            return PowerResolver.Resolve(Grid, offer.Owner, power, targets, _random, choices, Active?.Id, options);
        }

        private static PowerOutcome Refused(string reason)
        {
            return PowerOutcome.Fail(reason);
        }

        /// <summary>The action type a power's action takes from the budget.</summary>
        public static ActionType ToActionType(PowerAction a)
        {
            switch (a)
            {
                case PowerAction.Standard: return ActionType.Standard;
                case PowerAction.Move: return ActionType.Move;
                case PowerAction.Minor: return ActionType.Minor;
                case PowerAction.Free:
                case PowerAction.NoAction: return ActionType.Free;
                case PowerAction.Opportunity: return ActionType.Opportunity;
                default: return ActionType.Immediate;
            }
        }

        private void RequireGrid()
        {
            if (Grid == null) throw new InvalidOperationException("The encounter has no grid.");
        }

        public TurnLog EndTurn()
        {
            RequireTurn();
            var log = new TurnLog();
            // Shadow Walk: moved at least 3 squares away from where the turn started (straight distance, Brief 08 G4):
            // concealment until the end of your next turn (warlock.md PHB p. 131).
            var me = Active;
            if (me.Has(Content.ClassFeature.ShadowWalk) && me.Feature.TurnStart != null && Grid != null && Grid.IsPlaced(me)
                && Targeting.Range(Grid, BattleGrid.SpaceAt(me, me.Feature.TurnStart.Value), Grid.SpaceOf(me)) >= 3)
            {
                me.AddEffect(new Effect("Shadow Walk (concealment)", me.Id, DurationKind.EndOfNextTurn, me.Id) { Concealed = true }, me.Id);
                log.Add($"{me.Id} has concealment (Shadow Walk).");
            }
            foreach (var line in ClassFeatures.EndOfChallengerTurn(Grid, me)) log.Add(line);
            if (Grid != null && Grid.IsPlaced(Active))
                foreach (var e in Active.Effects.Where(x => x.AdjacentSavePenalty != 0).ToList())
                {
                    var source = _combatants.FirstOrDefault(x => x.Id == e.SourceId);
                    e.NextSaveModifier = source != null && Grid.IsPlaced(source) && GridGeometry.Adjacent(Grid.SpaceOf(source), Grid.SpaceOf(Active))
                        ? -e.AdjacentSavePenalty : 0;
                }
            foreach (var line in TurnBoundaries.EndOfTurn(Active, _combatants, _random, AskFeature).Lines) log.Add(line);
            Budget = null;
            Initiative.EndTurn();
            SyncRound(log);
            return log;
        }

        /// <summary>Ends the encounter: "until the end of the encounter" effects end (Brief 02 §4 D7).</summary>
        public void End()
        {
            TurnBoundaries.EndEncounter(_combatants);
            IsOver = true;
        }

        private void SyncRound(TurnLog log)
        {
            if (Round == _knownRound) return;
            bool wasSurpriseRound = _knownSurprise;
            _knownRound = Round;
            _knownSurprise = InSurpriseRound;
            if (wasSurpriseRound && !InSurpriseRound)
            {
                foreach (var c in _combatants)
                    foreach (var e in c.EffectList.Where(x => x.Name == SurprisedEffectName).ToList())
                        c.RemoveEffect(e);
                log.Add("The surprise round ends.");
            }
            foreach (var c in _combatants) c.Powers.NewRound();
            log.Add($"Round {Round} begins.");
        }

        private void RequireTurn()
        {
            if (Active == null || Budget == null) throw new InvalidOperationException("No turn in progress.");
        }
    }
}
