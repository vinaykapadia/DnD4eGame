using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;
using NUnit.Framework;

namespace DnD4e.Tests.EditMode
{
    /// <summary>Every content entry carries a known source-book tag (Docs/GameDesign.md §2 book scope).</summary>
    public class SourceBookTests
    {
        [Test]
        public void EveryCitationHasABookTagMatchingItsHeading()
        {
            var problems = new List<string>();
            foreach (var (what, source) in ContentLoadingTests.Library.Citations())
            {
                if (source == null) continue;
                string fromHeading = SourceBooks.CodeFromHeading(source.Heading);
                if (string.IsNullOrEmpty(source.Book)) problems.Add($"{what}: no book tag");
                else if (fromHeading != null && fromHeading != source.Book) problems.Add($"{what}: book {source.Book} but heading cites {fromHeading}");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems.Take(20)));
        }

        [Test]
        public void TiersFollowTheBookScope()
        {
            foreach (var code in new[] { "PHB", "PHB2", "PHB3", "DMG", "DMG2", "AV", "MV", "RC", "RU12", "HOFL", "HOFK" })
                Assert.AreEqual(BookTier.Core, SourceBooks.TierOf(code), code);
            foreach (var code in new[] { "MP", "MP2", "AP", "DP", "PrP", "PSP", "AV2", "MME" })
                Assert.AreEqual(BookTier.Optional, SourceBooks.TierOf(code), code);
            Assert.AreEqual(BookTier.Later, SourceBooks.TierOf("FRCG"));
            Assert.AreEqual(BookTier.Later, SourceBooks.TierOf(null));
        }

        [Test]
        public void BookCodeIsReadFromTheLastCiteInAHeading()
        {
            Assert.AreEqual("PHB", SourceBooks.CodeFromHeading("Cleave \u2014 Fighter Attack 1 (PHB p. 77)"));
            Assert.AreEqual("HOFK", SourceBooks.CodeFromHeading("Dragonborn (HOFK p. 240)"));
            Assert.AreEqual("MV", SourceBooks.CodeFromHeading("Gray Wolf (MV pp. 10\u201311)"));
            Assert.IsNull(SourceBooks.CodeFromHeading("No cite here"));
        }
    }
}
