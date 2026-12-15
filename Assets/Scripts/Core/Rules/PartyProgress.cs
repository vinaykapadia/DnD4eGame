using System;
using System.Collections.Generic;
using System.Linq;
using DnD4e.Core.Content;

namespace DnD4e.Core.Rules
{
    /// <summary>
    /// The party's one XP bank and level (Brief 12). Each fight's XP is divided by the number of heroes, rounded down, and
    /// that share goes into the bank (Brief 12 §7 L1; RC pp. 289–291), so the standard table applies
    /// (01_core_mechanics_and_skills.md §2 "Gaining Levels (RC pp. 85–87)"). Every hero is at the party's level.
    /// </summary>
    public sealed class PartyProgress
    {
        private readonly AdvancementDefinition _table;

        public int Level { get; private set; }
        public int Xp { get; private set; }

        /// <summary>Raised whenever the level or the XP changes, so the game can save the bank.</summary>
        public event Action Changed;

        /// <summary>The bank as text for the save file: "level" and "xp" lines. A pending level-up is just XP past the threshold.</summary>
        public string ToSaveText() => $"level={Level}\nxp={Xp}\n";

        /// <summary>
        /// Rebuilds the bank from <see cref="ToSaveText"/> for a party at <paramref name="partyLevel"/>. A missing, unreadable or
        /// mismatched save (its level differs from the party's, e.g. an example hero levelled but never saved) starts a fresh bank.
        /// </summary>
        public static PartyProgress FromSaveText(AdvancementDefinition table, string text, int partyLevel)
        {
            int? level = null, xp = null;
            foreach (var line in (text ?? "").Split('\n'))
            {
                var kv = line.Trim().Split('=');
                if (kv.Length != 2 || !int.TryParse(kv[1].Trim(), out int v) || v < 0) continue;
                if (kv[0].Trim() == "level") level = v;
                else if (kv[0].Trim() == "xp") xp = v;
            }
            return level == partyLevel && xp != null ? new PartyProgress(table, partyLevel, xp) : new PartyProgress(table, partyLevel);
        }

        public PartyProgress(AdvancementDefinition table, int level = 1, int? xp = null)
        {
            _table = table ?? throw new ArgumentNullException(nameof(table));
            Level = Math.Max(1, level);
            Xp = Math.Max(xp ?? 0, _table.XpFor(Level));
        }

        /// <summary>The XP total the next level needs, or null at the end of the table.</summary>
        public int? NextThreshold => Level < _table.TableLevels ? _table.XpFor(Level + 1) : (int?)null;

        /// <summary>Whether the game lets the party go higher yet (Brief 12 §6 L5).</summary>
        public bool AtOpenLimit => Level >= _table.OpenLevel;

        /// <summary>The bank has reached the next level, and it is open.</summary>
        public bool LevelUpReady => !AtOpenLimit && NextThreshold is int next && Xp >= next;

        /// <summary>Banks a fight's XP and returns the share: the encounter's XP divided by the heroes in the fight.</summary>
        public int Award(int encounterXp, int heroes)
        {
            int share = Math.Max(0, encounterXp) / Math.Max(1, heroes);
            Xp += share;
            Changed?.Invoke();
            return share;
        }

        /// <summary>Test control (Brief 12 §6 L13): enough XP for the next level.</summary>
        public void GrantToNextLevel()
        {
            if (NextThreshold is int next && Xp < next) { Xp = next; Changed?.Invoke(); }
        }

        public string Describe() =>
            NextThreshold is int next
                ? LevelUpReady ? $"{Xp:N0} XP · level {Level + 1} ready"
                    : AtOpenLimit ? $"{Xp:N0} XP · level {Level} (higher levels not open yet)"
                    : $"{Xp:N0} / {next:N0} XP to level {Level + 1}"
                : $"{Xp:N0} XP";

        /// <summary>
        /// Raises every hero one level, or none (Brief 12 §4.1): each hero's choices must be legal. Returns the problems, by
        /// hero; empty when the party moved up, with the new builds in <paramref name="levelled"/>.
        /// </summary>
        public List<string> LevelParty(IReadOnlyList<CharacterBuild> party, IReadOnlyList<LevelChoices> choices, ContentLibrary lib,
            out List<CharacterBuild> levelled)
        {
            levelled = new List<CharacterBuild>();
            var problems = new List<string>();
            if (!LevelUpReady) problems.Add("The party hasn't the XP for another level.");
            if (party.Count != choices.Count) problems.Add("Every hero needs its choices.");
            for (int i = 0; i < party.Count && i < choices.Count; i++)
            {
                var hero = party[i];
                if (choices[i] == null || choices[i].Level != Level + 1 || hero.Level != Level)
                {
                    problems.Add($"{hero.Name}: needs the choices for level {Level + 1}.");
                    continue;
                }
                var next = hero.With(choices[i]);
                problems.AddRange(CharacterRules.Validate(next, lib).Select(p => $"{hero.Name}: {p}"));
                levelled.Add(next);
            }
            if (problems.Count > 0) levelled.Clear();
            else { Level++; Changed?.Invoke(); }
            return problems;
        }
    }
}
