# Brief 12: Levelling the Party

Status: **approved** (2026-12-14): the user decided L1, L8 and L9 and took every other suggestion in §6. The decisions
are in §7, which wins over §3, §4 and §6 where they differ. No code is written for this brief yet.

Goal: the party's one XP bank (Brief 11 §6 E16) takes the whole party from 1st level upward. When the bank reaches the
next level, every hero levels up together on a level-up screen: new hit points, feats, powers, ability increases and,
later, paragon paths and epic destinies, plus one optional retraining per hero. Everything comes from the corpus; the
places where the corpus leaves the choice to the DM, or where the house rules change the arithmetic, are listed in §6.

## 1. Corpus files consulted

| File | Sections used |
|---|---|
| `01_core_mechanics_and_skills.md` | §2 "Gaining Levels (RC pp. 85–87)" (level table, the seven level-up steps), "Retraining (RC p. 87)" |
| `04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md` | §2 "Character Advancement Table (PHB p. 29)", "The Three Tiers (PHB pp. 28–29)", "Starting at Higher Level (DMG p. 143)" (with Powers by Class Level and Quick Hit Points); §3 "Paragon Paths (PHB p. 53)", "Epic Destinies (PHB p. 53)", "Gaining an Epic Destiny (PHB pp. 172–173)" |
| The eight PHB class files (`02_classes_martial/fighter.md`, `ranger.md`, `rogue.md`, `warlord.md`; `03_classes_arcane/warlock.md`, `wizard_part1of2.md`; `04_classes_divine/cleric.md`, `paladin.md`) | Class traits tables ("Hit Points per Level Gained"); class features that grow with level (Sneak Attack, Hunter's Quarry, Arcanist's Spellbook and others); "Level N" power sections from 2 to 29 |
| `04_character_creation_and_classes/01a_races.md` | racial powers and traits that improve at 11th and 21st level |
| `04_character_creation_and_classes/06_paragon_paths_and_epic_destinies/01_paths_martial.md`, `02_paths_arcane.md`, `03_paths_divine.md`, `06_epic_destinies.md` | the PHB paragon paths (for example "Kensei (PHB p. 87)") and the four PHB epic destinies |
| `05_feats_and_rituals/01_feat_rules_and_summaries.md` | "Choosing Feats (PHB p. 192)", "Heroic Tier Feats (PHB p. 193)", "Paragon Tier Feats (PHB p. 202)", "Epic Tier Feats (PHB p. 206)" |
| `03_math_and_design_chassis.md` | §1 "Target XP Reward (DMG p. 57)", "Multiple Characters per Player (DMG2 p. 35)"; §2 "Experience, Treasure, Intangibles (RC pp. 289–291)", "Earning XP (DMG pp. 120–121)", "Varying the Rate of Advancement (DMG p. 121)", "Experience at the Table (DMG pp. 121–122)" |
| `06_equipment_and_magic_items/10_boons_and_alternative_rewards.md` | "A Reward-Based Game (DMG2 p. 138)", "Fixed Enhancement Bonus (DSCS p. 209)" |
| `10_runtime/01_gm_procedure.md` §7 "Levelling Up"; `10_runtime/03_character_sheet.md` §5 "Level-Up Checklist" | the order of the steps (runtime procedure, not rules) |

## 2. What the corpus covers, and what it doesn't

**Covered, in full, for all eight PHB classes:** the XP table to 30th level; the level-up steps; the power schedule;
hit points per level; class features that grow; every PHB class power from level 1 to 29; the PHB paragon paths with
their features and powers; the four PHB epic destinies; heroic, paragon and epic feats; retraining. The concern that
the corpus might stop at 1st level doesn't hold: the PHB class files have 591 class powers in all (215 of them at levels
2–10), and the game has imported only the 1st-level ones (113 entries, counting racial powers and basic attacks).

**Not in the corpus, or left to the DM** (each is a question in §6):
- How the XP thresholds work with a bank that isn't divided among the heroes (the corpus divides; your house rule
  doesn't). This is the biggest one: see L1.
- When a level is taken: the DMG leaves it to the DM ("immediately on reaching the XP, at the next extended rest, or at
  the end of the session").
- What happens to **current** hit points and remaining healing surges when a hero gains a level partway through a day.
  The corpus only changes the maximums.
- Whether the "+1 to two" ability increase must go to two different scores. The RC says "two scores of your choice each
  rise by 1", which I read as two different scores, but it doesn't say so outright.
- Magic items: the corpus's numbers assume heroes find enhancement bonuses as they level. The game has no treasure yet,
  so heroes would fall behind monsters of their level. The corpus offers two optional fixes (L8).

## 3. Rules extracted

**XP and levels (RC pp. 85–87, 289–291).** XP is never lost and never resets. Totals: 1,000 for 2nd level, 2,250 for
3rd, 3,750 for 4th, 5,500 for 5th, 7,500 for 6th, 10,000 for 7th, 13,000 for 8th, 16,500 for 9th, 20,500 for 10th,
26,000 for 11th, and so on to 1,000,000 for 30th. The corpus divides each encounter's XP by the number of characters,
and builds the table for "eight to ten encounters per level" (DMG p. 121). A standard encounter for four 1st-level
heroes is 400 XP (DMG p. 57), so each hero earns 100.

**Gaining a level (RC pp. 85–87).** New capabilities work as soon as the level is gained. In order:
1. Ability scores: +1 to two scores at 4, 8, 14, 18, 24 and 28; +1 to every score at 11 and 21.
2. One-half level rises at each even level (defenses, attacks, skills, ability checks, initiative).
3. Paragon path at 11, epic destiny at 21.
4. Hit points: the class's per-level amount (fighter and paladin 6; cleric, ranger, rogue, warlock and warlord 5;
   wizard 4), plus 1 per point of Constitution increase. If the Constitution modifier rises, +1 healing surge per day.
5. Class features gained or improved.
6. Feats: one at each even level, plus one at 11 and 21. Heroic feats only until 11th; paragon feats from 11th; epic
   feats from 21st.
7. Powers by the class schedule (below). A hero can't pick a power it already has.

**Power schedule (PHB p. 29), classic classes.** Utility powers at 2, 6, 10, 16 and 22; encounter attacks at 3 and 7;
daily attacks at 5 and 9; paragon path encounter attack at 11, utility at 12, daily attack at 20; epic destiny utility at
26. From 13th level the hero **replaces** a lower-level power with a new one of the new level instead of gaining one:
encounter at 13, 17, 23, 27; daily at 15, 19, 25, 29. At-will attacks stay at two and grow at 21st level (each at-will's
own "Scaling" line).

**Class features that grow** (examples from the class files): Sneak Attack +2d6 / +3d6 at 11 / +5d6 at 21; Hunter's
Quarry +1d6 / +2d6 / +3d6; Warlock's Curse likewise; *divine challenge* radiant damage 3 / 6 / 9 + Cha; *turn undead*
and *healing word* areas and dice grow at 11 and 21; *inspiring word* adds 1d6 more at 6, 11, 16, 21 and 26. Racial
powers improve at 11 and 21 (for example *dragon breath* +4 and 2d6 at 11th). The power importer skips all of these
lines today (Brief 07 §7: "heroes are 1st level for now").

**Wizard spellbook (PHB p. 158).** Each time a level gives a daily or utility spell, the wizard adds **two** spells of
that level to the book. After an extended rest, the wizard prepares as many dailies and utilities as it can cast per day
for its level, with no spell twice. Rituals: two more at 5, 11, 15, 21 and 25 (rituals are out of scope, Brief 07 D8).

**Retraining (RC p. 87).** At each new level, change **one** feat, power or trained skill (a required power replacement
at 13th and later doesn't count). A feat needs its prerequisites met and can't be one that something else depends on or
that a class feature grants. A power must be the same usage, the same class, and the same or lower level; class
features and paragon or epic powers can't be retrained. A skill must be another class skill, and a skill the class
fixes can't be swapped.

**Paragon paths (PHB p. 53).** Chosen at 11th level, in addition to class features and powers. Each path has
prerequisites (usually the class) and adds a new action point use. PHB paths: four per class, three for the warlock (31
in all). Paragon multiclassing is an alternative, but multiclassing is out of scope (Brief 07 D8).

**Epic destinies (PHB pp. 172–173).** Chosen at 21st level after the other 21st-level gains; if not chosen then, any
later level, with every missed benefit gained at once. PHB destinies: archmage, deadly trickster, demigod, eternal
seeker. *Immortality* has no mechanical effect.

**One level for several characters (DMG2 p. 35).** "When one of a player's characters gains a level, all that player's
characters do." This supports your house rule that every hero is always at the party's level.

**Starting at higher level (DMG p. 143).** A new character built at a higher level: build it as at 1st level, then
apply the ability increases, paragon path, feats and powers for its level (the "Powers by Class Level" table lists
which power levels it knows). Retraining means the level at which a feat was taken generally doesn't matter, within the
tier limits.

## 4. Proposed design

### 4.1 Core (pure C#, tested)
- **`PartyProgress`** owns the XP bank (moved from `ExplorationSession.Xp`), the party level, the next threshold and
  whether a level-up is waiting. It doesn't level anyone itself.
- **`CharacterBuild` keeps a history of choices per level**: for each level, the feat, powers, ability increases,
  paragon path or epic destiny and the retraining taken. Saved heroes already store a build as player save data, so
  the history is saved with them. The sheet is always computed from the build (as today), so the level-up only adds
  choices; it never edits numbers by hand.
- **`Advancement`** (the corpus tables as data under `Assets/Content/rules/`): XP totals, the power schedule, the
  ability increase levels, feat levels, and per-class hit points per level (already in the class content).
- **`LevelUpPlan.For(build, newLevel)`** lists what the hero must choose and what it gains automatically, and
  **`CharacterBuilder.Validate`** grows to check every level's choices (power counts and levels, feat tiers and
  prerequisites, the retraining limits, "two different scores", no duplicate powers).
- **Levelling the party is atomic**: either every hero's choices for the new level are complete and the whole party
  moves up together, or nobody does. That keeps "everyone is always the same level" true at all times.
- **Auto-pick**: a rules-legal default for each choice (the class's suggested build where the PHB gives one, else the
  first supported option). Computer-run heroes and allies use it, and so does a "Suggest for me" button.

### 4.2 Content
- **Power import beyond 1st level.** `PowerSelection` widens from "PHB level 1" to "PHB levels 1–N" (N set by L5), and
  `PowerImport` stops discarding the "Level 11 / 21" and "at 6th level" scaling lines and turns them into level-scaled
  values. Each power keeps its `unsupported` note when the engine can't run it, as now.
- **Class features and racial powers** get their level tables (Sneak Attack, Hunter's Quarry, Warlock's Curse, divine
  challenge, *turn undead*, *healing word*, *inspiring word*, racial powers).
- **Feats:** the feat list (81 PHB heroic feats today) gains the paragon tier when paragon levels are opened (L5).
- **Paragon paths and epic destinies** as new content kinds, imported from the corpus like powers, when their tiers
  open.
- **Utility powers.** Every class gets one at 2nd level, and the engine runs few of them today (many are reactions,
  movement or out-of-combat effects). Each utility that can't run is shown as such (L6, L7).

### 4.3 When levelling happens
When the bank reaches the threshold, the party panel shows "Level 2 ready". The level is taken at the next rest (L2):
the rest screen offers **Level up** first, then the rest goes ahead. Levelling is never offered during a fight.

### 4.4 The level-up screen (Presentation)
Same UI style as the creation screen:
- **Party view**: one tab per hero, each with a tick when its choices are complete. **Done** is enabled when every tab
  is ticked. **Suggest for me** fills one hero (or all) with the auto-pick, which you can then change.
- **Per hero**, only the steps this level has, in corpus order: ability increases (4, 8, 11, ...), feat, new powers or
  the required replacement, paragon path or epic destiny, the wizard's two spellbook additions, then **Retrain
  (optional)**.
- **Power and feat lists** show each option's full corpus text and source, with options the engine can't run yet shown
  greyed out with the reason (L6).
- **Review page**: the sheet with every changed number shown old → new (hit points, defenses, attacks, skills, surge
  value), plus what improved by itself (for example "Sneak Attack is now +3d6").
- A **test-only** control in the sandbox and exploration test levels grants XP or sets the party level (L13), so
  higher levels can be tested without playing every fight.

### 4.5 Tests
XP thresholds and the house-rule scaling (L1); the full level-up step list for each class from 1 to 10 (then to 30 as
tiers open); hit points by level for each class against the DMG "Quick Hit Points" formulas; half-level changes at even
levels; ability increase rules; feat tier limits; the power schedule including replacements from 13th; every retraining
restriction; the wizard spellbook; atomic party levelling; auto-pick always producing a valid build.

## 5. Not in this brief
Treasure and magic items (except the stand-in for their math in L8), rituals, multiclass and paragon multiclassing,
hybrid characters, Essentials builds and other books' powers, themes and backgrounds, recruiting new heroes in the
game world (the build tool for it is in L12), and saving and loading the game.

## 6. Questions and suggested defaults

Answer by number; "all as suggested" takes every suggestion.

| # | Question | Suggestion |
|---|---|---|
| L1 | **XP pace with the shared bank.** The corpus divides XP among the heroes and sets the table for that. With the whole XP going into one bank and the table as printed, a party of four reaches 2nd level after two or three fights instead of eight to ten, and roughly four times as fast all the way up. | Keep one bank, but the next level needs **the table's total × the number of heroes in the party**. With four heroes, 2nd level is 4,000 XP in the bank and 3rd is 9,000. This is the corpus pace, and the party panel shows it as "4,000 XP for level 2". Heroes who died count until they are removed from the party. If you'd rather level faster on purpose, say "printed table", or name a multiplier. |
| L2 | **When a level is taken.** The DMG leaves it to the DM: as soon as the XP is reached, at the next extended rest, or at the end of the session. | **At the next rest, short or extended.** It never happens in a fight, and a short rest is already a calm moment out of combat. You can postpone it and keep exploring; the panel keeps reminding you. |
| L3 | **Current hit points and surges when a level is gained mid-day.** The corpus only raises the maximums. | Current hit points rise by the hit points gained, and a new healing surge (from a higher Constitution modifier) is added to the remaining ones. Newly gained powers are ready to use (the corpus says new capabilities work at once). |
| L4 | **Several levels at once** (for example from the test control in L13). | One level at a time, in order, each with its own choices and its own retraining. |
| L5 | **Which levels to open now.** The corpus has everything to 30th, but every level adds powers the engine must run, and today's monsters are levels 1–3. | Build the system for 1–30, but import, test and open **levels 2–10 (the heroic tier)** now. The party stops at 10th level until the paragon brief opens 11–20 (paths, paragon feats); XP keeps banking. Epic tier after that. |
| L6 | **Powers the engine can't run yet.** Brief 08 set out to make all 113 imported 1st-level powers runnable; many higher-level powers will need new engine pieces too, so at first some options won't run. | Show them greyed out with the reason, and don't allow picking them, unless a step has no runnable option at all; then any option may be picked, marked "not yet usable in combat". Each engine batch turns more on, as with the 1st-level powers. |
| L7 | **Utility powers** (2nd, 6th and 10th level). Many are reactions, movement or out-of-combat effects. | Add a utility power engine batch to this brief's build, starting with the 2nd-level PHB utilities, using the same rule as L6 for the rest. Out-of-combat use waits for Brief 11 E15's "later". |
| L8 | **Magic item math.** Heroes are expected to find enhancement bonuses as they level; with no treasure in the game, they fall behind their monsters. The corpus has two optional fixes: DMG2 p. 138 ("A Reward-Based Game": +1 attack and damage at 2, 7, 12, 17, 22, 27; +1 to all defenses at 4, 9, 14, 19, 24, 29; replaces items) and DSCS p. 209 (fixed enhancement bonuses by level that **don't stack** with magic items, so later items still matter). | Turn on the **DSCS fixed enhancement bonuses** now. When treasure arrives, they keep working beside magic items without stacking, so nothing has to be undone. |
| L9 | **Retraining.** The RC allows one feat, power or skill swap at each new level, with limits. | As the RC: one optional swap per hero per level, offered as the last step of the level-up screen. No retraining at other times. |
| L10 | **The wizard's spellbook.** Two spells per daily or utility level; prepare after each extended rest. Brief 07 G4 has the wizard pick its daily before each fight for now. | Follow the corpus now that rests exist: a "Prepare spells" panel after each extended rest (the last choice is kept if you skip it). The level-up screen adds two spells to the book at each daily and utility level. |
| L11 | **Ability increases at 4, 8, 14, ...** "Two scores of your choice each rise by 1": two different scores? | Yes, two different scores. |
| L12 | **Heroes who join later** (a new hero or a replacement for a dead one) must be at the party's level. | Use DMG p. 143 "Starting at Higher Level": the creation screen builds a 1st-level hero, then runs the level-up steps up to the party's level in one go. Recruiting in the world comes later; the hero screen can use it now, and the example heroes can be made at any level for testing. |
| L13 | **A test control** to grant XP or set the party level. | Yes, test-only, like the grid toggle: hidden in the final game. |
| L14 | **Ability, feat and power auto-pick** for computer-run heroes and the "Suggest for me" button. | Use the PHB suggested build for each class (key ability first; the build's suggested feat and powers where given), otherwise the first runnable option. The smarter hero AI work can improve it later. |
| L15 | **Paragon paths and epic destinies** when those tiers open. | PHB paths and destinies only, any whose prerequisites the hero meets; paragon multiclassing stays out with multiclassing. The 21st-level choice is required at 21st (no "choose later"). |
| L16 | **Monsters for higher levels.** Today's roster is levels 1–3, so a 4th-level party will have nothing fair to fight. | No change here: the separate monster work keeps adding creatures by level, and encounters keep being built from the party level's XP budget (Brief 09). |

## 7. Decisions (2026-12-14)

- **L1 (user's house rule for XP, replaces Brief 11 §6 E16's "goes in whole").** The XP needed for each level stays at
  the standard table (1,000 for 2nd level, 2,250 for 3rd, and so on), because players who know 4e expect it. After each
  fight, the encounter's XP is **divided by the number of heroes, rounded down**, and that share goes into the party's
  one bank. Every hero is still always at the party's level. This is the corpus's per-character share (RC pp. 289–291),
  kept as a single number for the party.
  - Reading taken (easy to change): "the number of heroes" counts every hero in the party for that fight, including one
    who died in it, as Brief 11 E16 suggested.
  - Code change this needs: `ExplorationSession`'s fight wrap-up adds the whole XP today (Brief 11 §7); it will divide
    first. The party panel shows the bank against the standard table ("620 / 1,000 XP to level 2").
- **L8.** Use the **DSCS fixed enhancement bonuses** (DSCS p. 209) for now. In the final game the only source of these
  bonuses is magic items; when magic items are built, the fixed bonuses are **removed**, not kept beside them. Build them
  as one switch in the rules data so removing them is a single change.
- **L9.** As suggested for now: one optional retraining per hero per level. A full respec option for the final game may
  come later; that is the user's decision to make then.
- **L2–L7, L10–L16:** as suggested.

## 8. Build notes

Built as designed. Small gaps were filled as follows; say if any should differ.

**Rules readings**
- A power slot takes a power of the new level **or lower** (DMG p. 143, "you may keep lower-level powers instead").
  A wizard's new spellbook entries are of exactly that level (PHB p. 158).
- A wizard prepares as many daily and utility spells as it uses a day, with no per-level limit (PHB p. 158 wording).
- Expanded Spellbook adds one daily spell for every daily level already known when taken (PHB p. 195) and cannot be
  retrained away.
- The Dilettante power is not retrainable. Retraining only replaces things the hero had before this level.
- The DSCS enhancement bonus applies to every hero attack and damage roll (racial powers too); a critical hit adds the
  bonus in d6s. The switch is `fixedEnhancement.enabled` in `Assets/Content/rules/advancement.json`.
- "Reliable" (02 keyword table: not expended if it misses every target) is now handled.
- Cure light wounds spends no surge, so Healer's Lore doesn't add to it.

**Game defaults**
- The XP bank is not saved between runs (there is no save game yet). A new exploration starts at the party level's
  threshold.
- Heroes who died level with the party.
- Examples that level up in the world are not saved; saved heroes are. In the hero list, levelling an example makes a
  saved copy.
- A party must be all one level to explore; the list offers to raise the others with suggested choices. Sandbox
  fights allow mixed levels.
- Only 1st-level heroes can be edited in the creation screen.
- The test controls are "XP (test)" in exploration and "Level up (test)" in the hero list.
- Shield (wizard utility 2) is offered only when it turns the hit into a miss.
- The rule that an unusable power can be picked only when a slot has nothing usable is applied by the screen and the
  auto-pick, not by `CharacterRules.Validate`.

**Not done**
- **Most powers of levels 2–10 are not usable in combat yet**: 24 of 123 attack powers and 11 of 92 utility powers
  run. They show greyed out, and can be picked only where a slot has nothing usable. This is the next engine work.
- The level-up screen and prepare panel compile but have not been tried in the game.
- Paragon paths and epic destinies (levels 11 and 21) are outside the opened tier.
- Noticed, not changed: the tiefling's fire resistance is not implemented.
