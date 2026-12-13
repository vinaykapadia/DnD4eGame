using System.Collections.Generic;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §8 "Conditions (RC pp. 229–235)".
    /// </summary>
    public enum Condition
    {
        Blinded,
        Dazed,
        Deafened,
        Dominated,
        Dying,
        Grabbed,
        Helpless,
        Immobilized,
        Marked,
        Petrified,
        Prone,
        RemovedFromPlay,
        Restrained,
        Slowed,
        Stunned,
        Surprised,
        Unconscious,
        Weakened,
    }

    /// <summary>
    /// The set of conditions on a creature. Conditions have no degrees: adding one twice adds nothing.
    /// Some include others: dying and petrified include unconscious; unconscious includes helpless;
    /// grabbed includes immobilized. Queries expose the numeric effects; action and movement limits are
    /// exposed for the turn and grid systems to enforce.
    /// </summary>
    public sealed class ConditionSet
    {
        private readonly HashSet<Condition> _set = new HashSet<Condition>();

        public ConditionSet() { }

        public ConditionSet(IEnumerable<Condition> conditions)
        {
            foreach (var c in conditions) Add(c);
        }

        public void Add(Condition c)
        {
            if (!_set.Add(c)) return;
            switch (c)
            {
                case Condition.Dying:
                case Condition.Petrified:
                    Add(Condition.Unconscious);
                    break;
                case Condition.Unconscious:
                    Add(Condition.Helpless);
                    break;
                case Condition.Grabbed:
                    Add(Condition.Immobilized);
                    break;
            }
        }

        public bool Has(Condition c) => _set.Contains(c);
        public IEnumerable<Condition> All => _set;
        public int Count => _set.Count;

        /// <summary>Grants combat advantage to an attacker. Prone does so only against melee attacks.</summary>
        public bool GrantsCombatAdvantage(bool meleeAttack) =>
            Has(Condition.Blinded) || Has(Condition.Dazed) || Has(Condition.Dominated) || Has(Condition.Helpless)
            || Has(Condition.Restrained) || Has(Condition.Stunned) || Has(Condition.Surprised)
            || (meleeAttack && Has(Condition.Prone));

        /// <summary>Penalty to this creature's own attack rolls: prone −2, restrained −2,
        /// marked −2 if the attack doesn't include the marker.</summary>
        public int AttackRollModifier(bool attackIncludesMarker)
        {
            int m = 0;
            if (Has(Condition.Prone)) m -= 2;
            if (Has(Condition.Restrained)) m -= 2;
            if (Has(Condition.Marked) && !attackIncludesMarker) m -= 2;
            return m;
        }

        /// <summary>Modifier to all of this creature's defenses: unconscious −5;
        /// prone +2 against ranged attacks from nonadjacent attackers.</summary>
        public int DefenseModifier(bool rangedFromNonadjacent)
        {
            int m = 0;
            if (Has(Condition.Unconscious)) m -= 5;
            if (Has(Condition.Prone) && rangedFromNonadjacent) m += 2;
            return m;
        }

        /// <summary>Petrified: resist 20 to all damage.</summary>
        public int ResistAll => Has(Condition.Petrified) ? 20 : 0;

        public bool IsWeakened => Has(Condition.Weakened);

        /// <summary>Blinded and deafened: −10 Perception each.</summary>
        public int PerceptionModifier => (Has(Condition.Blinded) ? -10 : 0) + (Has(Condition.Deafened) ? -10 : 0);

        /// <summary>Stunned, surprised, unconscious (and conditions that include it) and removed from play take no actions.
        /// A dominated creature takes no voluntary actions.</summary>
        public bool CanTakeActions =>
            !(Has(Condition.Stunned) || Has(Condition.Surprised) || Has(Condition.Unconscious)
              || Has(Condition.RemovedFromPlay) || Has(Condition.Dominated));

        /// <summary>Dazed and dominated creatures take no immediate or opportunity actions.</summary>
        public bool CanTakeImmediateOrOpportunityActions =>
            CanTakeActions && !Has(Condition.Dazed);

        /// <summary>Dazed: only one standard, move or minor action on its turn (plus free actions).</summary>
        public bool LimitedToOneAction => Has(Condition.Dazed);

        public bool CanFlank =>
            !(Has(Condition.Blinded) || Has(Condition.Dazed) || Has(Condition.Dominated) || Has(Condition.Stunned)
              || Has(Condition.Surprised) || Has(Condition.Unconscious));

        public bool CanSee => !Has(Condition.Blinded);

        /// <summary>Can't move voluntarily except by teleporting (or crawling, if prone).</summary>
        public bool CanMoveNormally =>
            !(Has(Condition.Immobilized) || Has(Condition.Restrained) || Has(Condition.Prone));

        /// <summary>Restrained creatures can't even be force-moved.</summary>
        public bool CanBeForceMoved => !Has(Condition.Restrained);
    }
}
