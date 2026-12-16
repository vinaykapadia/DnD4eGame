using System.Linq;
using DnD4e.Core.Content;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    public class ParagonTests
    {
        private static ContentLibrary Library => ContentLoadingTests.Library;

        [Test]
        public void EveryPhbPathHasFeaturesAndThreePowers()
        {
            Assert.AreEqual(31, Library.ParagonPaths.Count());
            foreach (var path in Library.ParagonPaths)
            {
                var powers = Library.Powers.Where(p => p.Owner == path.Id).Select(p => p.Level).OrderBy(l => l).ToList();
                CollectionAssert.AreEqual(new[] { 11, 12, 20 }, powers, path.Name);
                Assert.IsTrue(path.Features.Any(f => f.Level == 11), path.Name);
                Assert.IsTrue(path.Features.Any(f => f.Level == 16), path.Name);
                Assert.AreEqual("PHB", path.Source.Book, path.Name);
            }
        }

        [Test]
        public void ExampleHeroesLevelTo20WithALegalPath()
        {
            foreach (var hero in Library.Heroes)
            {
                var at11 = LevelRules.AutoLevel(hero, 11, Library);
                var sheet = CharacterSheet.Compute(at11, Library);
                Assert.IsNotNull(sheet.ParagonPath, hero.Name);
                var at20 = LevelRules.AutoLevel(hero, 20, Library);
                CollectionAssert.IsEmpty(CharacterRules.Validate(at20, Library), hero.Name);
                var twenty = CharacterSheet.Compute(at20, Library);
                foreach (var f in twenty.ParagonPath.Features) Assert.IsTrue(twenty.Features.Contains(f.Feature), $"{hero.Name}: {f.Name}");
                Assert.AreEqual(3, twenty.Powers.Count(id => Library.TryPower(id)?.Owner == twenty.ParagonPath.Id), hero.Name);
            }
        }
    }
}
