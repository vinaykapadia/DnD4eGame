using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Data;
using DnD4e.Core.Content;
using DnD4e.Core.Grid;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>Falling, water, air and light (01 "Vision and Light", "Suffocation"; 02 "Falling", "Aquatic Combat").</summary>
    public class PhbGapTests
    {
        private static Combatant Person(string id, int hp = 40, int surges = 2) => new Combatant(id, new HitPoints(hp, true, surges), false);

        [TestCase(5, 0)]
        [TestCase(10, 1)]
        [TestCase(39, 3)]
        [TestCase(900, 50)]
        public void Falling_IsOneD10PerTenFeet(int feet, int dice) => Assert.AreEqual(dice, Falling.Dice10(feet));

        [Test]
        public void Falling_AcrobaticsReducesByHalfTheCheck()
        {
            Assert.AreEqual(9, Falling.Reduced(20, 23));
            Assert.AreEqual(0, Falling.Reduced(5, 30));
        }

        [Test]
        public void Swimming_FailingByFiveSinks()
        {
            Assert.AreEqual(SwimOutcome.Swim, Swimming.Check(WaterState.Calm, 10));
            Assert.AreEqual(SwimOutcome.TreadWater, Swimming.Check(WaterState.Rough, 11));
            Assert.AreEqual(SwimOutcome.Sink, Swimming.Check(WaterState.Stormy, 15));
            Assert.AreEqual(-4, Swimming.AttackPenalty(firePower: true, weaponAttack: true, spearOrCrossbow: false));
            Assert.AreEqual(0, Swimming.AttackPenalty(false, true, true));
        }

        [Test]
        public void Suffocation_CostsSurgesThenHitPoints()
        {
            var hp = new HitPoints(40, true, 1);
            var air = new Suffocation();
            Assert.AreEqual(20, air.NextDc);
            Assert.AreEqual(0, air.Check(19, hp, 3));
            Assert.AreEqual(0, hp.SurgesRemaining);
            Assert.AreEqual(25, air.NextDc);
            Assert.AreEqual(3, air.Check(24, hp, 3));
            Assert.AreEqual(30, air.NextDc);
        }

        [Test]
        public void Light_ObscuresByVision_AndASourceLightsItsRadius()
        {
            var g = new BattleGrid(20, 5) { Ambient = LightLevel.Dark };
            var human = Person("human");
            var elf = Person("elf");
            elf.Vision = Vision.LowLight;
            var dwarfish = Person("delver");
            dwarfish.Vision = Vision.Darkvision;
            var square = new GridPos(10, 2);
            Assert.AreEqual(Obscurement.Total, g.ObscurementFor(human, square));
            Assert.AreEqual(Obscurement.Total, g.ObscurementFor(elf, square));
            Assert.AreEqual(Obscurement.None, g.ObscurementFor(dwarfish, square));
            g.Ambient = LightLevel.Dim;
            Assert.AreEqual(Obscurement.Light, g.ObscurementFor(human, square));
            Assert.AreEqual(Obscurement.None, g.ObscurementFor(elf, square));
            g.Ambient = LightLevel.Dark;
            human.LightRadius = 5;
            g.Place(human, new GridPos(6, 2));
            Assert.AreEqual(Obscurement.None, g.ObscurementFor(human, square), "4 squares from the torch");
            Assert.AreEqual(Obscurement.Total, g.ObscurementFor(human, new GridPos(13, 2)), "7 squares from the torch");
        }

        [Test]
        public void ForcedIntoAPit_FallsAndLandsProne_AndNobodyWalksIn()
        {
            var map = new MapDefinition { Id = "m", Rows = { "..p.." } };
            var g = map.Build();
            var victim = Person("v");
            var pusher = Person("p");
            g.Place(pusher, new GridPos(0, 0));
            g.Place(victim, new GridPos(1, 0));
            Assert.IsFalse(Movement.Validate(g, victim, new[] { new GridPos(2, 0) }, MoveMode.Walk).Legal);
            var path = new[] { new GridPos(2, 0) };
            var check = ForcedMovement.Validate(g, victim, ForcedMoveKind.Push, g.SpaceOf(pusher), 1, path);
            Assert.IsTrue(check.Legal, check.Reason);
            // A roll of 1 fails the saving throw; the next roll is the d10 of the fall.
            ForcedMovement.Apply(g, victim, check, path, new SequenceRandom(1, 7));
            Assert.AreEqual(new GridPos(2, 0), g.PositionOf(victim));
            Assert.AreEqual(33, victim.HitPoints.Current);
            Assert.IsTrue(victim.Conditions.Has(Condition.Prone));
        }

        private sealed class SequenceRandom : IRandomProvider
        {
            private readonly int[] _rolls;
            private int _next;
            public SequenceRandom(params int[] rolls) => _rolls = rolls;
            public int NextInclusive(int minInclusive, int maxInclusive) => _rolls[_next++];
        }
    }

    /// <summary>The PHB multiclass feats and power swaps (04_feats_multiclass_and_combat_styles.md, PHB pp. 208–209).</summary>
    public class MulticlassTests
    {
        private static ContentLibrary Lib => ContentLoadingTests.Library;

        [Test]
        public void TheElevenPhbMulticlassFeatsLoad()
        {
            Assert.AreEqual(8, Lib.Feats.Count(f => f.Multiclass != null && f.Source.Book == "PHB"));
            Assert.AreEqual(3, Lib.Feats.Count(f => f.Swap != null));
        }

        private static CharacterBuild Fighter(string feat, string choice)
        {
            var json = ContentWriter.Serialize(new { heroes = new[] { Lib.Hero("example-fighter") } });
            var b = ContentLoader.Parse(json).Heroes[0];
            b.Feats.RemoveAll(f => f.Id == "toughness");
            b.Feats.Add(new FeatPick { Id = feat, Choice = choice });
            return b;
        }

        [Test]
        public void InitiateOfTheFaith_GivesHealingWordOncePerDay_AndReligion()
        {
            var b = Fighter("initiate-of-the-faith", null);
            CollectionAssert.IsEmpty(CharacterRules.Validate(b, Lib));
            var sheet = CharacterSheet.Compute(b, Lib);
            Assert.AreEqual("cleric", sheet.SecondClass);
            CollectionAssert.Contains(sheet.TrainedSkills, "religion");
            CollectionAssert.Contains(sheet.Powers, "cleric-healing-word");
            Assert.AreEqual(PowerUsage.Daily, sheet.UsageOverrides["cleric-healing-word"]);
            CollectionAssert.Contains(sheet.ImplementIds, "holy-symbol");
        }

        [Test]
        public void WarriorOfTheWild_QuarriesOncePerEncounter_AndOffersSwaps()
        {
            var b = Fighter("warrior-of-the-wild", "nature");
            CollectionAssert.IsEmpty(CharacterRules.Validate(b, Lib));
            var c = HeroFactory.Create(b, Lib);
            Assert.IsTrue(ClassFeatures.CanDesignateQuarry(c));
            c.Feature.MulticlassQuarryUsed = true;
            Assert.IsFalse(ClassFeatures.CanDesignateQuarry(c));
            var sheet = CharacterSheet.Compute(b, Lib);
            var swaps = MulticlassRules.SwapChoices(PowerSwapSlot.Encounter, sheet, Lib).ToList();
            Assert.IsNotEmpty(swaps);
            Assert.IsNull(MulticlassRules.SwapProblem(PowerSwapSlot.Encounter, swaps[0], "fighter", "ranger", sheet.PowersBeforeSwaps, Lib));
        }

        [Test]
        public void OnlyOneSecondClass()
        {
            var b = Fighter("warrior-of-the-wild", "nature");
            b.Feats.RemoveAll(f => f.Id == "human-perseverance");
            b.Feats.Add(new FeatPick { Id = "initiate-of-the-faith" });
            Assert.IsNotEmpty(CharacterRules.Validate(b, Lib));
        }
    }
}
