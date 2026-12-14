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
    /// Weapons in hand (Brief 08 G11, G12): drawing, sheathing, dropping, picking up, loading, thrown weapons and
    /// improvised melee attacks. Ref: 02_combat_and_conditions.md "Manipulating Objects (RC pp. 244–246)";
    /// 06_equipment_and_magic_items/01_mundane_equipment.md weapon properties and improvised weapons.
    /// </summary>
    public class HandsTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private sealed class SameRoll : IRandomProvider
        {
            private readonly int _value;
            public SameRoll(int value) => _value = value;
            public int NextInclusive(int min, int max) => Math.Max(min, Math.Min(max, _value));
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
            return k;
        }

        [Test]
        public void HeroesStartHoldingTheirMeleeWeapons_TheRangedWeaponStowed()
        {
            var g = new BattleGrid(10, 10);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            Assert.AreEqual("dagger", rogue.MainWeapon.Id);
            Assert.IsNull(rogue.OffHandWeapon);
            Assert.AreEqual(new[] { "sling" }, rogue.Stowed.Select(w => w.Id).ToArray());
        }

        [Test]
        public void DrawingNeedsAFreeHand()
        {
            var g = new BattleGrid(10, 10);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var sword = r.Stowed.Single();
            Assert.IsNotNull(Hands.WhyCannotDraw(r, sword), "the longbow fills both hands");
            var dropped = Hands.Drop(r, HandSlot.Main, g);
            Assert.AreEqual(new GridPos(1, 1), dropped.Position);
            Assert.IsNull(r.MainWeapon);
            Hands.Draw(r, sword);
            Assert.AreEqual(sword, r.MainWeapon);
            Assert.IsNotNull(Hands.WhyCannotPickUp(r, dropped, g), "a longbow needs both hands");
            Hands.Sheathe(r, HandSlot.Main);
            Assert.IsNull(Hands.WhyCannotPickUp(r, dropped, g));
            Hands.PickUp(r, dropped, g);
            Assert.AreEqual("longbow", r.MainWeapon.Id);
            Assert.IsEmpty(g.Items);
        }

        [Test]
        public void PickingUp_InReachOrOwnSpace_NotFromAnEnemysSpace()
        {
            var g = new BattleGrid(10, 10);
            var f = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 3, 1);
            Hands.Sheathe(f, HandSlot.Main);
            var far = new GroundItem(Lib.Weapon("dagger"), new GridPos(5, 5));
            var under = new GroundItem(Lib.Weapon("dagger"), new GridPos(3, 1));
            var near = new GroundItem(Lib.Weapon("dagger"), new GridPos(2, 2));
            g.Items.AddRange(new[] { far, under, near });
            Assert.IsNotNull(Hands.WhyCannotPickUp(f, far, g), "out of reach");
            f.Reach = 2;
            Assert.IsNotNull(Hands.WhyCannotPickUp(f, under, g), "in the kobold's space");
            Assert.IsNull(Hands.WhyCannotPickUp(f, near, g));
        }

        [Test]
        public void Session_DrawIsAMinorAction_DropIsFree()
        {
            var g = new BattleGrid(10, 10);
            var r = HeroFactory.Create(Lib.Hero("example-ranger"), Lib, Scenario.PartySide, "R");
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), "K", Scenario.MonsterSide);
            g.Place(r, new GridPos(1, 1));
            g.Place(k, new GridPos(8, 8));
            var party = new ScriptedDecisions();
            var s = new CombatSession(g, new[] { r, k }, new ScriptedRandomProvider(20, 1, 10, 10, 10), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = party,
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            var sword = r.Stowed.Single();
            party.Commands.Enqueue(CombatCommand.Drop(HandSlot.Main));
            party.Commands.Enqueue(CombatCommand.Draw(sword));
            party.Commands.Enqueue(CombatCommand.Sheathe(HandSlot.Main)); // a second minor action: the move action stands in
            party.Commands.Enqueue(CombatCommand.Draw(sword));            // and the standard action
            party.Commands.Enqueue(CombatCommand.Sheathe(HandSlot.Main)); // nothing left
            s.RunTurn();
            Assert.AreEqual(1, party.Refusals.Count, string.Join("\n", party.Refusals));
            StringAssert.Contains("no minor action left", party.Refusals[0]);
            Assert.AreEqual(sword, r.MainWeapon);
            Assert.AreEqual("longbow", g.Items.Single().Weapon.Id);
        }

        [Test]
        public void ComputerRogue_PutsAwayItsDaggerAndDrawsItsSling_WhenEnemiesAreFar()
        {
            var g = new BattleGrid(20, 6);
            var rogue = HeroFactory.Create(Lib.Hero("example-rogue"), Lib, Scenario.PartySide, "Rogue");
            var k = MonsterFactory.Create(Lib.Monster("kobold-dragonshield"), "K", Scenario.MonsterSide);
            g.Place(rogue, new GridPos(1, 1));
            g.Place(k, new GridPos(12, 1));
            var ai = new TacticalAI();
            var s = new CombatSession(g, new[] { rogue, k }, new ScriptedRandomProvider(20, 1, 15, 3, 3, 3, 3, 3), new Dictionary<string, ICombatDecisions>
            {
                [Scenario.PartySide] = ai,
                [Scenario.MonsterSide] = new ScriptedDecisions(),
            });
            s.Start();
            s.RunTurn();
            Assert.AreEqual("sling", rogue.MainWeapon?.Id, string.Join("\n", s.Log));
            Assert.AreEqual(new[] { "dagger" }, rogue.Stowed.Select(w => w.Id).ToArray());
            Assert.IsEmpty(g.Items, "nothing thrown or dropped");
        }

        [Test]
        public void Sling_NeedsTheOtherHandFreeToLoad()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var k = Kobold(g, "K", 7, 1);
            var sling = rogue.Stowed.Single();
            Hands.Draw(rogue, sling);
            Assert.AreEqual(sling, rogue.OffHandWeapon);
            var flourish = Lib.Power("rogue-sly-flourish");
            StringAssert.Contains("free hand to load", Hands.CannotShoot(rogue, sling));
            Hands.Sheathe(rogue, HandSlot.Main); // the sling becomes the main weapon
            Assert.AreEqual(sling, rogue.MainWeapon);
            Assert.IsNull(Hands.CannotShoot(rogue, sling));
            Assert.IsNull(PowerResolver.CheckUse(g, rogue, flourish, new[] { k }));
        }

        [Test]
        public void Crossbow_MustBeLoadedBeforeEachPower()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var k = Kobold(g, "K", 7, 1);
            Hands.Sheathe(rogue, HandSlot.Main);
            rogue.Stowed.Add(Lib.Weapon("crossbow"));
            Hands.Draw(rogue, Lib.Weapon("crossbow"));
            var basic = Lib.Power("ranged-basic-attack");
            StringAssert.Contains("isn't loaded", PowerResolver.CheckUse(g, rogue, basic, new[] { k }));
            Hands.Load(rogue);
            Assert.IsNull(PowerResolver.CheckUse(g, rogue, basic, new[] { k }));
            var o = PowerResolver.Resolve(g, rogue, basic, new[] { k }, new SameRoll(10), new TestChoices(), rogue.Id);
            Assert.IsTrue(o.Used, o.Reason);
            StringAssert.Contains("isn't loaded", PowerResolver.CheckUse(g, rogue, basic, new[] { k }));
        }

        [Test]
        public void ThrownDagger_LandsByTheTarget_ThenTheRogueFightsUnarmed()
        {
            var g = new BattleGrid(12, 12);
            var rogue = Hero(g, "example-rogue", "Rogue", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            var o = PowerResolver.Resolve(g, rogue, Lib.Power("ranged-basic-attack"), new[] { k }, new SameRoll(10), new TestChoices(), rogue.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.IsNull(rogue.MainWeapon);
            var item = g.Items.Single();
            Assert.AreEqual("dagger", item.Weapon.Id);
            Assert.AreEqual(new GridPos(5, 1), item.Position);
            Assert.AreEqual("unarmed-attack", PowerResolver.MeleeAttackWeapon(rogue).Id);
        }

        [Test]
        public void HeavyThrown_RangedBasicAttackUsesStrength()
        {
            var g = new BattleGrid(12, 12);
            var f = Hero(g, "example-fighter", "F", 1, 1);
            var k = Kobold(g, "K", 5, 1);
            Hands.Sheathe(f, HandSlot.Main);
            f.Stowed.Add(Lib.Weapon("handaxe"));
            Hands.Draw(f, Lib.Weapon("handaxe"));
            int bonus = PowerResolver.AttackBonus(f, Lib.Power("ranged-basic-attack"), new ResolveOptions { Ranged = true });
            Assert.IsTrue(f.Has(ClassFeature.FighterWeaponTalentOneHanded));
            Assert.AreEqual(f.AbilityModifier(Ability.Strength) + Lib.Weapon("handaxe").ProficiencyBonus + 1, bonus, "Strength, proficiency, +1 Fighter Weapon Talent");
        }

        [Test]
        public void BowInMelee_IsAnImprovisedTwoHandedWeapon()
        {
            var g = new BattleGrid(12, 12);
            var r = Hero(g, "example-ranger", "R", 1, 1);
            var k = Kobold(g, "K", 2, 1);
            var o = PowerResolver.Resolve(g, r, Lib.Power("melee-basic-attack"), new[] { k }, new SameRoll(19), new TestChoices(), r.Id);
            Assert.IsTrue(o.Used, o.Reason);
            Assert.AreEqual(r.AbilityModifier(Ability.Strength), o.Targets[0].AttackBonus, "no proficiency bonus");
            Assert.AreEqual(8 + r.AbilityModifier(Ability.Strength), o.Targets[0].Damage.Sum(d => d.Final), "1d8 rolls 8");
        }
    }
}
