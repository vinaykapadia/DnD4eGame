using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// What the epic tier's powers do between and after powers (levels 21-30): creatures removed from play, damage taken on
    /// another's behalf or by the attacker itself, and follow-up attacks. Each power's text is in Assets/Content/powers.
    /// </summary>
    public sealed partial class CombatSession
    {
        private static bool Banished(Combatant c) => c.Effects.Any(e => e.Banished);

        /// <summary>At the start of a creature's turn: one removed until its own turn comes back and strikes the nearest creature.</summary>
        private void BanishedTurnStarts(Combatant c)
        {
            var e = c.Effects.FirstOrDefault(x => x.Banished && x.ReturnsOnOwnTurn);
            if (e == null) return;
            ReturnFromBanishment(c, e);
            if (!Grid.IsPlaced(c) || !IsUp(c) || c.MeleeBasicAttack == null) return;
            var nearest = Combatants.Where(o => o != c && IsUp(o) && Grid.IsPlaced(o) && PowerResolver.CheckUse(Grid, c, c.MeleeBasicAttack, new[] { o }) == null)
                .OrderBy(o => Targeting.Range(Grid, Grid.SpaceOf(c), Grid.SpaceOf(o))).ThenBy(o => o.Id, StringComparer.Ordinal).FirstOrDefault();
            if (nearest == null) return;
            Say($"{c.Id} lashes out at the nearest creature.");
            Report(c, PowerResolver.Resolve(Grid, c, c.MeleeBasicAttack, new[] { nearest }, _random, DecisionsFor(c), c.Id,
                new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
        }

        /// <summary>At the end of a creature's turn: its maze checks, and the returns it was holding off (hurl through hell).</summary>
        private void BanishedTurnEnds(Combatant c)
        {
            RadianceTurnEnds(c);
            var maze = c.Effects.FirstOrDefault(x => x.Banished && x.MazeDc > 0);
            if (maze != null)
            {
                int roll = Dice.RollD20(_random) + c.AbilityModifier(Ability.Intelligence) + c.Level / 2 + maze.MazeBonus;
                bool out_ = roll >= maze.MazeDc;
                Say($"{c.Id} makes an Intelligence check to leave the maze: {roll} against {maze.MazeDc}, {(out_ ? "success" : "failure")}.");
                if (out_) ReturnFromBanishment(c, maze);
                else maze.MazeBonus += 5;
            }
            foreach (var held in Combatants.ToList())
                foreach (var e in held.Effects.Where(x => x.Banished && x.BanishTurns > 0 && x.SourceId == c.Id).ToList())
                    if (--e.BanishTurns == 0) ReturnFromBanishment(held, e);
        }

        /// <summary>The creature reappears in the space it left or the nearest unoccupied one.</summary>
        private void ReturnFromBanishment(Combatant c, Effect e)
        {
            c.RemoveEffect(e);
            if (Grid.IsPlaced(c)) return;
            GridPos? spot = null;
            int best = int.MaxValue;
            for (int x = 0; x < Grid.Width; x++)
                for (int y = 0; y < Grid.Height; y++)
                {
                    var pos = new GridPos(x, y);
                    var space = BattleGrid.SpaceAt(c, pos);
                    if (!Grid.InBounds(space) || Grid.AnyBlocking(space) || Grid.OccupantsOf(space, c).Any()) continue;
                    int d = Math.Max(Math.Abs(x - e.BanishOrigin.X), Math.Abs(y - e.BanishOrigin.Y));
                    if (d < best) { best = d; spot = pos; }
                }
            if (spot == null) return;
            Grid.Place(c, spot.Value);
            Say($"{c.Id} returns to play.");
            if (!e.ReturnsProneStunned) return;
            c.SetProne(true);
            c.AddEffect(new Effect("stunned (returned)", e.SourceId, DurationKind.SaveEnds).With(Condition.Stunned), e.SourceId);
            Say($"{c.Id} is prone and stunned (save ends).");
        }

        private void DestinyTurnStarts(Combatant c)
        {
            if (!c.Feature.ActionNextTurn || Encounter.Budget == null || !IsUp(c)) return;
            c.Feature.ActionNextTurn = false;
            Encounter.Budget.AddExtraAction(ActionType.Standard);
            Say($"{c.Id} gains an extra action (Eternal Action).");
        }

        /// <summary>What an epic destiny does once a power is over.</summary>
        private void DestinyAfterPower(Combatant user, PowerOutcome outcome)
        {
            var power = outcome.Power;
            if (power == null || !IsUp(user)) return;
            bool attack = power.Kind == PowerKind.Attack;
            bool limited = power.Usage == PowerUsage.Encounter || power.Usage == PowerUsage.Daily;
            // Trickster's Control: 18 or higher on the first attack roll keeps the power.
            var first = outcome.Targets.FirstOrDefault(t => t.Roll != null);
            if (user.Has(ClassFeature.TrickstersControl) && attack && limited && first != null && first.Roll.Value.Natural >= 18
                && user.Powers.IsRegistered(power.Id) && !user.Powers.IsAvailable(power.Id))
            {
                user.Powers.Recharge(power.Id);
                Say($"{user.Id} keeps {power.Name} (Trickster's Control).");
            }
            // Spell Recall: one daily spell a day can be used twice.
            if (DestinyFeatures.Ready(user, DestinyFeatures.SpellRecall) && power.Usage == PowerUsage.Daily && power.Owner == "wizard" && power.Level >= 1
                && user.Powers.IsRegistered(power.Id) && !user.Powers.IsAvailable(power.Id)
                && DecisionsFor(user).UseFeature(user, $"Spell Recall: prepare {power.Name} to be cast a second time today?"))
            {
                user.Powers.TryUse(DestinyFeatures.SpellRecall);
                user.Powers.Recharge(power.Id);
                Say($"{user.Id} can cast {power.Name} once more today (Spell Recall).");
            }
            // Divine Miracle: once per fight, the last encounter attack power spent brings one back.
            if (DestinyFeatures.Ready(user, DestinyFeatures.DivineMiracle) && attack && power.Usage == PowerUsage.Encounter && power.Level >= 1)
            {
                var spells = user.PowerDefinitions.Where(p => p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Encounter && p.Level >= 1
                    && user.Powers.IsRegistered(p.Id)).ToList();
                if (spells.Count == 0 || spells.Any(p => user.Powers.IsAvailable(p.Id))) return;
                int pick = DecisionsFor(user).ChooseOption(user, "Divine Miracle: regain which power?", spells.Select(p => p.Name).ToList());
                var back = spells[Math.Max(0, Math.Min(spells.Count - 1, pick))];
                user.Powers.TryUse(DestinyFeatures.DivineMiracle);
                user.Powers.Recharge(back.Id);
                Say($"{user.Id} regains {back.Name} (Divine Miracle).");
            }
        }

        /// <summary>Two-Weapon Flurry (PHB p. 207, errata): after an opportunity attack hits, the off-hand weapon strikes at -5.</summary>
        private void TwoWeaponFlurry(Combatant attacker, Combatant mover)
        {
            var basic = attacker.MeleeBasicAttack;
            if (!attacker.HasFeat("two-weapon-flurry") || attacker.OffHandWeapon == null || basic?.Attack == null || !IsUp(attacker) || !IsUp(mover)
                || !DecisionsFor(attacker).UseFeature(attacker, $"Two-Weapon Flurry: attack {mover.Id} with the off-hand weapon?")) return;
            Report(attacker, PowerResolver.Resolve(Grid, attacker, OffHandBasic(basic, "Two-Weapon Flurry"), new[] { mover }, _random,
                DecisionsFor(attacker), Encounter.Active?.Id, new ResolveOptions { AttackBonus = -5, ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
        }

        private static PowerDefinition OffHandBasic(PowerDefinition basic, string name) => new PowerDefinition
        {
            Id = basic.Id, Name = name, Kind = PowerKind.Basic, Usage = PowerUsage.AtWill, Action = PowerAction.Free,
            Keywords = basic.Keywords, Range = basic.Range, Target = basic.Target, Hit = basic.Hit,
            Attack = new AttackDefinition { Ability = basic.Attack.Ability, Defense = basic.Attack.Defense, OffHand = true },
        };

        /// <summary>Arcane Mastery (PHB p. 206): once per fight, an action point brings back a used daily wizard power.</summary>
        private bool ArcaneMastery(Combatant c)
        {
            if (!c.HasFeat("arcane-mastery") || !DestinyFeatures.Ready(c, DestinyFeatures.ArcaneMastery)) return false;
            var budget = Encounter.Budget;
            if (!budget.CanAct || budget.SingleActionLimit || budget.OnlyFreeActions || !c.ActionPoints.CanSpend(Encounter.Round, Encounter.InSurpriseRound))
                return false;
            var spent = c.PowerDefinitions.Where(p => p.Owner == "wizard" && p.Usage == PowerUsage.Daily && p.Level >= 1
                && c.Powers.IsRegistered(p.Id) && !c.Powers.IsAvailable(p.Id)).ToList();
            if (spent.Count == 0) return false;
            var options = new[] { "Take an extra action" }.Concat(spent.Select(p => $"Regain {p.Name} instead")).ToList();
            int pick = DecisionsFor(c).ChooseOption(c, "Action point", options);
            if (pick <= 0 || pick > spent.Count || !c.ActionPoints.TrySpend(Encounter.Round, Encounter.InSurpriseRound)) return false;
            c.Powers.TryUse(DestinyFeatures.ArcaneMastery);
            c.Powers.Recharge(spent[pick - 1].Id);
            Say($"{c.Id} spends an action point and regains {spent[pick - 1].Name} (Arcane Mastery).");
            return true;
        }

        /// <summary>Epic Resurgence, Triumphant Attack and Font of Radiance, on a critical hit.</summary>
        private void EpicCriticalFeats(Combatant user, PowerOutcome outcome)
        {
            var criticals = outcome.Targets.Where(t => t.Roll?.Outcome == AttackOutcome.CriticalHit).ToList();
            if (criticals.Count == 0) return;
            // "If you use an attack that targets multiple foes, you gain this feat's benefit only on the first attack roll you make."
            if (DestinyFeatures.Ready(user, DestinyFeatures.EpicResurgence) && criticals.Contains(outcome.Targets.First(t => t.Roll != null)))
            {
                var spent = user.PowerDefinitions.Where(p => p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Encounter && p.Level >= 1
                    && user.Powers.IsRegistered(p.Id) && !user.Powers.IsAvailable(p.Id)).ToList();
                if (spent.Count > 0)
                {
                    int pick = DecisionsFor(user).ChooseOption(user, "Epic Resurgence: regain which power?", spent.Select(p => p.Name).ToList());
                    var back = spent[Math.Max(0, Math.Min(spent.Count - 1, pick))];
                    user.Powers.TryUse(DestinyFeatures.EpicResurgence);
                    user.Powers.Recharge(back.Id);
                    Say($"{user.Id} regains {back.Name} (Epic Resurgence).");
                }
            }
            foreach (var t in criticals.Select(t => t.Target).Where(t => t.HitPoints.State != LifeState.Dead).Distinct())
            {
                if (user.HasFeat("triumphant-attack") && outcome.Power?.Range?.AttackKind == AttackKind.Melee
                    && !t.Effects.Any(e => e.Name == "Triumphant Attack" && e.SourceId == user.Id))
                {
                    t.AddEffect(new Effect("Triumphant Attack", user.Id, DurationKind.EndOfEncounter, t.Id) { AttackModifier = -2, DefenseModifier = -2 }, user.Id);
                    Say($"{t.Id} takes -2 to attacks and defenses (Triumphant Attack).");
                }
                if (user.HasFeat("font-of-radiance") && outcome.Power != null && outcome.Power.HasKeyword("Radiant"))
                {
                    t.AddEffect(new Effect(FontGlow, user.Id, DurationKind.SaveEnds, t.Id), user.Id);
                    Say($"{t.Id} begins to glow (Font of Radiance).");
                }
            }
        }

        private const string FontGlow = "Font of Radiance";

        /// <summary>Font of Radiance: a foe that ends its turn next to a glowing creature, or is it, takes 3d6 radiant damage.</summary>
        private void RadianceTurnEnds(Combatant c)
        {
            if (!IsUp(c) || !Grid.IsPlaced(c)) return;
            var glow = Combatants.Where(x => Grid.IsPlaced(x) && GridGeometry.Adjacent(Grid.SpaceOf(x), Grid.SpaceOf(c)) || x == c)
                .SelectMany(x => x.Effects.Where(e => e.Name == FontGlow))
                .FirstOrDefault(e => Combatants.Any(o => o.Id == e.SourceId && !o.IsAllyOf(c)));
            if (glow == null) return;
            Harm(c, _random.NextInclusive(1, 6) + _random.NextInclusive(1, 6) + _random.NextInclusive(1, 6), DamageTypes.Radiant, FontGlow);
        }

        /// <summary>Martyr's smite, backlash (even hand of justice), follow-up blows and relentless assault.</summary>
        private void EpicAttackHooks(Combatant user, PowerOutcome outcome)
        {
            DestinyAfterPower(user, outcome);
            EpicCriticalFeats(user, outcome);
            var martyrdom = user.Effects.FirstOrDefault(e => e.MartyrId != null);
            var martyr = martyrdom == null ? null : Combatants.FirstOrDefault(x => x.Id == martyrdom.MartyrId);
            if (martyr != null && IsUp(martyr))
                foreach (var t in outcome.Targets.Where(t => t.Target != martyr && t.Target.HitPoints.State != LifeState.Dead).ToList())
                {
                    int dealt = t.Damage.Sum(d => d.Final);
                    if (dealt <= 0 || !IsUp(martyr) || !DecisionsFor(martyr).UseFeature(martyr, $"{martyrdom.Name}: take the {dealt} damage dealt to {t.Target.Id}?")) continue;
                    t.Target.Heal(dealt);
                    Harm(martyr, dealt, DamageTypes.None, martyrdom.Name);
                    Say($"{t.Target.Id} takes no damage.");
                }
            foreach (var back in user.Effects.Where(e => e.Backlash > 0).ToList())
            {
                int dealt = outcome.Targets.Sum(t => t.Damage.Sum(d => d.Final));
                if (dealt > 0 && user.HitPoints.State != LifeState.Dead) Harm(user, back.Backlash == 2 ? dealt / 2 : dealt, DamageTypes.None, back.Name);
            }
            if (_followDepth > 2) return;
            _followDepth++;
            try
            {
                var follow = user.Effects.FirstOrDefault(e => e.OffHandFollowUp);
                var basic = user.MeleeBasicAttack;
                bool melee = outcome.Power?.Range?.AttackKind == AttackKind.Melee;
                var struck = outcome.Targets.FirstOrDefault(t => t.Hit && IsUp(t.Target));
                if (follow != null && melee && struck != null && follow.FollowUpRound != Encounter.Round && user.OffHandWeapon != null && basic?.Attack != null
                    && IsUp(user) && DecisionsFor(user).UseFeature(user, $"{follow.Name}: attack {struck.Target.Id} with the off-hand weapon?"))
                {
                    follow.FollowUpRound = Encounter.Round;
                    var offHand = OffHandBasic(basic, follow.Name);
                    Say($"{user.Id} follows up with the off-hand weapon.");
                    Report(user, PowerResolver.Resolve(Grid, user, offHand, new[] { struck.Target }, _random, DecisionsFor(user), Encounter.Active?.Id,
                        new ResolveOptions { AttackBonus = -2, ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                }
                var critical = outcome.Targets.FirstOrDefault(t => t.Roll?.Outcome == AttackOutcome.CriticalHit && IsUp(t.Target));
                if (critical == null) return;
                foreach (var ally in Combatants.Where(a => a.Side == user.Side && IsUp(a) && a.Effects.Any(e => e.CritsRally) && a.MeleeBasicAttack != null).ToList())
                {
                    if (!IsUp(critical.Target) || ally == Encounter.Active || !Grid.IsPlaced(ally)
                        || PowerResolver.CheckUse(Grid, ally, ally.MeleeBasicAttack, new[] { critical.Target }) != null
                        || !DecisionsFor(ally).UseFeature(ally, $"Relentless assault: attack {critical.Target.Id} (opportunity action)?")
                        || !Encounter.UseOpportunityAction(ally)) continue;
                    Report(ally, PowerResolver.Resolve(Grid, ally, ally.MeleeBasicAttack, new[] { critical.Target }, _random, DecisionsFor(ally), Encounter.Active?.Id,
                        new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                }
            }
            finally
            {
                _followDepth--;
            }
        }
    }
}
