---
file: "00_SYSTEM_INDEX.md"
title: "System Index: Routing, Precedence, and Book Codes"
system: "D&D 4e"
load_for: "Always (read first)"
built_from: "02_splits/ (deduplicated and topic-organized; 01_sourcebooks/ is the archival source of truth)"
---

# D&D 4e Rules Corpus: System Index

Read this file first. Every path in this corpus is relative to the folder that holds this file. The corpus is built from split copies of the sourcebooks (`02_splits/`), which stay with the build and are not part of the corpus. Each rule appears once, in the file for its topic, with its source book and printed page. The book files themselves stay unchanged in `01_sourcebooks/` (archival master) and `02_splits/`.

## 1. What to Load

| Task | Load |
|---|---|
| Running a live game (any task at the table) | `10_runtime/01_gm_procedure.md` + `10_runtime/02_game_state_template.md`, the game state, the character sheets, and `02_combat_and_conditions.md` §8 (Conditions). Read any other section of `01` or `02` when its rule comes up (section map in §4); search `02b_glossary_and_keywords.md` for a term. Don't load `01`, `02` or `02b` whole (`10_runtime/01_gm_procedure.md` §1, Files to Keep Loaded) |
| Awarding XP or treasure | add `03_math_and_design_chassis.md` §2–§3 |
| Building encounters, monsters, NPCs, traps or skill challenges | `03_math_and_design_chassis.md` (+ 01 and 02 for the rules they use) |
| Making or levelling a character | `04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md`, the race, theme and class files (each class file starts with a Power Index), and folder 06 inside it for paragon paths and epic destinies; + 01 and 02 |
| Choosing or looking up a feat | `05_feats_and_rituals/00_feat_index_part*.md` (every feat: tier, prerequisite, file), then the tier file it names |
| A ritual or martial practice | `05_feats_and_rituals/05_rituals_and_martial_practices.md` (index at the top) |
| Buying gear; armor, weapon or implement statistics | `06_equipment_and_magic_items/01_mundane_equipment.md` |
| A magic item, artifact or boon | `06_equipment_and_magic_items/00_item_index_part*.md` (every item: level, slot, rarity, price, file), then the file it names; general item rules in `06_equipment_and_magic_items/02_magic_item_rules.md` |
| A specific monster, trap, hazard or disease | `07_monsters_and_traps/00_monster_index_part*.md` (every stat block: level, role, XP, era, file), then the file it names |
| Monsters for an encounter of a given level | the tier files `07_monsters_and_traps/10_heroic_part*.md`, `20_paragon_part*.md`, `30_epic_part*.md` (by family, then level) |
| Applying a template or monster theme | `07_monsters_and_traps/01_monster_rules_templates_themes_part*.md` (with `03_math_and_design_chassis.md`) |
| Placing a trap or hazard; a disease or curse | `07_monsters_and_traps/02_traps_hazards_diseases.md` |
| Running a printed lair or sample encounter | `07_monsters_and_traps/03_lairs_encounters_hoards_part*.md` |
| Adventuring on the planes or in the Underdark | `08_setting_and_planar_rules/01_planes_and_underdark.md` (planar traits, travel, terrain, locations; Underdark and delving rules) |
| A Dark Sun campaign | `08_setting_and_planar_rules/02_dark_sun.md` (+ Dark Sun options in 04, items in 06, DSCC in 07) |
| An Eberron, Forgotten Realms or Neverwinter campaign | `08_setting_and_planar_rules/03_eberron_realms_neverwinter.md` |
| DMG/DMG2 tables and table rules, arena fights, random dungeons, racial quests | `08_setting_and_planar_rules/04_dm_tools_and_variant_rules.md` |
| Running the table as DM: narration, pacing, improvising, keeping players engaged | `09_dm_guidance/01_running_the_game.md` (guidance; the rules stay in 01–03) |
| Planning an adventure or campaign: structure, setting, cast, themes, story arcs | `09_dm_guidance/01_running_the_game.md` + `09_dm_guidance/02_dmg2_storytelling_and_campaigns.md` |
| Story branching, cooperative world building, vignettes, keeping combat mobile, organizations, paragon-tier campaigns | `09_dm_guidance/02_dmg2_storytelling_and_campaigns.md` |
| Choosing a play mode (text grid, virtual tabletop, theater of the mind) | `02_combat_and_conditions.md` §3 (Play Modes); the map record in `10_runtime/02_game_state_template.md` §4 |
| Session zero, the order of play, a combat turn, resolving an attack, a ruling | `10_runtime/01_gm_procedure.md` |
| Recording the campaign, scene or encounter during play | `10_runtime/02_game_state_template.md` |
| Filling in, checking or levelling a character sheet | `10_runtime/03_character_sheet.md` (+ the creation files in 04) |

**Load sizes (approximate):** starting play loads about 27,600 tokens before the game state and character sheets: this index (about 6,500), `10_runtime/01` (about 14,400), `10_runtime/02` (about 5,900) and `02` §8 (about 800). The rules files are read one section at a time: whole, `01` is about 21,000 tokens, `02` 24,300, `02b` 40,600 and `03` 48,900. To read one rule, use the section map in §4 and load only those lines.

### Searching the corpus

The corpus expects a reader with file tools: text search (such as grep) and reads of a line range. The catalog indexes run to 30,000–60,000 tokens each, so search them; don't load them whole. Useful searches:

- **Monsters by level and role:** in `07_monsters_and_traps/00_monster_index_part*.md`, rows read `| Name | Level | Role | XP | Era | Source | File |`. Search for lines with `| 3 | ` and the role word (`Soldier`, `Minion`, `Elite`); add `MM3/MV` for updated math only.
- **A named entry:** search the feat index (`05/00`), item index (`06/00`) or monster index for the name at the start of a row (`| Cleave`), then read the file in the last column.
- **A rule by page:** headings end with their source cite, so `(RC p. 126` or `(DMG pp. 56` finds the section that holds that page; a `[REF: … → file]` pointer names the corpus file to read.
- **A core-file section:** the section map in §4 gives line ranges; read only those lines.
- **A catalog file:** `00b_file_map.md` lists every file in folders 04–10 with what it holds, its size and how the catalogs are organized. Search it for a name; don't load it whole.
- **An errata callout:** search for `> **Errata (` near the entry.

### Quick finds

Rules a game master looks up often, by file and heading. Search the file for the heading text, or find its line range in the §4 section map.

| Rule | File | Heading |
|---|---|---|
| Short and extended rests, action points | `01_core_mechanics_and_skills.md` | Rest and Recovery |
| DCs for checks | `01_core_mechanics_and_skills.md` | Difficulty Class by Level |
| Passive checks, opposed checks, taking 10 | `01_core_mechanics_and_skills.md` | Passive Skill Checks; Opposed Checks, Taking 10, Passive Checks |
| Hiding and sneaking | `01_core_mechanics_and_skills.md` | Stealth |
| Surprise | `02_combat_and_conditions.md` | Surprise |
| Searching a room | `02_combat_and_conditions.md` | Searching the Room |
| Combat advantage, flanking, cover, concealment | `02_combat_and_conditions.md` | Combat Advantage and Flanking; Cover; Concealment |
| Conditions (prone, dazed, slowed and the rest) | `02_combat_and_conditions.md` | Conditions |
| Saving throws, ongoing damage | `02_combat_and_conditions.md` | Saving Throws; Damage |
| Charge, run, second wind, delay, ready, opportunity attacks | `02_combat_and_conditions.md` | Charge; Run, Second Wind, Shift; Crawl, Delay, Drop Prone; Ready an Action; Opportunity Attack |
| Healing surges, dying | `02_combat_and_conditions.md` | Hit Points and Healing; Dying and Death |
| Buying, selling, starting money | `06_equipment_and_magic_items/01_mundane_equipment.md` | Starting Wealth, Monster Gear, Selling |
| Carrying and encumbrance | `06_equipment_and_magic_items/01_mundane_equipment.md` | Carrying, Lifting, Dragging |
| Encounter XP budget, treasure | `03_math_and_design_chassis.md` | §1, §2 |
| A monster | `07_monsters_and_traps/00_monster_index_part*.md` | search the name |

## 2. Precedence (highest first)

1. **Errata.** In the core files (00–03) official errata are applied to the text; where an erratum changed a general rule, the old wording appears only in a Legacy Variant callout. In the catalog folders (04–08) each entry keeps its `> **Errata (…):**` callouts, and **a callout always wins over the entry it belongs to, whether it appears before, inside or after the entry text**. Most callouts are already reflected in their entry, but not all: many 08/2012 Rules Update errata to PHB3, PSP, MP2 and HOS powers, feats and paths appear only in the callout, so read the callout before using the entry.
2. **Specific beats general.** A power, feature, item or stat block that states an exception overrides the general rule.
3. **General rules: the *Rules Compendium* (RC) wins** over the PHB, PHB2, DMG and DMG2 (Stealth and hiding, cover and concealment, skill DCs by level, skill challenges, dying and death saves, forced movement, grabbing and escaping, magic item rarity and sale). The RC text is the main text; the older rule appears only in a `> **Legacy Variant (BOOK p. X):**` callout.
4. **Monster math: MV and MVNV > MM3 > MM2 > MM.** Design new monsters with the post-errata tables in `03_math_and_design_chassis.md` §5 (DMG pp. 184–185 as revised, DMG2 p. 133). Monsters first printed before MM3 (15 June 2010) are tagged `[Pre-MM3 Math]` in the catalogs; MM3 and later monsters are tagged `[MM3/MV Updated Math]`. **Corpus policy (not a printed rule):** when building encounters, choose `[MM3/MV Updated Math]` monsters first, and update any `[Pre-MM3 Math]` monster before play with the procedure in "Running `[Pre-MM3 Math]` monsters" (`03_math_and_design_chassis.md` §5). Its printed damage is about 60% of the current table, and its accuracy follows the older role-based values.
5. **Glossary terms:** the RC glossary, then HOFL, HOFK, RU12, PHB3, PHB2, DMG2, DMG, PHB; monster terms MV > MVNV > MM3 > MM2 > MM (`02b_glossary_and_keywords.md`).
6. **Skill DCs by level:** RC p. 126. A DC printed in a specific power, trap or skill challenge stands.
7. **Item rarity and treasure:** a rarity printed with the item, then the RU12 rarity list (RU12 pp. 138–140), then the RU12 default (uncommon). Treasure: RC pp. 295–302; the DMG parcel method is an alternative.
8. **Essentials builds stand beside the classic classes.** Builds from HOFL, HOFK, HOS, HOEC, HOTF and similar books are options, not replacements, and are tagged `[Essentials Build]`; classic builds are tagged `[Classic AEDU]`.
9. **Setting rules** apply only in their setting and are tagged `Setting: <name>`.
10. **Guidance and runtime procedure are not rules.** `09_dm_guidance/` explains how the DMG and DMG2 intend the game to be run; `10_runtime/` sets the order in which the GM applies the rules and the records kept in play. Neither overrides a rule in files 00–08.
11. Otherwise the later publication wins.

## 3. Markers Used in the Corpus

| Marker | Meaning |
|---|---|
| `(BOOK p. X)` / `(BOOK pp. X–Y)` | Source book code and printed page. BOVD also uses `PB` (Player's Book) and `DMB` (DM's Book). |
| `> **Legacy Variant (BOOK p. X):**` | An older printing of a rule that a later book replaced. Use only if the group chooses the older rule. |
| `> **Errata (…):**` | Kept from the split files in the catalog folders: an official erratum to the entry it belongs to (usually printed after the entry; sometimes before it or inside it). The erratum wins over the printed text. |
| `(ERRATA INCOMPLETE: …)` | An erratum changed this text, but the new wording is missing from the sources. Treat it like `[AMBIGUOUS: …]` (`10_runtime/01_gm_procedure.md` §9, convention R3). |
| `[RESOLVED online: …]` | Errata wording that the books and official errata documents in the library lack, taken from the named web source (most often the D&D4 Wiki). Use it, but treat it as less certain than printed text, and say so if a ruling depends on it. |
| `> **4e Rules Update (p. X):**` | Kept from the split files: a later general rule replaces or adds to the text beside it. |
| `> **Rule Override / Variant (p. X):**` | The book changes or expands another book's rule. |
| `> **Optional house rule (BOOK p. X), off unless adopted in session zero — NAME:**` | A rule the book offers as optional (for example the DMG p. 189 fumble rule). Off unless the group adopts it and records it in `optional_rules_on` (`10_runtime/02_game_state_template.md` §1). |
| `**Corpus policy**` / `*corpus convention*` | A ruling made by this corpus where the books are silent or contradict each other, with the reason given. Follow it like a rule, below any printed rule; the group may change it at session zero. |
| `> **Template note (BOOK p. X):**` / `Extraction note` / `Phase 4 audit note` | Notes added while building the corpus: how an entry was assembled or what the source lacks. Not rules. |
| `(BOOK glossary)` | A glossary entry from that book's own glossary list, which prints no page (`02b_glossary_and_keywords.md`). |
| `[REF: …]` | Defined elsewhere. Where the cited page or named entry is in this corpus, `→` names the file (and the section, when the page holds only one): ``[REF: Squeeze, PHB p. 292 → `02_combat_and_conditions.md`, "Squeeze"]``. The target follows the corpus's precedence (§2): a PHB or DMG rule points to the RC version in the core files, an MM monster to its MV reprint. A pointer without `→` usually names a rule that **is** in the corpus under its RC or current name: search the headings (§1, Searching the corpus) before treating it as missing. Only pointers to lore, or to a book outside the library (Dungeon Master's Kit, Dungeon Delve, *Dragon*), are absent. |
| `[Sic]` | Printed that way; kept unchanged. |
| `_Flavor:_ …` | Directly under a power's or magic item's title (an item's may follow its 4e Rules Update rarity line): the book's italic flavor line, from the PDF. Description only; it never adds or changes a rule. |
| `_Description (p. N):_ …` | Under a monster family heading, or the family's first stat block: the first sentence or two of the opening paragraph the book prints for the family (in MM3 and the Dark Sun Creature Catalog, for each creature), from the PDF. Description only. |
| `[AMBIGUOUS: …]` | The source is unclear or incomplete. Do not guess a value: where the note offers readings, follow `10_runtime/01_gm_procedure.md` §9 step 5; where a number or line is missing, follow convention R3 there. |
| `[Classic AEDU]` / `[Essentials Build]` | Class build type (catalog folders). |
| `[Pre-MM3 Math]` / `[MM3/MV Updated Math]` | Monster math era (monster catalog). |
| `Setting: <name>` | Rule applies only in that campaign setting. |
| `Superseded printing: …` | A later printing of the same item, power or monster replaces this one (catalog folders). |
| `⚃ ⚄ ⚅` (or `5 6`) | Recharge die results. |
| `[W]` | Weapon damage dice. |

## 4. Files

Lines and approximate tokens (characters ÷ 3.8) tell an agent what a file costs to load.

| File | Contents | Load for | Lines | ≈ Tokens | KB |
|---|---|---|---:|---:|---:|
| `00_SYSTEM_INDEX.md` | This file: routing, precedence, tags, the core files and folders, book codes. | Always (first) | 253 | 6,500 | 24 |
| `00b_file_map.md` | Every file in folders 04–10, with what it holds and what it costs to load; how the catalogs are organized. | Look-up: search it for a file or entry name | 193 | 9,800 | 36 |
| `01_core_mechanics_and_skills.md` | Checks, DCs by level, ability scores, levels, skills, skill challenges, exploration, vision and light, rest, action points, traps and hazards in play, disease, poison, 2012 general updates. | One section at a time, when its rule comes up (section map below) | 1,155 | 21,000 | 78 |
| `02_combat_and_conditions.md` | Combat sequence, surprise, initiative, actions, movement, falling, flying, forced movement, terrain and terrain powers, how powers work (formats, targeting, areas, keywords), attacks, cover, concealment, damage, durations, saves, conditions, actions in combat, mounted and aquatic combat, hit points, dying. | §8 Conditions always in play; other sections when their rule comes up | 1,172 | 24,300 | 90 |
| `02b_glossary_and_keywords.md` | Every glossary merged: rules terms (Part A), monster terms (Part B), book-specific terms by book (Part C). | Look-up: search for the term | 1,375 | 40,600 | 151 |
| `03_math_and_design_chassis.md` | Encounter building, XP, quests, treasure and parcels, item values, improvised damage, monster stat blocks and design math, elites, solos, minions, templates, themes, NPCs, companions, trap design, random encounters and dungeons, house rules, sample skill challenges. | Design; awarding XP and treasure | 2,539 | 48,900 | 182 |

### Section map of the core files

Line numbers let an agent read one section instead of a whole file. Approximate tokens are characters ÷ 3.8.

**`01_core_mechanics_and_skills.md`**

| Section | Lines | ≈ Tokens |
|---|---|---:|
| 1. Foundations | 16–131 | 2,000 |
| 2. Creatures, Ability Scores, and Advancement | 132–260 | 2,300 |
| 3. Skills | 261–600 | 5,500 |
| 4. Skill Challenges | 601–764 | 4,100 |
| 5. Exploration and the Environment | 765–948 | 2,800 |
| 6. Rest, Milestones, and Action Points | 949–974 | 500 |
| 7. Traps, Hazards, Disease, and Poison | 975–1098 | 2,600 |
| 8. General Rules Updates (August 2012) | 1099–1156 | 700 |

**`02_combat_and_conditions.md`**

| Section | Lines | ≈ Tokens |
|---|---|---:|
| 1. The Combat Sequence, Surprise, and Initiative | 16–142 | 2,300 |
| 2. Action Types and the Structure of a Turn | 143–178 | 700 |
| 3. Movement, Distance, Falling, Flying, and Forced Movement | 179–350 | 3,500 |
| 4. Terrain Features | 351–574 | 5,600 |
| 5. Understanding Powers | 575–765 | 3,900 |
| 6. Making Attacks and Attack Modifiers | 766–847 | 1,600 |
| 7. Damage, Durations, and Saving Throws | 848–898 | 900 |
| 8. Conditions | 899–927 | 800 |
| 9. Actions in Combat | 928–1083 | 2,800 |
| 10. Mounted and Aquatic Combat | 1084–1137 | 1,100 |
| 11. Hit Points, Healing, Dying, and Death | 1138–1173 | 600 |

**`03_math_and_design_chassis.md`**

| Section | Lines | ≈ Tokens |
|---|---|---:|
| 1. Building Encounters | 16–411 | 7,300 |
| 2. Experience Points and Treasure | 412–1071 | 13,000 |
| 3. Magic Item Values, Prices, and Sale | 1072–1117 | 700 |
| 4. Improvised Actions and Improvised Damage | 1118–1152 | 900 |
| 5. Monster Design | 1153–1551 | 9,600 |
| 6. NPCs and Companion Characters | 1552–1884 | 5,500 |
| 7. Trap Design | 1885–1955 | 1,600 |
| 8. DM Tools: Random Encounters, Random Dungeons, House Rules | 1956–2154 | 2,400 |
| Appendix: Sample Skill Challenges | 2155–2540 | 7,600 |

**`02b_glossary_and_keywords.md`** (entries are `- **term**:` lines, A–Z within each part)

| Part | Lines | Look-up ranges |
|---|---|---|
| Part A. Rules Terms | 18–597 | A 20–70 · B 71–100 · C 101–149 · D 150–193 · E 194–221 · F 222–248 · G 249–261 · H 262–286 · I 287–312 · K 313–316 · L 317–334 · M 335–360 · N 361–366 · O 367–383 · P 384–422 · R 423–458 · S 459–533 · T 534–561 · U 562–568 · # 569–570 · V 571–578 · W 579–593 · Z 594–597 |
| Part B. Monster Terms | 598–634 | A 604–605 · B 606–607 · C 608–611 · D 612–612 · F 613–619 · G 620–620 · H 621–622 · # 623–623 · M 624–624 · R 625–625 · T 626–631 · V 632–632 · W 633–634 |
| Part C. Book-Specific Terms | 635–1376 | AP 639–664 · AV 665–688 · AV2 689–703 · BOVD 704–718 · DCD 719–737 · DCM 738–754 · DEMON 755–777 · DMA2009 778–806 · DP 807–821 · DSCC 822–848 · DSCS 849–873 · DSH 874–890 · ECG 891–910 · EPG 911–940 · FRCG 941–979 · FRPG 980–1001 · HOEC 1002–1017 · HOS 1018–1068 · HOTF 1069–1091 · MME 1092–1121 · MOTP 1122–1150 · MP 1151–1171 · MP2 1172–1197 · NCS 1198–1211 · OG 1212–1230 · PHBR_DB 1231–1243 · PHBR_TF 1244–1251 · PLA 1252–1275 · PLB 1276–1296 · PSP 1297–1319 · PrP 1320–1343 · UD 1344–1376 |

### Folders

Every file in these folders, with what it holds and its size, is listed in `00b_file_map.md`, which also explains how the catalogs are organized. Search it for a name; don't load it whole.

| Folder | Holds | Files | ≈ Tokens |
|---|---|---:|---:|
| `04_character_creation_and_classes/` | Character creation, races, themes, backgrounds, classes (each class file opens with a Power Index), paragon paths, epic destinies | 50 | 1,608,100 |
| `05_feats_and_rituals/` | Feats by tier and rituals, each with a generated index | 10 | 338,700 |
| `06_equipment_and_magic_items/` | Mundane equipment, magic item rules, magic items by slot, artifacts, boons; generated item index | 21 | 748,700 |
| `07_monsters_and_traps/` | Monster stat blocks by tier, monster rules, templates and themes, traps, hazards, diseases, lairs; generated monster index | 34 | 1,803,300 |
| `08_setting_and_planar_rules/` | Planes and Underdark, Dark Sun, Eberron, the Realms and Neverwinter, DM tools and variant rules | 4 | 111,000 |
| `09_dm_guidance/` | DM guidance, not rules: narration, pacing, improvising, adventures, campaigns | 3 | 22,700 |
| `10_runtime/` | Runtime layer: the GM procedure, the game state template, the character sheet | 3 | 24,100 |

## 5. Book Codes

Era: Pre = Pre-Essentials (before 15 June 2010); Ess = Essentials / Updated Math (MM3, 15 June 2010, and later).

| Code | Title | Year | Era | Category |
|---|---|---|---|---|
| DMG | Dungeon Master's Guide | 2008 | Pre | Core Rules |
| PHB | Player's Handbook | 2008 | Pre | Core Rules |
| DMG2 | Dungeon Master's Guide 2 | 2009 | Pre | Core Rules |
| HOFK | Heroes of the Forgotten Kingdoms | 2010 | Ess | Core Rules |
| HOFL | Heroes of the Fallen Lands | 2010 | Ess | Core Rules |
| RC | Rules Compendium | 2010 | Ess | Core Rules |
| RU12 | Rules Update 08/2012 — Entries Outside the Sourcebooks | 2012 | Ess | Errata |
| MP | Martial Power | 2008 | Pre | Player Options |
| AP | Arcane Power | 2009 | Pre | Player Options |
| DMA2009 | Dragon Magazine Annual (2009): The Best of D&D Insider | 2009 | Pre | Player Options |
| DP | Divine Power | 2009 | Pre | Player Options |
| PHB2 | Player's Handbook 2 | 2009 | Pre | Player Options |
| PrP | Primal Power | 2009 | Pre | Player Options |
| MP2 | Martial Power 2 | 2010 | Pre | Player Options |
| PHB3 | Player's Handbook 3 | 2010 | Pre | Player Options |
| PHBR_DB | Player's Handbook Races: Dragonborn | 2010 | Pre | Player Options |
| PHBR_TF | Player's Handbook Races: Tieflings | 2010 | Ess | Player Options |
| PSP | Psionic Power | 2010 | Ess | Player Options |
| BOVD | Book of Vile Darkness | 2011 | Ess | Player Options |
| HOS | Player's Option: Heroes of Shadow | 2011 | Ess | Player Options |
| HOTF | Heroes of the Feywild | 2011 | Ess | Player Options |
| DSH | Into the Unknown: The Dungeon Survival Handbook | 2012 | Ess | Player Options |
| HOEC | Player's Option: Heroes of the Elemental Chaos | 2012 | Ess | Player Options |
| AV | Adventurer's Vault | 2008 | Pre | Items |
| AV2 | Adventurer's Vault 2 | 2009 | Pre | Items |
| MME | Mordenkainen's Magnificent Emporium | 2011 | Ess | Items |
| DCD | Draconomicon: Chromatic Dragons | 2008 | Pre | Bestiary |
| MM | Monster Manual | 2008 | Pre | Bestiary |
| DCM | Draconomicon: Metallic Dragons | 2009 | Pre | Bestiary |
| MM2 | Monster Manual 2 | 2009 | Pre | Bestiary |
| OG | Open Grave: Secrets of the Undead | 2009 | Pre | Bestiary |
| DEMON | Demonomicon | 2010 | Ess | Bestiary |
| DSCC | Dark Sun Creature Catalog | 2010 | Ess | Bestiary |
| MM3 | Monster Manual 3 | 2010 | Ess | Bestiary |
| MV | Monster Vault | 2010 | Ess | Bestiary |
| MVNV | Monster Vault: Threats to the Nentir Vale | 2011 | Ess | Bestiary |
| FRCG | Forgotten Realms Campaign Guide | 2008 | Pre | Setting |
| FRPG | Forgotten Realms Player's Guide | 2008 | Pre | Setting |
| MOTP | Manual of the Planes | 2008 | Pre | Setting |
| ECG | Eberron Campaign Guide | 2009 | Pre | Setting |
| EPG | Eberron Player's Guide | 2009 | Pre | Setting |
| PLB | The Plane Below: Secrets of the Elemental Chaos | 2009 | Pre | Setting |
| DSCS | Dark Sun Campaign Setting | 2010 | Ess | Setting |
| PLA | The Plane Above: Secrets of the Astral Sea | 2010 | Pre | Setting |
| UD | Underdark | 2010 | Pre | Setting |
| NCS | Neverwinter Campaign Setting | 2011 | Ess | Setting |

**Code notes.** In PLB and other plane books, `MP` in a page reference means *Manual of the Planes* (MOTP), not *Martial Power*; `PH` means PHB. The Dungeon Master's Kit, Dungeon Delve, Dungeon Magazine Annual and individual *Dragon* issues are not in the library; references to them stay as `[REF: …]`. Lore, adventures and delves are left out of the corpus on purpose (rules only); the exceptions are power flavor lines and monster family descriptions, kept since Phase 5 for narration (§3 markers).
