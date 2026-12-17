using System.Linq;
using DnD4e.Core.Combat;
using DnD4e.Core.Content;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>The PHB2 avenger (PHB2 pp. 32-47; Docs/RulesCorpus .../04_classes_divine/avenger.md).</summary>
    public class AvengerTests
    {
        private ContentLibrary _lib;

        [SetUp]
        public void Load() => _lib = ContentLoadingTests.Library;

        private Combatant Avenger() => HeroFactory.Create(_lib.Heroes.First(h => h.Id == "example-avenger"), _lib);

        [Test]
        public void ArmorOfFaith_AddsThreeToACInCloth()
        {
            // 10 + Dex 2 + Armor of Faith 3 (cloth, no shield).
            Assert.AreEqual(16, Avenger().BaseDefenses.AC, "10 + Dex 3 (elf) + 3");
        }

        [Test]
        public void TheBuild_HasItsOathAndChannelDivinity()
        {
            var c = Avenger();
            foreach (var id in new[] { "avenger-oath-of-enmity", "avenger-abjure-undead", "avenger-divine-guidance" })
                Assert.IsTrue(c.Powers.IsRegistered(id), id);
            Assert.IsTrue(c.Has(ClassFeature.CensureOfPursuit));
            Assert.IsFalse(c.Has(ClassFeature.CensureOfRetribution));
        }

        [Test]
        public void SwearingAnOath_NamesTheTarget()
        {
            var a = Avenger();
            var other = Avenger();
            AvengerFeatures.SwearOath(a, other, a.Id);
            Assert.AreEqual(other.Id, AvengerFeatures.OathTarget(a));
        }

        [Test]
        public void EveryAvengerEntry_CitesPhb2()
        {
            Assert.IsTrue(_lib.Powers.Where(p => p.Owner == "avenger").All(p => p.Source.Book == "PHB2"));
            Assert.AreEqual(4, _lib.ParagonPaths.Count(p => p.Class == "avenger"));
        }
    }
}
