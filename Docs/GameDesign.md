# Game Design Document: DnD 4e Party RPG

Status: first edition, 2026-12-15. This document gathers what was decided so far in `CLAUDE.md`, `Docs/Briefs/01-12` and
the project's working notes. It does not replace them: the briefs hold the rule-by-rule reasoning and each decision's
numbered label (for example `Brief 03 §4 D1`). When this document and a brief disagree, the brief's dated decision wins,
and this document should be fixed.

**Rules authority.** Game mechanics come only from `Docs/RulesCorpus/` (read-only). Nothing here restates a rule; where
a rule matters it is cited to a brief, which cites the corpus. Gaps in the corpus are asked about, never guessed
(`CLAUDE.md` §2).

## 1. Vision

A Windows PC game in Unity 6: a party of heroes you build and control, exploring a world and fighting turn-based
tactical battles under Dungeons & Dragons 4th Edition rules.

- **One view for exploration and combat.** The world is a single 3D scene seen by one free camera, in the style of
  party-based 3D RPGs. When a fight starts, a square grid appears over the ground and play becomes turn-based. When it
  ends the grid disappears (Brief 06 D1). A manual grid toggle exists for testing only.
- **Faithful 4e.** The rules corpus is the authority. House rules are few, deliberate, and listed in §6.
- **Party play.** You control up to five heroes. Monsters are always run by the computer.
- **Data-driven.** Monsters, powers, items and levels are JSON content, imported from the corpus, so the engine stays
  small and the content can grow.

## 2. Scope

### In scope for the first complete game
- Character creation for the eight PHB classes (cleric, fighter, paladin, ranger, rogue, warlock, warlord, wizard) and
  eight PHB races (dragonborn, dwarf, eladrin, elf, half-elf, halfling, human, tiefling), PHB powers, and every heroic
  feat a buildable hero could take whose effect the engine supports. Point buy only (Brief 07 D1-D5). This is the
  first slice of the core book scope below; PHB2 and PHB3 follow.
- Heroic tier levelling, levels 2-10 first (Brief 12).
- Exploration of levels with monster groups, awareness, stealth, doors, searching and rests (Brief 11).
- Tactical grid combat for the whole party against computer-run monsters (Briefs 01-06, 09).
- Magic items as the only source of enhancement bonuses (see §6, "Fixed enhancement bonuses").

### Book scope (user decision 2026-12-16)
Replaces the earlier "PHB only, other books later".

- **Core:** PHB, PHB2, PHB3 (classes, races, powers, feats), DMG and DMG2 (rules, treasure, encounter and adventure
  tools), AV (Adventurer's Vault: magic items and gear) and MV (Monster Vault: monsters), plus RC and RU12 for general
  rules and errata.
- **Optional, maybe later if the user wants them:** MP and MP2, AP, DP, PrP, PSP, AV2, MME, and more monster books (which
  ones is undecided).
- **Everything else:** far later, if the user really wants it.
- **Printings:** the corpus prints 7 of the 8 PHB races from HOFL/HOFK, so those codes count as Core. MM and MM2 monsters
  use pre-MM3 math.
- **Source tags:** every content entry carries `source.book` (the corpus book code), and `SourceBooks` groups the codes
  into Core, Optional and Later tiers. A "books in use" setting is possible later; it is not built.

### Not in scope yet
Other books' classes, races, powers and feats beyond the core scope above; paragon paths and epic destinies (levels 11+); rolled or array ability
scores; light and darkness; traps and hazards; rituals and non-combat cantrips; overland travel; conversation and skill
challenges; treasure; hybrid and multiclass heroes; art, models, sound and animation beyond placeholders. Some of these
are listed as open questions or ideas in §8 and §9.

## 3. Architecture

Unity 6 (editor 6000.7.0f1), C#. Full rules in `CLAUDE.md` §1 and §4. The points that shape design:

- **Core vs Presentation.** All rules, combat resolution, stats and state machines are pure C# in `Assets/Scripts/Core/`
  (own assembly, no `UnityEngine`), so they test in EditMode without a scene. `Data/` loads content into Core types.
  `Presentation/` holds MonoBehaviours, UI, grid rendering, input, camera. Core never references Data or Presentation.
- **Deterministic engine.** All random numbers go through `IRandomProvider`, so any edge case can be tested.
- **Content as JSON** under `Assets/Content/` (monsters, powers, equipment, feats, races, classes, heroes, encounters,
  levels, maps, rules). Each entry cites its corpus file and heading. Unity assets hold presentation only and refer to
  rules entries by ID. Powers are imported from corpus Markdown by an importer, then checked by tests, not typed by hand.
- **Scenes are generated** by editor scripts in `Assets/Editor/` and hold only a camera, lights and a bootstrap object;
  boards, creatures and UI are spawned at runtime.
- **Tech choices (Brief 06 D2-D7):** Universal Render Pipeline, the Input System package, UI Toolkit for panels.
- **Testing.** NUnit EditMode tests in `Assets/Tests/EditMode/`. The latest recorded offline run was 670 passing
  (2026-12-15); status is in §7. The project rules for running tests are in `CLAUDE.md` §5.

## 4. Core systems

Each system names the brief that holds its rules and decisions.

| System | What it does | Brief |
|---|---|---|
| Dice and attack rolls | d20 checks, modifiers and stacking, defenses, hit / miss / critical | 01 |
| Hit points, damage, conditions | HP, bloodied, surges, damage types, resistances, ongoing damage, dying and death, conditions, effect durations, saves | 02 |
| Initiative and actions | Surprise, initiative and ties, rounds, action types, triggered actions, action points, delay, ready, power usage | 03 |
| Grid, movement, targeting | Square grid, sizes, movement kinds, opportunity attacks, forced movement, teleport, line of sight/effect, areas, flanking, cover, concealment | 04 |
| Data layer | JSON content files, loaders, power parts, corpus citations | 05 |
| Combat scene | Board and creature drawing, camera, mouse input, prompts for rule choices, combat log, role-based monster turns | 06 |
| Character creation | Race, class, point buy, skills, feat, powers, gear, computed numbers | 07 |
| Class features and powers | Every class feature in combat, conjurations, zones, sustain, pact boons, stances and so on | 08 |
| The party | Up to five heroes, encounters sized by XP budget, turn handling, first aid | 09 |
| Playtest feedback | Learned monster defenses, hover descriptions, test toggles | 10 |
| Exploration | Game clock, marching order, monster groups and awareness, stealth, ambush and surprise, morale, rests, doors | 11 |
| Levelling | Party XP bank, levels 2-10, level-up and retraining, wizard preparation | 12 |
| Tactical AI | Monster turns by role; hero autoplay used for balance benchmarking | 06, notes |

### Exploration and combat as one state machine (Brief 11 §3)
Exploration moves the party, runs the clock and triggers encounters. Combat freezes the world roam, shows the grid,
rolls initiative and enforces the action economy. Creatures stay in the squares they occupy when the world freezes (no
re-arranging). On victory the grid hides and exploration resumes; dying heroes and save-ends effects are played out first
(Brief 11 E9).

### Monster knowledge (Brief 10 F8)
Monster defenses are never shown. The party learns them from attacks (`??`, `>12`, `<=17`, a range, then the exact
number), shared by every monster of the same stat block for that fight. HP is not shown, only bloodied state and
conditions.

## 5. Content status

- **Heroes:** 8 classes, 8 races, level-1 PHB powers all runnable. Level 2-10 PHB attack and utility powers: well over
  half run (a count was not re-verified for this document); the rest show greyed out and can be taken only when a slot has nothing usable. The exact remaining list is kept in the
  project's working notes, not in the repo, and should be regenerated from the importer when the board is built. Zones, walls, conjurations, dispel, curses, interrupts, invisibility, mirror image and
  similar are now supported. Engine gaps are listed in §7.
- **Monsters:** Levels 1-3 roster complete (kobolds, goblins, skeletons, zombies, wolves, drakes, bandits, hobgoblins and
  others); levels 2-5 added 2026-12-15 (elf archer, orc, duergar, bugbears, ghoul, dire wolf, bear, dragonborn soldier,
  hobgoblin commander and others). Several special traits are documented but not implemented (recorded in the project's working notes).
- **Encounters and levels:** fixed encounters for a four-hero party at levels 1-5, and one test level (Kobold Warren).
- **Items:** mundane equipment only. No magic items yet.

## 6. House rules and rule choices

House rules are the user's deliberate departures from the printed rules. Rule choices are readings taken where the
corpus is silent or ambiguous; each is easy to change and is recorded in the brief named.

### House rules
- **Initiative ties:** higher Dexterity score first, then d20 rolls until broken (Brief 03 D1).
- **Consecutive allies choose their order** (Brief 03 D1, D2). In the party game: when several heroes are next together,
  the first is ready at once with no prompt, you click another hero's name to switch, and heroes may interleave actions
  (A moves and uses a minor, B moves and attacks, A attacks...).
- **Monster groups** share one initiative roll per stat block, each takes its own turn (Brief 03 D2).
- **Game clock:** out of combat, one game minute passes per real second unless paused; the time of day is always on
  screen. Final game: continuous minute ticks. Combat adds 6 seconds per round (Brief 11 E1).
- **One shared party XP bank,** every hero always at the party's level. Level thresholds are the standard PHB table.
  Each fight's XP is divided by the number of heroes (round down, dead heroes count) and added to the bank. The bank
  is saved between runs (Brief 11 E16, Brief 12 L1).
- **Point buy only** for ability scores, starting from 10 in every score and 8 in Constitution (Brief 07 D3, Brief 10 F1).
- **Fixed enhancement bonuses (DSCS)** apply only until magic items exist; then they are removed, not kept beside items.
  They are one switch in `Assets/Content/rules/advancement.json` (Brief 12 L8).
- **Retraining:** one per hero per level for now; a full respec may come later (Brief 12 L9).
- **No fumbles** (corpus default).

### Notable rule choices
- Hidden targets take -5 (total concealment) rather than square-guessing; grabs last until escape or non-adjacency.
- A power slot may hold a power of the new level or lower; a wizard prepares freely from the spellbook after an
  extended rest.
- Walls are straight lines of exactly N squares; wall height is ignored. Zone sight-blocking ignores the endpoints.
- Level-up happens at the next rest; XP past a threshold keeps a pending level-up across saves.
- Heroic tier 2-10 only; higher-level hero creation follows DMG p. 143.
- The computer accepts offered interrupts for its heroes and does not use dispel, release grabs, or sustain
  invisibility.

The per-system lists are in `Docs/Briefs/` §4/§5/§7/§8 sections and in the project's working notes (which live outside the repo).

## 7. Current status and roadmap

Written for the project board. Columns match the board's planned columns. Items are phrased as cards.

### Done
- Rules engine for dice, attacks, HP and conditions, initiative and actions, grid and movement, targeting, forced
  movement, flanking, cover, concealment (Briefs 01-04).
- JSON content layer and corpus-citing importer (Brief 05).
- Combat sandbox scene: grid, camera, input, rule prompts, combat log, monster AI by role (Brief 06).
- Character creation for 8 classes and 8 races with point buy, skills, feats, gear and hover descriptions (Briefs 07, 10).
- Class features for all eight classes and all level-1 PHB powers (Brief 08).
- Party of up to five heroes, XP-budget encounters, turn switching, first aid (Brief 09).
- Playtest fixes: learned defenses, two-target picks, party stats, test toggles (Brief 10).
- Exploration mode: game clock, marching order, awareness, stealth and surprise, doors, search, morale, short and
  extended rests, monster groups joining a fight, one XP bank, test level "Kobold Warren" (Brief 11).
- Levelling core and UI: XP bank, levels 2-10, level-up screen, prepare-spells panel, retraining, saved XP bank
  (Brief 12).
- Monster rosters for levels 1-3 and 2-5 with 9 party encounters at levels 2-5.
- Hero AI rewrite: standard party fights now win about 90-100% in autoplay benchmarks.
- Level 2-10 powers: over 100 attack and utility powers, then zones and walls, conjurations and dispel, class-feature
  and interrupt powers, warlock and warlord ally-action powers, rogue and wizard utilities (recorded 2026-12-15).

### In progress
- Fighter and paladin level 2-10 powers (a separate thread is editing code in the same working tree).
- Writing this design document and the project board.

### Next
- Finish the remaining greyed-out level 2-10 powers: rogue close quarters, wizard arcane gate, and the remaining fighter, paladin, cleric, ranger and warlord powers (list to be regenerated from the importer).
- Try the level-up screen and prepare-spells panel in the game; they compile but were not played (Brief 12 §8).
- Rerun the monster win-rate bench now that heroes have level 2+ powers, and rebalance encounters.
- Implement the documented monster traits that were left out (orc charge damage, bear devour, duergar anger shift,
  commander tactical deployment and others).
- Monster rosters beyond level 5 toward the level 10 cap, with encounters.
- Fix noticed gaps: the tiefling's fire resistance, the elf's group Perception bonus in exploration, thieves' tools
  bonus on lock picking, interrupt and opportunity-attack handling settings.
- Replace the single test level with more levels and a way to move between them.
- Saving and loading beyond the XP bank (party state, world state, current level).
- Player-facing menus and flow: main menu, new game, party management.

### Ideas
- Magic items: build them, then remove the fixed enhancement bonuses (one switch).
- Interrupt and opportunity-attack toggles: let the player choose which interrupting powers they handle and which the
  computer handles (Brief 06 D9).
- Party fleeing and retreat; fleeing monsters running to join other groups (Brief 11 E8, E10).
- Wandering and patrolling monsters, traps and hazards, light and darkness, camp spots.
- Rituals, out-of-combat powers, skill challenges, conversation, treasure.
- Tuned NPC tactics per monster (currently role-based).
- Optional books (MP, MP2, AP, DP, PrP, PSP, AV2, MME, more monster books); a "books in use" setting that uses the
  `source.book` tags; paragon paths and epic destinies.
- Art, models, animation, sound, and a proper UI pass.
- Full respec at level-up.

## 8. Open questions

Questions the user has not yet answered, or has deliberately postponed.

1. **Respec.** Retraining is one power per hero per level. Does the final game want a full respec, and when is it
   allowed (any rest, a town, a cost)? (Brief 12 L9.)
2. **Party fleeing.** Can the party leave a fight, and what happens to monsters that chase? Currently a lost fight
   (all heroes down) is a defeat screen with Restart level. (Brief 11 E10.)
3. **Fleeing monsters joining other groups.** The morale default removes a fleeing monster; the plan is to let it run
   to another group once levels are richer. How far, and does it bring information? (Brief 11 E8.)
4. **Interrupt and opportunity-attack settings.** The game always asks today. Which choices should the player be able to
   hand to the computer, and at what granularity? (Brief 06 D9.)
5. **AI tactics tuning.** Monster turns follow role-based rules. Which monsters deserve bespoke tactics, and how hard
   should "normal" feel? Current bench: standard party fights are about 90-100% party wins; hobgoblin, hard and
   mixed-hard fights stay hard.
6. **Magic item design.** How are items found, identified and equipped, and how do enhancement bonuses and item
   daily powers fit the exploration loop, once the fixed bonuses are removed?
7. **Time and rests.** The clock runs one minute per real second for now. The final continuous-minute model needs
   decisions on rest cadence, effects that last "until end of encounter", and day/night effects.
8. **Rest strictness.** Rests are refused while any monster knows the party is there; in the Kobold Warren the hall fight
   wakes the den. Too strict? (Brief 11 §7.)
9. **Higher-level play.** Paragon paths and epic destinies are outside the opened tier. When, and with what content?
10. **Order within the core books.** Core is PHB, PHB2, PHB3, DMG, DMG2, AV and MV. In what order do their classes,
    races, feats, items and monsters enter, and which extra monster books (if any) join the optional list?
11. **Platform and release.** Windows PC only for now. Controller support, saves location and a build pipeline are
    undecided.

## 9. Roadmap summary

1. Finish level 2-10 hero powers (in progress).
2. Rebalance monsters and encounters against levelled parties.
3. Play-test the level-up flow; fix what breaks.
4. Add more levels, save and load, and a real menu flow.
5. Magic items, replacing fixed bonuses.
6. Interrupt settings and tuned AI.
7. Later content: PHB2/PHB3, DMG, AV and MV content, then optional books, higher tiers, rituals, traps, light, art and sound.

## 10. Where things live

- Rulebook: `CLAUDE.md`. Rules corpus: `Docs/RulesCorpus/` (start at `00_SYSTEM_INDEX.md`).
- Briefs with decisions: `Docs/Briefs/01-12`.
- Code: `Assets/Scripts/Core`, `Data`, `Presentation`; tests `Assets/Tests/EditMode`; content `Assets/Content`.
- Offline tooling and benches: `Tools/Offline/`.
- Repo: https://github.com/vinaykapadia/dnd4egame (pushed by the user; work is committed locally).
