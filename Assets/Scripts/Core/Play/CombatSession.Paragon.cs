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
    /// Paragon path features that answer what happens in a fight: turns beginning and ending, attacks, creatures dropping.
    /// Ref: 04_character_creation_and_classes/06_paragon_paths_and_epic_destinies/01_paths_martial.md, 02_paths_arcane.md,
    /// 03_paths_divine.md; the feature text of each is in Assets/Content/paragon/phb-paragon-paths.json.
    /// </summary>
    public sealed partial class CombatSession
    {
        private readonly HashSet<string> _beenBloodied = new HashSet<string>();
        private readonly HashSet<string> _fallenSeen = new HashSet<string>();
        private readonly HashSet<string> _onceAnEncounter = new HashSet<string>();
        private readonly Dictionary<string, List<string>> _lifeSparks = new Dictionary<string, List<string>>();

        private IEnumerable<Combatant> Placed(Func<Combatant, bool> which) =>
            Combatants.Where(c => c.HitPoints.State != LifeState.Dead && Grid.IsPlaced(c) && which(c)).ToList();

        private int Squares(Combatant a, Combatant b) => Targeting.Range(Grid, Grid.SpaceOf(a), Grid.SpaceOf(b));

        private void Harm(Combatant who, int amount, DamageTypes types, string why)
        {
            if (amount <= 0) return;
            var taken = who.TakeDamage(new DamageInstance(amount, types, DamageSource.Other));
            Say($"{why}: {who.Id} takes {taken.Final} damage.");
        }

        private static bool Armed(Combatant c) => c.MainWeapon != null && !c.MainWeapon.Ranged && c.Conditions.CanTakeImmediateOrOpportunityActions;

        private void PathTurnStart(Combatant c)
        {
            Grid.CombatRound = Encounter.Round;
            Grid.SurpriseRound = Encounter.InSurpriseRound;

            // Cry Havoc: in the first round, allies who start their turn within 10 squares get +2 to attack rolls.
            if (Encounter.Round <= 1 && Grid.IsPlaced(c)
                && Placed(k => k != c && k.IsAllyOf(c) && IsUp(k) && k.Has(ClassFeature.CryHavoc)).Any(k => Squares(k, c) <= 10))
            {
                c.AddEffect(new Effect("Cry Havoc", c.Id, DurationKind.EndOfTurn, c.Id) { AttackModifier = 2, Beneficial = true }, c.Id);
                Say($"Cry Havoc: {c.Id} gets +2 to attack rolls this turn.");
            }
            // Astral Vibrance: a bloodied enemy within 5 squares at the start of its turn takes Charisma damage.
            if (c.HitPoints.IsBloodied && Grid.IsPlaced(c))
                foreach (var avenger in Placed(a => !a.IsAllyOf(c) && IsUp(a) && a.Has(ClassFeature.AstralVibrance)))
                {
                    if (Squares(avenger, c) > 5) continue;
                    var type = avenger.PathChoices.TryGetValue("energy", out var energy) && Enum.TryParse(energy, true, out DamageTypes t) ? t : DamageTypes.Radiant;
                    Harm(c, avenger.AbilityModifier(Ability.Charisma), type, "Astral Vibrance");
                }
            if (!IsUp(c)) return;
            if (c.Feature.StoredMoveAction && Encounter.Budget != null)
            {
                c.Feature.StoredMoveAction = false;
                Encounter.Budget.AddExtraAction(ActionType.Move);
                Say($"Prophetic Action: {c.Id} has an extra move action.");
            }
            UseLifeSpark(c);
            StormSpell(c);
        }

        /// <summary>Life-stealer: "as a minor action, expend a life spark for a benefit based on that creature's origin".</summary>
        private void UseLifeSpark(Combatant c)
        {
            if (!c.Has(ClassFeature.CollectLifeSpark) || !_lifeSparks.TryGetValue(c.Id, out var sparks) || sparks.Count == 0
                || Encounter.Budget == null || !Encounter.Budget.CanTake(ActionType.Minor)) return;
            var options = new[] { "Keep the life sparks" }.Concat(sparks.Select(o => $"Expend the {o} spark")).ToList();
            int pick = DecisionsFor(c).ChooseOption(c, "Life spark (minor action)", options);
            if (pick <= 0 || pick > sparks.Count || !Encounter.TakeAction(ActionType.Minor)) return;
            string origin = sparks[pick - 1];
            sparks.RemoveAt(pick - 1);
            var effect = new Effect($"{origin} life spark", c.Id, DurationKind.EndOfNextTurn, c.Id) { Beneficial = true };
            switch (origin)
            {
                case "aberrant":
                    effect.DefenseModifier = 2;
                    effect.ModifierType = BonusType.Power;
                    c.AddEffect(effect, c.Id);
                    break;
                case "immortal":
                    effect.ResistAmount = 5;
                    effect.ResistTypes = (DamageTypes)~0;
                    c.AddEffect(effect, c.Id);
                    break;
                case "elemental":
                    c.AddEffect(new Effect("elemental life spark", c.Id, DurationKind.EndOfTurn, c.Id) { NextAttackDamage = 5, Beneficial = true }, c.Id);
                    break;
                case "fey":
                    effect.NextHitDazes = true;
                    c.AddEffect(effect, c.Id);
                    break;
                case "shadow":
                    Unseen(c, "shadow life spark", endsOnAttack: true);
                    break;
                default:
                    c.Heal(c.Level / 2);
                    break;
            }
            Say($"{c.Id} expends the {origin} life spark.");
        }

        /// <summary>Storm Spell: once per day, a Wisdom check says which kind of expended spell comes back.</summary>
        private void StormSpell(Combatant c)
        {
            if (!c.Has(ClassFeature.StormSpell) || _onceAnEncounter.Contains("storm-spell:" + c.Id)) return;
            var spent = c.PowerDefinitions.Where(p => p.Owner == "wizard" && p.Level >= 1 && p.Usage != PowerUsage.AtWill
                && c.Powers.IsRegistered(p.Id) && !c.Powers.IsAvailable(p.Id)).ToList();
            if (!spent.Any(p => p.Usage == PowerUsage.Daily) || !DecisionsFor(c).UseFeature(c, "Storm Spell: regain an expended spell (once per day)?")) return;
            _onceAnEncounter.Add("storm-spell:" + c.Id);
            int check = Dice.RollD20(_random) + c.AbilityModifier(Ability.Wisdom) + c.Level / 2;
            int Rank(PowerDefinition p) => p.Usage == PowerUsage.Daily ? (p.Kind == PowerKind.Attack ? 3 : 2) : (p.Kind == PowerKind.Attack ? 1 : 0);
            int best = check >= 21 ? 3 : check >= 16 ? 2 : check >= 11 ? 1 : 0;
            var back = spent.Where(p => Rank(p) <= best).OrderByDescending(Rank).ThenByDescending(p => p.Level).FirstOrDefault();
            if (back == null) { Say($"Storm Spell: a check of {check} brings nothing back."); return; }
            c.Powers.Recharge(back.Id);
            Say($"Storm Spell: a check of {check} regains {back.Name}.");
        }

        private void PathTurnEnd(Combatant c)
        {
            if (!IsUp(c) || !Grid.IsPlaced(c)) return;
            // Blade Storm and Twin-Blade Storm: adjacent enemies take Dexterity damage at the end of the ranger's turn.
            if ((c.Has(ClassFeature.BladeStorm) || c.Has(ClassFeature.TwinBladeStorm)) && Armed(c))
            {
                bool twin = c.Has(ClassFeature.TwinBladeStorm);
                foreach (var foe in Placed(e => !e.IsAllyOf(c) && GridGeometry.Adjacent(Grid.SpaceOf(e), Grid.SpaceOf(c)))
                             .OrderBy(e => e.HitPoints.Current).ThenBy(e => e.Id, StringComparer.Ordinal).Take(twin ? 2 : 1))
                    Harm(foe, c.AbilityModifier(Ability.Dexterity), twin ? DamageTypes.Lightning : DamageTypes.None, twin ? "Twin-Blade Storm" : "Blade Storm");
            }
        }

        /// <summary>Just Shelter's +1 and Just Spirit's reroll, around the end-of-turn saving throws.</summary>
        private void EndTurnWithJusticiar(Combatant c)
        {
            var near = Grid.IsPlaced(c)
                ? Placed(a => a != c && a.IsAllyOf(c) && IsUp(a) && GridGeometry.Adjacent(Grid.SpaceOf(a), Grid.SpaceOf(c))).ToList()
                : new List<Combatant>();
            int shelter = near.Any(a => a.Has(ClassFeature.JustShelter)) ? 1 : 0;
            c.SaveBonus += shelter;
            foreach (var line in Encounter.EndTurn().Lines) Say(line);
            if (near.Any(a => a.Has(ClassFeature.JustSpirit)) && IsUp(c) && ClassFeatures.WorstSaveEndsEffect(c) is Effect still)
            {
                var log = new TurnLog();
                TurnBoundaries.MakeSavingThrow(c, still, Dice.RollD20(_random), log, endOfTurn: false);
                foreach (var line in log.Lines) Say($"Just Spirit: {line}");
            }
            c.SaveBonus -= shelter;
        }

        /// <summary>What path features do in answer to an attack: its hits, misses, critical hits and the creatures it drops.</summary>
        private void PathAfterAttack(Combatant user, PowerOutcome outcome)
        {
            if (outcome.Power == null) return;
            FearAndCharm(user, outcome);
            var rolled = outcome.Targets.Where(t => t.Roll != null).ToList();
            bool melee = outcome.Power.Range?.AttackKind == AttackKind.Melee;
            var weapon = user.MainWeapon;
            bool heavyBlade = weapon != null && weapon.Groups.Any(g => string.Equals(g, "Heavy blade", StringComparison.OrdinalIgnoreCase));
            bool anyBlade = heavyBlade || weapon != null && weapon.Groups.Any(g => string.Equals(g, "Light blade", StringComparison.OrdinalIgnoreCase));

            foreach (var t in rolled)
            {
                var target = t.Target;
                bool crit = t.Roll.Value.Outcome == AttackOutcome.CriticalHit;
                bool enemy = !target.IsAllyOf(user);
                // Disciplined Blade: after a miss with a heavy blade, +2 to the next attack on the same enemy.
                if (!t.Hit && melee && heavyBlade && user.Has(ClassFeature.DisciplinedBlade))
                    user.AddEffect(new Effect("Disciplined Blade", user.Id, DurationKind.EndOfEncounter, user.Id)
                        { VersusId = target.Id, VersusAttack = 2, EndsAfterAttackRoll = true, Beneficial = true }, user.Id);
                // Shadow Assassin's Riposte: an adjacent enemy misses with a melee attack.
                if (!t.Hit && melee && enemy && target.Has(ClassFeature.ShadowRiposte) && IsUp(target) && Grid.IsPlaced(target) && Grid.IsPlaced(user)
                    && GridGeometry.Adjacent(Grid.SpaceOf(user), Grid.SpaceOf(target)))
                    Harm(user, target.AbilityModifier(Ability.Dexterity), DamageTypes.None, "Shadow Assassin's Riposte");
                // Warpriest's Challenge: a hit with an at-will melee attack marks the enemy for the rest of the encounter.
                if (t.Hit && enemy && melee && user.Has(ClassFeature.WarpriestsChallenge) && outcome.Power.Usage == PowerUsage.AtWill)
                {
                    foreach (var other in Combatants)
                        foreach (var old in other.Effects.Where(e => e.ChallengedBy == user.Id).ToList()) other.RemoveEffect(old);
                    target.AddEffect(new Effect("Warpriest's Challenge", user.Id, DurationKind.EndOfEncounter, user.Id)
                        { MarkerId = user.Id, ChallengedBy = user.Id }.With(Condition.Marked), user.Id);
                }
                // Lasting Light: demons and undead take -2 to saves against the radiant servant's effects.
                if (enemy && user.Has(ClassFeature.LastingLight) && (target.Keywords.Contains("demon") || target.Keywords.Contains("undead")))
                    foreach (var e in target.Effects.Where(e => e.SourceId == user.Id && e.Duration == DurationKind.SaveEnds)) e.OwnSavePenalty = 2;
                if (crit && enemy)
                {
                    if (user.Has(ClassFeature.DaggerAdvantage) && weapon?.Id == "dagger")
                        target.AddEffect(new Effect("Dagger Advantage", user.Id, DurationKind.EndOfNextTurn, user.Id) { GrantsCombatAdvantageTo = user.Id }, user.Id);
                    if (user.Has(ClassFeature.SkewerTheWeak) && heavyBlade)
                        target.AddEffect(new Effect("Skewer the Weak", user.Id, DurationKind.EndOfNextTurn, user.Id) { GrantsCombatAdvantageToSide = user.Side }, user.Id);
                    if (user.Has(ClassFeature.SteelBlitz) && anyBlade)
                    {
                        var spent = user.PowerDefinitions.Where(p => p.Owner == "fighter" && p.Kind == PowerKind.Attack && p.Usage == PowerUsage.Encounter
                            && p.Id != outcome.Power.Id && user.Powers.IsRegistered(p.Id) && !user.Powers.IsAvailable(p.Id))
                            .OrderByDescending(p => p.Level).FirstOrDefault();
                        if (spent != null)
                        {
                            user.Powers.Recharge(spent.Id);
                            Say($"Steel Blitz: {user.Id} regains {spent.Name}.");
                        }
                    }
                    if (user.Has(ClassFeature.InvisibleInfiltrator) && target.Level >= user.Level) Vanish(user);
                }
                // Radiant Censure: an enemy that attacks the wizard's Will takes radiant damage.
                if (enemy && outcome.Power.Attack?.Defense == DefenseKind.Will && target.Has(ClassFeature.RadiantCensure))
                    Harm(user, Math.Max(1, target.AbilityModifier(Ability.Charisma)), DamageTypes.Radiant, "Radiant Censure");
                // Blood and Radiance: an enemy that bloodies the avenger grants combat advantage to them and their allies.
                if (enemy && t.Hit && target.HitPoints.IsBloodied && !_beenBloodied.Contains(target.Id) && target.Has(ClassFeature.BloodAndRadiance))
                    user.AddEffect(new Effect("Blood and Radiance", target.Id, DurationKind.EndOfNextTurn, user.Id) { GrantsCombatAdvantageToSide = target.Side }, user.Id);
                if (target.HitPoints.IsBloodied && !_beenBloodied.Contains(target.Id))
                {
                    _beenBloodied.Add(target.Id);
                    FirstBloodied(target, user);
                }
            }

            var attacked = rolled.Select(t => t.Target).ToList();
            if (attacked.Count > 0 && Grid.IsPlaced(user)) AnswerChallengers(user, attacked);

            foreach (var t in outcome.Targets)
                if (t.Target.HitPoints.State != LifeState.Conscious && t.Damage.Sum(d => d.Final) > 0 && _fallenSeen.Add(t.Target.Id))
                    Fallen(user, t.Target);
        }

        /// <summary>
        /// Marks what a fear or charm power left behind, for Courage from On High, Doomsayer's Proclamation and Just Shelter.
        /// </summary>
        private void FearAndCharm(Combatant user, PowerOutcome outcome)
        {
            bool fear = outcome.Power.HasKeyword("Fear"), charm = outcome.Power.HasKeyword("Charm");
            bool poison = outcome.Power.HasKeyword("Poison");
            if (!fear && !charm && !poison) return;
            foreach (var target in outcome.Targets.Select(t => t.Target).Distinct().Where(t => !t.IsAllyOf(user)).ToList())
            {
                var left = target.Effects.Where(e => e.SourceId == user.Id).ToList();
                if (left.Count == 0 || !Grid.IsPlaced(target)) continue;
                if ((fear || charm) && Placed(a => a != target && a.IsAllyOf(target) && IsUp(a) && a.Has(ClassFeature.JustShelter))
                    .Any(a => GridGeometry.Adjacent(Grid.SpaceOf(a), Grid.SpaceOf(target))))
                {
                    foreach (var e in left) target.RemoveEffect(e);
                    Say($"Just Shelter: {target.Id} is immune to {(fear ? "fear" : "charm")} effects.");
                    continue;
                }
                bool doomed = fear && Placed(d => !d.IsAllyOf(target) && IsUp(d) && d.Has(ClassFeature.DoomsayersProclamation))
                    .Any(d => Squares(d, target) <= 10);
                foreach (var e in left)
                {
                    e.IsFear |= fear;
                    e.IsCharm |= charm;
                    e.IsPoison |= poison;
                    if (doomed) e.SaveSecondDie = () => Dice.RollD20(_random);
                }
            }
        }

        private void Vanish(Combatant c)
        {
            Unseen(c, "Invisible Infiltrator", endsOnAttack: false);
        }

        /// <summary>Invisible until the end of its next turn: its enemies can't see it.</summary>
        private void Unseen(Combatant c, string why, bool endsOnAttack)
        {
            foreach (var enemy in Placed(e => !e.IsAllyOf(c)))
                enemy.AddEffect(new Effect(why, c.Id, DurationKind.EndOfNextTurn, c.Id) { CannotSeeId = c.Id, EndsWhenSeenAttacking = endsOnAttack }, c.Id);
            Say($"{c.Id} becomes invisible.");
        }

        /// <summary>Astral Judgment, Hospitaler's Blessing, In Defense of Order and Warpriest's Challenge: the attacker left the champion out.</summary>
        private void AnswerChallengers(Combatant attacker, IReadOnlyList<Combatant> attacked)
        {
            foreach (var champion in Placed(p => !p.IsAllyOf(attacker) && IsUp(p) && !attacked.Contains(p)))
            {
                var struck = attacked.Where(a => a != champion && a.IsAllyOf(champion)).ToList();
                bool marked = attacker.MarkedBy == champion.Id;
                if (champion.Has(ClassFeature.AstralJudgment) && marked && struck.Count > 0)
                    attacker.AddEffect(new Effect("Astral Judgment", champion.Id, DurationKind.EndOfEncounter, champion.Id)
                        { DefenseModifier = -2, EndsWhenNotMarkedBy = champion.Id }, champion.Id);
                if (champion.Has(ClassFeature.HospitalersBlessing) && marked)
                    foreach (var ally in struck)
                    {
                        int healed = ally.Heal(champion.Level / 2 + champion.AbilityModifier(Ability.Wisdom));
                        if (healed > 0) Say($"Hospitaler's Blessing: {ally.Id} regains {healed} hit points.");
                    }
                bool adjacent = Grid.IsPlaced(attacker) && GridGeometry.Adjacent(Grid.SpaceOf(attacker), Grid.SpaceOf(champion));
                bool order = champion.Has(ClassFeature.InDefenseOfOrder) && marked && attacked.Count > 0;
                if (adjacent && order) OpportunityAttack(new ProvokedAttack(champion, 0), attacker);
            }
        }

        private void FirstBloodied(Combatant c, Combatant by)
        {
            if (!IsUp(c) || !Grid.IsPlaced(c)) return;
            // Scales of the Dragon: "the first time you become bloodied in an encounter, +2 AC until the end of the encounter"
            // (sorcerer.md "Dragon Magic", PHB2 p. 137).
            if (c.Has(ClassFeature.DragonMagic) && c.Has(ClassFeature.SpellSource))
            {
                c.AddEffect(new Effect("Scales of the Dragon", c.Id, DurationKind.EndOfEncounter)
                    { DefenseModifier = 2, DefenseOnly = DefenseKind.AC, Beneficial = true }, Encounter.Active?.Id);
                Say($"{c.Id} gains +2 AC until the end of the encounter (Scales of the Dragon).");
            }
            // Storm Fury: "all your enemies within 10 squares of you take 5 + your Wisdom modifier lightning damage".
            if (c.Has(ClassFeature.StormFury))
                foreach (var foe in Placed(e => !e.IsAllyOf(c) && Squares(c, e) <= 10))
                    Harm(foe, 5 + c.AbilityModifier(Ability.Wisdom), DamageTypes.Lightning, "Storm Fury");
            // Battle Edge: an at-will power as an immediate reaction.
            if (c.Has(ClassFeature.BattleEdge) && by != null && c.ImmediateActionAvailable && Grid.IsPlaced(by) && IsUp(by))
            {
                var atWill = c.PowerDefinitions.FirstOrDefault(p => p.Kind == PowerKind.Attack && p.Usage == PowerUsage.AtWill
                    && PowerResolver.CheckUse(Grid, c, p, new[] { by }) == null);
                if (atWill != null && DecisionsFor(c).UseFeature(c, $"Battle Edge: use {atWill.Name} against {by.Id}?"))
                {
                    c.ImmediateActionAvailable = false;
                    Report(c, PowerResolver.Resolve(Grid, c, atWill, new[] { by }, _random, DecisionsFor(c), Encounter.Active?.Id,
                        new ResolveOptions { ChoicesFor = DecisionsFor, BeforeShift = BeforeShift }));
                }
            }
        }

        private void Fallen(Combatant killer, Combatant fallen)
        {
            if (!fallen.IsAllyOf(killer) && IsUp(killer))
            {
                if (killer.Has(ClassFeature.EnduringWarrior))
                {
                    int healed = killer.Heal(killer.AbilityModifier(Ability.Constitution));
                    if (healed > 0) Say($"Enduring Warrior: {killer.Id} regains {healed} hit points.");
                }
                if (killer.Has(ClassFeature.InvisibleInfiltrator) && fallen.Level >= killer.Level) Vanish(killer);
            }
            // Collect Life Spark: a creature under the warlock's curse drops.
            if (fallen.CursedBy != null && Combatants.FirstOrDefault(w => w.Id == fallen.CursedBy) is Combatant warlock && warlock.Has(ClassFeature.CollectLifeSpark))
            {
                var origin = new[] { "aberrant", "immortal", "elemental", "fey", "shadow", "natural" }.FirstOrDefault(fallen.Keywords.Contains) ?? "natural";
                if (!_lifeSparks.TryGetValue(warlock.Id, out var sparks)) _lifeSparks[warlock.Id] = sparks = new List<string>();
                sparks.Add(origin);
                Say($"{warlock.Id} collects a life spark ({origin}).");
            }
            // Ferocious Reaction: at 0 hit points, an action point buys a last attack before the fighter falls.
            if (fallen.Has(ClassFeature.FerociousReaction) && fallen.HitPoints.State == LifeState.Dying && Grid.IsPlaced(fallen)
                && fallen.ActionPoints.CanSpend(Encounter.Round, Encounter.InSurpriseRound) && fallen.MeleeBasicAttack is PowerDefinition mba
                && Grid.IsPlaced(killer) && !killer.IsAllyOf(fallen) && GridGeometry.Adjacent(Grid.SpaceOf(killer), Grid.SpaceOf(fallen))
                && DecisionsFor(fallen).UseFeature(fallen, $"Ferocious Reaction: spend an action point to attack {killer.Id} before falling?")
                && fallen.ActionPoints.TrySpend(Encounter.Round, Encounter.InSurpriseRound))
            {
                Say($"{fallen.Id} strikes before falling.");
                Report(fallen, PowerResolver.Resolve(Grid, fallen, mba, new[] { killer }, _random, DecisionsFor(fallen), Encounter.Active?.Id,
                    new ResolveOptions { ChoicesFor = DecisionsFor }));
            }
        }

        /// <summary>Sustain Life Spark: more sparks than healing surges at the end of an encounter: hit points as for a surge.</summary>
        private void SustainLifeSparks()
        {
            foreach (var c in Combatants.Where(c => c.Has(ClassFeature.SustainLifeSpark) && c.HitPoints.State != LifeState.Dead))
                if (_lifeSparks.TryGetValue(c.Id, out var sparks) && sparks.Count > c.HitPoints.SurgesRemaining)
                {
                    int healed = c.Heal(c.HitPoints.SurgeValue);
                    Say($"Sustain Life Spark: {c.Id} regains {healed} hit points.");
                }
            _lifeSparks.Clear();
        }

        /// <summary>Action Recovery: a saving throw against each save-ends effect with a condition, after an extra standard action.</summary>
        private void ActionRecovery(Combatant c, ActionType extra)
        {
            if (extra != ActionType.Standard || !c.HasFeat("action-recovery")) return;
            foreach (var e in c.Effects.Where(e => e.Duration == DurationKind.SaveEnds && e.Conditions.Count > 0).ToList())
            {
                var log = new TurnLog();
                TurnBoundaries.MakeSavingThrow(c, e, Dice.RollD20(_random), log, endOfTurn: false);
                foreach (var line in log.Lines) Say($"Action Recovery: {line}");
            }
        }

        /// <summary>Heavy Blade Opportunity: an at-will weapon power in place of the basic attack, with a heavy blade.</summary>
        private PowerDefinition HeavyBladeAttack(Combatant attacker, Combatant mover, PowerDefinition basic)
        {
            if (!attacker.HasFeat("heavy-blade-opportunity") || attacker.MainWeapon == null
                || !attacker.MainWeapon.Groups.Any(g => string.Equals(g, "Heavy blade", StringComparison.OrdinalIgnoreCase))) return basic;
            var others = attacker.PowerDefinitions.Where(p => p.Usage == PowerUsage.AtWill && p.Attack != null && p.HasKeyword("Weapon")
                && p.Id != basic?.Id && p.Range?.AttackKind == AttackKind.Melee && p.Maneuver == null
                && PowerResolver.CheckUse(Grid, attacker, p, new[] { mover }) == null).ToList();
            if (others.Count == 0) return basic;
            var names = new[] { "Basic attack" }.Concat(others.Select(p => p.Name)).ToList();
            int pick = DecisionsFor(attacker).ChooseOption(attacker, "Heavy Blade Opportunity: which attack?", names);
            return pick > 0 && pick <= others.Count ? others[pick - 1] : basic;
        }

        /// <summary>
        /// Polearm Gamble: an enemy that wasn't adjacent enters a square adjacent to the holder, who may make an opportunity
        /// attack with the polearm and then grants it combat advantage. The attack is made once the move is over.
        /// </summary>
        private void PolearmGamble(Combatant mover, GridPos start, IReadOnlyList<GridPos> path)
        {
            if (path == null || path.Count == 0 || !IsUp(mover) || !Grid.IsPlaced(mover)) return;
            foreach (var holder in Placed(h => !h.IsAllyOf(mover) && h.HasFeat("polearm-gamble") && IsUp(h) && Armed(h)
                         && h.MainWeapon.Groups.Any(g => string.Equals(g, "Polearm", StringComparison.OrdinalIgnoreCase))))
            {
                var here = Grid.SpaceOf(holder);
                if (GridGeometry.Adjacent(here, BattleGrid.SpaceAt(mover, start))
                    || !GridGeometry.Adjacent(here, Grid.SpaceOf(mover))) continue;
                if (OpportunityAttack(new ProvokedAttack(holder, 0), mover) == null) continue;
                holder.AddEffect(new Effect("Polearm Gamble", holder.Id, DurationKind.EndOfTurn, mover.Id) { GrantsCombatAdvantageTo = mover.Id }, mover.Id);
                if (!IsUp(mover)) return;
            }
        }

        /// <summary>Twofold Curse: the next nearest enemy is cursed as well.</summary>
        private void TwofoldCurse(Combatant c, Combatant first)
        {
            if (!c.HasFeat("twofold-curse")) return;
            var next = ClassFeatures.NearestVisibleEnemies(Grid, c, e => e != first && e.CursedBy != c.Id).FirstOrDefault();
            if (next == null) return;
            ClassFeatures.Curse(c, next);
            Say($"{c.Id} also curses {next.Id} (Twofold Curse).");
        }

        /// <summary>Steel Grace: "when you charge with a light blade, or a heavy blade that isn't a polearm".</summary>
        private static bool SteelGraceCharge(Combatant c, PowerDefinition p)
        {
            if (!c.Has(ClassFeature.SteelGrace) || c.MainWeapon == null || !c.Powers.IsAvailable(p.Id)) return false;
            if (p.Id != "fighter-cleave" && p.Id != "fighter-reaping-strike" && p.Id != "fighter-sure-strike" && p.Id != "fighter-tide-of-iron") return false;
            var groups = c.MainWeapon.Groups;
            return groups.Any(g => string.Equals(g, "Light blade", StringComparison.OrdinalIgnoreCase))
                   || groups.Any(g => string.Equals(g, "Heavy blade", StringComparison.OrdinalIgnoreCase))
                   && !groups.Any(g => string.Equals(g, "polearm", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Arcane Riposte: the battle mage's opportunity attack with a hand, Intelligence + 4 vs. Reflex (+6 at 21st level),
        /// 1d8 + Intelligence modifier cold, fire, force or lightning damage.
        /// </summary>
        private PowerDefinition ArcaneRiposte(Combatant c)
        {
            var types = new[] { DamageTypes.Force, DamageTypes.Fire, DamageTypes.Cold, DamageTypes.Lightning };
            int pick = DecisionsFor(c).ChooseOption(c, "Arcane Riposte damage", types.Select(t => t.ToString().ToLowerInvariant()).ToList());
            var p = new PowerDefinition
            {
                Id = "arcane-riposte", Name = "Arcane Riposte", Owner = "battle-mage", Kind = PowerKind.Attack, Usage = PowerUsage.AtWill,
                Action = PowerAction.NoAction, Range = new RangeDefinition { Kind = RangeKind.MeleeTouch, Distance = 1 },
                Target = new TargetDefinition { Kind = TargetKind.Creature, Count = 1 },
                Attack = new AttackDefinition { Ability = Ability.Intelligence, Defense = DefenseKind.Reflex, PowerBonus = c.Level >= 21 ? 6 : 4 },
            };
            p.Hit.Add(new EffectStep { Kind = StepKind.Damage, Dice = "1d8", Ability = Ability.Intelligence, Types = types[pick >= 0 && pick < types.Length ? pick : 0] });
            return p;
        }

        /// <summary>Burning Blood: on second wind, enemies within 10 under a save-ends effect take ongoing 10 fire damage.</summary>
        private void PathSecondWind(Combatant c)
        {
            if (!c.Has(ClassFeature.BurningBlood) || !Grid.IsPlaced(c)) return;
            foreach (var foe in Placed(e => !e.IsAllyOf(c) && Squares(c, e) <= 10 && e.Effects.Any(x => x.Duration == DurationKind.SaveEnds)))
            {
                foe.AddEffect(new Effect("Burning Blood", c.Id, DurationKind.SaveEnds).WithOngoing(10, DamageTypes.Fire), c.Id);
                Say($"Burning Blood: {foe.Id} takes ongoing 10 fire damage (save ends).");
            }
        }

        /// <summary>Bolstering Blood: a self-inflicted wound before a damaging encounter or daily wizard or blood mage power.</summary>
        private int BolsteringBlood(Combatant c, PowerDefinition power)
        {
            if (!c.Has(ClassFeature.BolsteringBlood) || power.Kind != PowerKind.Attack || power.Usage == PowerUsage.AtWill
                || power.Owner != "wizard" && power.Owner != "blood-mage") return 0;
            int pick = DecisionsFor(c).ChooseOption(c, $"Bolstering Blood for {power.Name}",
                new[] { "No wound", "Minor wound (1d10)", "Severe wound (2d10)" });
            if (pick < 1 || pick > 2) return 0;
            int wound = DiceExpression.Parse($"{pick}d10").Roll(_random).Total;
            if (wound >= c.HitPoints.Current) return 0;
            c.TakeDamage(new DamageInstance(wound, DamageTypes.None, DamageSource.Other));
            Say($"{c.Id} wounds itself for {wound}: +{wound} damage.");
            return wound;
        }

        /// <summary>Battle Inspiration, Battle Healer and Hospitaler's Care ride on inspiring word and lay on hands.</summary>
        private void PathAfterHealingPower(Combatant c, PowerDefinition power, IReadOnlyList<Combatant> targets)
        {
            foreach (var t in targets)
            {
                if (power.Id == "warlord-inspiring-word" && c.Has(ClassFeature.BattleInspiration))
                {
                    int bonus = c.Has(ClassFeature.TacticalPresence) ? c.AbilityModifier(Ability.Intelligence) : 1;
                    t.AddEffect(new Effect("Battle Inspiration", c.Id, DurationKind.EndOfNextTurn, c.Id)
                        { AttackModifier = bonus, SpeedModifier = bonus, ModifierType = BonusType.Power, Beneficial = true }, c.Id);
                }
                if (power.Id == "warlord-inspiring-word" && c.Has(ClassFeature.BattleHealer) && ClassFeatures.WorstSaveEndsEffect(t) is Effect e)
                {
                    var log = new TurnLog();
                    TurnBoundaries.MakeSavingThrow(t, e, Dice.RollD20(_random), log, endOfTurn: false);
                    foreach (var line in log.Lines) Say($"Battle Healer: {line}");
                }
                if (power.Id == "paladin-lay-on-hands" && c.Has(ClassFeature.HospitalersCare))
                {
                    int healed = t.Heal(c.AbilityModifier(Ability.Charisma));
                    if (healed > 0) Say($"Hospitaler's Care: {t.Id} regains {healed} more hit points.");
                }
            }
        }
    }
}
