using System;
using DnD4e.Core.Rules;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    // Ref: Docs/RulesCorpus/01_core_mechanics_and_skills.md §1 "Dice Notation (PHB p. 8)"; Brief 01 §4 D4.
    public class DiceTests
    {
        [TestCase("3d8 + 5", 3, 8, 5)]
        [TestCase("d20", 1, 20, 0)]
        [TestCase("1d4-1", 1, 4, -1)]
        [TestCase(" 2D6+0 ", 2, 6, 0)]
        [TestCase("1d3", 1, 3, 0)]
        [TestCase("1d2", 1, 2, 0)]
        public void Parse_ReadsCountSidesModifier(string text, int count, int sides, int mod)
        {
            var e = DiceExpression.Parse(text);
            Assert.AreEqual(count, e.Count);
            Assert.AreEqual(sides, e.Sides);
            Assert.AreEqual(mod, e.Modifier);
        }

        [TestCase("")]
        [TestCase("abc")]
        [TestCase("3d")]
        [TestCase("1d1")]
        [TestCase("3d8+")]
        public void Parse_RejectsInvalid(string text)
        {
            Assert.IsFalse(DiceExpression.TryParse(text, out _));
            Assert.Throws<FormatException>(() => DiceExpression.Parse(text));
        }

        [Test]
        public void Roll_SumsDiceAndModifier()
        {
            var rng = new ScriptedRandomProvider(3, 8, 1);
            var roll = DiceExpression.Parse("3d8 + 5").Roll(rng);
            CollectionAssert.AreEqual(new[] { 3, 8, 1 }, roll.Dice);
            Assert.AreEqual(17, roll.Total);
            Assert.AreEqual(0, rng.Remaining);
        }

        [Test]
        public void MinimumAndMaximum()
        {
            var e = DiceExpression.Parse("2d6 + 3");
            Assert.AreEqual(5, e.Minimum);
            Assert.AreEqual(15, e.Maximum);
        }

        [Test]
        public void ToString_RoundTrips()
        {
            Assert.AreEqual("3d8 + 5", new DiceExpression(3, 8, 5).ToString());
            Assert.AreEqual("1d4 - 1", new DiceExpression(1, 4, -1).ToString());
            Assert.AreEqual(DiceExpression.Parse("1d4 - 1"), new DiceExpression(1, 4, -1));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(20)]
        public void SeededRoll_StaysInRangeAndCoversEveryFace(int sides)
        {
            var rng = new SeededRandomProvider(12345);
            var seen = new bool[sides + 1];
            var e = new DiceExpression(1, sides);
            for (int i = 0; i < 2000; i++)
            {
                int v = e.Roll(rng).Total;
                Assert.That(v, Is.InRange(1, sides));
                seen[v] = true;
            }
            for (int face = 1; face <= sides; face++) Assert.IsTrue(seen[face], $"face {face} never rolled");
        }

        [Test]
        public void SeededProvider_SameSeedSameSequence()
        {
            var a = new SeededRandomProvider(7);
            var b = new SeededRandomProvider(7);
            for (int i = 0; i < 50; i++) Assert.AreEqual(a.NextInclusive(1, 20), b.NextInclusive(1, 20));
        }

        [TestCase(10, 10, 100)]
        [TestCase(10, 7, 7)]
        [TestCase(3, 5, 35)]
        [TestCase(3, 10, 30)]
        [TestCase(10, 1, 1)]
        [TestCase(9, 9, 99)]
        public void Percentile_FollowsPhbRule(int tens, int ones, int expected)
        {
            Assert.AreEqual(expected, Dice.PercentileFromDice(tens, ones));
            Assert.AreEqual(expected, Dice.RollPercentile(new ScriptedRandomProvider(tens, ones)));
        }

        [Test]
        public void Percentile_CoversOneToHundredExactlyOnce()
        {
            var seen = new bool[101];
            for (int t = 1; t <= 10; t++)
            for (int o = 1; o <= 10; o++)
            {
                int v = Dice.PercentileFromDice(t, o);
                Assert.That(v, Is.InRange(1, 100));
                Assert.IsFalse(seen[v], $"{v} produced twice");
                seen[v] = true;
            }
        }
    }
}
