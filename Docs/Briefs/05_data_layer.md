# Rules Brief 05: The Data Layer (Content Files and Loaders)

Status: **approved 2026-12-13**. The user accepted all seven proposals; they are recorded in §4 as decisions D1–D7. CLAUDE.md §4 now states the JSON-content rule (D1).

Scope: how game content (monsters, powers, weapons, armor, shields, implements) is stored as data, loaded by the `Data` assembly, and turned into the plain C# types that `Core` uses; how each entry stays tied to the corpus; and a small starter set that proves the format end to end in an encounter.

Out of scope, for later briefs: character creation (races, classes, class features, feats, skills, level-up), magic items, rituals, traps and hazards, templates, the full monster catalogue, and any presentation (art, models, UI).

## 1. Corpus files consulted

| File | Section | Used for |
|---|---|---|
| `00_SYSTEM_INDEX.md` | §1 What to Load; §2 Precedence; §3 Markers | Where content lives; errata callouts win; MV > MM3 > MM2 > MM; `[Pre-MM3 Math]` vs `[MM3/MV Updated Math]`; `[AMBIGUOUS]`, `Superseded printing` |
| `00b_file_map.md` | §1 Files by Folder | Class, item and monster file layout |
| `02_combat_and_conditions.md` | §5 Understanding Powers (Attack and Utility Types, Choosing Targets, Areas of Effect) | The parts of a power: usage, keywords, action, attack type and range, target, attack, hit, miss, effect |
| `07_monsters_and_traps/00_monster_index_part1of2.md` | Kobold rows | Which kobold stat blocks are current (MV) and which are superseded |
| `07_monsters_and_traps/10_heroic_part6of10.md` | Kobold Tunneler, Quickblade, Slinger, Dragonshield (MV pp. 179–181) | The MV stat block format; starter monsters |
| `04_character_creation_and_classes/02_classes_martial/fighter.md` | Level 1 At-Will Exploits (PHB p. 77) | The class power format (`Strength vs. AC`, `1[W] + Strength modifier`, Scaling, Errata callouts) |
| `06_equipment_and_magic_items/01_mundane_equipment.md` | RC Armor, Shields, Weapons, Implements (RC pp. 265–275); PHB Armor Table, Melee and Ranged Weapons Tables | Equipment statistics |

## 2. What the corpus content looks like

- **Monsters (MV format):** name, level, role, size, origin, type, keywords, XP; HP and bloodied; initiative; AC, Fortitude, Reflex, Will; Perception; speed and senses; powers grouped by Standard, Move, Minor and Triggered actions; skills; ability scores; alignment; languages; equipment. Each power has a usage (At-Will, Encounter, Recharge ⚄ ⚅, "At-Will (3/encounter)"), keywords, an Attack line (`Melee 1 (one creature); +7 vs. AC`), and Hit, Miss, Effect and Trigger lines.
- **Older monsters (MM, MM2, DCD...)** use a different, denser layout and older math; the corpus marks them `[Pre-MM3 Math]` and its policy is to prefer `[MM3/MV Updated Math]` monsters, updating older ones before play (`00_SYSTEM_INDEX.md` §2.4).
- **Class powers:** usage and keywords line, action, attack type and range, then Requirement, Target, Attack (`Strength vs. AC`), Hit (`1[W] + Strength modifier damage`), Miss, Effect, Scaling, and Errata callouts that win over the text.
- **Equipment:** tables. Armor: type, bonus, minimum enhancement, check, speed, price, weight. Weapons: category, hands, proficiency bonus, damage, range, price, weight, group, properties.
- **Hit and Effect text is free prose.** Most of it is made of pieces the rules code already has (damage, ongoing damage, conditions with durations, marks, push, pull, slide, shift, save-ends, aftereffects). Some is not: the Kobold Quickblade's "2 extra damage per square the kobold has shifted since the start of its turn" and the Kobold Slinger's "roll a d6" table are examples.

## 3. Proposed design (for approval, not yet written)

### 3.1 Files
- Content lives as **JSON text files** under `Assets/Content/` (`monsters/`, `powers/`, `equipment/`), one file per family or table, versioned in git.
- The `Data` assembly reads them with **Unity's official Newtonsoft JSON package** (`com.unity.nuget.newtonsoft-json`) and builds plain definition types that live in `Core` (no Unity types).
- `Core` gains definition types only: `MonsterDefinition`, `PowerDefinition`, `AttackDefinition`, `EffectStep`, `WeaponDefinition`, `ArmorDefinition`, `ShieldDefinition`, `ImplementDefinition`, and a `ContentLibrary` that looks entries up by id. A factory turns a `MonsterDefinition` into a `Combatant` (hit points, defenses, speed, size, initiative, powers registered with their usage).

### 3.2 Every entry cites the corpus
Each entry carries a `source` block: the corpus file, the exact heading, and the book and page, for example `{"file": "07_monsters_and_traps/10_heroic_part6of10.md", "heading": "Kobold Slinger — Level 1 Artillery (MV p. 180) [MM3/MV Updated Math]"}`. An EditMode test opens the cited file and fails if the heading isn't there, so an entry can't drift away from the corpus or be invented. Entries are transcribed with any errata callout already applied.

### 3.3 Powers as a sequence of steps
A power is data: usage (at-will, encounter, daily, recharge with die faces, N per encounter), keywords, action type, attack type and range (from Brief 04: melee N, melee weapon, reach, ranged N, ranged weapon, close burst or blast N, area burst N within M, wall), target rule, the attack (fixed bonus for monsters, or ability plus modifiers for adventurers) against a defense, and lists of **effect steps** for Hit, Miss and Effect. The step vocabulary is the set of things the rules code can already do:
- damage (dice, `[W]` multiples, flat and ability modifiers, damage types, half damage on a miss)
- ongoing damage (save ends)
- a condition with a duration (end of the user's next turn, save ends, and the rest from Brief 02), including failed-save chains and aftereffects
- mark
- push, pull, slide N; the user or target shifts N; teleport N
- temporary hit points; healing; spend a healing surge
- a bonus or penalty to attacks or defenses with a duration
- a die-roll table that picks one list of steps (for the Kobold Slinger)

### 3.4 Starter content
- **Equipment:** every weapon, armor, shield and implement in the RC and PHB tables of `01_mundane_equipment.md`.
- **Monsters:** the four current kobold stat blocks from Monster Vault: Kobold Tunneler (minion), Kobold Quickblade, Kobold Slinger, Kobold Dragonshield. That's enough for a first level-1 fight.
- **Class powers:** the four fighter level 1 at-will exploits (Cleave, Reaping Strike, Sure Strike, Tide of Iron), to prove the adventurer power format. Using them in play waits for the character brief, which supplies ability scores and weapons.
- An EditMode test builds an encounter from the loaded kobolds on a grid and runs a round with the rules code from Briefs 01–04.

## 4. Decisions (approved by the user, 2026-12-13)

Code that relies on one cites it as `Brief 05 §4 D<n>`.

- **D1. JSON is the source of truth.** Rules content lives as JSON under `Assets/Content/`. Unity assets hold presentation only and refer to rules entries by ID; any Inspector-editable rules assets would be generated from the JSON. Recorded in CLAUDE.md §4 "Content Files".
- **D2. Newtonsoft JSON.** The `Data` assembly uses Unity's `com.unity.nuget.newtonsoft-json` package.
- **D3. Hand transcription with citations.** Each entry is transcribed from the corpus with errata applied and cites its file and heading; an EditMode test fails if the cited heading is missing.
- **D4. Only fully expressible entries.** Entries whose rules text the effect-step vocabulary can't express stay out, and are listed with the reason. A per-turn "squares shifted" counter step is added now for the Kobold Quickblade.
- **D5. Updated-math monsters only.** Only `[MM3/MV Updated Math]` monsters are loaded until a brief covers updating older ones.
- **D6. Printed monster numbers.** Monster attack bonuses, damage and defenses are stored as printed, not recomputed.
- **D7. Named triggers for the starter monsters.** The rules code raises named events (for example "an adjacent enemy shifts", "a close or area attack hits or misses this creature") and offers the matching triggered powers to the caller, as it does opportunity attacks; monster AI decides later whether to use them.