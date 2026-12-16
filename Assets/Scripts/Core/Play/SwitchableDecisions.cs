using System.Collections.Generic;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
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
        /// <summary>Which reactions the player answers for their heroes; the rest go to the computer. Null: all of them.</summary>
        public ReactionSettings Reactions { get; set; }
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

        /// <summary>The hero whose reaction the computer is answering right now: its follow-up questions (the shift path, the
        /// attack's choices) go to the computer too, until the next command or reaction.</summary>
        private Combatant _delegated;

        private ICombatDecisions D(Combatant c) => ReferenceEquals(c, _delegated) || !PlayerRuns(c) ? _computer : _player;

        public CombatCommand ChooseCommand(CombatSession s, Combatant a)
        {
            _delegated = null;
            var cmd = D(a).ChooseCommand(s, a);
            while (ReferenceEquals(cmd, Handover)) cmd = D(a).ChooseCommand(s, a);
            return cmd;
        }
        public void CommandRefused(CombatSession s, Combatant a, CombatCommand c, string r) => D(a).CommandRefused(s, a, c, r);
        // A reaction the player chose not to handle goes to the computer, which decides as it does for a hero run by the AI.
        public bool UseTrigger(CombatSession s, TriggerOffer o)
        {
            _delegated = PlayerRuns(o.Owner) && Reactions?.PlayerHandles(o.Power) == false ? o.Owner : null;
            return D(o.Owner).UseTrigger(s, o);
        }

        public bool TakeOpportunityAttack(CombatSession s, Combatant a, Combatant t)
        {
            _delegated = PlayerRuns(a) && Reactions?.AutoOpportunityAttacks == true ? a : null;
            return D(a).TakeOpportunityAttack(s, a, t);
        }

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
}
