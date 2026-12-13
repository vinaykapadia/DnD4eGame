using System;
using System.Collections.Generic;
using System.Linq;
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

        private readonly List<Combatant> _combatants;
        private readonly IRandomProvider _random;

        public InitiativeTracker Initiative { get; } = new InitiativeTracker();
        public IReadOnlyList<Combatant> Combatants => _combatants;
        public Combatant Active => Initiative.Current;
        public ActionBudget Budget { get; private set; }
        public int Round => Initiative.Round;
        public bool InSurpriseRound => Initiative.InSurpriseRound;
        public bool IsOver { get; private set; }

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
            Initiative.Roll(_combatants, _random, surprisedList);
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
            foreach (var x in _combatants) x.OpportunityActionUsedThisTurn = false;

            if (resuming)
            {
                log.Add($"{c.Id} acts after delaying.");
            }
            else
            {
                c.ImmediateActionAvailable = true;
                c.HasReadiedAction = false; // an unused readied action lapses
                foreach (var line in TurnBoundaries.StartOfTurn(c, _combatants).Lines) log.Add(line);
                foreach (var p in c.Powers.RollRecharges(_random)) log.Add($"{c.Id} recharges {p}.");
            }
            Budget = new ActionBudget(c.Conditions, InSurpriseRound);
            return log;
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
            if (!Budget.CanAct || Budget.SingleActionLimit) return false;
            if (!Active.ActionPoints.TrySpend(Round, InSurpriseRound)) return false;
            Budget.AddExtraAction(extra);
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
            if (!c.CanSecondWind || c.SecondWindUsed || c.HitPoints.SurgesRemaining <= 0) return false;
            if (!Budget.TryTake(ActionType.Standard)) return false;
            c.HitPoints.HealWithSurge();
            c.SecondWindUsed = true;
            c.AddEffect(new Effect(SecondWindEffectName, c.Id, DurationKind.StartOfNextTurn)
                { DefenseModifier = 2, Beneficial = true }, c.Id);
            return true;
        }

        /// <summary>Total defense: standard action; +2 to all defenses until the start of your next turn (02 §9).</summary>
        public bool TotalDefense()
        {
            RequireTurn();
            var c = Active;
            if (!Budget.TryTake(ActionType.Standard)) return false;
            c.AddEffect(new Effect(TotalDefenseEffectName, c.Id, DurationKind.StartOfNextTurn)
                { DefenseModifier = 2, Beneficial = true }, c.Id);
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
        public TurnLog EndTurn()
        {
            RequireTurn();
            var log = TurnBoundaries.EndOfTurn(Active, _combatants, _random);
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
            log.Add($"Round {Round} begins.");
        }

        private void RequireTurn()
        {
            if (Active == null || Budget == null) throw new InvalidOperationException("No turn in progress.");
        }
    }
}
