using System;
using System.Collections.Generic;
using System.Threading;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;

namespace DnD4e.Presentation.Combat
{
    public enum RequestKind
    {
        /// <summary>Play this event (an animation, a log line); answer when done.</summary>
        Event,
        /// <summary>The active creature's next command.</summary>
        Command,
        /// <summary>A yes/no question (a triggered power, an opportunity attack, an optional step).</summary>
        YesNo,
        /// <summary>Pick the destination of a shift or of forced movement (or skip).</summary>
        Squares,
        /// <summary>Pick one creature from a list.</summary>
        Creature,
        /// <summary>Pick one of <see cref="Request.Options"/> (answer: its index).</summary>
        Option,
    }

    /// <summary>Something the rules thread is waiting for the screen to do or answer.</summary>
    public sealed class Request
    {
        public RequestKind Kind { get; internal set; }
        public CombatEvent Event { get; internal set; }
        public Combatant Actor { get; internal set; }
        public Combatant Other { get; internal set; }
        public string Text { get; internal set; }
        public MoveMode Mode { get; internal set; }
        public ForcedMoveKind ForcedKind { get; internal set; }
        public bool Forced { get; internal set; }
        public int Distance { get; internal set; }
        public IReadOnlyList<Combatant> Choices { get; internal set; }
        public IReadOnlyList<string> Options { get; internal set; }
        /// <summary>For a power's maneuver: the power, and whether the movement comes before its attack.</summary>
        public PowerDefinition Power { get; internal set; }
        public bool Before { get; internal set; }
        /// <summary>A Squares request for a teleport destination (any square in range and sight).</summary>
        public bool Teleport { get; internal set; }
        /// <summary>A Squares request with a fixed list of squares to pick from (where a conjuration appears or moves).</summary>
        public IReadOnlyList<GridPos> Candidates { get; internal set; }
        public string LastRefusal { get; internal set; }

        internal object Answer;
        internal bool Answered;
    }

    /// <summary>
    /// Runs a <see cref="CombatSession"/> on its own thread and hands every decision and event to the main thread, one at a
    /// time. The rules thread runs only between hand-offs, so while a request is pending the main thread may read the
    /// game state freely (Brief 06 §3.3: the rules stay synchronous and testable; the screen stays responsive).
    /// </summary>
    public sealed class SessionBridge : IDisposable
    {
        private readonly object _lock = new object();
        private Request _pending;
        private bool _cancelled;
        private Thread _thread;

        public CombatSession Session { get; }
        public Exception Failure { get; private set; }
        public bool Finished { get; private set; }

        public SessionBridge(CombatSession session)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session));
            Session.Happened += e => Ask(new Request { Kind = RequestKind.Event, Event = e, Actor = e.Actor, Other = e.Target });
        }

        public void Start()
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "DnD4e combat rules" };
            _thread.Start();
        }

        private void Run()
        {
            try
            {
                Session.Start();
                Session.RunToEnd(2000);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Failure = e;
            }
            finally
            {
                lock (_lock)
                {
                    Finished = true;
                    Monitor.PulseAll(_lock);
                }
            }
        }

        /// <summary>The request the rules thread is blocked on, or null while it is running. Main thread only.</summary>
        public Request Pending
        {
            get
            {
                lock (_lock) return _pending;
            }
        }

        /// <summary>Main thread: answers the pending request and lets the rules thread continue.</summary>
        public void Answer(Request r, object answer)
        {
            lock (_lock)
            {
                if (_pending != r || r.Answered) return;
                r.Answer = answer;
                r.Answered = true;
                _pending = null;
                Monitor.PulseAll(_lock);
            }
        }

        /// <summary>Main thread: waits a moment for the rules thread to reach its next request (keeps turns snappy).</summary>
        public Request WaitForPending(int milliseconds)
        {
            lock (_lock)
            {
                if (_pending == null && !Finished) Monitor.Wait(_lock, milliseconds);
                return _pending;
            }
        }

        /// <summary>Rules thread: blocks until the main thread answers.</summary>
        internal object Ask(Request r)
        {
            lock (_lock)
            {
                if (_cancelled) throw new OperationCanceledException();
                _pending = r;
                Monitor.PulseAll(_lock);
                while (!r.Answered && !_cancelled) Monitor.Wait(_lock);
                if (_cancelled) throw new OperationCanceledException();
                return r.Answer;
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _cancelled = true;
                Monitor.PulseAll(_lock);
            }
            _thread?.Join(500);
        }
    }

    /// <summary>Decisions made by the person at the screen, through the bridge.</summary>
    public sealed class PlayerDecisions : ICombatDecisions
    {
        private readonly SessionBridge _bridge;
        private string _lastRefusal;

        public PlayerDecisions(SessionBridge bridge) => _bridge = bridge;

        public CombatCommand ChooseCommand(CombatSession s, Combatant active)
        {
            var refusal = _lastRefusal;
            _lastRefusal = null;
            return (CombatCommand)_bridge.Ask(new Request { Kind = RequestKind.Command, Actor = active, LastRefusal = refusal });
        }

        public void CommandRefused(CombatSession s, Combatant active, CombatCommand command, string reason) => _lastRefusal = reason;

        public bool ReturnFromDelay(CombatSession s, Combatant delayer) =>
            (bool)_bridge.Ask(new Request { Kind = RequestKind.YesNo, Actor = delayer, Text = $"{delayer.Id} is delaying. Act now?" });

        public bool UseTrigger(CombatSession s, TriggerOffer offer) =>
            (bool)_bridge.Ask(new Request
            {
                Kind = RequestKind.YesNo, Actor = offer.Owner, Other = offer.TriggeringCreature,
                Text = offer.Power.BasicAttack
                    ? $"Combat Challenge: {offer.Owner.Id} can attack {offer.TriggeringCreature.Id} (immediate interrupt). Attack?"
                    : $"{offer.Owner.Id} can use {offer.Power.Name} ({offer.Power.Action}) because of {offer.TriggeringCreature.Id}. Use it?",
            });

        public bool TakeOpportunityAttack(CombatSession s, Combatant attacker, Combatant target) =>
            (bool)_bridge.Ask(new Request
            {
                Kind = RequestKind.YesNo, Actor = attacker, Other = target,
                Text = $"{target.Id} provokes an opportunity attack from {attacker.Id}. Attack?",
            });

        public IReadOnlyList<GridPos> ShiftPath(Combatant mover, int distance) =>
            (IReadOnlyList<GridPos>)_bridge.Ask(new Request
            {
                Kind = RequestKind.Squares, Actor = mover, Mode = MoveMode.Shift, Distance = distance,
                Text = $"Choose where {mover.Id} shifts (up to {distance}).",
            }) ?? Array.Empty<GridPos>();

        public IReadOnlyList<GridPos> ForcedMovePath(Combatant user, Combatant target, ForcedMoveKind kind, int distance) =>
            (IReadOnlyList<GridPos>)_bridge.Ask(new Request
            {
                Kind = RequestKind.Squares, Actor = user, Other = target, Forced = true, ForcedKind = kind, Distance = distance,
                Text = $"Choose where to {kind.ToString().ToLowerInvariant()} {target.Id} (up to {distance}).",
            }) ?? Array.Empty<GridPos>();

        public Combatant ChooseCreature(Combatant user, IReadOnlyList<Combatant> candidates) =>
            (Combatant)_bridge.Ask(new Request
            {
                Kind = RequestKind.Creature, Actor = user, Choices = candidates,
                Text = $"Choose a creature for {user.Id}'s power.",
            });

        public bool TakeOptional(Combatant user, EffectStep step) =>
            (bool)_bridge.Ask(new Request
            {
                Kind = RequestKind.YesNo, Actor = user,
                Text = step.Kind == StepKind.Shift && step.IntoVacatedSquare
                    ? $"Shift {user.Id} into the square the target left?"
                    : $"Take the optional {step.Kind} for {user.Id}?",
            });

        public bool UseFeature(Combatant user, string question) =>
            (bool)_bridge.Ask(new Request { Kind = RequestKind.YesNo, Actor = user, Text = question });

        public int ChooseOption(Combatant user, string question, IReadOnlyList<string> options) =>
            (int)_bridge.Ask(new Request { Kind = RequestKind.Option, Actor = user, Text = question, Options = options });

        public GridPos? ChooseSquare(Combatant user, PowerDefinition power, IReadOnlyList<GridPos> squares, string question)
        {
            var path = (IReadOnlyList<GridPos>)_bridge.Ask(new Request
            {
                Kind = RequestKind.Squares, Actor = user, Power = power, Candidates = squares, Text = question,
            });
            return path != null && path.Count > 0 ? path[path.Count - 1] : (GridPos?)null;
        }

        public GridPos? TeleportDestination(Combatant mover, int distance, string why)
        {
            var path = (IReadOnlyList<GridPos>)_bridge.Ask(new Request
            {
                Kind = RequestKind.Squares, Actor = mover, Teleport = true, Distance = distance,
                Text = $"{why}: teleport {mover.Id} up to {distance} squares?",
            });
            return path != null && path.Count > 0 ? path[path.Count - 1] : (GridPos?)null;
        }

        public IReadOnlyList<GridPos> ManeuverPath(Combatant mover, PowerDefinition power, IReadOnlyList<Combatant> targets, int distance, bool beforeAttack) =>
            (IReadOnlyList<GridPos>)_bridge.Ask(new Request
            {
                Kind = RequestKind.Squares, Actor = mover, Mode = power.Maneuver.Shift ? MoveMode.Shift : MoveMode.Walk, Distance = distance,
                Other = targets.Count > 0 ? targets[0] : null, Power = power, Before = beforeAttack,
                Text = $"{power.Name}: {(power.Maneuver.Shift ? "shift" : "move")} {mover.Id} up to {distance} square{(distance == 1 ? "" : "s")} {(beforeAttack ? "before" : "after")} the attack?",
            }) ?? Array.Empty<GridPos>();
    }

    /// <summary>
    /// Decisions for one side, made by the computer or the player: monsters by the computer unless the test toggle is on
    /// (Brief 06 D8); heroes by the player unless a hero is handed to the computer (Brief 09 P7). Every question goes to
    /// whoever runs the creature it is about.
    /// </summary>
    public sealed class SwitchableDecisions : ICombatDecisions
    {
        private readonly ICombatDecisions _computer;
        private readonly ICombatDecisions _player;
        private volatile bool _manual;
        private readonly HashSet<Combatant> _flipped = new HashSet<Combatant>();

        public SwitchableDecisions(ICombatDecisions computer, ICombatDecisions player)
        {
            _computer = computer;
            _player = player;
        }

        public bool Manual
        {
            get => _manual;
            set => _manual = value;
        }

        /// <summary>Whether the player runs <paramref name="c"/>: the side's setting, unless flipped for this creature.</summary>
        public bool PlayerRuns(Combatant c)
        {
            lock (_flipped) return _manual != (c != null && _flipped.Contains(c));
        }

        /// <summary>Hands one creature to the other controller (Brief 09 P7: a hero run by the computer).</summary>
        public void SetPlayerRuns(Combatant c, bool player)
        {
            lock (_flipped)
            {
                if (player == _manual) _flipped.Remove(c);
                else _flipped.Add(c);
            }
        }

        /// <summary>The player's answer when they hand the hero whose command is awaited to the computer.</summary>
        public static readonly CombatCommand Handover = CombatCommand.EndTurn();

        private ICombatDecisions D(Combatant c) => PlayerRuns(c) ? _player : _computer;

        public CombatCommand ChooseCommand(CombatSession s, Combatant a)
        {
            var cmd = D(a).ChooseCommand(s, a);
            while (ReferenceEquals(cmd, Handover)) cmd = D(a).ChooseCommand(s, a);
            return cmd;
        }
        public void CommandRefused(CombatSession s, Combatant a, CombatCommand c, string r) => D(a).CommandRefused(s, a, c, r);
        public bool UseTrigger(CombatSession s, TriggerOffer o) => D(o.Owner).UseTrigger(s, o);
        public bool TakeOpportunityAttack(CombatSession s, Combatant a, Combatant t) => D(a).TakeOpportunityAttack(s, a, t);
        public IReadOnlyList<GridPos> ShiftPath(Combatant m, int d) => D(m).ShiftPath(m, d);
        public IReadOnlyList<GridPos> ForcedMovePath(Combatant u, Combatant t, ForcedMoveKind k, int d) => D(u).ForcedMovePath(u, t, k, d);
        public Combatant ChooseCreature(Combatant u, IReadOnlyList<Combatant> c) => D(u).ChooseCreature(u, c);
        public bool TakeOptional(Combatant u, EffectStep s) => D(u).TakeOptional(u, s);
        public IReadOnlyList<GridPos> ManeuverPath(Combatant m, PowerDefinition p, IReadOnlyList<Combatant> t, int d, bool b) => D(m).ManeuverPath(m, p, t, d, b);
        public GridPos? TeleportDestination(Combatant m, int d, string w) => D(m).TeleportDestination(m, d, w);
        public bool UseFeature(Combatant u, string q) => D(u).UseFeature(u, q);
        public int ChooseOption(Combatant u, string q, IReadOnlyList<string> o) => D(u).ChooseOption(u, q, o);
        public GridPos? ChooseSquare(Combatant u, PowerDefinition p, IReadOnlyList<GridPos> s, string q) => D(u).ChooseSquare(u, p, s, q);

        public bool ReturnFromDelay(CombatSession s, Combatant d) => D(d).ReturnFromDelay(s, d);
    }

    /// <summary>
    /// Test only (Brief 10 F9): while <see cref="Enabled"/> is on, every die asks the player for its result, or to roll it at
    /// random. Off, it is the fair roll the rules call for (10_runtime/01 §3 "Rolling Dice").
    /// </summary>
    public sealed class FudgeDice : Core.Rules.IRandomProvider
    {
        private readonly Core.Rules.IRandomProvider _fair;
        public SessionBridge Bridge;
        /// <summary>Read on the rules thread; set from the main thread.</summary>
        public volatile bool Enabled;

        public FudgeDice(Core.Rules.IRandomProvider fair) => _fair = fair;

        public int NextInclusive(int minInclusive, int maxInclusive)
        {
            if (!Enabled || Bridge == null || maxInclusive <= minInclusive) return _fair.NextInclusive(minInclusive, maxInclusive);
            var options = new List<string> { "Random" };
            for (int v = minInclusive; v <= maxInclusive; v++) options.Add(v.ToString());
            var who = Bridge.Session.Encounter.Active;
            string die = minInclusive == 1 ? $"d{maxInclusive}" : $"die ({minInclusive}–{maxInclusive})";
            int pick = (int)Bridge.Ask(new Request
            {
                Kind = RequestKind.Option, Actor = who, Options = options,
                Text = $"Choose the dice (test): a {die} is being rolled{(who != null ? $" on {who.Id}'s turn" : "")}. What does it show?",
            });
            return pick <= 0 ? _fair.NextInclusive(minInclusive, maxInclusive) : minInclusive + pick - 1;
        }
    }
}