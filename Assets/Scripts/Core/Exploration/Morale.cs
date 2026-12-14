using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;

namespace DnD4e.Core.Exploration
{
    /// <summary>
    /// The corpus's morale default (Brief 11 E8). Ref: 10_runtime/01_gm_procedure.md §5 "Running Monsters: Marks, Morale
    /// and Solos" (corpus convention): an intelligent monster flees or surrenders when it is bloodied and its side has lost
    /// its leader or half its number; minions flee when the last non-minion on their side falls; mindless creatures,
    /// constructs, undead under orders and lair defenders fight to the end. Readings (Brief 11 §7): "mindless" is
    /// Intelligence 5 or lower, as the marks paragraph of the same section uses it; every undead is taken to be under
    /// orders; a leader is a monster whose role names Leader.
    /// </summary>
    public sealed class Morale
    {
        private readonly Func<Combatant, MonsterDefinition> _def;
        private readonly Func<Combatant, bool> _lairDefender;
        private readonly HashSet<Combatant> _tookPart = new HashSet<Combatant>();
        private readonly HashSet<Combatant> _gone = new HashSet<Combatant>();

        public HashSet<Combatant> Fleeing { get; } = new HashSet<Combatant>();
        /// <summary>Fleeing monsters with nowhere to run: they surrender after their turn.</summary>
        public HashSet<Combatant> Surrendering { get; } = new HashSet<Combatant>();

        public Morale(Func<Combatant, MonsterDefinition> def, Func<Combatant, bool> lairDefender)
        {
            _def = def;
            _lairDefender = lairDefender;
        }

        public void TookPart(IEnumerable<Combatant> monsters)
        {
            foreach (var m in monsters) _tookPart.Add(m);
        }

        public void Left(Combatant c) => _gone.Add(c);

        public bool FightsToTheEnd(Combatant c)
        {
            if (_lairDefender(c)) return true;
            var d = _def(c);
            if (d == null) return true;
            if (d.AbilityScores.TryGetValue(Ability.Intelligence, out var i) && i <= 5) return true;
            bool Has(string word) =>
                d.Keywords.Any(k => string.Equals(k, word, StringComparison.OrdinalIgnoreCase))
                || (d.Type ?? "").IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
            return Has("construct") || Has("undead");
        }

        private bool OutOfFight(Combatant c) => _gone.Contains(c) || c.HitPoints.State != LifeState.Conscious;

        /// <summary>Checks every monster after a turn; returns the lines to log for those that break.</summary>
        public List<string> Check()
        {
            var lines = new List<string>();
            var side = _tookPart.ToList();
            if (side.Count == 0) return lines;
            int lost = side.Count(OutOfFight);
            bool leaderLost = side.Any(c => (c.Role ?? "").IndexOf("Leader", StringComparison.OrdinalIgnoreCase) >= 0 && OutOfFight(c));
            bool halfLost = lost * 2 >= side.Count;
            var nonMinions = side.Where(c => !c.IsMinion).ToList();
            bool lastNonMinionFell = nonMinions.Count > 0 && nonMinions.All(OutOfFight);
            foreach (var c in side)
            {
                if (OutOfFight(c) || Fleeing.Contains(c) || FightsToTheEnd(c)) continue;
                bool breaks = c.IsMinion ? lastNonMinionFell : c.HitPoints.IsBloodied && (leaderLost || halfLost);
                if (!breaks) continue;
                Fleeing.Add(c);
                lines.Add(c.IsMinion
                    ? $"{c.Id} breaks and runs: no one is left to lead it."
                    : $"{c.Id} is bloodied and its side is losing: it tries to flee.");
            }
            return lines;
        }
    }

    /// <summary>
    /// Runs a fleeing monster's turn: it walks (and walks again with its standard action) to the reachable square farthest
    /// from the heroes. With nowhere farther to go, it surrenders. Every other choice is left to the monsters' own
    /// decisions.
    /// </summary>
    public sealed class MoraleDecisions : ICombatDecisions
    {
        private readonly ICombatDecisions _inner;
        private readonly Morale _morale;

        public MoraleDecisions(ICombatDecisions inner, Morale morale)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _morale = morale;
        }

        public CombatCommand ChooseCommand(CombatSession session, Combatant active)
        {
            if (!_morale.Fleeing.Contains(active)) return _inner.ChooseCommand(session, active);
            if (_morale.Surrendering.Contains(active)) return CombatCommand.EndTurn();
            var budget = session.Encounter.Budget;
            bool move = budget.CanTake(ActionType.Move);
            bool doubled = !move && budget.CanTake(ActionType.Standard);
            if (!move && !doubled) return CombatCommand.EndTurn();
            var grid = session.Grid;
            var heroes = session.Combatants.Where(h => h.Side == Scenario.PartySide && CombatSession.IsUp(h) && grid.IsPlaced(h)).ToList();
            int Distance(GridPos p) => heroes.Count == 0 ? 99
                : heroes.Min(h => GridGeometry.PlainDistance(BattleGrid.SpaceAt(active, p), grid.SpaceOf(h)));
            var here = grid.PositionOf(active);
            var reach = Pathfinder.Reachable(grid, active, MoveMode.Walk);
            var best = reach.Values
                .Where(o => o.Check == null || o.Check.Legal)
                .OrderByDescending(o => Distance(o.Destination)).ThenBy(o => o.Risk).ThenBy(o => o.Cost)
                .FirstOrDefault();
            if (best == null || Distance(best.Destination) <= Distance(here))
            {
                if (budget.ActionsTaken == 0) _morale.Surrendering.Add(active);
                return CombatCommand.EndTurn();
            }
            return CombatCommand.Move(best.Path, MoveMode.Walk, doubled);
        }

        public void CommandRefused(CombatSession session, Combatant active, CombatCommand command, string reason)
        {
            if (!_morale.Fleeing.Contains(active)) _inner.CommandRefused(session, active, command, reason);
        }

        public bool UseTrigger(CombatSession session, TriggerOffer offer) =>
            !_morale.Fleeing.Contains(offer.Owner) && _inner.UseTrigger(session, offer);
        public bool TakeOpportunityAttack(CombatSession session, Combatant attacker, Combatant target) =>
            !_morale.Fleeing.Contains(attacker) && _inner.TakeOpportunityAttack(session, attacker, target);
        public bool ReturnFromDelay(CombatSession session, Combatant delayer) => _inner.ReturnFromDelay(session, delayer);
        public IReadOnlyList<GridPos> ForcedMovePath(Combatant user, Combatant target, ForcedMoveKind kind, int distance) =>
            _inner.ForcedMovePath(user, target, kind, distance);
        public IReadOnlyList<GridPos> ShiftPath(Combatant mover, int distance) => _inner.ShiftPath(mover, distance);
        public Combatant ChooseCreature(Combatant user, IReadOnlyList<Combatant> candidates) => _inner.ChooseCreature(user, candidates);
        public bool TakeOptional(Combatant user, EffectStep step) => _inner.TakeOptional(user, step);
        public IReadOnlyList<GridPos> ManeuverPath(Combatant mover, PowerDefinition power, IReadOnlyList<Combatant> targets, int distance, bool beforeAttack) =>
            _inner.ManeuverPath(mover, power, targets, distance, beforeAttack);
        public GridPos? TeleportDestination(Combatant mover, int distance, string why) => _inner.TeleportDestination(mover, distance, why);
        public bool UseFeature(Combatant user, string question) => _inner.UseFeature(user, question);
        public int ChooseOption(Combatant user, string question, IReadOnlyList<string> options) => _inner.ChooseOption(user, question, options);
        public GridPos? ChooseSquare(Combatant user, PowerDefinition power, IReadOnlyList<GridPos> squares, string question) =>
            _inner.ChooseSquare(user, power, squares, question);
    }
}
