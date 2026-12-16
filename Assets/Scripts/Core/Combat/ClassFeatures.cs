using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;

namespace DnD4e.Core.Combat
{
    /// <summary>
    /// What a hero's class features remember during a fight: its quarry, its curses, and which once-per-turn extras it has
    /// used (Brief 08 step 2). "This turn" flags clear at the start of every creature's turn.
    /// </summary>
    public sealed class FeatureState
    {
        /// <summary>The ranger's current quarry (by id), or null.</summary>
        public string QuarryId { get; set; }
        /// <summary>One more quarry for the encounter (beast stalker's target).</summary>
        public string ExtraQuarryId { get; set; }
        /// <summary>Battlefield Experience: more than one quarry at a time, up to the Wisdom modifier.</summary>
        public List<string> MoreQuarries { get; } = new List<string>();
        public bool HasQuarry(string id) => id != null && (QuarryId == id || ExtraQuarryId == id || MoreQuarries.Contains(id));
        /// <summary>Infernal and Blood Action: ongoing damage the next hit deals (save ends).</summary>
        public (int Amount, DamageTypes Types)? NextHitOngoing { get; set; }
        /// <summary>Action Shift: after spending an action point, shifting is a minor action until the encounter ends.</summary>
        public bool ShiftAsMinor { get; set; }
        /// <summary>Where the creature stood when its last turn ended (Steady Shooter).</summary>
        public DnD4e.Core.Grid.GridPos? StoodAt { get; set; }
        /// <summary>Lasting Frost has made a creature vulnerable this turn.</summary>
        public bool LastingFrostThisTurn { get; set; }
        /// <summary>Warpriest's Strategy used this encounter.</summary>
        public bool StrategyUsed { get; set; }
        /// <summary>Slashing Wake dealt its damage this turn.</summary>
        public bool SlashingWakeThisTurn { get; set; }
        /// <summary>Prophetic Action: an extra move action waiting for a later turn.</summary>
        public bool StoredMoveAction { get; set; }
        /// <summary>Eternal Action: an extra standard action waiting for the next turn.</summary>
        public bool ActionNextTurn { get; set; }
        /// <summary>Arcane Spirit: fighting on as a spirit until the fight ends.</summary>
        public bool SpiritForm { get; set; }
        /// <summary>Hunter's Quarry damage dealt since the start of the ranger's own turn.</summary>
        public bool QuarryDamageDealt { get; set; }
        public bool QuarryDesignatedThisTurn { get; set; }
        public bool CurseDesignatedThisTurn { get; set; }
        public bool CurseDamageThisTurn { get; set; }
        public bool SneakAttackThisTurn { get; set; }
        /// <summary>Fate of the Void: bonus to the next attack roll or saving throw during the warlock's next turn (G3).</summary>
        public int FateOfTheVoid { get; set; }
        /// <summary>Where the creature started its turn (Shadow Walk).</summary>
        public GridPos? TurnStart { get; set; }
        /// <summary>Arcane Implement Mastery used this encounter (orb, staff or wand; once per encounter).</summary>
        public bool ImplementMasteryUsed { get; set; }
        /// <summary>Divine challenge: the paladin attacked the marked creature this turn.</summary>
        public bool ChallengeEngaged { get; set; }
        /// <summary>Warlord Tactical Presence: bonus to the attack roll of the extra attack bought with an action point.</summary>
        public int ActionPointAttackBonus { get; set; }
        /// <summary>Tactical Assault: bonus to the damage roll of the extra attack bought with an action point.</summary>
        public int ActionPointDamageBonus { get; set; }
        /// <summary>Action Surge: an action point bought an extra action of this kind; its first attack gets +3 (null: none waiting).</summary>
        public ActionType? ActionSurgeFor { get; set; }

        /// <summary>Half-Orc Resilience and the like: the first time bloodied this encounter has passed.</summary>
        public bool BloodiedBefore { get; set; }
        /// <summary>Markings of the Blessed: the encounter's first saving throw has been rolled.</summary>
        public bool FirstSaveMade { get; set; }
        /// <summary>Markings of the Victor: the encounter's first attack roll has been made.</summary>
        public bool FirstAttackMade { get; set; }
        /// <summary>Ascendant Lineage: Memory of a Thousand Lifetimes failed and waits for the next turn.</summary>
        public bool MemoryLocked { get; set; }
        /// <summary>The multiclass feats' once-per-encounter uses (PHB p. 208).</summary>
        public bool MulticlassSneakUsed { get; set; }
        public bool MulticlassQuarryUsed { get; set; }
        public bool MulticlassSwordUsed { get; set; }

        internal void Reset()
        {
            MulticlassSneakUsed = false;
            MulticlassQuarryUsed = false;
            MulticlassSwordUsed = false;
            BloodiedBefore = false;
            FirstSaveMade = false;
            FirstAttackMade = false;
            MemoryLocked = false;
            QuarryId = null;
            ExtraQuarryId = null;
            MoreQuarries.Clear();
            NextHitOngoing = null;
            StoredMoveAction = false;
            ShiftAsMinor = false;
            StrategyUsed = false;
            QuarryDamageDealt = false;
            FateOfTheVoid = 0;
            TurnStart = null;
            ChallengeEngaged = false;
            ImplementMasteryUsed = false;
            ActionPointAttackBonus = 0;
            ActionPointDamageBonus = 0;
            ActionSurgeFor = null;
            AnyTurnStarts();
        }

        internal void AnyTurnStarts()
        {
            QuarryDesignatedThisTurn = false;
            CurseDesignatedThisTurn = false;
            CurseDamageThisTurn = false;
            SneakAttackThisTurn = false;
            LastingFrostThisTurn = false;
            SlashingWakeThisTurn = false;
            ActionSurgeFor = null;
            ActionPointDamageBonus = 0;
        }
    }

    /// <summary>
    /// The class features that change attacks and damage (Brief 08 step 2).
    /// Ref: ranger.md "Ranger Class Features (PHB p. 104)" (Hunter's Quarry, Prime Shot); rogue.md "Rogue Class Features
    /// (PHB p. 117)" (First Strike, Artful Dodger, Brutal Scoundrel, Rogue Weapon Talent, Sneak Attack); warlock.md
    /// "Warlock Class Features (PHB pp. 130–131)" (Eldritch Pact boons, Prime Shot, Shadow Walk, Warlock's Curse); warlord.md
    /// "Warlord Class Features (PHB p. 144)" (Combat Leader, Inspiring Presence, Tactical Presence).
    /// 02_combat_and_conditions.md: extra damage shares the attack's types; a critical hit deals maximum damage.
    /// </summary>
    public static class ClassFeatures
    {
        /// <summary>Extra damage dice by level: Hunter's Quarry and Warlock's Curse 1d6/2d6/3d6, Sneak Attack 2d6/3d6/5d6.</summary>
        public static string QuarryDice(int level) => level >= 21 ? "3d6" : level >= 11 ? "2d6" : "1d6";
        public static string CurseDice(int level) => level >= 21 ? "3d6" : level >= 11 ? "2d6" : "1d6";
        public static string SneakAttackDice(int level) => level >= 21 ? "5d6" : level >= 11 ? "3d6" : "2d6";
        /// <summary>Lethal Hunter: the quarry's extra damage dice are d8s instead of d6s (ranger.md feats, PHB p. 198).</summary>
        public static string QuarryDice(Combatant c) => c.HasFeat("lethal-hunter") ? QuarryDice(c.Level).Replace("d6", "d8") : QuarryDice(c.Level);
        /// <summary>Backstabber: Sneak Attack's dice are d8s instead of d6s (rogue feats, PHB p. 194).</summary>
        public static string SneakAttackDice(Combatant c) => c.HasFeat("backstabber") ? SneakAttackDice(c.Level).Replace("d6", "d8") : SneakAttackDice(c.Level);

        /// <summary>The enemies nearest to <paramref name="c"/> that it can see (the choices for a quarry or a curse).</summary>
        public static List<Combatant> NearestVisibleEnemies(BattleGrid grid, Combatant c, Func<Combatant, bool> allowed = null)
        {
            if (!c.Conditions.CanSee) return new List<Combatant>();
            var me = grid.SpaceOf(c);
            var seen = grid.Combatants.Where(e => !e.IsAllyOf(c) && e.HitPoints.State != LifeState.Dead
                                                  && GridGeometry.LineOfSight(grid, me, grid.SpaceOf(e))
                                                  && (allowed == null || allowed(e))).ToList();
            if (seen.Count == 0) return seen;
            int min = seen.Min(e => Targeting.Range(grid, me, grid.SpaceOf(e)));
            return seen.Where(e => Targeting.Range(grid, me, grid.SpaceOf(e)) == min).ToList();
        }

        /// <summary>Why <paramref name="c"/> can't make <paramref name="target"/> its quarry now (minor action, once per turn).</summary>
        public static string WhyNoQuarry(BattleGrid grid, Combatant c, Combatant target)
        {
            if (!c.Has(ClassFeature.HuntersQuarry))
            {
                if (!c.Has(ClassFeature.MulticlassQuarry)) return "no Hunter's Quarry";
                if (c.Feature.MulticlassQuarryUsed) return "Hunter's Quarry is used for this encounter";
            }
            if (c.Feature.QuarryDesignatedThisTurn) return "already designated a quarry this turn";
            if (!NearestVisibleEnemies(grid, c).Contains(target)) return $"{target.Id} isn't the nearest enemy you can see";
            return null;
        }

        private const string MulticlassQuarryEffect = "Warrior of the Wild";

        /// <summary>Whether the creature could designate a quarry now: a ranger, or Warrior of the Wild's unused use.</summary>
        public static bool CanDesignateQuarry(Combatant c) =>
            !c.Feature.QuarryDesignatedThisTurn
            && (c.Has(ClassFeature.HuntersQuarry) || (c.Has(ClassFeature.MulticlassQuarry) && !c.Feature.MulticlassQuarryUsed));

        /// <summary>The quarry's extra damage applies: always for a ranger, for Warrior of the Wild while its quarry lasts.</summary>
        public static bool QuarryActive(Combatant c) =>
            c.Has(ClassFeature.HuntersQuarry) || (c.Has(ClassFeature.MulticlassQuarry) && c.Effects.Any(e => e.Name == MulticlassQuarryEffect));

        /// <summary>A creature can bear only one Warlock's Curse: none of yours or anyone else's.</summary>
        public static bool IsCursed(Combatant c) => c.CursedBy != null;

        public static string WhyNoCurse(BattleGrid grid, Combatant c, Combatant target)
        {
            if (!c.Has(ClassFeature.WarlocksCurse)) return "no Warlock's Curse";
            if (c.Feature.CurseDesignatedThisTurn) return "already placed a curse this turn";
            if (IsCursed(target)) return $"{target.Id} is already cursed";
            if (!NearestVisibleEnemies(grid, c, e => !IsCursed(e)).Contains(target)) return $"{target.Id} isn't the nearest uncursed enemy you can see";
            return null;
        }

        public static void DesignateQuarry(Combatant c, Combatant target)
        {
            if (c.Has(ClassFeature.BattlefieldExperience) && c.Feature.QuarryId != null && c.Feature.QuarryId != target.Id)
            {
                c.Feature.MoreQuarries.Remove(target.Id);
                c.Feature.MoreQuarries.Add(c.Feature.QuarryId);
                while (c.Feature.MoreQuarries.Count > Math.Max(0, c.AbilityModifier(Ability.Wisdom) - 1)) c.Feature.MoreQuarries.RemoveAt(0);
            }
            c.Feature.QuarryId = target.Id;
            c.Feature.QuarryDesignatedThisTurn = true;
            if (!c.Has(ClassFeature.HuntersQuarry) && c.Has(ClassFeature.MulticlassQuarry))
            {
                c.Feature.MulticlassQuarryUsed = true;
                c.AddEffect(new Effect(MulticlassQuarryEffect, c.Id, DurationKind.EndOfNextTurn, c.Id) { Beneficial = true }, c.Id);
            }
        }

        public static void Curse(Combatant c, Combatant target)
        {
            target.CursedBy = c.Id;
            c.Feature.CurseDesignatedThisTurn = true;
        }

        /// <summary>Rogue Weapon Talent: +1 to weapon attack rolls with daggers.</summary>
        public static int WeaponAttackBonus(Combatant c, WeaponDefinition weapon) =>
            weapon != null && c.Has(ClassFeature.RogueWeaponTalent) && weapon.Id == "dagger" ? 1 : 0;

        /// <summary>Rogue Weapon Talent: a shuriken's damage die is one size larger (d4 to d6).</summary>
        public static string WeaponDamage(Combatant c, WeaponDefinition weapon)
        {
            var d = weapon?.Damage ?? "1d4";
            if (weapon != null && c.Has(ClassFeature.RogueWeaponTalent) && weapon.Id == "shuriken") d = d.Replace("d4", "d6");
            if (weapon != null && c.Effects.Any(e => e.WeaponDieSteps > 0))
                d = d.Replace("d10", "d12").Replace("d8", "d10").Replace("d6", "d8").Replace("d4", "d6");
            return d;
        }

        /// <summary>Prime Shot: +1 to ranged attack rolls when no ally is nearer to the target than the attacker.</summary>
        public static int PrimeShot(BattleGrid grid, Combatant c, Combatant target, AttackKind kind)
        {
            if (kind != AttackKind.Ranged || !c.Has(ClassFeature.PrimeShot)) return 0;
            var t = grid.SpaceOf(target);
            int mine = Targeting.Range(grid, grid.SpaceOf(c), t);
            bool allyNearer = grid.Combatants.Any(a => a != c && a.IsAllyOf(c) && a.HitPoints.State != LifeState.Dead
                                                         && Targeting.Range(grid, grid.SpaceOf(a), t) < mine);
            return allyNearer ? 0 : 1;
        }

        /// <summary>Sneak Attack needs a light blade, a hand crossbow, a shortbow or a sling.</summary>
        public static bool SneakAttackWeapon(WeaponDefinition w) =>
            w != null && (w.Groups.Any(g => string.Equals(g, "Light blade", StringComparison.OrdinalIgnoreCase))
                          || w.Id == "hand-crossbow" || w.Id == "shortbow" || w.Id == "sling");

        /// <summary>
        /// The class extra damage a hit deals: Hunter's Quarry, Warlock's Curse and Sneak Attack, each on the first hit that
        /// qualifies (Brief 08 G1). Returns the extra amount and a note per feature; marks each feature used.
        /// </summary>
        public static (int amount, List<string> notes) ExtraDamage(Combatant user, Combatant target, WeaponDefinition weapon,
            bool combatAdvantage, bool crit, IRandomProvider random)
        {
            int total = 0;
            var notes = new List<string>();
            int Roll(string dice)
            {
                var e = DiceExpression.Parse(dice);
                return crit ? e.Maximum : e.Roll(random).Total;
            }
            if (QuarryActive(user) && user.Feature.HasQuarry(target.Id) && !user.Feature.QuarryDamageDealt)
            {
                int n = Roll(QuarryDice(user));
                // Chosen Prey: +2 against creatures of the chosen kind.
                if (user.Has(ClassFeature.ChosenPrey) && user.PathChoices.TryGetValue("prey", out var prey) && target.Keywords.Contains(prey)) n += 2;
                total += n;
                if (user.Has(ClassFeature.CruelRecovery)) user.HitPoints.GainTemporary(n + Math.Max(0, user.AbilityModifier(Ability.Wisdom)));
                user.Feature.QuarryDamageDealt = true;
                notes.Add($"Hunter's Quarry +{n}");
            }
            if (user.Has(ClassFeature.WarlocksCurse) && target.CursedBy == user.Id && !user.Feature.CurseDamageThisTurn)
            {
                int n = Roll(CurseDice(user.Level));
                total += n;
                user.Feature.CurseDamageThisTurn = true;
                notes.Add($"Warlock's Curse +{n}");
            }
            bool dabbled = !user.Has(ClassFeature.SneakAttack) && user.Has(ClassFeature.MulticlassSneakAttack) && !user.Feature.MulticlassSneakUsed;
            if ((user.Has(ClassFeature.SneakAttack) || dabbled) && combatAdvantage && !target.IsAllyOf(user) && SneakAttackWeapon(weapon)
                && !user.Feature.SneakAttackThisTurn)
            {
                if (dabbled) user.Feature.MulticlassSneakUsed = true;
                int n = Roll(SneakAttackDice(user));
                if (user.Has(ClassFeature.BrutalScoundrel)) n += user.AbilityModifier(Ability.Strength);
                if (user.Has(ClassFeature.BloodyEvisceration) && target.HitPoints.IsBloodied) n += Roll("1d6");
                total += n;
                user.Feature.SneakAttackThisTurn = true;
                notes.Add($"Sneak Attack +{n}");
            }
            return (total, notes);
        }

        /// <summary>
        /// A cursed enemy at 0 hit points or fewer: the curse ends and its warlock gains the pact boon (warlock.md PHB p. 130,
        /// "Eldritch Pact"). A defeated quarry stops being a quarry. Returns what happened.
        /// </summary>
        public static List<string> CheckDefeated(BattleGrid grid, IEnumerable<Combatant> everyone, Func<Combatant, IPowerChoices> choicesFor,
            IRandomProvider random = null)
        {
            var log = new List<string>();
            var all = everyone.ToList();
            foreach (var c in all)
            {
                if (c.HitPoints.Current > 0) continue;
                foreach (var r in all.Where(r => r.Feature.QuarryId == c.Id)) r.Feature.QuarryId = null;
                foreach (var r in all) r.Feature.MoreQuarries.Remove(c.Id);
                if (c.CursedBy == null) continue;
                var warlock = all.FirstOrDefault(w => w.Id == c.CursedBy);
                c.CursedBy = null;
                if (warlock == null || warlock.HitPoints.State == LifeState.Dead) continue;
                if (random != null && PatronsFavor(grid, warlock, choicesFor?.Invoke(warlock), random, log)) continue;
                PactBoon(grid, warlock, c, choicesFor?.Invoke(warlock), log);
            }
            return log;
        }

        /// <summary>
        /// Patron's Favor (feytouched): in place of Misty Step, roll 1d6 and take that result or any lower one. True if Misty Step
        /// is given up. Result 6 is left out: the errata gives no amount for it.
        /// </summary>
        private static bool PatronsFavor(BattleGrid grid, Combatant warlock, IPowerChoices choices, IRandomProvider random, List<string> log)
        {
            if (!warlock.Has(ClassFeature.PatronsFavor) || choices == null) return false;
            int roll = random.NextInclusive(1, 6);
            var options = new List<string> { "Misty Step" };
            if (roll >= 3) options.Add("Make a saving throw");
            if (roll >= 4) options.Add("Teleport 10 squares");
            if (roll >= 5) options.Add("+2 speed");
            if (options.Count == 1) return false;
            int pick = choices.ChooseOption(warlock, $"Patron's Favor (rolled {roll})", options);
            if (pick < 1 || pick >= options.Count) return false;
            if (pick == 1)
            {
                if (WorstSaveEndsEffect(warlock) is Effect e)
                {
                    var saves = new TurnLog();
                    TurnBoundaries.MakeSavingThrow(warlock, e, Dice.RollD20(random), saves, endOfTurn: false);
                    log.AddRange(saves.Lines);
                }
            }
            else if (pick == 2)
            {
                FreeTeleport(grid, warlock, 10, "Patron's Favor", choices, log);
            }
            else
            {
                warlock.AddEffect(new Effect("Patron's Favor +2 speed", warlock.Id, DurationKind.EndOfNextTurn, warlock.Id) { SpeedModifier = 2, Beneficial = true }, warlock.Id);
                log.Add($"Patron's Favor: {warlock.Id} gains +2 speed.");
            }
            return true;
        }

        private static void FreeTeleport(BattleGrid grid, Combatant warlock, int squares, string why, IPowerChoices choices, List<string> log)
        {
            if (warlock.HitPoints.State != LifeState.Conscious || grid == null || !grid.IsPlaced(warlock) || choices == null) return;
            var dest = choices.TeleportDestination(warlock, squares, why);
            if (dest == null) return;
            if (Targeting.Range(grid, grid.SpaceOf(warlock), BattleGrid.SpaceAt(warlock, dest.Value)) > squares
                || !Teleport.CanTeleport(grid, warlock, warlock, dest.Value, out _)) return;
            var left = grid.SpaceOf(warlock);
            grid.Place(warlock, dest.Value);
            log.Add($"{why}: {warlock.Id} teleports to ({dest.Value.X},{dest.Value.Y}).");
            ParagonFeatures.SlashingWake(grid, warlock, left, log);
        }

        private static void PactBoon(BattleGrid grid, Combatant warlock, Combatant fallen, IPowerChoices choices, List<string> log)
        {
            if (warlock.Has(ClassFeature.InfernalPact))
            {
                // Dark One's Blessing: temporary hit points equal to your level.
                // Improved Dark One's Blessing: 3 additional temporary hit points (warlock.md feats, PHB p. 198).
                int temp = warlock.Level + (warlock.HasFeat("improved-dark-ones-blessing") ? 3 : 0);
                warlock.HitPoints.GainTemporary(temp);
                log.Add($"Dark One's Blessing: {warlock.Id} gains {temp} temporary hit points.");
            }
            else if (warlock.Has(ClassFeature.StarPact))
            {
                // Fate of the Void: +1 to one d20 roll during your next turn, cumulative (Brief 08 G3: the next attack roll).
                // Improved Fate of the Void: an additional +1 to the d20 roll (PHB p. 198).
                warlock.Feature.FateOfTheVoid += warlock.HasFeat("improved-fate-of-the-void") ? 2 : 1;
                log.Add($"Fate of the Void: {warlock.Id} gains +{warlock.Feature.FateOfTheVoid} to its next attack roll during its next turn.");
            }
            else if (warlock.Has(ClassFeature.FeyPact))
            {
                // Misty Step: teleport 3 squares as a free action; Improved Misty Step: 2 squares more (PHB p. 198).
                int steps = warlock.HasFeat("improved-misty-step") ? 5 : 3;
                FreeTeleport(grid, warlock, steps, $"Misty Step ({fallen.Id} fell)", choices, log);
            }
        }

        /// <summary>
        /// White raven onslaught (warlord.md PHB p. 146): after a successful attack by a creature with the effect, or by an
        /// ally within the effect's aura of its owner, the attacker slides an adjacent ally (picked by the attacker's side).
        /// </summary>
        public static List<string> AfterSuccessfulAttack(BattleGrid grid, Combatant attacker, IPowerChoices choices, IRandomProvider random)
        {
            var log = new List<string>();
            if (choices == null || !grid.IsPlaced(attacker) || attacker.HitPoints.State != LifeState.Conscious) return log;
            var at = grid.SpaceOf(attacker);
            int distance = grid.Combatants.Where(c => c.HitPoints.State != LifeState.Dead && grid.IsPlaced(c))
                .SelectMany(c => c.Effects.Where(e => e.SlideAllyAfterHit > 0
                    && (c == attacker || (e.SlideAllyAura > 0 && attacker.IsAllyOf(c) && Targeting.Range(grid, grid.SpaceOf(c), at) <= e.SlideAllyAura)))
                    .Select(e => e.SlideAllyAfterHit))
                .DefaultIfEmpty(0).Max();
            if (distance == 0) return log;
            var allies = grid.Combatants.Where(c => c != attacker && c.IsAllyOf(attacker) && c.HitPoints.State != LifeState.Dead
                && c.CanBeForceMoved && GridGeometry.Adjacent(at, grid.SpaceOf(c))).ToList();
            if (allies.Count == 0) return log;
            var ally = allies.Count == 1 ? allies[0] : choices.ChooseCreature(attacker, allies);
            if (ally == null) return log;
            var path = choices.ForcedMovePath(attacker, ally, ForcedMoveKind.Slide, distance) ?? Array.Empty<GridPos>();
            if (path.Count == 0) return log;
            var check = ForcedMovement.Validate(grid, ally, ForcedMoveKind.Slide, at, distance, path);
            if (!check.Legal) return log;
            var end = ForcedMovement.Apply(grid, ally, check, path, random);
            log.Add($"{attacker.Id} slides {ally.Id} to {end} (white raven onslaught).");
            return log;
        }

        /// <summary>Arcane Implement Mastery can be used: the feature, its implement held, not yet used this encounter.</summary>
        public static bool CanUseMastery(Combatant wizard, ClassFeature mastery)
        {
            string implement = mastery == ClassFeature.OrbOfImposition ? "orb" : mastery == ClassFeature.StaffOfDefense ? "staff" : "wand";
            return wizard.Has(mastery) && wizard.Implement == implement && !wizard.Feature.ImplementMasteryUsed
                   && wizard.HitPoints.State == LifeState.Conscious;
        }

        /// <summary>
        /// The save-ends effect a creature saves against when a power grants it one saving throw. The rules let the creature
        /// choose (02 §7 "Saving Throws": "A granted single save: you choose the effect"); this picks the most hampering one
        /// (Brief 08 G13).
        /// </summary>
        public static Effect WorstSaveEndsEffect(Combatant c, string causedBy = null)
        {
            int Weight(Condition k)
            {
                switch (k)
                {
                    case Condition.Stunned: case Condition.Dominated: case Condition.Unconscious: case Condition.Helpless: case Condition.Petrified: return 10;
                    case Condition.Dazed: case Condition.Restrained: case Condition.Immobilized: case Condition.Blinded: case Condition.Weakened: return 5;
                    default: return 2;
                }
            }
            return c.Effects.Where(e => e.Duration == DurationKind.SaveEnds && !e.Beneficial && (causedBy == null || e.SourceId == causedBy))
                .OrderByDescending(e => e.Conditions.Sum(Weight) + e.Ongoing.Sum(o => o.Amount))
                .FirstOrDefault();
        }

        /// <summary>
        /// Divine challenge (paladin.md "Divine Challenge", 08/2012 errata): marks the target until the paladin uses the power
        /// again (the earlier challenge ends); see <see cref="ChallengeAttack"/> and <see cref="EndOfChallengerTurn"/>.
        /// </summary>
        public static void DivineChallenge(BattleGrid grid, Combatant paladin, Combatant target, int damage, string turnId)
        {
            foreach (var c in grid.Combatants)
                foreach (var e in c.Effects.Where(e => e.ChallengeDamage > 0 && e.SourceId == paladin.Id).ToList())
                    c.RemoveEffect(e);
            target.AddEffect(new Effect("Divine Challenge (mark)", paladin.Id, DurationKind.UntilRemoved, paladin.Id)
                { MarkerId = paladin.Id, ChallengeDamage = damage }.With(Condition.Marked), turnId);
            paladin.Feature.ChallengeEngaged = false;
        }

        /// <summary>
        /// After <paramref name="attacker"/> attacks: if a paladin challenged it and the attack power targeted any of the
        /// paladin's allies but not the paladin, it takes the radiant damage, the first time each round.
        /// </summary>
        public static List<string> ChallengeAttack(BattleGrid grid, Combatant attacker, IReadOnlyList<Combatant> targets, int round)
        {
            var log = new List<string>();
            foreach (var e in attacker.Effects.Where(e => e.ChallengeDamage > 0).ToList())
            {
                var paladin = grid.Combatants.FirstOrDefault(p => p.Id == e.SourceId);
                if (paladin == null || targets.Contains(paladin) || e.ChallengeRound == round) continue;
                if (!targets.Any(t => t != paladin && t.IsAllyOf(paladin))) continue;
                e.ChallengeRound = round;
                var dr = attacker.TakeDamage(new DamageInstance(e.ChallengeDamage, DamageTypes.Radiant));
                log.Add($"Divine Challenge: {attacker.Id} ignored {paladin.Id} and takes {dr.Final} radiant damage.");
            }
            return log;
        }

        /// <summary>At the end of the paladin's turn the mark ends unless it attacked the target or is adjacent to it.</summary>
        public static List<string> EndOfChallengerTurn(BattleGrid grid, Combatant paladin)
        {
            var log = new List<string>();
            if (grid == null) return log;
            foreach (var c in grid.Combatants)
            foreach (var e in c.Effects.Where(e => e.ChallengeDamage > 0 && e.SourceId == paladin.Id).ToList())
            {
                bool adjacent = grid.IsPlaced(paladin) && GridGeometry.Adjacent(grid.SpaceOf(paladin), grid.SpaceOf(c));
                if (paladin.Feature.ChallengeEngaged || adjacent) continue;
                c.RemoveEffect(e);
                log.Add($"{paladin.Id} didn't engage {c.Id}: the Divine Challenge ends.");
            }
            paladin.Feature.ChallengeEngaged = false;
            return log;
        }

        /// <summary>
        /// Combat Leader: +2 power bonus to initiative for a warlord and allies within 10 squares who can see it (hearing is
        /// assumed). Bonuses from two warlords don't stack.
        /// </summary>
        public static int CombatLeaderBonus(BattleGrid grid, Combatant c)
        {
            if (grid == null || !grid.IsPlaced(c)) return 0;
            // Combat Commander: the bonus is the warlord's Charisma or Intelligence modifier instead, whichever is higher.
            return grid.Combatants.Where(w => w.Has(ClassFeature.CombatLeader) && w.IsAllyOf(c)
                    && (w == c || (Targeting.Range(grid, grid.SpaceOf(w), grid.SpaceOf(c)) <= 10
                                   && c.Conditions.CanSee && GridGeometry.LineOfSight(grid, grid.SpaceOf(c), grid.SpaceOf(w)))))
                .Select(w => w.HasFeat("combat-commander") ? Math.Max(w.AbilityModifier(Ability.Charisma), w.AbilityModifier(Ability.Intelligence)) : 2)
                .DefaultIfEmpty(0).Max();
        }

        /// <summary>
        /// An ally spends an action point for an extra action. Inspiring Presence: it regains ½ level + Charisma modifier
        /// hit points. Tactical Presence: its next attack this turn (the extra attack) gets +½ Intelligence modifier. Each
        /// needs a warlord the ally can see (other than the ally itself); the best warlord applies.
        /// </summary>
        public static List<string> ActionPointSpent(BattleGrid grid, Combatant ally, bool extraStandard, IRandomProvider random = null)
        {
            var log = new List<string>();
            if (grid == null || !grid.IsPlaced(ally)) return log;
            var warlords = grid.Combatants.Where(w => w != ally && w.IsAllyOf(ally) && w.HitPoints.State == LifeState.Conscious
                && GridGeometry.LineOfSight(grid, grid.SpaceOf(ally), grid.SpaceOf(w))).ToList();
            // Inspiring Presence: "an ally who can see you".
            var inspiring = warlords.Where(w => w.Has(ClassFeature.InspiringPresence) && ally.Conditions.CanSee)
                .Select(w => w.Level / 2 + w.AbilityModifier(Ability.Charisma)).DefaultIfEmpty(0).Max();
            if (inspiring > 0)
            {
                int healed = ally.Heal(inspiring);
                log.Add($"Inspiring Presence: {ally.Id} regains {healed} hit points.");
            }
            // Tactical Presence: "an ally you can see" (the warlord sees the ally).
            var tactical = warlords.Where(w => w.Has(ClassFeature.TacticalPresence) && w.Conditions.CanSee)
                .Select(w => RulesMath.FloorDiv(w.AbilityModifier(Ability.Intelligence), 2)).DefaultIfEmpty(0).Max();
            if (tactical > 0 && extraStandard)
            {
                ally.Feature.ActionPointAttackBonus = tactical;
                log.Add($"Tactical Presence: {ally.Id} gains +{tactical} to the attack roll of its extra attack.");
            }
            // Tactical Assault feat: "When an ally who can see you spends an action point to make an attack, the attack's damage roll
            // gains a bonus equal to your Intelligence modifier" (warlord.md feats, PHB p. 201).
            int assault = warlords.Where(w => w.HasFeat("tactical-assault") && w.Has(ClassFeature.TacticalPresence) && w.Conditions.CanSee)
                .Select(w => Math.Max(0, w.AbilityModifier(Ability.Intelligence))).DefaultIfEmpty(0).Max();
            if (assault > 0 && extraStandard)
            {
                ally.Feature.ActionPointDamageBonus = assault;
                log.Add($"Tactical Assault: {ally.Id} gains +{assault} to the damage roll of its extra attack.");
            }
            // Inspired Recovery feat: "When an ally who can see you spends an action point to gain an extra standard action, that ally
            // can roll a saving throw as a free action, adding your Charisma modifier to the roll" (PHB p. 198).
            int recovery = warlords.Where(w => w.HasFeat("inspired-recovery") && w.Has(ClassFeature.InspiringPresence) && ally.Conditions.CanSee)
                .Select(w => w.AbilityModifier(Ability.Charisma)).DefaultIfEmpty(int.MinValue).Max();
            if (recovery != int.MinValue && extraStandard && random != null)
            {
                var effect = WorstSaveEndsEffect(ally, null);
                if (effect != null)
                {
                    effect.NextSaveModifier += recovery;
                    log.Add($"Inspired Recovery: {ally.Id} rolls a saving throw with {recovery:+0;-0}.");
                    TurnBoundaries.MakeSavingThrow(ally, effect, Dice.RollD20(random), null, endOfTurn: false);
                }
            }
            return log;
        }
    }
}
