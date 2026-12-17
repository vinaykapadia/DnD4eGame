using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>Ref: Docs/RulesCorpus/02_combat_and_conditions.md §5 "Usage Types (RC pp. 90–91)".</summary>
    public enum PowerUsage
    {
        AtWill,
        Encounter,
        Daily,
        /// <summary>Recharges on listed d6 results at the start of the owner's turn, and after a short rest.</summary>
        RechargeDice,
        /// <summary>Recharges in a stated circumstance (call <see cref="PowerUsageTracker.Recharge"/>), and after a short rest.</summary>
        RechargeCondition,
    }

    /// <summary>Which of a creature's powers are available.</summary>
    public sealed class PowerUsageTracker
    {
        private sealed class State
        {
            public PowerUsage Usage;
            public int[] RechargeOn;
            public bool Expended;
            public int UsesPerEncounter;
            public int UsedThisEncounter;
            public int UsesPerDay;
            public int UsedToday;
            public bool OncePerRound;
            public bool UsedThisRound;
            public bool OncePerTurn;
            public bool UsedThisTurn;
            /// <summary>Powers sharing a group (Channel Divinity) allow one use of the group per encounter.</summary>
            public string Group;
        }

        private readonly Dictionary<string, State> _powers = new Dictionary<string, State>();
        private readonly HashSet<string> _groupsUsed = new HashSet<string>();

        /// <summary>"Only once per turn" (divine challenge).</summary>
        public void SetOncePerTurn(string powerId) => Get(powerId).OncePerTurn = true;

        /// <summary>One use per encounter across every power of the group (Channel Divinity).</summary>
        public void SetGroup(string powerId, string group) => Get(powerId).Group = group;

        /// <summary>A new turn begins (anyone's): once-per-turn powers can be used again.</summary>
        public void NewTurn()
        {
            foreach (var s in _powers.Values) s.UsedThisTurn = false;
        }

        /// <summary>The powers used this turn (to put back when a paused turn resumes, Brief 09 §6).</summary>
        public HashSet<string> UsedThisTurnIds() => new HashSet<string>(_powers.Where(kv => kv.Value.UsedThisTurn).Select(kv => kv.Key));

        public void SetUsedThisTurn(HashSet<string> ids)
        {
            foreach (var kv in _powers) kv.Value.UsedThisTurn = ids.Contains(kv.Key);
        }

        public void Register(string powerId, PowerUsage usage, params int[] rechargeOn)
        {
            if (string.IsNullOrEmpty(powerId)) throw new ArgumentException("Power id required.", nameof(powerId));
            if (usage == PowerUsage.RechargeDice && (rechargeOn == null || rechargeOn.Length == 0))
                throw new ArgumentException("A recharge power needs its die results.", nameof(rechargeOn));
            if (rechargeOn != null && rechargeOn.Any(r => r < 1 || r > 6))
                throw new ArgumentOutOfRangeException(nameof(rechargeOn), "Recharge results are 1–6.");
            _powers[powerId] = new State { Usage = usage, RechargeOn = rechargeOn ?? new int[0] };
        }

        /// <summary>
        /// Limits a power to N uses per encounter ("At-Will (3/encounter)" in a stat block, Brief 05). The count
        /// returns after a short or extended rest.
        /// </summary>
        public void SetUsesPerEncounter(string powerId, int uses)
        {
            if (uses < 0) throw new ArgumentOutOfRangeException(nameof(uses));
            Get(powerId).UsesPerEncounter = uses;
        }

        /// <summary>"You can use this power twice per day" (rage strike); the count returns after an extended rest.</summary>
        public void SetUsesPerDay(string powerId, int uses) => Get(powerId).UsesPerDay = uses;

        /// <summary>"Only once per round" (healing word, inspiring word).</summary>
        public void SetOncePerRound(string powerId) => Get(powerId).OncePerRound = true;

        /// <summary>A new round begins: once-per-round powers can be used again.</summary>
        public void NewRound()
        {
            foreach (var s in _powers.Values) s.UsedThisRound = false;
        }

        public bool IsRegistered(string powerId) => _powers.ContainsKey(powerId);

        public bool IsAvailable(string powerId)
        {
            var s = Get(powerId);
            return !s.Expended && (s.UsesPerDay == 0 || s.UsedToday < s.UsesPerDay) && (s.UsesPerEncounter == 0 || s.UsedThisEncounter < s.UsesPerEncounter) && !(s.OncePerRound && s.UsedThisRound)
                   && !(s.OncePerTurn && s.UsedThisTurn) && !(s.Group != null && _groupsUsed.Contains(s.Group));
        }

        public int UsesLeftThisEncounter(string powerId)
        {
            var s = Get(powerId);
            return s.UsesPerEncounter == 0 ? int.MaxValue : Math.Max(0, s.UsesPerEncounter - s.UsedThisEncounter);
        }

        /// <summary>Marks the power used. At-will powers are never expended (but count against a per-encounter limit).</summary>
        public bool TryUse(string powerId)
        {
            var s = Get(powerId);
            if (!IsAvailable(powerId)) return false;
            // An encounter power with a use count ("twice per encounter") is limited by the count instead.
            if (s.Usage != PowerUsage.AtWill && !(s.Usage == PowerUsage.Encounter && s.UsesPerEncounter > 0)) s.Expended = true;
            s.UsedThisEncounter++;
            s.UsedToday++;
            s.UsedThisRound = true;
            s.UsedThisTurn = true;
            if (s.Group != null) _groupsUsed.Add(s.Group);
            return true;
        }

        /// <summary>At the start of the owner's turn: roll a d6 for each expended dice-recharge power.
        /// Returns the powers regained. Ref: 02 §5; 03 §5 (MV pp. 8–9).</summary>
        public IReadOnlyList<string> RollRecharges(IRandomProvider random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var regained = new List<string>();
            foreach (var kv in _powers)
            {
                var s = kv.Value;
                if (s.Usage != PowerUsage.RechargeDice || !s.Expended) continue;
                int roll = random.NextInclusive(1, 6);
                if (Array.IndexOf(s.RechargeOn, roll) >= 0)
                {
                    s.Expended = false;
                    regained.Add(kv.Key);
                }
            }
            return regained;
        }

        /// <summary>Recharge in a stated circumstance (for example when first bloodied).</summary>
        public void Recharge(string powerId) => Get(powerId).Expended = false;

        /// <summary>Encounter and recharge powers return after a short rest.</summary>
        public void ShortRest()
        {
            _groupsUsed.Clear();
            foreach (var s in _powers.Values)
            {
                if (s.Usage != PowerUsage.Daily) s.Expended = false;
                s.UsedThisEncounter = 0;
                s.UsedThisRound = false;
            }
        }

        /// <summary>Everything returns after an extended rest.</summary>
        public void ExtendedRest()
        {
            _groupsUsed.Clear();
            foreach (var s in _powers.Values)
            {
                s.Expended = false;
                s.UsedThisEncounter = 0;
                s.UsedToday = 0;
            }
        }

        /// <summary>What a saved game keeps of each registered power: whether it is spent and how often it was used this encounter.</summary>
        internal List<(string Id, bool Expended, int UsedThisEncounter)> SaveStates() =>
            _powers.Select(kv => (kv.Key, kv.Value.Expended, kv.Value.UsedThisEncounter)).ToList();

        internal List<string> SaveGroupsUsed() => _groupsUsed.ToList();

        /// <summary>Puts back a saved power state. A power that is no longer registered (the content changed) is skipped.</summary>
        internal void RestoreState(string powerId, bool expended, int usedThisEncounter)
        {
            if (!_powers.TryGetValue(powerId, out var s)) return;
            s.Expended = expended;
            s.UsedThisEncounter = Math.Max(0, usedThisEncounter);
        }

        internal void RestoreGroupsUsed(IEnumerable<string> groups)
        {
            _groupsUsed.Clear();
            foreach (var g in groups) _groupsUsed.Add(g);
        }

        private State Get(string powerId)
        {
            if (!_powers.TryGetValue(powerId, out var s))
                throw new KeyNotFoundException($"Unknown power '{powerId}'.");
            return s;
        }
    }
}
