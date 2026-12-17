using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// What the avenger's features and powers do between attacks: at the start and end of turns, when creatures move and when
    /// the oath target falls. Ref: Docs/RulesCorpus/04_character_creation_and_classes/04_classes_divine/avenger.md
    /// "Avenger Class Features (PHB2 p. 32)".
    /// </summary>
    public sealed partial class CombatSession
    {
        private int Apart(Combatant a, Combatant b) => Targeting.Range(Grid, Grid.SpaceOf(a), Grid.SpaceOf(b));

        private bool Next(Combatant a, Combatant b) => GridGeometry.Adjacent(Grid.SpaceOf(a), Grid.SpaceOf(b));

        private void AvengerBurn(Combatant victim, AvengerHold h, string why)
        {
            var r = victim.TakeDamage(new DamageInstance(h.Amount, h.Types, DamageSource.Other));
            Say($"{victim.Id} takes {r.Final} damage ({why}).");
        }

        private IEnumerable<(Combatant Holder, Effect Effect)> AvengerHolds(AvengerTrick trick) =>
            Combatants.SelectMany(c => c.Effects.Where(e => e.Avenger?.Trick == trick).Select(e => (c, e))).ToList();

        private Combatant Find(string id) => Combatants.FirstOrDefault(x => x.Id == id);

        /// <summary>"When charging, you can use this power in place of a melee basic attack."</summary>
        private static bool AvengerCharge(PowerDefinition p) =>
            p.Id == "avenger-whirlwind-charge" || p.Id == "avenger-spectral-charge" || p.Id == "avenger-astral-charge";

        /// <summary>Whirlwind charge's +4 AC on the way in, and spectral charge's insubstantial from the start of the charge.</summary>
        private void AvengerChargeStarts(Combatant c, PowerDefinition charge)
        {
            if (charge.Id == "avenger-whirlwind-charge")
                c.AddEffect(new Effect("Whirlwind Charge (+4 AC)", c.Id, DurationKind.EndOfTurn, c.Id)
                    { DefenseModifier = 4, DefenseOnly = DefenseKind.AC, Beneficial = true }, c.Id);
            if (c.Has(ClassFeature.SoaringCharge))
                c.AddEffect(new Effect("Soaring Charge (+2 AC)", c.Id, DurationKind.EndOfTurn, c.Id)
                    { DefenseModifier = 2, Beneficial = true }, c.Id);
            if (charge.Id == "avenger-spectral-charge")
                c.AddEffect(new Effect("Spectral Charge (insubstantial)", c.Id, DurationKind.EndOfNextTurn, c.Id)
                    { Insubstantial = true, Beneficial = true }, c.Id);
        }

        private void AvengerTurnStarts(Combatant c)
        {
            if (!Grid.IsPlaced(c) || c.HitPoints.State == LifeState.Dead) return;
            // Aspect of death: damage while the avenger is within 5 squares.
            foreach (var e in c.Effects.Where(x => x.Avenger?.Trick == AvengerTrick.DeathAura).ToList())
                if (Find(e.Avenger.OtherId) is Combatant a && IsUp(a) && Grid.IsPlaced(a) && Apart(a, c) <= 5) AvengerBurn(c, e.Avenger, e.Name);
            // Aspect of fury: an enemy that starts its turn next to the avenger.
            foreach (var (holder, e) in AvengerHolds(AvengerTrick.AuraFury))
                if (!holder.IsAllyOf(c) && IsUp(holder) && Grid.IsPlaced(holder) && Next(holder, c)) AvengerBurn(c, e.Avenger, e.Name);
            // Oath of the final duel: teleport within 3 squares of the target.
            foreach (var e in c.Effects.Where(x => x.Avenger?.Trick == AvengerTrick.FinalDuel).ToList())
            {
                var t = Find(e.Avenger.OtherId);
                if (t == null || t.HitPoints.State == LifeState.Dead || !Grid.IsPlaced(t) || Apart(c, t) <= 3) continue;
                var square = PowerResolver.SquareNextTo(Grid, c, t, 99);
                if (square != null && DecisionsFor(c).UseFeature(c, $"{e.Name}: teleport next to {t.Id} (a minor action)?") && Encounter.Budget?.TryTake(ActionType.Minor) == true)
                {
                    Grid.Place(c, square.Value);
                    Say($"{c.Id} teleports next to {t.Id}.");
                }
            }
        }

        private void AvengerTurnEnds(Combatant c)
        {
            if (!Grid.IsPlaced(c)) return;
            bool alive = c.HitPoints.State != LifeState.Dead;
            foreach (var (holder, e) in AvengerHolds(AvengerTrick.AuraEndsAdjacent).Concat(AvengerHolds(AvengerTrick.AuraAttackedOrEndsAdjacent)))
                if (alive && !holder.IsAllyOf(c) && IsUp(holder) && Grid.IsPlaced(holder) && Next(holder, c)) AvengerBurn(c, e.Avenger, e.Name);
            foreach (var (holder, e) in AvengerHolds(AvengerTrick.AuraAroundTarget))
                if (alive && !holder.IsAllyOf(c) && Find(e.Avenger.OtherId) is Combatant t && t != c && Grid.IsPlaced(t) && Next(t, c)) AvengerBurn(c, e.Avenger, e.Name);
            if (!alive) return;
            foreach (var e in c.Effects.Where(x => x.Avenger != null).ToList())
            {
                var a = Find(e.Avenger.OtherId);
                if (a == null || !IsUp(a) || !Grid.IsPlaced(a)) continue;
                switch (e.Avenger.Trick)
                {
                    case AvengerTrick.BondShift:
                        c.RemoveEffect(e);
                        if (!Next(a, c)) AvengerCloseIn(a, c, 1 + Math.Max(0, a.AbilityModifier(Ability.Dexterity)), e.Name);
                        break;
                    case AvengerTrick.MoveOrBurn:
                        if (!e.Avenger.Flag) AvengerBurn(c, e.Avenger, e.Name);
                        e.Avenger.Flag = false;
                        break;
                    case AvengerTrick.InevitableEnd:
                        c.RemoveEffect(e);
                        if (!Next(a, c) && !e.Avenger.Flag && a.Powers.IsRegistered(e.Avenger.PowerId) && !a.Effects.Any(x => x.Name == "inevitable end used"))
                        {
                            a.Powers.Recharge(e.Avenger.PowerId);
                            a.AddEffect(new Effect("inevitable end used", a.Id, DurationKind.EndOfEncounter) { Beneficial = true }, a.Id);
                            Say($"{a.Id} regains Inevitable End.");
                        }
                        break;
                }
            }
            // Oath of pursuit: after the target's turn in which it moved.
            foreach (var (holder, e) in AvengerHolds(AvengerTrick.Pursue))
            {
                if (e.Avenger.OtherId != c.Id || !e.Avenger.Flag) continue;
                e.Avenger.Flag = false;
                if (IsUp(holder) && Grid.IsPlaced(holder) && !Next(holder, c)) AvengerCloseIn(holder, c, 3, e.Name);
            }
        }

        /// <summary>A free shift that must end nearer <paramref name="target"/>.</summary>
        private void AvengerCloseIn(Combatant avenger, Combatant target, int squares, string why)
        {
            int extra = Math.Max(0, squares - Movement.Allowance(avenger, MoveMode.Shift));
            int now = Apart(avenger, target);
            var best = Pathfinder.Reachable(Grid, avenger, MoveMode.Shift, extra).Values
                .Where(o => o.Cost <= squares && Targeting.Range(Grid, BattleGrid.SpaceAt(avenger, o.Destination), Grid.SpaceOf(target)) < now)
                .OrderBy(o => Targeting.Range(Grid, BattleGrid.SpaceAt(avenger, o.Destination), Grid.SpaceOf(target))).ThenBy(o => o.Cost).FirstOrDefault();
            if (best == null || !DecisionsFor(avenger).UseFeature(avenger, $"{why}: shift toward {target.Id}?")) return;
            var from = Grid.PositionOf(avenger);
            var moved = Encounter.MoveOther(avenger, best.Path, extra, oa => OpportunityAttack(oa, avenger), MoveMode.Shift);
            if (moved.Legal) EmitMove(avenger, from, best.Path, moved);
        }

        private void AvengerMoved(Combatant mover, GridPos start)
        {
            if (!Grid.IsPlaced(mover) || Grid.PositionOf(mover).Equals(start)) return;
            var size = Grid.SpaceOf(mover);
            var was = new GridRect(start.X, start.Y, size.Width, size.Height);
            foreach (var (holder, e) in AvengerHolds(AvengerTrick.MoveOrBurn).Concat(AvengerHolds(AvengerTrick.Pursue)))
            {
                if (holder == mover && e.Avenger.Trick == AvengerTrick.MoveOrBurn) e.Avenger.Flag = true;
                if (e.Avenger.Trick == AvengerTrick.Pursue && e.Avenger.OtherId == mover.Id && mover == Encounter.Active) e.Avenger.Flag = true;
            }
            if (mover != Encounter.Active) return; // forced movement and interrupts aren't willing movement

            // Censure of Pursuit: the oath target moves away from the avenger willingly.
            foreach (var a in Combatants.Where(x => x.Has(ClassFeature.CensureOfPursuit) && !x.IsAllyOf(mover) && IsUp(x) && Grid.IsPlaced(x)
                         && AvengerFeatures.OathTarget(x) == mover.Id).ToList())
            {
                if (Apart(a, mover) <= Targeting.Range(Grid, Grid.SpaceOf(a), was)) continue;
                foreach (var old in a.Effects.Where(x => x.Name == "Censure of Pursuit").ToList()) a.RemoveEffect(old);
                a.AddEffect(new Effect("Censure of Pursuit", a.Id, DurationKind.EndOfNextTurn, a.Id)
                    { DamageModifier = AvengerFeatures.PursuitBonus(a), AgainstId = mover.Id, Beneficial = true }, Encounter.Active.Id);
                Say($"{a.Id} gains +{AvengerFeatures.PursuitBonus(a)} damage against {mover.Id} (Censure of Pursuit).");
            }

            // Avenging winds: slide the target 2 squares as an immediate reaction.
            foreach (var e in mover.Effects.Where(x => x.Avenger?.Trick == AvengerTrick.WindsSlide).ToList())
            {
                var a = Find(e.Avenger.OtherId);
                if (a == null || !IsUp(a) || !a.ImmediateActionAvailable || !DecisionsFor(a).UseFeature(a, $"{e.Name}: slide {mover.Id} 2 squares?")) continue;
                var slide = PowerResolver.Synthetic("avenger-winds-slide", "Avenging Winds", PowerAction.ImmediateReaction);
                slide.Target = new TargetDefinition { Kind = TargetKind.Creature, Count = 1 };
                slide.Range = new RangeDefinition { Kind = RangeKind.RangedSight, Distance = 100 };
                slide.Effect.Add(new EffectStep { Kind = StepKind.Slide, Distance = 2 });
                a.ImmediateActionAvailable = false;
                mover.RemoveEffect(e);
                Report(a, PowerResolver.Resolve(Grid, a, slide, new[] { mover }, _random, DecisionsFor(a), Encounter.Active?.Id,
                    new ResolveOptions { ChoicesFor = DecisionsFor }));
            }
        }

        /// <summary>The paragon paths' features on spending an action point for an extra action (PHB2 pp. 44-47).</summary>
        private void AvengerActionPoint(Combatant c)
        {
            if (c.Has(ClassFeature.SwornAction))
                c.AddEffect(new Effect("Sworn Action", c.Id, DurationKind.EndOfTurn, c.Id)
                    { Beneficial = true, Avenger = new AvengerHold { Trick = AvengerTrick.Crusade } }, c.Id);
            if (c.Has(ClassFeature.AvalancheAction))
                c.AddEffect(new Effect("Avalanche Action", c.Id, DurationKind.EndOfTurn, c.Id)
                    { Beneficial = true, Avenger = new AvengerHold { Trick = AvengerTrick.Avalanche, Amount = Math.Max(0, c.AbilityModifier(Ability.Intelligence)) } }, c.Id);
            if (c.Has(ClassFeature.UnveiledAction))
            {
                var used = c.PowerDefinitions.FirstOrDefault(p => p.ChannelDivinity && c.Powers.IsRegistered(p.Id) && !c.Powers.IsAvailable(p.Id));
                if (used != null)
                {
                    c.Powers.Recharge(used.Id);
                    Say($"{c.Id} regains {used.Name} (Unveiled Action).");
                }
            }
            if (c.Has(ClassFeature.DivineShroudAction) && Grid.IsPlaced(c))
            {
                c.AddEffect(new Effect("Divine Shroud (concealment)", c.Id, DurationKind.EndOfNextTurn, c.Id) { Concealed = true, Beneficial = true }, c.Id);
                if (DecisionsFor(c).TeleportDestination(c, 3, "Divine Shroud") is GridPos to && Teleport.CanTeleport(Grid, c, c, to, out _, needSight: true)
                    && Targeting.Range(Grid, Grid.SpaceOf(c), BattleGrid.SpaceAt(c, to)) <= 3)
                {
                    Grid.Place(c, to);
                    Say($"{c.Id} teleports to ({to.X},{to.Y}).");
                }
            }
        }

        /// <summary>The oath target drops to 0: the avenger regains Oath of Enmity and may use blessing of vengeance.</summary>
        private void AvengerDefeated()
        {
            foreach (var a in Combatants.Where(x => x.HitPoints.State != LifeState.Dead).ToList())
            {
                var oath = a.Effects.FirstOrDefault(e => e.Avenger?.Trick == AvengerTrick.SetOath);
                if (oath == null || Find(oath.Avenger.OtherId) is not Combatant fallen || fallen.HitPoints.Current > 0) continue;
                a.RemoveEffect(oath);
                if (a.Powers.IsRegistered("avenger-oath-of-enmity")) a.Powers.Recharge("avenger-oath-of-enmity");
                Say($"{a.Id}'s oath target falls; Oath of Enmity can be used again.");
                // Enduring Oath: spend a healing surge as a free action (PHB2 p. 45).
                if (a.Has(ClassFeature.EnduringOath) && IsUp(a) && a.HitPoints.Current < a.HitPoints.Maximum && a.HitPoints.SurgesRemaining > 0
                    && DecisionsFor(a).UseFeature(a, "Enduring Oath: spend a healing surge?") && a.HitPoints.SpendSurgeOnly())
                    a.Heal(a.HitPoints.SurgeValue);
                var blessing = a.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.OathTargetDrops && PowerResolver.CanOffer(a, p));
                if (blessing == null || !IsUp(a) || !DecisionsFor(a).UseFeature(a, $"{blessing.Name}: gain its benefit?")) continue;
                if (a.Powers.IsRegistered(blessing.Id)) a.Powers.TryUse(blessing.Id);
                Report(a, PowerResolver.Resolve(Grid, a, blessing, Array.Empty<Combatant>(), _random, DecisionsFor(a), Encounter.Active?.Id,
                    new ResolveOptions { ChoicesFor = DecisionsFor }));
            }
        }
    }
}
