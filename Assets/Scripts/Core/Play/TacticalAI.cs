using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;

namespace DnD4e.Core.Play
{
    /// <summary>
    /// The computer's turns (Brief 06 §3.6, D8). Deterministic and simple, steered by the creature's role
    /// (03 "Monster Roles in Detail (DMG pp. 54–55)"): artillery keeps its distance and shoots, skirmishers shift before
    /// they strike, soldiers and minions close in and fight, preferring a flanking square. It only issues commands a
    /// player could, so the rules treat both alike. Also usable for the party, for automatic play in tests.
    /// </summary>
    public sealed partial class TacticalAI : ICombatDecisions
    {
        private readonly HashSet<string> _refused = new HashSet<string>();
        private (Combatant who, int round) _turn;
        private IReadOnlyList<GridPos> _plannedShift;

        public CombatCommand ChooseCommand(CombatSession s, Combatant me)
        {
            _lastGrid = s.Grid;
            _deploying = false;
            if (_turn.who != me || _turn.round != s.Encounter.Round)
            {
                _turn = (me, s.Encounter.Round);
                _refused.Clear();
            }
            var cmd = Decide(s, me);
            return cmd != null && !_refused.Contains(cmd.ToString()) ? cmd : CombatCommand.EndTurn();
        }

        public void CommandRefused(CombatSession s, Combatant active, CombatCommand command, string reason) =>
            _refused.Add(command.ToString());

        /// <summary>The computer never delays; a creature handed to it mid-delay steps back in at once.</summary>
        public bool ReturnFromDelay(CombatSession s, Combatant delayer) => true;

        /// <summary>
        /// First aid on an adjacent dying ally (Brief 09 P6): its second wind if it has one (DC 10, and it gets back up),
        /// otherwise stabilize it.
        /// </summary>
        private static CombatCommand FirstAidForDying(BattleGrid grid, Combatant me)
        {
            if (me.HealSkill == null) return null;
            var dying = grid.Combatants.Where(a => a != me && a.IsAllyOf(me) && a.HitPoints.NeedsDeathSave && FirstAid.Problem(grid, me, a) == null)
                .OrderByDescending(a => a.HitPoints.DeathSaveFailures).FirstOrDefault();
            if (dying == null) return null;
            var tasks = FirstAid.Tasks(dying);
            return CombatCommand.FirstAid(dying, tasks.Contains(FirstAidTask.SecondWind) ? FirstAidTask.SecondWind : FirstAidTask.Stabilize);
        }

        private CombatCommand Decide(CombatSession s, Combatant me)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            var enemies = Enemies(grid, me);
            if (enemies.Count == 0 || budget == null) return CombatCommand.EndTurn();
            if (me.Conditions.Has(Condition.Prone)) return budget.CanTake(ActionType.Move) ? CombatCommand.StandUp() : null;
            // Heroes play by their own tactics (TacticalAI.Heroes.cs); monsters keep the role-based ones below.
            if (me.Side == Scenario.PartySide) return DecideHero(s, me, enemies);

            bool artillery = me.Role.IndexOf("Artillery", StringComparison.OrdinalIgnoreCase) >= 0;
            bool adjacentToEnemy = enemies.Any(e => Adjacent(grid, me, e));

            // Close quarters: a rogue in this creature's space is shaken off.
            if (budget.CanTake(ActionType.Standard) && me.PowerDefinitions.Any(p => p.Id == CloseQuarters.ShakeOffId))
            {
                var rider = grid.Combatants.FirstOrDefault(r => grid.HostOf(r) == me);
                var shake = rider == null ? null : CombatCommand.Power(CloseQuarters.ShakeOffId, rider);
                if (shake != null && !_refused.Contains(shake.ToString())) return shake;
            }

            // Grabbed: attack first if there is something to attack; otherwise use the move action to escape (RC p. 243).
            if (Grabs.GrabsOn(me).Any() && budget.CanTake(ActionType.Move)
                && (!budget.CanTake(ActionType.Standard) || BestAttack(s, me, enemies, artillery) == null))
                return CombatCommand.Escape();
            // Hiding: an archer with nothing left to do but move, out of reach, tucks itself out of sight (RC pp. 152-154).
            if (me.Side == Scenario.MonsterSide && budget.CanTake(ActionType.Move) && !budget.CanTake(ActionType.Standard) && !adjacentToEnemy
                && (me.Sniper || me.Ambusher) && !Stealth.IsHidden(s.Combatants, me)
                && Stealth.HideCandidates(grid, s.Combatants, me).Any())
                return CombatCommand.Hide();

            // Hunter's Quarry and Warlock's Curse cost a minor action the AI rarely needs otherwise.
            if (s.Encounter.Budget.CanTake(ActionType.Minor))
            {
                if (me.Has(ClassFeature.HuntersQuarry) && !me.Feature.QuarryDesignatedThisTurn)
                {
                    var current = me.Feature.QuarryId == null ? null : enemies.FirstOrDefault(e => e.Id == me.Feature.QuarryId);
                    var nearest = ClassFeatures.NearestVisibleEnemies(grid, me);
                    if ((current == null || !nearest.Contains(current)) && nearest.Count > 0)
                        return CombatCommand.Quarry(nearest.OrderBy(e => e.HitPoints.Current).First());
                }
                // Curse of the dark dream: slide a dreaming enemy out of reach.
                var dreamer = EffectHooks.DreamSlideTargets(grid, me).FirstOrDefault(e => Adjacent(grid, me, e) && e.CanBeForceMoved);
                if (dreamer != null) return CombatCommand.Dream(dreamer);
                var curseUse = CurseFollowUp(s, me);
                if (curseUse != null) return curseUse;
                if (me.Has(ClassFeature.WarlocksCurse) && !me.Feature.CurseDesignatedThisTurn)
                {
                    var nearest = ClassFeatures.NearestVisibleEnemies(grid, me, e => !ClassFeatures.IsCursed(e));
                    if (nearest.Count > 0)
                        return CombatCommand.Curse(nearest.OrderBy(e => e.HitPoints.Current).First());
                }
            }
            var feature = FeaturePower(s, me, enemies, adjacentToEnemy);
            if (feature != null) return feature;
            var weapons = ManageWeapons(s, me, enemies, adjacentToEnemy);
            if (weapons != null) return weapons;

            // Artillery steps out of melee before shooting.
            if (artillery && adjacentToEnemy && budget.CanTake(ActionType.Minor))
            {
                var shift = ShiftPower(me, ActionType.Minor);
                var path = shift != null ? PlanShift(grid, me, shift, p => !enemies.Any(e => AdjacentAt(grid, me, p, e)), p => -NearestEnemy(grid, me, p, enemies)) : null;
                if (path != null) return UseShift(shift, path);
            }

            // A monster in a damaging zone or wall gets out first if it can still attack from where it lands.
            if (budget.CanTake(ActionType.Standard))
            {
                var out1 = LeaveHazard(s, me, enemies, keepAttack: true);
                if (out1 != null) return out1;
            }

            if (budget.CanTake(ActionType.Standard))
            {
                // A skirmisher whose attack grows with each square shifted shifts first (MV Kobold Quickblade).
                if (GainsFromShifting(me))
                {
                    var target = BestTarget(grid, me, enemies, melee: true);
                    if (target != null && Adjacent(grid, me, target) && budget.CanTake(ActionType.Minor))
                    {
                        var shift = ShiftPower(me, ActionType.Minor);
                        var path = shift != null ? PlanShift(grid, me, shift, p => AdjacentAt(grid, me, p, target), p => FlankScore(grid, me, p, target)) : null;
                        if (path != null) return UseShift(shift, path);
                    }
                }

                var aid = FirstAidForDying(grid, me);
                if (aid != null) return aid;
                var zones = UseZones(s, me, enemies);
                if (zones != null) return zones;
                // A monster that is better off charging (orc: charge damage; zombie: rush) charges a distant enemy it can reach.
                var charge = !adjacentToEnemy ? ChargeFor(s, me, enemies) : null;
                if (charge != null && !_refused.Contains(charge.ToString())) return charge;
                // A monster whose melee attack hits harder than its thrown or shot one closes in first (MV Goblin Cutthroat,
                // Common Bandit, Decrepit Skeleton), rather than throwing from where it stands.
                if (!artillery && !adjacentToEnemy && budget.CanTake(ActionType.Move) && PrefersMelee(me))
                {
                    var closeIn = Approach(s, me, enemies, artillery);
                    if (closeIn != null && !_refused.Contains(closeIn.ToString())) return closeIn;
                }
                // Phalanx movement: when it lets the hobgoblin and its neighbours flank an adjacent enemy.
                if (adjacentToEnemy && budget.CanTake(ActionType.Move) && me.Powers.IsRegistered("phalanx-movement") && me.Powers.IsAvailable("phalanx-movement")
                    && AttackShift(me, 1) != null && PowerResolver.CheckUse(grid, me, me.PowerDefinition("phalanx-movement"), Array.Empty<Combatant>()) == null)
                    return CombatCommand.Power("phalanx-movement");
                // A leader that shifts its allies into the fight (MV Hobgoblin Commander's tactical deployment).
                if (budget.CanTake(ActionType.Minor))
                {
                    var deploy = DeploymentFor(s, me, enemies);
                    if (deploy != null) { _deploying = true; return CombatCommand.Power(deploy.Id); }
                }
                // A minor-action self-buff that adds damage (MV Duergar Guard's infernal anger) is used when an enemy is adjacent.
                if (adjacentToEnemy && budget.CanTake(ActionType.Minor))
                {
                    var buff = me.PowerDefinitions.FirstOrDefault(p => p.Attack == null && !p.IsTriggered && p.Action == PowerAction.Minor
                                                                       && p.Target.Kind == TargetKind.Self && me.Powers.IsAvailable(p.Id)
                                                                       && p.Effect.Any(st => st.Kind == StepKind.DamageModifier && st.Applies == StepTarget.User));
                    if (buff != null) return CombatCommand.Power(buff.Id);
                }
                var minor = MinorMonsterPower(s, me, enemies, adjacentToEnemy);
                if (minor != null) return minor;
                var attack = BestAttack(s, me, enemies, artillery);
                if (attack != null) return attack;

                if (budget.CanTake(ActionType.Move)) return Approach(s, me, enemies, artillery);
                return null;
            }

            // Sustaining zones needs no standard action.
            var sustain = UseZones(s, me, enemies);
            if (sustain != null) return sustain;
            // After attacking: a monster still in a damaging zone gets out.
            var flee = LeaveHazard(s, me, enemies, keepAttack: false);
            if (flee != null) return flee;
            // Artillery that is still in melee moves away when it safely can.
            if (artillery && adjacentToEnemy && budget.CanTake(ActionType.Move))
            {
                var options = NoWorse(grid, me, Paths(grid, me, MoveMode.Walk).Values)
                    .Where(o => o.Risk == 0 && !enemies.Any(e => AdjacentAt(grid, me, o.Destination, e)))
                    .OrderByDescending(o => NearestEnemy(grid, me, o.Destination, enemies)).FirstOrDefault();
                if (options != null) return CombatCommand.Move(options.Path);
            }
            return MoveZones(s, me);
        }

        /// <summary>
        /// A hero's weapons (Brief 08 G11): load a crossbow; take out the ranged weapon when no enemy is in reach (archers
        /// always), and the melee weapon when an enemy is adjacent (not archers). Weapons in the way are dropped (free),
        /// so that the one minor action goes to drawing.
        /// </summary>
        /// <summary>
        /// Minor-action class powers worth using before attacking: divine challenge on the nearest enemy (unless one is already
        /// challenged and adjacent), divine strength or divine fortune when an enemy is adjacent, lay on hands on a bloodied
        /// adjacent ally.
        /// </summary>
        private CombatCommand FeaturePower(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacentToEnemy)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            bool Ready(string id, ActionType action, params Combatant[] targets) =>
                me.Powers.IsRegistered(id) && me.Powers.IsAvailable(id) && budget.CanTake(action)
                && PowerResolver.CheckUse(grid, me, me.PowerDefinitions.First(p => p.Id == id), targets) == null;

            const string challenge = "paladin-divine-challenge";
            if (me.Powers.IsRegistered(challenge) && !enemies.Any(e => e.MarkedBy == me.Id && Adjacent(grid, me, e)))
            {
                var nearest = enemies.OrderBy(e => Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e))).FirstOrDefault();
                // Only an enemy the paladin will engage this turn: adjacent, or within a move.
                bool engage = nearest != null && (Adjacent(grid, me, nearest)
                    || (budget.CanTake(ActionType.Move) && Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(nearest)) <= me.Speed + 1));
                if (engage && nearest.MarkedBy != me.Id && Ready(challenge, ActionType.Minor, nearest)) return CombatCommand.Power(challenge, nearest);
            }
            const string layOnHands = "paladin-lay-on-hands";
            if (me.Powers.IsRegistered(layOnHands))
            {
                var hurt = grid.Combatants.Where(a => a.IsAllyOf(me) && a.HitPoints.IsBloodied && a.HitPoints.State != LifeState.Dead
                                                      && (a == me || Adjacent(grid, me, a)))
                    .OrderBy(a => a.HitPoints.Current).FirstOrDefault();
                if (hurt != null && me.HitPoints.SurgesRemaining > 1 && Ready(layOnHands, ActionType.Minor, hurt)) return CombatCommand.Power(layOnHands, hurt);
            }
            // Racial utilities (01a_races.md): dwarven resilience when bloodied, fey step out of melee, knack for success
            // for an ally under a save-ends effect.
            const string resilience = "dwarf-dwarven-resilience";
            if (me.HitPoints.IsBloodied && Ready(resilience, ActionType.Minor)) return CombatCommand.Power(resilience);
            // PHB2 races: a shifter shifts when bloodied; a goliath braces with enemies on it.
            foreach (var shifting in new[] { RacesInCombat.LongtoothPower, RacesInCombat.RazorclawPower })
                if (me.HitPoints.IsBloodied && Ready(shifting, ActionType.Minor)) return CombatCommand.Power(shifting);
            if (adjacentToEnemy && me.HitPoints.IsBloodied && Ready(RacesInCombat.StoneEndurancePower, ActionType.Minor))
                return CombatCommand.Power(RacesInCombat.StoneEndurancePower);
            const string feyStep = "eladrin-fey-step";
            bool artilleryMe = me.Role.IndexOf("Artillery", StringComparison.OrdinalIgnoreCase) >= 0 || me.Role.IndexOf("Controller", StringComparison.OrdinalIgnoreCase) >= 0;
            if (adjacentToEnemy && (artilleryMe || me.HitPoints.IsBloodied) && Ready(feyStep, ActionType.Move)) return CombatCommand.Power(feyStep);
            const string knack = "half-elf-knack-for-success";
            if (me.Powers.IsRegistered(knack))
            {
                var stuck = grid.Combatants.FirstOrDefault(a => a.IsAllyOf(me) && CombatSession.IsUp(a)
                    && a.Effects.Any(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial) && Ready(knack, ActionType.Minor, a));
                if (stuck != null) return CombatCommand.Power(knack, stuck);
            }
            if (adjacentToEnemy && budget.CanTake(ActionType.Standard))
                foreach (var id in new[] { "paladin-divine-strength", "cleric-divine-fortune" })
                {
                    var p = me.PowerDefinitions.FirstOrDefault(x => x.Id == id);
                    if (p != null && Ready(id, p.Action == PowerAction.Free ? ActionType.Free : ActionType.Minor)) return CombatCommand.Power(id);
                }
            return null;
        }

        private CombatCommand ManageWeapons(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacentToEnemy)
        {
            if (me.Improvised == null) return null; // monsters attack with their powers
            var budget = s.Encounter.Budget;
            if (!budget.CanTake(ActionType.Minor)) return null;
            if (Hands.Unloaded(me) != null && Hands.WhyCannotLoad(me) == null) return CombatCommand.Load();

            bool archer = me.Has(ClassFeature.ArcherFightingStyle);
            var grid = s.Grid;
            WeaponDefinition want = null;
            var held = Hands.HeldRangedWeapon(me);
            // A held thrown weapon is worth swapping for a carried bow or sling, so as not to throw it away.
            if ((held == null || (Hands.IsThrown(held) && me.Stowed.Any(w => w.Ranged))) && !(adjacentToEnemy && !archer))
            {
                int nearest = enemies.Min(e => Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(e)));
                if (archer || nearest > me.Speed + 1)
                    want = me.Stowed.FirstOrDefault(w => w.Ranged) ?? (held == null ? me.Stowed.FirstOrDefault(Hands.IsThrown) : null);
            }
            else if (adjacentToEnemy && !archer && PowerResolver.MeleeWeaponOf(me) == null)
                want = me.Stowed.FirstOrDefault(w => !w.Ranged);
            // A one-handed load weapon (a sling) needs the other hand free too.
            int needed = Hands.IsLoadWeapon(want) ? 2 : Hands.HandsFor(want);
            if (want == null || (me.Shield != null ? 1 : 2) < needed) return null;
            if (Hands.FreeHands(me) < needed)
            {
                var hand = me.OffHandWeapon != null ? HandSlot.Off : HandSlot.Main;
                // Put the weapon away when a second minor action (the move action) is left for drawing; otherwise drop it.
                return budget.CanTake(ActionType.Move) ? CombatCommand.Sheathe(hand) : CombatCommand.Drop(hand);
            }
            return CombatCommand.Draw(want);
        }

        private CombatCommand BestAttack(CombatSession s, Combatant me, List<Combatant> enemies, bool artillery)
        {
            var powers = me.PowerDefinitions
                .Where(p => p.Attack != null && !p.IsBullRush && !p.IsTriggered && me.Powers.IsAvailable(p.Id)
                            && !(me.Side == Scenario.MonsterSide && p.Maneuver != null && p.Maneuver.Charge) // used by ChargeFor
                            && s.Encounter.Budget.CanTake(Encounter.ToActionType(p.Action)))
                .OrderBy(p => artillery && p.Range.AttackKind != AttackKind.Ranged ? 1 : 0)
                // A monster next to an enemy doesn't throw or shoot when it can strike: that would provoke (the cutthroat's dagger).
                .ThenBy(p => !artillery && me.Side == Scenario.MonsterSide && enemies.Any(e => Adjacent(s.Grid, me, e))
                             && p.Range.AttackKind != AttackKind.Melee ? 1 : 0)
                .ThenBy(p => p.Usage == PowerUsage.AtWill ? 1 : 0)
                .ThenBy(p => p.UsesPerEncounter > 0 ? 0 : 1)
                .ThenBy(p => p.BasicAttack ? 1 : 0)
                .ThenBy(p => p.Requirement != RequirementKind.None ? 0 : 1)
                .ToList();
            var ordered = enemies.OrderByDescending(e => e.HitPoints.IsBloodied)
                .ThenBy(e => GridGeometry.PlainDistance(s.Grid.SpaceOf(me), s.Grid.SpaceOf(e)))
                .ThenBy(e => e.Id, StringComparer.Ordinal).ToList();
            foreach (var p in powers)
            {
                if (PowerResolver.UsesArea(p))
                {
                    var area = BestArea(s.Grid, me, p);
                    if (area != null) return CombatCommand.PowerInArea(p.Id, area.Value);
                    continue;
                }
                foreach (var t in ordered)
                    if (PowerResolver.CheckUse(s.Grid, me, p, new[] { t }) == null)
                        return CombatCommand.Power(p.Id, t);
            }
            return null;
        }

        /// <summary>A blast or burst worth using: one that catches at least two enemies and no ally (the most enemies first).</summary>
        private static GridRect? BestArea(BattleGrid grid, Combatant me, PowerDefinition p)
        {
            GridRect? best = null;
            int bestCount = 1;
            foreach (var area in PowerResolver.AreaChoices(grid, me, p))
            {
                var caught = PowerResolver.AreaTargets(grid, me, p, area);
                if (caught.Any(c => c.IsAllyOf(me))) continue;
                int count = caught.Count(c => c.HitPoints.State == LifeState.Conscious);
                if (count > bestCount && PowerResolver.CheckUse(grid, me, p, caught, area) == null)
                {
                    best = area;
                    bestCount = count;
                }
            }
            return best;
        }

        /// <summary>
        /// The computer's zones and conjurations: sustain them (minor action); attack with a flaming sphere when an enemy is
        /// next to it (standard action); conjure a guardian next to an enemy (standard action).
        /// </summary>
        private CombatCommand UseZones(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var grid = s.Grid;
            var budget = s.Encounter.Budget;
            foreach (var z in grid.Zones.Where(z => z.Owner == me).ToList())
            {
                if (z.CanSustain && budget.CanTake(Encounter.ToActionType(z.Def.SustainAction.Value)) && WorthSustaining(grid, me, z))
                {
                    // A zone that moves when sustained (vexing cloud) goes where it covers the most enemies.
                    if (z.Def.MoveOnSustain)
                    {
                        int now = EnemiesIn(grid, me, z.Area);
                        var best = Zones.AreaMoveOrigins(grid, z)
                            .OrderByDescending(o => EnemiesIn(grid, me, new GridRect(o.X, o.Y, z.Area.Width, z.Area.Height)))
                            .ThenBy(o => o.Y).ThenBy(o => o.X).FirstOrDefault();
                        if (EnemiesIn(grid, me, new GridRect(best.X, best.Y, z.Area.Width, z.Area.Height)) > now) return CombatCommand.SustainAndMove(z, best);
                    }
                    return CombatCommand.Sustain(z);
                }
                if (Zones.CanAttackNow(grid, z) && budget.CanTake(Encounter.ToActionType(z.Def.AttackAction.Value)))
                {
                    var target = Zones.AttackTargets(grid, z).Where(t => !t.IsAllyOf(me) && t.HitPoints.State == LifeState.Conscious)
                        .OrderBy(t => t.HitPoints.Current).FirstOrDefault();
                    if (target != null) return CombatCommand.ZoneAttack(z, target);
                }
            }
            // An area zone without an attack that hinders enemies (vexing cloud): over at least two enemies.
            if (budget.CanTake(ActionType.Standard))
                foreach (var p in me.PowerDefinitions.Where(p => p.Attack == null && !p.IsTriggered && me.Powers.IsAvailable(p.Id) && PowerResolver.UsesArea(p)
                                                                 && Encounter.ToActionType(p.Action) == ActionType.Standard
                                                                 && p.Effect.Any(st => st.Kind == StepKind.Zone && st.Zone != null && st.Zone.EnemyAttackPenalty > 0)))
                {
                    var area = PowerResolver.AreaChoices(grid, me, p).OrderByDescending(a => EnemiesIn(grid, me, a)).FirstOrDefault();
                    if (EnemiesIn(grid, me, area) >= 2 && PowerResolver.CheckUse(grid, me, p, PowerResolver.AreaTargets(grid, me, p, area), area) == null)
                        return CombatCommand.PowerInArea(p.Id, area);
                }
            if (budget.CanTake(ActionType.Standard))
                foreach (var p in me.PowerDefinitions.Where(p => p.Target.Kind == TargetKind.None && !p.IsTriggered && me.Powers.IsAvailable(p.Id)
                                                                 && PowerResolver.ConjurationOf(p) != null && Encounter.ToActionType(p.Action) == ActionType.Standard))
                {
                    var def = PowerResolver.ConjurationOf(p);
                    if (Zones.PlacementSquares(grid, me, p).Any(q => SquareScore(grid, me, def, q) >= 2)
                        && PowerResolver.CheckUse(grid, me, p, Array.Empty<Combatant>()) == null)
                        return CombatCommand.Power(p.Id);
                }
            return null;
        }

        /// <summary>A hero lets a wall, fog or damaging zone lapse once no enemy is left in it (a sustained attack or the fire
        /// would only catch friends).</summary>
        private static bool WorthSustaining(BattleGrid grid, Combatant me, PowerZone z) =>
            me.Side != Scenario.PartySide || z.Conjuration || (z.Def.EnterOrStartDamage == null && !z.Def.Wall)
            || z.Def.DamageEnemiesOnly || EnemiesIn(grid, me, z.Area) > 0;

        private static int EnemiesIn(BattleGrid grid, Combatant me, GridRect area) =>
            Enemies(grid, me).Count(e => grid.SpaceOf(e).Squares().Any(area.Contains));

        /// <summary>After its attack, the computer moves a conjuration next to more enemies (move action).</summary>
        private static CombatCommand MoveZones(CombatSession s, Combatant me)
        {
            var grid = s.Grid;
            foreach (var z in grid.Zones.Where(z => z.Owner == me && Zones.CanMoveNow(grid, z) && z.Conjuration && z.Def.Count <= 1).ToList()) // a cloud that fills an area (stinking cloud) isn't moved by the computer yet
            {
                if (!s.Encounter.Budget.CanTake(Encounter.ToActionType(z.Def.MoveAction))) continue;
                int now = SquareScore(grid, me, z.Def, z.Area.Origin);
                var best = Zones.MoveDestinations(grid, z).Where(q => Targeting.Range(grid, grid.SpaceOf(me), GridRect.Square(q)) <= Math.Max(1, z.Power.Range.Distance)
                                                                       && GridGeometry.LineOfEffect(grid, grid.SpaceOf(me), GridRect.Square(q)))
                    .OrderByDescending(q => SquareScore(grid, me, z.Def, q)).ThenBy(q => q.Y).ThenBy(q => q.X).FirstOrDefault();
                if (SquareScore(grid, me, z.Def, best) > now) return CombatCommand.MoveZone(z, best);
            }
            return null;
        }

        /// <summary>
        /// A charge (Ref: 02 §9 Charge): a standard action to move up to speed in a straight line and make a melee basic attack
        /// (+1). Only monsters with a reason to (a longer charge, charge damage, or a charge power such as the zombie's rush)
        /// do it, and only along a path that provokes nothing.
        /// </summary>
        private CombatCommand ChargeFor(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            if (!s.Encounter.Budget.CanTake(ActionType.Standard) || me.Conditions.Has(Condition.Prone)) return null;
            var rush = me.PowerDefinitions.FirstOrDefault(p => p.Maneuver != null && p.Maneuver.Charge && p.Attack != null && !p.IsTriggered
                                                               && me.Powers.IsAvailable(p.Id));
            // A monster whose melee basic attack hits harder on a charge (MV Sabertooth Tiger) charges too.
            bool chargeHits = me.MeleeBasicAttack != null && me.MeleeBasicAttack.Hit.Any(st => st.Kind == StepKind.Conditional && st.When == StepCondition.UserCharged);
            if (rush == null && ((me.ChargeSpeedBonus <= 0 && !chargeHits) || me.MeleeBasicAttack == null)) return null;
            var grid = s.Grid;
            var start = grid.PositionOf(me);
            foreach (var e in enemies.OrderBy(e => GridGeometry.PlainDistance(grid.SpaceOf(me), grid.SpaceOf(e))).ThenBy(e => e.Id, StringComparer.Ordinal))
            {
                var option = Paths(grid, me, MoveMode.Charge, 0, e).Values
                    .Where(o => o.Risk == 0 && o.Path.Count >= 2 && (!Wary(grid, me) || TotalHarm(grid, me, o) == 0)
                                && GridGeometry.PlainDistance(BattleGrid.SpaceAt(me, start), BattleGrid.SpaceAt(me, o.Destination)) >= 2
                                && CanTargetFrom(grid, me, o.Destination, rush ?? me.MeleeBasicAttack, e))
                    .OrderBy(o => o.Cost).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X).FirstOrDefault();
                if (option == null) continue;
                if (rush != null) { _plannedCharge = option.Path; return CombatCommand.Power(rush.Id, e); }
                return CombatCommand.Charge(option.Path, e);
            }
            return null;
        }

        private IReadOnlyList<GridPos> _plannedCharge;
        private bool _deploying;

        /// <summary>A ready power that shifts the user's allies within N squares (tactical deployment), when at least one of them
        /// is out of the fight and a shift would put it next to an enemy.</summary>
        private PowerDefinition DeploymentFor(CombatSession s, Combatant me, List<Combatant> enemies)
        {
            var power = me.PowerDefinitions.FirstOrDefault(p => !p.IsTriggered && p.Action == PowerAction.Minor && p.Attack == null
                && me.Powers.IsAvailable(p.Id) && p.Effect.Any(st => st.Kind == StepKind.Shift && st.Applies == StepTarget.Allies));
            if (power == null) return null;
            var step = power.Effect.First(st => st.Kind == StepKind.Shift && st.Applies == StepTarget.Allies);
            var grid = s.Grid;
            bool useful = grid.Combatants.Any(a => a != me && a.IsAllyOf(me) && a.HitPoints.State == LifeState.Conscious && grid.IsPlaced(a)
                && Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(a)) <= step.Within && DeploymentShift(grid, a, step.Distance) != null);
            return useful ? power : null;
        }

        /// <summary>Where an ally out of melee shifts to when deployed: the square next to an enemy that flanks best.</summary>
        private static IReadOnlyList<GridPos> DeploymentShift(BattleGrid grid, Combatant mover, int distance)
        {
            if (distance < 1 || !mover.CanShift || mover.Role.IndexOf("Artillery", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            var enemies = Enemies(grid, mover);
            if (enemies.Count == 0 || enemies.Any(e => Adjacent(grid, mover, e))) return null;
            return NoWorse(grid, mover, Paths(grid, mover, MoveMode.Shift, distance - 1).Values)
                .Where(o => o.Path.Count <= distance && enemies.Any(e => AdjacentAt(grid, mover, o.Destination, e)))
                .OrderByDescending(o => enemies.Max(e => AdjacentAt(grid, mover, o.Destination, e) ? FlankScore(grid, mover, o.Destination, e) : 0))
                .ThenBy(o => o.Path.Count).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X)
                .FirstOrDefault()?.Path;
        }

        /// <summary>
        /// Minor-action powers of a monster that need no attack roll: a burst that hurts and marks every adjacent enemy (MV Gnoll Blood
        /// Caller's blood frenzy) when one is next to it, and a bite taken out of an adjacent ally to heal (MV Gnoll Gorger's gorge)
        /// when the gnoll has lost at least as much as the bite heals and the ally can spare it.
        /// </summary>
        private CombatCommand MinorMonsterPower(CombatSession s, Combatant me, List<Combatant> enemies, bool adjacentToEnemy)
        {
            if (me.Side != Scenario.MonsterSide || !s.Encounter.Budget.CanTake(ActionType.Minor)) return null;
            var grid = s.Grid;
            foreach (var p in me.PowerDefinitions.Where(x => !x.IsTriggered && x.Attack == null && x.Action == PowerAction.Minor && me.Powers.IsAvailable(x.Id)))
            {
                if (p.Range.Kind == RangeKind.CloseBurst && p.Target.Kind == TargetKind.EachEnemy && p.Effect.Any(st => st.Kind == StepKind.Damage) && adjacentToEnemy)
                {
                    var area = PowerResolver.AreaChoices(grid, me, p).FirstOrDefault();
                    if (area.Width > 0 && PowerResolver.CheckUse(grid, me, p, PowerResolver.AreaTargets(grid, me, p, area), area) == null)
                        return CombatCommand.PowerInArea(p.Id, area);
                }
                else if (p.Effect.Any(st => st.Kind == StepKind.Hook && (st.Hook == EffectHook.DamagedWhenAttacks || st.Hook == EffectHook.DamagedWhenAttacksOthers)))
                {
                    // Warding curse, demonic challenge: put it on an enemy that doesn't carry it yet (the nearest one in range).
                    var hook = p.Effect.First(st => st.Kind == StepKind.Hook).Hook;
                    var foe = grid.Combatants.Any(c => c.HitPoints.State != LifeState.Dead && c.Effects.Any(x => x.Hook == hook && x.SourceId == me.Id)) ? null // one curse or mark at a time: it lasts to the end of the encounter
                        : enemies.Where(e => PowerResolver.CheckUse(grid, me, p, new[] { e }) == null)
                        .OrderBy(e => NearestFrom(grid, me, e)).ThenBy(e => e.Id, StringComparer.Ordinal).FirstOrDefault();
                    if (foe != null) return CombatCommand.Power(p.Id, foe);
                }
                else if (p.Target.Kind == TargetKind.Ally && p.Effect.Any(st => st.Kind == StepKind.RegainHitPoints && st.Applies == StepTarget.User))
                {
                    int heal = p.Effect.First(st => st.Kind == StepKind.RegainHitPoints).Amount;
                    if (me.HitPoints.Maximum - me.HitPoints.Current < heal) continue;
                    var ally = grid.Combatants.Where(a => a != me && a.IsAllyOf(me) && CombatSession.IsUp(a) && !a.IsMinion && a.HitPoints.Current > a.HitPoints.Maximum / 2
                                                          && PowerResolver.CheckUse(grid, me, p, new[] { a }) == null)
                        .OrderByDescending(a => a.HitPoints.Current).FirstOrDefault();
                    if (ally != null) return CombatCommand.Power(p.Id, ally);
                }
            }
            return null;
        }

        private static int NearestFrom(BattleGrid grid, Combatant me, Combatant foe) =>
            Targeting.Range(grid, grid.SpaceOf(me), grid.SpaceOf(foe));

        private CombatCommand Approach(CombatSession s, Combatant me, List<Combatant> enemies, bool artillery)
        {
            var grid = s.Grid;
            // A skirmisher can close in by shifting with a move-action shift power (Fleet Feet), and shifting gains it damage.
            if (GainsFromShifting(me))
            {
                var fleet = ShiftPower(me, ActionType.Move);
                var target = BestTarget(grid, me, enemies, melee: true);
                if (fleet != null && target != null)
                {
                    var path = PlanShift(grid, me, fleet, p => AdjacentAt(grid, me, p, target), p => FlankScore(grid, me, p, target));
                    if (path != null) return UseShift(fleet, path);
                }
            }

            if (Wary(grid, me)) return ApproachWarily(s, me, enemies, artillery);

            var reach = Pathfinder.Reachable(grid, me, MoveMode.Walk);
            if (reach.Count == 0) return null;
            PathOption best;
            if (artillery)
            {
                var ranged = me.PowerDefinitions.Where(p => p.Attack != null && (p.Range.AttackKind == AttackKind.Ranged || p.Range.Kind == RangeKind.MeleeOrRangedWeapon)).ToList();
                best = reach.Values
                    .Where(o => !enemies.Any(e => AdjacentAt(grid, me, o.Destination, e)))
                    .Where(o => ranged.Any(p => enemies.Any(e => CanTargetFrom(grid, me, o.Destination, p, e))))
                    .OrderBy(o => o.Risk).ThenByDescending(o => NearestEnemy(grid, me, o.Destination, enemies)).ThenBy(o => o.Cost)
                    .FirstOrDefault();
            }
            else
            {
                best = reach.Values
                    .Where(o => enemies.Any(e => AdjacentAt(grid, me, o.Destination, e)))
                    .OrderBy(o => o.Risk)
                    .ThenByDescending(o => enemies.Max(e => AdjacentAt(grid, me, o.Destination, e) ? FlankScore(grid, me, o.Destination, e) : 0))
                    .ThenBy(o => o.Cost)
                    .FirstOrDefault();
            }
            // Nothing in reach this turn: get closer, avoiding opportunity attacks.
            best ??= reach.Values
                .OrderBy(o => NearestEnemyPath(grid, me, o.Destination, enemies)).ThenBy(o => o.Risk).ThenBy(o => o.Cost)
                .FirstOrDefault();
            if (best == null) return null;
            // Don't walk away from an enemy we're already next to just to stand next to another.
            if (!artillery && enemies.Any(e => Adjacent(grid, me, e))) return null;
            return CombatCommand.Move(best.Path);
        }

        // ---- Choices the rules ask for ----

        public bool UseTrigger(CombatSession s, TriggerOffer offer)
        {
            _lastGrid = s.Grid;
            var me = offer.Owner;
            var shiftStep = offer.Power.Effect?.FirstOrDefault(st => st.Kind == StepKind.Shift);
            if (shiftStep == null || TriggerInfo.UsesSubject(offer.Power.Trigger)) return true; // attacks (Combat Challenge) are always worth it
            var enemies = Enemies(s.Grid, me);
            var trigger = offer.TriggeringCreature;
            if (offer.Power.Trigger == TriggerKind.EnemyMeleeAttacksYou)
            {
                // Not so close: step out of the attacker's reach, so that the ranged attack that follows is made from a safe square.
                _plannedShift = PlanShift(s.Grid, me, offer.Power, p => !enemies.Any(e => AdjacentAt(s.Grid, me, p, e)), p => NearestEnemy(s.Grid, me, p, enemies));
                return _plannedShift != null;
            }
            if (offer.Power.Trigger == TriggerKind.EnemyEntersAdjacent)
            {
                // Tactical withdrawal: step out of the enemy's reach, staying within the hobgoblin's own reach of it if it can.
                _plannedShift = PlanShift(s.Grid, me, offer.Power, p => !enemies.Any(e => AdjacentAt(s.Grid, me, p, e)),
                    p => (Targeting.Range(s.Grid, BattleGrid.SpaceAt(me, p), s.Grid.SpaceOf(trigger)) <= Math.Max(1, me.Reach) ? 100 : 0)
                         - NearestEnemy(s.Grid, me, p, enemies));
                return _plannedShift != null;
            }
            if (offer.Power.Trigger == TriggerKind.MissedByMeleeAttack)
            {
                // Goblin tactics: artillery slips out of reach; the others shift only to flank the attacker.
                bool artillery = me.Role.IndexOf("Artillery", StringComparison.OrdinalIgnoreCase) >= 0;
                _plannedShift = artillery
                    ? PlanShift(s.Grid, me, offer.Power, p => !enemies.Any(e => AdjacentAt(s.Grid, me, p, e)), p => NearestEnemy(s.Grid, me, p, enemies))
                    : FlankScore(s.Grid, me, s.Grid.PositionOf(me), trigger) == 2 ? null
                    : PlanShift(s.Grid, me, offer.Power, p => AdjacentAt(s.Grid, me, p, trigger) && FlankScore(s.Grid, me, p, trigger) == 2, p => 0);
                return _plannedShift != null;
            }
            if (offer.Power.Trigger == TriggerKind.HitOrMissedByCloseOrAreaAttack)
            {
                // Escape: get as far from enemies as the shift allows.
                _plannedShift = PlanShift(s.Grid, me, offer.Power, _ => true, p => NearestEnemy(s.Grid, me, p, enemies));
            }
            else
            {
                // Stay on the enemy that moved: follow it if it got away, otherwise look for a flanking square.
                _plannedShift = Adjacent(s.Grid, me, trigger) ? null
                    : PlanShift(s.Grid, me, offer.Power, p => AdjacentAt(s.Grid, me, p, trigger), p => FlankScore(s.Grid, me, p, trigger));
            }
            return _plannedShift != null;
        }

        public bool TakeOpportunityAttack(CombatSession s, Combatant attacker, Combatant target)
        {
            _lastGrid = s.Grid;
            return true;
        }

        public IReadOnlyList<GridPos> ShiftPath(Combatant mover, int distance)
        {
            var p = _plannedShift ?? AttackShift(mover, distance) ?? Array.Empty<GridPos>();
            _plannedShift = null;
            return p.Count <= distance ? p : p.Take(distance).ToList();
        }

        /// <summary>
        /// A monster's shift that comes with its attack ("and the goblin can shift 1 square", "the wolf shifts up to 4
        /// squares"): artillery steps out of melee; the others move to flank an adjacent enemy, or else stay put.
        /// Heroes are left where they are, as before.
        /// </summary>
        private IReadOnlyList<GridPos> AttackShift(Combatant mover, int distance)
        {
            var grid = _lastGrid;
            if (grid == null || distance < 1 || mover.Side != Scenario.MonsterSide || !grid.IsPlaced(mover)) return null;
            if (_deploying && mover != _turn.who) return DeploymentShift(grid, mover, distance);
            var enemies = Enemies(grid, mover);
            var adjacent = enemies.Where(e => Adjacent(grid, mover, e)).ToList();
            if (adjacent.Count == 0) return null;
            var options = NoWorse(grid, mover, Paths(grid, mover, MoveMode.Shift, distance - 1).Values).Where(o => o.Path.Count <= distance);
            if (mover.Role.IndexOf("Artillery", StringComparison.OrdinalIgnoreCase) >= 0)
                return options.Where(o => !enemies.Any(e => AdjacentAt(grid, mover, o.Destination, e)))
                    .OrderByDescending(o => NearestEnemy(grid, mover, o.Destination, enemies)).ThenBy(o => o.Path.Count)
                    .ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X)
                    .FirstOrDefault()?.Path;
            var here = grid.PositionOf(mover);
            if (adjacent.Any(e => FlankScore(grid, mover, here, e) == 2)) return null;
            return options.Where(o => adjacent.Any(e => AdjacentAt(grid, mover, o.Destination, e) && FlankScore(grid, mover, o.Destination, e) == 2))
                .OrderBy(o => o.Path.Count).ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X)
                .FirstOrDefault()?.Path;
        }

        /// <summary>Uses a once-per-encounter feature whenever it is offered (it is offered only when it changes the result).</summary>
        public bool UseFeature(Combatant user, string question) => true;

        /// <summary>Knack for success: a saving throw against a save-ends effect if there is one, else the attack bonus.</summary>
        public int ChooseOption(Combatant user, string question, IReadOnlyList<string> options)
        {
            // Resistance: the damage type the hero's tactics picked.
            int resist = options.ToList().FindIndex(o => o == _resistChoice.ToString().ToLowerInvariant());
            if (resist >= 0) return resist;
            int save = options.ToList().FindIndex(o => o.Contains("saving throw"));
            int attack = options.ToList().FindIndex(o => o.Contains("attack roll"));
            var grid = _lastGrid;
            bool needsSave = grid != null && grid.Combatants.Any(c => c.IsAllyOf(user) && c.Effects.Any(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial));
            if (needsSave && save >= 0) return save;
            return attack >= 0 ? attack : 0;
        }

        /// <summary>A conjuration's square: next to the most enemies (and the fewest allies, for a flaming sphere that burns them too).</summary>
        public GridPos? ChooseSquare(Combatant user, PowerDefinition power, IReadOnlyList<GridPos> squares, string question)
        {
            var grid = _lastGrid;
            if (squares.Count == 0) return null;
            if (grid == null) return squares[0];
            var def = PowerResolver.ConjurationOf(power);
            return squares.OrderByDescending(p => SquareScore(grid, user, def, p))
                .ThenBy(p => Enemies(grid, user).Select(e => Targeting.Range(grid, GridRect.Square(p), grid.SpaceOf(e))).DefaultIfEmpty(99).Min())
                .ThenBy(p => p.Y).ThenBy(p => p.X).First();
        }

        private static int SquareScore(BattleGrid grid, Combatant user, ZoneDefinition def, GridPos p)
        {
            var sq = GridRect.Square(p);
            int enemies = Enemies(grid, user).Count(e => GridGeometry.Adjacent(sq, grid.SpaceOf(e)));
            int allies = def?.StartAdjacentDamage == null ? 0
                : grid.Combatants.Count(a => a.IsAllyOf(user) && a.HitPoints.State != LifeState.Dead && grid.IsPlaced(a) && GridGeometry.Adjacent(sq, grid.SpaceOf(a)));
            return enemies * 2 - allies * 3;
        }

        /// <summary>Teleports away only when an enemy is adjacent: to the square farthest from the nearest enemy.</summary>
        public GridPos? TeleportDestination(Combatant mover, int distance, string why)
        {
            var grid = _lastGrid;
            if (grid == null || !grid.IsPlaced(mover)) return null;
            var enemies = grid.Combatants.Where(e => !e.IsAllyOf(mover) && e.HitPoints.State == LifeState.Conscious).ToList();
            var me = grid.SpaceOf(mover);
            if (enemies.Count == 0 || !enemies.Any(e => GridGeometry.Adjacent(me, grid.SpaceOf(e)))) return null;
            var at = grid.PositionOf(mover);
            GridPos? best = null;
            int bestScore = 1;
            for (int dy = -distance; dy <= distance; dy++)
            for (int dx = -distance; dx <= distance; dx++)
            {
                var p = at.Offset(dx, dy);
                var space = BattleGrid.SpaceAt(mover, p);
                if (!grid.InBounds(space) || Targeting.Range(grid, me, space) > distance) continue;
                if (!Teleport.CanTeleport(grid, mover, mover, p, out _)) continue;
                int score = enemies.Min(e => Targeting.Range(grid, space, grid.SpaceOf(e)));
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        public IReadOnlyList<GridPos> ForcedMovePath(Combatant user, Combatant target, ForcedMoveKind kind, int distance)
        {
            // Greedy: each square moves the target away from (push), toward (pull) or around (slide) the user.
            var grid = target == null ? null : _lastGrid; // the board of the last session that asked
            if (grid == null) return Array.Empty<GridPos>();
            var source = grid.SpaceOf(user);
            var path = new List<GridPos>();
            var current = grid.PositionOf(target);
            for (int i = 0; i < distance; i++)
            {
                GridPos? pick = null;
                int bestScore = int.MinValue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var next = current.Offset(dx, dy);
                    var trial = path.Concat(new[] { next }).ToList();
                    if (!ForcedMovement.Validate(grid, target, kind, source, distance, trial).Legal) continue;
                    int d = GridGeometry.PlainDistance(BattleGrid.SpaceAt(target, next), source);
                    int score = kind == ForcedMoveKind.Pull || (kind == ForcedMoveKind.Slide && user.Side == Scenario.MonsterSide) ? -d : d; // a monster's slide keeps the target next to it (goring toss)
                    if (score > bestScore)
                    {
                        bestScore = score;
                        pick = next;
                    }
                }
                if (pick == null) break;
                path.Add(pick.Value);
                current = pick.Value;
            }
            return path;
        }

        private BattleGrid _lastGrid;

        public Combatant ChooseCreature(Combatant user, IReadOnlyList<Combatant> candidates) =>
            candidates.OrderBy(c => c.HitPoints.Current).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();

        public bool TakeOptional(Combatant user, EffectStep step) => true;

        /// <summary>
        /// A power's free shift or move: step out of melee when the attack is ranged (and, before the attack, only to a square
        /// the target can still be attacked from); otherwise stay.
        /// </summary>
        public IReadOnlyList<GridPos> ManeuverPath(Combatant mover, PowerDefinition power, IReadOnlyList<Combatant> targets, int distance, bool beforeAttack)
        {
            var grid = _lastGrid;
            if (grid == null || power.Maneuver == null) return Array.Empty<GridPos>();
            if (_plannedManeuver != null)
            {
                var stealth = _plannedManeuver;
                _plannedManeuver = null;
                return stealth;
            }
            if (power.Maneuver.Charge && _plannedCharge != null)
            {
                var planned = _plannedCharge;
                _plannedCharge = null;
                return planned;
            }
            var enemies = Enemies(grid, mover);
            if (!enemies.Any(e => Adjacent(grid, mover, e))) return Array.Empty<GridPos>();
            bool ranged = (PowerResolver.RangedMode(grid, mover, power, targets) ?? false) || power.Range.AttackKind == AttackKind.Ranged;
            if (!ranged && !(mover.Role.IndexOf("Artillery", StringComparison.OrdinalIgnoreCase) >= 0)) return Array.Empty<GridPos>();
            var mode = power.Maneuver.Shift ? MoveMode.Shift : MoveMode.Walk;
            var start = grid.PositionOf(mover);
            var best = NoWorse(grid, mover, Paths(grid, mover, mode, distance - Movement.Allowance(mover, mode)).Values)
                .Where(o => o.Path.Count <= distance && o.Risk == 0 && !enemies.Any(e => AdjacentAt(grid, mover, o.Destination, e)))
                .Where(o =>
                {
                    if (!beforeAttack) return true;
                    grid.Place(mover, o.Destination);
                    bool ok = PowerResolver.CheckUse(grid, mover, power, targets) == null;
                    grid.Place(mover, start);
                    return ok;
                })
                .OrderByDescending(o => NearestEnemy(grid, mover, o.Destination, enemies)).ThenBy(o => o.Cost)
                .ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X)
                .FirstOrDefault();
            return best?.Path ?? (IReadOnlyList<GridPos>)Array.Empty<GridPos>();
        }

        // ---- Helpers ----

        private CombatCommand UseShift(PowerDefinition power, IReadOnlyList<GridPos> path)
        {
            _plannedShift = path;
            return CombatCommand.Power(power.Id);
        }

        private static List<Combatant> Enemies(BattleGrid grid, Combatant me) =>
            grid.Combatants.Where(e => !e.IsAllyOf(me) && CombatSession.IsUp(e)).OrderBy(e => e.Id, StringComparer.Ordinal).ToList();

        /// <summary>
        /// A monster with both a melee and a ranged attack whose melee attack deals more on average. Equal damage (the
        /// kobold tunneler's javelin) keeps the old habit of attacking from where it stands.
        /// </summary>
        private static bool PrefersMelee(Combatant me)
        {
            if (me.Side != Scenario.MonsterSide) return false;
            var attacks = me.PowerDefinitions.Where(p => p.Attack != null && !p.IsBullRush && !p.IsTriggered && me.Powers.IsAvailable(p.Id)).ToList();
            var melee = attacks.Where(p => p.Range.AttackKind == AttackKind.Melee && !p.Range.IsPersonal).Select(AverageDamage).DefaultIfEmpty(-1).Max();
            var ranged = attacks.Where(p => p.Range.AttackKind == AttackKind.Ranged).Select(AverageDamage).DefaultIfEmpty(-1).Max();
            return melee >= 0 && ranged >= 0 && melee > ranged;
        }

        /// <summary>A monster power's average Hit damage without conditions (the base branch of "or X if ...").</summary>
        private static double AverageDamage(PowerDefinition p)
        {
            double Sum(IEnumerable<EffectStep> steps) => steps.Sum(st =>
                st.Kind == StepKind.Damage
                    ? st.Flat + (st.Dice != null && Rules.DiceExpression.TryParse(st.Dice, out var d) ? (d.Minimum + d.Maximum) / 2.0 : 0)
                    : st.Kind == StepKind.Conditional ? Sum(st.Otherwise.Count > 0 ? st.Otherwise : st.Steps) : 0);
            return Sum(p.Hit);
        }

        private static bool GainsFromShifting(Combatant me) =>
            me.PowerDefinitions.Any(p => p.Hit.Any(st => st.PerSquareShifted > 0));

        /// <summary>A personal power that only shifts the user and takes the given action (Shifty, Fleet Feet).</summary>
        private static PowerDefinition ShiftPower(Combatant me, ActionType action) =>
            me.PowerDefinitions.FirstOrDefault(p => p.Attack == null && !p.IsTriggered && me.Powers.IsAvailable(p.Id)
                                                    && Encounter.ToActionType(p.Action) == action
                                                    && p.Effect.Count == 1 && p.Effect[0].Kind == StepKind.Shift
                                                    && p.Effect[0].Applies == StepTarget.User);

        private static IReadOnlyList<GridPos> PlanShift(BattleGrid grid, Combatant me, PowerDefinition power,
            Func<GridPos, bool> acceptable, Func<GridPos, int> score)
        {
            int distance = power.Effect.First(st => st.Kind == StepKind.Shift).Distance;
            var options = NoWorse(grid, me, Paths(grid, me, MoveMode.Shift, distance - 1).Values)
                .Where(o => o.Path.Count <= distance && acceptable(o.Destination))
                .OrderByDescending(o => score(o.Destination)).ThenByDescending(o => o.Path.Count)
                .ThenBy(o => o.Destination.Y).ThenBy(o => o.Destination.X)
                .FirstOrDefault();
            return options?.Path;
        }

        private static Combatant BestTarget(BattleGrid grid, Combatant me, List<Combatant> enemies, bool melee) =>
            enemies.OrderByDescending(e => Adjacent(grid, me, e))
                .ThenByDescending(e => e.HitPoints.IsBloodied)
                .ThenBy(e => GridGeometry.PathDistance(grid, grid.SpaceOf(me), grid.SpaceOf(e)))
                .FirstOrDefault();

        /// <summary>
        /// A warlock's minor action curse follow-up (bloody fangs, crown of madness, black frost): damage curses whenever one is
        /// ready, madness only when the target has an adjacent ally to hit. The computer doesn't use summons of khirad's
        /// teleport (nothing in its tactics wants an enemy moved that way yet).
        /// </summary>
        private static CombatCommand CurseFollowUp(CombatSession s, Combatant me)
        {
            foreach (var (target, curse) in EffectHooks.CurseActions(s.Grid, me))
            {
                if (curse.HookPower.Attack != null) continue;
                bool madness = curse.HookPower.Effect.Any(x => x.Kind == StepKind.ForcedBasicAttack);
                if (madness && !s.Grid.Combatants.Any(x => x != target && x.IsAllyOf(target) && x.HitPoints.State != LifeState.Dead
                                                          && Adjacent(s.Grid, target, x))) continue;
                if (PowerResolver.CheckUse(s.Grid, me, curse.HookPower, new[] { target }) != null) continue;
                return CombatCommand.FollowUp(target);
            }
            return null;
        }

        private static bool Adjacent(BattleGrid grid, Combatant a, Combatant b) =>
            grid.IsPlaced(a) && grid.IsPlaced(b) && GridGeometry.Adjacent(grid.SpaceOf(a), grid.SpaceOf(b));

        private static bool AdjacentAt(BattleGrid grid, Combatant me, GridPos at, Combatant other) =>
            GridGeometry.Adjacent(BattleGrid.SpaceAt(me, at), grid.SpaceOf(other));

        /// <summary>2 if an ally is on the opposite side of the target (flanking), 1 otherwise.</summary>
        private static int FlankScore(BattleGrid grid, Combatant me, GridPos at, Combatant target)
        {
            var t = grid.PositionOf(target);
            var opposite = new GridPos(2 * t.X - at.X, 2 * t.Y - at.Y);
            return grid.Combatants.Any(a => a != me && a.IsAllyOf(me) && CombatSession.IsUp(a) && grid.SpaceOf(a).Contains(opposite)) ? 2 : 1;
        }

        private static int NearestEnemy(BattleGrid grid, Combatant me, GridPos at, List<Combatant> enemies) =>
            enemies.Count == 0 ? 0 : enemies.Min(e => GridGeometry.PlainDistance(BattleGrid.SpaceAt(me, at), grid.SpaceOf(e)));

        private static int NearestEnemyPath(BattleGrid grid, Combatant me, GridPos at, List<Combatant> enemies) =>
            enemies.Count == 0 ? 0 : enemies.Min(e => GridGeometry.PathDistance(grid, BattleGrid.SpaceAt(me, at), grid.SpaceOf(e)));

        private static bool CanTargetFrom(BattleGrid grid, Combatant me, GridPos at, PowerDefinition power, Combatant target)
        {
            var from = BattleGrid.SpaceAt(me, at);
            var to = grid.SpaceOf(target);
            int max = power.Range.Kind == RangeKind.RangedWeapon || power.Range.Kind == RangeKind.MeleeOrRangedWeapon
                ? FeatsInCombat.NormalRange(me, PowerResolver.RangedWeaponOf(me)) : power.Range.Distance;
            return Targeting.Range(grid, from, to) <= max && GridGeometry.LineOfEffect(grid, from, to);
        }
    }
}
