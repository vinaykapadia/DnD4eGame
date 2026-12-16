using System;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Play;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>
    /// Class features that change attacks and damage (Brief 08 step 2): Hunter's Quarry, Prime Shot, Sneak Attack, First
    /// Strike, Artful Dodger, Rogue Weapon Talent, Warlock's Curse and the pact boons, Shadow Walk, Combat Leader, Tactical
    /// Presence. Ref: ranger.md PHB p. 104; rogue.md PHB p. 117; warlock.md PHB pp. 130–131; warlord.md PHB p. 144.
    /// </summary>
    public class ClassFeatureTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class SameRoll : IRandomProvider
        {
            private readonly int _value;
            public SameRoll(int value) => _value = value;
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _value));
        }

        /// <summary>Every d20 rolls 19 (a hit, not a critical); every other die rolls <c>value</c>.</summary>
        private sealed class HitWith : IRandomProvider
        {
            private readonly int _value;
            public HitWith(int value) => _value = value;
            public int NextInclusive(int min, int max) => max == 20 ? 19 : Math.Max(min, Math.Min(max, _value));
        }

        private static Combatant Hero(BattleGrid g, string build, string id, int x, int y)
        {
            var h = HeroFactory.Create(Lib.Hero(build), Lib, Scenario.PartySide, id);
            g.Place(h, new GridPos(x, y));
            return h;
        }

        private static Combatant Kobold(BattleGrid g, string name, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), name, Scenario.MonsterSide);
            g.Place(k, new GridPos(x, y));
            k.HasActed = true; // no First Strike unless a test wants it
            return k;
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, Combatant target,
            ResolveOptions options = null)
        {
            var outcome = PowerResolver.Resolve(g, user, Lib.Power(power), new[] { target }, random, new TestChoices(), user.Id, options);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static int Dealt(PowerOutcome o) => o.Targets[0].Damage.Sum(d => d.Final);

        [Test]
        public void HuntersQuarry_OnlyTheNearestEnemyYouCanSee()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var near = Kobold(g, "Near", 4, 1);
            var far = Kobold(g, "Far", 8, 1);
            Assert.IsNotNull(ClassFeatures.WhyNoQuarry(g, r, far));
            Assert.IsNull(ClassFeatures.WhyNoQuarry(g, r, near));
            ClassFeatures.DesignateQuarry(r, near);
            Assert.IsNotNull(ClassFeatures.WhyNoQuarry(g, r, near), "once per turn");
        }

        [Test]
        public void HuntersQuarry_AddsADieToTheFirstHitOnly()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            int plain = Dealt(Use(g, r, "ranged-basic-attack", new HitWith(4), k));
            ClassFeatures.DesignateQuarry(r, k);
            var o = Use(g, r, "ranged-basic-attack", new HitWith(4), k);
            Assert.AreEqual(plain + 4, Dealt(o), "+1d6: " + string.Join(" | ", o.Log.Lines));
            Assert.AreEqual(plain, Dealt(Use(g, r, "ranged-basic-attack", new HitWith(4), k)), "not again until your next turn");
        }

        [Test]
        public void HuntersQuarry_CriticalHitMaximizesTheExtraDie()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            k.HitPoints.GainTemporary(100);
            ClassFeatures.DesignateQuarry(r, k);
            var o = Use(g, r, "ranged-basic-attack", new SameRoll(20), k);
            Assert.AreEqual(10 + r.AbilityModifier(Ability.Dexterity) + 6, o.Targets[0].Damage.Sum(d => d.Rolled));
        }

        [Test]
        public void PrimeShot_LostWhenAnAllyIsNearerTheTarget()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 6, 1);
            Assert.AreEqual(1, ClassFeatures.PrimeShot(g, r, k, AttackKind.Ranged));
            Assert.AreEqual(0, ClassFeatures.PrimeShot(g, r, k, AttackKind.Melee));
            Hero(g, "example-fighter", "F", 5, 1);
            Assert.AreEqual(0, ClassFeatures.PrimeShot(g, r, k, AttackKind.Ranged));
        }

        [Test]
        public void SneakAttack_WithCombatAdvantage_OncePerTurn()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int plain = Dealt(Use(g, rogue, "melee-basic-attack", new HitWith(3), k));
            k.HasActed = false; // First Strike: combat advantage against a creature that hasn't acted
            var o = Use(g, rogue, "melee-basic-attack", new HitWith(3), k);
            Assert.AreEqual(plain + 6, Dealt(o), "+2d6: " + string.Join(" | ", o.Log.Lines));
            Assert.AreEqual(plain, Dealt(Use(g, rogue, "melee-basic-attack", new HitWith(3), k)), "once per turn");
        }

        [Test]
        public void SneakAttack_NeedsALightBladeOrTheRightRangedWeapon()
        {
            Assert.IsTrue(ClassFeatures.SneakAttackWeapon(Lib.Weapon("dagger")));
            Assert.IsTrue(ClassFeatures.SneakAttackWeapon(Lib.Weapon("sling")));
            Assert.IsFalse(ClassFeatures.SneakAttackWeapon(Lib.Weapon("longsword")));
        }

        [Test]
        public void RogueWeaponTalent_PlusOneWithDaggers()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int withDagger = Use(g, rogue, "melee-basic-attack", new SameRoll(1), k).Targets[0].AttackBonus;
            rogue.MainWeapon = Lib.Weapon("short-sword");
            int withSword = Use(g, rogue, "melee-basic-attack", new SameRoll(1), k).Targets[0].AttackBonus;
            Assert.AreEqual(Lib.Weapon("dagger").ProficiencyBonus - Lib.Weapon("short-sword").ProficiencyBonus + 1, withDagger - withSword);
        }

        [Test]
        public void ArtfulDodger_AddsCharismaToACAgainstOpportunityAttacks()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int normal = Use(g, k, "melee-basic-attack", new SameRoll(1), rogue).Targets[0].Defense;
            int oa = Use(g, k, "melee-basic-attack", new SameRoll(1), rogue, new ResolveOptions { OpportunityAttack = true }).Targets[0].Defense;
            // The example rogue is a halfling, whose Nimble Reaction adds 2 more.
            Assert.AreEqual(rogue.AbilityModifier(Ability.Charisma) + 2, oa - normal);
        }

        [Test]
        public void WarlocksCurse_NeverTwiceOnOneCreature_AndAddsADie()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var k2 = Kobold(g, "K2", 6, 1);
            int plain = Dealt(Use(g, w, "melee-basic-attack", new HitWith(3), k));
            Assert.IsNotNull(ClassFeatures.WhyNoCurse(g, w, k2), "not the nearest");
            Assert.IsNull(ClassFeatures.WhyNoCurse(g, w, k));
            ClassFeatures.Curse(w, k);
            Assert.AreEqual(plain + 3, Dealt(Use(g, w, "melee-basic-attack", new HitWith(3), k)));
            w.Feature.CurseDesignatedThisTurn = false;
            Assert.IsNull(ClassFeatures.WhyNoCurse(g, w, k2), "the nearest uncursed enemy");
            Assert.IsNotNull(ClassFeatures.WhyNoCurse(g, w, k));
        }

        [Test]
        public void PactBoons_WhenACursedEnemyDrops()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            ClassFeatures.Curse(w, k);
            k.TakeDamage(new DamageInstance(500, DamageTypes.None));
            var log = ClassFeatures.CheckDefeated(g, new[] { w, k }, _ => new TestChoices());
            Assert.AreEqual(w.Level, w.HitPoints.Temporary, "infernal pact: Dark One's Blessing; " + string.Join(" | ", log));
            Assert.IsNull(k.CursedBy);

            // Star pact: Fate of the Void adds +1 to the next attack roll in the warlock's next turn.
            var star = Hero(g, "example-warlock", "S", 5, 5);
            star.Features.Remove(ClassFeature.InfernalPact);
            star.Features.Add(ClassFeature.StarPact);
            var k2 = Kobold(g, "K2", 6, 5);
            ClassFeatures.Curse(star, k2);
            k2.TakeDamage(new DamageInstance(500, DamageTypes.None));
            ClassFeatures.CheckDefeated(g, new[] { star, k2 }, _ => new TestChoices());
            Assert.AreEqual(1, star.Feature.FateOfTheVoid);

            // Fey pact: Misty Step teleports 3 squares.
            var fey = Hero(g, "example-warlock", "Fey", 1, 8);
            fey.Features.Remove(ClassFeature.InfernalPact);
            fey.Features.Add(ClassFeature.FeyPact);
            var k3 = Kobold(g, "K3", 2, 8);
            ClassFeatures.Curse(fey, k3);
            k3.TakeDamage(new DamageInstance(500, DamageTypes.None));
            ClassFeatures.CheckDefeated(g, new[] { fey, k3 }, _ => new TestChoices { Teleport = new GridPos(1, 5) });
            Assert.AreEqual(new GridPos(1, 5), g.PositionOf(fey));
        }

        [Test]
        public void ShadowWalk_ConcealmentAfterMovingThreeSquaresAway()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 10, 10);
            var enc = new Encounter(new[] { w, k }, new SameRoll(10)) { Grid = g };
            enc.Start();
            while (true)
            {
                enc.BeginTurn();
                if (enc.Active == w) break;
                enc.EndTurn();
            }
            g.Place(w, new GridPos(4, 1));
            enc.EndTurn();
            Assert.IsTrue(w.Effects.Any(e => e.Concealed));
            Assert.AreEqual(ConcealmentLevel.Partial, Targeting.Concealment(g, k, w, AttackKind.Ranged));
        }

        [Test]
        public void CombatLeader_PlusTwoInitiativeNearTheWarlord()
        {
            var g = new BattleGrid(30, 12);
            var lord = Hero(g, "example-warlord", "L", 1, 1);
            var near = Hero(g, "example-fighter", "F", 5, 1);
            var far = Hero(g, "example-cleric", "C", 20, 1);
            var k = Kobold(g, "K", 6, 6);
            Assert.AreEqual(2, ClassFeatures.CombatLeaderBonus(g, lord));
            Assert.AreEqual(2, ClassFeatures.CombatLeaderBonus(g, near));
            Assert.AreEqual(0, ClassFeatures.CombatLeaderBonus(g, far));
            Assert.AreEqual(0, ClassFeatures.CombatLeaderBonus(g, k));
        }

        [Test]
        public void TacticalPresence_BonusToTheExtraAttack()
        {
            var g = new BattleGrid(12, 12);
            var lord = Hero(g, "example-warlord", "L", 1, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            ClassFeatures.ActionPointSpent(g, f, extraStandard: true);
            Assert.AreEqual(RulesMath.FloorDiv(lord.AbilityModifier(Ability.Intelligence), 2), f.Feature.ActionPointAttackBonus);
            Assert.AreEqual(0, ClassFeatures.ActionPointSpent(g, lord, extraStandard: true).Count, "not for the warlord itself");
        }

        [Test]
        public void InfernalPactRider_VampiricEmbraceGivesMoreTemporaryHitPoints()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 1);
            Use(g, w, "warlock-vampiric-embrace", new HitWith(3), k);
            Assert.AreEqual(5 + w.AbilityModifier(Ability.Intelligence), w.HitPoints.Temporary, "Infernal Pact: 5 + Intelligence");
        }

        [Test]
        public void BrutalScoundrelRider_TorturousStrikeAddsStrength()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int artful = Dealt(Use(g, rogue, "rogue-torturous-strike", new HitWith(3), k));
            rogue.Features.Remove(ClassFeature.ArtfulDodger);
            rogue.Features.Add(ClassFeature.BrutalScoundrel);
            int brutal = Dealt(Use(g, rogue, "rogue-torturous-strike", new HitWith(3), k));
            Assert.AreEqual(rogue.AbilityModifier(Ability.Strength), brutal - artful);
        }

        // ---- Channel Divinity, divine challenge, lay on hands (cleric.md PHB p. 62; paladin.md PHB p. 91) ----

        private static PowerOutcome UseOn(BattleGrid g, Combatant user, string power, IRandomProvider random, params Combatant[] targets)
        {
            var outcome = PowerResolver.Resolve(g, user, Lib.Power(power), targets, random, new TestChoices(), user.Id);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        [Test]
        public void ChannelDivinity_OnlyOnePowerPerEncounter()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            Assert.IsTrue(p.Powers.IsAvailable("paladin-divine-strength"));
            Assert.IsTrue(p.Powers.TryUse("paladin-divine-mettle"));
            Assert.IsFalse(p.Powers.IsAvailable("paladin-divine-strength"), "one Channel Divinity power per encounter");
            p.Powers.ShortRest();
            Assert.IsTrue(p.Powers.IsAvailable("paladin-divine-strength"));
        }

        [Test]
        public void DivineFortune_PlusOneToTheNextAttackRollOnly()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int plain = UseOn(g, c, "melee-basic-attack", new SameRoll(1), k).Targets[0].AttackBonus;
            UseOn(g, c, "cleric-divine-fortune", new SameRoll(1));
            Assert.AreEqual(plain + 1, UseOn(g, c, "melee-basic-attack", new SameRoll(1), k).Targets[0].AttackBonus);
            Assert.AreEqual(plain, UseOn(g, c, "melee-basic-attack", new SameRoll(1), k).Targets[0].AttackBonus, "used up");
        }

        [Test]
        public void TurnUndead_OnlyAffectsUndead()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 5, 5);
            var zombie = Kobold(g, "Zombie", 6, 5);
            zombie.Keywords.Add("Undead"); // a test undead creature (Brief 08 G10)
            var k = Kobold(g, "K", 4, 5);
            var area = PowerResolver.AreaChoices(g, c, Lib.Power("cleric-turn-undead")).First();
            var o = PowerResolver.Resolve(g, c, Lib.Power("cleric-turn-undead"), PowerResolver.AreaTargets(g, c, Lib.Power("cleric-turn-undead"), area), new HitWith(4),
                new TestChoices { Forced = (t, k, d) => Enumerable.Range(1, d).Select(i => new GridPos(6 + i, 5)).ToList() }, c.Id,
                new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(new[] { zombie }, o.Targets.Select(t => t.Target).ToArray());
            Assert.IsTrue(zombie.Conditions.Has(Condition.Immobilized));
            Assert.AreEqual(6 + 3 + c.AbilityModifier(Ability.Charisma), g.PositionOf(zombie).X, "pushed 3 + Charisma squares");
            Assert.AreEqual(new GridPos(4, 5), g.PositionOf(k), "the kobold isn't undead");
        }

        [Test]
        public void DivineMettle_ASavingThrowWithCharisma()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 1);
            f.AddEffect(new Effect("Test (dazed)", "X", DurationKind.SaveEnds).With(Condition.Dazed), "X");
            // A natural 8 fails alone but saves with +Charisma (the paladin's is at least +2).
            UseOn(g, p, "paladin-divine-mettle", new SameRoll(8), f);
            Assert.IsFalse(f.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void DivineStrength_StrengthAsExtraDamageOnTheNextAttack()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int plain = Dealt(UseOn(g, p, "melee-basic-attack", new HitWith(3), k));
            UseOn(g, p, "paladin-divine-strength", new SameRoll(1));
            Assert.AreEqual(plain + p.AbilityModifier(Ability.Strength), Dealt(UseOn(g, p, "melee-basic-attack", new HitWith(3), k)));
            Assert.AreEqual(plain, Dealt(UseOn(g, p, "melee-basic-attack", new HitWith(3), k)), "only the next attack");
        }

        [Test]
        public void DivineChallenge_DamagesTheTargetWhenItAttacksAnAllyInstead()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 2, 1);
            UseOn(g, p, "paladin-divine-challenge", new SameRoll(1), k);
            Assert.AreEqual(p.Id, k.MarkedBy);
            int hp = k.HitPoints.Current;
            var log = ClassFeatures.ChallengeAttack(g, k, new[] { f }, round: 1);
            Assert.AreEqual(hp - (3 + p.AbilityModifier(Ability.Charisma)), k.HitPoints.Current, string.Join(" | ", log));
            Assert.IsEmpty(ClassFeatures.ChallengeAttack(g, k, new[] { f }, round: 1), "the first time each round");
            Assert.IsEmpty(ClassFeatures.ChallengeAttack(g, k, new[] { f, p }, round: 2), "not when the attack includes the paladin");
            // Adjacent at the end of the paladin's turn: the mark stays; far away and not attacked: it ends.
            Assert.IsEmpty(ClassFeatures.EndOfChallengerTurn(g, p));
            g.Place(p, new GridPos(8, 8));
            ClassFeatures.EndOfChallengerTurn(g, p);
            Assert.IsNull(k.MarkedBy);
        }

        [Test]
        public void LayOnHands_TheTargetRegainsASurgeValueFromThePaladinsSurge()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 1);
            f.TakeDamage(new DamageInstance(20, DamageTypes.None));
            int hp = f.HitPoints.Current, mine = p.HitPoints.SurgesRemaining, theirs = f.HitPoints.SurgesRemaining;
            UseOn(g, p, "paladin-lay-on-hands", new SameRoll(1), f);
            Assert.AreEqual(hp + f.HitPoints.SurgeValue, f.HitPoints.Current);
            Assert.AreEqual(mine - 1, p.HitPoints.SurgesRemaining);
            Assert.AreEqual(theirs, f.HitPoints.SurgesRemaining);
            Assert.AreEqual(Math.Max(1, p.AbilityModifier(Ability.Wisdom)), p.Powers.UsesLeftThisEncounter("paladin-lay-on-hands"));
        }

        // ---- Arcane Implement Mastery (wizard_part1of2.md "Wizard Class Features (PHB pp. 157–158)") ----

        private static Combatant Wizard(BattleGrid g, ClassFeature mastery, string implement)
        {
            var w = Hero(g, "example-wizard", "W", 1, 1);
            w.Features.Remove(ClassFeature.WandOfAccuracy);
            w.Features.Add(mastery);
            w.Implement = implement;
            return w;
        }

        [Test]
        public void WandOfAccuracy_TurnsANarrowMissIntoAHit_OncePerEncounter()
        {
            var g = new BattleGrid(12, 12);
            var w = Wizard(g, ClassFeature.WandOfAccuracy, "wand");
            var k = Kobold(g, "K", 5, 1);
            var probe = UseOn(g, w, "wizard-ray-of-frost", new SameRoll(2), k).Targets[0];
            int natural = probe.Defense - probe.AttackBonus - 1; // misses by one
            Assume.That(natural >= 2 && natural <= 19 && w.AbilityModifier(Ability.Dexterity) > 0);
            var o = UseOn(g, w, "wizard-ray-of-frost", new SameRoll(natural), k);
            Assert.IsTrue(o.Targets[0].Hit, string.Join(" | ", o.Log.Lines));
            Assert.IsFalse(UseOn(g, w, "wizard-ray-of-frost", new SameRoll(natural), k).Targets[0].Hit, "once per encounter");
        }

        [Test]
        public void WandOfAccuracy_NeedsTheWandAndTheWizardsYes()
        {
            var g = new BattleGrid(12, 12);
            var w = Wizard(g, ClassFeature.WandOfAccuracy, "staff");
            Assert.IsFalse(ClassFeatures.CanUseMastery(w, ClassFeature.WandOfAccuracy), "the matching implement");
            w.Implement = "wand";
            Assert.IsTrue(ClassFeatures.CanUseMastery(w, ClassFeature.WandOfAccuracy));
        }

        [Test]
        public void StaffOfDefense_TheWizardsDefenseRisesAgainstOneAttack()
        {
            var g = new BattleGrid(12, 12);
            var w = Wizard(g, ClassFeature.StaffOfDefense, "staff");
            var k = Kobold(g, "K", 2, 1);
            var probe = UseOn(g, k, "melee-basic-attack", new SameRoll(1), w).Targets[0];
            int natural = probe.Defense - probe.AttackBonus; // hits exactly
            Assume.That(natural >= 2 && natural <= 19 && w.AbilityModifier(Ability.Constitution) > 0);
            var o = PowerResolver.Resolve(g, k, Lib.Power("melee-basic-attack"), new[] { w }, new SameRoll(natural), new TestChoices(), k.Id,
                new ResolveOptions { ChoicesFor = _ => new TestChoices() });
            Assert.IsFalse(o.Targets[0].Hit, string.Join(" | ", o.Log.Lines));
            Assert.IsFalse(w.ImmediateActionAvailable, "an immediate interrupt");
        }

        [Test]
        public void OrbOfImposition_PenaltyToTheNextSaveAgainstTheWizardsEffect()
        {
            var g = new BattleGrid(12, 12);
            var w = Wizard(g, ClassFeature.OrbOfImposition, "orb");
            var k = Kobold(g, "K", 5, 1);
            UseOn(g, w, "wizard-acid-arrow", new HitWith(3), k);
            var acid = k.Effects.Single(e => e.Duration == DurationKind.SaveEnds);
            Assert.AreEqual(-w.AbilityModifier(Ability.Wisdom), acid.NextSaveModifier);
            Assert.IsTrue(w.Feature.ImplementMasteryUsed);
        }
    }
}
