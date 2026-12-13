using System;
using System.Collections.Generic;

namespace DnD4e.Core.Rules
{
    /// <summary>
    /// Bonus types. Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Bonuses and Penalties (RC pp. 27–28)".
    /// </summary>
    public enum BonusType
    {
        Untyped = 0,
        Armor,
        Enhancement,
        Feat,
        Item,
        Power,
        Proficiency,
        Racial,
        Shield,
    }

    /// <summary>
    /// One bonus (positive) or penalty (negative). <see cref="Source"/> names the game element it comes from
    /// (a power, feat, condition...), used for the same-element rules. Penalties have no type, so
    /// <see cref="Type"/> is ignored when <see cref="Value"/> is negative.
    /// </summary>
    public readonly struct Modifier
    {
        public int Value { get; }
        public BonusType Type { get; }
        public string Source { get; }

        public Modifier(int value, BonusType type = BonusType.Untyped, string source = null)
        {
            Value = value;
            Type = type;
            Source = source;
        }

        public static Modifier Penalty(int amount, string source = null) =>
            new Modifier(-Math.Abs(amount), BonusType.Untyped, source);

        public override string ToString()
        {
            string sign = Value >= 0 ? "+" : "";
            string type = Value > 0 && Type != BonusType.Untyped ? $" {Type.ToString().ToLowerInvariant()}" : "";
            string src = string.IsNullOrEmpty(Source) ? "" : $" ({Source})";
            return $"{sign}{Value}{type}{src}";
        }
    }

    /// <summary>
    /// A collection of bonuses and penalties that applies the stacking rules
    /// (Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Bonuses and Penalties (RC pp. 27–28)"):
    /// - typed bonuses don't stack with the same type: only the highest of each type applies;
    /// - untyped bonuses stack, except two from the same named game element (only the highest applies);
    /// - penalties add together, except penalties from the same named game element (only the worst applies);
    /// - bonuses and penalties offset each other.
    /// A modifier with no source is treated as its own distinct element.
    /// </summary>
    public sealed class ModifierSet
    {
        private readonly List<Modifier> _modifiers = new List<Modifier>();

        public IReadOnlyList<Modifier> All => _modifiers;

        public ModifierSet Add(Modifier modifier)
        {
            _modifiers.Add(modifier);
            return this;
        }

        public ModifierSet Add(int value, BonusType type = BonusType.Untyped, string source = null) =>
            Add(new Modifier(value, type, source));

        public ModifierSet AddRange(IEnumerable<Modifier> modifiers)
        {
            if (modifiers == null) throw new ArgumentNullException(nameof(modifiers));
            foreach (var m in modifiers) _modifiers.Add(m);
            return this;
        }

        /// <summary>Net value after the stacking rules.</summary>
        public int Total => TotalBonus + TotalPenalty;

        /// <summary>Sum of the bonuses that apply (0 or more).</summary>
        public int TotalBonus
        {
            get
            {
                var bestByType = new Dictionary<BonusType, int>();
                var bestUntypedBySource = new Dictionary<string, int>();
                int anonymousUntyped = 0;

                foreach (var m in _modifiers)
                {
                    if (m.Value <= 0) continue;
                    if (m.Type != BonusType.Untyped)
                    {
                        if (!bestByType.TryGetValue(m.Type, out int cur) || m.Value > cur)
                            bestByType[m.Type] = m.Value;
                    }
                    else if (string.IsNullOrEmpty(m.Source))
                    {
                        anonymousUntyped += m.Value;
                    }
                    else if (!bestUntypedBySource.TryGetValue(m.Source, out int cur) || m.Value > cur)
                    {
                        bestUntypedBySource[m.Source] = m.Value;
                    }
                }

                int sum = anonymousUntyped;
                foreach (var v in bestByType.Values) sum += v;
                foreach (var v in bestUntypedBySource.Values) sum += v;
                return sum;
            }
        }

        /// <summary>Sum of the penalties that apply (0 or less).</summary>
        public int TotalPenalty
        {
            get
            {
                var worstBySource = new Dictionary<string, int>();
                int anonymous = 0;
                foreach (var m in _modifiers)
                {
                    if (m.Value >= 0) continue;
                    if (string.IsNullOrEmpty(m.Source))
                        anonymous += m.Value;
                    else if (!worstBySource.TryGetValue(m.Source, out int cur) || m.Value < cur)
                        worstBySource[m.Source] = m.Value;
                }
                int sum = anonymous;
                foreach (var v in worstBySource.Values) sum += v;
                return sum;
            }
        }
    }
}
