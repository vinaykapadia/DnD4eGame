using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// What the sorcerer's Wild Magic does around an attack. Ref: Docs/RulesCorpus/04_character_creation_and_classes/03_classes_arcane/sorcerer.md
    /// "Wild Magic (PHB2 p. 137)": Chaos Burst and Unfettered Power. (Scales of the Dragon is in <c>FirstBloodied</c>.)
    /// </summary>
    public sealed partial class CombatSession
    {
        /// <summary>The turn in which each wild mage already used Chaos Burst's first attack roll.</summary>
        private readonly Dictionary<string, string> _chaosBurstTurn = new Dictionary<string, string>();

        private void SorcererAfterAttack(Combatant user, PowerOutcome outcome)
        {
            if (!outcome.Used || outcome.Power == null || outcome.Power.Attack == null || !IsUp(user)) return;
            // Draconic Spellfury (PHB2 p. 190): hitting an enemy with a sorcerer at-will attack power gives temporary hit points equal
            // to the Strength modifier. Wild Spellfury (PHB2 p. 193): each enemy adjacent to the sorcerer takes damage equal to the Dexterity modifier.
            if (outcome.Power.Owner == "sorcerer" && outcome.Power.Usage == PowerUsage.AtWill && outcome.Targets.Any(t => t.Hit && !t.Target.IsAllyOf(user)))
            {
                if (user.HasFeat("draconic-spellfury") && user.AbilityModifier(Ability.Strength) > 0)
                {
                    user.HitPoints.GainTemporary(user.AbilityModifier(Ability.Strength));
                    Say($"{user.Id} gains {user.AbilityModifier(Ability.Strength)} temporary hit points (Draconic Spellfury).");
                }
                if (user.HasFeat("wild-spellfury") && user.AbilityModifier(Ability.Dexterity) > 0 && Grid.IsPlaced(user))
                    foreach (var foe in Placed(x => !x.IsAllyOf(user) && IsUp(x) && GridGeometry.Adjacent(Grid.SpaceOf(user), Grid.SpaceOf(x))).ToList())
                        Harm(foe, user.AbilityModifier(Ability.Dexterity), DamageTypes.None, "Wild Spellfury");
            }
            if (!user.Has(ClassFeature.WildMagic)) return;
            var rolled = outcome.Targets.Where(t => t.Roll != null).ToList();
            if (rolled.Count == 0) return;
            // Chaos Burst: "your first attack roll during each of your turns determines a benefit for that round. Even: +1 AC until the
            // start of your next turn. Odd: you make a saving throw."
            var turnId = Encounter.Active?.Id;
            if (user == Encounter.Active && !(_chaosBurstTurn.TryGetValue(user.Id, out var done) && done == turnId + ":" + Encounter.Round))
            {
                _chaosBurstTurn[user.Id] = turnId + ":" + Encounter.Round;
                if (rolled[0].Roll.Value.Natural % 2 == 0)
                {
                    user.AddEffect(new Effect("Chaos Burst", user.Id, DurationKind.StartOfNextTurn)
                        { DefenseModifier = 1, DefenseOnly = DefenseKind.AC, Beneficial = true }, turnId);
                    Say($"{user.Id} gains +1 AC until the start of their next turn (Chaos Burst).");
                }
                else if (ClassFeatures.WorstSaveEndsEffect(user) is Effect still)
                {
                    var log = new TurnLog();
                    TurnBoundaries.MakeSavingThrow(user, still, Dice.RollD20(_random), log, endOfTurn: false);
                    foreach (var line in log.Lines) Say($"Chaos Burst: {line}");
                }
            }
            if (!outcome.Power.HasKeyword("Arcane")) return;
            // Unfettered Power: "on a natural 20 on an arcane power's attack roll, you slide the target 1 square and knock it prone
            // after applying other effects. On a natural 1, you must push each creature within 5 squares of you 1 square."
            foreach (var t in rolled.Where(t => t.Roll.Value.Natural == 20 && IsUp(t.Target) && Grid.IsPlaced(t.Target)))
            {
                if (t.Target.CanBeForceMoved) ForceStep(user, t.Target, ForcedMoveKind.Slide, "Unfettered Power");
                t.Target.SetProne(true);
                Say($"{t.Target.Id} is knocked prone (Unfettered Power).");
            }
            if (rolled.Any(t => t.Roll.Value.Natural == 1) && Grid.IsPlaced(user))
                foreach (var near in Placed(x => x != user && x.CanBeForceMoved && IsUp(x) && Squares(user, x) <= 5).ToList())
                    ForceStep(user, near, ForcedMoveKind.Push, "Unfettered Power");
        }

        /// <summary>Moves a creature 1 square by the user's slide or push, along the path the player picks.</summary>
        private void ForceStep(Combatant user, Combatant who, ForcedMoveKind kind, string source)
        {
            var dec = DecisionsFor(user);
            var path = dec.ForcedMovePath(user, who, kind, 1) ?? new List<GridPos>();
            var check = ForcedMovement.Validate(Grid, who, kind, Grid.SpaceOf(user), 1, path);
            if (path.Count == 0 || !check.Legal) return;
            Say($"{user.Id} {(kind == ForcedMoveKind.Slide ? "slides" : "pushes")} {who.Id} to {ForcedMovement.Apply(Grid, who, check, path, _random)} ({source}).");
        }
    }
}
