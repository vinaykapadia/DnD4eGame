using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Brief 07 §6.3, §7; 02 "Choosing Targets (RC pp. 105–108)", "Areas of Effect (RC pp. 108–110)".
    public class PowerEngineTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        private static Combatant Kobold(BattleGrid g, string name, int x, int y)
        {
            var k = MonsterFactory.Create(Lib.Monster("kobold-tunneler"), name, "monsters");
            g.Place(k, new GridPos(x, y));
            return k;
        }

        [Test]
        public void CloseBlast_ChoicesAreTheSixteenAdjacentSquares_AndTargetsFollowTheArea()
        {
            var g = new BattleGrid(12, 12);
            var wiz = HeroFactory.Create(Lib.Hero("example-wizard"), Lib);
            g.Place(wiz, new GridPos(5, 5));
            var thunderwave = Lib.Power("wizard-thunderwave");
            Assert.IsNull(thunderwave.Unsupported, thunderwave.Unsupported);
            Assert.AreEqual(16, PowerResolver.AreaChoices(g, wiz, thunderwave).Count, "a blast 3 against a 1-square creature");
            var a = Kobold(g, "A", 6, 5);
            var b = Kobold(g, "B", 8, 6);
            Kobold(g, "C", 9, 5);
            var area = new GridRect(6, 4, 3, 3);
            CollectionAssert.AreEquivalent(new[] { a, b }, PowerResolver.AreaTargets(g, wiz, thunderwave, area));
            Assert.IsNotNull(PowerResolver.CheckUse(g, wiz, thunderwave, new[] { a }, area), "each creature in the blast");
            Assert.IsNotNull(PowerResolver.CheckUse(g, wiz, thunderwave, new[] { a, b }, new GridRect(7, 4, 3, 3)), "not adjacent");

            var pushes = new List<int>();
            var choices = new TestChoices { Forced = (t, k, d) => { pushes.Add(d); return new List<GridPos>(); } };
            var outcome = PowerResolver.Resolve(g, wiz, thunderwave, new[] { a, b }, new ScriptedRandomProvider(19, 3, 19, 3), choices,
                wiz.Id, new ResolveOptions { Area = area });
            Assert.IsTrue(outcome.Used, outcome.Reason);
            Assert.IsTrue(outcome.Targets.All(t => t.Hit), outcome.ToString());
            CollectionAssert.AreEqual(new[] { 2, 2 }, pushes, "push equal to the Wisdom modifier (Wis 14)");
        }

        [Test]
        public void AreaBurst_CanIncludeTheUser_CloseBurstCant()
        {
            var g = new BattleGrid(12, 12);
            var wiz = HeroFactory.Create(Lib.Hero("example-wizard"), Lib);
            g.Place(wiz, new GridPos(5, 5));
            var a = Kobold(g, "A", 6, 5);
            var burst = Lib.Power("wizard-scorching-burst");
            var area = Targeting.AreaBurst(new GridPos(5, 5), 1);
            CollectionAssert.AreEquivalent(new[] { wiz, a }, PowerResolver.AreaTargets(g, wiz, burst, area), "each creature, you included");
            Assert.IsNull(PowerResolver.CheckUse(g, wiz, burst, new[] { wiz, a }, area));
            Assert.IsNotNull(PowerResolver.CheckUse(g, wiz, burst, new[] { a }, Targeting.AreaBurst(new GridPos(5, 0), 11)), "not a valid burst");
        }

        [Test]
        public void SpinningSweep_KnocksProne()
        {
            var g = new BattleGrid(10, 10);
            var f = HeroFactory.Create(Lib.Hero("example-fighter"), Lib);
            g.Place(f, new GridPos(3, 3));
            var a = Kobold(g, "A", 4, 3);
            var sweep = Lib.Power("fighter-spinning-sweep");
            Assert.IsNull(sweep.Unsupported, sweep.Unsupported);
            var outcome = PowerResolver.Resolve(g, f, sweep, new[] { a }, new ScriptedRandomProvider(19, 5), new TestChoices(), f.Id,
                new ResolveOptions { Area = Targeting.CloseBurst(g, f, 1) });
            Assert.IsTrue(outcome.Used, outcome.Reason);
            Assert.IsTrue(a.Conditions.Has(Condition.Prone), outcome.ToString());
        }

        [Test]
        public void AttackAbility_UsesTheCreationChoice_OrTheBetterModifier()
        {
            var lock_ = HeroFactory.Create(Lib.Hero("example-warlock"), Lib);
            var blast = Lib.Power("warlock-eldritch-blast");
            Assert.AreEqual(Ability.Constitution, PowerResolver.AttackAbility(lock_, blast), "chosen at creation");
            lock_.PowerChoices.Clear();
            lock_.AbilityScores[Ability.Charisma] = 20;
            Assert.AreEqual(Ability.Charisma, PowerResolver.AttackAbility(lock_, blast), "no choice: the better modifier");
        }

        [Test]
        public void WeaponRequirements_FollowTheWieldedWeapon()
        {
            var rogue = HeroFactory.Create(Lib.Hero("example-rogue"), Lib);
            Assert.IsNull(PowerResolver.RequirementUnmet(rogue, RequirementKind.LightBlade), "dagger");
            Assert.IsNull(PowerResolver.RequirementUnmet(rogue, RequirementKind.CrossbowLightThrownOrSling), "a dagger is light thrown");
            Assert.IsNotNull(PowerResolver.RequirementUnmet(rogue, RequirementKind.TwoMeleeWeapons));
            rogue.MainWeapon = Lib.Weapon("club");
            Assert.IsNotNull(PowerResolver.RequirementUnmet(rogue, RequirementKind.LightBlade));
            Assert.IsNull(Lib.Power("rogue-piercing-strike").Unsupported, "imported with its requirement");
            Assert.IsTrue(Lib.Power("wizard-magic-missile").BasicAttack, "usable as a ranged basic attack");
        }

        [Test]
        public void DefenseModifier_CanApplyToOneDefense()
        {
            var c = new Combatant("C", new HitPoints(20, false, 0));
            int will = c.Defense(DefenseKind.Will), ac = c.Defense(DefenseKind.AC);
            c.AddEffect(new Effect("x", "src", DurationKind.UntilRemoved, null) { DefenseModifier = -2, DefenseOnly = DefenseKind.Will }, null);
            Assert.AreEqual(will - 2, c.Defense(DefenseKind.Will));
            Assert.AreEqual(ac, c.Defense(DefenseKind.AC));
        }
    }
}
