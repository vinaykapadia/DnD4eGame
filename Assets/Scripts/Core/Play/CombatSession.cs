using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// Runs a fight turn by turn: asks each side's <see cref="ICombatDecisions"/> what to do, carries it out through
    /// <see cref="Encounter"/>, and handles the moments the rules hand to other creatures: opportunity attacks,
    /// immediate interrupts (Combat Challenge) and triggered powers. It adds no rules of its own (Brief 06 §3.3).
    /// </summary>
    public sealed partial class CombatSession
    {
        private readonly Dictionary<string, ICombatDecisions> _deciders;
        private readonly IRandomProvider _random;
        private readonly List<string> _log = new List<string>();
        private readonly Dictionary<Combatant, (bool bloodied, LifeState state, string conditions)> _seen =
            new Dictionary<Combatant, (bool, LifeState, string)>();
        private int _triggerDepth;

        public Encounter Encounter { get; }
        public BattleGrid Grid => Encounter.Grid;
        public IReadOnlyList<Combatant> Combatants => Encounter.Combatants;
        public IReadOnlyList<string> Log => _log;
        public CombatResult Result { get; private set; }
        /// <summary>Raised for everything the screen may want to show. Called on whatever thread runs the session.</summary>
        public event Action<CombatEvent> Happened;

        public CombatSession(BattleGrid grid, IEnumerable<Combatant> combatants, IRandomProvider random,
            IDictionary<string, ICombatDecisions> deciders)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _deciders = new Dictionary<string, ICombatDecisions>(deciders ?? throw new ArgumentNullException(nameof(deciders)));
            Encounter = new Encounter(combatants, random) { Grid = grid ?? throw new ArgumentNullException(nameof(grid)) };
            Encounter.AskFeature = (c, q) => DecisionsFor(c).UseFeature(c, q);
            // Deathless hunger rolls (grasping zombie, MV p. 293).
            foreach (var c in Encounter.Combatants) c.DeathRandom = random;
        }

        public static CombatSession FromScenario(Scenario s, IRandomProvider random, ICombatDecisions party, ICombatDecisions monsters) =>
            new CombatSession(s.Grid, s.Combatants, random, new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = monsters,
            });

        public ICombatDecisions DecisionsFor(Combatant c) =>
            _deciders.TryGetValue(c.Side, out var d) ? d : throw new InvalidOperationException($"No one decides for side '{c.Side}'.");

        public static bool IsUp(Combatant c) => c.HitPoints.State == LifeState.Conscious;

        /// <summary>Up, or an unconscious troll that returns at the start of its next turn (MV Troll).</summary>
        private static bool StillInTheFight(Combatant c) => IsUp(c) || c.RevivePending;

        /// <summary>Creatures surprised when the fight starts (02 §1 Surprise; Brief 11 §3.4).</summary>
        public IReadOnlyList<Combatant> Surprised { get; set; }
        /// <summary>Called between turns when a new round has begun (Brief 11 E7: groups that heard the fight join).</summary>
        public Action<CombatSession> RoundStarted { get; set; }
        /// <summary>Called after each turn (Brief 11 E8: morale, fleeing monsters leave).</summary>
        public Action<CombatSession> TurnEnded { get; set; }
        /// <summary>
        /// Asked when no monster is left standing: true keeps the turns going for the heroes alone (Brief 11 E9: a hero is
        /// still dying, or has save-ends or ongoing effects).
        /// </summary>
        public Func<bool> ContinueAfterVictory { get; set; }
        private int _roundSeen = -1;
        private bool _aftermathSaid;

        /// <summary>Creatures join the fight between turns, with their own initiative (Brief 11 E7).</summary>
        public void Join(IReadOnlyList<Combatant> newcomers, string why = null)
        {
            if (newcomers == null || newcomers.Count == 0) return;
            Encounter.Join(newcomers);
            foreach (var c in newcomers) { _seen[c] = Snapshot(c); c.DeathRandom = _random; }
            Say(why ?? $"{string.Join(", ", newcomers.Select(c => c.Id))} join the fight.");
        }

        /// <summary>A line for the log from outside the rules (Brief 11: morale).</summary>
        public void Narrate(string line) => Say(line);

        /// <summary>A creature leaves the fight between turns (Brief 11 E8).</summary>
        public void Withdraw(Combatant c, string why)
        {
            Encounter.Leave(c);
            _seen.Remove(c);
            Say(why);
            Emit(new CombatEvent { Kind = CombatEventKind.Status, Actor = c, Text = why });
        }

        public void Start()
        {
            // Foresight: "you and each ally within 5 squares of you can't be surprised".
            if (Surprised != null && Grid != null)
                Surprised = Surprised.Where(s => !Combatants.Any(o => o.Has(ClassFeature.Foresight) && o.IsAllyOf(s) && IsUp(o)
                    && Grid.IsPlaced(o) && Grid.IsPlaced(s) && Targeting.Range(Grid, Grid.SpaceOf(o), Grid.SpaceOf(s)) <= 5)).ToList();
            Grid.InitiativeOf = c => Encounter.Initiative.InitiativeOf(c);
            foreach (var c in Combatants) c.Feature.StoodAt = Grid.IsPlaced(c) ? Grid.PositionOf(c) : (GridPos?)null;
            Encounter.Start(Surprised);
            // Gnome Reactive Stealth: with cover or concealment when initiative is rolled, a Stealth check (01a_races.md).
            foreach (var g in Combatants.Where(c => RacesInCombat.Has(c, DnD4e.Core.Content.RaceTrait.ReactiveStealth) && Grid.IsPlaced(c) && IsUp(c)).ToList())
                if (Stealth.HideCandidates(Grid, Combatants, g).Any())
                    foreach (var line in Stealth.Hide(Grid, Combatants, g, 0, _random)) Say(line);
            OfferInitiativePowers();
            _roundSeen = Encounter.Round;
            foreach (var c in Combatants) _seen[c] = Snapshot(c);
            Say("Initiative: " + string.Join(", ", Encounter.Initiative.Order.Select(c => $"{c.Id} {Encounter.Initiative.InitiativeOf(c)}")) + ".");
        }

        /// <summary>
        /// Powers used "after rolling your initiative" (fighter battle awareness: a +10 bonus to the initiative check): each creature
        /// that has one is asked once, and the order is adjusted when it uses it.
        /// </summary>
        private void OfferInitiativePowers()
        {
            foreach (var c in Encounter.Initiative.Order.ToList())
            {
                if (!IsUp(c)) continue;
                var p = c.PowerDefinitions.FirstOrDefault(x => x.Trigger == TriggerKind.InitiativeRolled
                                                               && (!c.Powers.IsRegistered(x.Id) || c.Powers.IsAvailable(x.Id)));
                if (p == null) continue;
                var decisions = DecisionsFor(c);
                if (!decisions.UseFeature(c, $"{p.Name}: add the bonus to {c.Id}'s initiative check (now {Encounter.Initiative.InitiativeOf(c)})?")) continue;
                if (!c.Powers.IsRegistered(p.Id)) c.Powers.Register(p.Id, p.Usage, p.RechargeOn.ToArray());
                c.Powers.TryUse(p.Id);
                var outcome = PowerResolver.Resolve(Grid, c, p, Array.Empty<Combatant>(), _random, decisions, null, new ResolveOptions { ChoicesFor = DecisionsFor });
                foreach (var line in outcome.Log.Lines) Say(line);
                if (outcome.InitiativeBonus != 0) Encounter.Initiative.Adjust(c, outcome.InitiativeBonus);
            }
        }

        /// <summary>Plays turns until one side is down (or the turn limit, a guard against a stuck fight).</summary>
        public CombatResult RunToEnd(int maxTurns = 300)
        {
            if (Encounter.Initiative.Order.Count == 0) Start();
            for (int i = 0; i < maxTurns && Result == CombatResult.Ongoing; i++)
            {
                if (Encounter.Round != _roundSeen)
                {
                    _roundSeen = Encounter.Round;
                    RoundStarted?.Invoke(this);
                }
                RunTurn();
                if (Result != CombatResult.Ongoing) break;
                if (Encounter.Active == null) TurnEnded?.Invoke(this);
                if (CheckEnd()) break;
            }
            return Result;
        }

        /// <summary>Plays the next creature's whole turn.</summary>
        public void RunTurn()
        {
            if (Result != CombatResult.Ongoing) return;
            // The first creature in line acts; consecutive allies switch with SwitchTo (Brief 03 D1; Brief 09 §6).
            var chosen = _switchTo;
            _switchTo = null;
            if (chosen != null && !Encounter.CandidatesForNextTurn().Contains(chosen)) chosen = null;
            EffectHooks.MarkIgnoredOngoing(Grid, Combatants); // ease suffering
            foreach (var line in Encounter.BeginTurn(chosen).Lines) Say(line);
            if (Encounter.Active != null && !Encounter.ResumedTurn)
            {
                Delusions(Encounter.Active);
                DelayedAttacks(Encounter.Active);
            }
            OfferReversals();
            var c = Encounter.Active;
            _delayed = false;
            _paused = false;
            bool resumed = Encounter.ResumedTurn;
            Emit(new CombatEvent { Kind = CombatEventKind.TurnStarted, Actor = c, Text = resumed ? $"{c.Id} goes on with its turn." : $"{c.Id}'s turn." });
            if (!resumed) // after a delay or a pause the turn's start has already happened
            {
                foreach (var line in EffectHooks.StartOfTurn(Grid, c, _random)) Say(line); // armor of agathys
                EffectHooks.TurnStarts(Combatants, c); // curse of the dark dream
                foreach (var line in Zones.TurnStarts(Grid, c, _random)) Say(line); // cloud of daggers, flaming sphere
                ZoneAttacks();
                PathTurnStart(c);
                BanishedTurnStarts(c);
                DestinyTurnStarts(c);
                AvengerTurnStarts(c);
                PrimalTurnStarts(c);
            }
            Announce();
            if (CheckEnd()) return;

            // Astral refuge: out of play, the creature can only spend a healing surge each round.
            bool away = c.IsInAstralRefuge || Banished(c);
            if (c.IsInAstralRefuge) AstralRefugeTurn(c);

            if (!away && c.HitPoints.State == LifeState.Conscious && Encounter.Budget.CanAct)
            {
                var decider = DecisionsFor(c);
                int refusals = 0;
                for (int n = 0; n < 40; n++)
                {
                    var cmd = decider.ChooseCommand(this, c);
                    if (cmd == null || cmd.Kind == CommandKind.EndTurn) break;
                    var why = Execute(c, cmd);
                    AfterCommand();
                    Announce();
                    if (CheckEnd()) return;
                    if (why != null)
                    {
                        decider.CommandRefused(this, c, cmd, why);
                        if (++refusals >= 5) break;
                    }
                    if (_delayed || _paused || c.HitPoints.State != LifeState.Conscious || Encounter.Budget == null) break;
                }
            }
            if (_paused) return; // the turn goes on later; no end of turn yet, and delayers wait for a turn to end
            if (!_delayed)
            {
                foreach (var line in EffectHooks.EndOfTurn(c, _random)) Say(line); // on pain of death
                foreach (var line in Zones.TurnEnds(Grid, c, _random)) Say(line); // vengeful whirlwind
                foreach (var line in Stealth.ChameleonEndOfTurn(Grid, Combatants, c)) Say(line);
                ZonesAtEndOfTurn(c);
                PathTurnEnd(c);
                BanishedTurnEnds(c);
                EndTurnWithJusticiar(c);
                AvengerTurnEnds(c);
                c.Feature.StoodAt = Grid.IsPlaced(c) ? Grid.PositionOf(c) : (GridPos?)null;
                OfferReversals();
                Announce();
            }
            if (CheckEnd()) return;
            AskDelayers(_delayed ? c : null);
        }

        /// <summary>
        /// Astral refuge (cleric.md PHB p. 67): "The target is whisked away to a place of safety in the Astral Sea for 3 rounds. While there,
        /// the target can spend a healing surge each round but cannot take any other actions." Each of its turns it may spend a surge;
        /// after the last turn it reappears in the space it left or the nearest unoccupied one.
        /// </summary>
        private void AstralRefugeTurn(Combatant c)
        {
            var e = c.Effects.FirstOrDefault(x => x.AstralTurnsLeft > 0);
            if (e == null) return;
            if (c.HitPoints.State == LifeState.Conscious && c.HitPoints.SurgesRemaining > 0 && c.HitPoints.Current < c.HitPoints.Maximum
                && DecisionsFor(c).UseFeature(c, $"{c.Id} is in the Astral Sea: spend a healing surge this round?"))
            {
                int before = c.HitPoints.Current;
                c.HitPoints.HealWithSurge();
                Say($"{c.Id} spends a healing surge in the Astral Sea and regains {c.HitPoints.Current - before} hit points.");
            }
            else Say($"{c.Id} is in the Astral Sea.");
            e.AstralTurnsLeft--;
            if (e.AstralTurnsLeft <= 0) ReturnFromAstralRefuge(c, e);
        }

        /// <summary>The creature reappears in the space it left or, if that isn't vacant, the nearest unoccupied space (astral refuge).</summary>
        private void ReturnFromAstralRefuge(Combatant c, Effect e)
        {
            c.RemoveEffect(e);
            if (Grid.IsPlaced(c)) return;
            GridPos? spot = null;
            int best = int.MaxValue;
            for (int y = 0; y < Grid.Height; y++)
                for (int x = 0; x < Grid.Width; x++)
                {
                    var p = new GridPos(x, y);
                    var space = BattleGrid.SpaceAt(c, p);
                    if (!Grid.InBounds(space) || Grid.AnyBlocking(space) || Grid.OccupantsOf(space).Any()) continue;
                    int d = GridGeometry.PlainDistance(BattleGrid.SpaceAt(c, e.AstralOrigin), space);
                    if (d < best) { best = d; spot = p; }
                }
            if (spot == null) { Say($"{c.Id} has nowhere to reappear."); return; }
            Grid.Place(c, spot.Value);
            Say($"{c.Id} reappears at {spot.Value}.");
        }

        /// <summary>Set when the active creature delays: its turn stops without ending (02 §9 Delay).</summary>
        private bool _delayed;
        /// <summary>Set when the active creature pauses its turn for an ally next in line (Brief 09 §6), who acts next.</summary>
        private bool _paused;
        private Combatant _switchTo;

        /// <summary>The allies next in line with the active creature whose turns it can switch to (Brief 09 §6).</summary>
        public IReadOnlyList<Combatant> SwitchTargets(Combatant active) =>
            active != Encounter.Active ? Array.Empty<Combatant>() : Encounter.Initiative.CurrentGroup().Where(x => x != active).ToList();

        /// <summary>
        /// After a turn, each creature that is delaying (in initiative order) may step back in and act next; the first
        /// that does takes the next turn (02 §9 Delay). The creature that has just delayed isn't asked yet.
        /// </summary>
        private void AskDelayers(Combatant justDelayed)
        {
            foreach (var d in Encounter.Initiative.Order.ToList())
            {
                if (d == justDelayed || !Encounter.Initiative.IsDelaying(d) || !IsUp(d)) continue;
                if (!DecisionsFor(d).ReturnFromDelay(this, d)) continue;
                Encounter.ReturnFromDelay(d);
                Say($"{d.Id} stops delaying and acts now.");
                return;
            }
        }

        /// <summary>Carries out one command for the active creature. Returns null if done, or why it was refused.</summary>
        public string Execute(Combatant c, CombatCommand cmd)
        {
            var refused = ExecuteCommand(c, cmd);
            foreach (var line in CloseQuarters.Sweep(Grid, Combatants)) Say(line);
            return refused;
        }

        /// <summary>
        /// Close quarters: the rogue steps into the host's space (the host gets its opportunity attack), then rides along with it.
        /// The step is the rogue's move action, which the power already cost.
        /// </summary>
        private void ShareSpaceMove(Combatant rogue, Combatant host, PowerOutcome outcome)
        {
            if (!IsUp(rogue) || !IsUp(host) || CloseQuarters.Eligible(Grid, rogue, host) != null) return;
            var allowed = new Effect(CloseQuarters.RiderEffect, rogue.Id, DurationKind.EndOfEncounter) { ShareSpaceWith = host.Id };
            rogue.AddEffect(allowed, Encounter.Active?.Id);
            var squares = CloseQuarters.EntrySquares(Grid, rogue, host);
            if (squares.Count == 0)
            {
                rogue.RemoveEffect(allowed);
                Say($"{rogue.Id} can't get into {host.Id}'s space.");
                return;
            }
            var power = rogue.PowerDefinitions.FirstOrDefault(p => p.Effect.Any(s => s.Kind == StepKind.ShareSpace));
            var at = squares.Count == 1 ? squares[0]
                : DecisionsFor(rogue).ChooseSquare(rogue, power, squares, $"Close Quarters: which square of {host.Id}'s space does {rogue.Id} enter?") ?? squares[0];
            if (!squares.Contains(at)) at = squares[0];
            var from = Grid.PositionOf(rogue);
            var path = new[] { at };
            var result = Encounter.MoveOther(rogue, path, 0, oa => OpportunityAttack(oa, rogue));
            if (!result.Legal || result.Stopped || !IsUp(rogue) || !Grid.SpaceOf(host).Contains(Grid.PositionOf(rogue)))
            {
                rogue.RemoveEffect(allowed);
                if (result.Legal) { EmitMove(rogue, from, path, result); HandleTriggers(result.Triggers); }
                Say($"{rogue.Id} doesn't get into {host.Id}'s space.");
                return;
            }
            EmitMove(rogue, from, path, result);
            CloseQuarters.Start(Grid, rogue, host, Encounter.Active?.Id);
            Say($"{rogue.Id} moves into {host.Id}'s space and rides along with it.");
            HandleTriggers(result.Triggers);
        }

        private string ExecuteCommand(Combatant c, CombatCommand cmd)
        {
            if (c != Encounter.Active) return "not this creature's turn";
            switch (cmd.Kind)
            {
                case CommandKind.Move: return Move(c, cmd);
                case CommandKind.Charge: return Charge(c, cmd);
                case CommandKind.UsePower: return UsePower(c, cmd);
                case CommandKind.StandUp:
                    if (!Encounter.StandUp()) return "can't stand up now";
                    Say($"{c.Id} stands up.");
                    return null;
                case CommandKind.SecondWind:
                    if (!Encounter.SecondWind()) return "can't use second wind now";
                    Say($"{c.Id} uses second wind.");
                    PathSecondWind(c);
                    PrimalSecondWind(c);
                    return null;
                case CommandKind.TotalDefense:
                    if (!Encounter.TotalDefense()) return "no standard action left";
                    Say($"{c.Id} takes total defense.");
                    return null;
                case CommandKind.Delay:
                    if (Encounter.Budget == null || Encounter.Budget.ActionsTaken > 0) return "delay only before taking any action";
                    foreach (var line in Encounter.Delay().Lines) Say(line);
                    _delayed = true;
                    return null;
                case CommandKind.FirstAid:
                    return GiveFirstAid(c, cmd);
                case CommandKind.Escape:
                    return EscapeGrab(c);
                case CommandKind.Hide:
                    return Hide(c, cmd);
                case CommandKind.FindHidden:
                    return FindHidden(c);
                case CommandKind.SustainEffect:
                    return SustainEffect(c, cmd);
                case CommandKind.SwitchTo:
                {
                    var ally = cmd.Targets.Count > 0 ? cmd.Targets[0] : null;
                    if (ally == null || !SwitchTargets(c).Contains(ally)) return "only to an ally next in line who hasn't finished its turn";
                    Encounter.PauseTurn();
                    Say($"{c.Id} pauses; {ally.Id} acts.");
                    _paused = true;
                    _switchTo = ally;
                    return null;
                }
                case CommandKind.SpendActionPoint:
                    if (RegainInstead(c)) return null;
                    if (!Encounter.SpendActionPoint(cmd.ExtraAction)) return "can't spend an action point now";
                    Say($"{c.Id} spends an action point for an extra {cmd.ExtraAction.ToString().ToLowerInvariant()} action.");
                    // Inspiring Presence heals; Tactical Presence helps an extra attack (an extra standard action).
                    foreach (var line in ClassFeatures.ActionPointSpent(Grid, c, cmd.ExtraAction == ActionType.Standard, _random)) Say(line);
                    AvengerActionPoint(c);
                    if (c.HasFeat("action-surge")) c.Feature.ActionSurgeFor = cmd.ExtraAction; // +3 to the attack rolls of the extra action
                    PathActionPoint(c);
                    if (c.Has(ClassFeature.EternalAction)) c.Feature.ActionNextTurn = true;
                    ActionRecovery(c, cmd.ExtraAction);
                    OfferActionPointInterrupts(c);
                    return null;
                case CommandKind.HuntersQuarry:
                case CommandKind.WarlocksCurse:
                    return Designate(c, cmd);
                case CommandKind.DreamSlide:
                    return DreamSlide(c, cmd);
                case CommandKind.CurseFollowUp:
                    return CurseFollowUp(c, cmd);
                case CommandKind.Zone:
                    return OrderZone(c, cmd);
                case CommandKind.DrawWeapon:
                case CommandKind.SheatheWeapon:
                case CommandKind.DropWeapon:
                case CommandKind.PickUp:
                case CommandKind.LoadWeapon:
                    return HandleWeapon(c, cmd);
                default:
                    return null;
            }
        }

        /// <summary>After each command: grabs that ended, hiding that ended, and damage notes (zombie weakness, deathless hunger).</summary>
        private void AfterCommand()
        {
            foreach (var line in Grabs.Check(Grid, Combatants)) Say(line);
            foreach (var line in Stealth.Check(Grid, Combatants, OfferChameleon, _random, Encounter.Active)) Say(line);
            foreach (var x in Combatants)
            {
                foreach (var note in x.DamageNotes) Say(note);
                x.DamageNotes.Clear();
            }
            foreach (var x in Combatants.Where(x => x.SavageDemise && !x.SavageDemiseUsed && x.HitPoints.State != LifeState.Conscious).ToList())
                SavageDemise(x);
            foreach (var x in Combatants.Where(x => x.DeathBurstPowerId != null && !x.DeathBurstDone && x.HitPoints.State == LifeState.Dead).ToList())
                DeathBurst(x);
            AllyDrops();
            OfferReversals();
        }

        /// <summary>
        /// Sehanine's Reversal feat (PHB p. 200): no action, ranged 5, "You roll a natural 20 on a saving throw. Choose an enemy
        /// within range; that creature gains the condition you just saved against." Every condition of the effect is applied.
        /// </summary>
        public void OfferReversals()
        {
            foreach (var hero in Combatants.Where(x => x.ReversalPending.Count > 0).ToList())
            {
                var pending = hero.ReversalPending.ToList();
                hero.ReversalPending.Clear();
                var power = hero.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.NaturalTwentySave);
                if (power == null || !IsUp(hero) || !Grid.IsPlaced(hero)) continue;
                foreach (var effect in pending)
                {
                    if (!PowerResolver.CanOffer(hero, power)) break;
                    var foes = Combatants.Where(e => !e.IsAllyOf(hero) && IsUp(e) && Grid.IsPlaced(e)
                        && Targeting.Range(Grid, Grid.SpaceOf(hero), Grid.SpaceOf(e)) <= Math.Max(1, power.Range.Distance)
                        && GridGeometry.LineOfSight(Grid, Grid.SpaceOf(hero), Grid.SpaceOf(e))).ToList();
                    if (foes.Count == 0 || !DecisionsFor(hero).UseTrigger(this, new TriggerOffer(hero, power, null))) continue;
                    var foe = foes.Count == 1 ? foes[0] : DecisionsFor(hero).ChooseCreature(hero, foes) ?? foes[0];
                    hero.Powers.TryUse(power.Id);
                    var copy = new Effect($"{power.Name} ({effect.Name})", hero.Id, DurationKind.SaveEnds, foe.Id);
                    foreach (var cond in effect.Conditions) copy.Conditions.Add(cond);
                    foe.AddEffect(copy, hero.Id);
                    Say($"{hero.Id} rolled a natural 20 on a saving throw and uses {power.Name}: {foe.Id} gains {string.Join(", ", effect.Conditions)} (save ends).");
                    break; // one use per encounter
                }
            }
        }

        /// <summary>"Recharge when an ally drops to 0 hit points" (MV Gnoll Pack Lord's demonic frenzy): checked after each command.</summary>
        private void AllyDrops()
        {
            foreach (var c in Combatants.Where(x => x.RechargeWhenAllyDrops != null && IsUp(x)).ToList())
                foreach (var a in Combatants.Where(a => a != c && a.IsAllyOf(c) && a.HitPoints.State != LifeState.Conscious && c.AlliesCountedDown.Add(a.Id)).ToList())
                {
                    c.Powers.Recharge(c.RechargeWhenAllyDrops);
                    Say($"{a.Id} drops to 0 hit points: {c.Id}'s {c.RechargeWhenAllyDrops} recharges.");
                }
        }

        /// <summary>
        /// "Death Burst (necrotic). Trigger: the ghast drops to 0 hit points. Attack (no action): close burst 2" (MM3 Ghast): the
        /// power named by the death burst trait, set off once, right after the command that dropped the creature.
        /// </summary>
        private void DeathBurst(Combatant c)
        {
            c.DeathBurstDone = true;
            var burst = c.PowerDefinitions.FirstOrDefault(p => p.Id == c.DeathBurstPowerId);
            if (burst == null || !Grid.IsPlaced(c)) return;
            var area = PowerResolver.AreaChoices(Grid, c, burst).Cast<GridRect?>().FirstOrDefault();
            if (area == null) return;
            var targets = PowerResolver.AreaTargets(Grid, c, burst, area.Value);
            Say($"{c.Id} bursts: {burst.Name}.");
            Report(c, PowerResolver.Resolve(Grid, c, burst, targets, _random, DecisionsFor(c), Encounter.Active?.Id,
                new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift, Area = area }));
        }

        /// <summary>
        /// "Savage Demise (encounter). Trigger: the orc drops to 0 hit points. Effect (free action): the orc takes a standard action"
        /// (MV Battletested Orc, errata 08/2012: usage Encounter). The monster's best single-target attack that reaches an enemy; the
        /// ones that need an area are left out. Noticed after the command that dropped it, so before anyone else acts.
        /// </summary>
        private void SavageDemise(Combatant c)
        {
            c.SavageDemiseUsed = true;
            if (!Grid.IsPlaced(c)) return;
            double Damage(PowerDefinition p) => p.Hit.Where(st => st.Kind == StepKind.Damage).Sum(st =>
                st.Flat + (string.IsNullOrEmpty(st.Dice) ? 0 : DiceExpression.Parse(st.Dice).Count * (DiceExpression.Parse(st.Dice).Sides + 1) / 2.0));
            var foes = Combatants.Where(f => !f.IsAllyOf(c) && f.HitPoints.State != LifeState.Dead && Grid.IsPlaced(f)).OrderBy(f => f.HitPoints.Current).ThenBy(f => f.Id, StringComparer.Ordinal).ToList();
            var pick = c.PowerDefinitions
                .Where(p => p.Attack != null && !p.IsTriggered && p.Action == PowerAction.Standard && c.Powers.IsAvailable(p.Id)
                            && !PowerResolver.UsesArea(p) && !(p.Maneuver != null && p.Maneuver.Charge))
                .OrderByDescending(Damage)
                .SelectMany(p => foes.Select(f => (power: p, foe: f)))
                .FirstOrDefault(x => PowerResolver.CheckUse(Grid, c, x.power, new[] { x.foe }) == null);
            if (pick.power == null)
            {
                Say($"{c.Id} uses savage demise, but has nothing to attack.");
                return;
            }
            Say($"{c.Id} uses savage demise: a free standard action.");
            c.Powers.TryUse(pick.power.Id);
            var outcome = PowerResolver.Resolve(Grid, c, pick.power, new[] { pick.foe }, _random, DecisionsFor(c), Encounter.Active?.Id,
                new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift });
            Report(c, outcome);
        }

        /// <summary>
        /// Chameleon (rogue.md PHB p. 120): "You are hidden and lose cover or concealment against an opponent" (immediate interrupt, at-will).
        /// Asks the rogue's player; true if the rogue uses it.
        /// </summary>
        private bool OfferChameleon(Combatant hider)
        {
            if (hider == Encounter.Active || !IsUp(hider) || !hider.ImmediateActionAvailable || !hider.Conditions.CanTakeImmediateOrOpportunityActions) return false;
            var p = hider.PowerDefinitions.FirstOrDefault(x => x.Trigger == TriggerKind.HiddenLosesCover && PowerResolver.CanOffer(hider, x));
            if (p == null || !DecisionsFor(hider).UseTrigger(this, new TriggerOffer(hider, p, null)) || !Encounter.UseImmediateAction(hider)) return false;
            Say($"{hider.Id} uses {p.Name}.");
            return true;
        }

        // ---- Escaping a grab (02 §9 "Escape (RC p. 243)") ----

        private string EscapeGrab(Combatant c)
        {
            if (!Grabs.GrabsOn(c).Any()) return "not grabbed";
            if (!Encounter.TakeAction(ActionType.Move)) return "no move action left";
            var (escaped, log) = Grabs.Escape(Combatants, c, _random);
            Say(log);
            if (!escaped) return null;
            // "If the check succeeds, the immobilizing effect ends on the creature, which can then shift 1 square."
            var path = DecisionsFor(c).ShiftPath(c, 1) ?? Array.Empty<GridPos>();
            if (path.Count == 0 || !c.CanShift) return null;
            var check = Movement.Validate(Grid, c, path.Take(1).ToList(), MoveMode.Shift);
            if (!check.Legal || !BeforeShift(c)) return null;
            var from = Grid.PositionOf(c);
            Grid.Place(c, check.End);
            EmitMove(c, from, path.Take(1).ToList(), check);
            HandleTriggers(PowerResolver.MovementTriggers(Grid, c, from, path.Take(1).ToList(), shifted: true));
            return null;
        }

        // ---- Hiding and finding the hidden (01 §3 "Stealth (RC pp. 152–154)", "Perception (RC pp. 150–151)") ----

        private string Hide(Combatant c, CombatCommand cmd)
        {
            if (cmd.Path.Count > 0)
            {
                _hiding = true;
                string why;
                try { why = Move(c, CombatCommand.Move(cmd.Path, MoveMode.Walk)); }
                finally { _hiding = false; }
                if (why != null) return why;
                if (!CanStillAct(c)) return null;
            }
            else if (!Encounter.TakeAction(ActionType.Move)) return "no move action left";
            foreach (var line in Stealth.Hide(Grid, Combatants, c, cmd.Path.Count, _random)) Say(line);
            return null;
        }

        /// <summary>
        /// Sustains the effects one of the creature's powers put on others (wizard invisibility, "Sustain Standard: if the target is
        /// within range, you can sustain the effect"). Effects of a target that has gone out of range are left to lapse.
        /// </summary>
        private string SustainEffect(Combatant c, CombatCommand cmd)
        {
            var power = c.PowerDefinitions.FirstOrDefault(p => p.Id == cmd.PowerId);
            if (power?.SustainAction == null) return "that power isn't sustained";
            var held = Combatants.SelectMany(o => o.Effects.Select(e => (Holder: o, Effect: e)))
                .Where(x => x.Effect.Duration == DurationKind.Sustain && x.Effect.SourceId == c.Id && x.Effect.Name.StartsWith(power.Name + " (", StringComparison.Ordinal)).ToList();
            if (held.Count == 0) return $"you aren't sustaining {power.Name}";
            var ready = held.Where(x => !x.Effect.CreatedThisTurnOfCreator && !x.Effect.SustainedThisTurn).ToList();
            if (ready.Count == 0) return $"{power.Name} can't be sustained yet, or already was this turn";
            var action = Encounter.ToActionType(power.SustainAction.Value);
            if (!Encounter.TakeAction(action)) return $"no {action.ToString().ToLowerInvariant()} action left";
            foreach (var group in ready.GroupBy(x => x.Effect.CannotSeeId ?? x.Holder.Id))
            {
                var subject = Combatants.FirstOrDefault(x => x.Id == group.Key);
                bool inRange = subject != null && IsUp(subject) && Grid.IsPlaced(subject) && Grid.IsPlaced(c)
                    && Targeting.Range(Grid, Grid.SpaceOf(c), Grid.SpaceOf(subject)) <= Math.Max(1, Math.Max(power.Range.Distance, power.Range.Size));
                if (!inRange)
                {
                    Say($"{group.Key} is out of range: {power.Name} on it will lapse.");
                    continue;
                }
                foreach (var x in group) TurnBoundaries.Sustain(x.Effect, c.Id);
                Say($"{c.Id} sustains {power.Name} on {group.Key}.");
                int cost = group.Max(x => x.Effect.SustainDamage);
                if (cost > 0) Harm(c, cost, DamageTypes.None, power.Name);
                if (power.Secondary != null && power.Secondary.OnSustain && IsUp(c))
                {
                    var again = new PowerDefinition
                    {
                        Id = power.Id, Name = power.Name, Owner = power.Owner, Kind = power.Kind, Usage = PowerUsage.AtWill, Action = PowerAction.Free,
                        Keywords = power.Keywords, Range = power.Range, Target = power.Target, Attack = power.Secondary.Attack,
                        Hit = power.Secondary.Hit, Miss = power.Secondary.Miss,
                    };
                    Report(c, PowerResolver.Resolve(Grid, c, again, new[] { subject }, _random, DecisionsFor(c), c.Id,
                        new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                }
            }
            return null;
        }

        private string FindHidden(Combatant c)
        {
            if (!Stealth.HiddenFrom(c).Any()) return "no enemy is hidden from you";
            if (!Encounter.TakeAction(ActionType.Minor)) return "no minor action left";
            foreach (var line in Stealth.Find(Grid, Combatants, c, _random)) Say(line);
            return null;
        }

        // ---- Hunter's Quarry and Warlock's Curse (ranger.md PHB p. 104; warlock.md PHB p. 131) ----

        private string Designate(Combatant c, CombatCommand cmd)
        {
            var target = cmd.Targets.FirstOrDefault();
            if (target == null) return "no target chosen";
            bool quarry = cmd.Kind == CommandKind.HuntersQuarry;
            var why = quarry ? ClassFeatures.WhyNoQuarry(Grid, c, target) : ClassFeatures.WhyNoCurse(Grid, c, target);
            if (why != null) return why;
            if (!Encounter.TakeAction(ActionType.Minor)) return "no minor action left";
            if (quarry)
            {
                ClassFeatures.DesignateQuarry(c, target);
                Say($"{c.Id} makes {target.Id} its quarry.");
            }
            else
            {
                ClassFeatures.Curse(c, target);
                Say($"{c.Id} places a Warlock's Curse on {target.Id}.");
                TwofoldCurse(c, target);
            }
            return null;
        }

        private void CheckDefeated()
        {
            foreach (var line in ClassFeatures.CheckDefeated(Grid, Combatants, DecisionsFor, _random)) Say(line);
            AvengerDefeated();
        }

        // ---- Weapons in hand (Brief 08 G11; 02 "Manipulating Objects (RC pp. 244–246)") ----

        private string HandleWeapon(Combatant c, CombatCommand cmd)
        {
            string why;
            switch (cmd.Kind)
            {
                case CommandKind.DrawWeapon: why = cmd.Weapon == null ? "no weapon chosen" : Hands.WhyCannotDraw(c, cmd.Weapon); break;
                case CommandKind.SheatheWeapon:
                case CommandKind.DropWeapon: why = Hands.Held(c, cmd.Hand) == null ? "nothing in that hand" : null; break;
                case CommandKind.PickUp: why = cmd.Item == null ? "nothing chosen" : Hands.WhyCannotPickUp(c, cmd.Item, Grid); break;
                default: why = Hands.WhyCannotLoad(c); break;
            }
            if (why != null) return why;
            if (cmd.Kind != CommandKind.DropWeapon && !Encounter.TakeAction(ActionType.Minor)) return "no minor action left";
            switch (cmd.Kind)
            {
                case CommandKind.DrawWeapon:
                    Hands.Draw(c, cmd.Weapon);
                    Say($"{c.Id} draws a {cmd.Weapon.Name.ToLowerInvariant()}.");
                    break;
                case CommandKind.SheatheWeapon:
                    Say($"{c.Id} puts away a {Hands.Sheathe(c, cmd.Hand).Name.ToLowerInvariant()}.");
                    break;
                case CommandKind.DropWeapon:
                    Say($"{c.Id} drops a {Hands.Drop(c, cmd.Hand, Grid).Weapon.Name.ToLowerInvariant()}.");
                    break;
                case CommandKind.PickUp:
                    Hands.PickUp(c, cmd.Item, Grid);
                    Say($"{c.Id} picks up a {cmd.Item.Weapon.Name.ToLowerInvariant()}.");
                    break;
                default:
                    var w = Hands.Unloaded(c);
                    Hands.Load(c);
                    Say($"{c.Id} loads a {w.Name.ToLowerInvariant()}.");
                    break;
            }
            return null;
        }

        // ---- Movement ----

        private string Move(Combatant c, CombatCommand cmd)
        {
            var check = Movement.Validate(Grid, c, cmd.Path, cmd.Mode, null, cmd.DoubleMove ? Movement.Allowance(c, cmd.Mode) : 0);
            if (!check.Legal) return check.Reason;
            bool minorShift = cmd.Mode == MoveMode.Shift && c.Feature.ShiftAsMinor && Encounter.Budget.CanTake(ActionType.Minor);
            if (!minorShift && !Encounter.Budget.CanTake(ActionType.Move)) return "no move action left";
            if (cmd.Mode == MoveMode.Shift && !BeforeShift(c))
            {
                // The interrupt invalidated the shift: the action is lost (02 §2 Action Types, Interrupt).
                Encounter.TakeAction(ActionType.Move);
                return null;
            }
            if ((cmd.Mode == MoveMode.Walk || cmd.Mode == MoveMode.Run) && MovementCancelled(c))
            {
                Encounter.TakeAction(ActionType.Move); // the action is spent; the movement doesn't happen
                return null;
            }
            var start = Grid.PositionOf(c);
            var result = Encounter.MoveAsking(cmd.Path, cmd.Mode, null, cmd.DoubleMove, oa => OpportunityAttack(oa, c));
            if (!result.Legal) return result.Reason;
            _moveRan = cmd.Mode == MoveMode.Run;
            EmitMove(c, start, cmd.Path, result);
            _moveRan = false;
            HandleTriggers(result.Triggers);
            ArchersMobility(c, start);
            return null;
        }

        private string Charge(Combatant c, CombatCommand cmd)
        {
            var target = cmd.Targets.FirstOrDefault();
            // "Make a melee basic attack or bull rush against the target, with +1 to the attack roll."
            var mba = cmd.PowerId == null ? c.MeleeBasicAttack : c.PowerDefinitions.FirstOrDefault(p => p.Id == cmd.PowerId && (p.IsBullRush || SteelGraceCharge(c, p) || AvengerCharge(p) || PrimalCharge(p)));
            if (target == null || mba == null) return "a charge needs a target and a melee basic attack or bull rush";
            var start = Grid.PositionOf(c);
            AvengerChargeStarts(c, mba);
            var result = Encounter.MoveAsking(cmd.Path, MoveMode.Charge, target, false, oa => OpportunityAttack(oa, c));
            if (!result.Legal) return result.Reason;
            EmitMove(c, start, cmd.Path, result);
            HandleTriggers(result.Triggers);
            if (result.Stopped || !IsUp(c) || !Grid.IsPlaced(target) || target.HitPoints.IsDead) return null;
            if (PowerResolver.CheckUse(Grid, c, mba, new[] { target }) != null)
            {
                Say($"{c.Id} can't reach {target.Id} at the end of the charge.");
                return null;
            }
            if (!BeforeAttack(c, mba, new[] { target })) return null;
            OfferChargeGuides(c);
            if (!IsUp(c) || !IsUp(target)) return null;
            var outcome = PowerResolver.Resolve(Grid, c, mba, new[] { target }, _random, DecisionsFor(c), c.Id,
                new ResolveOptions { Charge = true, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor });
            Report(c, outcome);
            ChargeAftermath(c, target, outcome.Targets.Any(t => t.Hit));
            if (IsUp(c)) OfferAllyCharges(c, target);
            return null;
        }

        /// <summary>Guide the charge: on a hit the target is pushed 2 squares and the ally may shift 2 to stay adjacent; the effect ends either way.</summary>
        private void ChargeAftermath(Combatant c, Combatant target, bool hit)
        {
            foreach (var boost in c.Effects.Where(e => e.ChargePush > 0).ToList())
            {
                c.RemoveEffect(boost);
                foreach (var spent in c.Effects.Where(e => e.NextAttackDamage > 0 && e.SourceId == boost.SourceId).ToList()) c.RemoveEffect(spent); // a miss leaves the bonus unused
                if (!hit || !IsUp(target) || !Grid.IsPlaced(target) || !IsUp(c) || !target.CanBeForceMoved) continue;
                var path = DecisionsFor(c).ForcedMovePath(c, target, ForcedMoveKind.Push, boost.ChargePush) ?? Array.Empty<GridPos>();
                var check = ForcedMovement.Validate(Grid, target, ForcedMoveKind.Push, Grid.SpaceOf(c), boost.ChargePush, path);
                if (path.Count > 0 && check.Legal) Say($"{c.Id} pushes {target.Id} to {ForcedMovement.Apply(Grid, target, check, path, _random)} (guide the charge).");
                if (boost.ChargeShift <= 0 || GridGeometry.Adjacent(Grid.SpaceOf(c), Grid.SpaceOf(target)) || !c.CanShift) continue;
                var shift = DecisionsFor(c).ShiftPath(c, boost.ChargeShift) ?? Array.Empty<GridPos>();
                if (shift.Count == 0) continue;
                var ok = Movement.Validate(Grid, c, shift, MoveMode.Shift, null, boost.ChargeShift - 1);
                if (ok.Legal && GridGeometry.Adjacent(BattleGrid.SpaceAt(c, ok.End), Grid.SpaceOf(target)))
                {
                    Grid.Place(c, ok.End);
                    Say($"{c.Id} shifts to {ok.End} to stay next to {target.Id}.");
                }
            }
        }

        private void EmitMove(Combatant c, GridPos start, IReadOnlyList<GridPos> path, MoveResult result)
        {
            PolearmGamble(c, start, path);
            int steps = path.ToList().IndexOf(result.End) + 1;
            if (result.End == start) steps = 0;
            var taken = path.Take(Math.Max(0, steps)).ToList();
            if (taken.Count > 0)
                Emit(new CombatEvent { Kind = CombatEventKind.Moved, Actor = c, Path = taken, Text = $"{c.Id} moves to {result.End}." });
            Say(result.Stopped ? $"{c.Id}'s move stops at {result.End}." : $"{c.Id} moves to {result.End}.");
            // Cloud of daggers, freezing cloud: entering the zone, even passing through it.
            foreach (var line in Zones.CheckEntered(Grid, _random, c, taken)) Say(line);
            ZoneAttacks();
            if (taken.Count > 0) EnemyLeft(c, start);
            // Web: ending a move in the zone immobilizes the creature.
            foreach (var line in Zones.EndedMove(Grid, c)) Say(line);
            // Dire radiance: moving nearer the warlock on its own turn.
            var size = Grid.SpaceOf(c);
            foreach (var line in EffectHooks.Moved(Grid, c, new GridRect(start.X, start.Y, size.Width, size.Height), c == Encounter.Active, _random)) Say(line);
            AvengerMoved(c, start);
            // Walking wounded: a move of more than half the creature's speed in one action ends with it prone.
            if (IsUp(c) && taken.Count > 0 && c.Effects.Any(e => e.FallsProneIfMovesFar) && result.Cost * 2 > Movement.Allowance(c, MoveMode.Walk))
            {
                c.SetProne(true);
                Say($"{c.Id} moved more than half its speed and falls prone.");
            }
            // Moving more than 2 squares while hidden needs a new Stealth check (01 §3 "Stealth (RC pp. 152–154)").
            if (!_hiding && c == Encounter.Active)
                foreach (var line in Stealth.Moved(Grid, Combatants, c, taken.Count, _moveRan, _random)) Say(line);
        }

        private bool _moveRan;
        private bool _hiding;

        /// <summary>Asks an enemy about an opportunity attack; resolves it. Null if declined; true if it stops the move.</summary>
        private bool? OpportunityAttack(ProvokedAttack oa, Combatant mover)
        {
            if (oa.Zone != null) return ZoneOpportunity(oa.Zone, mover, "");
            var attacker = oa.Attacker;
            // Hit and run: leaving the first square next to the target doesn't provoke from it (ranger.md PHB p. 105).
            if (EffectHooks.IgnoresOpportunityAttack(mover, attacker))
            {
                Say($"{mover.Id} leaves {attacker.Id} without provoking an opportunity attack (hit and run).");
                return null;
            }
            var mba = attacker.Has(ClassFeature.ArcaneRiposte) ? ArcaneRiposte(attacker) : attacker.MeleeBasicAttack;
            mba = HeavyBladeAttack(attacker, mover, mba);
            if (mba == null || PowerResolver.CheckUse(Grid, attacker, mba, new[] { mover }) != null) return null;
            if (!DecisionsFor(attacker).TakeOpportunityAttack(this, attacker, mover)) return null;
            // Intercepting swat (MV Orc Pummeler): "An enemy makes an opportunity attack against the orc": it uses its power against that enemy first (free action).
            var swat = mover.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.OpportunityAttackedBy && mover.Powers.IsAvailable(p.Id));
            if (swat != null && IsUp(mover) && PowerResolver.CheckUse(Grid, mover, swat, new[] { attacker }) == null && mover.Powers.TryUse(swat.Id))
            {
                Say($"{mover.Id} intercepts {attacker.Id}'s opportunity attack with {swat.Name} (free action).");
                Report(mover, PowerResolver.Resolve(Grid, mover, swat, new[] { attacker }, _random, DecisionsFor(mover), Encounter.Active?.Id,
                    new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                if (!IsUp(attacker)) return !IsUp(mover) || !CanKeepMoving(mover);
            }
            // Bloody path: "Every enemy that can make an opportunity attack against you ... attacks itself".
            if (mover.Effects.Any(e => e.OpportunityBackfire))
            {
                Encounter.UseOpportunityAction(attacker);
                Say($"{attacker.Id}'s opportunity attack turns on itself.");
                foreach (var line in PowerResolver.HitSelf(Grid, attacker, _random)) Say(line);
                return !CanKeepMoving(mover);
            }
            Say($"{attacker.Id} makes an opportunity attack against {mover.Id}.");
            var outcome = PowerResolver.Resolve(Grid, attacker, mba, new[] { mover }, _random, DecisionsFor(attacker),
                Encounter.Active?.Id, new ResolveOptions { OpportunityAttack = true, ChoicesFor = DecisionsFor });
            Report(attacker, outcome);
            bool hit = outcome.Targets.Any(t => t.Hit);
            if (hit) TwoWeaponFlurry(attacker, mover);
            // Combat Superiority: an enemy struck by the fighter's opportunity attack stops moving (fighter.md PHB p. 76).
            return !IsUp(mover) || !CanKeepMoving(mover) || (hit && attacker.Has(ClassFeature.CombatSuperiority));
        }

        private static bool CanKeepMoving(Combatant c)
        {
            var k = c.Conditions;
            return !(k.Has(Condition.Immobilized) || k.Has(Condition.Restrained) || k.Has(Condition.Stunned)
                     || k.Has(Condition.Prone) || k.Has(Condition.Unconscious) || k.Has(Condition.Helpless));
        }

        // ---- Powers ----

        private string UsePower(Combatant c, CombatCommand cmd)
        {
            var power = c.PowerDefinitions.FirstOrDefault(p => p.Id == cmd.PowerId);
            if (power == null) return $"{c.Id} has no power '{cmd.PowerId}'";
            if (power.IsTriggered) return "a triggered power is used only when it is offered";
            if (!c.Powers.IsAvailable(power.Id)) return $"{power.Name} is expended";
            var action = Encounter.ToActionType(power.Action);
            if (!Encounter.Budget.CanTake(action)) return $"no {action.ToString().ToLowerInvariant()} action left";
            var targets = cmd.Targets;
            if (cmd.Area != null && PowerResolver.UsesArea(power) && targets.Count == 0)
                targets = PowerResolver.AreaTargets(Grid, c, power, cmd.Area.Value);
            // Iron dragon charge: "you must charge as part of this attack", so the target needn't be in reach before the charge.
            bool charging = power.Maneuver != null && power.Maneuver.Charge;
            var why = PowerResolver.CheckUse(Grid, c, power, targets, cmd.Area, null, cmd.TargetZone, skipReach: charging);
            if (why != null) return why;

            // Movement the power allows before its attack (nimble strike, deft strike): the targets must still be valid after it.
            bool moved = false;
            if (power.Maneuver != null && power.Maneuver.Before)
            {
                _hiding = power.Effect.Any(s => s.Kind == StepKind.StealthCheck);
                bool? m;
                try { m = Maneuver(c, power, targets, before: true); }
                finally { _hiding = false; }
                if (m == null)
                {
                    Encounter.TakeAction(action); // the movement provoked an attack that took the user out
                    return null;
                }
                moved = m.Value;
                if (charging && !moved)
                {
                    Say($"{power.Name}: {c.Id} must charge to use it.");
                    return null;
                }
                if (PowerResolver.CheckUse(Grid, c, power, targets, cmd.Area) != null)
                {
                    Say($"{c.Id} can no longer reach the target with {power.Name}.");
                    Encounter.TakeAction(action);
                    return null;
                }
            }

            if (power.Attack != null && !BeforeAttack(c, power, targets))
            {
                // An interrupt or opportunity attack dropped or disabled the attacker: the action is lost.
                Encounter.TakeAction(action);
                return null;
            }
            var outcome = Encounter.UsePower(power, targets, DecisionsFor(c), new ResolveOptions { BeforeShift = BeforeShift, Area = cmd.Area, TargetZone = cmd.TargetZone, ChoicesFor = DecisionsFor, Charge = charging && moved, WoundBonus = BolsteringBlood(c, power) });
            if (!outcome.Used) return outcome.Reason;
            Report(c, outcome);
            PathAfterHealingPower(c, power, targets);
            HandleTriggers(outcome.Triggers);
            if (charging && moved && IsUp(c)) OfferAllyCharges(c, targets.FirstOrDefault());
            if (power.Maneuver != null && power.Maneuver.After && !moved && IsUp(c) && Encounter.Active == c)
            {
                _hiding = power.Effect.Any(s => s.Kind == StepKind.StealthCheck);
                try { Maneuver(c, power, targets, before: false); }
                finally { _hiding = false; }
            }
            return null;
        }

        /// <summary>
        /// Asks for and makes the movement a power allows before or after its attack. Returns whether the user moved, or null
        /// if an opportunity attack or interrupt left it unable to act. Before the attack, a path that would leave a target
        /// out of reach is refused (the user is asked again, up to three times).
        /// </summary>
        private bool? Maneuver(Combatant c, PowerDefinition power, IReadOnlyList<Combatant> targets, bool before)
        {
            var m = power.Maneuver;
            int distance = m.Distance + (m.DistanceAbility != null ? c.AbilityModifier(m.DistanceAbility.Value) : 0)
                           + (m.Speed ? Movement.Allowance(c, MoveMode.Walk) : 0);
            if (m.MinimumOne) distance = Math.Max(1, distance);
            var mode = m.Charge ? MoveMode.Charge : m.Shift ? MoveMode.Shift : MoveMode.Walk;
            var chargeTarget = m.Charge ? targets.FirstOrDefault() : null;
            if (m.Charge && chargeTarget == null) return false;
            if (distance <= 0 || (m.Shift && !c.CanShift)) return false;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var path = DecisionsFor(c).ManeuverPath(c, power, targets, distance, before) ?? Array.Empty<GridPos>();
                if (path.Count == 0) return false;
                var check = Movement.Validate(Grid, c, path, mode, chargeTarget, distance - Movement.Allowance(c, mode));
                if (!check.Legal || path.Count > distance)
                {
                    Say($"{c.Id} can't move that way ({(check.Legal ? $"at most {distance} squares" : check.Reason)}).");
                    continue;
                }
                if (m.EndsInShelter)
                {
                    // Shadow stride: "to a square where you have cover or concealment" against everyone it is hidden from.
                    var from0 = Grid.PositionOf(c);
                    Grid.Place(c, check.End);
                    bool shelter = Stealth.HiddenFromWhom(Combatants, c).All(o => Stealth.CanRemainHidden(Grid, o, c));
                    Grid.Place(c, from0);
                    if (!shelter)
                    {
                        Say($"{c.Id} needs a square with cover or concealment.");
                        continue;
                    }
                }
                // Into the fray: "as long as you can end your move adjacent to an enemy".
                if (m.EndAdjacentToEnemy)
                {
                    var end = BattleGrid.SpaceAt(c, check.End);
                    if (!Grid.Combatants.Any(e => !e.IsAllyOf(c) && e != c && IsUp(e) && Grid.IsPlaced(e) && GridGeometry.Adjacent(end, Grid.SpaceOf(e))))
                    {
                        Say($"{power.Name}: the move must end next to an enemy.");
                        continue;
                    }
                }
                if (before)
                {
                    var start = Grid.PositionOf(c);
                    Grid.Place(c, check.End);
                    bool ok = PowerResolver.CheckUse(Grid, c, power, targets) == null;
                    Grid.Place(c, start);
                    if (!ok)
                    {
                        Say($"From there {c.Id} couldn't use {power.Name} on its target.");
                        continue;
                    }
                }
                if (m.Shift && !BeforeShift(c)) return CanStillAct(c) ? false : (bool?)null;
                var from = Grid.PositionOf(c);
                var result = Encounter.PowerMove(path, mode, distance, oa => m.NoOpportunity ? null : OpportunityAttack(oa, c), chargeTarget);
                if (!result.Legal) return false;
                EmitMove(c, from, path, result);
                HandleTriggers(result.Triggers);
                if (!CanStillAct(c)) return null;
                return result.End != from;
            }
            return false;
        }

        /// <summary>
        /// What happens before an attack lands: opportunity attacks for ranged and area attacks made next to an enemy, and
        /// Combat Challenge's interrupt. Returns false if the attacker can no longer make the attack.
        /// </summary>
        private bool BeforeAttack(Combatant attacker, PowerDefinition power, IReadOnlyList<Combatant> targets)
        {
            var kind = PowerResolver.AttackKindOf(power, PowerResolver.RangedMode(Grid, attacker, power, targets) ?? false);
            if ((kind == AttackKind.Ranged || kind == AttackKind.Area) && power.Attack?.NoOpportunity != true)
            {
                foreach (var enemy in Movement.ProvokedByRangedOrArea(Grid, attacker).ToList())
                {
                    if (!Encounter.CanUseOpportunityAction(enemy)) continue;
                    var mba = enemy.MeleeBasicAttack;
                    if (mba == null || PowerResolver.CheckUse(Grid, enemy, mba, new[] { attacker }) != null) continue;
                    if (!DecisionsFor(enemy).TakeOpportunityAttack(this, enemy, attacker)) continue;
                    Encounter.UseOpportunityAction(enemy);
                    Say($"{enemy.Id} makes an opportunity attack against {attacker.Id} for using a {kind.ToString().ToLowerInvariant()} power.");
                    var outcome = PowerResolver.Resolve(Grid, enemy, mba, new[] { attacker }, _random, DecisionsFor(enemy),
                        Encounter.Active?.Id, new ResolveOptions { OpportunityAttack = true, ChoicesFor = DecisionsFor });
                    Report(enemy, outcome);
                    if (!CanStillAct(attacker)) return false;
                }
                // Astral defenders: a conjured soldier next to the attacker makes the opportunity attack for its owner.
                foreach (var z in Zones.ProvokedByRangedOrArea(Grid, attacker).ToList())
                {
                    ZoneOpportunity(z, attacker, $" for using a {kind.ToString().ToLowerInvariant()} power");
                    if (!CanStillAct(attacker)) return false;
                }
            }
            foreach (var fighter in ChallengersOf(attacker).Where(f => !targets.Contains(f)).ToList())
            {
                OfferCombatChallenge(fighter, attacker, "attacks someone else");
                if (!CanStillAct(attacker)) return false;
            }
            // Interceding strike (MV Town Guard p. 171): "An enemy marked by the town guard makes an attack that doesn't include
            // it as a target" (immediate interrupt).
            foreach (var guard in Combatants.Where(g => g != attacker && !g.IsAllyOf(attacker) && attacker.MarkedBy == g.Id
                                                        && !targets.Contains(g) && g != Encounter.Active && IsUp(g)).ToList())
            {
                var p = guard.PowerDefinitions.FirstOrDefault(x => x.Trigger == TriggerKind.MarkedEnemyAttacksOther && PowerResolver.CanOffer(guard, x)
                                                                   && PowerResolver.CheckUse(Grid, guard, x, new[] { attacker }) == null);
                if (p == null) continue;
                var offer = new TriggerOffer(guard, p, attacker);
                if (!DecisionsFor(guard).UseTrigger(this, offer)) continue;
                var outcome = Encounter.UseTriggeredPower(offer, new[] { attacker }, DecisionsFor(guard), new ResolveOptions { ChoicesFor = DecisionsFor });
                if (!outcome.Used) continue;
                Say($"{guard.Id} interrupts as {attacker.Id} attacks someone else ({p.Name}).");
                Report(guard, outcome);
                if (!CanStillAct(attacker)) return false;
            }
            // Deadly positioning (rogue.md PHB p. 121): while adjacent to the target, the rogue slides it 1 square before each melee attack
            // against it. The slide must leave the target next to the rogue, so the attack can still be made.
            if (kind == AttackKind.Melee)
                foreach (var e in attacker.Effects.Where(x => x.Hook == EffectHook.SlidesTargetBeforeMeleeAttack).ToList())
                {
                    var victim = targets.FirstOrDefault(t => t.Id == e.HookCreatureId);
                    if (victim == null || !Grid.IsPlaced(victim) || !Grid.IsPlaced(attacker) || !victim.CanBeForceMoved
                        || !GridGeometry.Adjacent(Grid.SpaceOf(attacker), Grid.SpaceOf(victim))) continue;
                    var path = DecisionsFor(attacker).ForcedMovePath(attacker, victim, ForcedMoveKind.Slide, e.HookFlat) ?? Array.Empty<GridPos>();
                    var check = ForcedMovement.Validate(Grid, victim, ForcedMoveKind.Slide, Grid.SpaceOf(attacker), e.HookFlat, path);
                    if (path.Count == 0 || !check.Legal) continue;
                    if (!GridGeometry.Adjacent(Grid.SpaceOf(attacker), BattleGrid.SpaceAt(victim, path[path.Count - 1])))
                    {
                        Say($"{attacker.Id} can't slide {victim.Id} there and still reach it.");
                        continue;
                    }
                    Say($"{attacker.Id} slides {victim.Id} to {ForcedMovement.Apply(Grid, victim, check, path, _random)} ({e.Name}).");
                }
            if (!AnswerWatched(attacker, targets, shifting: false, reaction: false)) return false;
            // Riposte strike: "If the target attacks you ..., you make your riposte against the target as an immediate
            // interrupt" (rogue.md PHB p. 118).
            foreach (var e in attacker.Effects.Where(x => x.Hook == EffectHook.Riposte && x.HookPower != null).ToList())
            {
                var rogue = Combatants.FirstOrDefault(x => x.Id == e.HookCreatureId);
                if (rogue == null || !targets.Contains(rogue) || !IsUp(rogue) || !rogue.ImmediateActionAvailable
                    || !rogue.Conditions.CanTakeImmediateOrOpportunityActions) continue;
                if (PowerResolver.CheckUse(Grid, rogue, e.HookPower, new[] { attacker }) != null) continue;
                if (!DecisionsFor(rogue).UseTrigger(this, new TriggerOffer(rogue, e.HookPower, attacker))) continue;
                if (!Encounter.UseImmediateAction(rogue)) continue;
                attacker.RemoveEffect(e);
                Say($"{rogue.Id} ripostes as {attacker.Id} attacks.");
                var outcome = PowerResolver.Resolve(Grid, rogue, e.HookPower, new[] { attacker }, _random, DecisionsFor(rogue),
                    Encounter.Active?.Id, new ResolveOptions { ChoicesFor = DecisionsFor });
                Report(rogue, outcome);
                if (!CanStillAct(attacker)) return false;
            }
            return true;
        }

        /// <summary>Before a creature shifts: Combat Challenge's interrupt. Returns false if it can no longer shift.</summary>
        private bool BeforeShift(Combatant mover)
        {
            foreach (var fighter in ChallengersOf(mover).ToList())
                OfferCombatChallenge(fighter, mover, "shifts");
            AnswerWatched(mover, Array.Empty<Combatant>(), shifting: true, reaction: false);
            // Viper's strike: the shift provokes an opportunity attack from an ally of the warlord's choice (warlord.md PHB p. 145).
            foreach (var e in mover.Effects.Where(x => x.Hook == EffectHook.ProvokesOnShift).ToList())
            {
                if (!CanStillAct(mover)) break;
                var warlord = Combatants.FirstOrDefault(x => x.Id == e.HookCreatureId);
                if (warlord == null) continue;
                var allies = Combatants.Where(a => a != warlord && a.IsAllyOf(warlord) && IsUp(a) && Grid.IsPlaced(a)
                    && Encounter.CanUseOpportunityAction(a) && a.MeleeBasicAttack != null
                    && PowerResolver.CheckUse(Grid, a, a.MeleeBasicAttack, new[] { mover }) == null).ToList();
                if (allies.Count == 0) continue;
                var ally = allies.Count == 1 ? allies[0] : DecisionsFor(warlord).ChooseCreature(warlord, allies);
                if (ally == null || !DecisionsFor(ally).TakeOpportunityAttack(this, ally, mover)) continue;
                Encounter.UseOpportunityAction(ally);
                Say($"{mover.Id} shifts and provokes an opportunity attack from {ally.Id} ({e.Name}).");
                var outcome = PowerResolver.Resolve(Grid, ally, ally.MeleeBasicAttack, new[] { mover }, _random, DecisionsFor(ally),
                    Encounter.Active?.Id, new ResolveOptions { OpportunityAttack = true, ChoicesFor = DecisionsFor });
                Report(ally, outcome);
            }
            return CanStillAct(mover) && CanKeepMoving(mover);
        }

        private static bool CanStillAct(Combatant c) => IsUp(c) && c.Conditions.CanTakeActions;

        /// <summary>Enemies of <paramref name="c"/> with Combat Challenge who marked it and are adjacent to it.</summary>
        private IEnumerable<Combatant> ChallengersOf(Combatant c) =>
            Grid.Combatants.Where(f => f != c && !f.IsAllyOf(c) && (f.Has(ClassFeature.CombatChallenge) || c.Effects.Any(e => e.ChallengedBy == f.Id))
                                       && c.MarkedBy == f.Id
                                       && GridGeometry.Adjacent(Grid.SpaceOf(f), Grid.SpaceOf(c)));

        /// <summary>
        /// Combat Challenge: when an enemy marked by you and adjacent to you shifts or attacks someone else, you can make
        /// a melee basic attack against it as an immediate interrupt (fighter.md PHB p. 76, 08/2012 errata).
        /// </summary>
        private void OfferCombatChallenge(Combatant fighter, Combatant enemy, string what)
        {
            var mba = fighter.MeleeBasicAttack;
            if (mba == null || fighter == Encounter.Active || !fighter.ImmediateActionAvailable || !IsUp(fighter)) return;
            if (!fighter.Conditions.CanTakeImmediateOrOpportunityActions) return;
            if (PowerResolver.CheckUse(Grid, fighter, mba, new[] { enemy }) != null) return;
            var offer = new TriggerOffer(fighter, mba, enemy);
            if (!DecisionsFor(fighter).UseTrigger(this, offer)) return;
            Say($"Combat Challenge: {fighter.Id} interrupts as {enemy.Id} {what}.");
            var outcome = Encounter.UseTriggeredPower(offer, new[] { enemy }, DecisionsFor(fighter),
                new ResolveOptions { ChoicesFor = DecisionsFor, CombatChallenge = true });
            if (outcome.Used) Report(fighter, outcome);
        }

        /// <summary>Fates entwined, healing font and "reduced to 0 hit points" powers.</summary>
        private void EntwinedAndHealing(Combatant user, PowerOutcome outcome)
        {
            foreach (var t in outcome.Targets.Where(t => t.Damage.Sum(d => d.Final) > 0).ToList())
            {
                foreach (var e in t.Target.Effects.Where(x => x.ShareDamageWithId != null).ToList())
                {
                    var other = Combatants.FirstOrDefault(x => x.Id == e.ShareDamageWithId);
                    if (other == null || other.HitPoints.State == LifeState.Dead) continue;
                    var taken = other.TakeDamage(new DamageInstance(t.Damage.Sum(d => d.Final) / 2, DamageTypes.Psychic, DamageSource.Other));
                    Say($"{other.Id} takes {taken.Final} damage ({e.Name}).");
                }
                var fallen = t.Target;
                if (fallen.HitPoints.State != LifeState.Dying) continue;
                var rise = fallen.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.ReducedToZero && fallen.Powers.IsAvailable(p.Id));
                if (rise == null || !(DecisionsFor(fallen) is IPowerChoices mine) || !mine.UseFeature(fallen, $"{rise.Name}: regain hit points?")) continue;
                fallen.Powers.TryUse(rise.Id);
                int amount = fallen.Level + fallen.AbilityModifier(Ability.Intelligence);
                fallen.Heal(amount);
                Say($"{fallen.Id} uses {rise.Name} and regains {amount} hit points.");
            }
            if (user != Encounter.Active || !outcome.Targets.Any(t => t.Hit && !t.Target.IsAllyOf(user))) return;
            foreach (var font in user.Effects.Where(x => x.HealAllyOnHit && !x.HealedThisTurn).ToList())
            {
                var hurt = Combatants.Where(a => a != user && a.IsAllyOf(user) && Grid.IsPlaced(a) && a.HitPoints.State != LifeState.Dead
                        && a.HitPoints.Current < a.HitPoints.Maximum && Targeting.Range(Grid, Grid.SpaceOf(user), Grid.SpaceOf(a)) <= 10)
                    .OrderBy(a => a.HitPoints.Current).ThenBy(a => a.Id, StringComparer.Ordinal).FirstOrDefault();
                if (hurt == null) continue;
                font.HealedThisTurn = true;
                int amount = _random.NextInclusive(1, 6) + user.AbilityModifier(Ability.Wisdom);
                hurt.Heal(amount);
                Say($"{hurt.Id} regains {amount} hit points ({font.Name}).");
            }
        }

        /// <summary>The attacks left to burst at the start of their maker's turn (radiant brilliance).</summary>
        private void DelayedAttacks(Combatant owner)
        {
            foreach (var holder in Combatants.ToList())
                foreach (var e in holder.Effects.Where(x => x.DelayedAttack && x.SourceId == owner.Id && x.HookPower != null).ToList())
                {
                    holder.RemoveEffect(e);
                    if (!Grid.IsPlaced(holder) || !CanStillAct(owner)) continue;
                    var space = Grid.SpaceOf(holder);
                    var caught = Combatants.Where(c => !c.IsAllyOf(owner) && c.HitPoints.State != LifeState.Dead && Grid.IsPlaced(c)
                        && Targeting.Range(Grid, space, Grid.SpaceOf(c)) <= 5).ToList();
                    if (caught.Count == 0) continue;
                    Say($"{e.Name}: {holder.Id} bursts.");
                    var zone = Zones.Create(Grid, owner, e.HookPower, new ZoneDefinition { Lasts = ZoneLasts.EndOfYourNextTurn }, Zones.Grown(space, 5), true);
                    Report(owner, PowerResolver.Resolve(Grid, owner, e.HookPower, caught, _random, DecisionsFor(owner), owner.Id,
                        new ResolveOptions { Zone = zone, ZoneWide = true, ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                    Zones.End(Grid, zone);
                }
        }

        /// <summary>
        /// Triggers that answer a whole attack: an ally's ranged or area attack (combined fire), a miss against you (miss me
        /// once) and becoming immobilized, restrained or slowed (instant escape).
        /// </summary>
        private void OfferAfterAttack(Combatant user, PowerOutcome outcome, List<TargetResult> attacked)
        {
            var offers = new List<TriggerOffer>();
            var kind = outcome.Power?.Range?.AttackKind;
            if ((kind == AttackKind.Ranged || kind == AttackKind.Area) && Grid.IsPlaced(user))
                foreach (var ally in Combatants.Where(a => a != user && a.IsAllyOf(user) && IsUp(a) && Grid.IsPlaced(a)))
                    foreach (var p in ally.PowerDefinitions.Where(p => p.Trigger == TriggerKind.AllyMakesRangedAttack && PowerResolver.CanOffer(ally, p)))
                    {
                        var mark = attacked.Select(t => t.Target).FirstOrDefault(t => IsUp(t) && PowerResolver.CheckUse(Grid, ally, p, new[] { t }) == null);
                        if (mark != null) offers.Add(new TriggerOffer(ally, p, mark));
                    }
            foreach (var t in attacked.Where(t => !t.Hit && !t.Target.IsAllyOf(user) && IsUp(t.Target)))
                foreach (var p in t.Target.PowerDefinitions.Where(p => p.Trigger == TriggerKind.EnemyMissesYou && PowerResolver.CanOffer(t.Target, p)))
                    if (Targeting.Range(Grid, Grid.SpaceOf(t.Target), Grid.SpaceOf(user)) <= Math.Max(1, p.Range.Distance))
                        offers.Add(new TriggerOffer(t.Target, p, user));
            foreach (var t in attacked.Select(t => t.Target).Distinct().Where(t => IsUp(t)
                         && t.Effects.Any(e => e.Conditions.Contains(Condition.Immobilized) || e.Conditions.Contains(Condition.Restrained) || e.Conditions.Contains(Condition.Slowed))))
                foreach (var p in t.PowerDefinitions.Where(p => p.Trigger == TriggerKind.BecomesHindered && PowerResolver.CanOffer(t, p)))
                    offers.Add(new TriggerOffer(t, p, t));
            if (kind == AttackKind.Melee && outcome.Targets.Any(t => t.Roll?.Natural == 20))
                foreach (var p in user.PowerDefinitions.Where(p => p.Trigger == TriggerKind.NaturalTwentyMelee && PowerResolver.CanOffer(user, p)))
                    offers.Add(new TriggerOffer(user, p, user));
            if (offers.Count > 0) HandleTriggers(offers);
        }

        private void HandleTriggers(IEnumerable<TriggerOffer> offers)
        {
            if (_triggerDepth > 4) return;
            _triggerDepth++;
            try
            {
                foreach (var offer in offers.ToList())
                {
                    if (!PowerResolver.CanOffer(offer.Owner, offer.Power) || !IsUp(offer.Owner)) continue;
                    if (offer.Owner == Encounter.Active && offer.Power.Action != PowerAction.Free) continue; // immediate actions are never on your own turn (02 §2)
                    if (!DecisionsFor(offer.Owner).UseTrigger(this, offer)) continue;
                    bool self = offer.Power.Range.IsPersonal || offer.Power.Target.Kind == TargetKind.Self || TriggerInfo.UsesSubject(offer.Power.Trigger);
                    var targets = self ? Array.Empty<Combatant>() : new[] { offer.TriggeringCreature };
                    var outcome = Encounter.UseTriggeredPower(offer, targets, DecisionsFor(offer.Owner),
                        new ResolveOptions { BeforeShift = BeforeShift, ChoicesFor = DecisionsFor, TriggerSubject = offer.Subject, TriggeringCreature = offer.TriggeringCreature,
                            SubjectSpace = offer.Subject != null && Grid.IsPlaced(offer.Subject) ? Grid.SpaceOf(offer.Subject) : (GridRect?)null });
                    if (!outcome.Used) continue;
                    Report(offer.Owner, outcome);
                    HandleTriggers(outcome.Triggers);
                }
            }
            finally
            {
                _triggerDepth--;
            }
        }

        // ---- Reporting ----

        /// <summary>
        /// "Archer's Mobility: if the elf moves at least 4 squares from the square where it started its move, it gains a +2 bonus to
        /// ranged attack rolls until the start of its next turn" (MV Elf Archer).
        /// </summary>
        private void ArchersMobility(Combatant c, GridPos start)
        {
            if (c.ArchersMobility <= 0 || !IsUp(c) || !Grid.IsPlaced(c)) return;
            if (GridGeometry.PlainDistance(BattleGrid.SpaceAt(c, start), Grid.SpaceOf(c)) < c.ArchersMobility) return;
            c.AddEffect(new Effect("Archer's Mobility", c.Id, DurationKind.StartOfNextTurn, c.Id) { AttackModifier = 2, RangedOnly = true, Beneficial = true }, c.Id);
            Say($"{c.Id} gains +2 to ranged attack rolls until the start of its next turn (archer's mobility).");
        }

        /// <summary>
        /// "Hobgoblin Resilience (encounter): trigger: the hobgoblin is subject to an effect that a save can end. Immediate
        /// reaction: it can make a saving throw against the triggering effect" (MV Hobgoblin Commander). Run right after the
        /// power that applied the effect has been resolved.
        /// </summary>
        private void ReactiveSaves()
        {
            foreach (var c in Combatants.Where(x => x.ReactiveSave && IsUp(x)).ToList())
            {
                var fresh = c.Effects.Where(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial && c.ReactiveSaveSeen.Add(e.Id)).ToList();
                if (c.ReactiveSaveUsed || fresh.Count == 0 || !c.ImmediateActionAvailable || !c.Conditions.CanTakeImmediateOrOpportunityActions) continue;
                if (!Encounter.UseImmediateAction(c)) continue;
                c.ReactiveSaveUsed = true;
                var log = new TurnLog();
                Say($"{c.Id} uses hobgoblin resilience against {fresh[0].Name}.");
                TurnBoundaries.MakeSavingThrow(c, fresh[0], Dice.RollD20(_random), log, endOfTurn: false);
                foreach (var line in log.Lines) Say(line);
            }
        }

        /// <summary>
        /// "Weakened Paralysis: whenever the ghoul takes radiant damage, one creature immobilized or stunned by the ghoul can make a
        /// saving throw against one of those effects" (MV Ghoul). The creature that is stunned goes first: it is the worse effect.
        /// </summary>
        private void WeakenedParalysis(PowerOutcome outcome)
        {
            foreach (var t in outcome.Targets.Where(x => x.Target.WeakenedParalysis && x.Damage.Any(d => d.Final > 0 && (d.Types & DamageTypes.Radiant) != 0)).ToList())
            {
                var held = Combatants.Where(h => h.HitPoints.State != LifeState.Dead)
                    .SelectMany(h => h.Effects.Where(e => e.SourceId == t.Target.Id && e.Duration == DurationKind.SaveEnds
                                                           && (e.Conditions.Contains(Condition.Stunned) || e.Conditions.Contains(Condition.Immobilized)))
                        .Select(e => (who: h, effect: e)))
                    .OrderByDescending(x => x.effect.Conditions.Contains(Condition.Stunned)).ThenBy(x => x.who.Id, StringComparer.Ordinal)
                    .Cast<(Combatant who, Effect effect)?>().FirstOrDefault();
                if (held == null) continue;
                var log = new TurnLog();
                Say($"{t.Target.Id} takes radiant damage: {held.Value.who.Id} can save against {held.Value.effect.Name} (weakened paralysis).");
                TurnBoundaries.MakeSavingThrow(held.Value.who, held.Value.effect, Dice.RollD20(_random), log, endOfTurn: false);
                foreach (var line in log.Lines) Say(line);
            }
        }

        private int _followDepth;
        private int _watchDepth;
        /// <summary>Who last attacked each creature since its turn started (delusions of loyalty).</summary>
        private readonly Dictionary<Combatant, Combatant> _lastAttackerOf = new Dictionary<Combatant, Combatant>();

        /// <summary>
        /// What an attack sets off for the attacker and the target: warding curse and demonic challenge (the attacker takes damage),
        /// martial recovery (a missed melee attack is made again), no mercy (an ally attacks the creature that missed the war fang).
        /// Ref: 10_heroic_part7of10.md "Shambling Mummy"; 10_heroic_part4of10.md "Gnoll War Fang"; 10_heroic_part3of10.md "Dragonborn Soldier".
        /// </summary>
        private void AttackHooks(Combatant user, PowerOutcome outcome)
        {
            EntwinedAndHealing(user, outcome);
            FollowUp(user, outcome);
            if (outcome.Targets.Any(t => t.Roll != null))
            {
                var struck = outcome.Targets.Where(t => t.Roll != null).Select(t => t.Target).Distinct().ToList();
                foreach (var t in struck.Where(t => !t.IsAllyOf(user))) _lastAttackerOf[t] = user;
                AnswerWatched(user, struck, shifting: false, reaction: true);
            }
            var attacked = outcome.Targets.Where(t => t.Roll != null).ToList();
            if (attacked.Count == 0 || !IsUp(user) && user.HitPoints.State == LifeState.Dead) return;
            OfferAfterAttack(user, outcome, attacked);
            foreach (var e in user.Effects.Where(x => x.Hook == EffectHook.DamagedWhenAttacks || x.Hook == EffectHook.DamagedWhenAttacksOthers
                         || (x.Hook == EffectHook.DamagedWhenOpportunity && outcome.Opportunity)).ToList())
            {
                if (e.Hook == EffectHook.DamagedWhenAttacksOthers && attacked.Any(t => t.Target.Id == e.HookCreatureId)) continue;
                Say(EffectHooks.Damage(user, e, _random, e.Name));
            }
            if (_followDepth > 2) return;
            _followDepth++;
            try
            {
                bool melee = outcome.Power?.Range?.AttackKind == AttackKind.Melee;
                foreach (var t in attacked.Where(t => !t.Hit && melee).ToList())
                {
                    // Martial recovery: the creature misses an enemy with a melee attack; it attacks again as a free action.
                    var again = user.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.OwnMeleeMiss && user.Powers.IsAvailable(p.Id));
                    if (again != null && outcome.Power.Id != again.Id && IsUp(user) && IsUp(t.Target) && Grid.IsPlaced(t.Target)
                        && PowerResolver.CheckUse(Grid, user, again, new[] { t.Target }) == null && user.Powers.TryUse(again.Id))
                    {
                        Say($"{user.Id} uses {again.Name}: a free action.");
                        Report(user, PowerResolver.Resolve(Grid, user, again, new[] { t.Target }, _random, DecisionsFor(user), Encounter.Active?.Id,
                            new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                    }
                    // No mercy: an enemy misses the war fang with a melee attack; one ally next to that enemy attacks it as a free action.
                    if (t.Target.NoMercy && IsUp(t.Target) && IsUp(user) && Grid.IsPlaced(user))
                    {
                        var ally = Combatants.Where(a => a != t.Target && a.IsAllyOf(t.Target) && IsUp(a) && Grid.IsPlaced(a) && a.Conditions.CanTakeActions
                                                         && a.MeleeBasicAttack != null && PowerResolver.CheckUse(Grid, a, a.MeleeBasicAttack, new[] { user }) == null)
                            .OrderBy(a => a.Id, StringComparer.Ordinal).FirstOrDefault();
                        if (ally == null) continue;
                        Say($"{ally.Id} makes a melee basic attack against {user.Id} (no mercy, free action).");
                        Report(ally, PowerResolver.Resolve(Grid, ally, ally.MeleeBasicAttack, new[] { user }, _random, DecisionsFor(ally), Encounter.Active?.Id,
                            new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                    }
                }
            }
            finally
            {
                _followDepth--;
            }
        }

        /// <summary>
        /// Victory surge: after a standard action, the ally can make a basic attack as a free action (warlord.md "Victory Surge").
        /// </summary>
        private void FollowUp(Combatant user, PowerOutcome outcome)
        {
            if (outcome.Power == null || user != Encounter.Active || outcome.Power.Action != PowerAction.Standard || !CanStillAct(user)) return;
            var owed = user.Effects.FirstOrDefault(e => e.FollowUpBasicAttack);
            var basic = user.MeleeBasicAttack;
            if (owed == null || basic == null) return;
            var foe = Combatants.Where(c => !c.IsAllyOf(user) && IsUp(c) && PowerResolver.CheckUse(Grid, user, basic, new[] { c }) == null)
                .OrderBy(c => c.HitPoints.Current).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();
            if (foe == null) return;
            user.RemoveEffect(owed);
            Say($"{user.Id} follows up with a basic attack ({owed.Name}).");
            Report(user, PowerResolver.Resolve(Grid, user, basic, new[] { foe }, _random, DecisionsFor(user), Encounter.Active?.Id,
                new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
        }

        /// <summary>
        /// The attacks zones make against creatures that entered them (Evard's black tentacles, devastation's wake).
        /// </summary>
        private void ZoneAttacks()
        {
            foreach (var z in Grid.Zones.Where(x => x.Entered.Count > 0).ToList())
            {
                var entered = z.Entered.ToList();
                z.Entered.Clear();
                var owner = z.Owner;
                if (z.Power.Secondary?.Attack == null || !CanStillAct(owner)) continue;
                foreach (var c in entered)
                {
                    if (!IsUp(c) || !Grid.IsPlaced(c)) continue;
                    if (z.Def.SecondaryUsesOpportunity)
                    {
                        if (owner == Encounter.Active || !Encounter.CanUseOpportunityAction(owner)) continue;
                        Encounter.UseOpportunityAction(owner);
                    }
                    Say($"{z.Name}: {owner.Id} attacks {c.Id}.");
                    Report(owner, PowerResolver.Resolve(Grid, owner, Zones.SecondaryPower(z), new[] { c }, _random, DecisionsFor(owner), Encounter.Active?.Id,
                        new ResolveOptions { Zone = z, ZoneWide = true, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor }));
                }
            }
        }

        /// <summary>
        /// What the makers of watching effects do when a creature shifts or attacks (watchful guard, true nemesis, warlord's
        /// gambit, break the tempo). Returns false if the creature can no longer go on.
        /// </summary>
        private bool AnswerWatched(Combatant mover, IReadOnlyList<Combatant> targets, bool shifting, bool reaction)
        {
            if (_watchDepth > 1) return true;
            _watchDepth++;
            try
            {
                foreach (var e in mover.Effects.Where(x => x.Watch != null).ToList())
                {
                    var w = e.Watch;
                    var owner = Combatants.FirstOrDefault(x => x.Id == e.SourceId);
                    if (owner == null || !CanStillAct(owner) || !IsUp(mover) || !Grid.IsPlaced(owner) || !Grid.IsPlaced(mover)) continue;
                    if (shifting ? !w.Shift : w.Reaction != reaction) continue;
                    if (!shifting)
                    {
                        bool wanted = w.Attacks == WatchedAttacks.Any && targets.Count > 0
                            || (w.Attacks == WatchedAttacks.AgainstUser || w.Attacks == WatchedAttacks.AgainstUserOrAlly) && targets.Contains(owner)
                            || (w.Attacks == WatchedAttacks.AgainstAlly || w.Attacks == WatchedAttacks.AgainstUserOrAlly) && targets.Any(t => t != owner && t.IsAllyOf(owner));
                        if (!wanted) continue;
                    }
                    if (w.Within > 0 && Targeting.Range(Grid, Grid.SpaceOf(owner), Grid.SpaceOf(mover)) > w.Within) continue;
                    if (w.Immediate && (owner == Encounter.Active || !owner.ImmediateActionAvailable || !owner.Conditions.CanTakeImmediateOrOpportunityActions)) continue;
                    var striker = owner;
                    if (w.AllyWithin != null)
                    {
                        int near = Math.Max(1, owner.AbilityModifier(w.AllyWithin.Value));
                        striker = Combatants.Where(a => a != owner && a.IsAllyOf(owner) && CanStillAct(a) && Grid.IsPlaced(a) && a.MeleeBasicAttack != null
                                && Targeting.Range(Grid, Grid.SpaceOf(owner), Grid.SpaceOf(a)) <= near
                                && PowerResolver.CheckUse(Grid, a, a.MeleeBasicAttack, new[] { mover }) == null)
                            .OrderBy(a => a.Id, StringComparer.Ordinal).FirstOrDefault();
                        if (striker == null) continue;
                    }
                    var power = w.SecondaryAttack ? e.HookPower : striker.MeleeBasicAttack;
                    if (power == null) continue;
                    PathOption approach = null;
                    int extra = w.Move - Movement.Allowance(striker, MoveMode.Walk);
                    if (w.Move > 0 && PowerResolver.CheckUse(Grid, striker, power, new[] { mover }) != null)
                    {
                        approach = Pathfinder.Reachable(Grid, striker, MoveMode.Walk, extra).Values
                            .Where(o => GridGeometry.Adjacent(BattleGrid.SpaceAt(striker, o.Destination), Grid.SpaceOf(mover)))
                            .OrderBy(o => o.Risk).ThenBy(o => o.Cost).FirstOrDefault();
                        if (approach == null) continue;
                    }
                    else if (PowerResolver.CheckUse(Grid, striker, power, new[] { mover }) != null) continue;
                    if (!DecisionsFor(owner).UseTrigger(this, new TriggerOffer(owner, power, mover))) continue;
                    if (w.Immediate && !Encounter.UseImmediateAction(owner)) continue;
                    if (approach != null)
                    {
                        var from = Grid.PositionOf(striker);
                        var moved = Encounter.MoveOther(striker, approach.Path, extra, oa => OpportunityAttack(oa, striker));
                        if (moved.Legal) EmitMove(striker, from, approach.Path, moved);
                    }
                    if (!CanStillAct(striker) || PowerResolver.CheckUse(Grid, striker, power, new[] { mover }) != null) continue;
                    Say($"{striker.Id} answers {mover.Id} ({e.Name}).");
                    var outcome = PowerResolver.Resolve(Grid, striker, power, new[] { mover }, _random, DecisionsFor(striker),
                        Encounter.Active?.Id, new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift });
                    Report(striker, outcome);
                    if (w.PenaltyOnDamage != null && outcome.Targets.Any(t => t.Damage.Any(d => d.Final > 0)) && IsUp(mover))
                        mover.AddEffect(new Effect(e.Name + " (penalty)", owner.Id, DurationKind.EndOfTurn, mover.Id)
                            { AttackModifier = -Math.Max(0, owner.AbilityModifier(w.PenaltyOnDamage.Value)) }, Encounter.Active?.Id);
                }
                return CanStillAct(mover);
            }
            finally
            {
                _watchDepth--;
            }
        }

        /// <summary>
        /// Delusions of loyalty: at the start of its turn the creature must attack the last enemy of the warlock to attack the
        /// warlock; if it can't, it loses its standard action (warlock.md "Delusions of Loyalty").
        /// </summary>
        private void Delusions(Combatant c)
        {
            foreach (var e in c.Effects.Where(x => x.Delusion).ToList())
            {
                var warlock = Combatants.FirstOrDefault(x => x.Id == e.SourceId);
                if (warlock == null || !CanStillAct(c)) continue;
                _lastAttackerOf.TryGetValue(warlock, out var foe);
                var basic = c.MeleeBasicAttack;
                if (foe != null && foe != c && IsUp(foe) && basic != null && PowerResolver.CheckUse(Grid, c, basic, new[] { foe }) == null
                    && Encounter.TakeAction(ActionType.Standard))
                {
                    Say($"{c.Id} attacks {foe.Id} under {warlock.Id}'s delusions.");
                    Report(c, PowerResolver.Resolve(Grid, c, basic, new[] { foe }, _random, DecisionsFor(c), c.Id,
                        new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                }
                else
                {
                    Say($"{c.Id} loses its standard action to {warlock.Id}'s delusions.");
                    Encounter.Budget?.ForbidStandard();
                }
                break;
            }
            _lastAttackerOf.Remove(c);
        }

        /// <summary>Surprise step: "An adjacent enemy moves away from you": shift into the square it left, with combat advantage.</summary>
        private void EnemyLeft(Combatant mover, GridPos start)
        {
            if (!IsUp(mover) || !Grid.IsPlaced(mover)) return;
            var size = Grid.SpaceOf(mover);
            var left = new GridRect(start.X, start.Y, size.Width, size.Height);
            foreach (var fighter in Combatants.Where(f => !f.IsAllyOf(mover) && f != Encounter.Active && CanStillAct(f) && Grid.IsPlaced(f) && f.CanShift).ToList())
            {
                var p = fighter.PowerDefinitions.FirstOrDefault(x => x.Trigger == TriggerKind.AdjacentEnemyLeaves && PowerResolver.CanOffer(fighter, x));
                if (p == null || !fighter.ImmediateActionAvailable || !fighter.Conditions.CanTakeImmediateOrOpportunityActions) continue;
                if (!GridGeometry.Adjacent(Grid.SpaceOf(fighter), left) || GridGeometry.Adjacent(Grid.SpaceOf(fighter), Grid.SpaceOf(mover))) continue;
                var into = BattleGrid.SpaceAt(fighter, start);
                if (!into.Squares().All(Grid.InBounds) || into.Squares().Any(q => Grid[q].Blocking) || Grid.OccupantsOf(into, fighter).Any()) continue;
                if (!DecisionsFor(fighter).UseTrigger(this, new TriggerOffer(fighter, p, mover)) || !Encounter.UseImmediateAction(fighter)) continue;
                fighter.Powers.TryUse(p.Id);
                Grid.Place(fighter, start);
                mover.AddEffect(new Effect(p.Name, fighter.Id, DurationKind.EndOfNextTurn, fighter.Id) { GrantsCombatAdvantageTo = fighter.Id }, Encounter.Active?.Id);
                Say($"{fighter.Id} steps after {mover.Id} ({p.Name}).");
            }
        }

        /// <summary>"Recharge when the dragonborn uses impetuous spirit" (MV Dragonborn Soldier's martial recovery).</summary>
        private void RechargesAfterUse(Combatant user, PowerOutcome outcome)
        {
            if (outcome.Power == null) return;
            foreach (var (used, recharges) in user.RechargeWhenPowerUsed.Where(r => r.Used == outcome.Power.Id).ToList())
            {
                user.Powers.Recharge(recharges);
                Say($"{user.Id}: {recharges} recharges.");
            }
        }

        private void Report(Combatant user, PowerOutcome outcome)
        {
            foreach (var line in outcome.Log.Lines) Say(line);
            foreach (var t in outcome.Targets)
            {
                if (t.Roll != null)
                    Emit(new CombatEvent
                    {
                        Kind = CombatEventKind.Attack, Actor = user, Target = t.Target, Hit = t.Hit,
                        Critical = t.Roll.Value.Outcome == AttackOutcome.CriticalHit,
                        Text = $"{user.Id} {(t.Hit ? "hits" : "misses")} {t.Target.Id}.",
                    });
                foreach (var d in t.Damage)
                    Emit(new CombatEvent { Kind = CombatEventKind.Damage, Actor = user, Target = t.Target, Amount = d.Final, Text = $"{t.Target.Id} takes {d.Final}." });
            }
            // Divine challenge: an attack power aimed at the paladin's allies but not the paladin (paladin.md PHB p. 91).
            var attacked = outcome.Targets.Where(t => t.Roll != null).Select(t => t.Target).Distinct().ToList();
            if (attacked.Count > 0)
                foreach (var line in ClassFeatures.ChallengeAttack(Grid, user, attacked, Encounter.Round)) Say(line);
            // White raven onslaught: a successful attack slides an adjacent ally.
            if (outcome.Targets.Any(t => t.Hit))
                foreach (var line in ClassFeatures.AfterSuccessfulAttack(Grid, user, DecisionsFor(user), _random)) Say(line);
            // Trick strike: each hit on the target slides it (rogue.md PHB p. 119).
            foreach (var t in outcome.Targets.Where(t => t.Hit && Grid.IsPlaced(t.Target) && t.Target.HitPoints.State != LifeState.Dead).Select(t => t.Target).Distinct().ToList())
            {
                int slide = EffectHooks.SlideOnHit(user, t);
                if (slide == 0 || !t.CanBeForceMoved) continue;
                var path = DecisionsFor(user).ForcedMovePath(user, t, ForcedMoveKind.Slide, slide) ?? Array.Empty<GridPos>();
                var check = ForcedMovement.Validate(Grid, t, ForcedMoveKind.Slide, Grid.SpaceOf(user), slide, path);
                if (path.Count == 0 || !check.Legal) continue;
                Say($"{user.Id} slides {t.Id} to {ForcedMovement.Apply(Grid, t, check, path, _random)} (trick strike).");
            }
            // Clever riposte (rogue.md PHB p. 120): each time the target attacks the rogue, it takes damage equal to the rogue's Dexterity
            // modifier, and the rogue can shift 1 square as an immediate reaction after the attack.
            foreach (var e in user.Effects.Where(x => x.Hook == EffectHook.DamagedWhenAttacksHookCreature).ToList())
            {
                int attacks = outcome.Targets.Count(t => t.Roll != null && t.Target.Id == e.HookCreatureId);
                var rogue = Combatants.FirstOrDefault(x => x.Id == e.HookCreatureId);
                if (attacks == 0 || rogue == null || !IsUp(user)) continue;
                for (int i = 0; i < attacks && IsUp(user); i++) Say(EffectHooks.Damage(user, e, _random, e.Name));
                if (e.HookPower == null || rogue == Encounter.Active || !IsUp(rogue) || !Grid.IsPlaced(rogue) || !rogue.ImmediateActionAvailable
                    || !rogue.Conditions.CanTakeImmediateOrOpportunityActions || !rogue.CanShift) continue;
                if (!DecisionsFor(rogue).UseTrigger(this, new TriggerOffer(rogue, e.HookPower, user)) || !Encounter.UseImmediateAction(rogue)) continue;
                var shift = PowerResolver.Resolve(Grid, rogue, e.HookPower, Array.Empty<Combatant>(), _random, DecisionsFor(rogue),
                    Encounter.Active?.Id, new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift });
                foreach (var line in shift.Log.Lines) Say(line);
            }
            // Cause fear: the target flees (Brief 08 G7), provoking opportunity attacks.
            foreach (var (mover, extra) in outcome.Flees)
            {
                if (!IsUp(mover) || !Grid.IsPlaced(mover) || !Grid.IsPlaced(user)) continue;
                var path = Movement.FleePath(Grid, mover, Grid.SpaceOf(user), extra);
                if (path.Count == 0)
                {
                    Say($"{mover.Id} has nowhere to flee.");
                    continue;
                }
                var from = Grid.PositionOf(mover);
                var result = Encounter.MoveOther(mover, path, extra, oa => OpportunityAttack(oa, mover));
                if (!result.Legal) continue;
                Say($"{mover.Id} flees.");
                EmitMove(mover, from, path, result);
                HandleTriggers(result.Triggers);
            }
            foreach (var order in outcome.AllyMoves) AllyFreeMove(user, order);
            foreach (var host in outcome.ShareSpace) ShareSpaceMove(user, host, outcome);
            foreach (var f in outcome.FollowUps) Report(f.User, f.Outcome);
            ReactiveSaves();
            WeakenedParalysis(outcome);
            AttackHooks(user, outcome);
            EpicAttackHooks(user, outcome);
            if (user == Encounter.Active)
                for (int i = 0; i < outcome.ExtraActions; i++) Encounter.Budget?.AddExtraAction(ActionType.Move);
            RechargesAfterUse(user, outcome);
            // Shadow form: no standard action for the rest of the turn.
            if (user == Encounter.Active && user.NoStandardActions) Encounter.Budget?.ForbidStandard();
            PathAfterAttack(user, outcome);
            PrimalAfterPower(user);
            InvokerAfterAttack(user, outcome);
            BardAfterAttack(user, outcome);
            SorcererAfterAttack(user, outcome);
        }

        private static readonly PowerDefinition VillainsNightmareCancel = PowerResolver.Synthetic("warlord-villains-nightmare-cancel", "Villain's Nightmare", PowerAction.ImmediateInterrupt);
        private static readonly PowerDefinition IronDragonAllyCharge = PowerResolver.Synthetic("warlord-iron-dragon-charge-ally", "Iron Dragon Charge", PowerAction.ImmediateReaction);

        /// <summary>
        /// An ally's free movement from a power: its path comes from its own side's decisions; opportunity attacks apply. Knock them down:
        /// the ally picks a target within its move and reach, moves, and makes a melee basic attack that does no damage but knocks the target prone.
        /// </summary>
        private void AllyFreeMove(Combatant user, AllyMoveOrder order)
        {
            var ally = order.Mover;
            if (!IsUp(ally) || !Grid.IsPlaced(ally) || !ally.Conditions.CanTakeActions) return;
            var dec = DecisionsFor(ally);
            int squares = order.Squares > 0 ? order.Squares : Movement.Allowance(ally, MoveMode.Walk);
            var mba = ally.MeleeBasicAttack;
            Combatant foe = null;
            if (order.AttackProne)
            {
                if (mba == null) return;
                var mine = Grid.SpaceOf(ally);
                var candidates = Combatants.Where(e => !e.IsAllyOf(ally) && IsUp(e) && Grid.IsPlaced(e)
                    && GridGeometry.PlainDistance(mine, Grid.SpaceOf(e)) <= squares + 1).OrderBy(e => e.Id, StringComparer.Ordinal).ToList();
                if (candidates.Count == 0) { Say($"{ally.Id} has no enemy within reach of the move."); return; }
                foe = candidates.Count == 1 ? candidates[0] : dec.ChooseCreature(ally, candidates) ?? candidates[0];
            }
            var path = (order.AttackProne ? dec.ManeuverPath(ally, mba, new[] { foe }, squares, true) : dec.ShiftPath(ally, squares)) ?? Array.Empty<GridPos>();
            // Open the range: "You can't end your move adjacent to the triggering enemy."
            if (path.Count > 0 && order.NotAdjacentTo != null && IsUp(order.NotAdjacentTo) && Grid.IsPlaced(order.NotAdjacentTo)
                && GridGeometry.Adjacent(BattleGrid.SpaceAt(ally, path[path.Count - 1]), Grid.SpaceOf(order.NotAdjacentTo)))
            {
                Say($"{ally.Id} can't end the move next to {order.NotAdjacentTo.Id}.");
                return;
            }
            if (path.Count > 0)
            {
                var from = Grid.PositionOf(ally);
                var result = Encounter.MoveOther(ally, path, squares - Movement.Allowance(ally, MoveMode.Walk), oa => OpportunityAttack(oa, ally));
                if (!result.Legal) { Say($"{ally.Id} can't move that way ({result.Reason})."); return; }
                Say($"{ally.Id} moves as a free action.");
                EmitMove(ally, from, path, result);
                HandleTriggers(result.Triggers);
                if (result.Stopped || !IsUp(ally)) return;
            }
            if (!order.AttackProne || foe == null || !IsUp(foe) || !Grid.IsPlaced(foe)) return;
            if (PowerResolver.CheckUse(Grid, ally, mba, new[] { foe }) != null) { Say($"{ally.Id} can't reach {foe.Id}."); return; }
            var attack = new PowerDefinition
            {
                Id = mba.Id + "-knock-down", Name = mba.Name, Owner = mba.Owner, Kind = PowerKind.Attack, Level = mba.Level, Usage = PowerUsage.AtWill,
                Keywords = mba.Keywords.ToList(), Action = PowerAction.NoAction, Range = mba.Range, Target = mba.Target, Attack = mba.Attack, Source = mba.Source,
            };
            attack.Hit.Add(new EffectStep { Kind = StepKind.Condition, Applies = StepTarget.Target, Conditions = { Condition.Prone }, Duration = DurationKind.UntilRemoved });
            Say($"{ally.Id} attacks {foe.Id} (no damage; knocks it prone on a hit).");
            Report(ally, PowerResolver.Resolve(Grid, ally, attack, new[] { foe }, _random, dec, Encounter.Active?.Id,
                new ResolveOptions { BeforeShift = BeforeShift, ChoicesFor = DecisionsFor }));
        }

        /// <summary>Iron dragon charge: allies within reach of the warlord's effect may charge the target the warlord just charged, as an immediate reaction.</summary>
        private void OfferAllyCharges(Combatant charger, Combatant target)
        {
            if (target == null || !IsUp(target) || !Grid.IsPlaced(target)) return;
            var rule = charger.Effects.FirstOrDefault(e => e.AlliesMayChargeWithin > 0);
            if (rule == null || !Grid.IsPlaced(charger)) return;
            foreach (var ally in Combatants.Where(a => a != charger && a.IsAllyOf(charger) && IsUp(a) && Grid.IsPlaced(a)).OrderBy(a => a.Id, StringComparer.Ordinal).ToList())
            {
                if (Targeting.Range(Grid, Grid.SpaceOf(charger), Grid.SpaceOf(ally)) > rule.AlliesMayChargeWithin) continue;
                if (!IsUp(target) || !ally.ImmediateActionAvailable || !ally.Conditions.CanTakeImmediateOrOpportunityActions || ally == Encounter.Active) continue;
                var mba = ally.MeleeBasicAttack;
                if (mba == null) continue;
                var dec = DecisionsFor(ally);
                if (!dec.UseTrigger(this, new TriggerOffer(ally, IronDragonAllyCharge, target))) continue;
                var path = dec.ManeuverPath(ally, mba, new[] { target }, Movement.Allowance(ally, MoveMode.Charge), true) ?? Array.Empty<GridPos>();
                if (path.Count == 0 || !Encounter.UseImmediateAction(ally)) continue;
                var from = Grid.PositionOf(ally);
                var result = Encounter.MoveOther(ally, path, 0, oa => OpportunityAttack(oa, ally), MoveMode.Charge, target);
                if (!result.Legal) { Say($"{ally.Id} can't charge that way ({result.Reason})."); continue; }
                Say($"{ally.Id} charges {target.Id} (iron dragon charge).");
                EmitMove(ally, from, path, result);
                HandleTriggers(result.Triggers);
                if (result.Stopped || !IsUp(ally) || !IsUp(target) || PowerResolver.CheckUse(Grid, ally, mba, new[] { target }) != null) continue;
                Report(ally, PowerResolver.Resolve(Grid, ally, mba, new[] { target }, _random, dec, Encounter.Active?.Id,
                    new ResolveOptions { Charge = true, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor }));
            }
        }

        /// <summary>
        /// Corellon's Grace feat (PHB p. 194): another creature within range spends an action point to take an extra action;
        /// the owner may take a move action as an immediate interrupt.
        /// </summary>
        /// <summary>
        /// Sword marshal, spiral tower and astral rejuvenation: "spend an action point to regain one encounter attack power
        /// you have already used, instead of taking an extra action".
        /// </summary>
        private bool RegainInstead(Combatant c)
        {
            if (ArcaneMastery(c)) return true;
            if (!c.Has(ClassFeature.SwordMarshalsAction) && !c.Has(ClassFeature.SpiralTowerAction) && !c.Has(ClassFeature.AstralRejuvenationAction))
                return false;
            var budget = Encounter.Budget;
            if (!budget.CanAct || budget.SingleActionLimit || budget.OnlyFreeActions || !c.ActionPoints.CanSpend(Encounter.Round, Encounter.InSurpriseRound))
                return false;
            var spent = c.PowerDefinitions.Where(p => p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Encounter && p.Level >= 1
                && c.Powers.IsRegistered(p.Id) && !c.Powers.IsAvailable(p.Id)).ToList();
            if (spent.Count == 0) return false;
            var options = new[] { "Take an extra action" }.Concat(spent.Select(p => $"Regain {p.Name} instead")).ToList();
            int pick = DecisionsFor(c).ChooseOption(c, "Action point", options);
            if (pick <= 0 || pick > spent.Count || !c.ActionPoints.TrySpend(Encounter.Round, Encounter.InSurpriseRound)) return false;
            c.Powers.Recharge(spent[pick - 1].Id);
            Say($"{c.Id} spends an action point and regains {spent[pick - 1].Name}.");
            return true;
        }

        /// <summary>What a paragon path adds to spending an action point for an extra action.</summary>
        private void PathActionPoint(Combatant c)
        {
            foreach (var line in ParagonFeatures.ActionPointSpent(Grid, c, _random, c.Id)) Say(line);
            if (c.Has(ClassFeature.BonusMoveAction) || c.Has(ClassFeature.PathfindersAction))
            {
                Encounter.Budget.AddExtraAction(ActionType.Move);
                Say($"{c.Id} also gains a move action.");
            }
            if (c.Has(ClassFeature.ActionShift)) c.Feature.ShiftAsMinor = true;
            var decide = DecisionsFor(c);
            if (c.Has(ClassFeature.StormstepAction) && decide.TeleportDestination(c, 3, "Stormstep Action: teleport 3 squares") is GridPos to
                && Teleport.CanTeleport(Grid, c, c, to, out _))
            {
                Grid.Place(c, to);
                Say($"{c.Id} teleports to ({to.X},{to.Y}).");
            }
            if (c.Has(ClassFeature.CombatVeteransAction))
            {
                var allies = Combatants.Where(a => a != c && a.IsAllyOf(c) && IsUp(a) && Grid.IsPlaced(a)
                    && Targeting.Range(Grid, Grid.SpaceOf(c), Grid.SpaceOf(a)) <= 10).ToList();
                if (allies.Count > 0 && decide.ChooseCreature(c, allies) is Combatant ally)
                    AllyFreeMove(c, new AllyMoveOrder { Mover = ally });
            }
            if (c.Has(ClassFeature.RadiantAction))
            {
                var near = Combatants.Where(e => !e.IsAllyOf(c) && IsUp(e) && Grid.IsPlaced(e)
                    && Targeting.Range(Grid, Grid.SpaceOf(c), Grid.SpaceOf(e)) <= 5).ToList();
                if (near.Count > 0 && (decide.ChooseCreature(c, near) ?? near[0]) is Combatant foe)
                {
                    var burn = new Effect("Radiant Action", c.Id, DurationKind.SaveEnds).WithOngoing(10, DamageTypes.None);
                    foe.AddEffect(burn, c.Id);
                    Say($"{foe.Id} takes ongoing 10 damage (save ends).");
                }
            }
        }

        private void OfferActionPointInterrupts(Combatant spender)
        {
            if (!Grid.IsPlaced(spender)) return;
            var offers = new List<TriggerOffer>();
            foreach (var owner in Combatants.Where(o => o != spender && IsUp(o) && Grid.IsPlaced(o)).ToList())
                foreach (var p in owner.PowerDefinitions.Where(p => p.Trigger == TriggerKind.CreatureSpendsActionPoint))
                    if (PowerResolver.CanOffer(owner, p) && (p.Range.IsPersonal && owner.IsAllyOf(spender)
                            || Targeting.Range(Grid, Grid.SpaceOf(owner), Grid.SpaceOf(spender)) <= Math.Max(1, p.Range.Distance)))
                        offers.Add(new TriggerOffer(owner, p, spender));
            if (offers.Count > 0) HandleTriggers(offers);
        }

        /// <summary>Guide the charge: warlords within range may interrupt an ally's charge.</summary>
        private void OfferChargeGuides(Combatant charger)
        {
            var offers = new List<TriggerOffer>();
            foreach (var owner in Combatants.Where(o => o != charger && o.IsAllyOf(charger) && IsUp(o) && Grid.IsPlaced(o)).ToList())
                foreach (var p in owner.PowerDefinitions.Where(p => p.Trigger == TriggerKind.AllyCharges))
                    if (PowerResolver.CanOffer(owner, p) && Targeting.Range(Grid, Grid.SpaceOf(owner), Grid.SpaceOf(charger)) <= Math.Max(1, p.Range.Distance))
                        offers.Add(new TriggerOffer(owner, p, charger));
            if (offers.Count > 0) HandleTriggers(offers);
        }

        /// <summary>Villain's nightmare: a warlord adjacent to a creature it marked can cancel that creature's walking or running.</summary>
        private bool MovementCancelled(Combatant mover)
        {
            foreach (var w in Combatants.Where(x => x != mover && IsUp(x) && Grid.IsPlaced(x) && x.Effects.Any(e => e.CancelMovesOfId == mover.Id)).ToList())
            {
                if (!w.ImmediateActionAvailable || !w.Conditions.CanTakeImmediateOrOpportunityActions || w == Encounter.Active) continue;
                if (!GridGeometry.Adjacent(Grid.SpaceOf(w), Grid.SpaceOf(mover))) continue;
                if (!DecisionsFor(w).UseTrigger(this, new TriggerOffer(w, VillainsNightmareCancel, mover)) || !Encounter.UseImmediateAction(w)) continue;
                Say($"{w.Id} cancels {mover.Id}'s movement (villain's nightmare).");
                return true;
            }
            return false;
        }

        // ---- Zones and conjurations (02 §5 "Conjuration (RC p. 117)", "Zone (RC p. 121)"; Brief 08 §4.5) ----

        /// <summary>
        /// The end of <paramref name="c"/>'s turn: guardians attack it if it is their owner's enemy and next to them; then its
        /// own zones run out, end unsustained, or end out of range or line of effect.
        /// </summary>
        private void ZonesAtEndOfTurn(Combatant c)
        {
            foreach (var z in Zones.EndOfTurnAttackers(Grid, c))
            {
                if (!IsUp(c) || !Grid.IsPlaced(c)) break;
                Say($"{c.Id} ends its turn next to {z.Owner.Id}'s {z.Name}.");
                var outcome = PowerResolver.Resolve(Grid, z.Owner, Zones.EndAdjacentPower(z), new[] { c }, _random, DecisionsFor(z.Owner), c.Id,
                    new ResolveOptions { Zone = z, ChoicesFor = DecisionsFor });
                Report(z.Owner, outcome);
            }
            foreach (var line in Zones.OwnerTurnEnds(Grid, c)) Say(line);
            foreach (var line in Grabs.Check(Grid, Combatants)) Say(line); // a conjured hand that ran out lets go
        }

        /// <summary>First aid (Brief 09 P6): standard action, Heal check; asks which task when more than one would help.</summary>
        private string GiveFirstAid(Combatant c, CombatCommand cmd)
        {
            var subject = cmd.Targets.Count > 0 ? cmd.Targets[0] : null;
            if (subject == null) return "no one to help";
            var problem = FirstAid.Problem(Grid, c, subject);
            if (problem != null) return problem;
            var tasks = FirstAid.Tasks(subject);
            FirstAidTask task;
            if (cmd.Task != null)
            {
                if (!tasks.Contains(cmd.Task.Value)) return $"{subject.Id} doesn't need that";
                task = cmd.Task.Value;
            }
            else if (tasks.Count == 1) task = tasks[0];
            else
            {
                int pick = DecisionsFor(c).ChooseOption(c, $"First aid for {subject.Id}:", tasks.Select(FirstAid.Describe).ToList());
                task = tasks[Math.Max(0, Math.Min(tasks.Count - 1, pick))];
            }
            if (!Encounter.TakeAction(ActionType.Standard)) return "no standard action left";
            var lines = new List<string>();
            FirstAid.Apply(c, subject, task, Dice.RollD20(_random), _random, lines, (who, q) => DecisionsFor(who).UseFeature(who, q));
            foreach (var line in lines) Say(line);
            return null;
        }

        private string OrderZone(Combatant c, CombatCommand cmd)
        {
            var z = cmd.Zone;
            if (z == null || !Grid.Zones.Contains(z) || z.Owner != c) return "that isn't one of your zones";
            ActionType action;
            switch (cmd.Order)
            {
                case ZoneOrder.Sustain:
                    if (z.Def.Lasts != ZoneLasts.Sustained || z.Def.SustainAction == null) return $"the {z.Name} isn't sustained";
                    if (z.CreatedThisTurn) return "you can't sustain it on the turn you create it";
                    if (z.SustainedThisTurn) return "already sustained this turn";
                    action = Encounter.ToActionType(z.Def.SustainAction.Value);
                    if (cmd.MovesZone && !Zones.AreaMoveOrigins(Grid, z).Contains(cmd.Destination)) return $"the {z.Name} can't move there";
                    if (!Encounter.TakeAction(action)) return $"no {action.ToString().ToLowerInvariant()} action left";
                    z.Sustain();
                    if (z.Def.Portal && z.Group != null) foreach (var mate in z.Group.Members) mate.Sustain(); // arcane gate: both ends
                    Say($"{c.Id} sustains the {z.Name}.");
                    foreach (var line in Zones.SustainDamage(Grid, z, _random)) Say(line); // Bigby's icy grasp hurts what it holds
                    if (cmd.MovesZone && Zones.MoveArea(Grid, z, cmd.Destination) == null) Say($"{c.Id} moves the {z.Name}.");
                    // Mordenkainen's sword: "When you sustain the sword, it attacks again" (against a creature next to it).
                    if (z.Def.SustainRepeatsAttack && z.CanAttackFromSustain)
                    {
                        var candidates = Zones.SustainAttackTargets(Grid, z);
                        var pick = cmd.Targets.FirstOrDefault(candidates.Contains)
                                   ?? (candidates.Count == 0 ? null : candidates.Count == 1 ? candidates[0] : DecisionsFor(c).ChooseCreature(c, candidates) ?? candidates[0]);
                        if (pick != null)
                            Report(c, PowerResolver.Resolve(Grid, c, z.Power, new[] { pick }, _random, DecisionsFor(c), c.Id,
                                new ResolveOptions { Zone = z, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor }));
                    }
                    // Hunger of hadar: "When you sustain the power, you make a secondary attack" against each creature in the zone.
                    if (z.Def.SustainSecondaryAttack && z.Power.Secondary?.Attack != null)
                    {
                        var inside = Zones.InsideZone(Grid, z);
                        if (inside.Count > 0)
                        {
                            var outcome = PowerResolver.Resolve(Grid, c, Zones.SecondaryPower(z), inside, _random, DecisionsFor(c), c.Id,
                                new ResolveOptions { Zone = z, ZoneWide = true, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor });
                            Report(c, outcome);
                        }
                    }
                    // Radiant pulse: "you can repeat the secondary attack" against the enemies next to the primary target.
                    if (z.Def.SustainSecondaryNextToAnchor && z.Power.Secondary?.Attack != null)
                    {
                        var near = Zones.EnemiesNextToAnchor(Grid, z);
                        if (near.Count > 0)
                            Report(c, PowerResolver.Resolve(Grid, c, Zones.SecondaryPower(z), near, _random, DecisionsFor(c), c.Id,
                                new ResolveOptions { Zone = z, ZoneWide = true, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor }));
                        else Say($"No enemy is next to {z.Anchor?.Id}.");
                    }
                    return null;
                case ZoneOrder.Dismiss:
                    if (!z.Def.DismissAsMinor) return $"the {z.Name} can't be ended early";
                    if (!Encounter.TakeAction(ActionType.Minor)) return "no minor action left";
                    Zones.End(Grid, z);
                    Say($"{c.Id} ends the {z.Name}.");
                    return null;
                case ZoneOrder.Release:
                {
                    if (!z.Def.ReleaseAsFree) return $"the {z.Name} can't let go";
                    var freed = Zones_Release(z);
                    if (freed.Count == 0) return $"the {z.Name} isn't holding anyone";
                    Say($"{c.Id}'s {z.Name} lets go of {string.Join(", ", freed.Select(f => f.Id))}.");
                    return null;
                }
                case ZoneOrder.Move:
                {
                    if (Zones.Holding(Grid, z)) return $"the {z.Name} has hold of a creature";
                    if (!z.CanMove) return z.Def.MoveDistance > 0 ? $"the {z.Name} has already moved this round" : $"the {z.Name} can't move";
                    // A zone that fills an area (stinking cloud) moves by its corner; a conjuration by its square.
                    bool areaZone = !z.Conjuration;
                    if (areaZone ? !Zones.AreaMoveOrigins(Grid, z).Contains(cmd.Destination) : !Zones.MoveDestinations(Grid, z).Contains(cmd.Destination))
                        return $"the {z.Name} can't move there";
                    action = Encounter.ToActionType(z.Def.MoveAction);
                    // Conjurations of one power share a move action: the first move pays for it, the others that turn are free.
                    bool pays = z.MoveCostsAction;
                    if (pays && !Encounter.Budget.CanTake(action)) return $"no {action.ToString().ToLowerInvariant()} action left";
                    var why = areaZone ? Zones.MoveArea(Grid, z, cmd.Destination) : Zones.Move(Grid, z, cmd.Destination);
                    if (why != null) return why;
                    if (pays) Encounter.TakeAction(action);
                    Say($"{c.Id} moves the {z.Name} to ({cmd.Destination.X},{cmd.Destination.Y}).");
                    if (areaZone) foreach (var line in Zones.CheckEntered(Grid, _random)) Say(line); // creatures the cloud moves onto
                    return null;
                }
                default:
                {
                    if (!z.CanAttack) return $"the {z.Name} can't attack";
                    if (Zones.Holding(Grid, z)) return $"the {z.Name} has hold of a creature";
                    var target = cmd.Targets.FirstOrDefault();
                    var why = target == null ? "no target" : Zones.AttackProblem(Grid, z, target);
                    if (why != null) return why;
                    action = Encounter.ToActionType(z.Def.AttackAction.Value);
                    if (!Encounter.TakeAction(action)) return $"no {action.ToString().ToLowerInvariant()} action left";
                    var outcome = PowerResolver.Resolve(Grid, c, z.Power, new[] { target }, _random, DecisionsFor(c), c.Id,
                        new ResolveOptions { Zone = z, BeforeShift = BeforeShift, ChoicesFor = DecisionsFor });
                    Report(c, outcome);
                    return null;
                }
            }
        }

        // ---- Warlock curses with a minor action follow-up (warlock.md PHB pp. 134-135) ----

        private string CurseFollowUp(Combatant c, CombatCommand cmd)
        {
            var target = cmd.Targets.FirstOrDefault();
            var curse = target == null ? null : EffectHooks.CurseActions(Grid, c).FirstOrDefault(x => x.Target == target).Curse;
            if (curse == null)
            {
                var spent = target?.Effects.Any(x => x.Hook == EffectHook.MinorActionPower && x.HookCreatureId == c.Id && x.HookPower != null) == true;
                return spent ? "already used this round" : "no curse of yours lets you do that";
            }
            var cost = curse.HookPower.Action == PowerAction.Standard ? ActionType.Standard : ActionType.Minor;
            if (!Encounter.Budget.CanTake(cost)) return $"no {cost.ToString().ToLowerInvariant()} action left";
            var why = PowerResolver.CheckUse(Grid, c, curse.HookPower, new[] { target });
            if (why != null) return why;
            Encounter.TakeAction(cost);
            curse.HookCount = 1;
            Say($"{c.Id} turns {curse.Name} on {target.Id} ({cost.ToString().ToLowerInvariant()} action).");
            var outcome = PowerResolver.Resolve(Grid, c, curse.HookPower, new[] { target }, _random, DecisionsFor(c), Encounter.Active?.Id,
                new ResolveOptions { BeforeShift = BeforeShift, ChoicesFor = DecisionsFor });
            Report(c, outcome);
            HandleTriggers(outcome.Triggers);
            return null;
        }

        /// <summary>"You can end the grab as a free action" (Bigby's icy grasp).</summary>
        private List<Combatant> Zones_Release(PowerZone z) => Grabs.Release(Grid, z);

        /// <summary>
        /// A conjured soldier's opportunity attack (astral defenders): its owner's attack, made from the conjuration, against the
        /// enemy that left a square next to it or used a ranged or area power there. Null if declined; true if it stops the mover.
        /// </summary>
        private bool? ZoneOpportunity(PowerZone z, Combatant mover, string why)
        {
            if (!Grid.Zones.Contains(z) || !IsUp(z.Owner) || Zones.AttackProblem(Grid, z, mover) != null) return null;
            if (!DecisionsFor(z.Owner).TakeOpportunityAttack(this, z.Owner, mover)) return null;
            Say($"{z.Owner.Id}'s {z.Name} makes an opportunity attack against {mover.Id}{why}.");
            var outcome = PowerResolver.Resolve(Grid, z.Owner, Zones.OpportunityPower(z), new[] { mover }, _random, DecisionsFor(z.Owner),
                Encounter.Active?.Id, new ResolveOptions { Zone = z, ChoicesFor = DecisionsFor });
            Report(z.Owner, outcome);
            return !IsUp(mover) || !CanKeepMoving(mover);
        }

        // ---- Curse of the dark dream: slide the target as a minor action (warlock.md PHB p. 133) ----

        private string DreamSlide(Combatant c, CombatCommand cmd)
        {
            var target = cmd.Targets.FirstOrDefault();
            var e = target == null ? null : EffectHooks.DreamSlide(c, target);
            if (e == null) return "nothing lets you slide that creature";
            if (e.HookCount > 0) return "already used this round";
            if (!target.CanBeForceMoved || !Grid.IsPlaced(target)) return "can't be moved";
            if (!Encounter.Budget.CanTake(ActionType.Minor)) return "no minor action left";
            var path = DecisionsFor(c).ForcedMovePath(c, target, ForcedMoveKind.Slide, e.HookFlat) ?? Array.Empty<GridPos>();
            var check = ForcedMovement.Validate(Grid, target, ForcedMoveKind.Slide, Grid.SpaceOf(c), e.HookFlat, path);
            if (path.Count == 0 || !check.Legal) return check.Legal ? "no square chosen" : check.Reason;
            Encounter.TakeAction(ActionType.Minor);
            e.HookCount = 1;
            Say($"{c.Id} slides {target.Id} to {ForcedMovement.Apply(Grid, target, check, path, _random)} ({e.Name}).");
            return null;
        }

        private (bool, LifeState, string) Snapshot(Combatant c) =>
            (c.HitPoints.IsBloodied, c.HitPoints.State,
             string.Join(", ", c.Conditions.All.Where(k => k != Condition.Dying).Select(k => k.ToString().ToLowerInvariant()).OrderBy(s => s)));

        /// <summary>
        /// Tells the player what changed: bloodied, conditions gained and lost, healing past bloodied, death
        /// (01 "Informing Players (DMG pp. 26–27)"). Dead monsters leave the board.
        /// </summary>
        private void Announce()
        {
            foreach (var line in Zones.CheckEntered(Grid, _random)) Say(line); // pushed or slid into a zone
            ZoneAttacks();
            foreach (var line in EffectHooks.CheckDamaged(Combatants, _random)) Say(line); // hellish rebuke
            foreach (var line in Zones.Prune(Grid)) Say(line);
            CheckDefeated();
            foreach (var c in Combatants)
            {
                var now = Snapshot(c);
                if (!_seen.TryGetValue(c, out var was)) was = now;
                _seen[c] = now;
                if (now.Item2 != was.Item2)
                {
                    string state = now.Item2 switch
                    {
                        LifeState.Dead => "is dead",
                        LifeState.Dying => "is dying",
                        LifeState.KnockedOut => "is knocked out",
                        _ => "is back on its feet",
                    };
                    Status(c, $"{c.Id} {state}.");
                    if (now.Item2 == LifeState.Dead && !c.HitPoints.IsAdventurer && Grid.IsPlaced(c)) Grid.Remove(c);
                    continue;
                }
                if (now.Item2 != LifeState.Conscious) continue;
                if (now.Item1 && !was.Item1) Status(c, $"{c.Id} is bloodied.");
                if (!now.Item1 && was.Item1) Status(c, $"{c.Id} is no longer bloodied.");
                if (now.Item3 != was.Item3)
                    Status(c, now.Item3.Length == 0 ? $"{c.Id} has no conditions now." : $"{c.Id}: {now.Item3}.");
            }
        }

        private void Status(Combatant c, string text)
        {
            _log.Add(text);
            Emit(new CombatEvent { Kind = CombatEventKind.Status, Actor = c, Text = text });
        }

        private bool CheckEnd()
        {
            if (Result != CombatResult.Ongoing) return true;
            bool partyUp = Combatants.Any(c => c.Side == Scenario.PartySide && IsUp(c));
            bool monstersUp = Combatants.Any(c => c.Side != Scenario.PartySide && StillInTheFight(c));
            if (partyUp && monstersUp) return false;
            if (!monstersUp && ContinueAfterVictory != null && ContinueAfterVictory())
            {
                if (!_aftermathSaid)
                {
                    _aftermathSaid = true;
                    Say("No monster is left standing. The turns go on until no hero is dying and no saving throw or ongoing damage is left.");
                }
                return false;
            }
            Result = partyUp ? CombatResult.PartyWins : CombatResult.MonstersWin;
            foreach (var away in Combatants.Where(x => x.IsInAstralRefuge).ToList())
                ReturnFromAstralRefuge(away, away.Effects.First(x => x.AstralTurnsLeft > 0)); // astral refuge ends with the fight
            foreach (var spirit in Combatants.Where(x => x.Feature.SpiritForm))
            {
                spirit.Feature.SpiritForm = false;
                spirit.Phasing = false;
            }
            foreach (var gone in Combatants.Where(Banished).ToList()) ReturnFromBanishment(gone, gone.Effects.First(x => x.Banished));
            SustainLifeSparks();
            Encounter.End();
            Grid.Zones.Clear();
            // Disease exposure: a saving throw at the end of the encounter (01 §7 "Disease (RC pp. 184–185)").
            foreach (var line in Diseases.EndOfEncounter(Combatants, _random)) Say(line);
            var text = Result == CombatResult.PartyWins ? "Victory: the monsters are defeated." : "Defeat: the party is down.";
            _log.Add(text);
            Emit(new CombatEvent { Kind = CombatEventKind.Ended, Text = text });
            return true;
        }

        private void Say(string line)
        {
            _log.Add(line);
            Emit(new CombatEvent { Kind = CombatEventKind.Log, Text = line });
        }

        private void Emit(CombatEvent e) => Happened?.Invoke(e);
    }
}
