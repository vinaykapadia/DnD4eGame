using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>One initiative result, for the combat log.</summary>
    public readonly struct InitiativeRoll
    {
        public string GroupKey { get; }
        public int Natural { get; }
        public int Modifier { get; }
        public int Total => Natural + Modifier;

        public InitiativeRoll(string groupKey, int natural, int modifier)
        {
            GroupKey = groupKey;
            Natural = natural;
            Modifier = modifier;
        }
    }

    /// <summary>
    /// Initiative order, rounds and the surprise round.
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §1 "Initiative (RC pp. 192–193)", "Monster Initiative (DMG p. 38)",
    /// "Surprise (RC p. 191)"; §9 "Delay", "Ready an Action".
    /// Ties: higher Dexterity score, then d20 roll-offs until broken (Brief 03 §4 D1, user house rule).
    /// One roll per monster group (D2). Consecutive allies choose their order (D1).
    /// </summary>
    public sealed class InitiativeTracker
    {
        private sealed class Slot
        {
            public Combatant Combatant;
            public int Total;
            public bool Delaying;
            public int DelayRound;
            public bool ResumingFromDelay;
        }

        private readonly List<Slot> _order = new List<Slot>();
        private readonly HashSet<Combatant> _surprised = new HashSet<Combatant>();
        private readonly List<InitiativeRoll> _rolls = new List<InitiativeRoll>();
        private int _index;
        private Combatant _current;

        /// <summary>0 during the surprise round; rounds of normal play start at 1.</summary>
        public int Round { get; private set; }
        public bool InSurpriseRound { get; private set; }
        public Combatant Current => _current;
        public IReadOnlyList<InitiativeRoll> Rolls => _rolls;
        public IReadOnlyList<Combatant> Order => _order.Select(s => s.Combatant).ToList();

        public int InitiativeOf(Combatant c) => Find(c).Total;

        /// <summary>
        /// A bonus to a creature's initiative result after it was rolled (battle awareness): the creature moves up the order to
        /// where its new result puts it, behind creatures with the same result. Only before the first turn.
        /// </summary>
        public void Adjust(Combatant c, int bonus)
        {
            var slot = Find(c);
            _order.Remove(slot);
            slot.Total += bonus;
            int at = _order.FindIndex(s => s.Total < slot.Total);
            _order.Insert(at < 0 ? _order.Count : at, slot);
        }
        public bool IsDelaying(Combatant c) => Find(c).Delaying;

        /// <summary>Rolls initiative once for the encounter. Creatures in <paramref name="surprised"/> sit out the surprise round;
        /// if any creature is surprised, a surprise round comes first.</summary>
        public void Roll(IEnumerable<Combatant> combatants, IRandomProvider random, IEnumerable<Combatant> surprised = null)
        {
            if (combatants == null) throw new ArgumentNullException(nameof(combatants));
            if (random == null) throw new ArgumentNullException(nameof(random));
            _order.Clear();
            _rolls.Clear();
            _surprised.Clear();

            var groups = combatants
                .GroupBy(c => c.GroupKey ?? "#" + c.Id)
                .Select(g =>
                {
                    var members = g.ToList();
                    var first = members[0];
                    int natural = Dice.RollD20(random);
                    if (first.Has(Content.ClassFeature.Foresight) || first.HasFeat("danger-sense")) natural = Math.Max(natural, Dice.RollD20(random));
                    var roll = new InitiativeRoll(g.Key, natural, first.InitiativeModifier - first.DeathPenalty);
                    _rolls.Add(roll);
                    return new RolledGroup { Members = members, Total = roll.Total, Dexterity = first.DexterityScore };
                })
                .ToList();

            foreach (var g in Rank(groups, random))
            foreach (var m in g.Members)
                _order.Add(new Slot { Combatant = m, Total = g.Total });

            if (surprised != null)
                foreach (var s in surprised) _surprised.Add(s);
            InSurpriseRound = _surprised.Count > 0 && _order.Any(s => !_surprised.Contains(s.Combatant));
            Round = InSurpriseRound ? 0 : 1;
            _index = 0;
            _current = null;
        }

        private sealed class RolledGroup
        {
            public List<Combatant> Members;
            public int Total;
            public int Dexterity;
        }

        private static List<RolledGroup> Rank(List<RolledGroup> groups, IRandomProvider random)
        {
            var result = new List<RolledGroup>();
            foreach (var bucket in groups.GroupBy(g => (g.Total, g.Dexterity))
                         .OrderByDescending(b => b.Key.Total).ThenByDescending(b => b.Key.Dexterity))
                result.AddRange(RollOff(bucket.ToList(), random));
            return result;
        }

        // Tied groups each roll a d20; highest first; reroll among any still tied.
        private static IEnumerable<RolledGroup> RollOff(List<RolledGroup> tied, IRandomProvider random)
        {
            if (tied.Count == 1) return tied;
            var rolled = tied.Select(g => (group: g, roll: Dice.RollD20(random))).ToList();
            var ordered = new List<RolledGroup>();
            foreach (var sub in rolled.GroupBy(x => x.roll).OrderByDescending(x => x.Key))
                ordered.AddRange(RollOff(sub.Select(x => x.group).ToList(), random));
            return ordered;
        }

        /// <summary>
        /// Who may take the next turn: the next creature in the order plus any allies directly after it
        /// (Brief 03 §4 D1). Dead creatures, delaying creatures and, in the surprise round, surprised creatures are passed over.
        /// </summary>
        public IReadOnlyList<Combatant> CandidatesForNextTurn()
        {
            if (_current != null) throw new InvalidOperationException("A turn is in progress.");
            AdvanceToActable();
            var list = new List<Combatant>();
            if (_index >= _order.Count) return list;
            var first = _order[_index].Combatant;
            list.Add(first);
            for (int i = _index + 1; i < _order.Count; i++)
            {
                var s = _order[i];
                if (!Actable(s)) continue;
                if (!s.Combatant.IsAllyOf(first) || s.ResumingFromDelay) break;
                list.Add(s.Combatant);
            }
            return list;
        }

        /// <summary>
        /// While a turn is in progress: the creature acting and the allies right after it who haven't finished their turns
        /// this round, its own included (Brief 09 §6: heroes next in line together can switch back and forth).
        /// </summary>
        public IReadOnlyList<Combatant> CurrentGroup()
        {
            var list = new List<Combatant>();
            if (_current == null || _index >= _order.Count) return list;
            var first = _order[_index].Combatant;
            list.Add(first);
            for (int i = _index + 1; i < _order.Count; i++)
            {
                var s = _order[i];
                if (!Actable(s)) continue;
                if (!s.Combatant.IsAllyOf(first) || s.ResumingFromDelay) break;
                list.Add(s.Combatant);
            }
            return list;
        }

        /// <summary>
        /// The current creature stops partway through its turn so an ally next to it in the order can act (Brief 09 §6).
        /// Its slot stays where it is; it picks the turn up again through <see cref="BeginTurn"/>.
        /// </summary>
        public void Pause()
        {
            if (_current == null) throw new InvalidOperationException("No turn in progress.");
            _current = null;
        }

        /// <summary>Starts the next turn. Returns whether the turn resumes a delayed turn (its start of turn already happened).</summary>
        public bool BeginTurn(Combatant chosen = null)
        {
            var candidates = CandidatesForNextTurn();
            if (candidates.Count == 0) throw new InvalidOperationException("No creature can act.");
            var c = chosen ?? candidates[0];
            if (!candidates.Contains(c)) throw new InvalidOperationException($"{c.Id} can't take the next turn.");

            var slot = Find(c);
            int pos = _order.IndexOf(slot);
            if (pos != _index)
            {
                _order.RemoveAt(pos);
                _order.Insert(_index, slot);
            }
            _current = c;
            bool resuming = slot.ResumingFromDelay;
            slot.ResumingFromDelay = false;
            return resuming;
        }

        /// <summary>Ends the current turn. Returns true if a new round started (and the surprise round, if any, ended).</summary>
        public bool EndTurn()
        {
            if (_current == null) throw new InvalidOperationException("No turn in progress.");
            int round = Round;
            _current = null;
            _index++;
            AdvanceToActable();
            return Round != round;
        }

        /// <summary>The current creature delays: its slot stays put but is passed over (02 §9 Delay).</summary>
        public bool Delay()
        {
            if (_current == null) throw new InvalidOperationException("No turn in progress.");
            var slot = Find(_current);
            slot.Delaying = true;
            slot.DelayRound = Round;
            return EndTurn();
        }

        /// <summary>A delaying creature steps back in after a turn finishes: it acts next, and this is its new initiative.</summary>
        public void ReturnFromDelay(Combatant c)
        {
            if (_current != null) throw new InvalidOperationException("Return only between turns.");
            var slot = Find(c);
            if (!slot.Delaying) throw new InvalidOperationException($"{c.Id} isn't delaying.");
            int pos = _order.IndexOf(slot);
            _order.RemoveAt(pos);
            if (pos < _index) _index--;
            int insertAt = Math.Min(_index, _order.Count);
            slot.Total = insertAt > 0 ? _order[insertAt - 1].Total : slot.Total;
            _order.Insert(insertAt, slot);
            slot.Delaying = false;
            slot.ResumingFromDelay = true;
        }

        /// <summary>After a readied action: the readier's initiative moves to just before the triggering creature (02 §9 Ready an Action).</summary>
        public void MoveBefore(Combatant mover, Combatant trigger)
        {
            if (mover == trigger) return;
            var slot = Find(mover);
            var triggerSlot = Find(trigger);
            var anchor = _current;
            int nextPos = _index;
            Slot nextSlot = _current == null && _index < _order.Count ? _order[_index] : null;

            _order.Remove(slot);
            int at = _order.IndexOf(triggerSlot);
            _order.Insert(at, slot);
            slot.Total = triggerSlot.Total;

            if (anchor != null) _index = _order.IndexOf(Find(anchor));
            else if (nextSlot != null) _index = _order.IndexOf(nextSlot);
            else _index = Math.Min(nextPos, _order.Count);
        }

        /// <summary>
        /// Creatures that join a fight already under way (Brief 11 E7): one roll per kind, as at the start
        /// (02 §1 Initiative), placed by their totals among the creatures that haven't acted yet this round. Call it
        /// between turns.
        /// </summary>
        public void Join(IEnumerable<Combatant> newcomers, IRandomProvider random)
        {
            if (_current != null) throw new InvalidOperationException("Join only between turns.");
            var groups = newcomers.GroupBy(c => c.GroupKey ?? "#" + c.Id).Select(g =>
            {
                var members = g.ToList();
                int natural = Dice.RollD20(random);
                var roll = new InitiativeRoll(g.Key, natural, members[0].InitiativeModifier - members[0].DeathPenalty);
                _rolls.Add(roll);
                return new RolledGroup { Members = members, Total = roll.Total, Dexterity = members[0].DexterityScore };
            }).ToList();
            foreach (var g in Rank(groups, random))
            {
                int at = _order.Count;
                for (int i = _index; i < _order.Count; i++)
                    if (_order[i].Total < g.Total) { at = i; break; }
                foreach (var m in g.Members) _order.Insert(at++, new Slot { Combatant = m, Total = g.Total });
            }
        }

        /// <summary>A creature leaves the fight (it fled or surrendered, Brief 11 E8). Call it between turns.</summary>
        public void Remove(Combatant c)
        {
            if (_current == c) throw new InvalidOperationException("A creature leaves only between turns.");
            var slot = _order.FirstOrDefault(x => x.Combatant == c);
            if (slot == null) return;
            int pos = _order.IndexOf(slot);
            _order.RemoveAt(pos);
            if (pos < _index) _index--;
            _surprised.Remove(c);
        }

        public bool IsSurprised(Combatant c) => InSurpriseRound && _surprised.Contains(c);

        private bool Actable(Slot s) =>
            !s.Delaying && !s.Combatant.HitPoints.IsDead && !(InSurpriseRound && _surprised.Contains(s.Combatant));

        private void AdvanceToActable()
        {
            int guard = 0;
            while (true)
            {
                while (_index < _order.Count)
                {
                    var s = _order[_index];
                    // A creature still delaying when its original count comes round loses the delayed turn
                    // and takes this turn at its old initiative.
                    if (s.Delaying && s.DelayRound < Round)
                    {
                        s.Delaying = false;
                        break;
                    }
                    if (Actable(s)) break;
                    _index++;
                }
                if (_index < _order.Count) return;
                if (!WrapIfRoundOver() || ++guard > 2) return;
            }
        }

        private bool WrapIfRoundOver()
        {
            if (_index < _order.Count) return false;
            _index = 0;
            Round++;
            if (InSurpriseRound)
            {
                InSurpriseRound = false;
                _surprised.Clear();
            }
            return true;
        }

        private Slot Find(Combatant c)
        {
            var s = _order.FirstOrDefault(x => x.Combatant == c);
            if (s == null) throw new InvalidOperationException($"{c?.Id} isn't in the initiative order.");
            return s;
        }
    }
}
