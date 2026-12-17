using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Content
{
    /// <summary>
    /// The choices a power leaves to its user (where to push, where to shift, which secondary target). The game's
    /// input layer or monster AI implements this; tests script it.
    /// </summary>
    public interface IPowerChoices
    {
        /// <summary>The target's origin after each square of a push, pull or slide of up to <paramref name="distance"/>.
        /// Return an empty list for no movement.</summary>
        IReadOnlyList<GridPos> ForcedMovePath(Combatant user, Combatant target, ForcedMoveKind kind, int distance);

        /// <summary>The user's origin after each square of a shift of up to <paramref name="distance"/>.</summary>
        IReadOnlyList<GridPos> ShiftPath(Combatant mover, int distance);

        /// <summary>Picks one creature from <paramref name="candidates"/>, or null for none.</summary>
        Combatant ChooseCreature(Combatant user, IReadOnlyList<Combatant> candidates);

        /// <summary>Whether to take an optional step ("you can shift into the space the target occupied").</summary>
        bool TakeOptional(Combatant user, EffectStep step);

        /// <summary>
        /// The user's origin after each square of the movement a power allows before or after its attack
        /// (<see cref="PowerDefinition.Maneuver"/>), up to <paramref name="distance"/> squares; empty to stay put.
        /// <paramref name="targets"/> are the power's targets (before the attack they must still be targets afterwards).
        /// </summary>
        IReadOnlyList<GridPos> ManeuverPath(Combatant mover, PowerDefinition power, IReadOnlyList<Combatant> targets, int distance, bool beforeAttack);

        /// <summary>Where <paramref name="mover"/> teleports, up to <paramref name="distance"/> squares; null to stay (Misty Step).</summary>
        GridPos? TeleportDestination(Combatant mover, int distance, string why);

        /// <summary>Whether <paramref name="user"/> uses a once-per-encounter class feature now (wand of accuracy...).</summary>
        bool UseFeature(Combatant user, string question);

        /// <summary>Which of <paramref name="options"/> to take ("choose one of the following", knack for success).</summary>
        int ChooseOption(Combatant user, string question, IReadOnlyList<string> options);

        /// <summary>
        /// Where to put or move a power's conjuration (<paramref name="power"/>'s guardian or flaming sphere): one of
        /// <paramref name="squares"/>, or null for none.
        /// </summary>
        GridPos? ChooseSquare(Combatant user, PowerDefinition power, IReadOnlyList<GridPos> squares, string question);
    }

    /// <summary>A triggered power a creature could use now (Brief 05 §4 D7).</summary>
    public sealed class TriggerOffer
    {
        public Combatant Owner { get; }
        public PowerDefinition Power { get; }
        public Combatant TriggeringCreature { get; }
        /// <summary>The creature the trigger is about, for <see cref="TriggerInfo.UsesSubject"/> triggers (the ally that was hit...).</summary>
        public Combatant Subject { get; }

        public TriggerOffer(Combatant owner, PowerDefinition power, Combatant triggeringCreature, Combatant subject = null)
        {
            Owner = owner;
            Power = power;
            TriggeringCreature = triggeringCreature;
            Subject = subject;
        }

        public override string ToString() => $"{Owner.Id}: {Power.Name} (triggered by {TriggeringCreature?.Id})";
    }

    public sealed class TargetResult
    {
        public Combatant Target { get; internal set; }
        public AttackRollResult? Roll { get; internal set; }
        public int AttackBonus { get; internal set; }
        public int Defense { get; internal set; }
        public bool Hit => Roll?.IsHit ?? false;
        /// <summary>The attack's damage bloodied this target (it was not bloodied before): the trigger of the bard's Virtue of Valor.</summary>
        public bool Bloodied { get; internal set; }
        /// <summary>The attack's damage dropped this target to 0 hit points or fewer.</summary>
        public bool Dropped { get; internal set; }
        public List<DamageResult> Damage { get; } = new List<DamageResult>();
    }

    public sealed class PowerOutcome
    {
        public bool Used { get; internal set; }
        /// <summary>The power was an opportunity attack.</summary>
        public bool Opportunity { get; internal set; }
        /// <summary>The power that was resolved.</summary>
        public PowerDefinition Power { get; internal set; }
        public string Reason { get; internal set; }
        public List<TargetResult> Targets { get; } = new List<TargetResult>();
        public TurnLog Log { get; } = new TurnLog();
        /// <summary>Triggered powers others could use in response (shifts next to them, close or area attacks).</summary>
        public List<TriggerOffer> Triggers { get; } = new List<TriggerOffer>();
        /// <summary>Enemies that may make an opportunity attack because a ranged or area power was used next to them.</summary>
        public List<Combatant> ProvokedOpportunityAttacks { get; } = new List<Combatant>();
        /// <summary>A bonus to the user's initiative result (battle awareness); the session applies it to the initiative order.</summary>
        public int InitiativeBonus { get; internal set; }
        /// <summary>Extra move actions the user gets this turn (time stop); the session grants them.</summary>
        public int ExtraActions { get; internal set; }
        /// <summary>Free movement, and attacks after it, that allies make because of the power (knight's move, knock them down); the session carries them out.</summary>
        public List<AllyMoveOrder> AllyMoves { get; } = new List<AllyMoveOrder>();
        /// <summary>Close quarters: creatures whose space the user moves into; the session makes the move.</summary>
        public List<Combatant> ShareSpace { get; } = new List<Combatant>();
        /// <summary>Attacks allies made as part of the power (commander's strike, hammer and anvil).</summary>
        public List<FollowUpAttack> FollowUps { get; } = new List<FollowUpAttack>();
        /// <summary>Creatures the power makes move away from the user (cause fear), and how many squares; the session moves them.</summary>
        public List<(Combatant Mover, int Distance)> Flees { get; } = new List<(Combatant, int)>();
        /// <summary>The zone or conjuration the power created, if any.</summary>
        public PowerZone Zone { get; internal set; }

        internal static PowerOutcome Fail(string reason) => new PowerOutcome { Used = false, Reason = reason };
        public override string ToString() => Used ? Log.ToString() : $"not used: {Reason}";
    }

    /// <summary>How a power is being used, beyond the power itself.</summary>
    public sealed class ResolveOptions
    {
        /// <summary>Who decides for a creature other than the user (a defender's staff of defense); null: the user's choices for its allies.</summary>
        public Func<Combatant, IPowerChoices> ChoicesFor { get; set; }
        /// <summary>A bonus to the attack roll from the power that grants the attack (fox's cunning).</summary>
        public int AttackBonus { get; set; }
        /// <summary>An opportunity attack (Combat Superiority adds the Wisdom modifier).</summary>
        public bool OpportunityAttack { get; set; }
        /// <summary>The attack at the end of a charge: +1 to the attack roll (02 "Charge (RC pp. 240–241)").</summary>
        public bool Charge { get; set; }
        /// <summary>Power Attack: the user takes -2 to this melee attack roll for extra damage on a hit (PHB p. 199).</summary>
        public bool PowerAttack { get; set; }
        /// <summary>Extra damage the whole power deals (Bolstering Blood).</summary>
        public int WoundBonus { get; set; }
        /// <summary>The attack is the interrupt Combat Challenge grants (the fighter feats Distracting Shield, Potent Challenge and Shield Push).</summary>
        public bool CombatChallenge { get; set; }
        /// <summary>
        /// Called before the user shifts as part of the power, so interrupts (Combat Challenge) can happen first.
        /// Returns false if the shift can no longer happen.
        /// </summary>
        public Func<Combatant, bool> BeforeShift { get; set; }
        /// <summary>The blast or burst the user chose, for close and area powers (see <see cref="PowerResolver.AreaChoices"/>).</summary>
        public GridRect? Area { get; set; }
        /// <summary>The creature a triggered power is about (<see cref="StepTarget.TriggerSubject"/>).</summary>
        public Combatant TriggerSubject { get; set; }
        /// <summary>Where the trigger's subject stood when it left the grid (a slain enemy), for steps that measure from it.</summary>
        public GridRect? SubjectSpace { get; set; }
        /// <summary>The creature whose action set a triggered power off (the enemy that moved adjacent, in open the range).</summary>
        public Combatant TriggeringCreature { get; set; }
        /// <summary>
        /// For a "melee or ranged weapon" power: true for a ranged attack, false for melee, null to let the game pick (melee
        /// when every target is in melee reach, otherwise ranged; see <see cref="PowerResolver.RangedMode"/>).
        /// </summary>
        public bool? Ranged { get; set; }
        /// <summary>A bonus to the attack's damage roll from another creature's power (commander's strike).</summary>
        public int DamageBonus { get; set; }
        /// <summary>
        /// The attack is made from this conjuration (a flaming sphere's later attacks, a guardian's): targets adjacent to it,
        /// line of effect from it; the power's Zone step doesn't happen again. Ref: 02 §5 "Conjuration (RC p. 117)".
        /// </summary>
        public PowerZone Zone { get; set; }
        /// <summary>
        /// With <see cref="Zone"/>: the attack is made against every creature in the zone, not one creature next to a conjuration
        /// (hunger of hadar's secondary attack when sustained); the targets only have to be inside the zone.
        /// </summary>
        public bool ZoneWide { get; set; }
        /// <summary>The conjuration or zone a power that targets one is used on (dispel magic).</summary>
        public PowerZone TargetZone { get; set; }
    }

    /// <summary>An ally's free movement (and the attack after it) ordered by a power.</summary>
    public sealed class AllyMoveOrder
    {
        public Combatant Mover { get; set; }
        /// <summary>The most squares it moves; 0: its speed.</summary>
        public int Squares { get; set; }
        /// <summary>Then a melee basic attack that deals no damage and knocks the target prone on a hit.</summary>
        public bool AttackProne { get; set; }
        /// <summary>The move can't end next to this creature (open the range: the triggering enemy).</summary>
        public Combatant NotAdjacentTo { get; set; }
    }

    /// <summary>An attack another creature makes because of the power (commander's strike), reported after it.</summary>
    public sealed class FollowUpAttack
    {
        public Combatant User { get; set; }
        public PowerOutcome Outcome { get; set; }
    }

    /// <summary>
    /// Carries out a power defined as data: range and target checks, attack rolls with positional modifiers, and the
    /// Hit, Miss and Effect steps. It doesn't spend actions or uses; <see cref="Encounter"/> does that first.
    /// Ref: 02 §5 Understanding Powers; 02 §6 Making Attacks; 10_runtime/01 "Resolving an Attack"; Brief 01 D1 (critical
    /// hits maximize damage dice); Brief 05 §3.3.
    /// </summary>
    public static partial class PowerResolver
    {
        public static PowerOutcome Resolve(BattleGrid grid, Combatant user, PowerDefinition power,
            IReadOnlyList<Combatant> targets, IRandomProvider random, IPowerChoices choices, string currentTurnId,
            ResolveOptions options = null)
        {
            // Effects a power with a zone or conjuration puts on creatures belong to it: dispel magic ends them ("all its effects end").
            bool marks = grid != null && user != null && power != null && (options?.Zone != null || power.Effect.Any(s => s.Kind == StepKind.Zone));
            bool illusion = grid != null && user != null && power != null && power.HasKeyword("Illusion");
            var before = marks || illusion ? new HashSet<int>(grid.Combatants.SelectMany(c => c.Effects).Select(e => e.Id)) : null;
            var outcome = ResolveCore(grid, user, power, targets, random, choices, currentTurnId, options);
            var zone = outcome.Zone ?? options?.Zone;
            if (marks && zone != null)
                foreach (var e in grid.Combatants.SelectMany(c => c.Effects).Where(e => !before.Contains(e.Id) && e.OriginZoneId == null && e.SourceId == user.Id))
                    e.OriginZoneId = zone.Id;
            if (illusion)
                foreach (var e in grid.Combatants.SelectMany(c => c.Effects).Where(e => !before.Contains(e.Id) && e.SourceId == user.Id))
                    e.IsIllusion = true;
            return outcome;
        }

        private static PowerOutcome ResolveCore(BattleGrid grid, Combatant user, PowerDefinition power,
            IReadOnlyList<Combatant> targets, IRandomProvider random, IPowerChoices choices, string currentTurnId,
            ResolveOptions options)
        {
            options = options ?? new ResolveOptions();
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (power == null) throw new ArgumentNullException(nameof(power));
            if (random == null) throw new ArgumentNullException(nameof(random));
            targets = targets ?? Array.Empty<Combatant>();
            if (power.Target.Kind == TargetKind.ConjurationOrZone) return ResolveDispel(grid, user, power, random, options);

            var reason = options.Zone != null && options.Zone.Def.OccupiesTarget
                ? (targets.Count != 1 || !grid.IsPlaced(targets[0]) || !grid.SpaceOf(targets[0]).Overlaps(options.Zone.Area)
                    ? "the attack is on the creature in the weapon's square" : CheckUse(grid, user, power, targets))
                : options.Zone != null && options.ZoneWide && options.Zone.Def.SustainSecondaryNextToAnchor
                ? (targets.Count == 0 ? "no target" : null)
                : options.Zone != null && options.ZoneWide
                ? (targets.Count == 0 ? "no target" : targets.Any(t => !grid.IsPlaced(t) || !grid.SpaceOf(t).Overlaps(options.Zone.Area)) ? "a target isn't in the zone" : null)
                : options.Zone != null
                ? (targets.Count != 1 ? "one target" : Zones.AttackProblem(grid, options.Zone, targets[0]))
                : CheckUse(grid, user, power, targets, options.Area, options.Ranged);
            if (reason != null) return PowerOutcome.Fail(reason);

            // Entombed creatures and creatures in a sphere of force: attacks can't reach them.
            targets = targets.Where(t => t == user || !t.Effects.Any(e => e.Untargetable && e.UntargetableExceptId != user.Id)).ToList();
            var outcome = new PowerOutcome { Used = true, Power = power, Opportunity = options.OpportunityAttack };
            outcome.Log.Add(options.Zone != null
                ? $"{user.Id}'s {options.Zone.Name} attacks {string.Join(", ", targets.Select(t => t.Id))} ({power.Name})."
                : $"{user.Id} uses {power.Name}" + (targets.Count > 0 ? $" on {string.Join(", ", targets.Select(t => t.Id))}." : "."));
            bool ranged = options.Ranged ?? RangedMode(grid, user, power, targets) ?? false;
            var kind = AttackKindOf(power, ranged);
            if (!power.Range.IsPersonal && (kind == AttackKind.Ranged || kind == AttackKind.Area) && power.Attack != null && options.Zone == null
                && !power.Attack.NoOpportunity)
                outcome.ProvokedOpportunityAttacks.AddRange(Movement.ProvokedByRangedOrArea(grid, user));

            var ctx = new Context(grid, user, power, random, choices, currentTurnId, outcome, options, ranged);
            // Martyr's retribution: "you must spend a healing surge without regaining any hit points".
            if (power.Attack != null && power.Attack.SpendsHealingSurge && user.HitPoints.SpendSurgeOnly())
                outcome.Log.Add($"{user.Id} spends a healing surge without regaining hit points.");
            if (targets.Count == 0)
            {
                ctx.Apply(power.Effect, null, crit: false, fromMiss: false);
                ctx.RacialAfterPower(false, kind);
                return outcome;
            }

            // "Before you attack, you let one ally ... shift 1 square" (wolf pack tactics).
            if (power.BeforeAttack.Count > 0) ctx.Apply(power.BeforeAttack, targets[0], crit: false, fromMiss: false);
            // Flaming sphere: "You conjure a Medium flaming sphere ..., and the sphere attacks" (next to its target).
            // Spiritual weapon's attack is the user's own ranged attack; the weapon only marks the target.
            var attackFrom = options.Zone != null && options.Zone.Def.OccupiesTarget ? null : options.Zone;
            var conjured = attackFrom == null ? power.Effect.FirstOrDefault(s => s.Kind == StepKind.Zone && s.Zone?.AttacksWhenCreated == true) : null;
            if (conjured != null)
            {
                attackFrom = ctx.Conjure(conjured, targets[0]);
                if (attackFrom == null) return outcome;
            }

            var a = power.Attack;
            // Split the tree: two d20s, the higher one is the roll against every target.
            int? natural = null;
            if (a != null && a.RollTwiceTakeHigher)
            {
                int r1 = Dice.RollD20(random), r2 = Dice.RollD20(random);
                natural = Math.Max(r1, r2);
                outcome.Log.Add($"{user.Id} rolls two d20s ({r1}, {r2}) and keeps {natural}.");
            }
            // "Two attacks": against one target twice, or one attack each against two targets (twin strike). In melee the
            // first attack uses the main weapon and the second the off-hand weapon (ranger.md "Twin Strike").
            int attacks = Math.Max(1, a?.Attacks ?? 1);
            var order = new List<Combatant>();
            if (a != null && a.AttacksPerTarget)
                foreach (var t in targets) for (int i = 0; i < attacks; i++) order.Add(t);
            else if (a != null && a.ShiftBetween) order.Add(targets[0]);
            else if (attacks > 1 && targets.Count < attacks)
                for (int i = 0; i < attacks; i++) order.Add(targets[Math.Min(i, targets.Count - 1)]);
            else order.AddRange(targets);
            var results = new Dictionary<Combatant, TargetResult>();
            if (a != null && (kind == AttackKind.Close || kind == AttackKind.Area)) ctx.OfferNobleShield(targets);
            if (a != null && ctx.OfferStandIn(order) is Combatant standIn)
            {
                order.RemoveAll(t => t.IsAllyOf(standIn));
                order.Add(standIn);
            }
            // Rain of blows: "make the attack a third time against either the target or a different creature".
            bool extraAttack = a?.ExtraAttack != null && !ranged && ExtraAttackAllowed(user, a.ExtraAttack);
            int attackCount = order.Count + (extraAttack ? 1 : 0);
            ctx.TargetsChosen = targets.Count;
            ctx.EnemiesChosen = targets.Count(t => !t.IsAllyOf(user));
            for (int i = 0; i < attackCount; i++)
            {
                if (i == order.Count)
                {
                    var again = ExtraAttackTarget(grid, user, power, order, choices);
                    if (again == null) break;
                    order.Add(again);
                    outcome.Log.Add($"{user.Id} attacks a third time ({power.Name}).");
                }
                var target = order[i];
                // A creature the first attack killed isn't attacked again.
                if (i > 0 && order[i - 1] == target && target.HitPoints.State == LifeState.Dead) continue;
                var tr = new TargetResult { Target = target };
                outcome.Targets.Add(tr);
                if (a != null)
                {
                    bool offHand = a.OffHand || (attacks > 1 && !a.ShiftBetween && (a.AttacksPerTarget ? i % attacks : i) % 2 == 1 && !ranged && !a.SameWeapon);
                    ctx.AttackTarget(target, tr, a, power.Hit, power.Miss, kind, origin: attackFrom?.Area, offHand: offHand, natural: natural,
                        attackIndex: a.AttacksPerTarget ? i % attacks : i);
                    // "After the first or the second attack, you can shift..." (cut and run).
                    if (power.AfterEachAttack.Count > 0 && user.HitPoints.State != LifeState.Dead)
                        ctx.Apply(power.AfterEachAttack, target, crit: false, fromMiss: false, result: tr);
                }
                results[target] = tr;
                // "You make only one attack per target, but compare that attack result against all three defenses" (prismatic beams).
                if (power.ByDefense.Count > 0 && tr.Roll != null && user.HitPoints.State != LifeState.Dead)
                    foreach (var other in power.ByDefense)
                        if (tr.Roll.Value.Total >= target.Defense(other.Defense))
                            ctx.Apply(other.Steps, target, crit: false, fromMiss: false, result: tr);
                if (a != null && a.ShiftBetween && user.HitPoints.State != LifeState.Dead)
                {
                    if (i + 1 >= a.Attacks && a.NoShiftAfterLast) break;
                    ctx.Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = Math.Max(1, a.ShiftDistance), Optional = true } }, target, crit: false, fromMiss: false);
                    if (i + 1 >= a.Attacks) break;
                    var next = grid.Combatants.Where(c => !c.IsAllyOf(user) && c.HitPoints.State != LifeState.Dead && !order.Contains(c)
                        && CheckUse(grid, user, power, new[] { c }) == null).ToList();
                    var chosen = next.Count == 0 ? null : next.Count == 1 ? next[0] : choices?.ChooseCreature(user, next) ?? next[0];
                    if (chosen == null) break;
                    order.Add(chosen);
                }
                if (a != null && a.StopOnMiss && !tr.Hit) break;
            }
            if (a != null && a.RepeatShift > 0 && user.HitPoints.State == LifeState.Conscious)
            {
                int squares = a.RepeatShift + (a.RepeatShiftAbility != null ? Math.Max(0, user.AbilityModifier(a.RepeatShiftAbility.Value)) : 0);
                ctx.Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = squares, Optional = true } }, targets[0], crit: false, fromMiss: false);
                foreach (var t in AreaTargets(grid, user, power, AreaOrigin(grid, user, power, default)).Where(t => t.HitPoints.State != LifeState.Dead).ToList())
                {
                    var tr = new TargetResult { Target = t };
                    outcome.Targets.Add(tr);
                    ctx.AttackTarget(t, tr, a, power.Hit, power.Miss, kind, origin: null);
                }
            }
            // Make them bleed: a hit by the warlord or an ally also deals ongoing damage.
            foreach (var t in outcome.Targets.Where(t => t.Hit && t.Target.HitPoints.State != LifeState.Dead).Select(t => t.Target).Distinct().ToList())
                foreach (var bleed in t.Effects.Where(e => e.BleedsWhenHit > 0
                             && (e.SourceId == user.Id || grid.Combatants.Any(c => c.Id == e.SourceId && c.IsAllyOf(user)))).ToList())
                {
                    t.AddEffect(new Effect(bleed.Name + " (ongoing)", bleed.SourceId, DurationKind.SaveEnds).WithOngoing(bleed.BleedsWhenHit, DamageTypes.None), currentTurnId);
                    outcome.Log.Add($"{t.Id} takes ongoing {bleed.BleedsWhenHit} damage ({bleed.Name}).");
                }
            // Stirring shout, war song strike: a hit on a rewarding target by the user or an ally pays the attacker.
            foreach (var t in outcome.Targets.Where(t => t.Hit && t.Target.HitPoints.State != LifeState.Dead).Select(t => t.Target).Distinct().ToList())
                foreach (var reward in t.Effects.Where(e => (e.RewardTempHp > 0 || e.RewardHeal > 0)
                             && (e.SourceId == user.Id || grid.Combatants.Any(c => c.Id == e.SourceId && c.IsAllyOf(user)))).ToList())
                {
                    if (reward.RewardTempHp > 0) user.HitPoints.GainTemporary(reward.RewardTempHp);
                    if (reward.RewardHeal > 0) user.Heal(reward.RewardHeal);
                    outcome.Log.Add($"{user.Id} gains {Math.Max(reward.RewardTempHp, reward.RewardHeal)} {(reward.RewardTempHp > 0 ? "temporary hit points" : "hit points")} ({reward.Name}).");
                }
            if (power.ByHits.Count > 0)
                foreach (var target in targets)
                {
                    int hits = outcome.Targets.Count(t => t.Target == target && t.Hit);
                    var entry = power.ByHits.Where(e => e.Hits <= hits).OrderByDescending(e => e.Hits).FirstOrDefault();
                    if (entry != null) ctx.Apply(entry.Steps, target, crit: false, fromMiss: false, result: results[target]);
                }
            // The Effect line applies once per target, after its attacks.
            foreach (var target in targets) ctx.Apply(power.Effect, target, crit: false, fromMiss: false, result: results[target]);
            AfterPowerFeats(user, power, outcome, choices);
            ctx.RacialAfterPower(a != null, kind);
            // Ferocious Rebuke feat: infernal wrath "can push the target 1 square in addition to any damage you deal" (PHB p. 195).
            if (power.Id == "tiefling-infernal-wrath" && user.HasFeat("ferocious-rebuke"))
                foreach (var target in targets.Where(t => t.HitPoints.State != LifeState.Dead && grid.IsPlaced(t)))
                {
                    outcome.Log.Add($"{user.Id} pushes {target.Id} (Ferocious Rebuke).");
                    ctx.Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.Push, Distance = 1 } }, target, crit: false, fromMiss: false);
                }
            // "Recharge when the attack misses" (MV Common Bandit's dazing strike): regained when no target was hit.
            // Reliable: not expended if it misses every target (02_combat_and_conditions.md, keyword table).
            if ((power.RechargeOnMiss || power.HasKeyword("Reliable")) && a != null && outcome.Targets.Count > 0 && outcome.Targets.All(t => !t.Hit)
                && user.Powers.IsRegistered(power.Id))
            {
                user.Powers.Recharge(power.Id);
                outcome.Log.Add($"{power.Name} missed and recharges.");
            }
            // A crossbow needs loading again; a thrown weapon lands by its target (Brief 08 G11, G12).
            if (ranged && power.HasKeyword("Weapon"))
            {
                var landed = Hands.AfterRangedAttack(user, RangedWeaponOf(user), targets[0], grid);
                if (landed != null) outcome.Log.Add($"The {landed.Weapon.Name.ToLowerInvariant()} lands at {targets[0].Id}'s feet.");
            }
            return outcome;
        }

        /// <summary>
        /// A power that targets one conjuration or zone (dispel magic): "Attack: Intelligence vs. the Will defense of the creator of the
        /// conjuration or the zone. Hit: The conjuration or the zone is destroyed. All its effects end." Ref: wizard_part1of2.md
        /// "Dispel Magic — Wizard Utility 6"; 02 §5 "Conjuration (RC p. 117)" ("unless an attack specifically targets conjurations").
        /// </summary>
        private static PowerOutcome ResolveDispel(BattleGrid grid, Combatant user, PowerDefinition power, IRandomProvider random, ResolveOptions options)
        {
            var zone = options.TargetZone;
            var reason = CheckUse(grid, user, power, Array.Empty<Combatant>(), null, null, zone);
            if (reason != null) return PowerOutcome.Fail(reason);
            var outcome = new PowerOutcome { Used = true, Zone = null };
            outcome.Log.Add($"{user.Id} uses {power.Name} on {zone.Owner.Id}'s {zone.Name}.");
            if (power.Attack != null && !power.Attack.NoOpportunity) outcome.ProvokedOpportunityAttacks.AddRange(Movement.ProvokedByRangedOrArea(grid, user));
            int bonus = AttackBonus(user, power, options);
            int defense = zone.Owner.Defense(power.Attack.Defense);
            var roll = AttackRolls.Roll(random, bonus, defense);
            outcome.Log.Add($"{user.Id} rolls {roll.Natural} {(bonus >= 0 ? "+" : "-")} {Math.Abs(bonus)} = {roll.Total} against {zone.Owner.Id}'s {power.Attack.Defense} {defense}: {(roll.IsHit ? "hit" : "miss")}.");
            if (roll.IsHit)
                foreach (var line in Zones.Dispel(grid, zone)) outcome.Log.Add(line);
            return outcome;
        }

        /// <summary>Null if the user meets a power's Requirement line, otherwise why not. Ref: the class files' power entries
        /// (Requirement); weapon groups and properties from 06 weapons tables.</summary>
        public static string RequirementUnmet(Combatant user, RequirementKind req) => RequirementUnmet(user, req, null);

        /// <summary>
        /// As <see cref="RequirementUnmet(Combatant, RequirementKind)"/>, for a melee (<paramref name="ranged"/> false) or a
        /// ranged attack (true); null accepts either. A ranged attack checks the ranged or thrown weapon it would use.
        /// </summary>
        public static string RequirementUnmet(Combatant user, RequirementKind req, bool? ranged)
        {
            bool Group(WeaponDefinition x, string g) => x != null && x.Groups.Any(y => string.Equals(y, g, StringComparison.OrdinalIgnoreCase));
            var melee = MeleeWeaponOf(user);
            var shot = RangedWeaponOf(user);
            bool twoMelee = melee != null && user.OffHandWeapon != null && !user.OffHandWeapon.Ranged;
            bool tryMelee = ranged != true, tryRanged = ranged != false;
            bool Any(Func<WeaponDefinition, bool> ok) => (tryMelee && melee != null && ok(melee)) || (tryRanged && shot != null && ok(shot));
            switch (req)
            {
                case RequirementKind.UsingShield:
                    return user.Shield == null ? "requires a shield" : null;
                case RequirementKind.DyingAllyNoActionPoint:
                    return user.ActionPoints.UsedThisEncounter ? "you have spent an action point this encounter" : null;
                case RequirementKind.TwoHandedMelee:
                    return melee != null && user.WieldingTwoHanded ? null : "requires a melee weapon wielded in two hands";
                case RequirementKind.Raging:
                    return PrimalFeatures.Raging(user) ? null : "you must be raging";
                case RequirementKind.UserBloodied:
                    return user.HitPoints.IsBloodied ? null : "requires being bloodied";
                case RequirementKind.LightBlade:
                    return Any(w => Group(w, "Light blade")) ? null : "requires a light blade";
                case RequirementKind.CrossbowLightBladeOrSling:
                    return Any(w => Group(w, "Crossbow") || Group(w, "Light blade") || Group(w, "Sling")) ? null : "requires a crossbow, a light blade or a sling";
                case RequirementKind.CrossbowLightThrownOrSling:
                    return Any(w => Group(w, "Crossbow") || Group(w, "Sling") || w.HasProperty("Light thrown"))
                        ? null : "requires a crossbow, a light thrown weapon or a sling";
                case RequirementKind.TwoMeleeWeapons:
                    return tryMelee && twoMelee ? null : "requires two melee weapons";
                case RequirementKind.RangedWeapon:
                    return tryRanged && shot != null && shot.Ranged ? null : "requires a ranged weapon";
                case RequirementKind.TwoMeleeWeaponsOrRanged:
                    return (tryMelee && twoMelee) || (tryRanged && shot != null && shot.Ranged) ? null : "requires two melee weapons or a ranged weapon";
                default:
                    return null;
            }
        }

        /// <summary>Whether the user's weapon and ability allow the extra attack of a power such as rain of blows.</summary>
        private static bool ExtraAttackAllowed(Combatant user, ExtraAttackRule rule) =>
            WeaponInGroups(user.MainWeapon, rule.Groups) && user.AbilityScores.TryGetValue(rule.Ability, out var score) && score >= rule.MinScore;

        /// <summary>
        /// The target of a power's extra attack: the creature the first attack was made against, or another enemy within reach
        /// ("either the target or a different creature"); the user picks when there is a choice.
        /// </summary>
        private static Combatant ExtraAttackTarget(BattleGrid grid, Combatant user, PowerDefinition power, List<Combatant> order, IPowerChoices choices)
        {
            var candidates = grid.Combatants
                .Where(c => !c.IsAllyOf(user) && c.HitPoints.State != LifeState.Dead && grid.IsPlaced(c) && InRange(grid, user, power, c, false) == null)
                .OrderBy(c => order.Contains(c) ? 0 : 1).ToList();
            if (candidates.Count == 0) return null;
            return candidates.Count == 1 ? candidates[0] : choices?.ChooseCreature(user, candidates) ?? candidates[0];
        }

        /// <summary>Whether the weapon is in one of the named weapon groups ("Light blade", "Spear"...).</summary>
        internal static bool WeaponInGroups(WeaponDefinition w, IEnumerable<string> groups) =>
            w != null && groups.Any(g => w.Groups.Any(y => string.Equals(y, g, StringComparison.OrdinalIgnoreCase)));

        /// <summary>The melee weapon in the main hand, or null.</summary>
        public static WeaponDefinition MeleeWeaponOf(Combatant user) =>
            user.MainWeapon != null && !user.MainWeapon.Ranged ? user.MainWeapon : null;

        /// <summary>
        /// The weapon a melee weapon attack uses: the main hand's melee weapon; else a held ranged weapon, wielded as an improvised
        /// melee weapon; else an unarmed attack (01_mundane_equipment.md "Weapon Categories": ranged weapons can be wielded as
        /// improvised melee weapons; "Improvised weapons" table: one-handed 1d4, two-handed 1d8, unarmed attack 1d4).
        /// </summary>
        public static WeaponDefinition MeleeAttackWeapon(Combatant user)
        {
            if (MeleeWeaponOf(user) != null) return user.MainWeapon;
            var im = user.Improvised;
            if (im == null) return user.MainWeapon;
            if (user.MainWeapon != null) return user.MainWeapon.TwoHanded ? im.TwoHanded : im.OneHanded;
            return im.Unarmed;
        }

        /// <summary>
        /// The weapon for a ranged weapon attack: a held ranged weapon, or a held thrown weapon; null if none. For heroes this
        /// follows what they hold (Brief 08 G11); a monster with a ranged main weapon uses it.
        /// </summary>
        public static WeaponDefinition RangedWeaponOf(Combatant user) => Hands.HeldRangedWeapon(user);

        /// <summary>The attack kind of a use of a power: melee or ranged for "melee or ranged weapon" powers.</summary>
        public static AttackKind AttackKindOf(PowerDefinition power, bool ranged) =>
            power.Range.Kind == RangeKind.MeleeOrRangedWeapon ? (ranged ? AttackKind.Ranged : AttackKind.Melee) : power.Range.AttackKind;

        /// <summary>
        /// Whether a use of a weapon power is ranged: true for ranged weapon powers, false for melee ones; for "melee or ranged
        /// weapon" powers, melee when every target can be attacked in melee, otherwise ranged when every target can be shot.
        /// Null if neither works (or the power isn't a weapon power).
        /// </summary>
        public static bool? RangedMode(BattleGrid grid, Combatant user, PowerDefinition power, IReadOnlyList<Combatant> targets)
        {
            switch (power.Range.Kind)
            {
                case RangeKind.RangedWeapon: return true;
                case RangeKind.MeleeWeapon: return false;
                case RangeKind.MeleeOrRangedWeapon:
                    // Melee with a melee weapon in hand; otherwise shoot or throw if possible, and only then an improvised or
                    // unarmed melee attack.
                    foreach (var r in MeleeWeaponOf(user) != null ? new[] { false, true } : new[] { true, false })
                        if (RequirementUnmet(user, power.Requirement, r) == null && targets.All(t => InRange(grid, user, power, t, r) == null))
                            return r;
                    return null;
                default: return null;
            }
        }

        private static bool IsEach(TargetKind k) => k == TargetKind.EachCreature || k == TargetKind.EachEnemy || k == TargetKind.EachAlly || k == TargetKind.EachUndead || k == TargetKind.SelfAndAllies;

        /// <summary>
        /// Close blasts, area bursts, and close bursts that hit each creature in them: the user picks an area (one of
        /// <see cref="AreaChoices"/>) and the targets follow from it (<see cref="AreaTargets"/>).
        /// </summary>
        public static bool UsesArea(PowerDefinition p) =>
            p.Range.Kind == RangeKind.CloseBlast || p.Range.Kind == RangeKind.AreaBurst || p.Range.Kind == RangeKind.AreaWall
            || (p.Range.Kind == RangeKind.CloseBurst && (IsEach(p.Target.Kind) || AreaZoneOf(p) != null));

        /// <summary>The zone (not a one-square conjuration) a power creates in its area: consecrated ground, stinking cloud, wall of fire.</summary>
        public static ZoneDefinition AreaZoneOf(PowerDefinition power) =>
            power.Effect.FirstOrDefault(s => s.Kind == StepKind.Zone && s.Zone != null && !s.Zone.Conjuration && s.Zone.Anchor == ZoneAnchor.None)?.Zone;

        /// <summary>
        /// Every area the user could pick for a close or area power. Ref: 02 "Areas of Effect (RC pp. 108–110)": a blast N
        /// is an N×N area adjacent to the user's space; a burst N extends N squares from its origin square, which for an
        /// area burst is within range and in line of effect.
        /// </summary>
        public static List<GridRect> AreaChoices(BattleGrid grid, Combatant user, PowerDefinition p)
        {
            var list = new List<GridRect>();
            int n = FeatsInCombat.BlastSize(user, p);
            var s = grid.SpaceOf(user);
            switch (p.Range.Kind)
            {
                case RangeKind.CloseBurst:
                    list.Add(Targeting.CloseBurst(grid, user, n));
                    if (FeatsInCombat.CloseOriginReach(user, p) is var far && far > 0)
                        foreach (var q in OriginSquares(grid, user, far))
                            if (!list.Any(a => SameRect(a, Targeting.AreaBurst(q, n)))) list.Add(Targeting.AreaBurst(q, n));
                    break;
                case RangeKind.CloseBlast:
                    int reach = FeatsInCombat.CloseOriginReach(user, p);
                    for (int y = s.Y - n - reach; y <= s.Y + s.Height + reach; y++)
                    for (int x = s.X - n - reach; x <= s.X + s.Width + reach; x++)
                    {
                        var r = new GridRect(x, y, n, n);
                        if (Targeting.IsValidBlast(grid, user, r, n)
                            || (reach > 0 && OriginSquares(grid, user, reach).Any(q => !r.Contains(q) && GridGeometry.Adjacent(r, GridRect.Square(q)))))
                            list.Add(r);
                    }
                    break;
                case RangeKind.AreaBurst:
                    for (int y = 0; y < grid.Height; y++)
                    for (int x = 0; x < grid.Width; x++)
                        if (Targeting.AreaOriginValid(grid, user, new GridPos(x, y), p.Range.Distance))
                            list.Add(Targeting.AreaBurst(new GridPos(x, y), n));
                    break;
                case RangeKind.AreaWall:
                    // A wall is a straight line of n squares, across or up and down (a bent wall isn't offered; Docs/Briefs 13 §3).
                    for (int y = 0; y < grid.Height; y++)
                    for (int x = 0; x < grid.Width; x++)
                    foreach (var r in n == 1 ? new[] { new GridRect(x, y, 1, 1) } : new[] { new GridRect(x, y, n, 1), new GridRect(x, y, 1, n) })
                    {
                        if (!grid.InBounds(r)) continue;
                        var squares = r.Squares().OrderBy(q => Targeting.Range(grid, s, GridRect.Square(q))).ToList();
                        if (squares.Any(q => grid[q].Blocking)) continue;
                        if (Targeting.IsValidWall(grid, user, squares, n, p.Range.Distance, solid: false, out _)) list.Add(r);
                    }
                    break;
            }
            return list;
        }

        /// <summary>The squares within <paramref name="reach"/> of the user that it has line of effect to (Arcane Reach).</summary>
        private static IEnumerable<GridPos> OriginSquares(BattleGrid grid, Combatant user, int reach)
        {
            var s = grid.SpaceOf(user);
            for (int y = s.Y - reach; y < s.Y + s.Height + reach; y++)
            for (int x = s.X - reach; x < s.X + s.Width + reach; x++)
            {
                var q = new GridPos(x, y);
                if (grid.InBounds(GridRect.Square(q)) && !grid[q].Blocking && GridGeometry.LineOfEffect(grid, s, GridRect.Square(q))) yield return q;
            }
        }

        /// <summary>Spell Focus, Feywild Protection and Solid Sound.</summary>
        private static void AfterPowerFeats(Combatant user, PowerDefinition power, PowerOutcome outcome, IPowerChoices choices)
        {
            if (user.Feats.Count == 0) return;
            if (user.HasFeat("spell-focus") && power.Owner == "wizard")
                foreach (var t in outcome.Targets)
                    foreach (var e in t.Target.Effects.Where(e => e.SourceId == user.Id && e.Duration == DurationKind.SaveEnds))
                        e.OwnSavePenalty = Math.Max(e.OwnSavePenalty, 2);
            // Solid Sound: +2 to Fortitude, Reflex or Will until the end of your next turn after a thunder or force power.
            if (user.HasFeat("solid-sound") && (power.HasKeyword("Thunder") || power.HasKeyword("Force")))
            {
                var defenses = new[] { DefenseKind.Fortitude, DefenseKind.Reflex, DefenseKind.Will };
                int pick = choices?.ChooseOption(user, "Solid Sound: +2 to which defense?", defenses.Select(d => d.ToString()).ToList()) ?? 0;
                user.AddEffect(new Effect("Solid Sound", user.Id, DurationKind.EndOfNextTurn, user.Id)
                    { DefenseModifier = 2, DefenseOnly = defenses[pick >= 0 && pick < 3 ? pick : 0], Beneficial = true }, user.Id);
            }
            if (power.Id == "eladrin-fey-step" && user.HasFeat("feywild-protection"))
                user.AddEffect(new Effect("Feywild Protection", user.Id, DurationKind.EndOfNextTurn, user.Id) { DefenseModifier = 2, Beneficial = true }, user.Id);
        }

        private static bool SameRect(GridRect a, GridRect b) => a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height;

        /// <summary>The origin square of an area: the user's space for close powers, the centre square for an area burst.</summary>
        private static GridRect AreaOrigin(BattleGrid grid, Combatant user, PowerDefinition p, GridRect area)
        {
            if (p.Range.Kind == RangeKind.AreaWall)
            {
                // The wall's origin square is the one nearest the user.
                var s = grid.SpaceOf(user);
                return GridRect.Square(area.Squares().OrderBy(q => Targeting.Range(grid, s, GridRect.Square(q))).First());
            }
            if (p.Range.Kind == RangeKind.AreaBurst) return GridRect.Square(new GridPos(area.X + p.Range.Size, area.Y + p.Range.Size));
            if (FeatsInCombat.CloseOriginReach(user, p) is var reach && reach > 0)
            {
                int n = FeatsInCombat.BlastSize(user, p);
                if (p.Range.Kind == RangeKind.CloseBurst)
                {
                    if (!SameRect(area, Targeting.CloseBurst(grid, user, n))) return GridRect.Square(new GridPos(area.X + n, area.Y + n));
                }
                else if (!Targeting.IsValidBlast(grid, user, area, n))
                    foreach (var q in OriginSquares(grid, user, reach))
                        if (!area.Contains(q) && GridGeometry.Adjacent(area, GridRect.Square(q))) return GridRect.Square(q);
            }
            return grid.SpaceOf(user);
        }

        /// <summary>
        /// The creatures a power picked by area affects: every matching creature with a square in the area and line of
        /// effect from the origin square. A close burst or blast doesn't affect its user; an area burst can.
        /// Ref: 02 "Choosing Targets (RC pp. 105–108)" ("each creature in the burst" includes every one), "Areas of Effect".
        /// </summary>
        public static List<Combatant> AreaTargets(BattleGrid grid, Combatant user, PowerDefinition p, GridRect area) =>
            AreaTargets(grid, user, p, area, includeAllies: false);

        /// <summary>The creatures in the area, every creature when <paramref name="includeAllies"/> (whatever the target line says).</summary>
        private static List<Combatant> AreaTargets(BattleGrid grid, Combatant user, PowerDefinition p, GridRect area, bool includeAllies)
        {
            if (p.Target.Kind == TargetKind.None) return new List<Combatant>(); // it affects squares, not creatures (a wall, sacred circle)
            var origin = AreaOrigin(grid, user, p, area);
            var found = grid.Combatants
                .Where(c => c.HitPoints.State != LifeState.Dead && grid.SpaceOf(c).Overlaps(area))
                .Where(c => p.Range.Kind == RangeKind.AreaBurst || p.Range.Kind == RangeKind.AreaWall || c != user || p.Target.Kind == TargetKind.SelfAndAllies)
                .Where(c => includeAllies || TargetKindAllows(p.Target.Kind, user, c))
                .Where(c => !p.Target.MarkedByUser || c.MarkedBy == user.Id)
                .Where(c => GridGeometry.LineOfEffect(grid, origin, grid.SpaceOf(c)))
                .ToList();
            // Spell Accuracy (PHB p. 207): squares up to the Wisdom modifier are left out, the ones allies stand in.
            if (!includeAllies && user.HasFeat("spell-accuracy") && p.Owner == "wizard")
                foreach (var ally in found.Where(c => c != user && c.IsAllyOf(user)).Take(Math.Max(0, user.AbilityModifier(Ability.Wisdom))).ToList())
                    found.Remove(ally);
            return found;
        }

        private static bool TargetKindAllows(TargetKind kind, Combatant user, Combatant t)
        {
            switch (kind)
            {
                case TargetKind.Enemy:
                case TargetKind.EachEnemy: return !t.IsAllyOf(user);
                case TargetKind.Ally:
                case TargetKind.EachAlly: return t.IsAllyOf(user) && t != user;
                case TargetKind.SelfOrAlly:
                case TargetKind.SelfAndAllies: return t.IsAllyOf(user);
                case TargetKind.EachUndead: return t.Keywords.Contains("Undead");
                default: return true;
            }
        }

        /// <summary>Null if the power can be used on these targets, otherwise why not.</summary>
        private static int TargetLimit(Combatant user, PowerDefinition power) =>
            power.Target.Count + (power.Id == "paladin-divine-challenge" && user.Effects.Any(e => e.DoubleChallenge) ? 1 : 0);

        public static string CheckUse(BattleGrid grid, Combatant user, PowerDefinition power, IReadOnlyList<Combatant> targets,
            GridRect? area = null, bool? ranged = null, PowerZone zone = null, bool skipReach = false)
        {
            // Just radiance: the creature "cannot make an attack that does not include you".
            if (power.Attack != null && targets.Count > 0)
                foreach (var held in user.Effects.Where(e => e.MustIncludeId != null))
                    if (targets.All(t => t.Id != held.MustIncludeId)) return $"the attack must include {held.MustIncludeId}";
            if (power.Target.Kind == TargetKind.ConjurationOrZone)
            {
                var unmetZone = RequirementUnmet(user, power.Requirement, null);
                if (unmetZone != null) return unmetZone;
                if (targets != null && targets.Count > 0) return "the power targets a conjuration or a zone";
                return zone == null ? "choose a conjuration or a zone" : Zones.DispelProblem(grid, user, power, zone);
            }
            // Close quarters: an adjacent enemy that is at least Large and larger than the user.
            if (power.Effect.Any(s => s.Kind == StepKind.ShareSpace))
            {
                if (targets == null || targets.Count != 1) return "choose one adjacent creature";
                var why = CloseQuarters.Eligible(grid, user, targets[0]);
                if (why != null) return why;
            }
            // The host's shake-off attack can only be made against the creature in its space.
            if (power.Id == CloseQuarters.ShakeOffId && targets != null && targets.Any(t => grid.HostOf(t) != user)) return "that creature isn't in your space";
            // Rune of peace: "the target cannot attack (save ends)", "cannot attack you until the end of your next turn".
            if (power.Attack != null)
            {
                if (user.CannotAttackAnyone) return "it cannot attack";
                if (targets != null && targets.Any(t => user.CannotAttack(t))) return "it cannot attack that creature";
            }
            // Weapon of the gods: the target is a creature holding a weapon.
            if (power.Effect.Any(s => s.Kind == StepKind.WeaponBlessing) && targets != null && targets.Any(t => t.MainWeapon == null && t.OffHandWeapon == null))
                return "the target must hold a weapon";
            if (power.Range.Kind == RangeKind.RangedWeapon) ranged = true;
            else if (power.Range.Kind != RangeKind.MeleeOrRangedWeapon) ranged = null;
            var unmet = RequirementUnmet(user, power.Requirement, ranged);
            if (unmet != null) return unmet;
            if (power.Requirement == RequirementKind.Hidden && !Stealth.IsHidden(grid.Combatants, user)) return "you must be hidden";
            if (power.Requirement == RequirementKind.DyingAllyNoActionPoint && !grid.Combatants.Any(c => c != user && c.IsAllyOf(user)
                    && c.HitPoints.State == LifeState.Dying && grid.IsPlaced(c) && grid.IsPlaced(user)
                    && Targeting.Range(grid, grid.SpaceOf(user), grid.SpaceOf(c)) <= 10))
                return "no ally within 10 squares is dying";
            if (!power.BasicAttack && power.Attack != null && user.Effects.Any(e => e.OnlyBasicAttacks)) return "only basic attacks are possible";
            if (user.Feature.SpiritForm && power.Usage == PowerUsage.Daily) return "a spirit can't use daily powers";
            if (power.Effect.Any(s => s.Kind == StepKind.SecondWind) && !Encounter.SecondWindAllowed(user)) return "second wind already used";
            if (power.Effect.Any(s => s.Kind == StepKind.DrinkPotion))
            {
                if (user.Potions < 1) return "no potions left";
                var drinker = targets != null && targets.Count > 0 ? targets[0] : user;
                if (drinker.HitPoints.SurgesRemaining < 1) return "no healing surge to spend";
            }
            // One stands alone: "You cannot use this power if any allies are within 5 squares of you."
            if (power.NoAlliesWithin > 0 && grid.IsPlaced(user)
                && grid.Combatants.Any(c => c != user && c.IsAllyOf(user) && c.HitPoints.State != LifeState.Dead && grid.IsPlaced(c)
                                            && Targeting.Range(grid, grid.SpaceOf(user), grid.SpaceOf(c)) <= power.NoAlliesWithin))
                return $"an ally is within {power.NoAlliesWithin} squares";
            if (power.Attack != null && power.Attack.SpendsHealingSurge && user.HitPoints.SurgesRemaining < 1) return "no healing surge to spend";
            if (TriggerInfo.UsesSubject(power.Trigger) && targets.Count == 0) return null;
            if (power.Range.IsPersonal || power.Target.Kind == TargetKind.Self)
                return targets.Count == 0 || (targets.Count == 1 && targets[0] == user) ? null : "a personal power has no other targets";
            // A zone or wall with no attack and no targets (consecrated ground, sacred circle, wall of fire): only the area is chosen.
            if (power.Target.Kind == TargetKind.None && UsesArea(power))
            {
                if (targets.Count > 0) return "the power has no targets";
                if (area == null) return "choose an area";
                return AreaChoices(grid, user, power).Any(a => SameRect(a, area.Value)) ? null : "that area can't be chosen";
            }
            // A conjuration placed on a square (guardian of faith).
            if (power.Target.Kind == TargetKind.None)
            {
                if (targets.Count > 0) return "the power has no targets";
                var conj = ConjurationOf(power);
                return conj == null || Zones.PlacementSquares(grid, user, power).Count > 0 ? null : $"no square within range for the {conj.Name}";
            }
            // Flaming sphere: the target must be next to a square where the sphere can appear.
            if (power.Target.AdjacentToConjuration)
            {
                if (targets.Count != 1) return "one target";
                var t = targets[0];
                if (!grid.IsPlaced(t) || t.HitPoints.State == LifeState.Dead) return "no target";
                var problem = TargetKindProblem(power, user, t);
                if (problem != null) return problem;
                return Zones.PlacementSquares(grid, user, power, t).Count > 0 ? null : $"no square within range next to {t.Id} for the {ConjurationOf(power)?.Name ?? "conjuration"}";
            }
            bool each = IsEach(power.Target.Kind);
            if (power.Range.Kind == RangeKind.CloseBlast || power.Range.Kind == RangeKind.AreaBurst || power.Range.Kind == RangeKind.AreaWall)
            {
                if (area == null) return "choose an area";
                if (!AreaChoices(grid, user, power).Any(a => SameRect(a, area.Value))) return "that area can't be chosen";
                var inArea = AreaTargets(grid, user, power, area.Value);
                if (targets.Any(t => !inArea.Contains(t))) return "a target isn't in the area";
                if (each)
                    return inArea.All(targets.Contains) ? null : "each creature in the area must be a target";
                if (targets.Count == 0) return "no target";
                if (targets.Count > TargetLimit(user, power)) return $"at most {power.Target.Count} target(s)";
                return targets.Distinct().Count() == targets.Count ? null : "the same creature twice";
            }
            if (targets.Count == 0) return "no target";
            if (!each && targets.Count > TargetLimit(user, power)) return $"at most {power.Target.Count} target(s)";
            if (power.Target.Exact && targets.Count != power.Target.Count) return $"needs {power.Target.Count} targets";
            if (power.Effect.Any(s => s.Kind == StepKind.TransferSurge) && user.HitPoints.SurgesRemaining < 1) return "no healing surge left";
            if (power.Target.Keywords.Count > 0 && targets.Any(t => !power.Target.Keywords.Any(k => t.Keywords.Contains(k))))
                return $"the target must be {string.Join(" or ", power.Target.Keywords)}";
            if (power.Target.RequiresAnyCondition.Count > 0 && targets.Any(t => !power.Target.RequiresAnyCondition.Any(c => t.Conditions.Has(c))))
                return $"the target must be {string.Join(", ", power.Target.RequiresAnyCondition.Select(c => c.ToString().ToLowerInvariant()))}";
            if (power.Target.Bloodied && targets.Any(t => !t.HitPoints.IsBloodied)) return "the target must be bloodied";
            if (power.Target.GrantingCombatAdvantage && targets.Any(t => !AttackContext.HasCombatAdvantage(grid, user, t, power.Range.AttackKind)))
                return "the target must grant combat advantage";
            if (power.OnlyAgainstGrabbed && grid.Combatants.Any(g => Grabs.GrabsOn(g).Any(e => e.SourceId == user.Id)) && targets.Any(t => !Grabs.GrabsOn(t).Any(e => e.SourceId == user.Id)))
                return "it can use this only against the creature it is grabbing";
            if (power.Target.GrabbedByUser && targets.Any(t => !Grabs.GrabsOn(t).Any(e => e.SourceId == user.Id)))
                return "the target must be grabbed by the user";
            if (power.Target.MarkedByUser && targets.Any(t => t.MarkedBy != user.Id))
                return "the target must be marked by the user";
            if (power.Target.OathTargetOnly && targets.Any(t => AvengerFeatures.OathTarget(user) != t.Id))
                return "the target must be your oath of enmity target";
            if (power.Target.QuarryOnly && targets.Any(t => !user.Feature.HasQuarry(t.Id)))
                return "the target must be your quarry";
            if (power.Target.MaxSize != null && targets.Any(t => t.Size.Category() > power.Target.MaxSize.Value.Category()))
                return $"the target must be {power.Target.MaxSize.Value.ToString().ToLowerInvariant()} or smaller";
            if (power.Target.NoLargerThanUser && targets.Any(t => t.Size.Category() > user.Size.Category()))
                return "the target must be your size or smaller";
            if (power.Target.Kind == TargetKind.Creature && targets.Any(t => t != user && t.Effects.Any(e => e.Untargetable)))
                return "that creature can't be targeted";
            if (targets.Distinct().Count() != targets.Count) return "the same creature twice";
            if (power.Target.WithinEachOther > 0)
                foreach (var t1 in targets)
                foreach (var t2 in targets)
                    if (t1 != t2 && Targeting.Range(grid, grid.SpaceOf(t1), grid.SpaceOf(t2)) > power.Target.WithinEachOther)
                        return $"the targets must be within {power.Target.WithinEachOther} squares of each other";
            if (power.Range.Kind == RangeKind.MeleeOrRangedWeapon && !skipReach)
            {
                // One mode for the whole power: melee against every target, or ranged against every target.
                var modes = ranged != null ? new[] { ranged.Value } : new[] { false, true };
                string why = null;
                foreach (var r in modes)
                {
                    why = RequirementUnmet(user, power.Requirement, r)
                          ?? targets.Select(t => TargetKindProblem(power, user, t) ?? InRange(grid, user, power, t, r)).FirstOrDefault(x => x != null);
                    if (why == null) return null;
                }
                return why;
            }
            foreach (var t in targets)
            {
                if (power.Target.Kind == TargetKind.Enemy && t.IsAllyOf(user)) return $"{t.Id} isn't an enemy";
                if (power.Target.Kind == TargetKind.Ally && !t.IsAllyOf(user)) return $"{t.Id} isn't an ally";
                if (power.Target.Kind == TargetKind.SelfOrAlly && !t.IsAllyOf(user)) return $"{t.Id} isn't you or an ally";
                if (power.Target.Kind == TargetKind.Creature && t == user) return "can't target itself";
                var why = skipReach ? null : InRange(grid, user, power, t);
                if (why != null) return why;
            }
            if (each && power.Range.Kind == RangeKind.CloseBurst)
            {
                var all = AreaTargets(grid, user, power, FeatsInCombat.CloseOriginReach(user, power) > 0 && area != null
                    ? area.Value : Targeting.CloseBurst(grid, user, FeatsInCombat.BlastSize(user, power)));
                if (!all.All(targets.Contains)) return "each creature in the burst must be a target";
            }
            return null;
        }

        /// <summary>The conjuration a power creates, or null.</summary>
        public static ZoneDefinition ConjurationOf(PowerDefinition power) =>
            power.Effect.FirstOrDefault(s => s.Kind == StepKind.Zone && s.Zone != null && s.Zone.Conjuration)?.Zone;

        private static string TargetKindProblem(PowerDefinition power, Combatant user, Combatant t)
        {
            if (power.Target.Kind == TargetKind.Enemy && t.IsAllyOf(user)) return $"{t.Id} isn't an enemy";
            if (power.Target.Kind == TargetKind.Ally && !t.IsAllyOf(user)) return $"{t.Id} isn't an ally";
            if (power.Target.Kind == TargetKind.SelfOrAlly && !t.IsAllyOf(user)) return $"{t.Id} isn't you or an ally";
            if (power.Target.Kind == TargetKind.Creature && t == user) return "can't target itself";
            return null;
        }

        /// <summary>The creature hits itself with its melee basic attack's Hit line (bloody path).</summary>
        public static List<string> HitSelf(BattleGrid grid, Combatant who, IRandomProvider random)
        {
            var basic = who.MeleeBasicAttack;
            if (basic == null) return new List<string>();
            var outcome = new PowerOutcome { Used = true, Power = basic };
            var own = new Context(grid, who, basic, random, null, who.Id, outcome, new ResolveOptions(), ranged: false);
            own.Apply(basic.Hit, who, crit: false, fromMiss: false);
            return outcome.Log.Lines.ToList();
        }

        private static string InRange(BattleGrid grid, Combatant user, PowerDefinition power, Combatant target) =>
            InRange(grid, user, power, target, power.Range.Kind == RangeKind.MeleeOrRangedWeapon ? RangedMode(grid, user, power, new[] { target }) ?? false : (bool?)null);

        private static string InRange(BattleGrid grid, Combatant user, PowerDefinition power, Combatant target, bool? ranged)
        {
            var from = grid.SpaceOf(user);
            var to = grid.SpaceOf(target);
            int distance = Targeting.Range(grid, from, to);
            int max;
            // Benign transposition: "One ally within a number of squares equal to your Wisdom modifier".
            if (power.Target.WithinAbility != null && target.IsAllyOf(user))
            {
                int reach = Math.Max(0, user.AbilityModifier(power.Target.WithinAbility.Value));
                if (distance > reach) return $"{target.Id} is out of range ({distance} > {reach})";
                return GridGeometry.LineOfEffect(grid, from, to) ? null : $"no line of effect to {target.Id}";
            }
            var kind = power.Range.Kind;
            if (kind == RangeKind.MeleeOrRangedWeapon) kind = ranged == true ? RangeKind.RangedWeapon : RangeKind.MeleeWeapon;
            switch (kind)
            {
                case RangeKind.Melee:
                    max = power.Range.Distance;
                    break;
                case RangeKind.MeleeTouch:
                    max = Math.Max(1, user.Reach);
                    break;
                case RangeKind.MeleeWeapon:
                    max = Targeting.MeleeWeaponReach(user, MeleeWeaponOf(user)?.HasProperty("Reach") ?? false);
                    break;
                case RangeKind.Ranged:
                    max = power.Range.Distance;
                    break;
                case RangeKind.RangedWeapon:
                {
                    var w = RangedWeaponOf(user);
                    if (w?.LongRange == null) return "no ranged weapon in hand";
                    var cannot = Hands.CannotShoot(user, w);
                    if (cannot != null) return cannot;
                    max = FeatsInCombat.LongRange(user, w);
                    break;
                }
                case RangeKind.RangedSight:
                    if (!user.Conditions.CanSee || !GridGeometry.LineOfSight(grid, from, to)) return $"can't see {target.Id}";
                    return GridGeometry.LineOfEffect(grid, from, to) ? null : $"no line of effect to {target.Id}";
                case RangeKind.CloseBurst:
                    if (!Targeting.CloseBurst(grid, user, FeatsInCombat.BlastSize(user, power) + FeatsInCombat.CloseOriginReach(user, power)).Overlaps(to))
                        return $"{target.Id} isn't in the burst";
                    return GridGeometry.LineOfEffect(grid, from, to) ? null : $"no line of effect to {target.Id}";
                default:
                    return $"{power.Range.Kind} targeting isn't supported yet";
            }
            if (distance > max) return $"{target.Id} is out of range ({distance} > {max})";
            return GridGeometry.LineOfEffect(grid, from, to) ? null : $"no line of effect to {target.Id}";
        }

        /// <summary>
        /// The attack bonus before situational modifiers: a monster's printed bonus; or ability modifier + half level +
        /// the power's own bonus + weapon proficiency for weapon powers. Ref: Brief 01 (AttackRolls.AdventurerAttackModifier); Brief 05 D6.
        /// </summary>
        public static int AttackBonus(Combatant user, PowerDefinition power, ResolveOptions options = null) =>
            AttackBonus(user, power, power.Attack, options);

        /// <summary>The attack bonus for one of a power's attacks (the primary one, or its secondary attack).</summary>
        public static int AttackBonus(Combatant user, PowerDefinition power, AttackDefinition a, ResolveOptions options = null) =>
            AttackBonus(user, power, a, options, DefaultWeapon(user, power, options?.Ranged ?? false), options?.Ranged ?? power.Range.Kind == RangeKind.RangedWeapon);

        /// <summary>A ranged basic attack with a heavy thrown weapon uses Strength for attack and damage
        /// (01_mundane_equipment.md "Weapon properties": Heavy thrown).</summary>
        private static bool HeavyThrownBasic(PowerDefinition power, WeaponDefinition weapon, bool ranged) =>
            power.BasicAttack && ranged && weapon != null && weapon.HasProperty("Heavy thrown");

        /// <summary>The weapon a weapon power uses when nothing else says: the ranged weapon for ranged uses, else the main weapon.</summary>
        private static WeaponDefinition DefaultWeapon(Combatant user, PowerDefinition power, bool ranged) =>
            !power.HasKeyword("Weapon") ? user.MainWeapon
            : power.Range.Kind == RangeKind.RangedWeapon || (power.Range.Kind == RangeKind.MeleeOrRangedWeapon && ranged) ? RangedWeaponOf(user)
            : MeleeAttackWeapon(user);

        private static int AttackBonus(Combatant user, PowerDefinition power, AttackDefinition a, ResolveOptions options,
            WeaponDefinition weapon, bool ranged)
        {
            int situational = 0;
            if (options != null && options.Charge) situational += 1;
            // Powerful Charge: "When you charge, ... a +2 bonus to bull rush attempts" (feats part 2, PHB p. 199).
            if (options != null && options.Charge && power.Id == HeroFactory.BullRush && user.HasFeat("powerful-charge")) situational += 2;
            if (options != null) situational += options.AttackBonus; // fox's cunning: + Wisdom modifier to the basic attack
            if (options != null && options.OpportunityAttack && user.Has(ClassFeature.CombatSuperiority))
                situational += user.AbilityModifier(Ability.Wisdom); // Combat Superiority (fighter.md PHB p. 76)
            if (a.Bonus != null) return a.Bonus.Value + a.PowerBonus + situational;
            var others = new ModifierSet();
            if (situational != 0) others.Add(situational, BonusType.Untyped, "situational");
            // Fighter Weapon Talent: +1 to weapon attack rolls with the chosen style (fighter.md PHB p. 76, 08/2012 errata).
            if (power.HasKeyword("Weapon") && weapon != null)
            {
                bool twoHandedWeapon = weapon.TwoHanded;
                if ((twoHandedWeapon && user.Has(ClassFeature.FighterWeaponTalentTwoHanded))
                    || (!twoHandedWeapon && user.Has(ClassFeature.FighterWeaponTalentOneHanded)))
                    others.Add(1, BonusType.Untyped, "Fighter Weapon Talent");
            }
            if (user.DeathPenalty != 0) others.Add(-user.DeathPenalty, BonusType.Untyped, "Death penalty");
            // "Strength + 2 vs. AC": part of the power's attack; some grow by level (dragon breath).
            int printed = a.PowerBonus;
            if (a == power.Attack)
                foreach (var sc in power.Scaling.Where(s => s.AttackBonus != 0 && user.Level >= s.Level).OrderBy(s => s.Level))
                    printed = sc.AttackBonus;
            if (printed != 0) others.Add(printed, BonusType.Untyped, power.Id);
            // "Gain a power bonus to this attack equal to your Wisdom modifier" (hawk's talon).
            if (a.PowerBonusAbility != null && user.AbilityModifier(a.PowerBonusAbility.Value) != 0)
                others.Add(user.AbilityModifier(a.PowerBonusAbility.Value), BonusType.Power, power.Id);
            // "Weapon: If you're wielding a light blade or a spear, you gain a bonus to the attack roll equal to your Dexterity modifier."
            var cb = a.ConditionalBonus;
            if (cb != null && (cb.Groups.Count == 0 || WeaponInGroups(weapon, cb.Groups)) && (cb.Feature == null || user.Has(cb.Feature.Value)))
            {
                int wb = user.AbilityModifier(cb.Ability);
                if (cb.Half) wb = RulesMath.FloorDiv(wb, 2);
                if (wb != 0) others.Add(wb, BonusType.Untyped, power.Name);
            }
            if (power.HasKeyword("Weapon") && weapon != null && weapon.ProficiencyBonus != 0)
                others.Add(weapon.ProficiencyBonus, BonusType.Proficiency, weapon.Id);
            // Rogue Weapon Talent: +1 to weapon attack rolls with daggers (rogue.md PHB p. 117).
            if (power.HasKeyword("Weapon") && ClassFeatures.WeaponAttackBonus(user, weapon) != 0)
                others.Add(ClassFeatures.WeaponAttackBonus(user, weapon), BonusType.Untyped, "Rogue Weapon Talent");
            // A magic weapon's or implement's enhancement bonus (RC pp. 279–284).
            var magic = user.MagicItemFor(power, weapon);
            if (magic != null) others.Add(magic.Enhancement, BonusType.Enhancement, magic.Name);
            foreach (var (amount, source) in FeatsInCombat.AttackBonuses(user, power, weapon, options, AttackKindOf(power, ranged) == AttackKind.Melee))
                others.Add(amount, BonusType.Untyped, source);
            foreach (var (amount, source) in RacesInCombat.AttackBonuses(user, power))
                others.Add(amount, BonusType.Untyped, source);
            var ability = ranged && a.RangedAbility != null ? a.RangedAbility.Value : AttackAbility(user, power, a).Value;
            if (HeavyThrownBasic(power, weapon, ranged)) ability = Ability.Strength;
            return AttackRolls.AdventurerAttackModifier(user.Level, user.AbilityModifier(ability), others);
        }

        /// <summary>
        /// The ability a power's attack uses: the printed one; for "X or Y", the one chosen at character creation, or else the
        /// better modifier (Brief 07 §7).
        /// </summary>
        public static Ability? AttackAbility(Combatant user, PowerDefinition power) => AttackAbility(user, power, power.Attack);

        private static Ability? AttackAbility(Combatant user, PowerDefinition power, AttackDefinition a)
        {
            if (a == null) return null;
            if (a.Ability != null) return a.Ability;
            if (a.AbilityOptions.Count == 0) return null;
            if (user.PowerChoices.TryGetValue(power.Id, out var ch) && ch.Ability != null && a.AbilityOptions.Contains(ch.Ability.Value))
                return ch.Ability;
            return a.AbilityOptions.OrderByDescending(user.AbilityModifier).First();
        }

        /// <summary>A power the rules offer by name only (an interrupt or reaction a feature grants), so the screen can ask about it.</summary>
        public static PowerDefinition Synthetic(string id, string name, PowerAction action) => new PowerDefinition
        {
            Id = id, Name = name, Owner = "feature", Kind = PowerKind.Feature, Usage = PowerUsage.AtWill, Action = action,
            Range = new RangeDefinition { Kind = RangeKind.Personal }, Target = new TargetDefinition { Kind = TargetKind.Self },
        };

        /// <summary>The minor action that ends shadow form; the form gives it to the warlock while it lasts.</summary>
        public static PowerDefinition ShadowFormRevert()
        {
            var p = new PowerDefinition
            {
                Id = "warlock-shadow-form-revert", Name = "Revert from Shadow Form", Owner = "warlock", Kind = PowerKind.Utility, Usage = PowerUsage.AtWill,
                Action = PowerAction.Minor, Range = new RangeDefinition { Kind = RangeKind.Personal }, Target = new TargetDefinition { Kind = TargetKind.Self },
            };
            p.Effect.Add(new EffectStep { Kind = StepKind.RevertShadowForm, Applies = StepTarget.User });
            return p;
        }

        internal static bool CanOffer(Combatant owner, PowerDefinition p)
        {
            if (owner.HitPoints.State == LifeState.Dead || !owner.Conditions.CanTakeImmediateOrOpportunityActions) return false;
            bool immediate = p.Action == PowerAction.ImmediateInterrupt || p.Action == PowerAction.ImmediateReaction;
            if (immediate && !owner.ImmediateActionAvailable) return false;
            if (p.Action == PowerAction.Opportunity && owner.OpportunityActionUsedThisTurn) return false;
            if (p.WhileEffectOf != null && !owner.Effects.Any(e => e.Name.StartsWith(p.WhileEffectOf + " ("))) return false;
            return !owner.Powers.IsRegistered(p.Id) || owner.Powers.IsAvailable(p.Id);
        }

        /// <summary>
        /// Triggers from a creature's movement: enemies with "an adjacent enemy shifts or an enemy moves adjacent"
        /// (Brief 05 D7). <paramref name="positions"/> are the mover's origins after each step taken.
        /// </summary>
        public static IEnumerable<TriggerOffer> MovementTriggers(BattleGrid grid, Combatant mover, GridPos start,
            IReadOnlyList<GridPos> positions, bool shifted)
        {
            if (positions.Count == 0) yield break;
            var startSpace = BattleGrid.SpaceAt(mover, start);
            foreach (var owner in grid.Combatants.ToList())
            {
                if (owner == mover || owner.IsAllyOf(mover)) continue;
                var ownerSpace = grid.SpaceOf(owner);
                bool fires = (shifted && GridGeometry.Adjacent(startSpace, ownerSpace))
                             || positions.Any(p => GridGeometry.Adjacent(BattleGrid.SpaceAt(mover, p), ownerSpace));
                // Sudden strike, goring toss (MV Skeletal Tomb Guardian, Minotaur Soldier): "An enemy adjacent to ... shifts".
                if (shifted && GridGeometry.Adjacent(startSpace, ownerSpace))
                    foreach (var p in owner.PowerDefinitions.Where(x => x.Trigger == TriggerKind.AdjacentEnemyShifts))
                        if (CanOffer(owner, p)) yield return new TriggerOffer(owner, p, mover);
                // Impetuous spirit (MV Dragonborn Soldier): "An enemy leaves a square adjacent to the dragonborn" (moving or shifting).
                if (positions.Any() && GridGeometry.Adjacent(startSpace, ownerSpace))
                    foreach (var p in owner.PowerDefinitions.Where(x => x.Trigger == TriggerKind.EnemyLeavesAdjacent))
                        if (CanOffer(owner, p)) yield return new TriggerOffer(owner, p, mover);
                // Infernal anger (MV Duergar Guard p. 95): "An enemy adjacent to the guard moves".
                if (positions.Any() && GridGeometry.Adjacent(startSpace, ownerSpace))
                    foreach (var p in owner.PowerDefinitions.Where(x => x.Trigger == TriggerKind.AdjacentEnemyMoves))
                        if (CanOffer(owner, p)) yield return new TriggerOffer(owner, p, mover);
                if (!fires) continue;
                foreach (var p in owner.PowerDefinitions.Where(x => x.Trigger == TriggerKind.AdjacentEnemyShiftsOrEnemyMovesAdjacent))
                    if (CanOffer(owner, p)) yield return new TriggerOffer(owner, p, mover);
                // Tactical withdrawal (MV Hobgoblin Spear Soldier p. 157): "An enemy enters a square adjacent to the hobgoblin".
                if (positions.Any(p => GridGeometry.Adjacent(BattleGrid.SpaceAt(mover, p), ownerSpace)))
                    foreach (var p in owner.PowerDefinitions.Where(x => x.Trigger == TriggerKind.EnemyEntersAdjacent))
                        if (CanOffer(owner, p)) yield return new TriggerOffer(owner, p, mover);
            }
        }

        /// <summary>Whether a creature has a living ally (not itself) next to it.</summary>
        private static bool HasAdjacentAlly(BattleGrid grid, Combatant target)
        {
            var space = grid.SpaceOf(target);
            return grid.Combatants.Any(c => c != target && c.IsAllyOf(target) && c.HitPoints.State != LifeState.Dead
                                             && GridGeometry.Adjacent(space, grid.SpaceOf(c)));
        }

        /// <summary>
        /// Mob rule (MV Human Goon p. 170): "While at least two other human goons are within 5 squares of the goon, it gains a
        /// +2 power bonus to all defenses." Other creatures of the same stat block that are still fighting count.
        /// </summary>
        public static bool MobRuleHolds(BattleGrid grid, Combatant c)
        {
            var rule = c?.MobRule;
            if (rule == null || !grid.IsPlaced(c)) return false;
            var space = grid.SpaceOf(c);
            return grid.Combatants.Count(o => o != c && o.DefinitionId == c.DefinitionId && o.HitPoints.State == LifeState.Conscious
                                              && grid.IsPlaced(o) && Targeting.Range(grid, space, grid.SpaceOf(o)) <= rule.Within) >= rule.Others;
        }

        private sealed partial class Context
        {
            private readonly BattleGrid _grid;
            private readonly Combatant _user;
            private readonly PowerDefinition _power;
            private readonly IRandomProvider _random;
            private readonly IPowerChoices _choices;
            private readonly string _turnId;
            private readonly PowerOutcome _outcome;
            private readonly ResolveOptions _options;
            /// <summary>A ranged use of a weapon power (the ranged weapon and the "(ranged)" abilities apply).</summary>
            private readonly bool _ranged;
            /// <summary>The weapon of the attack being resolved (main, off-hand or ranged).</summary>
            private WeaponDefinition _weapon;
            /// <summary>Which of a power's attacks is being resolved, and whether the first one hit (two-attack powers).</summary>
            private int _attackIndex;
            private readonly HashSet<EffectStep> _onceDone = new HashSet<EffectStep>();
            private bool _firstAttackHit;
            private Combatant _firstAttackTarget;
            /// <summary>The attacker had combat advantage for the current attack roll (Sneak Attack).</summary>
            private bool _combatAdvantage;
            /// <summary>Divine strength's extra damage for this power's attack.</summary>
            private int _nextAttackDamage;
            /// <summary>Noble shield: the creature whose power makes close and area attacks hit it and halves its allies' damage.</summary>
            private Combatant _noble;
            /// <summary>The creature that took an attack on its allies onto itself (strike me instead).</summary>
            private Combatant _standIn;
            /// <summary>An interrupt on the attack being resolved: damage cut by this much (unbreakable), or none at all.</summary>
            private int _damageCut;
            private bool _noDamage;

            public Context(BattleGrid grid, Combatant user, PowerDefinition power, IRandomProvider random,
                IPowerChoices choices, string turnId, PowerOutcome outcome, ResolveOptions options, bool ranged = false)
            {
                _options = options;
                _ranged = ranged;
                _weapon = DefaultWeapon(user, power, ranged);
                _grid = grid;
                _user = user;
                _power = power;
                _random = random;
                _choices = choices;
                _turnId = turnId;
                _outcome = outcome;
            }

            private TurnLog Log => _outcome.Log;

            /// <summary>The lowest natural roll that is a critical hit against <paramref name="target"/> (sunder armor makes it 18).</summary>
            /// <summary>Student of the Sword: "once per encounter, as a free action, you can add a +1 bonus to the next attack
            /// roll you make with a weapon of that category" (04_feats_multiclass_and_combat_styles.md "Student of the Sword").</summary>
            private bool StudentOfTheSword(Combatant target, WeaponDefinition weapon, AttackKind kind)
            {
                if (!_user.Has(ClassFeature.MulticlassSword) || _user.Feature.MulticlassSwordUsed || weapon == null
                    || kind != AttackKind.Melee || target.IsAllyOf(_user) || !(_power.HasKeyword("Weapon") || _power.BasicAttack)) return false;
                bool twoHanded = weapon.TwoHanded || (_user.WieldingTwoHanded && weapon == _user.MainWeapon);
                if (!_user.PathChoices.TryGetValue(MulticlassRules.SwordChoice, out var category)
                    || (category == MulticlassRules.TwoHanded) != twoHanded) return false;
                if (_choices == null || !_choices.UseFeature(_user, $"Student of the Sword: +1 to the attack roll against {target.Id} and mark it (once per encounter)?")) return false;
                _user.Feature.MulticlassSwordUsed = true;
                return true;
            }

            private bool RerollsWithActionPoint(WeaponDefinition weapon) =>
                _user.Has(ClassFeature.KenseiControlAction)
                || _user.Has(ClassFeature.DaggermastersAction) && weapon?.Id == "dagger" && _power.HasKeyword("Weapon")
                || _user.Has(ClassFeature.ArchersAction) && _ranged;

            private int CritMin(Combatant target)
            {
                int min = target.CriticalMinAgainstMe;
                if (min < 2) min = AttackRolls.DefaultCriticalRangeMin;
                // Thunder smite: "If the target is marked by you, the attack can score a critical hit on a roll of 19-20."
                if (_critIfMarked >= 2 && target.MarkedBy == _user.Id) min = Math.Min(min, _critIfMarked);
                if (_critIfBloodied >= 2 && target.HitPoints.IsBloodied) min = Math.Min(min, _critIfBloodied);
                if (_critFromPower >= 2) min = Math.Min(min, _critFromPower);
                foreach (var e in _user.Effects.Where(e => e.CritMinOwn >= 2)) min = Math.Min(min, e.CritMinOwn);
                min = Math.Min(min, ParagonFeatures.CritMin(_user, _power, _weapon));
                min = Math.Min(min, EpicFeats.CritMin(_user, _power, _weapon));
                return Math.Min(min, AttackRolls.DefaultCriticalRangeMin);
            }

            private int _critIfMarked;
            private int _critIfBloodied;
            private int _critFromPower;
            private int _defensesBeaten;
            private bool _doubleExtra;
            private Combatant _currentTarget;
            /// <summary>How many creatures the use of the power was aimed at.</summary>
            public int TargetsChosen;
            private int _actionPointDamage;
            private AttackKind _attackKind;
            private DefenseKind _attackDefense;
            /// <summary>Action Surge for this use of the power: null until its first attack, then whether the bonus applies to all of them.</summary>
            private bool? _actionSurge;

            /// <summary>The Hit line that a Miss line's "half damage" refers to (the primary or the secondary attack's).</summary>
            private List<EffectStep> _hitSteps;

            /// <summary>
            /// One attack roll against one target, then its Hit or Miss line. Ref: 02 §6 Making Attacks; 10_runtime/01
            /// "Resolving an Attack". <paramref name="origin"/> is an area attack's origin square (cover is checked from it).
            /// </summary>
            public void AttackTarget(Combatant target, TargetResult tr, AttackDefinition attack, List<EffectStep> hit,
                List<EffectStep> miss, AttackKind kind, GridRect? origin, bool offHand = false, int? natural = null, int attackIndex = 0,
                bool redirected = false, bool autoHit = false)
            {
                if (_noble != null && target == _noble || _standIn != null && target == _standIn) autoHit = true;
                var weapon = DefaultWeapon(_user, _power, _ranged);
                if (_power.HasKeyword("Weapon") && !_ranged && (offHand || attack.OffHand) && _user.OffHandWeapon != null) weapon = _user.OffHandWeapon;
                _weapon = weapon;
                _attackIndex = attackIndex;
                _critIfMarked = attack.CriticalMinIfMarkedByUser;
                _critIfBloodied = attack.CriticalMinIfTargetBloodied;
                _critFromPower = attack.CriticalMin >= 2 && (attack.CriticalGroups.Count == 0 || WeaponInGroups(weapon, attack.CriticalGroups)) ? attack.CriticalMin : 0;
                _doubleExtra = attack.DoubleExtraWithAdvantage;
                bool rangedWeaponAttack = kind == AttackKind.Ranged && _power.HasKeyword("Weapon");
                bool longRange = rangedWeaponAttack && weapon?.NormalRange != null
                    && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(target)) > FeatsInCombat.NormalRange(_user, weapon)
                    && !_user.HasFeat("distant-shot");
                bool wintertouched = FeatsInCombat.Wintertouched(_user, target, _power);
                var mods = AttackContext.Build(_grid, _user, target, kind, origin, longRange: longRange,
                    attackIncludesMarker: _user.MarkedBy != null && _user.MarkedBy == target.Id, ignoreCover: attack.IgnoreCover, ignoreConcealment: attack.IgnoreConcealment,
                    extraCombatAdvantage: wintertouched);
                tr.AttackBonus = AttackBonus(_user, _power, attack, _options, weapon, _ranged) + mods.Total;
                // The parts of the attack bonus, for the log: the power's own bonus, then each situational modifier.
                var parts = new List<(int Value, string Why)> { (tr.AttackBonus - mods.Total, null) };
                if (mods.All.Sum(m => m.Value) == mods.Total) parts.AddRange(mods.All.Where(m => m.Value != 0).Select(m => (m.Value, m.Source ?? "situational")));
                else if (mods.Total != 0) parts.Add((mods.Total, "situational"));
                bool sword = StudentOfTheSword(target, weapon, kind);
                if (sword)
                {
                    tr.AttackBonus += 1;
                    parts.Add((1, "Student of the Sword"));
                }
                tr.AttackBonus += ParagonFeatures.AttackBonus(_grid, _user, target, weapon, _power, parts);
                tr.AttackBonus += FeatsInCombat.TargetAttackBonus(_grid, _user, target, weapon, kind == AttackKind.Melee, parts);
                _attackDefense = attack.Defense;
                _defensesBeaten = 0;
                _combatAdvantage = AttackContext.HasCombatAdvantage(_grid, _user, target, kind, wintertouched);
                _attackKind = kind;
                if (_combatAdvantage && FeatsInCombat.NimbleBlade(_user, weapon, true) != 0)
                {
                    tr.AttackBonus += 1;
                    parts.Add((1, "Nimble Blade"));
                }
                if (_actionSurge == null) _actionSurge = FeatsInCombat.TakeActionSurge(_user, _power, _options);
                if (_actionSurge == true)
                {
                    tr.AttackBonus += 3;
                    parts.Add((3, "Action Surge"));
                }
                // Leaping dodge: "An enemy targets you with an attack" (immediate interrupt); jumping out of reach beats the attack.
                if (target != _user && !target.IsAllyOf(_user) && target.Id != _turnId)
                {
                    var dodge = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.TargetedByAttack && CanOffer(target, p));
                    if (dodge != null && UseInterrupt(target, dodge, $"{dodge.Name}: jump as {_user.Id} attacks {target.Id} (immediate interrupt)?", target)
                        && origin == null && InRange(_grid, _user, _power, target) != null)
                    {
                        Log.Add($"{target.Id} is out of reach: the attack misses.");
                        return;
                    }
                }
                // No opening (fighter.md): "An enemy attacks you and has combat advantage against you" (immediate interrupt).
                if (_combatAdvantage && target != _user && !target.IsAllyOf(_user) && target.Id != _turnId)
                {
                    var opening = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.AttackedWithCombatAdvantage && CanOffer(target, p));
                    if (opening != null && UseInterrupt(target, opening, $"{opening.Name}: cancel the combat advantage {_user.Id} has against {target.Id} (immediate interrupt)?", target))
                    {
                        _combatAdvantage = false;
                        tr.AttackBonus -= AttackRolls.Situational.CombatAdvantage;
                        parts.Add((-AttackRolls.Situational.CombatAdvantage, opening.Name));
                    }
                }
                tr.AttackBonus += ClassFeatures.PrimeShot(_grid, _user, target, kind);
                tr.AttackBonus += target.AttackBonusAgainstMe(kind == AttackKind.Ranged);
                // Bushwhack (MV Bugbear Thug): a bonus against a creature with no allies adjacent to it.
                if (_user.BushwhackBonus != 0 && !HasAdjacentAlly(_grid, target))
                {
                    tr.AttackBonus += _user.BushwhackBonus;
                    parts.Add((_user.BushwhackBonus, "bushwhack"));
                }
                // Bloodied accuracy (MV Dragonborn Soldier).
                if (_user.BloodiedAttackBonus != 0 && _user.HitPoints.IsBloodied)
                {
                    tr.AttackBonus += _user.BloodiedAttackBonus;
                    parts.Add((_user.BloodiedAttackBonus, "bloodied"));
                }
                // Bloodhunt: +1 racial bonus against bloodied enemies (01a_races.md "Razorclaw/Longtooth Shifter").
                if (RacesInCombat.Has(_user, RaceTrait.Bloodhunt) && target.HitPoints.IsBloodied && !target.IsAllyOf(_user))
                {
                    tr.AttackBonus += 1;
                    parts.Add((1, "Bloodhunt"));
                }
                var (groundBonus, groundName) = Zones.AttackBonus(_grid, _user);
                if (groundBonus != 0)
                {
                    tr.AttackBonus += groundBonus;
                    parts.Add((groundBonus, groundName));
                }
                // Troglodyte stench (aura): living enemies in the aura take a penalty to attack rolls.
                int auraPenalty = Auras.AttackPenalty(_grid, _user);
                if (auraPenalty > 0)
                {
                    tr.AttackBonus -= auraPenalty;
                    parts.Add((-auraPenalty, "aura"));
                }
                // Tactical Presence: the extra attack bought with an action point (warlord.md PHB p. 144).
                tr.AttackBonus += _user.Feature.ActionPointAttackBonus;
                _user.Feature.ActionPointAttackBonus = 0;
                if (_user.Feature.ActionPointDamageBonus != 0)
                {
                    _actionPointDamage = _user.Feature.ActionPointDamageBonus; // Tactical Assault: the extra attack's damage roll
                    _user.Feature.ActionPointDamageBonus = 0;
                }
                if (attack.SingleTargetBonus != 0 && TargetsChosen == 1) tr.AttackBonus += attack.SingleTargetBonus;
                if (attackIndex < attack.BonusByAttack.Count) tr.AttackBonus += attack.BonusByAttack[attackIndex];
                if (attack.BonusIfTargetHasCritted > 0 && _grid.HasCritted.Contains(target.Id)) tr.AttackBonus += attack.BonusIfTargetHasCritted;
                tr.AttackBonus += _user.Effects.Where(e => e.VersusId == null || e.VersusId == target.Id).Sum(e => e.VersusAttack);
                var punish = _options != null && _options.OpportunityAttack
                    ? target.Effects.FirstOrDefault(e => e.OpportunityPunish != 0 && e.SourceId == _user.Id) : null;
                if (punish != null) tr.AttackBonus += punish.OpportunityPunish;
                if (_options != null && _options.OpportunityAttack)
                    tr.AttackBonus += _user.Effects.Where(e => e.AttacksEveryone).Select(e => e.EveryoneBonus).DefaultIfEmpty(0).Max();
                if (attack.BonusIfFirstHit != 0 && attackIndex > 0 && _firstAttackHit) tr.AttackBonus += attack.BonusIfFirstHit;
                // Divine fortune, Fate of the Void: a bonus to the next attack roll or saving throw.
                tr.AttackBonus += _user.UseNextRollBonus();
                // Divine strength: extra damage on the next attack this turn, used up by the attack.
                if (attackIndex == 0 || _nextAttackDamage == 0) _nextAttackDamage = _user.UseNextAttackDamage();
                // Divine challenge: attacking the marked creature engages it.
                if (target.Effects.Any(e => e.ChallengeDamage > 0 && e.SourceId == _user.Id)) _user.Feature.ChallengeEngaged = true;
                // Valiant strike: "+ 1 per enemy adjacent to you" (paladin.md "Valiant Strike").
                if (attack.BonusPerAdjacentEnemy != 0)
                {
                    var me = _grid.SpaceOf(_user);
                    tr.AttackBonus += attack.BonusPerAdjacentEnemy * _grid.Combatants.Count(c => !c.IsAllyOf(_user)
                        && c.HitPoints.State != LifeState.Dead && GridGeometry.Adjacent(me, _grid.SpaceOf(c)));
                }
                if (tr.AttackBonus != parts.Sum(p => p.Value)) parts.Add((tr.AttackBonus - parts.Sum(p => p.Value), "powers and features"));
                bool adjacent = GridGeometry.Adjacent(_grid.SpaceOf(_user), _grid.SpaceOf(target));
                tr.Defense = target.Defense(attack.Defense, rangedFromNonadjacent: kind == AttackKind.Ranged && !adjacent)
                             + target.DefenseModifierAgainst(_user, attack.Defense);
                // Artful Dodger: +Charisma modifier to AC against opportunity attacks (rogue.md PHB p. 117).
                if (_options != null && _options.OpportunityAttack && attack.Defense == DefenseKind.AC && target.Has(ClassFeature.ArtfulDodger))
                    tr.Defense += Math.Max(0, target.AbilityModifier(Ability.Charisma));
                // Nimble Reaction: +2 racial bonus to AC against opportunity attacks (01a_races.md "Halfling").
                if (_options != null && _options.OpportunityAttack && attack.Defense == DefenseKind.AC && RacesInCombat.Has(target, RaceTrait.NimbleReaction))
                    tr.Defense += target.ExtraDefenseModifier(2, BonusType.Racial, "Nimble Reaction", attack.Defense);
                // Feats: Two-Weapon Defense, Defensive Mobility, Dodge Giants, Lost in the Crowd.
                foreach (var (amount, type, source) in FeatsInCombat.DefenseBonuses(_grid, target, _user, attack.Defense, _options, kind))
                    tr.Defense += target.ExtraDefenseModifier(amount, type, source, attack.Defense);
                foreach (var (amount, type, source) in RacesInCombat.DefenseBonuses(target, _user))
                    tr.Defense += target.ExtraDefenseModifier(amount, type, source, attack.Defense);
                // Sacred circle, hallowed circle: a power bonus to defenses for the owner and allies in the zone.
                var (zoneBonus, zoneName) = Zones.DefenseBonus(_grid, target, attack.Defense);
                if (zoneBonus != 0)
                    tr.Defense += target.ExtraDefenseModifier(zoneBonus, BonusType.Power, zoneName, attack.Defense);
                // Stalwart guard: a shield bonus to AC (and Reflex) for allies next to the fighter.
                var (guardBonus, guardName) = EffectHooks.AdjacentAllyDefense(_grid, target, attack.Defense);
                if (guardBonus != 0)
                    tr.Defense += target.ExtraDefenseModifier(guardBonus, BonusType.Shield, guardName, attack.Defense);
                // War fang defense (aura): allies within the aura gain a bonus to AC.
                if (attack.Defense == DefenseKind.AC)
                {
                    int acAura = Auras.AllyAcBonus(_grid, target);
                    if (acAura > 0) tr.Defense += acAura;
                }
                // Mob rule (MV Human Goon p. 170): a power bonus to all defenses while enough goons are near.
                if (MobRuleHolds(_grid, target))
                    tr.Defense += target.ExtraDefenseModifier(target.MobRule.Bonus, BonusType.Power, "Mob Rule", attack.Defense);
                // Garrote grip: "Until the target escapes, you have cover".
                if (_grid.Combatants.Any(c => c.Effects.Any(e => e.GarroteTurns >= 0 && e.Grab && e.SourceId == target.Id))) tr.Defense += 2;
                if (_options != null && _options.OpportunityAttack && attack.Defense == DefenseKind.AC)
                    tr.Defense += target.Effects.Select(e => e.OpportunityAcBonus).DefaultIfEmpty(0).Max();
                // Disruptive strike (ranger.md): "You or an ally is attacked by a creature" (immediate interrupt): the ranger attacks the
                // attacker, and a hit puts a penalty on the triggering attack roll.
                if (!redirected && _power.Attack != null && !target.IsAllyOf(_user))
                    foreach (var owner in _grid.Combatants.Where(o => o != _user && !o.IsAllyOf(_user) && o.HitPoints.State != LifeState.Dead
                                 && _grid.IsPlaced(o) && (o == target || target.IsAllyOf(o)) && o.Id != _turnId).ToList())
                    {
                        var strike = owner.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.YouOrAllyAttacked && CanOffer(owner, p)
                                                                                 && CheckUse(_grid, owner, p, new[] { _user }) == null);
                        if (strike == null || !(ChoicesOf(owner) is IPowerChoices striker)
                            || !striker.UseFeature(owner, $"{strike.Name}: attack {_user.Id} before it attacks {target.Id} (immediate interrupt)?")) continue;
                        owner.ImmediateActionAvailable = false;
                        if (owner.Powers.IsRegistered(strike.Id)) owner.Powers.TryUse(strike.Id);
                        var sub = Resolve(_grid, owner, strike, new[] { _user }, _random, striker, _turnId,
                            new ResolveOptions { ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                        foreach (var line in sub.Log.Lines) Log.Add(line);
                        var penalty = strike.Hit.FirstOrDefault(st => st.Kind == StepKind.AttackInterrupt && st.Interrupt == AttackInterruptKind.PenalizeAttack);
                        if (penalty != null && sub.Targets.Any(t => t.Hit))
                        {
                            int pen = Math.Max(0, penalty.Amount + (penalty.Ability != null ? owner.AbilityModifier(penalty.Ability.Value) : 0));
                            tr.AttackBonus -= pen;
                            parts.Add((-pen, strike.Name));
                            Log.Add($"{_user.Id} takes a -{pen} penalty to its attack roll ({strike.Name}).");
                        }
                        if (_user.HitPoints.State == LifeState.Dead) return;
                        break;
                    }
                AttackRollResult roll;
                AvengerAttackBonus(target, tr, parts);
                PrimalAttackBonus(target, tr, parts);
                var ward2 = natural == null && !redirected ? target.Effects.FirstOrDefault(e => e.AttackersRollTwice) : null;
                var twice = natural == null ? _user.Effects.FirstOrDefault(e => e.RollTwiceLower) : null;
                if (twice != null)
                {
                    // Sign of ill omen: "the target must roll twice for its next attack and use the lower of the two rolls".
                    if (twice.RollTwicePenalty > 0)
                    {
                        tr.AttackBonus -= twice.RollTwicePenalty;
                        parts.Add((-twice.RollTwicePenalty, twice.Name));
                    }
                    var first = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    var second = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    roll = second.Natural < first.Natural ? second : first;
                    _user.RemoveEffect(twice);
                    Log.Add($"{_user.Id} rolls twice ({first.Natural}, {second.Natural}) and uses the lower ({twice.Name}).");
                }
                else if (ward2 != null)
                {
                    var first = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    var second = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    roll = second.Natural < first.Natural ? second : first;
                    Log.Add($"{_user.Id} rolls twice ({first.Natural}, {second.Natural}) and uses the lower ({ward2.Name}).");
                    if (!roll.IsHit && (first.IsHit || second.IsHit)) target.NextRollBonusStack();
                }
                else if (natural == null && !redirected && attack.Defense == DefenseKind.Will && _user.Has(ClassFeature.TerrifyingInsight)
                         && _choices != null && _choices.UseFeature(_user, $"Terrifying Insight: roll twice against {target.Id}'s Will (a miss leaves you dazed)?"))
                {
                    var one = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    var two = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    roll = one.Total >= two.Total ? one : two;
                    Log.Add($"{_user.Id} rolls twice ({one.Natural}, {two.Natural}) and uses the higher (Terrifying Insight).");
                    if (!roll.IsHit)
                        _user.AddEffect(new Effect("dazed (Terrifying Insight)", _user.Id, DurationKind.EndOfNextTurn, _user.Id).With(Condition.Dazed), _turnId);
                }
                else if (natural == null && kind == AttackKind.Melee && AvengerFeatures.RollsTwice(_grid, _user, target))
                {
                    var one = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    var two = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    roll = one.Total >= two.Total ? one : two;
                    Log.Add($"{_user.Id} rolls twice ({one.Natural}, {two.Natural}) and uses the higher (Oath of Enmity).");
                }
                else if (natural == null && RacesInCombat.TakesFirstAttackTwice(_user))
                {
                    var one = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    var two = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    roll = one.Total >= two.Total ? one : two;
                    Log.Add($"{_user.Id} rolls twice ({one.Natural}, {two.Natural}) and uses the higher (Markings of the Victor).");
                }
                else roll = natural != null ? AttackRolls.Resolve(natural.Value, tr.AttackBonus, tr.Defense, CritMin(target)) : AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                // Warpriest's Strategy: once per encounter, a 1 on a melee or close attack by the warpriest or an adjacent ally is rerolled.
                if (roll.Natural == 1 && (kind == AttackKind.Melee || kind == AttackKind.Close) && _grid.IsPlaced(_user))
                {
                    var priest = _grid.Combatants.FirstOrDefault(c => c.IsAllyOf(_user) && c.Has(ClassFeature.WarpriestsStrategy) && !c.Feature.StrategyUsed
                        && c.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(c)
                        && (c == _user || GridGeometry.Adjacent(_grid.SpaceOf(c), _grid.SpaceOf(_user))));
                    if (priest != null && ChoicesOf(priest) is IPowerChoices strategist && strategist.UseFeature(priest, $"Warpriest's Strategy: reroll {_user.Id}'s natural 1?"))
                    {
                        priest.Feature.StrategyUsed = true;
                        roll = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                        Log.Add($"Warpriest's Strategy: the natural 1 is rerolled: {roll.Total}.");
                    }
                }
                if (!redirected) roll = AvengerAfterRoll(target, tr, roll);
                // The curse of five fates counts each attack roll.
                var fateEnded = _user.CountFateInstance();
                if (fateEnded != null) Log.Add(fateEnded);
                // Martyr's blessing and noble shield: "you are hit by the attack instead", "the attack automatically hits you".
                if (autoHit && !roll.IsHit)
                {
                    roll = AttackRolls.Resolve(10, Math.Max(tr.AttackBonus, tr.Defense - 10), tr.Defense);
                    Log.Add($"{target.Id} is hit automatically.");
                }
                // Wand of accuracy: once per encounter, free action, +Dexterity to one attack roll (wizard_part1of2.md
                // "Arcane Implement Mastery"). Offered only when it turns a miss into a hit (Brief 08 G2).
                int dex = _user.AbilityModifier(Ability.Dexterity);
                if (!roll.IsHit && !roll.AutomaticMiss && dex > 0 && roll.Total + dex >= roll.Defense
                    && ClassFeatures.CanUseMastery(_user, ClassFeature.WandOfAccuracy)
                    && _choices != null && _choices.UseFeature(_user, $"Wand of accuracy: add +{dex} to the attack roll against {target.Id} (once per encounter)? It would hit."))
                {
                    _user.Feature.ImplementMasteryUsed = true;
                    tr.AttackBonus += dex;
                    roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense, CritMin(target));
                    Log.Add($"{_user.Id} uses the wand of accuracy (+{dex}).");
                }
                // Heroic effort, then elven accuracy, after a miss (01a_races.md; Brief 08 G2).
                if (!roll.IsHit && !roll.AutomaticMiss && _choices != null)
                {
                    var effort = RollReactions.Available(_user, TriggerKind.MissOrFailedSave);
                    int plus = RollReactions.Bonus(effort);
                    if (plus > 0 && roll.Total + plus >= roll.Defense
                        && _choices.UseFeature(_user, $"{effort.Name}: +{plus} to the attack roll against {target.Id} (once per encounter)? It would hit."))
                    {
                        RollReactions.Use(_user, effort);
                        tr.AttackBonus += plus;
                        roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense, CritMin(target));
                        Log.Add($"{_user.Id} uses {effort.Name} (+{plus}).");
                    }
                }
                if (!roll.IsHit && _choices != null)
                {
                    var accuracy = RollReactions.Available(_user, TriggerKind.OwnAttackRoll);
                    if (accuracy != null && _choices.UseFeature(_user, $"{accuracy.Name}: reroll the attack roll against {target.Id} ({roll.Natural} missed; once per encounter, and the second roll stands)?"))
                    {
                        RollReactions.Use(_user, accuracy);
                        // Elven Precision feat: "+2 bonus to the new attack roll" (PHB p. 194).
                        int precision = accuracy.Id == "elf-elven-accuracy" && _user.HasFeat("elven-precision") ? 2 : 0;
                        var second = AttackRolls.Roll(_random, tr.AttackBonus + precision, tr.Defense, CritMin(target));
                        if (precision > 0) Log.Add($"Elven Precision: +{precision} to the new roll.");
                        // Dark one's own luck: "using the higher of the two results"; elven accuracy: the second roll stands.
                        bool higher = accuracy.Effect.Any(st => st.Kind == StepKind.RollReaction && st.TakeHigher);
                        roll = higher && roll.Total > second.Total ? roll : second;
                        Log.Add($"{_user.Id} uses {accuracy.Name} and rerolls.");
                    }
                }
                // Sly Fortune's Favor (Deadly Trickster, PHB p. 174): three times a day, roll the d20 again.
                if (!roll.IsHit && _choices != null && DestinyFeatures.FortuneLeft(_user) > 0
                    && _choices.UseFeature(_user, $"Sly Fortune's Favor: reroll the attack roll against {target.Id} ({roll.Natural} missed; {DestinyFeatures.FortuneLeft(_user)} left today)?"))
                {
                    DestinyFeatures.UseFortune(_user);
                    roll = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    Log.Add($"{_user.Id} rerolls (Sly Fortune's Favor).");
                }
                // Trickster's Disposition: once a day, an enemy's d20 counts as a 1.
                if (roll.IsHit && !_user.IsAllyOf(target) && ChoicesOf(target) != null)
                {
                    var trickster = _grid.Combatants.FirstOrDefault(o => !o.IsAllyOf(_user) && DestinyFeatures.Ready(o, DestinyFeatures.Disposition)
                        && o.HitPoints.State == LifeState.Conscious);
                    if (trickster != null && ChoicesOf(trickster) is IPowerChoices fate
                        && fate.UseFeature(trickster, $"Trickster's Disposition: treat {_user.Id}'s roll against {target.Id} ({roll}) as a 1 (once per day)?"))
                    {
                        trickster.Powers.TryUse(DestinyFeatures.Disposition);
                        roll = AttackRolls.Resolve(1, tr.AttackBonus, tr.Defense, CritMin(target));
                        Log.Add($"{trickster.Id} turns {_user.Id}'s roll into a 1.");
                    }
                }
                // Deva: Memory of a Thousand Lifetimes adds a die to a roll that missed (01a_races.md, PHB2 p. 8).
                if (!roll.IsHit && !roll.AutomaticMiss && _choices != null)
                {
                    int remembered = RacesInCombat.Memory(_user, roll.Defense - roll.Total, $"the attack roll against {target.Id}",
                        _random, (c, q) => _choices.UseFeature(c, q), Log);
                    if (remembered > 0)
                    {
                        tr.AttackBonus += remembered;
                        roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense, CritMin(target));
                    }
                }
                // Staff of defense: once per encounter, immediate interrupt, +Constitution to the defense against one attack.
                int con = target.AbilityModifier(Ability.Constitution);
                if (roll.IsHit && !roll.AutomaticHit && con > 0 && roll.Total < roll.Defense + con && target.ImmediateActionAvailable
                    && target != _user && ClassFeatures.CanUseMastery(target, ClassFeature.StaffOfDefense)
                    && ChoicesOf(target) is IPowerChoices defender && defender.UseFeature(target, $"Staff of defense: add +{con} to {target.Id}'s defense against {_user.Id}'s attack (immediate interrupt, once per encounter)? It would miss."))
                {
                    target.Feature.ImplementMasteryUsed = true;
                    target.ImmediateActionAvailable = false;
                    tr.Defense += con;
                    roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense, CritMin(target));
                    Log.Add($"{target.Id} uses the staff of defense (+{con}).");
                }
                // Armor of Bahamut feat (PHB p. 193): immediate interrupt, ranged 5: "Turn a critical hit against you or an ally within
                // range into a normal hit." Asked of each hero with the power who could do so; the first to say yes uses it.
                if (roll.Outcome == AttackOutcome.CriticalHit && !target.IsAllyOf(_user))
                    foreach (var guardian in _grid.Combatants.Where(g => g.IsAllyOf(target) && g != _user && g.Id != _turnId && g.ImmediateActionAvailable).ToList())
                    {
                        var shield = guardian.PowerDefinitions.FirstOrDefault(pd => pd.Trigger == TriggerKind.CriticalHitOnYouOrAlly && CanOffer(guardian, pd));
                        if (shield == null || !_grid.IsPlaced(guardian) || !_grid.IsPlaced(target)) continue;
                        if (guardian != target && Targeting.Range(_grid, _grid.SpaceOf(guardian), _grid.SpaceOf(target)) > Math.Max(1, shield.Range.Distance)) continue;
                        if (!(ChoicesOf(guardian) is IPowerChoices keeper)
                            || !keeper.UseFeature(guardian, $"{shield.Name}: turn {_user.Id}'s critical hit on {target.Id} into a normal hit (immediate interrupt, once per encounter)?")) continue;
                        guardian.Powers.TryUse(shield.Id);
                        guardian.ImmediateActionAvailable = false;
                        roll = new AttackRollResult(roll.Natural, tr.AttackBonus, tr.Defense, roll.CriticalRangeMin, AttackOutcome.Hit);
                        Log.Add($"{guardian.Id} uses {shield.Name}: the critical hit on {target.Id} is a normal hit.");
                        break;
                    }
                // Lead from the rear (MV Goblin Hex Hurler p. 155): "An enemy hits the goblin with a ranged attack"; immediate
                // interrupt: the attack's target becomes an adjacent ally of the goblin's level or lower. The same d20 roll is
                // checked again with the new target's modifiers and defense.
                if (!redirected && roll.IsHit && kind == AttackKind.Ranged && target != _user && !target.IsAllyOf(_user)
                    && target.Id != _turnId && target.ImmediateActionAvailable && target.Conditions.CanTakeImmediateOrOpportunityActions
                    && _grid.IsPlaced(target) && ChoicesOf(target) is IPowerChoices leader)
                {
                    var lead = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.HitByRangedAttack
                                                                          && (!target.Powers.IsRegistered(p.Id) || target.Powers.IsAvailable(p.Id)));
                    var shield = lead == null ? null : _grid.Combatants
                        .Where(a => a != target && a != _user && a.IsAllyOf(target) && a.Level <= target.Level && a.HitPoints.State == LifeState.Conscious
                                    && GridGeometry.Adjacent(_grid.SpaceOf(a), _grid.SpaceOf(target)))
                        .OrderByDescending(a => a.HitPoints.Current).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();
                    if (shield != null && shield.Count > 0
                        && leader.UseFeature(target, $"{lead.Name}: make {_user.Id}'s attack hit {shield[0].Id} instead (immediate interrupt)?"))
                    {
                        var ally = leader.ChooseCreature(target, shield) ?? shield[0];
                        target.ImmediateActionAvailable = false;
                        Log.Add($"{target.Id} uses {lead.Name}: {_user.Id}'s attack goes to {ally.Id} instead.");
                        tr.Target = ally;
                        AttackTarget(ally, tr, attack, hit, miss, kind, origin, offHand, roll.Natural, attackIndex, redirected: true);
                        return;
                    }
                }
                // Share shield (MV Hobgoblin Battle Guard p. 157): "An adjacent ally is hit by an attack against AC or Reflex"; the
                // ally gains +2 to AC and Reflex against it (immediate interrupt). Offered only when it turns the hit into a miss.
                if (roll.IsHit && !roll.AutomaticHit && (attack.Defense == DefenseKind.AC || attack.Defense == DefenseKind.Reflex)
                    && target != _user && _grid.IsPlaced(target))
                {
                    foreach (var guard in _grid.Combatants.Where(g => g != target && g != _user && g.IsAllyOf(target) && g.Id != _turnId
                                 && g.HitPoints.State != LifeState.Dead && _grid.IsPlaced(g)
                                 && GridGeometry.Adjacent(_grid.SpaceOf(g), _grid.SpaceOf(target))).ToList())
                    {
                        var shield = guard.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.AdjacentAllyHitVsAcOrReflex && CanOffer(guard, p));
                        int bonus = shield?.Effect.FirstOrDefault(st => st.Kind == StepKind.DefenseModifier)?.Amount ?? 0;
                        if (bonus <= 0 || roll.Total >= roll.Defense + bonus) continue;
                        if (!(ChoicesOf(guard) is IPowerChoices helper)
                            || !helper.UseFeature(guard, $"{shield.Name}: +{bonus} to {target.Id}'s {attack.Defense} against {_user.Id}'s attack (immediate interrupt)? It would miss."))
                            continue;
                        guard.ImmediateActionAvailable = false;
                        if (guard.Powers.IsRegistered(shield.Id)) guard.Powers.TryUse(shield.Id);
                        tr.Defense += bonus;
                        roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense, CritMin(target));
                        Log.Add($"{guard.Id} uses {shield.Name}: +{bonus} to {target.Id}'s {attack.Defense}.");
                        break;
                    }
                }
                // Second chance: "The attacker must reroll the attack and use the second roll" (01a_races.md, HOFL p. 266).
                if (roll.IsHit && target != _user && target.Id != _turnId && target.ImmediateActionAvailable
                    && target.Conditions.CanTakeImmediateOrOpportunityActions && ChoicesOf(target) is IPowerChoices dodger)
                {
                    var chance = RollReactions.Available(target, TriggerKind.HitByAttack);
                    if (chance != null && dodger.UseFeature(target, $"{chance.Name}: make {_user.Id} reroll its attack against {target.Id} ({roll}; immediate interrupt, once per encounter)?"))
                    {
                        RollReactions.Use(target, chance);
                        target.ImmediateActionAvailable = false;
                        // Halfling Agility feat: "the attacker takes a -2 penalty to the new attack roll" (PHB p. 195).
                        int agility = chance.Id == "halfling-second-chance" && target.HasFeat("halfling-agility") ? 2 : 0;
                        roll = AttackRolls.Roll(_random, tr.AttackBonus - agility, tr.Defense, CritMin(target));
                        Log.Add($"{target.Id} uses {chance.Name}: {_user.Id} rerolls" + (agility > 0 ? " with a -2 penalty (Halfling Agility)." : "."));
                    }
                }
                // Shield (wizard utility 2): "You are hit by an attack"; +4 to AC and Reflex until the end of your next turn
                // (immediate interrupt). Offered when it turns this hit into a miss.
                if (roll.IsHit && !roll.AutomaticHit && target != _user && target.Id != _turnId)
                {
                    var ward = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.HitByAttack
                        && p.Effect.All(st => st.Kind == StepKind.DefenseModifier) && CanOffer(target, p));
                    int bonus = ward?.Effect.FirstOrDefault(st => st.Defense == attack.Defense)?.Amount ?? 0;
                    if (bonus > 0 && roll.Total < roll.Defense + bonus && ChoicesOf(target) is IPowerChoices warded
                        && warded.UseFeature(target, $"{ward.Name}: +{bonus} to {attack.Defense} against {_user.Id}'s attack (immediate interrupt)? It would miss."))
                    {
                        target.ImmediateActionAvailable = false;
                        if (target.Powers.IsRegistered(ward.Id)) target.Powers.TryUse(ward.Id);
                        foreach (var st in ward.Effect)
                            target.AddEffect(new Effect($"{ward.Name} ({st.Defense})", target.Id, st.Duration, target.Id)
                            {
                                DefenseModifier = st.Amount, DefenseOnly = st.Defense, ModifierType = BonusType.Power, Beneficial = true,
                            }, _turnId);
                        tr.Defense += bonus;
                        roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense, CritMin(target));
                        Log.Add($"{target.Id} uses {ward.Name}: +{bonus} to {attack.Defense}.");
                    }
                }
                // Shielding word (an ally in range is hit: +4 to its AC) and slippery mind (hit against your Will: +2 to it), as
                // interrupts offered when they turn the hit into a miss.
                if (roll.IsHit && !roll.AutomaticHit && !autoHit && target != _user)
                    foreach (var owner in _grid.Combatants.Where(o => !o.IsAllyOf(_user) && o.HitPoints.State != LifeState.Dead && _grid.IsPlaced(o)
                                 && o.Id != _turnId).ToList())
                    {
                        var ward = owner.PowerDefinitions.FirstOrDefault(p =>
                            ((p.Trigger == TriggerKind.HitByWillAttack && owner == target && attack.Defense == DefenseKind.Will)
                             || (p.Trigger == TriggerKind.AllyInRangeHit && owner != target && target.IsAllyOf(owner) && InTriggerRange(owner, target, p)))
                            && p.Effect.Any(st => st.Kind == StepKind.DefenseModifier && st.Amount > 0 && (st.Defense == null || st.Defense == attack.Defense))
                            && CanOffer(owner, p));
                        if (ward == null) continue;
                        int bonus = ward.Effect.First(st => st.Kind == StepKind.DefenseModifier).Amount;
                        if (roll.Total >= roll.Defense + bonus) continue;
                        if (!UseInterrupt(owner, ward, $"{ward.Name}: +{bonus} to {target.Id}'s {attack.Defense} against {_user.Id}'s attack (immediate interrupt)? It would miss.", target)) continue;
                        tr.Defense += bonus;
                        roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, tr.Defense, CritMin(target));
                        break;
                    }
                // Martyr's blessing (paladin.md): "An adjacent ally is hit by a melee or a ranged attack" (immediate interrupt); the paladin
                // is hit instead. Offered when the ally is the more hurt of the two.
                if (!redirected && !autoHit && roll.IsHit && (kind == AttackKind.Melee || kind == AttackKind.Ranged) && target != _user && !target.IsAllyOf(_user))
                    foreach (var owner in _grid.Combatants.Where(o => o != target && o != _user && o.IsAllyOf(target) && o.HitPoints.State != LifeState.Dead
                                 && _grid.IsPlaced(o) && o.Id != _turnId && GridGeometry.Adjacent(_grid.SpaceOf(o), _grid.SpaceOf(target))).ToList())
                    {
                        var martyr = owner.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.AdjacentAllyHitByMeleeOrRanged && CanOffer(owner, p));
                        if (martyr == null || target.HitPoints.Current >= owner.HitPoints.Current) continue;
                        if (!UseInterrupt(owner, martyr, $"{martyr.Name}: take {_user.Id}'s hit on {target.Id} instead (immediate interrupt)?", target)) continue;
                        Log.Add($"{owner.Id} takes the hit meant for {target.Id}.");
                        tr.Target = owner;
                        AttackTarget(owner, tr, attack, hit, miss, kind, origin, offHand, roll.Natural, attackIndex, redirected: true, autoHit: true);
                        return;
                    }
                // Displacement: "a ranged or a melee attack hits you or one ally in range": the attacker rerolls (immediate interrupt).
                if (roll.IsHit && !redirected && (kind == AttackKind.Melee || kind == AttackKind.Ranged) && !target.IsAllyOf(_user))
                    foreach (var owner in _grid.Combatants.Where(o => o.IsAllyOf(target) || o == target).ToList())
                    {
                        var shift = owner.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.AllyInRangeHit
                            && p.Effect.Any(st => st.Kind == StepKind.AttackInterrupt && st.Interrupt == AttackInterruptKind.Reroll)
                            && CanOffer(owner, p) && InTriggerRange(owner, target, p));
                        if (shift == null || !UseInterrupt(owner, shift, $"{shift.Name}: make {_user.Id} reroll its attack on {target.Id}?", target)) continue;
                        roll = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                        break;
                    }
                // Kensei, daggermaster and battlefield archer: an action point rerolls a missed attack roll instead of buying an action.
                if (!roll.IsHit && !redirected && _user.Id == _turnId && RerollsWithActionPoint(weapon)
                    && _user.ActionPoints.CanSpend(_grid.CombatRound, _grid.SurpriseRound) && roll.Total + 10 >= tr.Defense
                    && ChoicesOf(_user) is IPowerChoices spender && spender.UseFeature(_user, $"Spend an action point to reroll the attack against {target.Id} ({roll.Total} missed)?")
                    && _user.ActionPoints.TrySpend(_grid.CombatRound, _grid.SurpriseRound))
                {
                    roll = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    Log.Add($"{_user.Id} spends an action point and rerolls: {roll.Total}.");
                }
                // Accursed shroud: a cursed creature "must reroll any successful attack it makes" and take the new result.
                if (roll.IsHit && _user.Effects.Any(e => e.RerollHitsFor != null && ClassFeatures.IsCursed(_user)))
                {
                    roll = AttackRolls.Roll(_random, tr.AttackBonus, tr.Defense, CritMin(target));
                    Log.Add($"{_user.Id} must reroll the hit: {roll.Total}.");
                }
                // Shape the dream: "You are hit by an attack against your Will defense": it has no effect on you.
                if (roll.IsHit && attack.Defense == DefenseKind.Will && !target.IsAllyOf(_user) && target.Id != _turnId)
                {
                    var dream = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.HitByWillAttack
                        && p.Effect.Any(st => st.Kind == StepKind.AttackInterrupt && st.Interrupt == AttackInterruptKind.Negate) && CanOffer(target, p));
                    if (dream != null && UseInterrupt(target, dream, $"{dream.Name}: {_user.Id}'s attack has no effect on {target.Id}?", target))
                    {
                        tr.Roll = roll;
                        Log.Add($"The attack has no effect on {target.Id}.");
                        return;
                    }
                }
                // Redirected death: the rogue's attack against Reflex; on a hit the enemy's attack lands on another enemy instead.
                if (roll.IsHit && !redirected && kind == AttackKind.Melee && !target.IsAllyOf(_user) && target.Id != _turnId)
                {
                    var turn = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.HitByAttack
                        && p.Effect.Any(st => st.Kind == StepKind.AttackInterrupt && st.Interrupt == AttackInterruptKind.Redirect) && CanOffer(target, p));
                    var others = turn == null ? null : _grid.Combatants.Where(c => c != _user && !c.IsAllyOf(target) && c.HitPoints.State == LifeState.Conscious
                        && _grid.IsPlaced(c) && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= 1).ToList();
                    if (turn != null && others.Count > 0 && ChoicesOf(target) is IPowerChoices mine
                        && mine.UseFeature(target, $"{turn.Name}: turn {_user.Id}'s hit onto another enemy (immediate interrupt)?"))
                    {
                        target.ImmediateActionAvailable = false;
                        if (target.Powers.IsRegistered(turn.Id)) target.Powers.TryUse(turn.Id);
                        var riposte = AttackRolls.Roll(_random, AttackBonus(target, turn), _user.Defense(DefenseKind.Reflex), 20);
                        Log.Add($"{target.Id} uses {turn.Name}: {riposte.Total} against {_user.Id}'s Reflex.");
                        if (riposte.IsHit)
                        {
                            var victim = others.Count == 1 ? others[0] : mine.ChooseCreature(target, others) ?? others[0];
                            tr.Target = victim;
                            AttackTarget(victim, tr, attack, hit, miss, kind, origin, offHand, roll.Natural, attackIndex, redirected: true, autoHit: true);
                            return;
                        }
                    }
                }
                // Angelic intercession: an ally within 5 squares is hit; you teleport next to it and take the hit.
                if (roll.IsHit && !redirected && !target.IsAllyOf(_user))
                    foreach (var owner in _grid.Combatants.Where(o => o != target && o != _user && o.IsAllyOf(target) && o.HitPoints.State != LifeState.Dead
                                 && _grid.IsPlaced(o) && o.Id != _turnId).ToList())
                    {
                        var angel = owner.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.AllyInRangeHit
                            && p.Effect.Any(st => st.Kind == StepKind.AttackInterrupt && st.Interrupt == AttackInterruptKind.TakeHitInstead)
                            && CanOffer(owner, p));
                        var intercede = angel?.Effect.First(st => st.Kind == StepKind.AttackInterrupt);
                        if (angel == null || target.HitPoints.Current >= owner.HitPoints.Current || !_grid.IsPlaced(owner)
                            || Targeting.Range(_grid, _grid.SpaceOf(owner), _grid.SpaceOf(target)) > intercede.Within) continue;
                        if (!UseInterrupt(owner, angel, $"{angel.Name}: take {_user.Id}'s hit on {target.Id} instead (immediate interrupt)?", target)) continue;
                        Log.Add($"{owner.Id} takes the hit meant for {target.Id}.");
                        tr.Target = owner;
                        AttackTarget(owner, tr, attack, hit, miss, kind, origin, offHand, roll.Natural, attackIndex, redirected: true, autoHit: true);
                        return;
                    }
                // Unbreakable, last-ditch evasion, shielding shades: "You are hit by an attack" (immediate reaction or interrupt).
                _damageCut = 0;
                _noDamage = false;
                bool noHarm = _user.Effects.Any(e => e.NoDamageToId == target.Id);
                if (roll.IsHit && target != _user && !target.IsAllyOf(_user) && target.Id != _turnId)
                {
                    var shield = target.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.HitByAttack
                        && p.Effect.Any(st => st.Kind == StepKind.AttackInterrupt && (st.Interrupt == AttackInterruptKind.ReduceDamage || st.Interrupt == AttackInterruptKind.NoDamage))
                        && CanOffer(target, p));
                    var cut = shield?.Effect.First(st => st.Kind == StepKind.AttackInterrupt);
                    if (shield != null && UseInterrupt(target, shield, $"{shield.Name}: {(cut.Interrupt == AttackInterruptKind.NoDamage ? "take no damage from" : "reduce the damage of")} {_user.Id}'s attack on {target.Id}?", target))
                    {
                        if (cut.Interrupt == AttackInterruptKind.NoDamage) _noDamage = true;
                        else _damageCut = Math.Max(0, cut.Amount + (cut.PlusLevel ? target.Level : 0) + (cut.Ability != null ? target.AbilityModifier(cut.Ability.Value) : 0));
                    }
                }
                if (noHarm && roll.IsHit)
                {
                    _noDamage = true;
                    Log.Add($"{_user.Id} can't hurt {target.Id}.");
                }
                _halved = false;
                if (!redirected && !autoHit && target != _user)
                {
                    if (Countered(target, tr, ref roll, attack, hit, miss, kind, origin, offHand, attackIndex)) return;
                    if (Misdirected(target, tr, attack, hit, miss, kind, origin, offHand, attackIndex)) return;
                }
                _halved |= target.Effects.Any(e => e.HalveFromId == _user.Id);
                if (attack.AlsoDefenses.Count > 0)
                {
                    var all = new[] { attack.Defense }.Concat(attack.AlsoDefenses).Select(d => tr.Defense - target.Defense(attack.Defense) + target.Defense(d)).ToList();
                    _defensesBeaten = all.Count(d => roll.Total >= d);
                    if (!roll.IsHit && _defensesBeaten > 0) roll = AttackRolls.Resolve(roll.Natural, tr.AttackBonus, all.Min(), CritMin(target));
                }
                tr.Roll = roll;
                // Garrote grip: "any melee attack or ranged attack that misses you hits the target instead".
                if (!roll.IsHit && !redirected && target != _user && (kind == AttackKind.Melee || kind == AttackKind.Ranged))
                {
                    var held = _grid.Combatants.FirstOrDefault(c => c != _user && c.HitPoints.State != LifeState.Dead
                        && c.Effects.Any(e => e.GarroteTurns >= 0 && e.Grab && e.SourceId == target.Id));
                    if (held != null)
                    {
                        Log.Add($"The miss hits {held.Id}, held by {target.Id}, instead.");
                        tr.Target = held;
                        AttackTarget(held, tr, attack, hit, miss, kind, origin, offHand, roll.Natural, attackIndex, redirected: true, autoHit: true);
                        return;
                    }
                }
                // Mirror image: each attack that misses costs the target one image and 2 points of the bonus.
                if (!roll.IsHit && target != _user)
                    foreach (var mirror in target.Effects.Where(e => e.ImagesLeft > 0).ToList())
                    {
                        mirror.ImagesLeft--;
                        mirror.DefenseModifier -= 2;
                        if (mirror.ImagesLeft == 0 || mirror.DefenseModifier <= 0)
                        {
                            target.RemoveEffect(mirror);
                            Log.Add($"The last of {target.Id}'s images is gone.");
                        }
                        else Log.Add($"{target.Id} loses an image ({mirror.ImagesLeft} left, +{mirror.DefenseModifier} AC).");
                    }
                if (attackIndex == 0)
                {
                    _firstAttackHit = roll.IsHit;
                    _firstAttackTarget = target;
                }
                _user.AttackRollMade(target, kind == AttackKind.Melee); // "next attack roll" bonuses are used up
                if (_turnId == _user.Id) _user.AttackedThisTurn = true;
                // Attacking ends hiding, after the attack resolves; a sniper's ranged miss doesn't (01 §3 Stealth; MV p. 153).
                _user.AttackRollCount++;
                _user.Feature.FirstAttackMade = true;
                if (kind != AttackKind.Ranged || roll.IsHit) _user.RevealingAttackCount++;
                if (roll.Modifier != parts.Sum(p => p.Value)) parts.Add((roll.Modifier - parts.Sum(p => p.Value), "powers and features"));
                Log.Add($"{_user.Id} attacks {target.Id}: {RollText(roll, parts, target)}.");
                // What the heroes learn about a monster's defense from the roll (Brief 10 F8).
                _grid.Knowledge.Learn(_user, target, attack.Defense, roll, tr.Defense - target.BaseDefenses.Get(attack.Defense));
                bool crit = roll.Outcome == AttackOutcome.CriticalHit && !_user.Effects.Any(e => e.NoCriticals);
                if (roll.IsHit && !crit && !_user.Effects.Any(e => e.NoCriticals))
                {
                    var doom = target.Effects.FirstOrDefault(e => e.ProphecySide == _user.Side);
                    if (doom != null)
                    {
                        crit = true;
                        target.RemoveEffect(doom);
                        Log.Add($"The prophecy comes true: a critical hit on {target.Id}.");
                    }
                }
                if (crit) _grid.HasCritted.Add(_user.Id);
                bool arc = crit && _user.HasFeat("lightning-arc") && _power.HasKeyword("Lightning") && _choices != null
                           && _choices.UseFeature(_user, $"Lightning Arc: make it a normal hit and deal the same damage to another creature?");
                if (arc) crit = false;
                var previous = _hitSteps;
                _hitSteps = hit;
                if (roll.IsHit)
                {
                    // Beast master's exhortation: an allied beast adjacent to the hobgoblin gains temporary hit points when it hits.
                    if (_user.Keywords.Contains("beast") && _grid.IsPlaced(_user))
                        foreach (var master in _grid.Combatants.Where(m => m != _user && m.ExhortationTemporaryHitPoints > 0 && m.IsAllyOf(_user)
                                     && m.HitPoints.State == LifeState.Conscious && GridGeometry.Adjacent(_grid.SpaceOf(m), _grid.SpaceOf(_user))))
                        {
                            _user.HitPoints.GainTemporary(master.ExhortationTemporaryHitPoints);
                            Log.Add($"{master.Id}'s exhortation: {_user.Id} gains {master.ExhortationTemporaryHitPoints} temporary hit points.");
                            break;
                        }
                    if (punish != null) _nextAttackDamage += punish.OpportunityPunish;
                    _nextAttackDamage += _user.Effects.Where(e => e.VersusId == null || e.VersusId == target.Id).Sum(e => e.VersusDamage);
                    Apply(hit, target, crit, fromMiss: false, result: tr);
                    if (punish != null && target.HitPoints.State != LifeState.Dead) target.SetProne(true);
                    FeatRiders(target, crit, kind);
                    if (arc) LightningArc(target, tr);
                    WeaponBlessingOnHit(target, hit, crit, tr, offHand || attack.OffHand);
                }
                else
                {
                    Apply(miss, target, crit: false, fromMiss: true, result: tr);
                    WeaponRhythm(target, kind, tr);
                    RacesInCombat.AfterMiss(_user, target, _power, _weapon, _random, _choices, _turnId, Log);
                }
                _hitSteps = previous;
                _user.AttackMade(target); // "his or her next attack against the target" bonuses are used up

                // Student of the Sword: the target is marked whether the attack hits or misses (PHB p. 208).
                if (sword && target.HitPoints.State != LifeState.Dead)
                {
                    target.AddEffect(new Effect("Student of the Sword (mark)", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                        { MarkerId = _user.Id }.With(Condition.Marked), _turnId);
                    Log.Add($"{_user.Id} marks {target.Id} (Student of the Sword).");
                }

                // Combat Challenge: every time you attack an enemy, hit or miss, you can mark it (fighter.md PHB p. 76).
                if (_user.Has(ClassFeature.CombatChallenge) && !target.IsAllyOf(_user) && target.HitPoints.State != LifeState.Dead)
                {
                    target.AddEffect(new Effect("Combat Challenge (mark)", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                        { MarkerId = _user.Id }.With(Condition.Marked), _turnId);
                    Log.Add($"{_user.Id} marks {target.Id} (Combat Challenge).");
                }

                if (kind == AttackKind.Close || kind == AttackKind.Area)
                    foreach (var p in target.PowerDefinitions.Where(p => p.Trigger == TriggerKind.HitOrMissedByCloseOrAreaAttack))
                        if (CanOffer(target, p)) _outcome.Triggers.Add(new TriggerOffer(target, p, _user));
                AfterAttackReactions(target, tr, roll, kind);
                AvengerAfterAttack(target, tr, roll, kind, hit);
                PrimalAfterAttack(target, tr, roll, kind);
                if (!target.IsAllyOf(_user))
                    foreach (var p in target.PowerDefinitions)
                    {
                        // Infernal wrath: "An enemy within 10 squares of you hits you" (01a_races.md, HOFK p. 270).
                        bool wrath = p.Trigger == TriggerKind.EnemyHitsYouWithin && roll.IsHit && _grid.IsPlaced(target)
                                     && Targeting.Range(_grid, _grid.SpaceOf(target), _grid.SpaceOf(_user)) <= p.Range.Size;
                        // Fox's cunning: "An enemy makes a melee attack against you" (ranger.md PHB p. 105).
                        bool fox = p.Trigger == TriggerKind.EnemyMeleeAttacksYou && kind == AttackKind.Melee;
                        // Goblin tactics: "The goblin is missed by a melee attack" (MV p. 152).
                        bool missed = p.Trigger == TriggerKind.MissedByMeleeAttack && !roll.IsHit && kind == AttackKind.Melee;
                        if ((wrath || fox || missed) && CanOffer(target, p)) _outcome.Triggers.Add(new TriggerOffer(target, p, _user));
                    }
            }

            /// <summary>
            /// Weapon of the gods (cleric.md PHB p. 65): "all attacks made with the weapon deal an extra 1d6 radiant damage. When the weapon
            /// hits an enemy, the enemy takes a -2 penalty to AC until the end of the weapon wielder's next turn." The extra damage is a
            /// separate part of the hit (so resistance applies to it alone), maximized on a critical hit (02 "Critical hit"); it needs an
            /// attack that deals damage. Which weapon: the one the effect was made on, in the same hand.
            /// </summary>
            private void WeaponBlessingOnHit(Combatant target, List<EffectStep> hit, bool crit, TargetResult tr, bool offHand)
            {
                if (target == null || target == _user || _weapon == null || target.HitPoints.State == LifeState.Dead) return;
                if (!_power.HasKeyword("Weapon") && !_power.BasicAttack) return; // "all attacks made with the weapon": weapon attacks, not implement ones
                bool off = _power.HasKeyword("Weapon") && !_ranged && offHand && _user.OffHandWeapon != null;
                foreach (var e in _user.Effects.Where(x => x.BlessedWeapon != null).ToList())
                {
                    if (!ReferenceEquals(e.BlessedWeapon, _weapon)) continue;
                    if (_user.MainWeapon != null && ReferenceEquals(_user.MainWeapon, _user.OffHandWeapon) && e.BlessedOffHand != off) continue;
                    if (!string.IsNullOrEmpty(e.BlessingDice) && hit != null && hit.Any(s => s.Kind == StepKind.Damage))
                    {
                        var dice = DiceExpression.Parse(e.BlessingDice);
                        int amount = crit ? dice.Maximum : dice.Roll(_random).Total;
                        var part = target.TakeDamage(new DamageInstance(amount, e.BlessingTypes) { AttackerWeakened = _user.Conditions.IsWeakened && _power.Attack != null, Critical = crit });
                        foreach (var note in target.DamageNotes) Log.Add(note);
                        target.DamageNotes.Clear();
                        tr?.Damage.Add(part);
                        Log.Add($"{target.Id} takes {part.Final} extra {e.BlessingTypes.ToString().ToLowerInvariant()} damage from the blessed {_weapon.Name} (rolled {part.Rolled}).");
                    }
                    if (e.BlessingAcPenalty > 0 && !target.IsAllyOf(_user) && target.HitPoints.State != LifeState.Dead)
                    {
                        target.AddEffect(new Effect($"Weapon of the Gods (-{e.BlessingAcPenalty} AC)", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                            { DefenseModifier = -e.BlessingAcPenalty, DefenseOnly = DefenseKind.AC }, _turnId);
                        Log.Add($"{target.Id} takes a -{e.BlessingAcPenalty} penalty to AC until the end of {_user.Id}'s next turn.");
                    }
                }
            }

            /// <summary>
            /// An immediate interrupt or reaction an attack's target (or its ally) may take: asks the owner's player, spends the
            /// action and the use, and applies the power's own effects (a stun, a defense bonus on the subject). What the power does to
            /// the attack itself is done by the caller. False if the owner declines or can't.
            /// </summary>
            private bool UseInterrupt(Combatant owner, PowerDefinition p, string question, Combatant subject)
            {
                if (owner.Id == _turnId || !CanOffer(owner, p)) return false;
                if (!(ChoicesOf(owner) is IPowerChoices choices) || !choices.UseFeature(owner, question)) return false;
                if (p.Action == PowerAction.ImmediateInterrupt || p.Action == PowerAction.ImmediateReaction) owner.ImmediateActionAvailable = false;
                if (owner.Powers.IsRegistered(p.Id)) owner.Powers.TryUse(p.Id);
                var sub = Resolve(_grid, owner, p, Array.Empty<Combatant>(), _random, choices, _turnId,
                    new ResolveOptions { TriggerSubject = subject, ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                foreach (var line in sub.Log.Lines) Log.Add(line);
                return true;
            }

            /// <summary>
            /// Noble shield (paladin.md): "You are targeted by a close attack or an area attack" (immediate interrupt): the attack
            /// hits the paladin automatically, and allies hit by it take half damage. Offered when an ally is a target too.
            /// </summary>
            /// <summary>
            /// Strike me instead: "An ally within 5 squares of you is attacked": the attack misses the allies it targets and
            /// hits the paladin, who needn't have been a target.
            /// </summary>
            public Combatant OfferStandIn(IReadOnlyList<Combatant> targets)
            {
                if (_user.Id != _turnId) return null;
                foreach (var t in _grid.Combatants.Where(c => !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)).ToList())
                {
                    var p = t.PowerDefinitions.FirstOrDefault(x => x.Trigger == TriggerKind.AllyInRangeHit
                        && x.Effect.Any(s => s.Kind == StepKind.AttackInterrupt && s.Interrupt == AttackInterruptKind.AutoHitMissAllies) && CanOffer(t, x));
                    if (p == null || !targets.Any(o => o != t && o.IsAllyOf(t) && Targeting.Range(_grid, _grid.SpaceOf(t), _grid.SpaceOf(o)) <= 5)) continue;
                    if (!UseInterrupt(t, p, $"{p.Name}: {_user.Id}'s attack misses your allies and hits {t.Id} (immediate interrupt)?", t)) continue;
                    _standIn = t;
                    return t;
                }
                return null;
            }

            public void OfferNobleShield(IReadOnlyList<Combatant> targets)
            {
                foreach (var t in targets)
                {
                    if (t == _user || t.IsAllyOf(_user) || t.HitPoints.State == LifeState.Dead || t.Id == _turnId) continue;
                    var p = t.PowerDefinitions.FirstOrDefault(x => x.Trigger == TriggerKind.TargetedByCloseOrAreaAttack && CanOffer(t, x));
                    if (p == null || !targets.Any(o => o != t && o.IsAllyOf(t))) continue;
                    if (!UseInterrupt(t, p, $"{p.Name}: {_user.Id}'s attack hits {t.Id} automatically, and allies it hits take half damage (immediate interrupt)?", t)) continue;
                    _noble = t;
                    return;
                }
            }

            /// <summary>Whether <paramref name="other"/> is within the range a triggered power of <paramref name="owner"/> names.</summary>
            private bool InTriggerRange(Combatant owner, Combatant other, PowerDefinition p)
            {
                if (owner == other) return true;
                if (!_grid.IsPlaced(owner) || !_grid.IsPlaced(other)) return false;
                int range = Targeting.Range(_grid, _grid.SpaceOf(owner), _grid.SpaceOf(other));
                switch (p.Range.Kind)
                {
                    case RangeKind.Personal: return false;
                    case RangeKind.Ranged: case RangeKind.RangedSight: return range <= p.Range.Distance;
                    case RangeKind.CloseBurst: case RangeKind.AreaBurst: return range <= p.Range.Size;
                    default: return range <= Math.Max(1, p.Range.Distance);
                }
            }

            /// <summary>
            /// What feats add to a hit: on a critical hit Press the Advantage (combat advantage until the end of your next turn),
            /// Surprise Knockdown (prone; both need combat advantage), Agile Hunter (a free shift and -2 to the quarry's attacks against
            /// you, for a melee hit on your quarry) and Precise Hunter (+1 to your allies' attacks on your quarry, for a ranged one);
            /// on a Combat Challenge hit Distracting Shield (-2 to the target's attacks) and Shield Push (a 1-square push), both with a shield.
            /// Ref: Docs/RulesCorpus/05_feats_and_rituals/02_feats_heroic_part1of3.md, part2of3.md, part3of3.md.
            /// </summary>
            /// <summary>Hammer Rhythm and Scimitar Dance: ability damage on a miss that would deal none.</summary>
            private void WeaponRhythm(Combatant target, AttackKind kind, TargetResult tr)
            {
                if (kind != AttackKind.Melee || _weapon == null || tr.Damage.Count > 0 || target.HitPoints.State == LifeState.Dead) return;
                Ability? ability = null;
                string why = null;
                if (_user.HasFeat("hammer-rhythm") && (InWeaponGroup("Hammer") || InWeaponGroup("Mace"))) (ability, why) = (Ability.Constitution, "Hammer Rhythm");
                else if (_user.HasFeat("scimitar-dance") && _weapon.Id == "scimitar") (ability, why) = (Ability.Dexterity, "Scimitar Dance");
                if (ability == null) return;
                var taken = target.TakeDamage(new DamageInstance(Math.Max(0, _user.AbilityModifier(ability.Value))) { FromMiss = true });
                tr.Damage.Add(taken);
                Log.Add($"{why}: {target.Id} takes {taken.Final} damage.");
            }

            private bool InWeaponGroup(string group) =>
                _weapon != null && _weapon.Groups.Any(g => string.Equals(g, group, StringComparison.OrdinalIgnoreCase));

            private void LightningArc(Combatant first, TargetResult tr)
            {
                int total = tr.Damage.Sum(d => d.Final);
                if (total <= 0 || !_grid.IsPlaced(first)) return;
                var others = _grid.Combatants.Where(c => c != first && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                    && Targeting.Range(_grid, _grid.SpaceOf(first), _grid.SpaceOf(c)) <= 10).ToList();
                if (others.Count == 0 || _choices == null) return;
                var next = _choices.ChooseCreature(_user, others);
                if (next == null) return;
                var taken = next.TakeDamage(new DamageInstance(total, DamageTypes.Lightning));
                Log.Add($"Lightning Arc: {next.Id} takes {taken.Final} lightning damage.");
            }

            private void FeatRiders(Combatant target, bool crit, AttackKind kind)
            {
                if (_user.Feats.Count == 0 || target == null || target.IsAllyOf(_user) || target.HitPoints.State == LifeState.Dead) return;
                if (_user.HasFeat("psychic-lock") && _power.HasKeyword("Psychic"))
                {
                    target.AddEffect(new Effect("Psychic Lock", _user.Id, DurationKind.EndOfEncounter, _user.Id)
                        { AttackModifier = -2, EndsAfterAttackRoll = true }, _turnId);
                    Log.Add($"{target.Id} takes -2 to its next attack roll (Psychic Lock).");
                }
                if (_user.HasFeat("lasting-frost") && _power.HasKeyword("Cold") && !_user.Feature.LastingFrostThisTurn)
                {
                    _user.Feature.LastingFrostThisTurn = true;
                    target.AddEffect(new Effect("Lasting Frost", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                        { TypeVulnerability = 5, TypeVulnerabilityTypes = DamageTypes.Cold }, _turnId);
                    Log.Add($"{target.Id} gains vulnerable cold 5 (Lasting Frost).");
                }
                if (crit)
                {
                    if (_combatAdvantage && _user.HasFeat("press-the-advantage"))
                    {
                        target.AddEffect(new Effect("Press the Advantage", _user.Id, DurationKind.EndOfNextTurn, _user.Id) { GrantsCombatAdvantageTo = _user.Id }, _turnId);
                        Log.Add($"{_user.Id} has combat advantage against {target.Id} until the end of its next turn (Press the Advantage).");
                    }
                    if (_combatAdvantage && _user.HasFeat("surprise-knockdown") && target.HitPoints.State != LifeState.Dead)
                    {
                        target.SetProne(true);
                        Log.Add($"{target.Id} is knocked prone (Surprise Knockdown).");
                    }
                    bool quarry = ClassFeatures.QuarryActive(_user) && _user.Feature.HasQuarry(target.Id);
                    if (quarry && kind == AttackKind.Melee && _user.HasFeat("agile-hunter"))
                    {
                        Shift(new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = 1, Optional = true }, target, _user);
                        target.AddEffect(new Effect("Agile Hunter", _user.Id, DurationKind.EndOfNextTurn, _user.Id) { AttackModifier = -2, AgainstId = _user.Id }, _turnId);
                        Log.Add($"{target.Id} takes -2 to attack rolls against {_user.Id} until the end of {_user.Id}'s next turn (Agile Hunter).");
                    }
                    if (quarry && kind == AttackKind.Ranged && _user.HasFeat("precise-hunter"))
                    {
                        foreach (var ally in _grid.Combatants.Where(a => a != _user && a.IsAllyOf(_user) && a.HitPoints.State != LifeState.Dead))
                            ally.AddEffect(new Effect("Precise Hunter", _user.Id, DurationKind.StartOfNextTurn, _user.Id)
                                { AttackModifier = 1, AgainstId = target.Id, Beneficial = true }, _turnId);
                        Log.Add($"{_user.Id}'s allies have +1 to attack rolls against {target.Id} until the start of its next turn (Precise Hunter).");
                    }
                }
                if (_options != null && _options.CombatChallenge && _user.Shield != null)
                {
                    if (_user.HasFeat("distracting-shield"))
                    {
                        target.AddEffect(new Effect("Distracting Shield", _user.Id, DurationKind.StartOfNextTurn, _user.Id) { AttackModifier = -2 }, _turnId);
                        Log.Add($"{target.Id} takes -2 to attack rolls until the start of {_user.Id}'s next turn (Distracting Shield).");
                    }
                    if (_user.HasFeat("shield-push") && target.HitPoints.State != LifeState.Dead)
                    {
                        Log.Add($"{_user.Id} pushes {target.Id} (Shield Push).");
                        Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.Push, Distance = 1 } }, target, crit: false, fromMiss: false);
                    }
                }
            }

            /// <summary>
            /// Triggered powers that answer an attack once it is resolved: damaged by a melee attack (yield ground), an ally hit
            /// (tactical shift), someone taking damage (inspiring reaction), an ally's critical hit (crescendo of violence).
            /// </summary>
            private void AfterAttackReactions(Combatant target, TargetResult tr, AttackRollResult roll, AttackKind kind)
            {
                int dealt = tr.Damage.Sum(d => d.Final);
                bool melee = kind == AttackKind.Melee, direct = kind == AttackKind.Melee || kind == AttackKind.Ranged;
                foreach (var owner in _grid.Combatants.ToList())
                {
                    if (owner.HitPoints.State == LifeState.Dead) continue;
                    foreach (var p in owner.PowerDefinitions)
                    {
                        bool fire;
                        // Powers that can answer the owner's own attack (Kord's Favor, Raven Queen's Blessing); the rest are for others' attacks.
                        if (owner == _user && p.Trigger != TriggerKind.YouOrAllyMeleeCriticalHit && p.Trigger != TriggerKind.YourAttackDropsEnemy
                            && p.Trigger != TriggerKind.YouOrAllyDamaged && p.Trigger != TriggerKind.HitByCloseOrArea) continue;
                        switch (p.Trigger)
                        {
                            case TriggerKind.YouOrAllyMeleeCriticalHit:
                                fire = owner.IsAllyOf(_user) && melee && roll.Outcome == AttackOutcome.CriticalHit && InTriggerRange(owner, _user, p);
                                break;
                            case TriggerKind.YourAttackDropsEnemy:
                                fire = owner == _user && !target.IsAllyOf(_user) && target.HitPoints.State == LifeState.Dead && _grid.IsPlaced(target)
                                       && InTriggerRange(owner, target, p);
                                break;
                            case TriggerKind.DamagedByMeleeAttack:
                                fire = owner == target && !owner.IsAllyOf(_user) && melee && dealt > 0;
                                break;
                            case TriggerKind.AllyHitByAttack:
                                fire = owner != target && target.IsAllyOf(owner) && !owner.IsAllyOf(_user) && roll.IsHit && direct && InTriggerRange(owner, target, p);
                                break;
                            case TriggerKind.YouOrAdjacentAllyTakesDamage:
                                fire = dealt > 0 && (owner == target || (target.IsAllyOf(owner) && _grid.IsPlaced(owner) && _grid.IsPlaced(target)
                                                                          && GridGeometry.Adjacent(_grid.SpaceOf(owner), _grid.SpaceOf(target))));
                                break;
                            case TriggerKind.AllyDamagesAdjacentEnemy:
                                fire = owner != _user && owner.IsAllyOf(_user) && !target.IsAllyOf(owner) && dealt > 0 && _grid.IsPlaced(owner) && _grid.IsPlaced(target)
                                       && GridGeometry.Adjacent(_grid.SpaceOf(owner), _grid.SpaceOf(target));
                                break;
                            case TriggerKind.EnemyDamaged:
                                fire = !target.IsAllyOf(owner) && dealt > 0;
                                break;
                            case TriggerKind.YouOrAllyDamaged:
                                fire = dealt > 0 && (owner == target || target.IsAllyOf(owner) && InTriggerRange(owner, target, p));
                                break;
                            case TriggerKind.HitByCloseOrArea:
                                fire = owner == target && roll.IsHit && (kind == AttackKind.Close || kind == AttackKind.Area);
                                break;
                            case TriggerKind.AllyScoresCriticalHit:
                                fire = owner.IsAllyOf(_user) && roll.Outcome == AttackOutcome.CriticalHit && InTriggerRange(owner, _user, p);
                                break;
                            case TriggerKind.YouTakeDamage:
                                fire = owner == target && dealt > 0;
                                break;
                            default: fire = false; break;
                        }
                        if (!fire || !CanOffer(owner, p)) continue;
                        var subject = p.Trigger == TriggerKind.AllyScoresCriticalHit || p.Trigger == TriggerKind.YouOrAllyMeleeCriticalHit ? _user : target;
                        var aimed = p.Trigger == TriggerKind.AllyDamagesAdjacentEnemy || p.Trigger == TriggerKind.EnemyDamaged ? target : _user;
                        _outcome.Triggers.Add(new TriggerOffer(owner, p, aimed, subject));
                    }
                }
            }

            /// <summary>
            /// The power's secondary attack (02 §5 Understanding Powers: Secondary Attack entries). Its targets: the primary
            /// target again, the creatures in a burst centred on the primary target, or one creature the user picks within the
            /// power's range.
            /// </summary>
            private void SecondaryAttack(Combatant primary)
            {
                var sec = _power.Secondary;
                if (sec?.Attack == null) return;
                if (sec.OnlyIfPrimaryDropped && (primary == null || primary.HitPoints.State == LifeState.Conscious)) return;
                var kind = AttackKindOf(_power, _ranged);
                GridRect? origin = null;
                var targets = new List<Combatant>();
                bool Alive(Combatant c) => c.HitPoints.State != LifeState.Dead;
                if (sec.SameTarget)
                {
                    if (primary != null && Alive(primary)) targets.Add(primary);
                }
                else if (sec.BurstOnPrimary != null)
                {
                    if (primary == null) return;
                    var ps = _grid.SpaceOf(primary);
                    int n = sec.BurstOnPrimary.Value;
                    var area = new GridRect(ps.X - n, ps.Y - n, ps.Width + 2 * n, ps.Height + 2 * n);
                    origin = ps;
                    kind = AttackKind.Area;
                    targets.AddRange(_grid.Combatants.Where(c => Alive(c) && _grid.SpaceOf(c).Overlaps(area)
                        && !(sec.OtherThanPrimary && c == primary) && TargetKindAllows(sec.Target.Kind, _user, c)
                        && GridGeometry.LineOfEffect(_grid, ps, _grid.SpaceOf(c))));
                    if (sec.MaxTargets > 0 && targets.Count > sec.MaxTargets)
                        targets = targets.OrderBy(c => c.HitPoints.Current).ThenBy(c => c.Id, StringComparer.Ordinal).Take(sec.MaxTargets).ToList();
                }
                else
                {
                    var candidates = _grid.Combatants.Where(c => Alive(c) && c != _user && !(sec.OtherThanPrimary && c == primary)
                        && TargetKindAllows(sec.Target.Kind, _user, c) && (sec.WithinOfUser > 0
                            ? _grid.IsPlaced(c) && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= sec.WithinOfUser
                            : InRange(_grid, _user, _power, c) == null)).ToList();
                    if (sec.AllInRange) targets.AddRange(candidates);
                    else
                    {
                        var pick = candidates.Count == 0 ? null : _choices?.ChooseCreature(_user, candidates);
                        if (pick != null) targets.Add(pick);
                    }
                }
                if (targets.Count == 0)
                {
                    Log.Add($"{_power.Name}: no target for the secondary attack.");
                    return;
                }
                Log.Add($"{_user.Id} makes the secondary attack against {string.Join(", ", targets.Select(t => t.Id))}.");
                foreach (var t in targets)
                {
                    var tr = new TargetResult { Target = t };
                    _outcome.Targets.Add(tr);
                    AttackTarget(t, tr, sec.Attack, sec.Hit, sec.Miss, kind, origin, attackIndex: sec.SameTarget ? 1 : 0); // "both attacks hit" is read in the second attack's hit line
                    Apply(sec.Effect, t, crit: false, fromMiss: false, result: tr);
                }
                if (sec.Tertiary != null)
                {
                    var rest = sec.Tertiary;
                    var others = _grid.Combatants.Where(c => Alive(c) && c != _user && c != primary && !targets.Contains(c) && _grid.IsPlaced(c)
                        && TargetKindAllows(rest.Target.Kind, _user, c)
                        && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= Math.Max(1, rest.WithinOfUser)).ToList();
                    foreach (var t in others)
                    {
                        var tr = new TargetResult { Target = t };
                        _outcome.Targets.Add(tr);
                        AttackTarget(t, tr, rest.Attack, rest.Hit, rest.Miss, kind, null);
                    }
                }
            }

            private bool? _boon;

            /// <summary>Sword marshal's boon: "You use a warlord utility power that can target you or an ally" - it targets both.</summary>
            private bool Boon()
            {
                if (_boon != null) return _boon.Value;
                _boon = false;
                if (_power.Kind != PowerKind.Utility || _power.Owner != "warlord") return false;
                var boon = _user.PowerDefinitions.FirstOrDefault(p => p.Id == "sword-marshal-sword-marshals-boon");
                if (boon == null || !_user.Powers.IsAvailable(boon.Id)) return false;
                if (!(ChoicesOf(_user) is IPowerChoices choices) || !choices.UseFeature(_user, $"{boon.Name}: {_power.Name} targets both you and the ally?")) return false;
                _user.Powers.TryUse(boon.Id);
                Log.Add($"{_user.Id} uses {boon.Name}.");
                return (_boon = true).Value;
            }

            /// <summary>The creatures a step applies to; allies are picked by the user where the step says "one ally".</summary>
            private List<Combatant> Recipients(EffectStep step, Combatant target)
            {
                var list = new List<Combatant>();
                var applies = step.Applies;
                if ((applies == StepTarget.OneAlly || applies == StepTarget.UserOrOneAlly) && Boon()) applies = StepTarget.UserAndOneAlly;
                if (applies == StepTarget.VisibleEnemies)
                {
                    list.AddRange(_grid.Combatants.Where(c => !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c) && _grid.IsPlaced(_user)
                        && !_user.Effects.Any(e => e.CannotSeeId == c.Id)
                        && (step.Within <= 0 || Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= step.Within)
                        && GridGeometry.LineOfEffect(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c))));
                    return list;
                }
                switch (applies)
                {
                    case StepTarget.OneAlly:
                    case StepTarget.UserOrOneAlly:
                    case StepTarget.UserOrOneAllyNearSubject:
                    {
                        var candidates = (step.Applies == StepTarget.OneAlly ? new Combatant[0] : new[] { _user }).Concat(AlliesNear(step)).ToList();
                        if (step.Applies == StepTarget.UserOrOneAllyNearSubject)
                        {
                            // Raven Queen's Blessing: "an ally within 5 squares of the enemy" (the enemy's last square when it has left the grid).
                            var subj = _options?.TriggerSubject;
                            var at = subj == null ? null : _grid.IsPlaced(subj) ? _grid.SpaceOf(subj) : _options.SubjectSpace;
                            candidates = (at == null ? new List<Combatant> { _user } : _grid.Combatants.Where(c => c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                                && _grid.IsPlaced(c) && Targeting.Range(_grid, at.Value, _grid.SpaceOf(c)) <= step.Within).ToList());
                        }
                        if (step.BloodiedOnly) candidates = candidates.Where(c => c.HitPoints.IsBloodied).ToList();
                        for (int n = Math.Max(1, step.Count); n > 0 && candidates.Count > 0; n--)
                        {
                            var pick = candidates.Count == 1 ? candidates[0] : _choices?.ChooseCreature(_user, candidates);
                            if (pick == null) break;
                            list.Add(pick);
                            candidates.Remove(pick);
                        }
                        break;
                    }
                    case StepTarget.UserAndOneAlly:
                    {
                        list.Add(_user);
                        var candidates = AlliesNear(step);
                        var pick = candidates.Count == 0 ? null : candidates.Count == 1 ? candidates[0] : _choices?.ChooseCreature(_user, candidates);
                        if (pick != null) list.Add(pick);
                        break;
                    }
                    case StepTarget.Allies:
                    case StepTarget.AlliesNearNotUser:
                        list.AddRange(AlliesNear(step));
                        break;
                    case StepTarget.AlliesAdjacentToTarget:
                        if (target != null && _grid.IsPlaced(target))
                        {
                            var by = _grid.SpaceOf(target);
                            list.AddRange(_grid.Combatants.Where(c => c != _user && c != target && c.IsAllyOf(_user) && c.HitPoints.State == LifeState.Conscious
                                && _grid.IsPlaced(c) && GridGeometry.Adjacent(by, _grid.SpaceOf(c))));
                        }
                        break;
                    case StepTarget.EnemiesWithinOfTarget:
                        if (target != null && _grid.IsPlaced(target))
                        {
                            var at = _grid.SpaceOf(target);
                            list.AddRange(_grid.Combatants.Where(c => c != target && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                                && _grid.IsPlaced(c) && Targeting.Range(_grid, at, _grid.SpaceOf(c)) <= step.Within));
                        }
                        break;
                    case StepTarget.CreaturesAdjacentToTarget:
                        if (target != null && _grid.IsPlaced(target))
                        {
                            var around = _grid.SpaceOf(target);
                            list.AddRange(_grid.Combatants.Where(c => c != target && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                                && GridGeometry.Adjacent(around, _grid.SpaceOf(c))));
                        }
                        break;
                    case StepTarget.EnemiesAdjacentToTarget:
                        if (target != null && _grid.IsPlaced(target))
                        {
                            var around = _grid.SpaceOf(target);
                            list.AddRange(_grid.Combatants.Where(c => c != target && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                                && _grid.IsPlaced(c) && GridGeometry.Adjacent(around, _grid.SpaceOf(c))));
                        }
                        break;
                    case StepTarget.BloodiedAlliesWithin:
                        list.AddRange(AlliesNear(step).Where(c => c.HitPoints.IsBloodied));
                        break;
                    case StepTarget.UserAndAlliesAdjacentToTarget:
                        if (!_appliedOnce.Add(step)) break;
                        list.Add(_user);
                        list.AddRange(AlliesAdjacent(StepTarget.AllyAdjacentToTarget, target));
                        break;
                    case StepTarget.AllyAdjacentToTarget:
                    case StepTarget.AllyAdjacentToUserOrTarget:
                    {
                        var candidates = AlliesAdjacent(step.Applies, target);
                        var pick = candidates.Count == 0 ? null : candidates.Count == 1 ? candidates[0] : _choices?.ChooseCreature(_user, candidates);
                        if (pick != null) list.Add(pick);
                        break;
                    }
                    case StepTarget.OneAllyInArea:
                    {
                        // Feed on the weak: "One ally in the burst can make a basic attack" - once per power.
                        if (_options?.Area == null || !_appliedOnce.Add(step)) break;
                        var inBurst = AreaTargets(_grid, _user, _power, _options.Area.Value, includeAllies: true)
                            .Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State == LifeState.Conscious).ToList();
                        var chosen = inBurst.Count == 0 ? null : inBurst.Count == 1 ? inBurst[0] : _choices?.ChooseCreature(_user, inBurst) ?? inBurst[0];
                        if (chosen != null) list.Add(chosen);
                        break;
                    }
                    case StepTarget.OneEnemyWithinOfTarget:
                    {
                        // Lightning strike: "one enemy within 5 squares of the target takes 5 lightning damage".
                        if (target == null || !_grid.IsPlaced(target)) break;
                        var near = _grid.Combatants.Where(c => c != target && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                            && Targeting.Range(_grid, _grid.SpaceOf(target), _grid.SpaceOf(c)) <= step.Within).ToList();
                        var chosen = near.Count == 0 ? null : near.Count == 1 ? near[0] : _choices?.ChooseCreature(_user, near) ?? near[0];
                        if (chosen != null) list.Add(chosen);
                        break;
                    }
                    case StepTarget.AlliesInArea:
                        // Once per power, not once per target (divine glow's Effect line).
                        if (_options?.Area == null || !_appliedOnce.Add(step)) break;
                        list.AddRange(AreaTargets(_grid, _user, _power, _options.Area.Value, includeAllies: true)
                            .Where(c => c != _user && c.IsAllyOf(_user)));
                        break;
                    case StepTarget.UserAndAlliesInArea:
                        if (!_appliedOnce.Add(step)) break;
                        list.Add(_user);
                        if (_options?.Area != null)
                            list.AddRange(AreaTargets(_grid, _user, _power, _options.Area.Value, includeAllies: true)
                                .Where(c => c != _user && c.IsAllyOf(_user)));
                        break;
                    case StepTarget.AdjacentEnemiesOtherThanTarget:
                    {
                        if (target != null) list.Add(target);
                        int n = step.Amount + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0);
                        var me = _grid.SpaceOf(_user);
                        var candidates = _grid.Combatants.Where(c => c != target && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                            && GridGeometry.Adjacent(me, _grid.SpaceOf(c))).ToList();
                        while (n-- > 0 && candidates.Count > 0)
                        {
                            var pick = candidates.Count == 1 ? candidates[0] : _choices?.ChooseCreature(_user, candidates);
                            if (pick == null) break;
                            list.Add(pick);
                            candidates.Remove(pick);
                        }
                        break;
                    }
                    case StepTarget.UserAndAllies:
                        list.Add(_user);
                        list.AddRange(AlliesNear(step));
                        break;
                    default:
                        var who = Recipient(step, target);
                        if (who != null) list.Add(who);
                        break;
                }
                return list;
            }

            private readonly HashSet<EffectStep> _appliedOnce = new HashSet<EffectStep>();

            /// <summary>The zone or conjuration this use of the power created.</summary>
            public PowerZone Created { get; private set; }

            /// <summary>
            /// Creates the power's zone (in the chosen area) or conjuration (on a square the user picks: within range, next
            /// to <paramref name="nextTo"/> if the conjuration attacks it). Null if there is nowhere to put it.
            /// </summary>
            public PowerZone Conjure(EffectStep step, Combatant nextTo)
            {
                if (Created != null) return Created;
                var def = step.Zone;
                bool ownTurn = _turnId == _user.Id;
                if (def.Anchor != ZoneAnchor.None)
                {
                    // Crown of glory follows the paladin; radiant pulse follows its primary target.
                    var anchor = def.Anchor == ZoneAnchor.Owner ? _user : nextTo;
                    if (anchor == null || !_grid.IsPlaced(anchor)) return null;
                    Created = Zones.Create(_grid, _user, _power, def, Zones.Grown(_grid.SpaceOf(anchor), def.Margin), ownTurn);
                    Created.Anchor = anchor;
                    Log.Add($"{_power.Name} lasts while sustained" + (anchor == _user ? "." : $", centred on {anchor.Id}."));
                    _outcome.Zone = Created;
                    return Created;
                }
                if (!def.Conjuration)
                {
                    if (_options?.Area == null) return null;
                    var burst = _options.Area.Value;
                    if (def.Ring && burst.Width > 2 && burst.Height > 2)
                    {
                        // The wall stands in the outer squares of the burst, as four straight walls.
                        Zones.Create(_grid, _user, _power, def, new GridRect(burst.X, burst.Y, burst.Width, 1), ownTurn);
                        Zones.Create(_grid, _user, _power, def, new GridRect(burst.X, burst.Y + burst.Height - 1, burst.Width, 1), ownTurn);
                        Zones.Create(_grid, _user, _power, def, new GridRect(burst.X, burst.Y + 1, 1, burst.Height - 2), ownTurn);
                        burst = new GridRect(burst.X + burst.Width - 1, burst.Y + 1, 1, burst.Height - 2);
                    }
                    Created = Zones.Create(_grid, _user, _power, def, burst, ownTurn);
                    Log.Add(def.Wall ? $"{_user.Id} conjures a {_power.Name.ToLowerInvariant()}." : $"{_power.Name} becomes a zone" + (def.DifficultTerrain ? " of difficult terrain." : "."));
                    _outcome.Zone = Created;
                    return Created;
                }
                if (def.OccupiesTarget)
                {
                    // Spiritual weapon: it appears in the target's square.
                    if (nextTo == null || !_grid.IsPlaced(nextTo)) return null;
                    Created = Zones.Create(_grid, _user, _power, def, GridRect.Square(_grid.SpaceOf(nextTo).Origin), ownTurn);
                    Log.Add($"{_user.Id} conjures a {_power.Name.ToLowerInvariant()} in {nextTo.Id}'s square.");
                    _outcome.Zone = Created;
                    return Created;
                }
                // "You conjure two soldiers, each occupying 1 square within range": one square for each, chosen in turn.
                int count = Math.Max(1, def.Count);
                var group = count > 1 ? new ZoneGroup() : null;
                for (int i = 0; i < count; i++)
                {
                    var squares = Zones.PlacementSquares(_grid, _user, _power, nextTo);
                    string ask = count > 1 ? $"{_power.Name}: where does {def.Name} {i + 1} of {count} appear?" : $"{_power.Name}: where does the {def.Name} appear?";
                    var at = squares.Count == 0 ? (GridPos?)null : squares.Count == 1 ? squares[0]
                        : _choices?.ChooseSquare(_user, _power, squares, ask) ?? squares[0];
                    if (at == null || !squares.Contains(at.Value))
                    {
                        Log.Add($"{_power.Name}: there is no square for {(count > 1 ? "another " : "the ")}{def.Name}.");
                        break;
                    }
                    var made = Zones.Create(_grid, _user, _power, def, GridRect.Square(at.Value), ownTurn, group);
                    if (Created == null) Created = made;
                    Log.Add($"{_user.Id} conjures a {def.Name} at ({at.Value.X},{at.Value.Y}).");
                }
                if (def.Portal && group != null && group.Members.Count < count)
                {
                    // A rift needs both ends.
                    foreach (var m in group.Members) Zones.End(_grid, m);
                    Created = null;
                }
                _outcome.Zone = Created;
                return Created;
            }

            /// <summary>Close quarters: the host slides the rider 1 square, out of its space, and the effect ends.</summary>
            private void ThrowRider(Combatant rider)
            {
                if (!_grid.IsPlaced(rider) || !_grid.IsPlaced(_user) || _grid.HostOf(rider) != _user) return;
                var host = _grid.SpaceOf(_user);
                var at = _grid.PositionOf(rider);
                var squares = new List<GridPos>();
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var p = at.Offset(dx, dy);
                    var sq = BattleGrid.SpaceAt(rider, p);
                    if (!_grid.InBounds(sq) || host.Overlaps(sq) || _grid.AnyBlocking(sq) || _grid.OccupantsOf(sq, rider).Any()) continue;
                    squares.Add(p);
                }
                if (squares.Count == 0)
                {
                    Log.Add($"{rider.Id} has nowhere to be slid to and stays in {_user.Id}'s space.");
                    return;
                }
                var to = squares.Count == 1 ? squares[0] : _choices?.ChooseSquare(_user, _power, squares, $"{_power.Name}: where is {rider.Id} slid to?") ?? squares[0];
                if (!squares.Contains(to)) to = squares[0];
                _grid.Place(rider, to);
                CloseQuarters.End(_grid, rider, _grid.Combatants.ToList());
                Log.Add($"{_user.Id} slides {rider.Id} to ({to.X},{to.Y}); the close quarters ends.");
            }

            /// <summary>The user's living allies adjacent to the target ("one ally adjacent to the target"), or to the user or the target.</summary>
            private List<Combatant> AlliesAdjacent(StepTarget who, Combatant target)
            {
                var me = _grid.SpaceOf(_user);
                var them = target != null && _grid.IsPlaced(target) ? _grid.SpaceOf(target) : (GridRect?)null;
                return _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead)
                    .Where(c => (them != null && GridGeometry.Adjacent(them.Value, _grid.SpaceOf(c)))
                                || (who == StepTarget.AllyAdjacentToUserOrTarget && GridGeometry.Adjacent(me, _grid.SpaceOf(c))))
                    .ToList();
            }

            /// <summary>The user's living allies within the step's distance ("within 5 squares of you"), or that it can see.</summary>
            private List<Combatant> AlliesNear(EffectStep step)
            {
                var from = _grid.SpaceOf(_user);
                return _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead)
                    .Where(c => step.Within > 0
                        ? Targeting.Range(_grid, from, _grid.SpaceOf(c)) <= step.Within
                        : _user.Conditions.CanSee && GridGeometry.LineOfSight(_grid, from, _grid.SpaceOf(c)))
                    .ToList();
            }

            /// <summary>A modifier's size: its number, plus (or minus, for a penalty) an ability modifier.</summary>
            private int ModifierAmount(EffectStep step) =>
                step.Amount + (step.Ability != null ? (step.Penalty ? -1 : 1) * _user.AbilityModifier(step.Ability.Value) : 0);

            /// <summary>The attack result whose steps are being applied.</summary>
            private TargetResult _applying;
            private bool _critical;

            /// <summary>A printed step's number, or the one its power's Scaling gives at the user's level.</summary>
            private int AmountByLevel(EffectStep step)
            {
                if (!_power.Effect.Contains(step)) return step.Amount;
                var at = _power.Scaling.Where(s => s.Amount != 0 && _user.Level >= s.Level).OrderBy(s => s.Level).LastOrDefault();
                return at?.Amount ?? step.Amount;
            }

            /// <summary>
            /// The PHB2 races' feats that act once a power is done: Shadow Skulk, the shifting, stone's endurance and fade
            /// away feats (05_feats_and_rituals, PHB2 pp. 184–195).
            /// </summary>
            public void RacialAfterPower(bool attacked, AttackKind kind)
            {
                // Shadow Skulk: missing with a ranged or area attack doesn't end hiding.
                if (attacked && (kind == AttackKind.Ranged || kind == AttackKind.Area) && _user.HasFeat("shadow-skulk")
                    && _outcome.Targets.Count > 0 && _outcome.Targets.All(t => !t.Hit))
                    foreach (var e in _grid.Combatants.SelectMany(c => c.Effects).Where(e => e.CannotSeeId == _user.Id && e.Name == Stealth.EffectName))
                    {
                        e.HiddenAttackRolls = _user.AttackRollCount;
                        e.HiddenRevealingAttacks = _user.RevealingAttackCount;
                    }
                switch (_power.Id)
                {
                    case RacesInCombat.LongtoothPower:
                    case RacesInCombat.RazorclawPower:
                        // Beasthide Shifting: resist 2 to all damage while shifted.
                        if (_user.HasFeat("beasthide-shifting"))
                            ApplyOther(new EffectStep { Kind = StepKind.ResistDamage, Applies = StepTarget.User, Amount = 2, Duration = DurationKind.EndOfEncounter }, _user, _user);
                        break;
                    case RacesInCombat.StoneEndurancePower:
                        // Unyielding Stone: temporary hit points equal to one-half level + Constitution modifier.
                        if (_user.HasFeat("unyielding-stone"))
                        {
                            int points = _user.Level / 2 + _user.AbilityModifier(Ability.Constitution);
                            _user.HitPoints.GainTemporary(points);
                            Log.Add($"{_user.Id} gains {points} temporary hit points (Unyielding Stone).");
                        }
                        // Ancient Stone: when stone's endurance ends, resist 10 to all damage until the end of your next turn.
                        if (_user.HasFeat("ancient-stone"))
                        {
                            var after = new Effect("Ancient Stone", _user.Id, DurationKind.EndOfNextTurn, _user.Id)
                                { ResistTypes = (DamageTypes)(~0), ResistAmount = 10, Beneficial = true };
                            _user.AddEffect(after, _turnId);
                            after.BoundariesToSkip++;
                        }
                        break;
                    case RacesInCombat.FadeAwayPower:
                        FadeAwayFeats();
                        break;
                }
            }

            private void FadeAwayFeats()
            {
                // Fade Ally: fade away is a close burst 5 for you or one ally in it.
                if (_user.HasFeat("fade-ally") && _grid.IsPlaced(_user))
                    foreach (var ally in _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(c)
                                 && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= 5).ToList())
                    {
                        if (_choices == null || !_choices.UseFeature(_user, $"Fade Ally: turn {ally.Id} invisible instead of yourself?")) continue;
                        foreach (var c in _grid.Combatants)
                            foreach (var e in c.Effects.Where(e => e.CannotSeeId == _user.Id && e.Name != null && e.Name.StartsWith("Fade Away (", StringComparison.Ordinal)).ToList())
                                c.RemoveEffect(e);
                        ApplyOther(new EffectStep { Kind = StepKind.Invisible, Applies = StepTarget.User, Duration = DurationKind.EndOfNextTurn }, ally, ally);
                        break;
                    }
                // Surprising Disappearance: the creature that damaged you grants combat advantage to your allies.
                var damager = _options?.TriggeringCreature;
                if (_user.HasFeat("surprising-disappearance") && damager != null && damager.HitPoints.State != LifeState.Dead)
                {
                    damager.AddEffect(new Effect("Surprising Disappearance", _user.Id, DurationKind.EndOfNextTurn, damager.Id)
                        { GrantsCombatAdvantageToSide = _user.Side }, _turnId);
                    Log.Add($"{damager.Id} grants combat advantage (Surprising Disappearance).");
                }
                // Vanishing Act: also teleport up to your speed.
                if (_user.HasFeat("vanishing-act"))
                    ApplyOther(new EffectStep { Kind = StepKind.Teleport, Applies = StepTarget.User, Distance = _user.Speed, Optional = true }, _user, _user);
            }

            public void Apply(List<EffectStep> steps, Combatant target, bool crit, bool fromMiss, TargetResult result = null)
            {
                if (result != null) _applying = result;
                _critical = crit;
                if (steps == null || steps.Count == 0) return;
                _bloodiedTarget = false;
                // Damage steps aimed at the same creature are one damage roll (02 §7).
                var damage = new Dictionary<Combatant, (int amount, DamageTypes types, bool half)>();
                var later = new List<(EffectStep step, Combatant who)>();
                Collect(steps, target, crit, fromMiss, damage, later);

                var magic = _user.MagicItemFor(_power, _weapon);
                int enhancement = magic?.Enhancement ?? 0;
                foreach (var kv in damage)
                {
                    int amount = kv.Value.amount;
                    // Magic missile: "add that bonus to the damage" (it has no damage roll of an attack to add it otherwise).
                    if (_power.AddsImplementEnhancement && result?.Roll == null && kv.Key == target) amount += enhancement;
                    // Bonuses to damage rolls against this creature (villain's menace), for the attack's damage roll.
                    if (result?.Roll != null && kv.Key == target)
                    {
                        int feats = 0;
                        foreach (var (featAmount, featSource) in FeatsInCombat.DamageBonuses(_user, _power, _weapon, _options,
                                     _attackKind == AttackKind.Melee, !fromMiss && result.Roll.Value.IsHit))
                            feats += featAmount;
                        foreach (var (featAmount, featSource) in FeatsInCombat.TargetDamageBonuses(_grid, _user, kv.Key, _power, _weapon,
                                     _attackKind == AttackKind.Melee))
                        {
                            feats += featAmount;
                            Log.Add($"{featSource} +{featAmount}.");
                        }
                        amount = Math.Max(0, amount + _user.DamageRollModifier(target) + (fromMiss ? 0 : _options?.DamageBonus ?? 0)
                                             + enhancement + feats + (fromMiss ? 0 : _actionPointDamage));
                    }
                    // A magic item's critical: one die per point of enhancement (RC pp. 279–281 "Critical"), not maximized. Untyped
                    // dice join the hit; typed ones (flaming, frost...) are a part of their own below.
                    int critDice = 0;
                    if (crit && !fromMiss && result?.Roll != null && kv.Key == target && magic != null)
                    {
                        for (int i = 0; i < enhancement; i++) critDice += _random.NextInclusive(1, magic.Definition.CriticalDie);
                        Log.Add($"{magic.Name} critical +{critDice}.");
                        if (magic.Definition.CriticalTypes == DamageTypes.None)
                        {
                            amount += critDice;
                            critDice = 0;
                        }
                    }
                    // High crit weapons (and every axe with Deadly Axe): +1[W]/2[W]/3[W] by tier; Devastating Critical: +1d10.
                    if (crit && !fromMiss && result?.Roll != null && kv.Key == target)
                    {
                        if (_weapon != null && _power.HasKeyword("Weapon")
                            && (_weapon.HasProperty("High crit") || (_user.HasFeat("deadly-axe") && InWeaponGroup("Axe"))))
                        {
                            var die = DiceExpression.Parse(ClassFeatures.WeaponDamage(_user, _weapon));
                            int high = 0;
                            for (int i = 0; i < (_user.Level >= 21 ? 3 : _user.Level >= 11 ? 2 : 1); i++) high += die.Roll(_random).Total;
                            amount += high;
                            Log.Add($"High crit +{high}.");
                        }
                        if (_user.HasFeat("devastating-critical"))
                        {
                            int more = _random.NextInclusive(1, 10);
                            amount += more;
                            Log.Add($"Devastating Critical +{more}.");
                        }
                    }
                    // Hunter's Quarry, Warlock's Curse, Sneak Attack: extra damage on a hit that deals damage, with the
                    // attack's types (02 "Extra damage"); maximized on a critical hit (02 "Critical hit"). Brief 08 G1.
                    if (kv.Key == target && result?.Roll != null && result.Roll.Value.IsHit && !fromMiss && ReferenceEquals(steps, _hitSteps)
                        && !kv.Value.half)
                    {
                        var (extra, notes) = ClassFeatures.ExtraDamage(_user, target, _weapon, _combatAdvantage, crit, _random);
                        extra += AvengerExtraDamage(target, crit, notes);
                        extra += PrimalExtraDamage(target, crit, notes);
                        extra += InvokerExtraDamage(target, crit, notes);
                        extra += SorcererExtraDamage(notes);
                        if (_nextAttackDamage > 0)
                        {
                            extra += _nextAttackDamage;
                            notes.Add($"+{_nextAttackDamage} extra damage");
                            _nextAttackDamage = 0;
                        }
                        extra += _options?.WoundBonus ?? 0;
                        if (_options != null && _options.WoundBonus > 0) notes.Add($"Bolstering Blood +{_options.WoundBonus}");
                        var spark = _user.Effects.FirstOrDefault(e => e.NextHitDazes);
                        if (spark != null)
                        {
                            _user.RemoveEffect(spark);
                            target.AddEffect(new Effect("dazed (life spark)", _user.Id, DurationKind.EndOfNextTurn, _user.Id).With(Condition.Dazed), _turnId);
                            Log.Add($"{target.Id} is dazed (life spark).");
                        }
                        extra += ParagonFeatures.DamageBonus(_grid, _user, target, _weapon, _power,
                            _options != null && _options.OpportunityAttack, crit, _random, notes);
                        extra += RacesInCombat.ExtraDamage(_user, target, _power, _weapon, _attackKind == AttackKind.Melee,
                            _combatAdvantage, _options != null && _options.Charge, crit, _random, _choices, _turnId, notes);
                        if (_doubleExtra && _combatAdvantage && extra > 0) extra *= 2;
                        if (extra > 0)
                        {
                            amount += extra;
                            Log.Add($"{string.Join(", ", notes)}.");
                        }
                        if (_user.Feature.NextHitOngoing is var (bleed, bleedTypes))
                        {
                            _user.Feature.NextHitOngoing = null;
                            var burn = new Effect("ongoing damage", _user.Id, DurationKind.SaveEnds);
                            burn.Ongoing.Add(new OngoingDamage(bleed, bleedTypes));
                            target.AddEffect(burn, _turnId);
                            Log.Add($"{target.Id} takes ongoing {bleed} damage (save ends).");
                        }
                    }
                    // Unbreakable, last-ditch evasion, shielding shades: the interrupt that cut this attack's damage.
                    if (kv.Key == target && result?.Roll != null && !fromMiss && ReferenceEquals(steps, _hitSteps))
                    {
                        if (_noDamage) amount = 0;
                        else if (_damageCut > 0) amount = Math.Max(0, amount - _damageCut);
                    }
                    if (_power.Id == "tiefling-infernal-wrath" && kv.Key == target && _user.HasFeat("fiery-rebuke")) amount += 5;
                    // Evasion and Mettle: no damage from a close or area attack that misses.
                    if (fromMiss && kv.Key == target && (_attackKind == AttackKind.Close || _attackKind == AttackKind.Area) && result?.Roll != null)
                    {
                        bool evaded = (_attackDefense == DefenseKind.AC || _attackDefense == DefenseKind.Reflex) && kv.Key.HasFeat("evasion")
                            || (_attackDefense == DefenseKind.Fortitude || _attackDefense == DefenseKind.Will) && kv.Key.HasFeat("mettle");
                        if (evaded)
                        {
                            Log.Add($"{kv.Key.Id} takes no damage from the miss.");
                            continue;
                        }
                    }
                    // Inescapable Force: full damage against insubstantial creatures, and 1d10 more.
                    bool inescapable = _user.HasFeat("inescapable-force") && _power.HasKeyword("Force") && kv.Key.IsInsubstantial;
                    if (inescapable) amount += _random.NextInclusive(1, 10);
                    var inst = new DamageInstance(amount, kv.Value.types)
                    {
                        IgnoreInsubstantial = inescapable,
                        FromMiss = fromMiss,
                        FireResistReduction = _user.HasFeat("irresistible-flame") ? 20 : 0,
                        ResistReductionTypes = SoulType(),
                        ResistReduction = SoulType() == DamageTypes.None ? 0 : SorcererRules.SoulResistance(_user.Level, _user.HasFeat("improved-dragon-soul") && _user.Has(ClassFeature.DragonMagic)),
                        HalfDamage = kv.Value.half || _halved && kv.Key == target || (_noble != null && kv.Key == target && kv.Key != _noble && kv.Key.IsAllyOf(_noble) && !fromMiss),
                        AttackerWeakened = _user.Conditions.IsWeakened && _power.Attack != null,
                        ExtraVulnerability = _power.Attack != null ? kv.Key.AttackVulnerabilityTo(_user.Id) : 0,
                        Critical = crit && !fromMiss && result?.Roll != null,
                        IgnoreResistance = _user.Has(ClassFeature.ChampionsHammer)
                            && (kv.Key.Keywords.Contains("demon") || kv.Key.Keywords.Contains("elemental")),
                    };
                    bool wasBloodied = kv.Key.HitPoints.IsBloodied;
                    bool wasUp = kv.Key.HitPoints.State == LifeState.Conscious;
                    var dr = kv.Key.TakeDamage(inst);
                    if (kv.Key == target && !wasBloodied && kv.Key.HitPoints.IsBloodied && kv.Key.HitPoints.State == LifeState.Conscious) _bloodiedTarget = true;
                    foreach (var note in kv.Key.DamageNotes) Log.Add(note);
                    kv.Key.DamageNotes.Clear();
                    if (kv.Key == target) result?.Damage.Add(dr);
                    if (kv.Key == target && result != null)
                    {
                        if (!wasBloodied && kv.Key.HitPoints.IsBloodied) result.Bloodied = true;
                        if (wasUp && kv.Key.HitPoints.State != LifeState.Conscious) result.Dropped = true;
                    }
                    Log.Add($"{kv.Key.Id} takes {dr.Final} damage (rolled {dr.Rolled}).");
                    if (critDice > 0 && kv.Key.HitPoints.State != LifeState.Dead)
                    {
                        var part = kv.Key.TakeDamage(new DamageInstance(critDice, magic.Definition.CriticalTypes)
                            { HalfDamage = inst.HalfDamage, AttackerWeakened = inst.AttackerWeakened, Critical = true });
                        result.Damage.Add(part);
                        Log.Add($"{kv.Key.Id} takes {part.Final} extra {magic.Definition.CriticalTypes.ToString().ToLowerInvariant()} damage.");
                    }
                    // Lifedrinker weapon: temporary hit points on dropping an enemy with a melee attack (PHB p. 235).
                    if (magic != null && magic.Definition.KillTemporaryHitPoints > 0 && wasUp && !kv.Key.IsAllyOf(_user)
                        && kv.Key.HitPoints.State != LifeState.Conscious && _attackKind == AttackKind.Melee)
                    {
                        _user.HitPoints.GainTemporary(magic.Definition.KillTemporaryHitPoints);
                        Log.Add($"{_user.Id} gains {magic.Definition.KillTemporaryHitPoints} temporary hit points ({magic.Name}).");
                    }
                    // Extra damage of its own type (infernal anger's fire): a separate part of the hit, so resistance applies to it alone.
                    if (kv.Key == target && result?.Roll != null && !fromMiss && kv.Key.HitPoints.State != LifeState.Dead)
                        foreach (var (extraAmount, extraTypes) in _user.TypedExtraDamage(target))
                        {
                            var part = kv.Key.TakeDamage(new DamageInstance(extraAmount, extraTypes) { HalfDamage = inst.HalfDamage, AttackerWeakened = inst.AttackerWeakened, Critical = inst.Critical });
                            result.Damage.Add(part);
                            Log.Add($"{kv.Key.Id} takes {part.Final} extra {extraTypes.ToString().ToLowerInvariant()} damage (rolled {part.Rolled}).");
                        }
                }
                foreach (var (step, who) in later)
                {
                    if (step.IfBloodiesTarget && !_bloodiedTarget) continue;
                    ApplyOther(step, who, target);
                }
                if (result?.Roll != null && result.Roll.Value.IsHit && !fromMiss && ReferenceEquals(steps, _hitSteps) && magic?.Definition.OnHit != null)
                    OfferItemPower(magic, target);
            }

            /// <summary>"Power (Daily): Free Action. Use this power when you hit with the weapon" (PHB pp. 234–237).</summary>
            private void OfferItemPower(MagicItem item, Combatant target)
            {
                if (target == null || target.HitPoints.State == LifeState.Dead || !_user.Powers.IsRegistered(item.OnHitId)
                    || !_user.Powers.IsAvailable(item.OnHitId))
                    return;
                if (!_choices.UseFeature(_user, $"Use {item.Name}'s daily power on {target.Id}?")) return;
                _user.Powers.TryUse(item.OnHitId);
                Log.Add($"{_user.Id} uses the daily power of {item.Name}.");
                var onHit = item.Definition.OnHit;
                var targets = new List<Combatant> { target };
                if (onHit.SplashWithin > 0 && _grid.IsPlaced(target))
                    targets.AddRange(_grid.Combatants.Where(c => c != target && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                                                                  && _grid.IsPlaced(c)
                                                                  && Targeting.Range(_grid, _grid.SpaceOf(target), _grid.SpaceOf(c)) <= onHit.SplashWithin).ToList());
                foreach (var t in targets) Apply(onHit.Steps, t, crit: false, fromMiss: false);
            }

            /// <summary>This attack's damage took its target from not bloodied to bloodied (MV Troll's claw).</summary>
            private bool _bloodiedTarget;

            private void Collect(List<EffectStep> steps, Combatant target, bool crit, bool fromMiss,
                Dictionary<Combatant, (int, DamageTypes, bool)> damage, List<(EffectStep, Combatant)> later)
            {
                foreach (var step in steps)
                {
                    switch (step.Kind)
                    {
                        case StepKind.Damage:
                            if (step.Applies == StepTarget.CreaturesAdjacentToTarget || step.Applies == StepTarget.EnemiesAdjacentToTarget)
                            {
                                foreach (var near in Recipients(step, target)) AddDamage(damage, near, RollDamage(step, crit), TypesOf(step), half: false);
                                break;
                            }
                            var who = Recipient(step, target);
                            if (who == null) break;
                            AddDamage(damage, who, RollDamage(step, crit), TypesOf(step), half: false);
                            break;
                        case StepKind.HalfDamage:
                            if (target == null) break;
                            foreach (var hit in DamageSteps(_hitSteps ?? _power.Hit, target))
                                AddDamage(damage, target, RollDamage(hit, false), TypesOf(hit), half: true);
                            break;
                        case StepKind.AttackInterrupt:
                            break; // read by the attack code that offered the interrupt
                        case StepKind.DefenseModifier when step.ThisAttackOnly:
                            break;
                        case StepKind.RollTable:
                        {
                            int r = _random.NextInclusive(1, step.Die);
                            var entry = step.Entries.First(e => r >= e.Min && r <= e.Max);
                            Log.Add($"{_power.Name}: rolled {r} on a d{step.Die}" + (entry.Name != null ? $" ({entry.Name})." : "."));
                            Collect(entry.Steps, target, crit, fromMiss, damage, later);
                            break;
                        }
                        case StepKind.Conditional:
                            Collect(Holds(step, target) ? step.Steps : step.Otherwise, target, crit, fromMiss, damage, later);
                            break;
                        case StepKind.SecondaryAttack:
                        case StepKind.SwapWithAlly:
                        case StepKind.SwapWithTarget:
                        case StepKind.AllyBasicAttack:
                        case StepKind.BasicAttack:
                            later.Add((step, target));
                            break;
                        default:
                            var effective = WithRider(step);
                            foreach (var r in Recipients(effective, target)) later.Add((effective, r));
                            break;
                    }
                }
            }

            /// <summary>The Hit line's damage to the target, following its conditions ("half damage per attack").</summary>
            private IEnumerable<EffectStep> DamageSteps(List<EffectStep> steps, Combatant target)
            {
                foreach (var s in steps)
                    if (s.Kind == StepKind.Damage && s.Applies == StepTarget.Target) yield return s;
                    else if (s.Kind == StepKind.Conditional)
                        foreach (var x in DamageSteps(Holds(s, target) ? s.Steps : s.Otherwise, target)) yield return x;
            }

            private static void AddDamage(Dictionary<Combatant, (int amount, DamageTypes types, bool half)> damage,
                Combatant who, int amount, DamageTypes types, bool half)
            {
                damage.TryGetValue(who, out var cur);
                damage[who] = (cur.amount + amount, cur.types | types, cur.half || half);
            }

            private Combatant Recipient(EffectStep step, Combatant target)
            {
                switch (step.Applies)
                {
                    case StepTarget.User: return _user;
                    case StepTarget.TriggerSubject: return _options?.TriggerSubject;
                    case StepTarget.OneEnemyWithinOfTarget:
                    case StepTarget.OneAllyInArea:
                        return Recipients(step, target).FirstOrDefault();
                    case StepTarget.AdjacentEnemyOtherThanTarget:
                    {
                        var userSpace = _grid.SpaceOf(_user);
                        var candidates = _grid.Combatants
                            .Where(c => c != _user && c != target && !c.IsAllyOf(_user)
                                        && c.HitPoints.State != LifeState.Dead
                                        && GridGeometry.Adjacent(userSpace, _grid.SpaceOf(c)))
                            .ToList();
                        return candidates.Count == 0 ? null : _choices?.ChooseCreature(_user, candidates);
                    }
                    default: return target;
                }
            }

            private bool Holds(EffectStep step, Combatant target)
            {
                switch (step.When.Value)
                {
                    case StepCondition.WieldingTwoHandedWeapon:
                        return _user.WieldingTwoHanded;
                    case StepCondition.TargetAtMostOneSizeLarger:
                        return target != null && target.Size.Category() <= _user.Size.Category() + 1;
                    case StepCondition.TargetMarkedByUser:
                        return target != null && target.MarkedBy == _user.Id;
                    case StepCondition.BothAttacksHit:
                        return _attackIndex == 1 && _firstAttackHit; // checked within the second attack's Hit line
                    case StepCondition.BothAttacksHitSameTarget:
                        return _attackIndex == 1 && _firstAttackHit && _firstAttackTarget == target;
                    case StepCondition.UserHasCombatAdvantage:
                        return target != null && _combatAdvantage; // set for the attack roll against this target
                    case StepCondition.UserHiddenFromTarget:
                        return target != null && Stealth.IsHiddenFrom(_user, target);
                    case StepCondition.UserCharged:
                        return _options != null && _options.Charge;
                    case StepCondition.TargetGrabbed:
                        return target != null && target.Conditions.Has(Condition.Grabbed);
                    case StepCondition.TargetAdjacentToTwoUserAllies:
                    {
                        if (target == null || !_grid.IsPlaced(target)) return false;
                        var space = _grid.SpaceOf(target);
                        return _grid.Combatants.Count(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                                                           && _grid.IsPlaced(c) && GridGeometry.Adjacent(space, _grid.SpaceOf(c))) >= 2;
                    }
                    case StepCondition.UserHasFewerThanTwoGrabbed:
                        return _grid.Combatants.Count(c => Grabs.GrabsOn(c).Any(e => e.SourceId == _user.Id)) < 2;
                    case StepCondition.UserHasNoCreatureGrabbed:
                        return !Grabs.HasGrabbed(_grid, _user);
                    case StepCondition.TargetProne:
                        return target != null && target.Conditions.Has(Condition.Prone);
                    case StepCondition.TargetDropped:
                        return target != null && target.HitPoints.State != LifeState.Conscious;
                    case StepCondition.FirstAttack:
                        return _attackIndex == 0;
                    case StepCondition.UserHasRiderFeature:
                        return step.Rider != null && _user.Has(step.Rider.Feature);
                    case StepCondition.AttackRollEven:
                    case StepCondition.AttackRollOdd:
                    {
                        var roll = _outcome?.Targets.FirstOrDefault(t => t.Target == target)?.Roll;
                        if (roll == null) return false;
                        return (roll.Value.Natural % 2 == 0) == (step.When.Value == StepCondition.AttackRollEven);
                    }
                    case StepCondition.ThirdAttack:
                        return _attackIndex == 2;
                    case StepCondition.SecondAttack:
                        return _attackIndex == 1;
                    case StepCondition.AnyTargetHit:
                        return _outcome.Targets.Any(t => t.Hit);
                    case StepCondition.TargetHasNoAdjacentEnemy:
                        return target != null && NoEnemyNextTo(target);
                    case StepCondition.UserRaging:
                        return PrimalFeatures.Raging(_user);
                    case StepCondition.NoTargetHit:
                        return !_outcome.Targets.Any(t => t.Hit);
                    case StepCondition.TargetHasKeyword:
                        return target != null && step.Keywords != null && step.Keywords.Any(k => target.Keywords.Contains(k));
                    case StepCondition.NoDailyLeft:
                        return !_user.PowerDefinitions.Any(p => p.Id != _power.Id && p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Daily
                            && _user.Powers.IsRegistered(p.Id) && _user.Powers.IsAvailable(p.Id));
                    case StepCondition.TargetHasCritted:
                        return target != null && _grid.HasCritted.Contains(target.Id);
                    case StepCondition.TargetNotActed:
                        return target != null && !target.HasActed;
                    case StepCondition.TargetBloodied:
                        return target != null && target.HitPoints.IsBloodied;
                    case StepCondition.TwoDefensesHit:
                        return _defensesBeaten >= 2;
                    case StepCondition.ThreeDefensesHit:
                        return _defensesBeaten >= 3;
                    case StepCondition.TargetNotLargerThanUser:
                        return target != null && target.Size.Category() <= _user.Size.Category();
                    case StepCondition.UserUsingShield:
                        return _user.Shield != null;
                    case StepCondition.UserBloodied:
                        return _user.HitPoints.IsBloodied;
                    case StepCondition.WieldingWeaponGroup:
                        return WeaponInGroups(_weapon, step.Groups);
                    case StepCondition.UserWithinOfAlly:
                        return _grid.IsPlaced(_user) && _grid.Combatants.Any(c => c != _user && c.IsAllyOf(_user)
                            && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                            && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= step.Within);
                    case StepCondition.AtLeastThreeAlliesWithin:
                        return _grid.IsPlaced(_user) && _grid.Combatants.Count(c => c != _user && c.IsAllyOf(_user)
                            && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                            && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= step.Within) >= 3;
                    case StepCondition.OnlyOneTarget:
                        return TargetsChosen == 1;
                    case StepCondition.BloodiedAllyNextToTarget:
                        return target != null && BloodiedAllyNextTo(target);
                    default:
                        return false;
                }
            }

            /// <summary>
            /// Orb of imposition (wizard_part1of2.md "Arcane Implement Mastery"): once per encounter, a free action on your
            /// turn, a creature under a save-ends effect of your wizard power takes −Wisdom to its next save against it.
            /// Offered when the effect starts. The extended-duration option isn't offered yet.
            /// </summary>
            private void OfferOrb(Effect effect, Combatant who)
            {
                int wis = _user.AbilityModifier(Ability.Wisdom);
                if (effect.Duration != DurationKind.SaveEnds || _power.Owner != "wizard" || wis <= 0 || _turnId != _user.Id
                    || who.IsAllyOf(_user) || !ClassFeatures.CanUseMastery(_user, ClassFeature.OrbOfImposition)) return;
                if (_choices == null || !_choices.UseFeature(_user, $"Orb of imposition: {who.Id} takes −{wis} to its next saving throw against {effect.Name} (once per encounter)?")) return;
                _user.Feature.ImplementMasteryUsed = true;
                effect.NextSaveModifier -= wis;
                Log.Add($"{_user.Id} uses the orb of imposition: −{wis} to {who.Id}'s next saving throw.");
            }

            private IPowerChoices ChoicesOf(Combatant c) =>
                _options?.ChoicesFor != null ? _options.ChoicesFor(c) : c.IsAllyOf(_user) ? _choices : null;

            /// <summary>The step with its class-feature rider's numbers, when the user has that feature.</summary>
            private EffectStep WithRider(EffectStep step)
            {
                var rider = step.Rider;
                if (rider == null || !_user.Has(rider.Feature) || rider.ExtraAbility != null) return step;
                var s = step.Copy();
                switch (s.Kind)
                {
                    case StepKind.Push:
                    case StepKind.Pull:
                    case StepKind.Slide:
                    case StepKind.TeleportTarget:
                        s.Distance = rider.Amount;
                        s.DistanceAbility = rider.Ability;
                        break;
                    case StepKind.Teleport:
                        s.Distance = rider.Amount + (rider.Ability != null ? _user.AbilityModifier(rider.Ability.Value) : 0);
                        break;
                    case StepKind.Shift when s.Applies == StepTarget.OneAlly:
                        s.Count = Math.Max(1, rider.Ability != null ? _user.AbilityModifier(rider.Ability.Value) : 1); // "the number of allies who can shift"
                        break;
                    case StepKind.Shift:
                        s.Distance = Math.Max(0, rider.Amount + (rider.Ability != null ? _user.AbilityModifier(rider.Ability.Value) : 0));
                        break;
                    default:
                        s.Amount = rider.Amount;
                        s.Ability = rider.Ability;
                        s.Penalty = rider.Penalty;
                        break;
                }
                return s;
            }

            private DamageTypes TypesOf(EffectStep step) =>
                step.ChosenType && _user.PowerChoices.TryGetValue(_power.Id, out var ch) && ch.DamageType != null
                    ? ch.DamageType.Value : step.Types;

            /// <summary>"X or Y modifier" in damage: the ability the attack used if it's one of them, else the better.</summary>
            private int StepAbilityModifier(EffectStep step)
            {
                if (step.Ability != null) return _user.AbilityModifier(step.Ability.Value);
                if (step.AbilityOptions.Count == 0) return 0;
                var used = AttackAbility(_user, _power);
                var a = used != null && step.AbilityOptions.Contains(used.Value)
                    ? used.Value : step.AbilityOptions.OrderByDescending(_user.AbilityModifier).First();
                return _user.AbilityModifier(a);
            }

            private int RollDamage(EffectStep step, bool crit)
            {
                int total = step.Flat;
                if (step == _power.Hit.Concat(_power.Effect).FirstOrDefault(s => s.Kind == StepKind.Damage))
                    foreach (var sc in _power.Scaling.Where(s => s.Flat != 0 && _user.Level >= s.Level).OrderBy(s => s.Level))
                        total = sc.Flat;
                string dice = step.Dice;
                if (!string.IsNullOrEmpty(dice) && step == _power.Hit.Concat(_power.Effect).FirstOrDefault(s => s.Kind == StepKind.Damage && s.Dice != null))
                    foreach (var sc in _power.Scaling.Where(s => s.Dice != null && _user.Level >= s.Level).OrderBy(s => s.Level))
                        dice = sc.Dice;
                // Empowered Dragon Breath: d10s instead of d6s.
                if (dice != null && _power.Id == "dragonborn-dragon-breath" && _user.HasFeat("empowered-dragon-breath")) dice = dice.Replace("d6", "d10");
                if (!string.IsNullOrEmpty(dice))
                {
                    var e = DiceExpression.Parse(dice);
                    total += crit ? e.Maximum : e.Roll(_random).Total;
                }
                int weaponDice = step.WeaponDice;
                var firstDamage = _power.Hit.FirstOrDefault(s => s.Kind == StepKind.Damage);
                if (weaponDice > 0 && step == firstDamage)
                    foreach (var sc in _power.Scaling.Where(s => s.WeaponDice > 0 && _user.Level >= s.Level).OrderBy(s => s.Level))
                        weaponDice = sc.WeaponDice;
                if (step.PerAllyWithin > 0 && _grid.IsPlaced(_user))
                {
                    var here = _grid.SpaceOf(_user);
                    weaponDice += _grid.Combatants.Count(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State == LifeState.Conscious
                        && _grid.IsPlaced(c) && Targeting.Range(_grid, here, _grid.SpaceOf(c)) <= step.PerAllyWithin);
                    if (step.MaxWeaponDice > 0) weaponDice = Math.Min(weaponDice, step.MaxWeaponDice);
                }
                if (weaponDice > 0)
                {
                    var weapon = _weapon ?? _user.MainWeapon;
                    var w = DiceExpression.Parse(ClassFeatures.WeaponDamage(_user, weapon));
                    int rolled = 0;
                    for (int i = 0; i < weaponDice; i++) rolled += crit ? w.Maximum : w.Roll(_random).Total;
                    // Pray for more: "reroll your damage. You must use the result of the second roll."
                    var again = crit || rolled >= weaponDice * (w.Maximum + 1) / 2 ? null
                        : _user.PowerDefinitions.FirstOrDefault(p => p.Trigger == TriggerKind.OwnDamageDisliked && _user.Powers.IsAvailable(p.Id));
                    if (again != null && ChoicesOf(_user) is IPowerChoices mine && mine.UseFeature(_user, $"{again.Name}: reroll the weapon damage of {rolled}?"))
                    {
                        _user.Powers.TryUse(again.Id);
                        rolled = 0;
                        for (int i = 0; i < weaponDice; i++) rolled += w.Roll(_random).Total;
                        Log.Add($"{_user.Id} rerolls the damage: {rolled}.");
                    }
                    total += rolled;
                    if (weapon != null && weapon == _user.MainWeapon && weapon.HasProperty("Versatile") && _user.WieldingTwoHanded
                        && _user.Size != CreatureSize.Small)
                        total += 1;
                }
                if (_options != null && _options.Charge) total += _user.Effects.Select(e => e.ChargeDamage).DefaultIfEmpty(0).Max();
                if (step.WeaponDice > 0 && _power.Owner == "fighter" && _power.HasKeyword("Weapon") && _power.Usage != PowerUsage.Daily
                    && _weapon != null && _user.Effects.Any(e => e.ExtraWeaponDie))
                {
                    var die = DiceExpression.Parse(ClassFeatures.WeaponDamage(_user, _weapon));
                    total += crit ? die.Maximum : die.Roll(_random).Total;
                }
                if (_ranged && step.RangedAbility != null)
                {
                    int mod = _user.AbilityModifier(step.RangedAbility.Value);
                    total += step.HalfAbility ? RulesMath.FloorDiv(mod, 2) : mod;
                }
                else if (HeavyThrownBasic(_power, _weapon, _ranged) && step.Ability != null)
                {
                    int mod = _user.AbilityModifier(Ability.Strength);
                    total += step.HalfAbility ? RulesMath.FloorDiv(mod, 2) : mod;
                }
                else if (step.Ability != null || step.AbilityOptions.Count > 0)
                {
                    int mod = StepAbilityModifier(step);
                    total += step.HalfAbility ? RulesMath.FloorDiv(mod, 2) : mod;
                }
                if (step.ExtraAbility != null) total += _user.AbilityModifier(step.ExtraAbility.Value);
                if (step.Rider?.ExtraAbility != null && _user.Has(step.Rider.Feature)) total += _user.AbilityModifier(step.Rider.ExtraAbility.Value);
                total += step.PerSquareShifted * _user.SquaresShiftedThisTurn;
                return Math.Max(0, total);
            }

            /// <summary>
            /// "d20 9 + 4 − 2 (cover) = 11 vs 15: Hit". A monster's defense is never shown: the players learn it only from
            /// hits and misses (Brief 10 F8; 01 "Informing Players (DMG pp. 26–27)"). A hero's defense is shown.
            /// </summary>
            private static string RollText(AttackRollResult roll, List<(int Value, string Why)> parts, Combatant target)
            {
                var sb = new System.Text.StringBuilder($"d20 {roll.Natural}");
                foreach (var (v, why) in parts)
                {
                    if (v == 0 && why != null) continue;
                    sb.Append(v >= 0 ? " + " : " − ").Append(Math.Abs(v));
                    if (why != null) sb.Append(" (").Append(why).Append(")");
                }
                sb.Append(" = ").Append(roll.Total);
                if (target.HitPoints.IsAdventurer) sb.Append(" vs ").Append(roll.Defense);
                sb.Append(": ").Append(roll.Outcome == AttackOutcome.CriticalHit ? "critical hit" : roll.Outcome == AttackOutcome.Hit ? "hit" : "miss");
                if (roll.Natural == 20 && roll.IsHit) sb.Append(" (natural 20)");
                if (roll.Natural == 1) sb.Append(" (natural 1)");
                return sb.ToString();
            }

            private string EffectName(string what) => $"{_power.Name} ({what})";

            /// <summary>Healer's Lore (cleric.md PHB p. 62, errata) and beacon of hope's +5, for the user's healing powers.</summary>
            /// <remarks>Healer's Lore applies only when the power lets the creature spend a healing surge (08/2012 errata);
            /// healing that spends no surge, like beacon of hope's 5 hit points, gets only the +5 bonus.</remarks>
            private int HealingExtra(bool spendsSurge)
            {
                if (!_power.HasKeyword("Healing")) return 0;
                int extra = _user.HealingPowerBonus;
                if (spendsSurge && _user.Has(ClassFeature.HealersLore) && _power.Owner == "cleric") extra += _user.AbilityModifier(Ability.Wisdom);
                return extra;
            }

            /// <summary>The creature whose turn ends a timed effect: the target for "until the end of its next turn".</summary>
            private string Holder(EffectStep step, Combatant who) => step.TargetsTurn && who != null ? who.Id : _user.Id;

            private void ApplyOther(EffectStep step, Combatant who, Combatant target)
            {
                switch (step.Kind)
                {
                    case StepKind.OngoingDamage:
                    {
                        int ongoingAmount = (_critical && step.CritAmount > 0 ? step.CritAmount : step.Amount)
                            + (step.Ability != null ? Math.Max(0, _user.AbilityModifier(step.Ability.Value)) : 0);
                        var ongoing = new Effect(EffectName("ongoing"), _user.Id, step.Duration, Holder(step, who)).WithOngoing(ongoingAmount, step.Types);
                        ongoing.NoSaveIfAttacked = step.NoSaveIfAttacked;
                        if (step.AdjacentSavePenalty != null) ongoing.AdjacentSavePenalty = Math.Max(0, _user.AbilityModifier(step.AdjacentSavePenalty.Value));
                        ongoing.StartAuraDice = step.AuraDice;
                        ongoing.StartAuraTypes = step.Types;
                        ongoing.StartAuraWithin = step.Within;
                        if (step.AuraHeals > 0)
                            ongoing.StartAuraHeals = step.AuraHeals + (step.AuraHealAbility != null ? _user.AbilityModifier(step.AuraHealAbility.Value) : 0);
                        if (step.AfterSaveOngoing > 0)
                            ongoing.Aftereffect = new Effect(EffectName("lesser ongoing"), _user.Id, DurationKind.SaveEnds).WithOngoing(step.AfterSaveOngoing, step.Types);
                        who.AddEffect(ongoing, _turnId);
                        Log.Add($"{who.Id} takes ongoing {ongoingAmount} damage ({step.Duration}).");
                        OfferOrb(ongoing, who);
                        break;
                    }
                    case StepKind.Condition:
                    {
                        if (step.HealingPowerBonus > 0 && !_appliedOnce.Add(step)) break; // once per power, not per target
                        // Prone lasts until the creature stands up (02 "Prone"; Brief 04), so it isn't a timed effect.
                        if (step.Conditions.Contains(Condition.Prone))
                        {
                            // Stand Your Ground: "when an attack would knock you prone, you can make a saving throw to avoid falling prone".
                            if (!who.Conditions.Has(Condition.Prone) && !who.IsAllyOf(_user) && RacesInCombat.Has(who, RaceTrait.StandYourGround))
                            {
                                int natural = Dice.RollD20(_random);
                                if (natural + who.SaveBonus >= 10)
                                {
                                    Log.Add($"{who.Id} stands their ground and stays up (save {natural + who.SaveBonus}).");
                                    break;
                                }
                            }
                            bool standing = !who.Conditions.Has(Condition.Prone);
                            who.SetProne(true);
                            Log.Add($"{who.Id} is knocked prone.");
                            if (standing) Trample(who);
                        }
                        // An unconscious creature falls prone if it can (02 §8 "Unconscious").
                        else if (step.Conditions.Contains(Condition.Unconscious) && who.HitPoints.State == LifeState.Conscious)
                            who.SetProne(true);
                        var timed = step.Conditions.Where(c => c != Condition.Prone).ToArray();
                        if (timed.Length == 0 && !step.CombatAdvantageToUser && !step.GrantsCombatAdvantage && step.Amount == 0 && !step.InvisibleToTarget
                            && step.AttackVulnerability == 0 && step.HealingPowerBonus == 0 && step.DefensePenalty == 0) break;
                        var parts = timed.Select(c => c.ToString()).ToList();
                        if (step.CombatAdvantageToUser) parts.Add("combat advantage");
                        if (step.GrantsCombatAdvantage) parts.Add("grants combat advantage");
                        if (step.InvisibleToTarget) parts.Add($"can't see {_user.Id}");
                        if (step.AttackVulnerability > 0) parts.Add($"vulnerable {step.AttackVulnerability} to {_user.Id}'s attacks");
                        if (step.HealingPowerBonus > 0) parts.Add($"healing powers restore +{step.HealingPowerBonus} hit points");
                        if (step.Amount > 0) parts.Add("ongoing");
                        if (step.DefensePenalty != 0) parts.Add($"−{step.DefensePenalty} to {(step.Defense?.ToString() ?? "all defenses")}");
                        var effect = new Effect(EffectName(string.Join(", ", parts)), _user.Id, step.Duration, Holder(step, who)).With(timed);
                        if (step.CombatAdvantageToUser) effect.GrantsCombatAdvantageTo = _user.Id;
                        if (step.CombatAdvantageToSide) effect.GrantsCombatAdvantageToSide = _user.Side;
                        if (step.GrantsCombatAdvantage) effect.GrantsCombatAdvantage = true;
                        effect.NoSaveIfAttacked = step.NoSaveIfAttacked;
                        effect.OwnSavePenalty = step.SavePenalty;
                        if (step.AfterSaveConditions.Count > 0)
                        {
                            effect.Aftereffect = new Effect(EffectName(string.Join(", ", step.AfterSaveConditions)), _user.Id, DurationKind.SaveEnds)
                                .With(step.AfterSaveConditions.ToArray());
                            effect.Aftereffect.OwnSavePenalty = step.SavePenalty;
                        }
                        effect.SustainDamage = step.SustainDamage;
                        effect.EndsOnDamage = step.EndsOnDamage;
                        if (step.UntilUnmarked) effect.EndsWhenNotMarkedBy = _user.Id;
                        // "The target takes 1d10 necrotic damage at the start of each of its turns" while it lasts (wrath of Acamar).
                        effect.StartDamageDice = step.StartDamageDice;
                        if (step.StartDamageDice != null) effect.StartDamageTypes = DamageTypes.Necrotic;
                        if (step.InvisibleToTarget) effect.CannotSeeId = _user.Id;
                        effect.AttackVulnerability = step.AttackVulnerability;
                        effect.HealingPowerBonus = step.HealingPowerBonus;
                        effect.Beneficial = step.HealingPowerBonus > 0;
                        if (step.Amount > 0) effect.WithOngoing(step.Amount + (step.Ability != null ? Math.Max(0, _user.AbilityModifier(step.Ability.Value)) : 0), step.Types);
                        if (step.DefensePenalty != 0)
                        {
                            effect.DefenseModifier = -step.DefensePenalty;
                            effect.DefenseOnly = step.Defense;
                        }
                        // "If the target fails its first saving throw against this power, the target becomes unconscious"
                        // (sleep): a failed-save chain, convention R1 (10_runtime/01_gm_procedure.md §9).
                        if (step.OnFirstFailedSave.Count > 0)
                        {
                            var stage = new FailedSaveStage();
                            stage.Conditions.AddRange(step.OnFirstFailedSave);
                            effect.FailedSaveStages.Add(stage);
                        }
                        who.AddEffect(effect, _turnId);
                        Log.Add($"{who.Id}: {string.Join(", ", parts).ToLowerInvariant()} ({step.Duration}).");
                        OfferOrb(effect, who);
                        break;
                    }
                    case StepKind.AttackModifier:
                    {
                        int v = ModifierAmount(step);
                        if (v == 0) break;
                        who.AddEffect(new Effect(EffectName(v > 0 ? "attack bonus" : "attack"), _user.Id, step.Duration, Holder(step, who))
                        {
                            AttackModifier = v,
                            ModifierType = step.PowerBonus && v > 0 ? BonusType.Power : BonusType.Untyped,
                            AgainstId = step.AgainstTarget ? target?.Id : null,
                            AgainstMinSize = step.MinTargetSize,
                            MeleeOnly = step.MeleeOnly,
                            EndsAfterAttackRoll = step.NextAttackOnly,
                            Beneficial = v > 0,
                        }, _turnId);
                        Log.Add($"{who.Id} {(v > 0 ? "gains" : "takes")} {v:+0;-0} to {(step.NextAttackOnly ? "the next " : "")}{(step.MeleeOnly ? "melee " : "")}attack roll{(step.NextAttackOnly ? "" : "s")}"
                                + (step.AgainstTarget && target != null ? $" against {target.Id}" : "") + $" ({step.Duration}).");
                        break;
                    }
                    case StepKind.DefenseModifier:
                    {
                        int v = ModifierAmount(step);
                        if (v == 0) break;
                        who.AddEffect(new Effect(EffectName(v > 0 ? "defense bonus" : "defenses"), _user.Id, step.Duration, Holder(step, who))
                        {
                            DefenseModifier = v,
                            DefenseOnly = step.Defense,
                            AgainstId = step.AgainstTarget ? target?.Id : step.AgainstUser ? _user.Id : null,
                            ModifierType = step.PowerBonus && v > 0 ? BonusType.Power : BonusType.Untyped,
                            EndsAfterAttack = step.EndsOnAttack,
                            Beneficial = v > 0,
                        }, _turnId);
                        Log.Add($"{who.Id} {(v > 0 ? "gains" : "takes")} {v:+0;-0} to {(step.Defense?.ToString() ?? "all defenses")}"
                                + (step.AgainstTarget && target != null ? $" against {target.Id}'s attacks" : "") + $" ({step.Duration}).");
                        break;
                    }
                    case StepKind.DamageModifier:
                    {
                        int v = ModifierAmount(step);
                        if (v == 0) break;
                        who.AddEffect(new Effect(EffectName("damage bonus"), _user.Id, step.Duration, Holder(step, who))
                        {
                            DamageModifier = v,
                            ExtraDamageTypes = step.Types,
                            ModifierType = step.PowerBonus && v > 0 ? BonusType.Power : BonusType.Untyped,
                            AgainstId = step.AgainstTarget ? target?.Id : null,
                            Beneficial = v > 0,
                        }, _turnId);
                        Log.Add($"{who.Id} gains {v:+0;-0} to damage rolls" + (step.AgainstTarget && target != null ? $" against {target.Id}" : "") + $" ({step.Duration}).");
                        break;
                    }
                    case StepKind.SpendHealingSurge:
                    {
                        if (step.WithoutHealing)
                        {
                            Log.Add(who.HitPoints.SpendSurgeOnly() ? $"{who.Id} spends a healing surge." : $"{who.Id} has no healing surge to spend.");
                            break;
                        }
                        // "Can spend a healing surge": regain the surge value, plus any extra the power adds (02 §11 Healing
                        // Surges). The game spends it only when the creature is missing hit points.
                        if (who.HitPoints.State == LifeState.Dead || who.HitPoints.SurgesRemaining <= 0)
                        {
                            Log.Add($"{who.Id} has no healing surge to spend.");
                            break;
                        }
                        if (who.HitPoints.Current >= who.HitPoints.Maximum)
                        {
                            Log.Add($"{who.Id} is unhurt and keeps the healing surge.");
                            break;
                        }
                        // Healing word and inspiring word add more dice at 6th level and up (their Scaling lines).
                        string surgeDice = step.Dice;
                        if (!_power.Hit.Concat(_power.Effect).Any(s => s.Kind == StepKind.Damage && s.Dice != null))
                            foreach (var sc in _power.Scaling.Where(s => s.Dice != null && _user.Level >= s.Level).OrderBy(s => s.Level))
                                surgeDice = sc.Dice;
                        int extra = string.IsNullOrEmpty(surgeDice) ? 0 : DiceExpression.Parse(surgeDice).Roll(_random).Total;
                        // Healer's Lore: a cleric healing power adds the cleric's Wisdom modifier (cleric.md PHB p. 62, errata).
                        extra += HealingExtra(spendsSurge: true);
                        if (step.Ability != null && !(step.NoBonusToUser && who == _user)) extra += _user.AbilityModifier(step.Ability.Value); // "regains additional hit points equal to your Charisma modifier"
                        int before = who.HitPoints.Current;
                        who.HitPoints.HealWithSurge(extra);
                        Log.Add($"{who.Id} spends a healing surge and regains {who.HitPoints.Current - Math.Max(0, before)} hit points.");
                        break;
                    }
                    case StepKind.ResistDamage:
                        who.AddEffect(new Effect(EffectName($"resist {AmountByLevel(step)} to all damage"), _user.Id, step.Duration, Holder(step, who))
                            { ResistTypes = (DamageTypes)(~0), ResistAmount = AmountByLevel(step), Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} gains resist {AmountByLevel(step)} to all damage ({step.Duration}).");
                        break;
                    case StepKind.DrinkPotion:
                    {
                        // Potion of Healing (HOFL p. 352): spend a surge and regain 10 hit points instead of the surge value.
                        if (_user.Potions < 1 || who.HitPoints.State == LifeState.Dead) break;
                        _user.Potions--;
                        if (!who.HitPoints.SpendSurgeOnly())
                        {
                            Log.Add($"{who.Id} has no healing surge left: the potion does nothing.");
                            break;
                        }
                        int was = Math.Max(0, who.HitPoints.Current);
                        who.Heal(step.Amount);
                        Log.Add($"{who.Id} regains {who.HitPoints.Current - was} hit points from a potion of healing.");
                        break;
                    }
                    case StepKind.HealAsSurge:
                    {
                        if (who.HitPoints.State == LifeState.Dead) break;
                        int before = Math.Max(0, who.HitPoints.Current);
                        // No surge is spent, so Healer's Lore doesn't apply (cleric.md PHB p. 62, errata).
                        int surges = Math.Max(1, step.Amount); // "as if it had spent two healing surges"
                        int bonus = step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0;
                        who.Heal(who.HitPoints.SurgeValue * surges + bonus + HealingExtra(spendsSurge: false));
                        Log.Add($"{who.Id} regains {who.HitPoints.Current - before} hit points.");
                        break;
                    }
                    case StepKind.AttackBonusAgainst:
                        int againstBonus = step.Amount + StepAbilityModifier(step);
                        who.AddEffect(new Effect(EffectName($"+{againstBonus} to attacks against it"), _user.Id, step.Duration, Holder(step, who))
                            { BonusToAttacksAgainst = againstBonus, BonusToAttacksAgainstRangedOnly = step.RangedOnly }, _turnId);
                        Log.Add($"Attack rolls against {who.Id}{(step.RangedOnly ? " (ranged)" : "")} gain +{againstBonus} ({step.Duration}).");
                        break;
                    case StepKind.NoCombatEffect:
                        Log.Add($"{_power.Name} has no effect in a fight.");
                        break;
                    case StepKind.RegainSecondWind:
                        if (who == null || who.HitPoints.State == LifeState.Dead) break;
                        who.SecondWindUsed = false;
                        Log.Add($"{who.Id} regains the use of its second wind.");
                        break;
                    case StepKind.SpeedModifier:
                        if (who == null || step.Amount == 0) break;
                        who.AddEffect(new Effect(EffectName(step.Amount > 0 ? "speed bonus" : "speed penalty"), _user.Id, step.Duration, Holder(step, who))
                            { SpeedModifier = step.Amount, Beneficial = step.Amount > 0 }, _turnId);
                        Log.Add($"{who.Id}'s speed {(step.Amount > 0 ? "increases" : "decreases")} by {Math.Abs(step.Amount)} ({step.Duration}).");
                        break;
                    case StepKind.ShiftBonus:
                        if (who == null || step.Amount <= 0) break;
                        who.AddEffect(new Effect(EffectName("longer shifts"), _user.Id, step.Duration, Holder(step, who)) { ShiftBonus = step.Amount, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} can shift {step.Amount} additional square{(step.Amount == 1 ? "" : "s")} when it shifts ({step.Duration}).");
                        break;
                    case StepKind.IgnoreDifficultTerrain:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("ignores difficult terrain"), _user.Id, step.Duration, Holder(step, who)) { IgnoreDifficultTerrain = true, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id}'s movement is not hindered by difficult terrain ({step.Duration}).");
                        break;
                    case StepKind.FreeMove:
                    {
                        if (who == null || _choices == null || !_grid.IsPlaced(who)) break;
                        int squares = Math.Max(0, step.Distance + (step.DistanceAbility != null ? _user.AbilityModifier(step.DistanceAbility.Value) : 0));
                        if (squares <= 0 || (step.Optional && !_choices.TakeOptional(_user, step))) break;
                        _outcome.AllyMoves.Add(new AllyMoveOrder { Mover = who, Squares = squares, NotAdjacentTo = step.NotAdjacentToTrigger ? _options?.TriggeringCreature : null });
                        break;
                    }
                    case StepKind.LoseHitPointsByLevel:
                    {
                        if (who == null) break;
                        int lost = Math.Max(0, who.Level - StepAbilityModifier(step));
                        var self = who.TakeDamage(new DamageInstance(lost, DamageTypes.None, DamageSource.Other));
                        Log.Add($"{who.Id} takes {self.Final} damage ({_power.Name}).");
                        break;
                    }
                    case StepKind.TargetHitsItself:
                    {
                        var basic = who?.MeleeBasicAttack;
                        if (basic == null || who.HitPoints.State != LifeState.Conscious) break;
                        Log.Add($"{who.Id} hits itself with its {basic.Name.ToLowerInvariant()}.");
                        var own = new Context(_grid, who, basic, _random, _choices, _turnId, _outcome, new ResolveOptions(), ranged: false);
                        own.Apply(basic.Hit, who, crit: false, fromMiss: false);
                        // "If you have combat advantage against the target and your Sneak Attack isn't expended, you can use Sneak Attack."
                        if (_user.Has(ClassFeature.SneakAttack) && !_user.Feature.SneakAttackThisTurn && AttackContext.HasCombatAdvantage(_grid, _user, who, AttackKind.Melee))
                        {
                            _user.Feature.SneakAttackThisTurn = true;
                            int extraDice = DiceExpression.Parse(ClassFeatures.SneakAttackDice(_user)).Roll(_random).Total
                                + (_user.Has(ClassFeature.BrutalScoundrel) ? _user.AbilityModifier(Ability.Strength) : 0);
                            var cut = who.TakeDamage(new DamageInstance(extraDice, DamageTypes.None, DamageSource.Attack));
                            Log.Add($"{who.Id} takes {cut.Final} Sneak Attack damage.");
                        }
                        break;
                    }
                    case StepKind.SlamAdjacent:
                    {
                        if (who == null || !_grid.IsPlaced(who) || who.HitPoints.State == LifeState.Dead) break;
                        var by = _grid.SpaceOf(who);
                        var near = _grid.Combatants.Where(c => c != who && c != _user && !c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                            && _grid.IsPlaced(c) && GridGeometry.Adjacent(by, _grid.SpaceOf(c))).ToList();
                        var into = near.Count == 0 ? null : near.Count == 1 ? near[0] : _choices?.ChooseCreature(_user, near);
                        if (into == null) break;
                        foreach (var hurt in new[] { who, into })
                        {
                            var slam = hurt.TakeDamage(new DamageInstance(step.Amount, DamageTypes.None, DamageSource.Attack));
                            Log.Add($"{hurt.Id} takes {slam.Final} damage ({_power.Name}).");
                        }
                        break;
                    }
                    case StepKind.Jump:
                    {
                        if (who == null || !_grid.IsPlaced(who)) break;
                        // A standing long jump clears result / 10 squares (01 "Athletics": Long jump).
                        int check = Dice.RollD20(_random) + who.Skill("athletics") + step.Amount;
                        Log.Add($"{who.Id} jumps (Athletics {check}).");
                        if (check / 10 > 0) Apply(new List<EffectStep> { new EffectStep { Kind = StepKind.FreeMove, Applies = StepTarget.User, Distance = check / 10 } }, null, crit: false, fromMiss: false);
                        break;
                    }
                    case StepKind.LoseMinorAction:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("disarmed"), _user.Id, DurationKind.UntilRemoved) { LosesMinorAction = true }, _turnId);
                        Log.Add($"{who.Id} drops an item and must spend a minor action to pick it up.");
                        break;
                    case StepKind.BleedsWhenHit:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("bleeds when hit"), _user.Id, step.Duration, Holder(step, who)) { BleedsWhenHit = step.Amount }, _turnId);
                        Log.Add($"Each hit on {who.Id} now also deals ongoing {step.Amount} damage ({step.Duration}).");
                        break;
                    case StepKind.FollowUpBasicAttack:
                        if (who == null || who == _user) break;
                        who.AddEffect(new Effect(EffectName("follow-up attack"), _user.Id, DurationKind.StartOfNextTurn, _user.Id)
                            { FollowUpBasicAttack = true, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} can follow its next standard action with a basic attack.");
                        break;
                    case StepKind.Watch:
                    {
                        if (who == null || step.Watch == null) break;
                        var watch = new Effect(_power.Name, _user.Id, step.Duration, Holder(step, who)) { Watch = step.Watch };
                        if (step.Watch.SecondaryAttack && _power.Secondary?.Attack != null)
                        {
                            watch.HookPower = new PowerDefinition
                            {
                                Id = _power.Id + "-secondary", Name = _power.Name, Owner = _power.Owner, Kind = PowerKind.Attack, Level = _power.Level,
                                Usage = PowerUsage.AtWill, Action = PowerAction.NoAction, Keywords = _power.Keywords.ToList(), Range = _power.Range,
                                Target = new TargetDefinition { Kind = TargetKind.Creature, Count = 1 }, Attack = _power.Secondary.Attack, Source = _power.Source,
                            };
                            watch.HookPower.Hit.AddRange(_power.Secondary.Hit);
                            watch.HookPower.Miss.AddRange(_power.Secondary.Miss);
                        }
                        who.AddEffect(watch, _turnId);
                        Log.Add($"{_user.Id} watches {who.Id} ({_power.Name}, {step.Duration}).");
                        break;
                    }
                    case StepKind.CannotApproach:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName($"can't move nearer to {_user.Id}"), _user.Id, step.Duration, Holder(step, who)) { CannotApproachId = _user.Id }, _turnId);
                        Log.Add($"{who.Id} can't move nearer to {_user.Id} ({step.Duration}).");
                        break;
                    case StepKind.NoDamageToAlly:
                    {
                        if (who == null || !_grid.IsPlaced(_user)) break;
                        var wards = _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                            && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= step.Within).ToList();
                        var ward = wards.Count == 0 ? null : wards.Count == 1 ? wards[0] : _choices?.ChooseCreature(_user, wards) ?? wards[0];
                        if (ward == null) break;
                        who.AddEffect(new Effect(EffectName($"can't hurt {ward.Id}"), _user.Id, step.Duration, Holder(step, who)) { NoDamageToId = ward.Id }, _turnId);
                        Log.Add($"{who.Id} can't hurt {ward.Id} ({step.Duration}).");
                        break;
                    }
                    case StepKind.OpportunityPunish:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("off balance"), _user.Id, step.Duration, Holder(step, who))
                            { OpportunityPunish = Math.Max(1, step.Amount + StepAbilityModifier(step)) }, _turnId);
                        break;
                    case StepKind.AttacksEveryone:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("attacks everyone"), _user.Id, step.Duration, Holder(step, who))
                        {
                            AttacksEveryone = true,
                            EveryoneBonus = step.Rider?.ExtraAbility != null && _user.Has(step.Rider.Feature) ? Math.Max(0, _user.AbilityModifier(step.Rider.ExtraAbility.Value)) : 0,
                        }, _turnId);
                        Log.Add($"{who.Id} makes opportunity attacks against every creature ({step.Duration}).");
                        break;
                    case StepKind.Delusion:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("delusions"), _user.Id, step.Duration, Holder(step, who)) { Delusion = true }, _turnId);
                        Log.Add($"{who.Id} is subjected to delusions ({step.Duration}).");
                        break;
                    case StepKind.OpportunityBackfire:
                        _user.AddEffect(new Effect(EffectName("bloody path"), _user.Id, DurationKind.EndOfTurn, _user.Id) { OpportunityBackfire = true, Beneficial = true }, _turnId);
                        break;
                    case StepKind.RemoteEye:
                        if (who == null) break;
                        _user.AddEffect(new Effect(EffectName($"sees through {who.Id}"), _user.Id, step.Duration, Holder(step, who)) { RemoteEyeId = who.Id, Beneficial = true }, _turnId);
                        Log.Add($"{_user.Id} sees through {who.Id}'s eyes ({step.Duration}).");
                        break;
                    case StepKind.Garrote:
                        if (who == null || who.HitPoints.State == LifeState.Dead) break;
                        Grabs.Grab(_user, who, step.Amount, _turnId);
                        foreach (var grip in Grabs.GrabsOn(who).Where(e => e.SourceId == _user.Id)) grip.GarroteTurns = 0;
                        Log.Add($"{_user.Id} has {who.Id} in a garrote grip.");
                        break;
                    case StepKind.BonusVersus:
                    {
                        int amount = step.Amount + StepAbilityModifier(step);
                        var against = who == _user || who == null ? null : who;
                        _user.AddEffect(new Effect(EffectName($"+{amount} against {against?.Id ?? "enemies"}"), _user.Id, step.Duration, _user.Id)
                            { VersusId = against?.Id, VersusAttack = amount, VersusDamage = step.AlsoDamage ? amount : 0, Beneficial = true }, _turnId);
                        Log.Add($"{_user.Id} gains +{amount} against {against?.Id ?? "enemies"} ({step.Duration}).");
                        break;
                    }
                    case StepKind.RegainPower:
                        if (who != null) RegainExpended(step, who);
                        break;
                    case StepKind.GainActionPoint:
                        if (who == null) break;
                        who.ActionPoints.Count++;
                        Log.Add($"{who.Id} gains an action point.");
                        break;
                    case StepKind.DesignateQuarry:
                        if (who == null) break;
                        _user.Feature.ExtraQuarryId = who.Id;
                        Log.Add($"{who.Id} is designated as {_user.Id}'s quarry.");
                        break;
                    case StepKind.StealthInitiative:
                    {
                        int better = _user.Skill("Stealth") - _user.InitiativeModifier;
                        _outcome.InitiativeBonus += better;
                        Log.Add($"{_user.Id} uses Stealth for initiative ({better:+0;-0}).");
                        break;
                    }
                    case StepKind.EndHindrance:
                        if (who == null) break;
                        foreach (var e in who.Effects.Where(x => x.Conditions.Contains(Condition.Immobilized) || x.Conditions.Contains(Condition.Restrained)
                                     || x.Conditions.Contains(Condition.Slowed)).ToList())
                        {
                            who.RemoveEffect(e);
                            Log.Add($"{e.Name} ends on {who.Id}.");
                        }
                        break;
                    case StepKind.LargerWeaponDie:
                        _user.AddEffect(new Effect(EffectName("larger weapon die"), _user.Id, step.Duration, _user.Id) { WeaponDieSteps = 1, Beneficial = true }, _turnId);
                        break;
                    case StepKind.ShareDamage:
                        if (who == null) break;
                        _user.AddEffect(new Effect(EffectName($"fates entwined with {who.Id}"), _user.Id, step.Duration, _user.Id) { ShareDamageWithId = who.Id, Beneficial = true }, _turnId);
                        break;
                    case StepKind.RerollHits:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("rerolls hits"), _user.Id, step.Duration, Holder(step, who)) { RerollHitsFor = _user.Id }, _turnId);
                        break;
                    case StepKind.ProphecyOfDoom:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("doomed"), _user.Id, step.Duration, Holder(step, who)) { ProphecySide = _user.Side }, _turnId);
                        Log.Add($"The next hit on {who.Id} will be a critical hit.");
                        break;
                    case StepKind.NoCriticals:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("no critical hits"), _user.Id, step.Duration, Holder(step, who)) { NoCriticals = true }, _turnId);
                        break;
                    case StepKind.DelayedSecondary:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("about to burst"), _user.Id, DurationKind.EndOfEncounter, _user.Id) { DelayedAttack = true, HookPower = DelayedPower() }, _turnId);
                        break;
                    case StepKind.HealAllyOnHit:
                        _user.AddEffect(new Effect(EffectName("healing font"), _user.Id, step.Duration, _user.Id) { HealAllyOnHit = true, Beneficial = true }, _turnId);
                        break;
                    case StepKind.MustInclude:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName($"must include {_user.Id}"), _user.Id, step.Duration, Holder(step, who)) { MustIncludeId = _user.Id }, _turnId);
                        Log.Add($"{who.Id} can't attack without including {_user.Id} ({step.Duration}).");
                        break;
                    case StepKind.DoubleChallenge:
                        _user.AddEffect(new Effect(EffectName("challenges two"), _user.Id, step.Duration, _user.Id) { DoubleChallenge = true, Beneficial = true }, _turnId);
                        break;
                    case StepKind.KeepPower:
                        if (_user.Powers.IsRegistered(_power.Id))
                        {
                            _user.Powers.Recharge(_power.Id);
                            Log.Add($"{_power.Name} is not expended.");
                        }
                        break;
                    case StepKind.SaveBonus:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName($"+{step.Amount} to saving throws"), _user.Id, step.Duration, Holder(step, who))
                            { SaveModifier = step.Amount, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} gains +{step.Amount} to saving throws ({step.Duration}).");
                        break;
                    case StepKind.Untargetable:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("out of reach"), _user.Id, step.Duration, Holder(step, who)) { Untargetable = true }, _turnId);
                        Log.Add($"{who.Id} can't be targeted ({step.Duration}).");
                        break;
                    case StepKind.ForbidStandardActions:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("no standard actions"), _user.Id, step.Duration, Holder(step, who)) { NoStandardActions = true }, _turnId);
                        Log.Add($"{who.Id} can't take standard actions ({step.Duration}).");
                        break;
                    case StepKind.AllVulnerability:
                    {
                        if (who == null) break;
                        int vulnerable = step.Amount + StepAbilityModifier(step)
                            + (step.Rider?.ExtraAbility != null && _user.Has(step.Rider.Feature) ? _user.AbilityModifier(step.Rider.ExtraAbility.Value) : 0);
                        who.AddEffect(new Effect(EffectName($"vulnerable {vulnerable} to all damage"), _user.Id, step.Duration, Holder(step, who))
                            { AllDamageVulnerability = vulnerable }, _turnId);
                        Log.Add($"{who.Id} gains vulnerability {vulnerable} to all damage ({step.Duration}).");
                        break;
                    }
                    case StepKind.Flight:
                    {
                        if (who == null) break;
                        int fly = step.Amount > 0 ? step.Amount : who.Speed + step.Flat;
                        who.AddEffect(new Effect(EffectName($"fly {fly}"), _user.Id, step.Duration, Holder(step, who)) { FlySpeed = fly, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} gains a fly speed of {fly} ({step.Duration}).");
                        break;
                    }
                    case StepKind.Insubstantial:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("insubstantial"), _user.Id, step.Duration, Holder(step, who)) { Insubstantial = true, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} is insubstantial ({step.Duration}).");
                        break;
                    case StepKind.CriticalRangeOwn:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName($"crits on {step.Amount}-20"), _user.Id, step.Duration, Holder(step, who)) { CritMinOwn = step.Amount, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id}'s attacks are critical hits on {step.Amount}-20 ({step.Duration}).");
                        break;
                    case StepKind.CannotAttack when step.ProtectOneAlly:
                    {
                        if (who == null || !_grid.IsPlaced(_user)) break;
                        var allies = _grid.Combatants.Where(c => (c != _user || step.IncludeUser) && c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c)
                            && (c == _user || Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= step.Within)).ToList();
                        var ally = allies.Count == 0 ? null : allies.Count == 1 ? allies[0] : _choices?.ChooseCreature(_user, allies);
                        if (ally == null) break;
                        who.AddEffect(new Effect(EffectName($"can't attack {ally.Id}"), _user.Id, step.Duration, Holder(step, who)) { CannotAttackId = ally.Id }, _turnId);
                        Log.Add($"{who.Id} cannot attack {ally.Id} ({step.Duration}).");
                        break;
                    }
                    case StepKind.CannotAttack:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName(step.AgainstUser ? $"can't attack {_user.Id}" : "can't attack"), _user.Id, step.Duration, Holder(step, who))
                            { CannotAttack = !step.AgainstUser, CannotAttackId = step.AgainstUser ? _user.Id : null }, _turnId);
                        Log.Add($"{who.Id} cannot attack{(step.AgainstUser ? " " + _user.Id : "")} ({step.Duration}).");
                        break;
                    case StepKind.WeaponBlessing:
                    {
                        if (who == null) break;
                        bool off = who.MainWeapon == null && who.OffHandWeapon != null;
                        var held = who.MainWeapon ?? who.OffHandWeapon;
                        if (held == null)
                        {
                            Log.Add($"{who.Id} holds no weapon.");
                            break;
                        }
                        who.AddEffect(new Effect(EffectName($"{held.Name} blessed"), _user.Id, step.Duration, who.Id)
                        {
                            BlessedWeapon = held, BlessedOffHand = off, BlessingDice = step.Dice, BlessingTypes = step.Types, BlessingAcPenalty = step.Amount, Beneficial = true,
                        }, _turnId);
                        Log.Add($"{who.Id}'s {held.Name} deals an extra {step.Dice} {step.Types.ToString().ToLowerInvariant()} damage and lowers the AC of enemies it hits by {step.Amount} ({step.Duration}).");
                        break;
                    }
                    case StepKind.ShareSpace:
                        if (who != null) _outcome.ShareSpace.Add(who);
                        break;
                    case StepKind.ThrowRider:
                        if (who != null) ThrowRider(who);
                        break;
                    case StepKind.AstralRefuge:
                    {
                        if (who == null || !_grid.IsPlaced(who) || who.HitPoints.State == LifeState.Dead || who.IsInAstralRefuge) break;
                        who.AddEffect(new Effect(EffectName("in the Astral Sea"), _user.Id, DurationKind.EndOfEncounter, who.Id)
                            { AstralTurnsLeft = Math.Max(1, step.Count), AstralOrigin = _grid.PositionOf(who), Beneficial = true }, _turnId);
                        _grid.Remove(who);
                        Log.Add($"{who.Id} is whisked away to the Astral Sea for {Math.Max(1, step.Count)} rounds.");
                        break;
                    }
                    case StepKind.Regeneration:
                    {
                        int regen = step.HighestAbilityScore ? _user.AbilityScores.Values.DefaultIfEmpty(0).Max()
                            : step.Amount + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0);
                        regen += AmountByLevel(step) - step.Amount; // longtooth shifting's "Level 11: Regeneration 4"
                        if (who == null || regen <= 0) break;
                        who.AddEffect(new Effect(EffectName($"regeneration {regen}"), _user.Id, step.Duration, Holder(step, who))
                            { Regeneration = regen, RegenerationWhenBloodied = step.When == StepCondition.UserBloodied, RegenerationUntilHealed = step.UntilNotBloodied, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} gains regeneration {regen}{(step.When == StepCondition.UserBloodied ? " while bloodied" : "")} ({step.Duration}).");
                        break;
                    }
                    case StepKind.SavingThrowAll:
                    {
                        if (who == null) break;
                        var effects = who.Effects.Where(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial).ToList();
                        if (effects.Count == 0) Log.Add($"{who.Id} has nothing to save against.");
                        var asker = ChoicesOf(who) ?? _choices;
                        foreach (var e in effects)
                            TurnBoundaries.MakeSavingThrow(who, e, Dice.RollD20(_random), Log, endOfTurn: false,
                                ask: asker == null ? null : (Func<Combatant, string, bool>)((c, q) => asker.UseFeature(c, q)));
                        break;
                    }
                    case StepKind.AllyCombatAdvantage:
                        if (target == null || who == null) break;
                        target.AddEffect(new Effect(EffectName($"grants combat advantage to {who.Id}"), _user.Id, step.Duration, Holder(step, target))
                            { GrantsCombatAdvantageTo = who.Id }, _turnId);
                        Log.Add($"{who.Id} has combat advantage against {target.Id} ({step.Duration}).");
                        break;
                    case StepKind.SwitchPlaces:
                        SwitchPlaces(target);
                        break;
                    case StepKind.PreventShift:
                        who.AddEffect(new Effect(EffectName("can't shift"), _user.Id, step.Duration, Holder(step, who)) { CannotShift = true }, _turnId);
                        Log.Add($"{who.Id} can't shift ({step.Duration}).");
                        break;
                    case StepKind.SecondaryAttack:
                        SecondaryAttack(target);
                        break;
                    case StepKind.SwapWithAlly:
                        SwapWithAlly();
                        break;
                    case StepKind.SwapWithTarget:
                        SwapWithTarget(target);
                        break;
                    case StepKind.AllyBasicAttack:
                        AllyBasicAttack(step, target);
                        break;
                    case StepKind.TargetBasicAttack:
                        TargetBasicAttack(who);
                        break;
                    case StepKind.Grab:
                        if (who == null || who.HitPoints.State == LifeState.Dead || who == _user) break;
                        var hand = step.ByConjuration ? (_options.Zone ?? Created) : null; // Bigby's icy grasp: "the hand grabs the target"
                        if (step.ByConjuration && hand == null) break;
                        Grabs.Grab(_user, who, step.Amount, _turnId, hand);
                        if (step.Restrains)
                            foreach (var held in Grabs.GrabsOn(who).Where(e => e.SourceId == _user.Id)) held.Conditions.Add(Condition.Restrained);
                        Log.Add($"{(hand != null ? $"{_user.Id}'s {hand.Name}" : _user.Id)} grabs {who.Id}" + (step.Amount > 0 ? $" (escape DC {step.Amount})." : "."));
                        break;
                    case StepKind.EndMarked:
                        if (_user.EndMarkedCondition()) Log.Add($"{_user.Id} is no longer marked.");
                        break;
                    case StepKind.Invisible:
                    {
                        // Invisibility (wizard.md PHB p. 162): every enemy of the target loses sight of it until the effect ends or it attacks.
                        if (who == null || !_grid.IsPlaced(who)) break;
                        foreach (var enemy in _grid.Combatants.Where(c => c != who && !c.IsAllyOf(who) && c.HitPoints.State != LifeState.Dead).ToList())
                            enemy.AddEffect(new Effect(EffectName($"can't see {who.Id}"), _user.Id, step.Duration, _user.Id)
                                { CannotSeeId = who.Id, EndsWhenSeenAttacking = !step.UntilItMoves, EndsWhenSubjectMoves = step.UntilItMoves,
                                  HiddenAttackRolls = who.AttackRollCount }, _turnId);
                        Log.Add($"{who.Id} is invisible ({step.Duration}); it becomes visible if it attacks.");
                        break;
                    }
                    case StepKind.MirrorImage:
                    {
                        if (who == null) break;
                        int images = Math.Max(1, step.Count);
                        who.AddEffect(new Effect(EffectName("mirror image"), _user.Id, step.Duration, Holder(step, who))
                            { DefenseModifier = step.Amount, DefenseOnly = DefenseKind.AC, ModifierType = BonusType.Power, ImagesLeft = images, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} is joined by {images} duplicate images: +{step.Amount} power bonus to AC, less 2 with each image an attack misses.");
                        break;
                    }
                    case StepKind.UnseenBeyond:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("blurred"), _user.Id, step.Duration, Holder(step, who)) { UnseenBeyond = Math.Max(1, step.Distance), Beneficial = true }, _turnId);
                        Log.Add($"Enemies {Math.Max(1, step.Distance)} or more squares from {who.Id} can't see it ({step.Duration}).");
                        break;
                    case StepKind.GainResistance:
                    {
                        if (who == null || step.Options.Count == 0) break;
                        var labels = step.Options.Select(o => o.Types.ToString().ToLowerInvariant()).ToList();
                        int pick = _choices?.ChooseOption(_user, $"{_power.Name}: which damage type does {who.Id} resist?", labels) ?? 0;
                        var type = step.Options[Math.Max(0, Math.Min(step.Options.Count - 1, pick))].Types;
                        int amount = step.Flat > 0 ? step.Flat // a printed number (serene protection's resist 30)
                            : Math.Max(0, step.Amount + (step.HalfLevel ? _user.Level / 2 : _user.Level) + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0));
                        if (amount == 0) break;
                        who.AddEffect(new Effect(EffectName($"resist {type.ToString().ToLowerInvariant()} {amount}"), _user.Id, step.Duration, Holder(step, who))
                            { ResistTypes = type, ResistAmount = amount, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} gains resistance {amount} to {type.ToString().ToLowerInvariant()} damage ({step.Duration}).");
                        break;
                    }
                    case StepKind.StealthCheck:
                    {
                        // Fleeting ghost, shadow stride: a Stealth check without the penalty for the move (01 §3 "Stealth").
                        var everyone = _grid.Combatants.ToList();
                        foreach (var line in step.Stride ? Stealth.Stride(_grid, everyone, _user, _random) : Stealth.Hide(_grid, everyone, _user, 0, _random)) Log.Add(line);
                        break;
                    }
                    case StepKind.ProneIfMovesFar:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("falls prone if it moves far"), _user.Id, step.Duration, Holder(step, who)) { FallsProneIfMovesFar = true }, _turnId);
                        Log.Add($"{who.Id} falls prone if it moves more than half its speed in one action ({step.Duration}).");
                        break;
                    case StepKind.EscapeGrab:
                    {
                        var held = Grabs.GrabsOn(_user).ToList();
                        foreach (var g in held) _user.RemoveEffect(g);
                        Log.Add(held.Count > 0 ? $"{_user.Id} slips free of the grab." : $"{_user.Id} isn't grabbed.");
                        break;
                    }
                    case StepKind.TypeVulnerability:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName($"vulnerable {step.Amount} to {step.Types.ToString().ToLowerInvariant()}"), _user.Id, step.Duration, Holder(step, who))
                            { TypeVulnerability = step.Amount, TypeVulnerabilityTypes = step.Types }, _turnId);
                        Log.Add($"{who.Id} gains vulnerability {step.Amount} to {step.Types.ToString().ToLowerInvariant()} damage ({step.Duration}).");
                        break;
                    case StepKind.CriticalRangeAgainst:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName($"attacks against it crit on {step.Amount}-20"), _user.Id, step.Duration, Holder(step, who)) { CritMinAgainst = step.Amount }, _turnId);
                        Log.Add($"{who.Id}: any attack roll against it can score a critical hit on {step.Amount}-20 ({step.Duration}).");
                        break;
                    case StepKind.NoForcedMovement:
                        if (who == null) break;
                        who.AddEffect(new Effect(EffectName("can't be pulled, pushed or slid"), _user.Id, step.Duration, Holder(step, who))
                            { CannotBeForceMoved = true, Beneficial = who.IsAllyOf(_user) }, _turnId);
                        Log.Add($"{who.Id} can't be pulled, pushed or slid ({step.Duration}).");
                        break;
                    case StepKind.RollTwiceLower:
                    {
                        if (who == null) break;
                        int penalty = step.Penalty && step.Ability != null ? Math.Max(0, _user.AbilityModifier(step.Ability.Value)) : 0;
                        who.AddEffect(new Effect(EffectName("rolls twice"), _user.Id, step.Duration, Holder(step, who)) { RollTwiceLower = true, RollTwicePenalty = penalty }, _turnId);
                        Log.Add($"{who.Id} must roll twice for its next attack and use the lower roll" + (penalty > 0 ? $", each with a -{penalty} penalty." : "."));
                        break;
                    }
                    case StepKind.FateCurse:
                        if (who == null) break;
                        if (who.AddEffect(new Effect(EffectName("curse of five fates"), _user.Id, DurationKind.UntilRemoved)
                        {
                            AttackModifier = -step.Amount, SaveModifier = -step.Amount, AllDamageVulnerability = step.Flat, InstancesLeft = step.Count,
                        }, _turnId))
                            Log.Add($"{who.Id} is subjected to the curse of five fates: -{step.Amount} to attack rolls and saving throws, vulnerable {step.Flat} to all damage, for {step.Count} instances.");
                        break;
                    case StepKind.InvisibleAlliesToTarget:
                    {
                        if (who == null || !_grid.IsPlaced(_user)) break;
                        var seen = _grid.Combatants.Where(c => c.HitPoints.State != LifeState.Dead && _grid.IsPlaced(c) && (c == _user || c.IsAllyOf(_user))
                            && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= Math.Max(1, _power.Range.Distance)).ToList();
                        foreach (var ally in seen)
                            who.AddEffect(new Effect(EffectName($"can't see {ally.Id}"), _user.Id, step.Duration, Holder(step, who)) { CannotSeeId = ally.Id }, _turnId);
                        Log.Add($"{who.Id} can't see {string.Join(", ", seen.Select(a => a.Id))} ({step.Duration}).");
                        break;
                    }
                    case StepKind.TeleportSwap:
                        TeleportSwap(who);
                        break;
                    case StepKind.ShadowForm:
                    {
                        if (_user.Effects.Any(e => e.FlySpeed > 0 && e.Name == "shadow form")) break;
                        _user.AddEffect(new Effect("shadow form", _user.Id, DurationKind.EndOfEncounter)
                            { Insubstantial = true, FlySpeed = Math.Max(1, step.Amount), NoStandardActions = true, Beneficial = true }, _turnId);
                        var revert = ShadowFormRevert();
                        if (_user.PowerDefinitions.All(p => p.Id != revert.Id)) _user.PowerDefinitions.Add(revert);
                        if (!_user.Powers.IsRegistered(revert.Id)) _user.Powers.Register(revert.Id, revert.Usage);
                        Log.Add($"{_user.Id} becomes a swarm of shadows (insubstantial, fly {Math.Max(1, step.Amount)}, no standard actions).");
                        break;
                    }
                    case StepKind.RevertShadowForm:
                        foreach (var e in _user.Effects.Where(e => e.Name == "shadow form").ToList()) _user.RemoveEffect(e);
                        _user.PowerDefinitions.RemoveAll(p => p.Id == "warlock-shadow-form-revert");
                        Log.Add($"{_user.Id} returns to its normal form.");
                        break;
                    case StepKind.AllyMove:
                        if (who != null && who.IsAllyOf(_user) && who.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(who))
                            _outcome.AllyMoves.Add(new AllyMoveOrder { Mover = who });
                        break;
                    case StepKind.AllyMoveAndAttack:
                        foreach (var ally in _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(c)
                                     && Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= step.Within).OrderBy(c => c.Id, StringComparer.Ordinal).ToList())
                            _outcome.AllyMoves.Add(new AllyMoveOrder { Mover = ally, Squares = step.Distance, AttackProne = true });
                        break;
                    case StepKind.ChargeBoost:
                    {
                        if (who == null) break;
                        int extra = Math.Max(0, _user.AbilityModifier(step.Ability ?? Ability.Intelligence));
                        if (extra > 0)
                            who.AddEffect(new Effect(EffectName("charge damage"), _user.Id, DurationKind.EndOfTurn, who.Id) { NextAttackDamage = extra, Beneficial = true }, _turnId);
                        who.AddEffect(new Effect(EffectName("charge push"), _user.Id, DurationKind.EndOfTurn, who.Id)
                            { ChargePush = step.Distance, ChargeShift = step.Amount, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id}'s charge gets +{extra} damage on a hit and pushes the target {step.Distance} squares.");
                        break;
                    }
                    case StepKind.CancelMovement:
                        if (target != null)
                        {
                            _user.AddEffect(new Effect(EffectName($"can cancel {target.Id}'s movement"), _user.Id, DurationKind.EndOfEncounter) { CancelMovesOfId = target.Id, Beneficial = true }, _turnId);
                            Log.Add($"{_user.Id} can cancel {target.Id}'s movement while adjacent to it.");
                        }
                        break;
                    case StepKind.AlliesMayCharge:
                        _user.AddEffect(new Effect(EffectName($"allies within {step.Within} can charge"), _user.Id, DurationKind.EndOfEncounter) { AlliesMayChargeWithin = step.Within, Beneficial = true }, _turnId);
                        Log.Add($"Allies within {step.Within} squares of {_user.Id} can charge a target it charges.");
                        break;
                    case StepKind.InitiativeBonus:
                        _outcome.InitiativeBonus += step.Amount;
                        Log.Add($"{_user.Id} gains +{step.Amount} to its initiative check.");
                        break;
                    case StepKind.AdjacentAllyDefense:
                    {
                        bool shield = _user.Shield != null;
                        int ac = shield && step.ShieldAmount > 0 ? step.ShieldAmount : step.Amount;
                        _user.AddEffect(new Effect(EffectName("allies next to it gain a shield bonus"), _user.Id, step.Duration)
                            { AdjacentAllyAc = ac, AdjacentAllyReflex = shield ? step.ShieldAmount : 0, Beneficial = true }, _turnId);
                        Log.Add($"{_user.Id}: allies adjacent to it gain a +{ac} shield bonus to AC{(shield ? " and Reflex" : "")}.");
                        break;
                    }
                    case StepKind.Bodyguard:
                        if (who == null || who == _user || who.HitPoints.State == LifeState.Dead) break;
                        who.AddEffect(new Effect(_power.Name, _user.Id, step.Duration) { Bodyguard = _user, Beneficial = true }, _turnId);
                        Log.Add($"{_user.Id} takes half of {who.Id}'s damage ({step.Duration}).");
                        break;
                    case StepKind.IgnoreOngoingNearUser:
                        _user.AddEffect(new Effect(EffectName("allies ignore ongoing damage next to it"), _user.Id, DurationKind.EndOfEncounter)
                            { IgnoresOngoingForAdjacentAllies = true, Beneficial = true }, _turnId);
                        Log.Add($"{_user.Id}: allies that start their turns adjacent to it ignore ongoing damage (until the end of the encounter).");
                        break;
                    case StepKind.AllyFreeBasicAttack:
                        _currentTarget = target;
                        FreeBasicAttack(step, who);
                        break;
                    case StepKind.SlideAllyAroundTarget:
                        SlideAllyAround(step, who, target);
                        break;
                    case StepKind.EndCurse:
                        if (who == null) break;
                        foreach (var curse in who.Effects.Where(x => x.Hook == EffectHook.MinorActionPower && x.HookCreatureId == _user.Id).ToList())
                        {
                            who.RemoveEffect(curse);
                            Log.Add($"{curse.Name} ends on {who.Id}.");
                        }
                        break;
                    default:
                        ApplyEpic(step, who, target);
                        break;
                    case StepKind.Primal:
                        ApplyPrimal(step, who);
                        break;
                    case StepKind.Avenger:
                        ApplyAvenger(step, who, target);
                        break;
                    case StepKind.TeleportTarget:
                        TeleportTarget(step, who);
                        break;
                    case StepKind.ForcedBasicAttack:
                        ForcedBasicAttack(who, Math.Max(1, step.Amount));
                        break;
                    case StepKind.DamageIfMoves:
                    {
                        var e = new Effect(EffectName("hurts if it moves"), _user.Id, step.Duration, Holder(step, who))
                        {
                            Hook = EffectHook.DamageIfMoves, HookCreatureId = _user.Id, HookDice = step.Dice, HookFlat = step.Flat, HookTypes = step.Types,
                            DamagePerSquare = step.PerSquare,
                        };
                        who.AddEffect(e, _turnId);
                        Log.Add($"{who.Id} takes {step.Dice}{(step.Flat != 0 ? $" + {step.Flat}" : "")} damage if it moves during its turn ({step.Duration}).");
                        break;
                    }
                    case StepKind.Disease:
                        if (who == null || string.IsNullOrEmpty(step.Disease)) break;
                        if (step.DiseaseDefinition != null && !who.ImmuneKeywords.Contains("disease")) who.DiseaseExposures.Add(step.DiseaseDefinition);
                        if (who.ImmuneKeywords.Contains("disease")) Log.Add($"{who.Id} is immune to disease.");
                        else Log.Add($"{who.Id} is exposed to {step.DiseaseDefinition?.Name ?? step.Disease} (a saving throw at the end of the encounter).");
                        break;
                    case StepKind.RedirectAttack:
                    case StepKind.SurviveOnRoll:
                        break; // carried out when the creature drops to 0 (Combatant.TakeDamage)
                    case StepKind.BasicAttack:
                        UserBasicAttack(step, target);
                        break;
                    case StepKind.SlideAllyAfterHit:
                        who.AddEffect(new Effect(EffectName("slide an ally after a hit"), _user.Id, step.Duration, Holder(step, who))
                            { SlideAllyAfterHit = Math.Max(1, step.Distance), SlideAllyAura = step.Amount, Beneficial = true }, _turnId);
                        Log.Add(step.Amount > 0
                            ? $"Until the end of the encounter, {who.Id} and its allies within {step.Amount} squares slide an adjacent ally after a successful attack."
                            : $"Until the end of the encounter, {who.Id} slides an adjacent ally after a successful attack.");
                        break;
                    case StepKind.AllyNextAttackBonus:
                    {
                        if (target == null) break;
                        int v = Math.Max(0, step.Amount + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0));
                        if (v == 0) break;
                        who.AddEffect(new Effect(EffectName($"+{v} against {target.Id}"), _user.Id, DurationKind.EndOfNextTurn, who.Id)
                        {
                            AttackModifier = v, DamageModifier = v, ModifierType = BonusType.Power, AgainstId = target.Id,
                            EndsAfterAttack = true, Beneficial = true,
                        }, _turnId);
                        Log.Add($"{who.Id} gains +{v} to the attack roll and damage roll of its next attack against {target.Id}.");
                        break;
                    }
                    case StepKind.Hook:
                        AddHook(step, who, target);
                        break;
                    case StepKind.HealingModifier:
                    {
                        if (who.HitPoints.State == LifeState.Dead) break;
                        who.AddEffect(new Effect(EffectName(step.Amount == 0 ? "Can't regain hit points" : "Regains half the hit points"), _user.Id, step.Duration, Holder(step, who))
                            { NoHealing = step.Amount == 0, HalfHealing = step.Amount != 0 }, _turnId);
                        Log.Add(step.Amount == 0 ? $"{who.Id} can't regain hit points." : $"{who.Id} regains only half the normal hit points from healing.");
                        break;
                    }
                    case StepKind.RegainHitPoints:
                    {
                        if (who.HitPoints.State == LifeState.Dead) break;
                        int before = Math.Max(0, who.HitPoints.Current);
                        int healed = step.ToHalfHitPoints ? Math.Max(0, who.HitPoints.Maximum / 2 - before)
                            : step.HalfDamageDealt ? (_applying?.Damage.Sum(d => d.Final) ?? 0) / 2 : step.Amount;
                        who.Heal(healed + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0) + HealingExtra(spendsSurge: false));
                        Log.Add($"{who.Id} regains {who.HitPoints.Current - before} hit points.");
                        break;
                    }
                    case StepKind.Flee:
                    {
                        if (who.HitPoints.State != LifeState.Conscious || !_grid.IsPlaced(who)) break;
                        int extra = Math.Max(0, StepAbilityModifier(step));
                        _outcome.Flees.Add((who, extra));
                        break;
                    }
                    case StepKind.AllyChoice:
                    {
                        // Sacred flame: the ally picks temporary hit points or a saving throw (Brief 08 G8: the ally's
                        // controller decides). Without a save-ends effect, the saving throw would do nothing.
                        var worst = ClassFeatures.WorstSaveEndsEffect(who);
                        var temp = step.Steps.FirstOrDefault(s => s.Kind == StepKind.TemporaryHitPoints);
                        int tempHp = temp == null ? 0 : TemporaryHitPointsOf(temp);
                        bool save = worst != null && ChoicesOf(who) is IPowerChoices chooser
                            && chooser.UseFeature(who, $"{_power.Name}: {who.Id} makes a saving throw against {worst.Name}? (Otherwise {who.Id} gains {tempHp} temporary hit points.)");
                        foreach (var s in save ? step.Otherwise : step.Steps) ApplyOther(s, who, target);
                        break;
                    }
                    case StepKind.NextRollBonus:
                        who.AddEffect(new Effect(EffectName($"+{step.Amount} to the next roll"), _user.Id, step.Duration, Holder(step, who))
                            { NextRollBonus = step.Amount, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id} gains +{step.Amount} to its next attack roll or saving throw.");
                        break;
                    case StepKind.NextAttackDamage:
                    {
                        int extra = step.Amount + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0);
                        who.AddEffect(new Effect(EffectName($"+{extra} damage"), _user.Id, step.Duration, Holder(step, who))
                            { NextAttackDamage = extra, Beneficial = true }, _turnId);
                        Log.Add($"{who.Id}'s next attack this turn deals {extra} extra damage.");
                        break;
                    }
                    case StepKind.SavingThrow:
                    {
                        int bonus = step.Amount + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0);
                        // Turning point's Miss: "a saving throw against one effect that the target caused".
                        var effect = ClassFeatures.WorstSaveEndsEffect(who, step.AgainstTarget && target != null ? target.Id : null);
                        if (effect == null)
                        {
                            Log.Add($"{who.Id} has nothing to save against.");
                            break;
                        }
                        effect.NextSaveModifier += bonus;
                        var asker = ChoicesOf(who) ?? _choices;
                        TurnBoundaries.MakeSavingThrow(who, effect, Dice.RollD20(_random), Log, endOfTurn: false,
                            ask: asker == null ? null : (Func<Combatant, string, bool>)((c, q) => asker.UseFeature(c, q)));
                        break;
                    }
                    case StepKind.DivineChallenge:
                        int challenge = step.Amount;
                        foreach (var sc in _power.Scaling.Where(s => s.Flat != 0 && _user.Level >= s.Level).OrderBy(s => s.Level))
                            challenge = sc.Flat;
                        ClassFeatures.DivineChallenge(_grid, _user, who, challenge + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0), _turnId);
                        Log.Add($"{_user.Id} challenges {who.Id} (Divine Challenge mark).");
                        break;
                    case StepKind.TransferSurge:
                    {
                        // Lay on hands: you spend a surge and regain nothing; the target regains its surge value.
                        if (!_user.HitPoints.SpendSurgeOnly())
                        {
                            Log.Add($"{_user.Id} has no healing surge left.");
                            break;
                        }
                        int before = Math.Max(0, who.HitPoints.Current);
                        // Healing Hands: "regains additional hit points equal to your Charisma modifier" (paladin.md feats, PHB p. 195).
                        who.Heal(who.HitPoints.SurgeValue + (_user.HasFeat("healing-hands") ? Math.Max(0, _user.AbilityModifier(Ability.Charisma)) : 0));
                        Log.Add($"{_user.Id} spends a healing surge; {who.Id} regains {who.HitPoints.Current - before} hit points.");
                        break;
                    }
                    case StepKind.Mark:
                    {
                        var marker = _user;
                        if (step.MarkerIsAlly)
                        {
                            // Misdirected mark: "the target is marked by an ally within 5 squares of you".
                            var allies = _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State == LifeState.Conscious && _grid.IsPlaced(c) && _grid.IsPlaced(_user)
                                && (step.Within <= 0 || Targeting.Range(_grid, _grid.SpaceOf(_user), _grid.SpaceOf(c)) <= step.Within)).ToList();
                            marker = allies.Count == 0 ? null : allies.Count == 1 ? allies[0] : _choices?.ChooseCreature(_user, allies);
                            if (marker == null) break;
                        }
                        who.AddEffect(new Effect(EffectName("mark"), _user.Id, step.Duration, Holder(step, who))
                            { MarkerId = marker.Id }.With(Condition.Marked), _turnId);
                        Log.Add($"{marker.Id} marks {who.Id}.");
                        break;
                    }
                    case StepKind.HitReward:
                    {
                        if (who == null) break;
                        int reward = step.Amount + (step.Ability != null ? Math.Max(0, _user.AbilityModifier(step.Ability.Value)) : 0);
                        who.AddEffect(new Effect(EffectName(step.Count == 1 ? "heals when hit" : "gives temporary hit points when hit"), _user.Id, step.Duration, Holder(step, who))
                            { RewardHeal = step.Count == 1 ? reward : 0, RewardTempHp = step.Count == 1 ? 0 : reward }, _turnId);
                        Log.Add($"Each hit on {who.Id} by {_user.Id} or an ally now {(step.Count == 1 ? "heals" : "gives temporary hit points to")} the attacker by {reward} ({step.Duration}).");
                        break;
                    }
                    case StepKind.TemporaryHitPoints:
                    {
                        int amount = TemporaryHitPointsOf(step, target) + (step.PlusSurgeValue ? who.HitPoints.SurgeValue : 0);
                        who.HitPoints.GainTemporary(amount);
                        if (who != _user) Log.Add($"{who.Id} gains {amount} temporary hit points.");
                        break;
                    }
                    case StepKind.Push:
                    case StepKind.Pull:
                    case StepKind.Slide:
                        ForcedMove(Bloodthirsty(step, who), who);
                        // Come and get it: "If the target is adjacent to you after the pull, it takes 1[W] damage."
                        if (step.Steps.Count > 0 && who != null && who.HitPoints.State != LifeState.Dead && _grid.IsPlaced(who)
                            && GridGeometry.Adjacent(_grid.SpaceOf(_user), _grid.SpaceOf(who)))
                            Apply(step.Steps, who, crit: false, fromMiss: false);
                        break;
                    case StepKind.Shift:
                        Shift(step, target, step.Applies == StepTarget.User || step.Applies == StepTarget.Target ? _user : who);
                        break;
                    case StepKind.Zone:
                        if (_options.Zone == null && Created == null) Conjure(step, step.Zone != null && (step.Zone.OccupiesTarget || step.Zone.Anchor == ZoneAnchor.Target) ? target : null);
                        break;
                    case StepKind.SecondWind:
                        // Dwarven resilience (01a_races.md, HOFL p. 248): the second wind, as a minor action.
                        if (!Encounter.SecondWindAllowed(who))
                        {
                            Log.Add($"{who.Id} can't use its second wind.");
                            break;
                        }
                        int had = Math.Max(0, who.HitPoints.Current);
                        Encounter.ApplySecondWind(who);
                        Log.Add($"{who.Id} uses its second wind: regains {who.HitPoints.Current - had} hit points and gains +2 to all defenses until the start of its next turn.");
                        break;
                    case StepKind.PhalanxShift:
                        Phalanx(step);
                        break;
                    case StepKind.Teleport:
                    {
                        // Fey step (01a_races.md, HOFL p. 254). Ref: 02 §3 "Teleportation".
                        if (!_grid.IsPlaced(who) || _choices == null) break;
                        var dest = _choices.TeleportDestination(who, step.Distance, _power.Name);
                        if (dest == null) break;
                        if (step.AdjacentToSubject && _options?.TriggerSubject != null && _grid.IsPlaced(_options.TriggerSubject)
                            && !GridGeometry.Adjacent(_grid.SpaceOf(_options.TriggerSubject), BattleGrid.SpaceAt(who, dest.Value)))
                        {
                            Log.Add($"{who.Id} must appear next to {_options.TriggerSubject.Id}.");
                            break;
                        }
                        if (Targeting.Range(_grid, _grid.SpaceOf(who), BattleGrid.SpaceAt(who, dest.Value)) > step.Distance
                            || !Teleport.CanTeleport(_grid, who, who, dest.Value, out var why, needSight: !step.NoSight))
                        {
                            Log.Add($"{who.Id} can't teleport there.");
                            break;
                        }
                        var left = _grid.SpaceOf(who);
                        _grid.Place(who, dest.Value);
                        Log.Add($"{who.Id} teleports to ({dest.Value.X},{dest.Value.Y}).");
                        var wake = new List<string>();
                        ParagonFeatures.SlashingWake(_grid, who, left, wake);
                        foreach (var line in wake) Log.Add(line);
                        break;
                    }
                    case StepKind.ChooseOne:
                    {
                        if (step.Options.Count == 0) break;
                        var labels = step.Options.Select(o => DescribeOption(o, who)).ToList();
                        int pick = step.Options.Count == 1 ? 0 : _choices?.ChooseOption(_user, $"{_power.Name} for {who.Id}", labels) ?? 0;
                        pick = Math.Max(0, Math.Min(step.Options.Count - 1, pick));
                        var chosen = step.Options[pick];
                        Log.Add($"{_power.Name}: {labels[pick].ToLowerInvariant()}.");
                        if (chosen.Kind == StepKind.Shift) Shift(chosen, target, who);
                        else ApplyOther(chosen, who, target);
                        break;
                    }
                }
            }

            /// <summary>How a <see cref="StepKind.ChooseOne"/> option reads to the player.</summary>
            private static string DescribeOption(EffectStep o, Combatant who)
            {
                switch (o.Kind)
                {
                    case StepKind.SavingThrow: return $"{who.Id} makes a saving throw";
                    case StepKind.Shift: return $"{who.Id} shifts up to {o.Distance} squares";
                    case StepKind.AttackModifier: return $"{who.Id} gains +{o.Amount} to its next attack roll";
                    default: return o.Kind.ToString();
                }
            }

            /// <summary>
            /// An effect that waits for an event (<see cref="EffectHook"/>). The holder is <paramref name="who"/>; the other
            /// creature is the user when the holder is the target, and the target when the holder is the user.
            /// </summary>
            private void AddHook(EffectStep step, Combatant who, Combatant target)
            {
                var other = who == _user ? target : _user;
                if (other == null && step.Hook != EffectHook.StartsTurnAdjacentDamage) return; // armor of agathys has no other creature
                string what;
                switch (step.Hook)
                {
                    case EffectHook.Riposte: what = $"{who.Id} faces {_user.Id}'s riposte if it attacks {_user.Id}"; break;
                    case EffectHook.DamagedRetaliation: what = $"the first time {who.Id} takes damage, {other.Id} takes damage"; break;
                    case EffectHook.MovesCloserDamage: what = $"{who.Id} takes damage if it moves closer to {other.Id}"; break;
                    case EffectHook.AfterAttackingDamage: what = $"{who.Id} takes damage after a turn in which it attacks"; break;
                    case EffectHook.ProvokesOnShift: what = $"if {who.Id} shifts, an ally of {other.Id} can make an opportunity attack"; break;
                    case EffectHook.NoOpportunityAttackFrom: what = $"leaving {other.Id} doesn't provoke an opportunity attack from it"; break;
                    case EffectHook.PinnedByTwoEnemies: what = $"{who.Id} can't shift while two of {other.Id}'s side are adjacent to it"; break;
                    case EffectHook.SlideOnHit: what = $"each time {who.Id} hits {other.Id}, it slides it {Math.Max(1, step.Distance)} square"; break;
                    case EffectHook.MinorActionSlide: what = $"{other.Id} can slide {who.Id} {Math.Max(1, step.Distance)} square as a minor action once per round, from its next turn"; break;
                    case EffectHook.MinorActionPower: what = $"{other.Id} can use a minor action once per round, from its next turn, for the curse's follow-up on {who.Id}"; break;
                    case EffectHook.DamagedWhenOpportunity: what = $"{who.Id} takes damage whenever it makes an opportunity attack"; break;
                    case EffectHook.DamagedWhenAttacks: what = $"{who.Id} takes damage whenever it attacks"; break;
                    case EffectHook.DamagedWhenAttacksOthers: what = $"{who.Id} takes damage whenever it makes an attack that doesn't include {other.Id}"; break;
                    case EffectHook.DamagedWhenAttacksHookCreature: what = $"each time {who.Id} attacks {other.Id}, it takes damage and {other.Id} can shift 1 square"; break;
                    case EffectHook.SlidesTargetBeforeMeleeAttack: what = $"while adjacent to {other.Id}, {who.Id} slides it {Math.Max(1, step.Distance)} square before each melee attack against it"; break;
                    default: what = step.Hook.ToString(); break;
                }
                var effect = new Effect(_power.Name, _user.Id, step.Duration, Holder(step, who))
                {
                    Hook = step.Hook,
                    HookCreatureId = other?.Id,
                    HookDice = step.WeaponDice > 0 ? string.Join("+", Enumerable.Repeat(ClassFeatures.WeaponDamage(_user, _user.MainWeapon), step.WeaponDice)) : step.Dice,
                    HookNeedsOpportunity = step.RequiresOpportunity,
                    HookOngoing = step.HookOngoing,
                    HookFlat = step.Hook == EffectHook.SlideOnHit || step.Hook == EffectHook.MinorActionSlide || step.Hook == EffectHook.SlidesTargetBeforeMeleeAttack ? Math.Max(1, step.Distance) : step.Flat + StepAbilityModifier(step),
                    HookTypes = TypesOf(step),
                    HookCount = step.Hook == EffectHook.MinorActionSlide || step.Hook == EffectHook.MinorActionPower ? 1 : who.TimesDamaged,
                    MoveDamageDice = step.Hook == EffectHook.MinorActionPower ? step.Dice : null,
                    MoveDamageTypes = step.Hook == EffectHook.MinorActionPower ? TypesOf(step) : DamageTypes.None,
                    Beneficial = who.IsAllyOf(_user),
                };
                if (step.Hook == EffectHook.Riposte)
                    effect.HookPower = new PowerDefinition
                    {
                        Id = _power.Id + "-riposte", Name = _power.Name + " (riposte)", Owner = _power.Owner, Kind = PowerKind.Attack,
                        Usage = PowerUsage.AtWill, Action = PowerAction.ImmediateInterrupt, Keywords = _power.Keywords.ToList(),
                        Range = _power.Range, Requirement = _power.Requirement,
                        Target = new TargetDefinition { Kind = TargetKind.Creature, Count = 1 },
                        // "The attack you make as an immediate interrupt gains a bonus ... equal to your Strength modifier" (dragon tail strike).
                        Attack = new AttackDefinition
                        {
                            Ability = step.Ability, Defense = step.Defense ?? DefenseKind.AC,
                            ConditionalBonus = step.ExtraAbility == null ? null
                                : new ConditionalAttackBonus { Feature = ClassFeature.BrutalScoundrel, Ability = step.ExtraAbility.Value },
                        },
                        Hit = { new EffectStep { Kind = StepKind.Damage, WeaponDice = Math.Max(1, step.WeaponDice), Ability = step.Ability } },
                        Source = _power.Source,
                    };
                if (step.Hook == EffectHook.MinorActionPower)
                {
                    // The follow-up is a power of its own, resolved against the cursed creature as a minor action (once per round).
                    effect.HookPower = new PowerDefinition
                    {
                        Id = _power.Id + "-curse", Name = _power.Name, Owner = _power.Owner, Kind = PowerKind.Attack,
                        Usage = PowerUsage.AtWill, Action = step.StandardAction ? PowerAction.Standard : PowerAction.Minor, Keywords = _power.Keywords.ToList(),
                        Range = _power.Range, Requirement = _power.Requirement,
                        Target = new TargetDefinition { Kind = TargetKind.Creature, Count = 1 },
                        Attack = step.Defense != null ? new AttackDefinition { Ability = step.Ability, Defense = step.Defense.Value } : null,
                        Hit = step.Defense != null ? step.Steps.ToList() : new List<EffectStep>(),
                        Effect = step.Defense != null ? new List<EffectStep>() : step.Steps.ToList(), Miss = step.Otherwise.ToList(),
                        Source = _power.Source,
                    };
                }
                if (step.Hook == EffectHook.DamagedWhenAttacksHookCreature)
                    effect.HookPower = new PowerDefinition
                    {
                        // "You can shift 1 square as an immediate reaction after such an attack": the session offers it.
                        Id = _power.Id + "-shift", Name = _power.Name + " (shift)", Owner = _power.Owner, Kind = PowerKind.Utility,
                        Usage = PowerUsage.AtWill, Action = PowerAction.ImmediateReaction, Keywords = _power.Keywords.ToList(),
                        Range = new RangeDefinition { Kind = RangeKind.Personal }, Target = new TargetDefinition { Kind = TargetKind.Self },
                        Effect = { new EffectStep { Kind = StepKind.Shift, Applies = StepTarget.User, Distance = 1, Optional = true } },
                        Source = _power.Source,
                    };
                // Warding curse, demonic challenge: "until the creature uses this power again" - the earlier curse or mark ends.
                if (step.Hook == EffectHook.DamagedWhenAttacks || step.Hook == EffectHook.DamagedWhenAttacksOthers)
                    foreach (var c in _grid.Combatants)
                        foreach (var old in c.Effects.Where(e => e.Hook == step.Hook && e.SourceId == _user.Id).ToList())
                            c.RemoveEffect(old);
                who.AddEffect(effect, _turnId);
                Log.Add($"{_power.Name}: {what} ({step.Duration}).");
            }

            private int TemporaryHitPointsOf(EffectStep step, Combatant target = null) =>
                step.Amount + (step.Ability != null && (!step.ExtraIfTargetDropped || (target != null && target.HitPoints.State != LifeState.Conscious))
                    ? _user.AbilityModifier(step.Ability.Value) : 0) + (step.HalfLevel ? _user.Level / 2 : 0)
                + (step.ExtraAbility != null ? _user.AbilityModifier(step.ExtraAbility.Value) : 0)
                + (string.IsNullOrEmpty(step.Dice) ? 0 : DiceExpression.Parse(step.Dice).Roll(_random).Total);

            /// <summary>
            /// An ally's shift granted by the power ("an ally adjacent to the target can shift 2 squares"): the ally's controller
            /// picks the squares, or none (Brief 08 G8).
            /// </summary>
            /// <summary>
            /// Phalanx movement (MV p. 157): "The hobgoblin and each ally adjacent to it can shift 1 square as a free action. The
            /// allies must end adjacent to the hobgoblin." The user shifts as it chooses; then each ally that was adjacent and
            /// no longer is shifts back next to it, to the first open square in reading order (the game chooses for them).
            /// </summary>
            private void Phalanx(EffectStep step)
            {
                if (!_grid.IsPlaced(_user)) return;
                var userStart = _grid.SpaceOf(_user);
                var allies = _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State == LifeState.Conscious
                                                         && _grid.IsPlaced(c) && GridGeometry.Adjacent(userStart, _grid.SpaceOf(c))).ToList();
                Shift(step, null, _user);
                var userNow = _grid.SpaceOf(_user);
                foreach (var ally in allies)
                {
                    if (!_grid.IsPlaced(ally) || GridGeometry.Adjacent(userNow, _grid.SpaceOf(ally)) || !ally.CanShift) continue;
                    var from = _grid.PositionOf(ally);
                    GridPos? dest = null;
                    for (int dy = -step.Distance; dy <= step.Distance && dest == null; dy++)
                    for (int dx = -step.Distance; dx <= step.Distance && dest == null; dx++)
                    {
                        var p = from.Offset(dx, dy);
                        if ((dx == 0 && dy == 0) || !GridGeometry.Adjacent(userNow, BattleGrid.SpaceAt(ally, p))) continue;
                        if (Movement.Validate(_grid, ally, new[] { p }, MoveMode.Shift, extraAllowance: step.Distance - 1).Legal) dest = p;
                    }
                    if (dest == null) continue;
                    if (_options.BeforeShift != null && !_options.BeforeShift(ally)) continue;
                    _grid.Place(ally, dest.Value);
                    Log.Add($"{ally.Id} shifts to {dest.Value} ({_power.Name}).");
                    _outcome.Triggers.AddRange(MovementTriggers(_grid, ally, from, new[] { dest.Value }, shifted: true));
                }
            }

            private void AllyShift(EffectStep step, Combatant mover)
            {
                var choices = ChoicesOf(mover) ?? _choices;
                int distance = step.SpeedTimes > 0 ? step.SpeedTimes * mover.Speed
                    : Math.Max(0, step.Distance + (step.DistanceAbility != null ? _user.AbilityModifier(step.DistanceAbility.Value) : 0));
                if (distance <= 0) return;
                var path = choices.ShiftPath(mover, distance) ?? Array.Empty<GridPos>();
                if (path.Count == 0) return;
                if (!mover.CanShift || (_options.BeforeShift != null && !_options.BeforeShift(mover)))
                {
                    Log.Add($"{mover.Id} can't shift.");
                    return;
                }
                var start = _grid.PositionOf(mover);
                var check = Movement.Validate(_grid, mover, path, MoveMode.Shift, extraAllowance: distance - 1);
                if (!check.Legal)
                {
                    Log.Add($"{_power.Name}: {mover.Id}'s shift not made ({check.Reason}).");
                    return;
                }
                _grid.Place(mover, check.End);
                Log.Add($"{mover.Id} shifts to {check.End}.");
                _outcome.Triggers.AddRange(MovementTriggers(_grid, mover, start, path, shifted: true));
            }

            /// <summary>
            /// "One of your allies can take a free action to make a melee basic attack against the target. The ally gains a
            /// bonus to the damage roll equal to your Intelligence modifier" (warlord.md "Commander's Strike"; "Hammer and
            /// Anvil"). The ally must be able to act and reach the target; the user picks it (Brief 08 G8).
            /// </summary>
            /// <summary>
            /// "Make a basic attack against the enemy" (fox's cunning, ranger.md PHB p. 105): a melee basic attack if the
            /// target is in reach, otherwise a ranged basic attack, with the step's ability modifier as a bonus to the roll.
            /// </summary>
            private void UserBasicAttack(EffectStep step, Combatant target)
            {
                if (target == null || target.HitPoints.State == LifeState.Dead || !_grid.IsPlaced(target)) return;
                var named = step.UsePowerId == null ? null : _user.PowerDefinitions.FirstOrDefault(p => p.Id == step.UsePowerId);
                var basic = (step.UsePowerId != null ? new[] { named }
                        : new[] { _user.MeleeBasicAttack, _user.PowerDefinitions.FirstOrDefault(p => p.BasicAttack && p.Range?.AttackKind == AttackKind.Ranged) })
                    .FirstOrDefault(p => p != null && CheckUse(_grid, _user, p, new[] { target }) == null);
                if (basic == null)
                {
                    Log.Add($"{_power.Name}: {_user.Id} can't make a basic attack against {target.Id} from there.");
                    return;
                }
                int bonus = step.Amount + (step.Ability != null ? Math.Max(0, _user.AbilityModifier(step.Ability.Value)) : 0);
                var sub = Resolve(_grid, _user, basic, new[] { target }, _random, _choices, _turnId,
                    new ResolveOptions { AttackBonus = bonus, ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                if (!sub.Used) return;
                sub.Log.Insert(0, $"{_user.Id} makes a {basic.Name.ToLowerInvariant()} (+{bonus} to the attack roll).");
                _outcome.FollowUps.Add(new FollowUpAttack { User = _user, Outcome = sub });
            }

            /// <summary>
            /// "The target can make a basic attack as a free action" (MV Hobgoblin Beast Master's attack command): the ally picks
            /// an enemy its melee basic attack reaches, otherwise one its ranged basic attack reaches.
            /// </summary>
            private void TargetBasicAttack(Combatant ally)
            {
                if (ally == null || ally == _user || !ally.IsAllyOf(_user) || ally.HitPoints.State != LifeState.Conscious || !ally.Conditions.CanTakeActions) return;
                var choices = ChoicesOf(ally) ?? _choices;
                var basics = new[] { ally.MeleeBasicAttack, ally.PowerDefinitions.FirstOrDefault(p => p.BasicAttack && p.Range?.AttackKind == AttackKind.Ranged) }
                    .Where(p => p != null);
                foreach (var basic in basics)
                {
                    var foes = _grid.Combatants.Where(c => !c.IsAllyOf(ally) && c.HitPoints.State != LifeState.Dead && CheckUse(_grid, ally, basic, new[] { c }) == null).ToList();
                    if (foes.Count == 0) continue;
                    var foe = foes.Count == 1 ? foes[0] : choices?.ChooseCreature(ally, foes) ?? foes[0];
                    var sub = Resolve(_grid, ally, basic, new[] { foe }, _random, choices, _turnId,
                        new ResolveOptions { ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                    if (!sub.Used) return;
                    sub.Log.Insert(0, $"{ally.Id} makes a basic attack (free action).");
                    _outcome.FollowUps.Add(new FollowUpAttack { User = ally, Outcome = sub });
                    return;
                }
                Log.Add($"{_power.Name}: {ally.Id} has no enemy to attack.");
            }

            /// <summary>
            /// "You teleport the target to an unoccupied square within 3 squares of you" (summons of khirad, warlock.md PHB p. 135):
            /// the user picks the square (the target must be able to be teleported there; the user needs line of sight to it).
            /// </summary>
            private void TeleportTarget(EffectStep step, Combatant target)
            {
                if (target == null || target.HitPoints.State == LifeState.Dead || !_grid.IsPlaced(target) || !_grid.IsPlaced(_user)) return;
                var here = _grid.PositionOf(target);
                var squares = new List<GridPos>();
                var user = _grid.SpaceOf(_user);
                for (int dy = -step.Distance - 1; dy <= step.Distance + 1; dy++)
                    for (int dx = -step.Distance - 1; dx <= step.Distance + 1; dx++)
                    {
                        var pos = new GridPos(user.X + dx, user.Y + dy);
                        if (pos.Equals(here)) continue;
                        if (Targeting.Range(_grid, user, BattleGrid.SpaceAt(target, pos)) > step.Distance) continue;
                        if (Teleport.CanTeleport(_grid, _user, target, pos, out _)) squares.Add(pos);
                    }
                if (squares.Count == 0) { Log.Add($"{_power.Name}: nowhere to teleport {target.Id}."); return; }
                var dest = _choices?.ChooseSquare(_user, _power, squares, $"Teleport {target.Id} to which square?");
                if (dest == null) return;
                _grid.Place(target, dest.Value);
                Log.Add($"{_user.Id} teleports {target.Id} to ({dest.Value.X},{dest.Value.Y}).");
            }

            /// <summary>
            /// "The target must use a free action to make a melee basic attack against one of its adjacent allies of your choice"
            /// (crown of madness, warlock.md PHB p. 134).
            /// </summary>
            private void ForcedBasicAttack(Combatant target, int attacks = 1)
            {
                if (target == null || target.HitPoints.State != LifeState.Conscious || !_grid.IsPlaced(target)) return;
                var basic = target.MeleeBasicAttack;
                if (basic == null) return;
                var victims = _grid.Combatants.Where(c => c != target && c.IsAllyOf(target) && c.HitPoints.State != LifeState.Dead
                    && CheckUse(_grid, target, basic, new[] { c }) == null && GridGeometry.Adjacent(_grid.SpaceOf(target), _grid.SpaceOf(c))).ToList();
                if (victims.Count == 0) { Log.Add($"{_power.Name}: {target.Id} has no adjacent ally to attack."); return; }
                var victim = victims.Count == 1 ? victims[0] : _choices?.ChooseCreature(_user, victims) ?? victims[0];
                var sub = Resolve(_grid, target, basic, new[] { victim }, _random, ChoicesOf(target) ?? _choices, _turnId,
                    new ResolveOptions { ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                if (!sub.Used) return;
                sub.Log.Insert(0, $"{target.Id} is driven mad and makes a melee basic attack against {victim.Id} (free action).");
                _outcome.FollowUps.Add(new FollowUpAttack { User = target, Outcome = sub });
                // Demonic frenzy: "two basic attacks against a target or targets of the gnoll's choice".
                for (int more = 1; more < attacks; more++)
                {
                    victims = _grid.Combatants.Where(c => c != target && c.IsAllyOf(target) && c.HitPoints.State != LifeState.Dead
                        && CheckUse(_grid, target, basic, new[] { c }) == null && GridGeometry.Adjacent(_grid.SpaceOf(target), _grid.SpaceOf(c))).ToList();
                    if (victims.Count == 0 || target.HitPoints.State != LifeState.Conscious) break;
                    victim = victims.Count == 1 ? victims[0] : _choices?.ChooseCreature(_user, victims) ?? victims[0];
                    sub = Resolve(_grid, target, basic, new[] { victim }, _random, ChoicesOf(target) ?? _choices, _turnId,
                        new ResolveOptions { ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                    if (!sub.Used) break;
                    sub.Log.Insert(0, $"{target.Id} makes another melee basic attack against {victim.Id} (free action).");
                    _outcome.FollowUps.Add(new FollowUpAttack { User = target, Outcome = sub });
                }
            }

            /// <summary>"You and your ally trade spaces" (fey switch, warlock.md PHB p. 134): a teleport, for creatures of one size.</summary>
            private void TeleportSwap(Combatant ally)
            {
                if (ally == null || ally == _user || ally.HitPoints.State == LifeState.Dead || !_grid.IsPlaced(ally) || !_grid.IsPlaced(_user)) return;
                if (ally.Size != _user.Size) { Log.Add($"{_power.Name}: {_user.Id} and {ally.Id} aren't the same size, so they can't trade spaces."); return; }
                var mine = _grid.PositionOf(_user);
                var theirs = _grid.PositionOf(ally);
                _grid.Remove(_user);
                _grid.Place(ally, mine);
                _grid.Place(_user, theirs);
                Log.Add($"{_user.Id} and {ally.Id} trade spaces (teleport).");
            }

            /// <summary>
            /// "An ally within 5 squares of you makes a basic attack with combat advantage as a free action against a target of his
            /// or her choice" (surprise attack, warlord.md PHB p. 148). The step's amount and ability are the Tactical Presence bonus.
            /// </summary>
            private void FreeBasicAttack(EffectStep step, Combatant ally)
            {
                if (ally == null || (ally == _user && step.Applies != StepTarget.UserOrOneAlly) || ally.HitPoints.State != LifeState.Conscious || !ally.Conditions.CanTakeActions) return;
                var choices = ChoicesOf(ally) ?? _choices;
                var basics = new[] { ally.MeleeBasicAttack, ally.PowerDefinitions.FirstOrDefault(p => p.BasicAttack && p.Range?.AttackKind == AttackKind.Ranged) }
                    .Where(p => p != null).ToList();
                if (step.OnlyTheTarget) basics.RemoveAll(b => b != ally.MeleeBasicAttack);
                var foes = _grid.Combatants.Where(c => !c.IsAllyOf(ally) && c.HitPoints.State != LifeState.Dead
                    && (!step.OnlyTheTarget || c == _currentTarget)
                    && basics.Any(b => CheckUse(_grid, ally, b, new[] { c }) == null)).ToList();
                if (foes.Count == 0) { Log.Add($"{_power.Name}: {ally.Id} has no enemy to attack."); return; }
                var foe = foes.Count == 1 ? foes[0] : choices?.ChooseCreature(ally, foes) ?? foes[0];
                var basic = basics.First(b => CheckUse(_grid, ally, b, new[] { foe }) == null);
                int bonus = step.Amount + (step.Ability != null ? Math.Max(0, _user.AbilityModifier(step.Ability.Value)) : 0);
                var advantage = new Effect(EffectName("combat advantage"), _user.Id, DurationKind.UntilRemoved) { GrantsCombatAdvantageTo = ally.Id };
                if (!step.NoCombatAdvantage) foe.AddEffect(advantage, _turnId);
                PowerOutcome sub;
                try
                {
                    sub = Resolve(_grid, ally, basic, new[] { foe }, _random, choices, _turnId,
                        new ResolveOptions { AttackBonus = bonus, ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                }
                finally { foe.RemoveEffect(advantage); }
                if (!sub.Used) return;
                sub.Log.Insert(0, $"{ally.Id} makes a basic attack against {foe.Id}{(step.NoCombatAdvantage ? "" : " with combat advantage")} (free action" + (bonus > 0 ? $", +{bonus} to the attack roll)." : ")."));
                _outcome.FollowUps.Add(new FollowUpAttack { User = ally, Outcome = sub });
            }

            /// <summary>
            /// "You slide one ally adjacent to the target up to 5 squares to another square adjacent to the target. You can slide the
            /// ally through the target's space" (surround foe, warlord.md PHB p. 148). The user picks the square.
            /// </summary>
            private void SlideAllyAround(EffectStep step, Combatant ally, Combatant target)
            {
                if (ally == null || target == null || !_grid.IsPlaced(ally) || !_grid.IsPlaced(target) || !ally.CanBeForceMoved) return;
                var start = _grid.PositionOf(ally);
                var targetSpace = _grid.SpaceOf(target);
                bool Free(GridPos p, bool throughTarget)
                {
                    var space = BattleGrid.SpaceAt(ally, p);
                    if (!_grid.InBounds(space) || _grid.AnyBlocking(space)) return false;
                    var others = _grid.OccupantsOf(space, ally).ToList();
                    return others.Count == 0 || (throughTarget && others.All(o => o == target));
                }
                var seen = new Dictionary<GridPos, int> { [start] = 0 };
                var queue = new Queue<GridPos>();
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    var at = queue.Dequeue();
                    if (seen[at] >= step.Distance) continue;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            var next = at.Offset(dx, dy);
                            if ((dx == 0 && dy == 0) || seen.ContainsKey(next) || !Free(next, throughTarget: true)) continue;
                            seen[next] = seen[at] + 1;
                            queue.Enqueue(next);
                        }
                }
                var squares = seen.Keys.Where(p => !p.Equals(start) && Free(p, throughTarget: false)
                    && GridGeometry.Adjacent(BattleGrid.SpaceAt(ally, p), targetSpace)).ToList();
                if (squares.Count == 0) { Log.Add($"{_power.Name}: nowhere to slide {ally.Id}."); return; }
                var dest = _choices?.ChooseSquare(_user, _power, squares, $"Slide {ally.Id} to which square next to {target.Id}?");
                if (dest == null) return;
                _grid.Place(ally, dest.Value);
                Log.Add($"{_user.Id} slides {ally.Id} to ({dest.Value.X},{dest.Value.Y}).");
            }

            private void AllyBasicAttack(EffectStep step, Combatant target)
            {
                if (target == null || target.HitPoints.State == LifeState.Dead) return;
                var pool = step.Applies == StepTarget.AllyAdjacentToTarget || step.Applies == StepTarget.AllyAdjacentToUserOrTarget
                    ? AlliesAdjacent(step.Applies, target)
                    : _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead).ToList();
                var candidates = pool.Where(c => c.Conditions.CanTakeActions && c.MeleeBasicAttack != null
                    && CheckUse(_grid, c, c.MeleeBasicAttack, new[] { target }) == null).ToList();
                var ally = candidates.Count == 0 ? null : candidates.Count == 1 ? candidates[0] : _choices?.ChooseCreature(_user, candidates);
                if (ally == null)
                {
                    Log.Add($"{_power.Name}: no ally can make a melee basic attack against {target.Id}.");
                    return;
                }
                int bonus = step.Amount + (step.Ability != null ? _user.AbilityModifier(step.Ability.Value) : 0);
                var sub = Resolve(_grid, ally, ally.MeleeBasicAttack, new[] { target }, _random, ChoicesOf(ally) ?? _choices, _turnId,
                    new ResolveOptions { DamageBonus = bonus, ChoicesFor = _options?.ChoicesFor, BeforeShift = _options?.BeforeShift });
                if (!sub.Used) return;
                sub.Log.Insert(0, $"{ally.Id} makes a melee basic attack (free action, +{bonus} damage).");
                _outcome.FollowUps.Add(new FollowUpAttack { User = ally, Outcome = sub });
                if (step.ThenSecondary && sub.Targets.Any(t => t.Hit)) SecondaryAttack(target);
            }

            /// <summary>
            /// Leaf on the wind: "You (only if you are adjacent to the target) or one ally adjacent to the target can take a free
            /// action to swap places with it, sliding it 1 square and shifting 1 square" (warlord.md). Only creatures with same-size spaces swap.
            /// </summary>
            private void SwapWithTarget(Combatant target)
            {
                if (target == null || target.HitPoints.State == LifeState.Dead || !target.CanBeForceMoved) return;
                var them = _grid.SpaceOf(target);
                var candidates = new[] { _user }.Concat(AlliesAdjacent(StepTarget.AllyAdjacentToTarget, target))
                    .Where(c => _grid.SpaceOf(c).Width == them.Width && _grid.SpaceOf(c).Height == them.Height
                                && c.CanShift && c.Conditions.CanTakeActions
                                && GridGeometry.Adjacent(them, _grid.SpaceOf(c))).Distinct().ToList();
                var mover = candidates.Count == 0 ? null : _choices?.ChooseCreature(_user, candidates);
                if (mover == null)
                {
                    Log.Add($"{_power.Name}: nobody swaps places with {target.Id}.");
                    return;
                }
                if (_options.BeforeShift != null && !_options.BeforeShift(mover)) return;
                var from = _grid.PositionOf(mover);
                var to = _grid.PositionOf(target);
                _grid.Remove(mover);
                _grid.Place(target, from);
                _grid.Place(mover, to);
                if (mover == _user) _user.SquaresShiftedThisTurn += 1;
                Log.Add($"{mover.Id} swaps places with {target.Id}.");
                _outcome.Triggers.AddRange(MovementTriggers(_grid, mover, from, new[] { to }, shifted: true));
            }

            /// <summary>Trample the Fallen: a creature the iron vanguard pushes or knocks prone takes Constitution damage.</summary>
            private void Trample(Combatant who)
            {
                if (!_user.Has(ClassFeature.TrampleTheFallen) || who.IsAllyOf(_user) || who.HitPoints.State == LifeState.Dead) return;
                var taken = who.TakeDamage(new DamageInstance(Math.Max(0, _user.AbilityModifier(Ability.Constitution)), DamageTypes.None, DamageSource.Other));
                Log.Add($"Trample the Fallen: {who.Id} takes {taken.Final} damage.");
            }

            private void ForcedMove(EffectStep step, Combatant who)
            {
                if (_choices == null) return;
                var kind = step.Kind == StepKind.Push ? ForcedMoveKind.Push
                    : step.Kind == StepKind.Pull ? ForcedMoveKind.Pull : ForcedMoveKind.Slide;
                var start = _grid.PositionOf(who);
                int distance = step.SpeedTimes > 0 ? step.SpeedTimes * who.Speed
                    : step.Distance + (step.DistanceAbility != null ? _user.AbilityModifier(step.DistanceAbility.Value) : 0);
                // Spear Push: one more square when pushing with a spear or polearm attack.
                if (kind == ForcedMoveKind.Push && _user.HasFeat("spear-push") && _power.HasKeyword("Weapon") && (InWeaponGroup("Spear") || InWeaponGroup("Polearm")))
                    distance++;
                if (who.Has(ClassFeature.BodyControl)) distance--; // "reduce the distance you move by 1 square"
                // Stand Your Ground: "you can move 1 square less than the effect specifies" (01a_races.md "Dwarf"); used against enemies only.
                if (!who.IsAllyOf(_user) && RacesInCombat.Has(who, RaceTrait.StandYourGround)) distance--;
                if (distance < 1) return;
                var path = _choices.ForcedMovePath(_user, who, kind, distance) ?? Array.Empty<GridPos>();
                var check = ForcedMovement.Validate(_grid, who, kind, _grid.SpaceOf(_user), distance, path);
                if (!check.Legal)
                {
                    Log.Add($"{_power.Name}: {kind.ToString().ToLowerInvariant()} not made ({check.Reason}).");
                    return;
                }
                if (step.EndsAdjacentToUser && path.Count == 0 && GridGeometry.Adjacent(_grid.SpaceOf(_user), _grid.SpaceOf(who))) return; // already next to the user
                if (step.EndsAdjacentToUser && (path.Count == 0 || !GridGeometry.Adjacent(_grid.SpaceOf(_user), BattleGrid.SpaceAt(who, path[path.Count - 1]))))
                {
                    Log.Add($"{_power.Name}: {kind.ToString().ToLowerInvariant()} not made (it must end next to {_user.Id}).");
                    return;
                }
                var end = ForcedMovement.Apply(_grid, who, check, path, _random);
                _lastVacated = start;
                if (end != start) Log.Add($"{who.Id} is {(kind == ForcedMoveKind.Push ? "pushed" : kind == ForcedMoveKind.Pull ? "pulled" : "slid")} to {end}.");
                if (end != start && kind == ForcedMoveKind.Push) Trample(who);
            }

            private GridPos? _lastVacated;

            /// <summary>
            /// "Switch places with a willing adjacent ally": the user slides the ally into its space and shifts into the
            /// ally's (02 §3 Forced Movement table, Slide: swapping places; 02b "slide"). The ally's controller agrees by
            /// being picked (Brief 08 G8). Only creatures of the same size swap.
            /// </summary>
            private void SwapWithAlly()
            {
                var me = _grid.SpaceOf(_user);
                var candidates = _grid.Combatants.Where(c => c != _user && c.IsAllyOf(_user) && c.HitPoints.State != LifeState.Dead
                    && c.Size == _user.Size && GridGeometry.Adjacent(me, _grid.SpaceOf(c))).ToList();
                var ally = candidates.Count == 0 ? null : _choices?.ChooseCreature(_user, candidates);
                if (ally == null)
                {
                    Log.Add($"{_power.Name}: no ally to switch places with.");
                    return;
                }
                if (!_user.CanShift || (_options.BeforeShift != null && !_options.BeforeShift(_user)))
                {
                    Log.Add($"{_user.Id} can't shift, so it doesn't switch places.");
                    return;
                }
                var mine = _grid.PositionOf(_user);
                var theirs = _grid.PositionOf(ally);
                _grid.Remove(_user);
                _grid.Place(ally, mine);
                _grid.Place(_user, theirs);
                _user.SquaresShiftedThisTurn += 1;
                Log.Add($"{_user.Id} and {ally.Id} switch places.");
                _outcome.Triggers.AddRange(MovementTriggers(_grid, _user, mine, new[] { theirs }, shifted: true));
            }

            /// <summary>"You switch places with the target": the same swap as with an ally, for a creature of the user's size.</summary>
            private void SwitchPlaces(Combatant other)
            {
                if (other == null || other == _user || other.HitPoints.State == LifeState.Dead || !_grid.IsPlaced(other) || other.Size != _user.Size) return;
                if (!_user.CanShift || (_options.BeforeShift != null && !_options.BeforeShift(_user)))
                {
                    Log.Add($"{_user.Id} can't shift, so it doesn't switch places.");
                    return;
                }
                var mine = _grid.PositionOf(_user);
                var theirs = _grid.PositionOf(other);
                _grid.Remove(_user);
                _grid.Place(other, mine);
                _grid.Place(_user, theirs);
                Log.Add($"{_user.Id} and {other.Id} switch places.");
                _outcome.Triggers.AddRange(MovementTriggers(_grid, _user, mine, new[] { theirs }, shifted: true));
            }

            /// <summary>The power's secondary attack as a burst 5 on a creature, against the user's enemies.</summary>
            private PowerDefinition DelayedPower()
            {
                var s = _power.Secondary;
                var p = new PowerDefinition
                {
                    Id = _power.Id + "-secondary", Name = _power.Name, Owner = _power.Owner, Kind = PowerKind.Attack, Level = _power.Level,
                    Usage = PowerUsage.AtWill, Action = PowerAction.NoAction, Keywords = _power.Keywords.ToList(),
                    Range = new RangeDefinition { Kind = RangeKind.AreaBurst, Distance = 99, Size = 1 },
                    Target = new TargetDefinition { Kind = TargetKind.EachEnemy }, Attack = s.Attack, Source = _power.Source,
                };
                p.Hit.AddRange(s.Hit);
                p.Miss.AddRange(s.Miss);
                return p;
            }

            private void RegainExpended(EffectStep step, Combatant who)
            {
                var spent = who.PowerDefinitions.Where(p => p.Kind == PowerKind.Attack && p.Usage == step.Regain && p.Id != _power.Id
                    && who.Powers.IsRegistered(p.Id) && !who.Powers.IsAvailable(p.Id)).ToList();
                if (spent.Count == 0) return;
                int pick = spent.Count == 1 ? 0 : _choices?.ChooseOption(_user, $"{_power.Name}: regain which power?", spent.Select(p => p.Name).ToList()) ?? 0;
                var power = spent[Math.Max(0, Math.Min(spent.Count - 1, pick))];
                who.Powers.Recharge(power.Id);
                Log.Add($"{who.Id} regains {power.Name}.");
            }

            private void Shift(EffectStep step, Combatant target, Combatant mover)
            {
                if (_choices == null) return;
                if (mover != _user)
                {
                    AllyShift(step, mover);
                    return;
                }
                if (step.OnceInPower && _onceDone.Contains(step)) return;
                if (step.Optional && !_choices.TakeOptional(_user, step)) return;
                IReadOnlyList<GridPos> path;
                int allowance;
                if (step.IntoVacatedSquare)
                {
                    bool none = _lastVacated == null || (target != null && _grid.PositionOf(target) == _lastVacated);
                    if (none && !step.OrAnywhere) return;
                    path = none ? _choices.ShiftPath(_user, 1) ?? Array.Empty<GridPos>() : new[] { _lastVacated.Value };
                    allowance = 1;
                }
                else
                {
                    // "Shift up to twice your speed" (expeditious retreat).
                    allowance = step.SpeedTimes > 0 ? step.SpeedTimes * _user.Speed
                        : Math.Max(0, step.Distance + (step.DistanceAbility != null ? _user.AbilityModifier(step.DistanceAbility.Value) : 0));
                    if (allowance <= 0) return;
                    path = _choices.ShiftPath(_user, allowance) ?? Array.Empty<GridPos>();
                }
                if (path.Count == 0) return;
                if (_options.BeforeShift != null && !_options.BeforeShift(_user))
                {
                    Log.Add($"{_user.Id} can no longer shift.");
                    return;
                }
                var start = _grid.PositionOf(_user);
                var check = Movement.Validate(_grid, _user, path, MoveMode.Shift, extraAllowance: allowance - 1);
                if (!check.Legal)
                {
                    Log.Add($"{_power.Name}: shift not made ({check.Reason}).");
                    return;
                }
                if (step.EndsAdjacentToTarget && target != null && _grid.IsPlaced(target)
                    && !GridGeometry.Adjacent(BattleGrid.SpaceAt(_user, check.End), _grid.SpaceOf(target)))
                {
                    Log.Add($"{_power.Name}: the shift must end next to {target.Id}.");
                    return;
                }
                if (step.OnceInPower) _onceDone.Add(step);
                _grid.Place(_user, check.End);
                _user.SquaresShiftedThisTurn += path.Count;
                Log.Add($"{_user.Id} shifts to {check.End}.");
                _outcome.Triggers.AddRange(MovementTriggers(_grid, _user, start, path, shifted: true));
            }
        }
    }
}
