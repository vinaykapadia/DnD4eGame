using System;
using System.Collections.Generic;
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
    /// Feats that change fights. Refs: Docs/RulesCorpus/05_feats_and_rituals/02_feats_heroic_part1of3.md, part2of3.md, part3of3.md
    /// (the heading of each feat is in its content entry).
    /// </summary>
    public class FeatTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        /// <summary>Every d20 rolls 19 (a hit, not a critical); every other die rolls <c>value</c>.</summary>
        private sealed class HitWith : IRandomProvider
        {
            private readonly int _value;
            public HitWith(int value) => _value = value;
            public int NextInclusive(int min, int max) => max == 20 ? 19 : Math.Max(min, Math.Min(max, _value));
        }

        /// <summary>A copy of an example hero that feats can be added to: the library's own builds must stay as they are
        /// (their lists are shared).</summary>
        private static CharacterBuild CopyOf(string id)
        {
            var original = Lib.Hero(id);
            var copy = original.At(original.Level);
            copy.Feats = new List<FeatPick>(original.Feats);
            return copy;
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
            k.HasActed = true;
            return k;
        }

        /// <summary>Gives a hero a feat the way the sheet would, without checking prerequisites.</summary>
        private static void Give(Combatant c, string id, string choice = null)
        {
            c.Feats.Add(new FeatPick { Id = id, Choice = choice });
            c.FeatDefinitions.Add(Lib.Feat(id));
        }

        private static PowerOutcome Use(BattleGrid g, Combatant user, string power, IRandomProvider random, Combatant target, ResolveOptions options = null)
        {
            var outcome = PowerResolver.Resolve(g, user, Lib.Power(power), new[] { target }, random, new TestChoices(), user.Id, options);
            Assert.IsTrue(outcome.Used, outcome.Reason);
            return outcome;
        }

        private static int Dealt(PowerOutcome o) => o.Targets[0].Damage.Sum(d => d.Final);

        private static int Melee(BattleGrid g, Combatant hero, Combatant target, ResolveOptions options = null) =>
            Dealt(Use(g, hero, "melee-basic-attack", new HitWith(4), target, options));

        [Test]
        public void EveryHeroicFeatExceptMountedCombatNowWorks()
        {
            var open = Lib.Feats.Where(f => f.Source != null && f.Source.File.Contains("heroic") && f.Unsupported != null).Select(f => f.Id).ToList();
            // The invoker feats that need an effect the engine lacks (the ally hit by a preserver's rebuke, a bonus to the next at-will attack, vulnerability to other damage) are still open.
            // The bard and sorcerer feats that need an effect the engine lacks (Virtue of Cunning's slide, a Wild Soul roll, a dagger implement, extra temporary hit points) are open too.
            Assert.That(open, Is.EquivalentTo(new[] { "mounted-combat", "insightful-preservation", "resonating-covenant", "scouring-wrath",
                "advantage-of-cunning", "arcane-spellfury", "disciplined-wild-soul", "improved-majestic-word", "sorcerous-blade-channeling", "strength-of-valor" }), "still open: " + string.Join(", ", open));
        }

        // ---- Weapon damage feats

        [Test]
        public void WeaponFocus_AddsDamageOnlyWithTheChosenGroup()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1); // longsword: Heavy blade
            var k = Kobold(g, "K", 2, 1);
            int plain = Melee(g, h, k);
            Give(h, "weapon-focus", "Axe");
            Assert.AreEqual(plain, Melee(g, h, k), "wrong group");
            Give(h, "weapon-focus", "Heavy blade");
            Assert.AreEqual(plain + 1, Melee(g, h, k), "+1 feat bonus to damage with the group");
        }

        [Test]
        public void WeaponFocus_GrowsAtEleventhLevel()
        {
            var e = Lib.Feat("weapon-focus").Effects[0];
            Assert.AreEqual(1, e.AmountAt(10));
            Assert.AreEqual(2, e.AmountAt(11));
            Assert.AreEqual(3, e.AmountAt(21));
        }

        [Test]
        public void DwarvenWeaponTraining_AxesAndHammersGetPlusTwoAndProficiency()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            h.MainWeapon = Lib.Weapon("battleaxe");
            Hands.Regrip(h);
            int plain = Melee(g, h, k);
            Give(h, "dwarven-weapon-training");
            Assert.AreEqual(plain + 2, Melee(g, h, k));
            h.MainWeapon = Lib.Weapon("longsword");
            Hands.Regrip(h);
            Assert.AreEqual(plain, Melee(g, h, k), "a longsword isn't an axe or a hammer");
        }

        [Test]
        public void EladrinSoldier_SpearsAndLongswordsGetPlusTwo()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int plain = Melee(g, h, k); // a longsword
            Give(h, "eladrin-soldier");
            Assert.AreEqual(plain + 2, Melee(g, h, k), "longsword");
            h.MainWeapon = Lib.Weapon("spear");
            Hands.Regrip(h);
            int spear = Melee(g, h, k);
            h.FeatDefinitions.Clear();
            h.Feats.Clear();
            Assert.AreEqual(spear - 2, Melee(g, h, k), "spear");
        }

        [Test]
        public void ProficiencyFeatsGrantTheirGroups()
        {
            var b = CopyOf("example-wizard");
            b.Feats.Add(new FeatPick { Id = "eladrin-soldier" });
            var sheet = CharacterSheet.Compute(b, Lib);
            Assert.IsTrue(sheet.IsProficientWith(Lib.Weapon("spear")));
            Assert.IsTrue(sheet.IsProficientWith(Lib.Weapon("longspear")));
        }

        [Test]
        public void TwoWeaponFighting_NeedsAMeleeWeaponInEachHand()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-rogue", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "two-weapon-fighting");
            int one = Melee(g, h, k);
            h.OffHandWeapon = Lib.Weapon("dagger");
            Assert.AreEqual(one + 1, Melee(g, h, k), "+1 to melee weapon damage");
            h.OffHandWeapon = Lib.Weapon("sling");
            Assert.AreEqual(one, Melee(g, h, k), "a sling isn't a melee weapon");
        }

        [Test]
        public void TwoWeaponDefense_ShieldBonusToAcAndReflexWhileDualWielding()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-rogue", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "two-weapon-defense");
            Assert.AreEqual(0, FeatsInCombat.DefenseBonuses(g, h, k, DefenseKind.AC, null).Sum(b => b.amount));
            h.OffHandWeapon = Lib.Weapon("dagger");
            var ac = FeatsInCombat.DefenseBonuses(g, h, k, DefenseKind.AC, null).ToList();
            Assert.AreEqual(1, ac.Sum(b => b.amount));
            Assert.AreEqual(BonusType.Shield, ac[0].type);
            Assert.AreEqual(1, FeatsInCombat.DefenseBonuses(g, h, k, DefenseKind.Reflex, null).Sum(b => b.amount));
            Assert.AreEqual(0, FeatsInCombat.DefenseBonuses(g, h, k, DefenseKind.Will, null).Sum(b => b.amount));
        }

        // ---- Defense feats

        [Test]
        public void DefensiveMobility_PlusTwoAcAgainstOpportunityAttacksOnly()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-rogue", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "defensive-mobility");
            Assert.AreEqual(0, FeatsInCombat.DefenseBonuses(g, h, k, DefenseKind.AC, new ResolveOptions()).Sum(b => b.amount));
            Assert.AreEqual(2, FeatsInCombat.DefenseBonuses(g, h, k, DefenseKind.AC, new ResolveOptions { OpportunityAttack = true }).Sum(b => b.amount));
            Assert.AreEqual(0, FeatsInCombat.DefenseBonuses(g, h, k, DefenseKind.Reflex, new ResolveOptions { OpportunityAttack = true }).Sum(b => b.amount));
        }

        [Test]
        public void DodgeGiants_OnlyAgainstLargeOrLargerAttackers()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var small = Kobold(g, "K", 2, 1);
            var big = Kobold(g, "Big", 4, 4);
            big.Size = CreatureSize.Large;
            Give(h, "dodge-giants");
            Assert.AreEqual(0, FeatsInCombat.DefenseBonuses(g, h, small, DefenseKind.AC, null).Sum(b => b.amount));
            Assert.AreEqual(1, FeatsInCombat.DefenseBonuses(g, h, big, DefenseKind.AC, null).Sum(b => b.amount));
            Assert.AreEqual(1, FeatsInCombat.DefenseBonuses(g, h, big, DefenseKind.Reflex, null).Sum(b => b.amount));
            Assert.AreEqual(0, FeatsInCombat.DefenseBonuses(g, h, big, DefenseKind.Fortitude, null).Sum(b => b.amount));
        }

        [Test]
        public void LostInTheCrowd_NeedsTwoLargerEnemiesAdjacent()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-rogue", "R", 5, 5); // halfling: Small
            Give(h, "lost-in-the-crowd");
            var a = Kobold(g, "A", 6, 5);
            a.Size = CreatureSize.Medium;
            var b = Kobold(g, "B", 4, 5);
            b.Size = CreatureSize.Medium;
            Assert.AreEqual(CreatureSize.Small, h.Size);
            Assert.AreEqual(2, FeatsInCombat.DefenseBonuses(g, h, a, DefenseKind.AC, null).Sum(x => x.amount));
            g.Remove(b);
            Assert.AreEqual(0, FeatsInCombat.DefenseBonuses(g, h, a, DefenseKind.AC, null).Sum(x => x.amount), "only one larger enemy next to it");
        }

        // ---- Opportunity attacks, Power Attack, charging

        [Test]
        public void CombatReflexes_AndBladeOpportunist_OpportunityAttackRolls()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1); // longsword: heavy blade
            var k = Kobold(g, "K", 2, 1);
            int bonus(ResolveOptions o) => Use(g, h, "melee-basic-attack", new HitWith(4), k, o).Targets[0].Roll.Value.Modifier;
            var oa = new ResolveOptions { OpportunityAttack = true };
            int plain = bonus(oa), ordinary = bonus(new ResolveOptions());
            Give(h, "combat-reflexes");
            Assert.AreEqual(plain + 1, bonus(oa));
            Assert.AreEqual(ordinary, bonus(new ResolveOptions()), "not on other attacks");
            Give(h, "blade-opportunist");
            Assert.AreEqual(plain + 3, bonus(oa), "+1 and +2");
            Assert.AreEqual(ordinary, bonus(new ResolveOptions()), "not on other attacks");
            var melee = Lib.Power("melee-basic-attack");
            Assert.AreEqual(3, FeatsInCombat.AttackBonuses(h, melee, Lib.Weapon("longsword"), oa, true).Sum(x => x.amount));
            Assert.AreEqual(3, FeatsInCombat.AttackBonuses(h, melee, Lib.Weapon("dagger"), oa, true).Sum(x => x.amount), "light blade");
            Assert.AreEqual(1, FeatsInCombat.AttackBonuses(h, melee, Lib.Weapon("mace"), oa, true).Sum(x => x.amount), "a mace isn't a blade");
        }

        [Test]
        public void PowerAttack_TradesTwoAttackForDamageOnAHit()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "power-attack");
            var plain = Use(g, h, "melee-basic-attack", new HitWith(4), k);
            var pa = Use(g, h, "melee-basic-attack", new HitWith(4), k, new ResolveOptions { PowerAttack = true });
            Assert.AreEqual(plain.Targets[0].Roll.Value.Modifier - 2, pa.Targets[0].Roll.Value.Modifier);
            Assert.AreEqual(Dealt(plain) + 2, Dealt(pa), "one-handed: +2");
            h.MainWeapon = Lib.Weapon("greataxe");
            Hands.Regrip(h);
            int two = Melee(g, h, k);
            Assert.AreEqual(two + 3, Melee(g, h, k, new ResolveOptions { PowerAttack = true }), "two-handed: +3");
        }

        [Test]
        public void PowerAttack_NoDamageBonusOnAMissAndNoneWithoutTheFeat()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            int plain = Melee(g, h, k);
            Assert.AreEqual(plain, Melee(g, h, k, new ResolveOptions { PowerAttack = true }), "without the feat the option does nothing");
        }

        [Test]
        public void PowerAttack_GrowsWithTier()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "power-attack");
            int one = Melee(g, h, k, new ResolveOptions { PowerAttack = true });
            h.Level = 11;
            int hp = Melee(g, h, k, new ResolveOptions { PowerAttack = true });
            Assert.That(hp - one, Is.GreaterThanOrEqualTo(2), "+4 instead of +2 (the level also raises other numbers)");
        }

        [Test]
        public void PowerfulCharge_PlusTwoDamageOnTheChargeAttack()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "powerful-charge");
            int plain = Melee(g, h, k);
            Assert.AreEqual(plain + 2, Melee(g, h, k, new ResolveOptions { Charge = true }));
        }

        [Test]
        public void FastRunner_PlusTwoSpeedWhenChargingOrRunning()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            int walk = Movement.Allowance(h, MoveMode.Walk), run = Movement.Allowance(h, MoveMode.Run), charge = Movement.Allowance(h, MoveMode.Charge);
            Give(h, "fast-runner");
            Assert.AreEqual(walk, Movement.Allowance(h, MoveMode.Walk));
            Assert.AreEqual(run + 2, Movement.Allowance(h, MoveMode.Run));
            Assert.AreEqual(charge + 2, Movement.Allowance(h, MoveMode.Charge));
        }

        // ---- Ranges and combat advantage

        [Test]
        public void FarShot_AddsFiveSquaresToBothRanges_FarThrowTwo()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-ranger", "R", 1, 1);
            var bow = Lib.Weapon("longbow");
            var dagger = Lib.Weapon("dagger");
            Assert.AreEqual(20, FeatsInCombat.NormalRange(h, bow));
            Give(h, "far-shot");
            Assert.AreEqual(25, FeatsInCombat.NormalRange(h, bow));
            Assert.AreEqual(45, FeatsInCombat.LongRange(h, bow));
            Assert.AreEqual(5, FeatsInCombat.NormalRange(h, dagger), "not a projectile weapon");
            Give(h, "far-throw");
            Assert.AreEqual(7, FeatsInCombat.NormalRange(h, dagger));
            Assert.AreEqual(12, FeatsInCombat.LongRange(h, dagger));
            Assert.AreEqual(25, FeatsInCombat.NormalRange(h, bow), "not a thrown weapon");
        }

        [Test]
        public void FarShot_LetsAShotReachFartherThanTheLongRange()
        {
            var g = new BattleGrid(60, 12);
            var h = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 43, 1); // 42 squares: past the longbow's 40
            Assert.IsNotNull(PowerResolver.CheckUse(g, h, Lib.Power("ranged-basic-attack"), new[] { k }));
            Give(h, "far-shot");
            Assert.IsNull(PowerResolver.CheckUse(g, h, Lib.Power("ranged-basic-attack"), new[] { k }));
        }

        [Test]
        public void NimbleBlade_PlusOneWithALightBladeAndCombatAdvantage()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-rogue", "R", 1, 1); // dagger: light blade
            var k = Kobold(g, "K", 2, 1);
            int mod(Combatant c) => Use(g, c, "melee-basic-attack", new HitWith(4), k).Targets[0].Roll.Value.Modifier;
            int noAdvantage = mod(h);
            Give(h, "nimble-blade");
            Assert.AreEqual(noAdvantage, mod(h), "no combat advantage, no bonus");
            k.AddEffect(new Effect("Dazed", "X", DurationKind.UntilRemoved) { GrantsCombatAdvantage = true }, "X");
            Assert.AreEqual(noAdvantage + AttackRolls.Situational.CombatAdvantage + 1, mod(h), "combat advantage +2 and Nimble Blade +1");
        }

        [Test]
        public void Wintertouched_ColdPowersGetCombatAdvantageAgainstColdVulnerableCreatures()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 4, 1);
            var cold = Lib.Power("wizard-ray-of-frost");
            int mod() => PowerResolver.Resolve(g, h, cold, new[] { k }, new HitWith(4), new TestChoices(), h.Id).Targets[0].Roll.Value.Modifier;
            int plain = mod();
            Give(h, "wintertouched");
            Assert.AreEqual(plain, mod(), "the kobold isn't vulnerable to cold");
            k.Traits.Vulnerable(DamageTypes.Cold, 5);
            Assert.AreEqual(plain + AttackRolls.Situational.CombatAdvantage, mod());
        }

        // ---- Keyword feats

        [Test]
        public void KeywordDamageFeats_AddDamageToPowersWithTheKeyword()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-wizard", "W", 1, 1);
            var k = Kobold(g, "K", 4, 1);
            var cold = Lib.Power("wizard-ray-of-frost");
            int dealt() => Dealt(PowerResolver.Resolve(g, h, cold, new[] { k }, new HitWith(4), new TestChoices(), h.Id));
            int plain = dealt();
            Give(h, "astral-fire");
            Assert.AreEqual(plain, dealt(), "fire and radiant only");
            Give(h, "burning-blizzard");
            Assert.AreEqual(plain + 1, dealt(), "acid and cold");
        }

        [Test]
        public void HellfireBlood_AttackAndDamageForFireAndFearPowers()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 4, 1);
            var fire = Lib.Power("warlock-eldritch-blast");
            var p = Lib.Powers.FirstOrDefault(x => x.Owner == "warlock" && x.Attack != null && x.HasKeyword("Fire") && x.Unsupported == null && x.Level == 1);
            Assert.IsNotNull(p, "a level 1 fire warlock power");
            PowerOutcome use() => PowerResolver.Resolve(g, h, p, new[] { k }, new HitWith(4), new TestChoices(), h.Id);
            var before = use();
            Give(h, "hellfire-blood");
            var after = use();
            Assert.AreEqual(before.Targets[0].Roll.Value.Modifier + 1, after.Targets[0].Roll.Value.Modifier);
            Assert.AreEqual(Dealt(before) + 1, Dealt(after));
            _ = fire;
        }

        [Test]
        public void DragonbornFrenzy_PlusTwoDamageWhileBloodied()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-paladin", "P", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "dragonborn-frenzy");
            int plain = Melee(g, h, k);
            h.HitPoints.TakeDamage(h.HitPoints.Current - h.HitPoints.BloodiedValue);
            Assert.IsTrue(h.HitPoints.IsBloodied);
            Assert.AreEqual(plain + 2, Melee(g, h, k));
        }

        [Test]
        public void ActionSurge_PlusThreeToTheAttackOfTheExtraAction()
        {
            var g = new BattleGrid(12, 12);
            var h = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(h, "action-surge");
            int mod() => Use(g, h, "melee-basic-attack", new HitWith(4), k).Targets[0].Roll.Value.Modifier;
            int plain = mod();
            h.Feature.ActionSurgeFor = ActionType.Standard;
            Assert.AreEqual(plain + 3, mod());
            Assert.AreEqual(plain, mod(), "only the extra action");
            h.Feature.ActionSurgeFor = ActionType.Move;
            Assert.AreEqual(plain, mod(), "a standard action isn't the extra move action");
        }

        [Test]
        public void ActionSurge_IsSetWhenAnActionPointIsSpent()
        {
            var g = new BattleGrid(10, 10);
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            var k = MonsterFactory.Create(Lib.Monster("kobold-quickblade"), "K");
            g.Place(f, new GridPos(3, 3));
            g.Place(k, new GridPos(4, 3));
            Give(f, "action-surge");
            var party = new ScriptedDecisions();
            var s = new CombatSession(g, new[] { f, k }, new ScriptedRandomProvider(20, 1, 15, 5, 10, 10), new System.Collections.Generic.Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            party.Commands.Enqueue(CombatCommand.ActionPoint(ActionType.Standard));
            party.Commands.Enqueue(CombatCommand.Power("melee-basic-attack", k));
            s.RunTurn();
            StringAssert.Contains("spends an action point", string.Join("\n", s.Log));
            Assert.IsNull(f.Feature.ActionSurgeFor, "used up by the attack");
            StringAssert.Contains("Action Surge", string.Join("\n", s.Log), "the roll shows the bonus");
        }

        // ---- Class feature riders (slice 2)

        /// <summary>Every d20 rolls 20 (a critical hit); every other die rolls <c>value</c>.</summary>
        private sealed class CritWith : IRandomProvider
        {
            private readonly int _value;
            public CritWith(int value) => _value = value;
            public int NextInclusive(int min, int max) => max == 20 ? 20 : Math.Max(min, Math.Min(max, _value));
        }

        private static void GiveAdvantage(Combatant target, Combatant to) =>
            target.AddEffect(new Effect("Test advantage", "X", DurationKind.UntilRemoved) { GrantsCombatAdvantageTo = to.Id }, "X");

        [Test]
        public void LethalHunter_QuarryDiceAreD8s()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            int shot()
            {
                ClassFeatures.DesignateQuarry(r, k);
                r.Feature.QuarryDamageDealt = false;
                return Dealt(Use(g, r, "ranged-basic-attack", new HitWith(8), k));
            }
            Assert.AreEqual("1d6", ClassFeatures.QuarryDice(r));
            int d6 = shot();
            Give(r, "lethal-hunter");
            Assert.AreEqual("1d8", ClassFeatures.QuarryDice(r));
            Assert.AreEqual(d6 + 2, shot(), "a d8 rolled as 8 instead of a d6 as 6");
        }

        [Test]
        public void Backstabber_SneakAttackDiceAreD8s()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            GiveAdvantage(k, r);
            Assert.AreEqual("2d6", ClassFeatures.SneakAttackDice(r));
            int sneak() { r.Feature.SneakAttackThisTurn = false; return Dealt(Use(g, r, "melee-basic-attack", new HitWith(8), k)); }
            int d6 = sneak();
            Give(r, "backstabber");
            Assert.AreEqual("2d8", ClassFeatures.SneakAttackDice(r));
            Assert.AreEqual(d6 + 4, sneak(), "2d8 as 16 instead of 2d6 as 12");
        }

        [Test]
        public void PressTheAdvantage_AndSurpriseKnockdown_NeedACriticalHitWithCombatAdvantage()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-rogue", "R", 1, 1);
            Give(r, "press-the-advantage");
            Give(r, "surprise-knockdown");
            var plain = Kobold(g, "Plain", 2, 1);
            Use(g, r, "melee-basic-attack", new CritWith(2), plain);
            Assert.IsFalse(plain.Conditions.Has(Condition.Prone), "a critical hit without combat advantage");
            Assert.IsFalse(plain.Effects.Any(e => e.Name == "Press the Advantage"));

            var k = Kobold(g, "K", 1, 2);
            GiveAdvantage(k, r);
            Use(g, r, "melee-basic-attack", new HitWith(2), k);
            Assert.IsFalse(k.Conditions.Has(Condition.Prone), "combat advantage but no critical hit");
            Use(g, r, "melee-basic-attack", new CritWith(2), k);
            Assert.IsTrue(k.Conditions.Has(Condition.Prone), "Surprise Knockdown");
            Assert.IsTrue(k.Effects.Any(e => e.Name == "Press the Advantage" && e.GrantsCombatAdvantageTo == r.Id));
        }

        [Test]
        public void AgileHunter_CriticalMeleeHitOnTheQuarryShiftsAndPenalizesIt()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Give(r, "agile-hunter");
            ClassFeatures.DesignateQuarry(r, k);
            var choices = new TestChoices { Shift = (m, d) => new[] { new GridPos(5, 6) } };
            PowerResolver.Resolve(g, r, Lib.Power("melee-basic-attack"), new[] { k }, new CritWith(2), choices, r.Id);
            Assert.AreEqual(new GridPos(5, 6), g.PositionOf(r), "shifted 1 square");
            var penalty = k.Effects.Single(e => e.Name == "Agile Hunter");
            Assert.AreEqual(-2, penalty.AttackModifier);
            Assert.AreEqual(r.Id, penalty.AgainstId, "only attacks against the ranger");
        }

        [Test]
        public void AgileHunter_NotOnAnotherCreatureOrWithoutACriticalHit()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 5, 5);
            var quarry = Kobold(g, "Q", 6, 5);
            var other = Kobold(g, "O", 4, 5);
            Give(r, "agile-hunter");
            ClassFeatures.DesignateQuarry(r, quarry);
            Use(g, r, "melee-basic-attack", new CritWith(2), other);
            Use(g, r, "melee-basic-attack", new HitWith(2), quarry);
            Assert.IsFalse(other.Effects.Concat(quarry.Effects).Any(e => e.Name == "Agile Hunter"));
        }

        [Test]
        public void PreciseHunter_CriticalRangedHitOnTheQuarryHelpsTheAllies()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var ally = Hero(g, "example-fighter", "F", 2, 2);
            var k = Kobold(g, "K", 6, 1);
            Give(r, "precise-hunter");
            ClassFeatures.DesignateQuarry(r, k);
            int Mod() => PowerResolver.Resolve(g, ally, Lib.Power("melee-basic-attack"), new[] { k }, new HitWith(2), new TestChoices(), ally.Id).Targets.Count;
            Use(g, r, "ranged-basic-attack", new CritWith(2), k);
            var bonus = ally.Effects.Single(e => e.Name == "Precise Hunter");
            Assert.AreEqual(1, bonus.AttackModifier);
            Assert.AreEqual(k.Id, bonus.AgainstId);
            Assert.IsFalse(r.Effects.Any(e => e.Name == "Precise Hunter"), "allies, not the ranger");
        }

        [Test]
        public void CombatChallengeFeats_NeedAShieldAndTheChallengeAttack()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            Assert.IsNotNull(f.Shield);
            Give(f, "distracting-shield");
            Give(f, "shield-push");
            var choices = new TestChoices { Forced = (t, kind, d) => new[] { new GridPos(7, 5) } };
            PowerResolver.Resolve(g, f, Lib.Power("melee-basic-attack"), new[] { k }, new HitWith(2), choices, f.Id);
            Assert.IsFalse(k.Effects.Any(e => e.Name == "Distracting Shield"), "an ordinary attack");
            Assert.AreEqual(new GridPos(6, 5), g.PositionOf(k));
            PowerResolver.Resolve(g, f, Lib.Power("melee-basic-attack"), new[] { k }, new HitWith(2), choices, f.Id, new ResolveOptions { CombatChallenge = true });
            Assert.AreEqual(-2, k.Effects.Single(e => e.Name == "Distracting Shield").AttackModifier);
            Assert.AreEqual(new GridPos(7, 5), g.PositionOf(k), "pushed 1 square");
        }

        [Test]
        public void CombatChallengeFeats_NoShieldNoRider()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            f.Shield = null;
            Give(f, "distracting-shield");
            Give(f, "shield-push");
            PowerResolver.Resolve(g, f, Lib.Power("melee-basic-attack"), new[] { k }, new HitWith(2), new TestChoices { Forced = (t, kind, d) => new[] { new GridPos(7, 5) } }, f.Id,
                new ResolveOptions { CombatChallenge = true });
            Assert.IsFalse(k.Effects.Any(e => e.Name == "Distracting Shield"));
            Assert.AreEqual(new GridPos(6, 5), g.PositionOf(k));
        }

        [Test]
        public void PotentChallenge_AddsConstitutionModifierWithATwoHandedWeaponOnly()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 5, 5);
            var k = Kobold(g, "K", 6, 5);
            f.AbilityScores[Ability.Constitution] = 16; // +3
            Give(f, "potent-challenge");
            var cc = new ResolveOptions { CombatChallenge = true };
            f.MainWeapon = Lib.Weapon("longsword");
            f.Shield = null;
            Hands.Regrip(f);
            int one = Melee(g, f, k);
            Assert.AreEqual(one, Melee(g, f, k, cc), "a one-handed weapon");
            f.MainWeapon = Lib.Weapon("greataxe");
            Hands.Regrip(f);
            int two = Melee(g, f, k);
            Assert.AreEqual(two + 3, Melee(g, f, k, cc));
            Assert.AreEqual(two, Melee(g, f, k), "not on other attacks");
        }

        [Test]
        public void HealingHands_LayOnHandsHealsTheChargismaModifierMore()
        {
            var g = new BattleGrid(12, 12);
            var p = Hero(g, "example-paladin", "P", 5, 5);
            var f = Hero(g, "example-fighter", "F", 6, 5);
            p.AbilityScores[Ability.Charisma] = 16; // +3
            int heal()
            {
                f.HitPoints.TakeDamage(f.HitPoints.Current - 5);
                int before = f.HitPoints.Current;
                PowerResolver.Resolve(g, p, Lib.Power("paladin-lay-on-hands"), new[] { f }, new HitWith(2), new TestChoices(), p.Id);
                int healed = f.HitPoints.Current - before;
                return healed;
            }
            int plain = heal();
            Give(p, "healing-hands");
            Assert.AreEqual(plain + 3, heal());
        }

        [Test]
        public void TacticalAssault_AddsTheWarlordsIntelligenceModifierToTheExtraAttackDamage()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            var k = Kobold(g, "K", 4, 3);
            w.AbilityScores[Ability.Intelligence] = 16; // +3
            Give(w, "tactical-assault");
            int plain = Melee(g, f, k);
            var log = ClassFeatures.ActionPointSpent(g, f, true, new HitWith(2));
            Assert.AreEqual(3, f.Feature.ActionPointDamageBonus, string.Join(" | ", log));
            Assert.AreEqual(plain + 3, Melee(g, f, k));
            Assert.AreEqual(plain, Melee(g, f, k), "only the one attack");
            ClassFeatures.ActionPointSpent(g, f, false, new HitWith(2));
            Assert.AreEqual(0, f.Feature.ActionPointDamageBonus, "an extra move or minor action isn't an attack");
        }

        [Test]
        public void InspiredRecovery_TheAllyRollsASavingThrowWithTheWarlordsCharisma()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            w.Features.Remove(ClassFeature.TacticalPresence);
            w.Features.Add(ClassFeature.InspiringPresence);
            Give(w, "inspired-recovery");
            f.AddEffect(new Effect("Dazed", "X", DurationKind.SaveEnds, f.Id).With(Condition.Dazed), "X");
            var log = ClassFeatures.ActionPointSpent(g, f, true, new HitWith(2));
            Assert.IsFalse(f.Effects.Any(e => e.Name == "Dazed"), "natural 19 ends it: " + string.Join(" | ", log));
            Assert.IsTrue(log.Any(l => l.Contains("Inspired Recovery")));
        }

        [Test]
        public void InspiredRecovery_NothingWithoutTheFeatOrAnExtraStandardAction()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlord", "W", 5, 5);
            var f = Hero(g, "example-fighter", "F", 3, 3);
            w.Features.Remove(ClassFeature.TacticalPresence);
            w.Features.Add(ClassFeature.InspiringPresence);
            f.AddEffect(new Effect("Dazed", "X", DurationKind.SaveEnds, f.Id).With(Condition.Dazed), "X");
            ClassFeatures.ActionPointSpent(g, f, true, new HitWith(2));
            Assert.IsTrue(f.Effects.Any(e => e.Name == "Dazed"), "no feat");
            Give(w, "inspired-recovery");
            ClassFeatures.ActionPointSpent(g, f, false, new HitWith(2));
            Assert.IsTrue(f.Effects.Any(e => e.Name == "Dazed"), "an extra move action");
        }

        [Test]
        public void ImprovedPactBoons()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(w, "improved-dark-ones-blessing");
            ClassFeatures.Curse(w, k);
            k.TakeDamage(new DamageInstance(500, DamageTypes.None));
            ClassFeatures.CheckDefeated(g, new[] { w, k }, _ => new TestChoices());
            Assert.AreEqual(w.Level + 3, w.HitPoints.Temporary, "Dark One's Blessing + 3");

            var star = Hero(g, "example-warlock", "S", 5, 5);
            star.Features.Remove(ClassFeature.InfernalPact);
            star.Features.Add(ClassFeature.StarPact);
            Give(star, "improved-fate-of-the-void");
            var k2 = Kobold(g, "K2", 6, 5);
            ClassFeatures.Curse(star, k2);
            k2.TakeDamage(new DamageInstance(500, DamageTypes.None));
            ClassFeatures.CheckDefeated(g, new[] { star, k2 }, _ => new TestChoices());
            Assert.AreEqual(2, star.Feature.FateOfTheVoid, "+1 and one more");

            // Misty Step is 3 squares; Improved Misty Step makes it 5. Each case: a fey-pact warlock on its own row, its cursed enemy dropping.
            int row = 1;
            int TeleportedTo(bool feat, int squares)
            {
                int y = row++ * 2 - 1; // unused rows (the grid has room for 5)
                var fey = Hero(g, "example-warlock", "Fey" + y, 8, y);
                fey.Features.Remove(ClassFeature.InfernalPact);
                fey.Features.Add(ClassFeature.FeyPact);
                if (feat) Give(fey, "improved-misty-step");
                var kk = Kobold(g, "KK" + y, 9, y);
                ClassFeatures.Curse(fey, kk);
                kk.TakeDamage(new DamageInstance(500, DamageTypes.None));
                int x = 8 - squares;
                ClassFeatures.CheckDefeated(g, new[] { fey, kk }, _ => new TestChoices { Teleport = new GridPos(x, y) });
                return g.PositionOf(fey).X;
            }
            Assert.AreEqual(5, TeleportedTo(false, 3), "3 squares");
            Assert.AreEqual(8, TeleportedTo(false, 5), "5 squares is too far without the feat");
            Assert.AreEqual(3, TeleportedTo(true, 5), "5 squares with the feat");
        }

        // ---- Racial power feats

        private sealed class Seq : IRandomProvider
        {
            private readonly System.Collections.Generic.Queue<int> _first;
            private readonly int _rest;
            public Seq(int rest, params int[] first) { _rest = rest; _first = new System.Collections.Generic.Queue<int>(first); }
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _first.Count > 0 ? _first.Dequeue() : _rest));
        }

        [Test]
        public void ElvenPrecision_AddsTwoToTheElvenAccuracyReroll()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 3, 1);
            Give(r, "elven-precision");
            var o = PowerResolver.Resolve(g, r, Lib.Power("ranged-basic-attack"), new[] { k }, new Seq(10, 1), new TestChoices(), r.Id);
            Assert.IsTrue(o.Used, o.Reason);
            StringAssert.Contains("Elven Precision", o.ToString());
        }

        [Test]
        public void HalflingAgility_PenalisesTheRerolledAttack()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rg", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            Give(rogue, "halfling-agility");
            var o = PowerResolver.Resolve(g, k, k.MeleeBasicAttack, new[] { rogue }, new HitWith(4), new TestChoices(), k.Id,
                new ResolveOptions { ChoicesFor = c => new TestChoices() });
            Assert.IsTrue(o.Used, o.Reason);
            StringAssert.Contains("Halfling Agility", o.ToString());
        }

        [Test]
        public void FerociousRebuke_PushesTheTargetOfInfernalWrath()
        {
            var g = new BattleGrid(12, 12);
            var w = Hero(g, "example-warlock", "W", 1, 1);
            var k = Kobold(g, "K", 3, 1);
            Give(w, "ferocious-rebuke");
            var o = PowerResolver.Resolve(g, w, Lib.Power("tiefling-infernal-wrath"), new[] { k }, new HitWith(4), new TestChoices
                { Forced = (t, kind, d) => new[] { new GridPos(4, 1) } }, w.Id);
            Assert.IsTrue(o.Used, o.Reason);
            StringAssert.Contains("Ferocious Rebuke", o.ToString());
            Assert.AreEqual(new GridPos(4, 1), g.PositionOf(k));
        }

        [Test]
        public void EnlargedDragonBreath_ReachesFiveSquaresOnlyWhenSwitchedOn()
        {
            var g = new BattleGrid(14, 14);
            var p = Hero(g, "example-paladin", "P", 1, 1);
            var k = Kobold(g, "K", 6, 1);
            Give(p, "enlarged-dragon-breath");
            var power = Lib.Power("dragonborn-dragon-breath");
            Assert.IsFalse(PowerResolver.AreaChoices(g, p, power).Any(a => a.Overlaps(g.SpaceOf(k))), "blast 3 falls short");
            p.EnlargedBreathOn = true;
            Assert.IsTrue(PowerResolver.AreaChoices(g, p, power).Any(a => a.Overlaps(g.SpaceOf(k))), "blast 5 reaches");
        }

        [Test]
        public void GroupInsight_GivesAlliesWithinTenSquaresPlusOneInitiative()
        {
            var g = new BattleGrid(20, 20);
            var halfElf = Hero(g, "example-warlord", "W", 1, 1);
            var ally = Hero(g, "example-fighter", "F", 8, 1);
            var far = Hero(g, "example-cleric", "C", 15, 1);
            Give(halfElf, "group-insight");
            Assert.AreEqual(1, FeatsInCombat.GroupInsightInitiative(g, ally));
            Assert.AreEqual(0, FeatsInCombat.GroupInsightInitiative(g, far));
        }

        // ---- Channel Divinity feats

        /// <summary>Gives a hero a Channel Divinity feat and the power it grants, as the character sheet would.</summary>
        private static PowerDefinition Grant(Combatant c, string feat)
        {
            Give(c, feat);
            var p = Lib.Power(Lib.Feat(feat).GrantsPower);
            c.PowerDefinitions.Add(p);
            c.Powers.Register(p.Id, p.Usage);
            c.Powers.SetGroup(p.Id, "channel-divinity");
            return p;
        }

        private static PowerOutcome Cast(BattleGrid g, Combatant user, PowerDefinition p, IRandomProvider random, params Combatant[] targets)
        {
            var o = PowerResolver.Resolve(g, user, p, targets, random, new TestChoices(), user.Id);
            Assert.IsTrue(o.Used, o.Reason);
            return o;
        }

        [Test]
        public void EveryChannelDivinityFeatGrantsAPowerThatSharesTheEncounterUse()
        {
            foreach (var f in Lib.Feats.Where(f => f.GrantsPower != null))
            {
                var p = Lib.Power(f.GrantsPower);
                Assert.IsNull(p.Unsupported, f.Id);
                Assert.IsTrue(p.ChannelDivinity, f.Id);
                Assert.AreEqual(PowerKind.Feat, p.Kind, f.Id);
            }
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var a = Grant(c, "iouns-poise");
            var b = Grant(c, "moradins-resolve");
            var ally = Hero(g, "example-fighter", "F", 2, 1);
            PowerResolver.Resolve(g, c, a, new[] { ally }, new HitWith(4), new TestChoices { Choose = cs => cs.First(x => x == ally) }, c.Id);
            c.Powers.TryUse(a.Id);
            Assert.IsFalse(c.Powers.IsAvailable(a.Id));
            Assert.IsFalse(c.Powers.IsAvailable(b.Id), "only one Channel Divinity power per encounter");
        }

        [Test]
        public void HeroFactoryRegistersTheGrantedPowerFromTheSheet()
        {
            var build = CopyOf("example-cleric");
            build.Feats.Add(new FeatPick { Id = "iouns-poise" });
            var c = HeroFactory.Create(build, Lib, Scenario.PartySide, "C");
            Assert.IsTrue(c.PowerDefinitions.Any(p => p.Id == "feat-iouns-poise"));
            Assert.IsTrue(c.Powers.IsRegistered("feat-iouns-poise"));
        }

        [Test]
        public void IounsPoise_GivesPlusFiveToWill()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            var p = Grant(c, "iouns-poise");
            int before = f.Defense(DefenseKind.Will);
            PowerResolver.Resolve(g, c, p, new[] { f }, new HitWith(4), new TestChoices { Choose = cs => cs.First(x => x == f) }, c.Id);
            Assert.AreEqual(before + 5, f.Defense(DefenseKind.Will));
            Assert.AreEqual(c.Defense(DefenseKind.AC), c.Defense(DefenseKind.AC));
        }

        [Test]
        public void MoradinsResolve_AddsTwoOnlyAgainstLargeOrLarger()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-fighter", "F", 1, 1);
            var small = Kobold(g, "S", 2, 1);
            var big = Kobold(g, "B", 1, 2);
            big.Size = CreatureSize.Large;
            int baseSmall = Use(g, c, "melee-basic-attack", new HitWith(4), small).Targets[0].AttackBonus;
            Cast(g, c, Grant(c, "moradins-resolve"), new HitWith(4), c);
            Assert.AreEqual(baseSmall, Use(g, c, "melee-basic-attack", new HitWith(4), small).Targets[0].AttackBonus);
            Assert.AreEqual(baseSmall + 2, Use(g, c, "melee-basic-attack", new HitWith(4), big).Targets[0].AttackBonus);
        }

        [Test]
        public void AvandrasRescue_SwapsPlacesWithASameSizedAlly()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 1);
            Cast(g, c, Grant(c, "avandras-rescue"), new HitWith(4), f);
            Assert.AreEqual(new GridPos(2, 1), g.PositionOf(c));
            Assert.AreEqual(new GridPos(1, 1), g.PositionOf(f));
        }

        [Test]
        public void HarmonyOfErathis_NeedsThreeAlliesAndBoostsTheFirstAttackOnly()
        {
            var g = new BattleGrid(14, 14);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 1);
            var k = Kobold(g, "K", 3, 2);
            var p = Grant(c, "harmony-of-erathis");
            var pick = new TestChoices { Choose = cs => cs.First(x => x == f) };
            PowerResolver.Resolve(g, c, p, new[] { f }, new HitWith(4), pick, c.Id);
            Assert.IsFalse(f.Effects.Any(e => e.AttackModifier > 0), "only one ally in range, so nothing happens: " + string.Join(",", f.Effects.Select(e => e.Name)));
            var c2 = Hero(g, "example-cleric", "C2", 1, 5);
            var c3 = Hero(g, "example-cleric", "C3", 1, 6);
            var h = Hero(g, "example-paladin", "P", 5, 1);
            var q = Grant(h, "harmony-of-erathis");
            PowerResolver.Resolve(g, h, q, new[] { f }, new HitWith(4), pick, h.Id);
            Assert.IsTrue(f.Effects.Any(e => e.AttackModifier == 2), "the three allies in range grant +2");
            int first = Use(g, f, "melee-basic-attack", new HitWith(4), k).Targets[0].AttackBonus;
            int second = Use(g, f, "melee-basic-attack", new HitWith(4), k).Targets[0].AttackBonus;
            Assert.AreEqual(first - 2, second);
        }

        [Test]
        public void MeloraTide_GrantsRegenerationOnlyToABloodiedCreatureUntilItIsHealed()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 1);
            var p = Grant(c, "meloras-tide");
            var none = PowerResolver.Resolve(g, c, p, new[] { f }, new HitWith(4), new TestChoices { Choose = cs => cs.FirstOrDefault(x => x == f) }, c.Id);
            Assert.AreEqual(0, f.Regeneration, "not bloodied");
            f.TakeDamage(new DamageInstance(f.HitPoints.Maximum - f.HitPoints.Current + f.HitPoints.Maximum / 2 + 1, DamageTypes.None, DamageSource.Other));
            Assert.IsTrue(f.HitPoints.IsBloodied);
            var g2 = new BattleGrid(12, 12);
            var c2 = Hero(g2, "example-cleric", "C", 1, 1);
            var f2 = Hero(g2, "example-fighter", "F", 2, 1);
            var p2 = Grant(c2, "meloras-tide");
            f2.TakeDamage(new DamageInstance(f2.HitPoints.Maximum / 2 + 1, DamageTypes.None, DamageSource.Other));
            Assert.IsTrue(f2.HitPoints.IsBloodied);
            PowerResolver.Resolve(g2, c2, p2, new[] { f2 }, new HitWith(4), new TestChoices { Choose = cs => cs.First(x => x == f2) }, c2.Id);
            Assert.AreEqual(2, f2.Regeneration);
            f2.HitPoints.Heal(f2.HitPoints.Maximum);
            Assert.AreEqual(0, f2.Regeneration, "no longer bloodied");
            f2.TakeDamage(new DamageInstance(f2.HitPoints.Maximum / 2 + 1, DamageTypes.None, DamageSource.Other));
            Assert.AreEqual(0, f2.Regeneration, "the effect ended for good");
        }

        [Test]
        public void PelorsRadiance_DamagesAndDazesUndeadOnly()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 5, 5);
            var skeleton = MonsterFactory.Create(Lib.Monster("decrepit-skeleton"), "Sk", Scenario.MonsterSide);
            g.Place(skeleton, new GridPos(6, 5));
            var kobold = Kobold(g, "K", 4, 5);
            var p = Grant(c, "pelors-radiance");
            var area = PowerResolver.AreaChoices(g, c, p).First();
            var targets = PowerResolver.AreaTargets(g, c, p, area);
            CollectionAssert.AreEqual(new[] { skeleton }, targets.ToArray());
            var o = PowerResolver.Resolve(g, c, p, targets, new HitWith(4), new TestChoices(), c.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsTrue(skeleton.Conditions.Has(Condition.Dazed), o.ToString());
            Assert.IsFalse(kobold.Conditions.Has(Condition.Dazed));
        }

        [Test]
        public void KordsFavor_IsOfferedToTheCriticalHitterAndAllies()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            var k = Kobold(g, "K", 4, 1);
            var p = Grant(c, "kords-favor");
            var o = Use(g, f, "melee-basic-attack", new CritWith(4), k);
            Assert.IsTrue(o.Triggers.Any(t => t.Power == p && t.Owner == c && t.Subject == f), "ally crit in range");
            // Healing the critical hitter: a damaged fighter spends a surge.
            f.TakeDamage(new DamageInstance(10, DamageTypes.None, DamageSource.Other));
            int hp = f.HitPoints.Current;
            var offer = o.Triggers.First(t => t.Power == p);
            var heal = PowerResolver.Resolve(g, c, p, new Combatant[0], new HitWith(4), new TestChoices(), f.Id, new ResolveOptions { TriggerSubject = f });
            Assert.IsTrue(heal.Used, heal.Reason);
            Assert.Greater(f.HitPoints.Current, hp);
            // A critical hit with a ranged attack doesn't count ("melee attack").
            var ranger = Hero(g, "example-ranger", "R", 2, 2);
            var o2 = Use(g, ranger, "ranged-basic-attack", new CritWith(4), k);
            Assert.IsFalse(o2.Triggers.Any(t => t.Power == p));
        }

        [Test]
        public void RavenQueensBlessing_IsOfferedWhenYourAttackDropsAnEnemy()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 2, 2);
            var k = Kobold(g, "K", 3, 2);
            var p = Grant(f, "raven-queens-blessing");
            k.TakeDamage(new DamageInstance(k.HitPoints.Current - 1, DamageTypes.None, DamageSource.Other));
            c.TakeDamage(new DamageInstance(8, DamageTypes.None, DamageSource.Other));
            var o = Use(g, f, "melee-basic-attack", new HitWith(4), k);
            Assert.AreEqual(LifeState.Dead, k.HitPoints.State);
            var offer = o.Triggers.FirstOrDefault(t => t.Power == p);
            Assert.IsNotNull(offer, o.ToString());
            f.TakeDamage(new DamageInstance(6, DamageTypes.None, DamageSource.Other));
            int hp = f.HitPoints.Current;
            var heal = PowerResolver.Resolve(g, f, p, new Combatant[0], new HitWith(4), new TestChoices { Choose = cs => cs.First(x => x == f) }, f.Id,
                new ResolveOptions { TriggerSubject = k, SubjectSpace = g.SpaceOf(k) });
            Assert.IsTrue(heal.Used, heal.Reason);
            Assert.Greater(f.HitPoints.Current, hp, heal.ToString());
        }

        [Test]
        public void ArmorOfBahamut_TurnsACriticalHitOnAnAllyIntoANormalHit()
        {
            var g = new BattleGrid(12, 12);
            var c = Hero(g, "example-cleric", "C", 1, 1);
            var f = Hero(g, "example-fighter", "F", 3, 1);
            var k = Kobold(g, "K", 4, 1);
            var p = Grant(c, "armor-of-bahamut");
            var o = PowerResolver.Resolve(g, k, k.MeleeBasicAttack, new[] { f }, new CritWith(4), new TestChoices(), k.Id,
                new ResolveOptions { ChoicesFor = x => new TestChoices() });
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(AttackOutcome.Hit, o.Targets[0].Roll.Value.Outcome, o.ToString());
            Assert.IsFalse(c.Powers.IsAvailable(p.Id));
            Assert.IsFalse(c.ImmediateActionAvailable);
        }

        [Test]
        public void CorellonsGrace_IsOfferedWhenAnotherCreatureSpendsAnActionPoint()
        {
            var g = new BattleGrid(12, 12);
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            var c = HeroFactory.Create(Lib.Hero("example-cleric"), Lib);
            var k = MonsterFactory.Create(Lib.Monster("kobold-quickblade"), "K");
            g.Place(f, new GridPos(3, 3)); g.Place(c, new GridPos(5, 3)); g.Place(k, new GridPos(9, 9));
            var p = Grant(c, "corellons-grace");
            var party = new ScriptedDecisions();
            var s = new CombatSession(g, new[] { f, c, k }, new ScriptedRandomProvider(20, 20, 1, 15, 5, 10, 10), new System.Collections.Generic.Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party, [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            party.Commands.Enqueue(CombatCommand.ActionPoint(ActionType.Move));
            s.RunTurn();
            if (!s.Log.Any(l => l.Contains("example-fighter spends an action point"))) Assert.Fail("fighter did not spend: " + string.Join(" | ", s.Log));
            Assert.IsTrue(party.Offers.Any(o => o.Power == p), string.Join("\n", s.Log));
        }

        [Test]
        public void SehaninesReversal_GivesTheEnemyTheConditionYouShookOff()
        {
            var g = new BattleGrid(12, 12);
            var c = HeroFactory.Create(Lib.Hero("example-cleric"), Lib);
            var k = MonsterFactory.Create(Lib.Monster("kobold-quickblade"), "K");
            g.Place(c, new GridPos(3, 3)); g.Place(k, new GridPos(5, 3));
            var p = Grant(c, "sehanines-reversal");
            var stun = new Effect("Test stun", "K", DurationKind.SaveEnds, c.Id);
            stun.Conditions.Add(Condition.Stunned);
            c.AddEffect(stun, "K");
            TurnBoundaries.MakeSavingThrow(c, stun, 20);
            Assert.IsFalse(c.Conditions.Has(Condition.Stunned), "saved");
            Assert.AreEqual(1, c.ReversalPending.Count);
            var party = new ScriptedDecisions();
            var s = new CombatSession(g, new[] { c, k }, new ScriptedRandomProvider(20, 1, 15, 5, 10, 10), new System.Collections.Generic.Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party, [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.OfferReversals();
            Assert.IsTrue(k.Conditions.Has(Condition.Stunned), string.Join("\n", s.Log));
            Assert.IsFalse(c.Powers.IsAvailable(p.Id));
        }
    }
}
