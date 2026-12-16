using System;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>Ref: Docs/RulesCorpus/02_combat_and_conditions.md §2 "Action Types (RC pp. 194–197)".</summary>
    public enum ActionType
    {
        Standard,
        Move,
        Minor,
        Free,
        /// <summary>Immediate interrupt or reaction: once per round, only on another creature's turn.</summary>
        Immediate,
        /// <summary>Once per turn, only on another creature's turn.</summary>
        Opportunity,
    }

    /// <summary>
    /// The actions one creature has on its turn.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §2 "The Structure of a Turn (RC pp. 197–199)":
    /// one standard, one move, one minor; a move or minor can replace a standard, a minor can replace a move.
    /// Dazed and the surprise round allow one standard, move or minor action in total (02 §8; 02 §1 Surprise);
    /// an action point's extra action counts against that limit (Brief 03 §4 D3).
    /// Free actions: one free-action attack power per turn, no other limit (Brief 03 §4 D5).
    /// </summary>
    public sealed class ActionBudget
    {
        private int _standard = 1;
        private int _move = 1;
        private int _minor = 1;
        private bool _freeAttackUsed;
        private bool _onlyFree;

        public bool CanAct { get; }
        public bool SingleActionLimit { get; }
        public int ActionsTaken { get; private set; }

        public ActionBudget(ConditionSet conditions, bool surpriseRound)
        {
            if (conditions == null) throw new ArgumentNullException(nameof(conditions));
            CanAct = conditions.CanTakeActions;
            SingleActionLimit = conditions.LimitedToOneAction || surpriseRound;
        }

        public bool CanTake(ActionType type)
        {
            if (!CanAct) return false;
            if (type == ActionType.Free) return true;
            if (type == ActionType.Immediate || type == ActionType.Opportunity) return false; // not on your own turn
            if (_onlyFree) return false;
            if (SingleActionLimit && ActionsTaken >= 1) return false;
            return Slot(type) != SlotKind.None;
        }

        /// <summary>A move can be taken without giving up the standard action for it.</summary>
        public bool CanMoveAndStillAct => _move > 0 && CanTake(ActionType.Move) && CanTake(ActionType.Standard) && !SingleActionLimit;

        /// <summary>"Can't take standard actions" (shadow form): the standard action is gone, and nothing else can stand in for it.</summary>
        public void ForbidStandard() => _standard = 0;

        public bool TryTake(ActionType type)
        {
            if (!CanTake(type)) return false;
            if (type == ActionType.Free) return true;
            switch (Slot(type))
            {
                case SlotKind.Standard: _standard--; break;
                case SlotKind.Move: _move--; break;
                case SlotKind.Minor: _minor--; break;
            }
            ActionsTaken++;
            return true;
        }

        /// <summary>One free-action attack power per turn; free actions an enemy forces on you don't count.</summary>
        public bool TryFreeActionAttack(bool forcedByEnemy = false)
        {
            if (!CanAct) return false;
            if (forcedByEnemy) return true;
            if (_freeAttackUsed) return false;
            _freeAttackUsed = true;
            return true;
        }

        internal (int, int, int, int) Save() => (_standard, _move, _minor, ActionsTaken);
        internal void Restore((int s, int m, int n, int t) saved)
        {
            _standard = saved.s;
            _move = saved.m;
            _minor = saved.n;
            ActionsTaken = saved.t;
        }

        /// <summary>After a charge, no further actions this turn except free actions (02 §9 Charge).</summary>
        public void OnlyFreeActionsRemain() => _onlyFree = true;
        public bool OnlyFreeActions => _onlyFree;

        /// <summary>The extra action from an action point.</summary>
        public void AddExtraAction(ActionType type)
        {
            switch (type)
            {
                case ActionType.Standard: _standard++; break;
                case ActionType.Move: _move++; break;
                case ActionType.Minor: _minor++; break;
                default: throw new ArgumentException("An action point gives a standard, move or minor action.", nameof(type));
            }
        }

        private enum SlotKind { None, Standard, Move, Minor }

        // Use the smallest slot that fits, so the remaining slots allow the most substitutions.
        private SlotKind Slot(ActionType type)
        {
            switch (type)
            {
                case ActionType.Standard:
                    return _standard > 0 ? SlotKind.Standard : SlotKind.None;
                case ActionType.Move:
                    if (_move > 0) return SlotKind.Move;
                    return _standard > 0 ? SlotKind.Standard : SlotKind.None;
                case ActionType.Minor:
                    if (_minor > 0) return SlotKind.Minor;
                    if (_move > 0) return SlotKind.Move;
                    return _standard > 0 ? SlotKind.Standard : SlotKind.None;
                default:
                    return SlotKind.None;
            }
        }
    }

    /// <summary>
    /// Action points. Ref: Docs/RulesCorpus/02_combat_and_conditions.md §9 "Action Points (RC pp. 235–236)":
    /// spend as a free action on your own turn, never in a surprise round; adventurers once per encounter;
    /// monsters with several, once per round.
    /// </summary>
    public sealed class ActionPointPool
    {
        private bool _usedThisEncounter;
        /// <summary>An action point has been spent in this fight (act of desperation's requirement).</summary>
        public bool UsedThisEncounter => _usedThisEncounter;
        private int _roundLastUsed = -1;

        public bool IsAdventurer { get; }
        public int Count { get; set; }

        public ActionPointPool(bool isAdventurer, int count)
        {
            IsAdventurer = isAdventurer;
            Count = count;
        }

        public bool CanSpend(int round, bool surpriseRound)
        {
            if (Count <= 0 || surpriseRound) return false;
            if (IsAdventurer) return !_usedThisEncounter;
            return _roundLastUsed != round;
        }

        public bool TrySpend(int round, bool surpriseRound)
        {
            if (!CanSpend(round, surpriseRound)) return false;
            Count--;
            _usedThisEncounter = true;
            _roundLastUsed = round;
            return true;
        }

        public void NewEncounter()
        {
            _usedThisEncounter = false;
            _roundLastUsed = -1;
        }
    }
}
