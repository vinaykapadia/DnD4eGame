using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DnD4e.Core.Content
{
    /// <summary>How soon a source book's content is wanted in the game (user decision 2026-12-16, see Docs/GameDesign.md §2).</summary>
    public enum BookTier
    {
        /// <summary>In scope for the game: PHB, PHB2, PHB3, DMG, DMG2, AV, MV, plus RC/RU12 general rules.</summary>
        Core,
        /// <summary>Maybe later, if the user wants it: MP, MP2, AP, DP, PrP, PSP, AV2, MME and more monster books.</summary>
        Optional,
        /// <summary>Way after everything else, if ever. Also any code this table does not know.</summary>
        Later,
    }

    /// <summary>Source-book codes and tiers, so a "books in use" setting can filter content later. Codes are the corpus codes
    /// (Ref: Docs/RulesCorpus/00_SYSTEM_INDEX.md §5 Book Codes). This class only classifies; nothing filters by it yet.</summary>
    public static class SourceBooks
    {
        // HOFL and HOFK are the Essentials printings of the PHB races and classes: the corpus cites them for 7 of the 8 PHB
        // races and for some feats and items, so they count as Core. RC and RU12 are general rules and errata.
        // MM, MM2, MM3 and MVNV stand for "more monster books"; which of them to use is still undecided.
        private static readonly Dictionary<string, BookTier> Tiers = new Dictionary<string, BookTier>(StringComparer.OrdinalIgnoreCase)
        {
            ["PHB"] = BookTier.Core, ["PHB2"] = BookTier.Core, ["PHB3"] = BookTier.Core,
            ["DMG"] = BookTier.Core, ["DMG2"] = BookTier.Core, ["AV"] = BookTier.Core, ["MV"] = BookTier.Core,
            ["RC"] = BookTier.Core, ["RU12"] = BookTier.Core, ["HOFL"] = BookTier.Core, ["HOFK"] = BookTier.Core,
            ["MP"] = BookTier.Optional, ["MP2"] = BookTier.Optional, ["AP"] = BookTier.Optional, ["DP"] = BookTier.Optional,
            ["PrP"] = BookTier.Optional, ["PSP"] = BookTier.Optional, ["AV2"] = BookTier.Optional, ["MME"] = BookTier.Optional,
            ["MM"] = BookTier.Optional, ["MM2"] = BookTier.Optional, ["MM3"] = BookTier.Optional, ["MVNV"] = BookTier.Optional,
        };

        private static readonly Regex Cite = new Regex(@"\(([A-Za-z0-9_]+) pp?\.", RegexOptions.Compiled);

        /// <summary>The tier of a book code; unknown or empty codes are <see cref="BookTier.Later"/>.</summary>
        public static BookTier TierOf(string code) =>
            !string.IsNullOrEmpty(code) && Tiers.TryGetValue(code, out var t) ? t : BookTier.Later;

        public static bool IsCore(string code) => TierOf(code) == BookTier.Core;

        /// <summary>The book code in a corpus heading's last "(BOOK p. N)" cite, or null when it has none.</summary>
        public static string CodeFromHeading(string heading)
        {
            if (string.IsNullOrEmpty(heading)) return null;
            var matches = Cite.Matches(heading);
            return matches.Count == 0 ? null : matches[matches.Count - 1].Groups[1].Value;
        }
    }
}
