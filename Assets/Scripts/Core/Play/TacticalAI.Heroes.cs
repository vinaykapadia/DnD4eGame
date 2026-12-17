using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// The computer's tactics for heroes (party autoplay, and later allies the player doesn't control). Like the monster
    /// tactics, it only issues commands a player could, so the rules engine judges both alike. What it adds:
    /// <list type="bullet">
    /// <item>Healing: healing word and inspiring word on a dying or badly hurt ally (moving into range for a dying one), and
    /// second wind when bloodied with no healer to count on (02 "Run, Second Wind, Shift (RC pp. 248–249)").</item>
    /// <item>Focus fire: every hero scores targets the same way (hurt, about to drop, combat advantage, cover, the enemy
    /// threatening a wounded or fragile ally), so the party converges on one enemy.</item>
    /// <item>Power use: encounter and daily powers on enemies worth them (not minions, not an enemy an at-will will finish),
    /// areas that catch at least two enemies and no ally, and the action point for a second attack.</item>
    /// <item>Position: melee heroes close in on their target from a flanking square when one can be reached without
    /// opportunity attacks (02 "Combat Advantage and Flanking"), or shift into one; defenders go for enemies on their
    /// allies; heroes who fight at range shift out of melee before a ranged or area attack, which would provoke
    /// (02 "Opportunity Attack (RC p. 246)"), and keep their distance.</item>
    /// <item>Weapons: a hero never throws its only melee weapon, and picks up one it dropped.</item>
    /// </list>
    /// The weights are tuned on the sandbox party fights (Tools/Offline/AutoplayBench.cs).
    /// </summary>
    public sealed partial class TacticalAI
    {
        private (Combatant who, int round) _heroMoved;

        // Tuning weights (Tools/Offline/AutoplayBench.cs).
        internal static double RiskWeight = 6, ExposureWeight = 0.6, AllyNearWeight = 1;

        private CombatCommand Ok(CombatCommand c) => c != null && !_refused.Contains(c.ToString()) ? c : null;

        private bool MovedThisTurn(CombatSession s, Combatant me) => _heroMoved.who == me && _heroMoved.round == s.Encounter.Round;

        private CombatCommand Moving(CombatSession s, Combatant me, CombatCommand c)
        {
            if (c != null) _heroMoved = (me, s.Encounter.Round);
            return c;
        }

        private CombatCommand DecideHero(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            bool ranged = KeepsDistance(me);
            bool adjacent = enemies.Any(e => Adjacent(grid, me, e));
            CombatCommand c;

            if ((c = Ok(HealWithPower(s, me))) != null) return c;
            if ((c = Ok(HeroDesignate(s, me, enemies))) != null) return c;
            if ((c = Ok(FeaturePower(s, me, enemies, adjacent))) != null) return c;
            if ((c = Ok(HeroUtility(s, me, enemies, adjacent))) != null) return c;
            if ((c = Ok(HeroWeapons(s, me, enemies, adjacent, ranged))) != null) return c;

            if (budget.CanTake(ActionType.Standard))
            {
                if (NeedsSecondWind(s, me, enemies) && (c = Ok(CombatCommand.SecondWind())) != null) return c;
                if ((c = Ok(FirstAidForDying(grid, me))) != null) return c;
                if ((c = Ok(UseZones(s, me, enemies))) != null) return c;
                // Get into position first, with the move action (never the standard: that one is for the attack).
                bool moveFirst = budget.CanTake(ActionType.Move) && !MovedThisTurn(s, me) && !budget.SingleActionLimit;
                if (moveFirst)
                {
                    if ((c = Ok(MoveAreaZones(s, me))) != null) return c;
                    c = ranged ? StepOutOfMelee(s, me, enemies) ?? FiringPosition(s, me, enemies, onlyWithoutShot: true)
                               : MeleePosition(s, me, enemies);
                    if ((c = Ok(c)) != null) return Moving(s, me, c);
                }
                if ((c = Ok(HeroAttack(s, me, enemies, ranged, out _))) != null) return c;
                // Nothing to attack from here: close in (using the standard action as a second move if need be).
                if (budget.CanTake(ActionType.Move))
                {
                    c = ranged ? FiringPosition(s, me, enemies, onlyWithoutShot: false) : MeleePosition(s, me, enemies) ?? Approach(s, me, enemies, false);
                    if ((c = Ok(c)) != null) return Moving(s, me, c);
                }
                return null;
            }

            // After the attack. Grabbed: break free with the move action (RC p. 243), as the monsters do.
            if (budget.CanTake(ActionType.Move) && Grabs.GrabsOn(me).Any() && (c = Ok(CombatCommand.Escape())) != null) return c;
            if ((c = Ok(SpendActionPoint(s, me, enemies, ranged))) != null) return c;
            if ((c = Ok(UseZones(s, me, enemies))) != null) return c;
            if (budget.CanTake(ActionType.Move) && (c = Ok(MoveAreaZones(s, me))) != null) return c;
            if (budget.CanTake(ActionType.Move))
            {
                if (ranged) c = adjacent ? StepOutOfMelee(s, me, enemies) ?? WalkOutOfMelee(s, me, enemies) : KeepAway(s, me, enemies);
                else c = enemies.Any(e => InReach(grid, me, grid.PositionOf(me), e)) ? FlankShift(s, me, enemies)
                    : MeleePosition(s, me, enemies) ?? Approach(s, me, enemies, false);
                if ((c = Ok(c)) != null) return Moving(s, me, c);
            }
            return Ok(MoveZones(s, me));
        }

        // ---- Who fights how ----

        /// <summary>
        /// Heroes who fight from range: archers, controllers, and leaders or strikers whose at-will attacks include a
        /// ranged (implement) one and no melee one, or who are leaders (they also want to stay near the party to heal).
        /// </summary>
        private static bool KeepsDistance(Combatant me)
        {
            if (me.Has(ClassFeature.ArcherFightingStyle)) return true;
            var atWills = me.PowerDefinitions.Where(p => p.Attack != null && !p.IsBullRush && !p.BasicAttack && !p.IsTriggered && p.Usage == PowerUsage.AtWill).ToList();
            bool rangedAtWill = atWills.Any(p => p.Range.AttackKind == AttackKind.Ranged && p.Range.Kind != RangeKind.MeleeOrRangedWeapon);
            if (!rangedAtWill) return false;
            if (Has(me.Role, "Controller") || Has(me.Role, "Leader")) return true;
            return !atWills.Any(p => p.Range.AttackKind == AttackKind.Melee);
        }

        private static bool Has(string role, string what) => role != null && role.IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool KeepsDistanceSafe(Combatant c) => c.Side == Scenario.PartySide && KeepsDistance(c);

        // ---- Healing ----

        /// <summary>A minor-action healing power that lets the target spend a healing surge (healing word, inspiring word).</summary>
        private static IEnumerable<PowerDefinition> HealingPowers(Combatant me) =>
            me.PowerDefinitions.Where(p => p.Attack == null && !p.IsTriggered && p.HasKeyword("Healing") && me.Powers.IsAvailable(p.Id)
                                           && (p.Target.Kind == TargetKind.SelfOrAlly || p.Target.Kind == TargetKind.Ally)
                                           && p.Effect.Any(st => st.Kind == StepKind.SpendHealingSurge));

        private static bool HasHealingLeft(Combatant c) =>
            c.HitPoints.State == LifeState.Conscious && HealingPowers(c).Any();

        /// <summary>How badly an ally needs healing now (0: not yet). Dying first, then at a quarter of its hit points or less.</summary>
        private static int HealUrgency(BattleGrid grid, Combatant a, int usesLeft)
        {
            if (a.HitPoints.State == LifeState.Dead || a.HitPoints.SurgesRemaining <= 0) return 0;
            if (a.HitPoints.State == LifeState.Dying) return 3;
            if (a.HitPoints.Current <= a.HitPoints.Maximum / 4) return 2;
            // With a use to spare, top up a bloodied ally who is in the thick of it.
            if (usesLeft > 1 && a.HitPoints.IsBloodied && Enemies(grid, a).Any(e => Adjacent(grid, a, e))) return 1;
            return 0;
        }

        private CombatCommand HealWithPower(CombatSession s, Combatant me)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            foreach (var p in HealingPowers(me))
            {
                var action = Encounter.ToActionType(p.Action);
                if (!budget.CanTake(action)) continue;
                int uses = Math.Max(1, me.Powers.UsesLeftThisEncounter(p.Id));
                var needy = grid.Combatants.Where(a => a.IsAllyOf(me) && grid.IsPlaced(a))
                    .Select(a => (a, urgency: HealUrgency(grid, a, uses))).Where(x => x.urgency > 0)
                    .OrderByDescending(x => x.urgency).ThenBy(x => x.a.HitPoints.Current).ThenBy(x => x.a.Id, StringComparer.Ordinal).ToList();
                foreach (var (a, _) in needy)
                    if (PowerResolver.CheckUse(grid, me, p, new[] { a }) == null)
                        return CombatCommand.Power(p.Id, a);
                // A dying ally out of reach: move to where the power reaches it (the move action only, so the turn keeps its standard).
                var dying = needy.Where(x => x.urgency == 3).Select(x => x.a).FirstOrDefault();
                if (dying != null && budget.CanTake(ActionType.Move) && !MovedThisTurn(s, me))
                {
                    var start = grid.PositionOf(me);
                    var spot = Pathfinder.Reachable(grid, me, MoveMode.Walk).Values
                        .OrderBy(o => o.Risk).ThenBy(o => o.Cost).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X)
                        .Take(60)
                        .FirstOrDefault(o =>
                        {
                            grid.Place(me, o.Destination);
                            bool ok = PowerResolver.CheckUse(grid, me, p, new[] { dying }) == null;
                            grid.Place(me, start);
                            return ok;
                        });
                    if (spot != null && spot.Risk <= 1) return Moving(s, me, CombatCommand.Move(spot.Path));
                }
            }
            return null;
        }

        /// <summary>
        /// Second wind (standard action): when bloodied with enemies about, and no ally can heal it this round, or at a quarter
        /// of its hit points or less. A hero with a healing power of its own heals itself with that (a minor action) instead.
        /// </summary>
        private static bool NeedsSecondWind(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            if (!Encounter.SecondWindAllowed(me) || !me.HitPoints.IsBloodied || HasHealingLeft(me)) return false;
            var grid = s.Grid;
            if (!enemies.Any(e => Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e)) <= 8)) return false;
            if (me.HitPoints.Current <= me.HitPoints.Maximum / 4) return true;
            bool healerNear = grid.Combatants.Any(a => a != me && a.IsAllyOf(me) && HasHealingLeft(a)
                                                       && Targeting.Range(grid, grid.SpaceOf(a), grid.SpaceOf(me)) <= 6);
            return !healerNear;
        }

        // ---- Targets ----

        /// <summary>How much the party wants this enemy hit, before the power: the same for every hero, so they focus fire.</summary>
        private static double TargetValue(BattleGrid grid, Combatant me, Combatant t)
        {
            var hp = t.HitPoints;
            double v = t.IsMinion ? 5 : 4 + 6.0 * (1 - (double)hp.Current / Math.Max(1, hp.Maximum));
            if (!t.IsMinion && hp.Current <= 10) v += 2; // one good hit drops it
            if (Has(t.Role, "Artillery") || Has(t.Role, "Controller") || Has(t.Role, "Leader")) v += 1;
            // The enemy on a wounded or fragile ally.
            bool menacing = grid.Combatants.Any(a => a.IsAllyOf(me) && a != me && grid.IsPlaced(a) && a.HitPoints.State != LifeState.Dead
                                                     && (a.HitPoints.IsBloodied || KeepsDistanceSafe(a)) && Adjacent(grid, t, a));
            if (menacing) v += Has(me.Role, "Defender") ? 3 : 1.5;
            if (me.Feature.QuarryId == t.Id || ClassFeatures.IsCursed(t)) v += 1.5;
            if (AvengerFeatures.OathTarget(me) == t.Id) v += 3; // two attack rolls against the sworn enemy
            if (Has(me.Role, "Defender") && t.MarkedBy == me.Id) v += 1;
            return v;
        }

        /// <summary>The situational modifiers this hero's attack would get: combat advantage, cover, concealment, long range.</summary>
        private static double SituationValue(BattleGrid grid, Combatant me, Combatant t, AttackKind kind)
        {
            var set = AttackContext.Build(grid, me, t, kind);
            double v = set.Total * 0.75;
            if (me.Has(ClassFeature.SneakAttack) && AttackContext.HasCombatAdvantage(grid, me, t, kind)) v += 3;
            return v;
        }

        /// <summary>
        /// How worth spending a power is on this target: at-will 1 (basic attacks 0.5); encounter 2.5 and daily 3.5, but only on
        /// an enemy that isn't a minion and isn't nearly down; dailies only once the fight is a real one (two or more enemies
        /// that aren't minions, or the hero is bloodied). Null: don't.
        /// </summary>
        private static double? PowerWorth(BattleGrid grid, Combatant me, PowerDefinition p, Combatant t, List<Combatant> enemies)
        {
            // A troll comes back from the dead unless fire or acid finishes it (MV Troll): a power that burns or corrodes is worth far more against it.
            if (t.ReviveHitPoints > 0 && (p.HasKeyword("fire") || p.HasKeyword("acid")))
                return (BaseWorth(me, p, t, enemies) ?? 1) + 4;
            return BaseWorth(me, p, t, enemies);
        }

        private static double? BaseWorth(Combatant me, PowerDefinition p, Combatant t, List<Combatant> enemies)
        {
            if (p.Usage == PowerUsage.AtWill) return p.BasicAttack ? 0.5 : 1;
            bool worth = !t.IsMinion && t.HitPoints.Current > t.HitPoints.Maximum / 4;
            if (!worth) return null;
            if (p.Usage == PowerUsage.Daily)
            {
                bool realFight = enemies.Count(e => !e.IsMinion) >= 2 || me.HitPoints.IsBloodied;
                return realFight ? 3.5 : (double?)null;
            }
            return 2.5;
        }

        private static bool ThrowsOnlyMeleeWeapon(BattleGrid grid, Combatant me, PowerDefinition p, Combatant t)
        {
            if (p.Range.Kind != RangeKind.RangedWeapon && p.Range.Kind != RangeKind.MeleeOrRangedWeapon) return false;
            if (PowerResolver.RangedMode(grid, me, p, new[] { t }) != true) return false;
            var w = PowerResolver.RangedWeaponOf(me);
            if (!Hands.IsThrown(w)) return false;
            int meleeWeapons = new[] { me.MainWeapon, me.OffHandWeapon }.Concat(me.Stowed).Count(x => x != null && !x.Ranged);
            return meleeWeapons <= 1;
        }

        /// <summary>
        /// The hero's best attack from where it stands, by target value plus power worth, less a heavy penalty for a ranged
        /// or area attack while an enemy is adjacent (it provokes). <paramref name="assumeStandard"/>: as if a standard
        /// action were left (to decide on an action point).
        /// </summary>
        private CombatCommand HeroAttack(CombatSession s, Combatant me, List<Combatant> enemies, bool ranged, out double bestScore, bool assumeStandard = false)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            bool adjacent = enemies.Any(e => Adjacent(grid, me, e));
            CombatCommand best = null;
            bestScore = double.MinValue;
            var values = enemies.ToDictionary(e => e, e => TargetValue(grid, me, e));
            foreach (var p in me.PowerDefinitions.Where(p => p.Attack != null && !p.IsBullRush && !p.IsTriggered && me.Powers.IsAvailable(p.Id)))
            {
                if (p.Maneuver != null && p.Maneuver.Charge) continue; // only usable on a charge, which the heroes don't plan (iron dragon charge)
                var action = Encounter.ToActionType(p.Action);
                if (!budget.CanTake(action) && !(assumeStandard && action == ActionType.Standard)) continue;
                if (PowerResolver.UsesArea(p))
                {
                    var (area, score) = HeroArea(grid, me, p, values, enemies);
                    if (area == null) continue;
                    if (adjacent && p.Range.AttackKind == AttackKind.Area) score -= 6;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = CombatCommand.PowerInArea(p.Id, area.Value);
                    }
                    continue;
                }
                foreach (var t in enemies)
                {
                    var worth = PowerWorth(grid, me, p, t, enemies);
                    if (worth == null) continue;
                    if (PowerResolver.CheckUse(grid, me, p, new[] { t }) != null) continue;
                    if (ThrowsOnlyMeleeWeapon(grid, me, p, t)) continue;
                    bool rangedUse = PowerResolver.RangedMode(grid, me, p, new[] { t }) ?? p.Range.AttackKind == AttackKind.Ranged;
                    var kind = p.Range.Kind == RangeKind.MeleeOrRangedWeapon ? (rangedUse ? AttackKind.Ranged : AttackKind.Melee) : p.Range.AttackKind;
                    double score = values[t] + 3 * worth.Value + SituationValue(grid, me, t, kind);
                    if (adjacent && (kind == AttackKind.Ranged || kind == AttackKind.Area)) score -= 6;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = CombatCommand.Power(p.Id, t);
                    }
                }
            }
            return best;
        }

        /// <summary>The best area for a blast or burst: at least two enemies and no ally; encounter areas want three
        /// enemies or two that aren't minions, and dailies the same plus a real fight.</summary>
        private static (GridRect? area, double score) HeroArea(BattleGrid grid, Combatant me, PowerDefinition p,
            Dictionary<Combatant, double> values, List<Combatant> enemies)
        {
            GridRect? best = null;
            double bestScore = double.MinValue;
            foreach (var area in PowerResolver.AreaChoices(grid, me, p))
            {
                var caught = PowerResolver.AreaTargets(grid, me, p, area);
                if (caught.Any(c => c.IsAllyOf(me))) continue;
                var foes = caught.Where(c => c.HitPoints.State == LifeState.Conscious && values.ContainsKey(c)).ToList();
                if (foes.Count < 2) continue;
                int big = foes.Count(f => !f.IsMinion);
                if (p.Usage != PowerUsage.AtWill && foes.Count < 3 && big < 2) continue;
                if (p.Usage == PowerUsage.Daily && enemies.Count(e => !e.IsMinion) < 2 && foes.Count < 4) continue;
                double score = foes.Sum(f => values[f]) * 0.8 + 3 * (p.Usage == PowerUsage.AtWill ? 1 : p.Usage == PowerUsage.Daily ? 3.5 : 2.5);
                if (score > bestScore && PowerResolver.CheckUse(grid, me, p, caught, area) == null)
                {
                    best = area;
                    bestScore = score;
                }
            }
            return (best, bestScore);
        }

        private CombatCommand SpendActionPoint(CombatSession s, Combatant me, List<Combatant> enemies, bool ranged)
        {
            var enc = s.Encounter;
            if (!me.ActionPoints.CanSpend(enc.Round, enc.InSurpriseRound) || enc.Budget.SingleActionLimit) return null;
            if (!enemies.Any(e => !e.IsMinion)) return null;
            var attack = HeroAttack(s, me, enemies, ranged, out _, assumeStandard: true);
            return attack != null ? CombatCommand.ActionPoint(ActionType.Standard) : null;
        }

        private CombatCommand HeroDesignate(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            if (!s.Encounter.Budget.CanTake(ActionType.Minor)) return null;
            if (ClassFeatures.CanDesignateQuarry(me))
            {
                var current = me.Feature.QuarryId == null ? null : enemies.FirstOrDefault(e => e.Id == me.Feature.QuarryId);
                var nearest = ClassFeatures.NearestVisibleEnemies(grid, me);
                if ((current == null || !nearest.Contains(current)) && nearest.Count > 0)
                    return CombatCommand.Quarry(nearest.OrderByDescending(e => TargetValue(grid, me, e)).ThenBy(e => e.Id, StringComparer.Ordinal).First());
            }
            var oath = SwearOath(s, me, enemies);
            if (oath != null) return oath;
            var dreamer = EffectHooks.DreamSlideTargets(grid, me).FirstOrDefault(e => Adjacent(grid, me, e) && e.CanBeForceMoved);
            if (dreamer != null) return CombatCommand.Dream(dreamer);
            var curseUse = CurseFollowUp(s, me);
            if (curseUse != null) return curseUse;
            if (me.Has(ClassFeature.WarlocksCurse) && !me.Feature.CurseDesignatedThisTurn)
            {
                var nearest = ClassFeatures.NearestVisibleEnemies(grid, me, e => !ClassFeatures.IsCursed(e));
                if (nearest.Count > 0)
                    return CombatCommand.Curse(nearest.OrderByDescending(e => TargetValue(grid, me, e)).ThenBy(e => e.Id, StringComparer.Ordinal).First());
            }
            return null;
        }

        /// <summary>
        /// The avenger's oath of enmity: sworn as soon as an enemy is in the burst, on the most valuable one, the nearest
        /// breaking ties (PHB2 p. 34). Not sworn on a minion while anything sturdier stands.
        /// </summary>
        private CombatCommand SwearOath(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            const string id = "avenger-oath-of-enmity";
            var grid = s.Grid;
            if (!me.Powers.IsRegistered(id) || !me.Powers.IsAvailable(id)) return null;
            string sworn = AvengerFeatures.OathTarget(me);
            if (sworn != null && enemies.Any(e => e.Id == sworn)) return null;
            bool sturdy = enemies.Any(e => !e.IsMinion);
            var target = enemies.Where(e => (!sturdy || !e.IsMinion) && Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e)) <= 10
                                            && Targeting.CanTarget(grid, me, e, 10))
                .OrderByDescending(e => TargetValue(grid, me, e) - 0.2 * Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e)))
                .ThenBy(e => e.Id, StringComparer.Ordinal).FirstOrDefault();
            return target == null ? null : CombatCommand.Power(id, target);
        }

        // ---- Weapons ----

        /// <summary>
        /// Heroes who fight at range keep the general weapon habits (draw the bow, load the crossbow). Melee heroes keep a melee
        /// weapon in hand: pick up the one they dropped or threw if it is within reach, else draw one.
        /// </summary>
        private CombatCommand HeroWeapons(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacent, bool ranged)
        {
            if (me.Improvised == null) return null;
            // The general habits first: with no enemy within a move, take out the ranged weapon; next to one, the melee weapon.
            var general = ManageWeapons(s, me, enemies, adjacent);
            if (general != null || ranged) return general;
            var budget = s.Encounter.Budget;
            if (!budget.CanTake(ActionType.Minor) || PowerResolver.MeleeWeaponOf(me) != null) return null;
            var grid = s.Grid;
            // Only when a melee attack is coming this turn; otherwise the ranged weapon in hand is the right one.
            if (!adjacent && enemies.Min(e => Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e))) > me.Speed + 1) return null;
            var item = grid.Items.FirstOrDefault(i => !i.Weapon.Ranged && Hands.WhyCannotPickUp(me, i, grid) == null);
            if (item != null) return CombatCommand.PickUp(item);
            var stowed = me.Stowed.FirstOrDefault(w => !w.Ranged);
            if (stowed == null) return null;
            if (Hands.FreeHands(me) < Hands.HandsFor(stowed))
            {
                var hand = me.OffHandWeapon != null ? HandSlot.Off : HandSlot.Main;
                return budget.CanTake(ActionType.Move) && !adjacent ? CombatCommand.Sheathe(hand) : CombatCommand.Drop(hand);
            }
            return CombatCommand.Draw(stowed);
        }

        // ---- Position ----

        /// <summary>
        /// A melee hero's move before attacking. Next to an enemy already: shift to flank it if that helps. Otherwise walk to the
        /// square next to the enemy most worth hitting, favouring flanking squares, defenders squares next to the enemies on their
        /// allies, and paths that provoke no opportunity attack.
        /// </summary>
        private CombatCommand MeleePosition(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            if (enemies.Any(e => InReach(grid, me, grid.PositionOf(me), e))) return FlankShift(s, me, enemies);
            var reach = Pathfinder.Reachable(grid, me, MoveMode.Walk);
            bool defender = Has(me.Role, "Defender");
            var values = enemies.ToDictionary(e => e, e => TargetValue(grid, me, e));
            PathOption best = null;
            double bestScore = double.MinValue;
            foreach (var o in reach.Values)
            {
                var next = enemies.Where(e => InReach(grid, me, o.Destination, e)).ToList();
                if (next.Count == 0) continue;
                double score = next.Max(e => values[e] + (FlankScore(grid, me, o.Destination, e) == 2 ? 1.5 + (me.Has(ClassFeature.SneakAttack) ? 3 : 0) : 0));
                score -= RiskWeight * o.Risk + 0.05 * o.Cost;
                if (defender) score += 0.5 * (next.Count - 1);
                else
                {
                    // Other heroes would rather not be ganged up on, nor stand where more enemies can close in next turn,
                    // and like to fight beside an ally.
                    score -= 0.5 * (next.Count - 1);
                    score -= ExposureWeight * enemies.Where(e => !next.Contains(e))
                        .Sum(e => Targeting.Range(grid, BattleGrid.SpaceAt(me, o.Destination), grid.SpaceOf(e)) <= 3 ? (e.IsMinion ? 0.5 : 1) : 0);
                    if (next.Any(e => grid.Combatants.Any(a => a != me && a.IsAllyOf(me) && CombatSession.IsUp(a) && Adjacent(grid, a, e)))) score += AllyNearWeight;
                }
                if (score > bestScore || (score == bestScore && best != null && Tie(o, best)))
                {
                    bestScore = score;
                    best = o;
                }
            }
            return best == null ? null : CombatCommand.Move(best.Path);
        }

        /// <summary>Whether a melee attack from <paramref name="at"/> reaches the enemy: next to it, and not around a wall's corner.</summary>
        private static bool InReach(BattleGrid grid, Combatant me, GridPos at, Combatant e) =>
            Targeting.Range(grid, BattleGrid.SpaceAt(me, at), grid.SpaceOf(e)) <= Math.Max(1, me.Reach);

        private static bool Tie(PathOption a, PathOption b) =>
            a.Destination.Y < b.Destination.Y || (a.Destination.Y == b.Destination.Y && a.Destination.X < b.Destination.X);

        /// <summary>Next to an enemy but not flanking any: shift one square to flank the best target, staying next to it.</summary>
        private CombatCommand FlankShift(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var here = grid.PositionOf(me);
            var adjacent = enemies.Where(e => InReach(grid, me, here, e)).ToList();
            if (adjacent.Count == 0 || adjacent.Any(e => FlankScore(grid, me, here, e) == 2)) return null;
            var target = adjacent.OrderByDescending(e => TargetValue(grid, me, e)).ThenBy(e => e.Id, StringComparer.Ordinal).First();
            var spot = Pathfinder.Reachable(grid, me, MoveMode.Shift).Values
                .Where(o => InReach(grid, me, o.Destination, target) && FlankScore(grid, me, o.Destination, target) == 2)
                .OrderBy(o => o.Cost).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).FirstOrDefault();
            return spot == null ? null : CombatCommand.Move(spot.Path, MoveMode.Shift);
        }

        /// <summary>Shift out of every enemy's reach, to a square with a shot if there is one.</summary>
        private CombatCommand StepOutOfMelee(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            if (!enemies.Any(e => Adjacent(grid, me, e))) return null;
            var spot = Pathfinder.Reachable(grid, me, MoveMode.Shift).Values
                .Where(o => !enemies.Any(e => AdjacentAt(grid, me, o.Destination, e)))
                .OrderByDescending(o => HasShotFrom(grid, me, o.Destination, enemies) ? 1 : 0)
                .ThenByDescending(o => NearestEnemy(grid, me, o.Destination, enemies))
                .ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).FirstOrDefault();
            return spot == null ? null : CombatCommand.Move(spot.Path, MoveMode.Shift);
        }

        /// <summary>After attacking, still in melee and unable to shift away: walk off if no opportunity attack is risked.</summary>
        private static CombatCommand WalkOutOfMelee(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var o = Pathfinder.Reachable(grid, me, MoveMode.Walk).Values
                .Where(x => x.Risk == 0 && !enemies.Any(e => AdjacentAt(grid, me, x.Destination, e)))
                .OrderByDescending(x => NearestEnemy(grid, me, x.Destination, enemies)).ThenBy(x => x.Cost).FirstOrDefault();
            return o == null ? null : CombatCommand.Move(o.Path);
        }

        private static bool HasShotFrom(BattleGrid grid, Combatant me, GridPos at, List<Combatant> enemies)
        {
            var shots = RangedAttacks(me);
            return shots.Any(p => enemies.Any(e => CanTargetFrom(grid, me, at, p, e)));
        }

        private static List<PowerDefinition> RangedAttacks(Combatant me) =>
            me.PowerDefinitions.Where(p => p.Attack != null && !p.IsBullRush && !p.IsTriggered && me.Powers.IsAvailable(p.Id)
                                           && (p.Range.AttackKind == AttackKind.Ranged || p.Range.Kind == RangeKind.MeleeOrRangedWeapon)
                                           && (p.Range.Kind != RangeKind.RangedWeapon && p.Range.Kind != RangeKind.MeleeOrRangedWeapon || PowerResolver.RangedWeaponOf(me) != null))
                .ToList();

        /// <summary>
        /// A square for a hero who fights at range: out of every enemy's reach, with a shot at the enemy most worth hitting,
        /// far enough from the enemies, without opportunity attacks, and (for leaders) within 5 squares of hurt allies.
        /// <paramref name="onlyWithoutShot"/>: only move when there is no shot from here.
        /// </summary>
        private CombatCommand FiringPosition(CombatSession s, Combatant me, List<Combatant> enemies, bool onlyWithoutShot)
        {
            var grid = s.Grid;
            var here = grid.PositionOf(me);
            if (onlyWithoutShot && HasShotFrom(grid, me, here, enemies)) return null;
            var shots = RangedAttacks(me);
            var values = enemies.ToDictionary(e => e, e => TargetValue(grid, me, e));
            bool leader = Has(me.Role, "Leader");
            PathOption best = null;
            double bestScore = double.MinValue;
            foreach (var o in Pathfinder.Reachable(grid, me, MoveMode.Walk).Values)
            {
                if (enemies.Any(e => AdjacentAt(grid, me, o.Destination, e))) continue;
                var targets = enemies.Where(e => shots.Any(p => CanTargetFrom(grid, me, o.Destination, p, e))).ToList();
                double score = targets.Count == 0 ? -10 - 0.5 * NearestEnemyPath(grid, me, o.Destination, enemies) : targets.Max(e => values[e]);
                score += Math.Min(4, NearestEnemy(grid, me, o.Destination, enemies)) * 0.75 - 4 * o.Risk - 0.05 * o.Cost;
                if (leader)
                    score -= 0.5 * grid.Combatants.Count(a => a != me && a.IsAllyOf(me) && a.HitPoints.IsBloodied && grid.IsPlaced(a)
                                                              && Targeting.Range(grid, BattleGrid.SpaceAt(me, o.Destination), grid.SpaceOf(a)) > 5);
                if (score > bestScore || (score == bestScore && best != null && Tie(o, best)))
                {
                    bestScore = score;
                    best = o;
                }
            }
            if (best == null || best.Destination.Equals(here)) return null;
            return CombatCommand.Move(best.Path);
        }

        /// <summary>After attacking from range: back off from enemies that could reach it, keeping a shot and risking nothing.</summary>
        private CombatCommand KeepAway(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var here = grid.PositionOf(me);
            int now = NearestEnemy(grid, me, here, enemies);
            if (now >= 4) return null;
            var o = Pathfinder.Reachable(grid, me, MoveMode.Walk).Values
                .Where(x => x.Risk == 0 && NearestEnemy(grid, me, x.Destination, enemies) > now && HasShotFrom(grid, me, x.Destination, enemies))
                .Where(x => !Has(me.Role, "Leader") || grid.Combatants.Where(a => a != me && a.IsAllyOf(me) && grid.IsPlaced(a) && a.HitPoints.State != LifeState.Dead)
                    .All(a => Targeting.Range(grid, BattleGrid.SpaceAt(me, x.Destination), grid.SpaceOf(a)) <= 5))
                .OrderByDescending(x => Math.Min(5, NearestEnemy(grid, me, x.Destination, enemies))).ThenBy(x => x.Cost)
                .ThenBy(x => x.Destination.Y).ThenBy(x => x.Destination.X).FirstOrDefault();
            return o == null ? null : CombatCommand.Move(o.Path);
        }
    }
}
