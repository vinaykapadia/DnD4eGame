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
        }

        private readonly Dictionary<string, State> _powers = new Dictionary<string, State>();

        public void Register(string powerId, PowerUsage usage, params int[] rechargeOn)
        {
            if (string.IsNullOrEmpty(powerId)) throw new ArgumentException("Power id required.", nameof(powerId));
            if (usage == PowerUsage.RechargeDice && (rechargeOn == null || rechargeOn.Length == 0))
                throw new ArgumentException("A recharge power needs its die results.", nameof(rechargeOn));
            if (rechargeOn != null && rechargeOn.Any(r => r < 1 || r > 6))
                throw new ArgumentOutOfRangeException(nameof(rechargeOn), "Recharge results are 1–6.");
            _powers[powerId] = new State { Usage = usage, RechargeOn = rechargeOn ?? new int[0] };
        }

        public bool IsAvailable(string powerId) => Get(powerId).Expended == false;

        /// <summary>Marks the power used. At-will powers are never expended.</summary>
        public bool TryUse(string powerId)
        {
            var s = Get(powerId);
            if (s.Expended) return false;
            if (s.Usage != PowerUsage.AtWill) s.Expended = true;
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
            foreach (var s in _powers.Values)
                if (s.Usage != PowerUsage.Daily) s.Expended = false;
        }

        /// <summary>Everything returns after an extended rest.</summary>
        public void ExtendedRest()
        {
            foreach (var s in _powers.Values) s.Expended = false;
        }

        private State Get(string powerId)
        {
            if (!_powers.TryGetValue(powerId, out var s))
                throw new KeyNotFoundException($"Unknown power '{powerId}'.");
            return s;
        }
    }
}
