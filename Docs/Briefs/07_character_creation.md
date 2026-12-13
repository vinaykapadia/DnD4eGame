# Brief 07: Character Creation (1st Level)

Status: **approved with changes** (2026-12-13); see §5. The scope grew to all eight PHB classes and races, so §6 adds the rules for the four added classes and races as they are read.

Goal: heroes come from real builds instead of the hand-made stand-in fighter. A player picks a race, class, ability scores, skills, a feat, powers and gear; the engine computes every number from the corpus rules, and the result fights in the sandbox. Levelling up is a later brief.

## 1. Corpus files consulted

| File | Sections used |
|---|---|
| `04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md` | §1 "Creating an Adventurer (RC pp. 75–84)": steps, Class Roles, Generating Ability Scores, Filling in the Numbers; "Starting Skills, Feats, Powers, Equipment (PHB p. 18)"; §2 "Character Advancement Table (PHB p. 29)" (1st-level row) |
| `04_character_creation_and_classes/01a_races.md` | "Racial Traits Overview (PHB p. 32)"; "Race Summary Table (PHB p. 34–48)" with the 08/2012 errata; the HOFL printings of Dwarf (p. 248), Eladrin (p. 254), Elf (p. 260), Human (p. 272) and the "Classic option kept" note for humans |
| `04_character_creation_and_classes/02_classes_martial/fighter.md` | "Fighter Class Traits / Builds / Class Features (PHB pp. 75–76)" with errata; Level 1 at-will, encounter and daily exploits (PHB pp. 77–78) |
| `04_character_creation_and_classes/02_classes_martial/rogue.md` | "Rogue Class Traits / Builds / Class Features (PHB pp. 116–117)" |
| `04_character_creation_and_classes/04_classes_divine/cleric.md` | "Cleric Class Traits / Builds / Class Features (PHB pp. 60–62)" with errata; deities |
| `04_character_creation_and_classes/03_classes_arcane/wizard_part1of2.md` | "Wizard Class Traits / Builds / Implements / Class Features (PHB pp. 156–158)" |
| `01_core_mechanics_and_skills.md` | §3 "Skill Check Modifier (RC pp. 123–125)" |
| `05_feats_and_rituals/00_feat_index_part*.md`, `01_feat_rules_and_summaries.md` | feat list, prerequisites (1,330 heroic feats in the index) |
| `06_equipment_and_magic_items/01_mundane_equipment.md` | "Starting Wealth (RC pp. 264–265)"; Armor, Shields, Weapons, Implements (RC pp. 265–275) |

## 2. The rules, summarized

**Steps (RC p. 75):** choose class and race; determine ability scores; choose powers; choose trained skills; choose feats; choose equipment (100 gp); fill in the numbers; add details (alignment, deity, background, languages).

**Ability scores (RC pp. 77–78):** three methods, racial bonuses applied after.
1. Standard arrays (preferred): Balanced 16, 14, 14, 11, 10, 10; Specialist 18, 14, 11, 10, 10, 8; Dual Specialist 16, 16, 12, 11, 11, 8.
2. Point buy: start from 8, 10, 10, 10, 10, 10 and spend 22 points (cost table in the file; an 8 must reach 10 before going higher).
3. Rolling: 4d6 drop the lowest, six times; "if the total of the ability modifiers before racial bonuses is below +4 or above +8, the DM can have the scores adjusted."

**Races (PHB p. 32, HOFL printings, 08/2012 errata):** each race gives +2 to one fixed ability and +2 to one of two others (human: +2 to any one), size, speed, vision, languages, skill bonuses, other traits and usually one racial encounter power. Speed comes from race, which replaces the placeholder speed 6.

**1st level (PHB p. 29, p. 18):** class features, racial traits, one feat (humans two), trained skills from the class, 2 at-will + 1 encounter + 1 daily attack power, 100 gp of gear.

**Numbers (RC pp. 79–80):** already implemented in `HeroFactory` for the stand-in fighter: HP = class base + Con score; surges = class + Con mod; defenses 10 + ½ level + the better ability of each pair + armor/shield/class/racial/feat bonuses; initiative ½ level + Dex mod; attack ½ level + ability + proficiency + others. New here: racial and feat bonuses, implements, and skill modifiers (½ level + ability + 5 if trained + armor check penalty for Str/Dex/Con skills + racial/feat bonuses).

**The four classic PHB classes, one per role:**

| Class | Role | HP 1st / surges | Defense | Key features that matter in combat |
|---|---|---|---|---|
| Fighter | Defender | 15 + Con / 9 + Con mod | +2 Fort | Combat Challenge, Combat Superiority, Weapon Talent (built) |
| Cleric | Leader | 12 + Con / 7 + Con mod | +2 Will | *healing word*, Healer's Lore, Channel Divinity (*divine fortune*, *turn undead*), holy symbol implement |
| Rogue | Striker | 12 + Con / 6 + Con mod | +2 Reflex | Sneak Attack (+2d6 once per turn with combat advantage and a light blade, hand crossbow, shortbow or sling), First Strike, Rogue Tactics (Artful Dodger or Brutal Scoundrel), Weapon Talent |
| Wizard | Controller | 10 + Con / 6 + Con mod | +2 Will | Arcane Implement Mastery (orb, staff or wand), spellbook (knows two dailies, prepares one per day), cantrips, ritual casting |

## 3. Proposed design

### 3.1 Rules engine (Core, tested)
- `CharacterBuild`: the player's choices (race, class, ability method and scores, racial ability choice, skills, feats, powers, gear, details). `CharacterBuilder.Validate(build)` lists every broken rule (wrong number of powers, point buy over 22, untrained-class skill, unmet feat prerequisite, over 100 gp, armor the class can't use without a feat, and so on), so the UI can explain what's missing.
- `HeroFactory` grows to take a validated build: racial bonuses, racial powers, feat effects, implements and skills.
- Races, classes, feats, gear and every 1st-level power are JSON content citing the corpus, like the monsters.

### 3.2 Content for this step
- **Classes:** fighter, cleric, rogue, wizard, with **all** of their 1st-level attack powers (so the player has real choices) and the class features above.
- **Races:** see D2.
- **Feats:** a short list the engine supports (see D5); the full catalog comes in the "more content" step.
- **Gear:** the PHB armor, shields, weapons and implements those four classes can use, with prices.
- **Example heroes:** the PHB "suggested build" for each class (one per class, with a race that suits it), so a party exists without going through the screens.

### 3.3 Creation screen (Presentation)
A step-by-step screen in the same UI style: race, class, abilities, skills, feat, powers, gear, details, then a summary sheet with every number and where it comes from. Each step shows what is still required. Saved heroes are **player save data** (JSON under the player's save folder), not rules content, so they never mix with `Assets/Content`.

### 3.4 Into the fight
The sandbox lets you pick which saved hero (or example hero) fights. A full party of several heroes is the next step in the plan, so this brief stops at one hero per fight unless you want both together (D9).

## 4. Gaps and decisions for you

| # | Question | Suggestion |
|---|---|---|
| D1 | Which classes first? | The four classic PHB classes above, one per role. Essentials builds and the other classes come later through data. |
| D2 | Which races first? | The eight PHB races (dragonborn, dwarf, eladrin, elf, half-elf, halfling, human, tiefling), using the HOFL reprints where they replace the PHB text. Each needs its racial power built (teleport, close blast breath, rerolls, and so on). If you'd rather go faster: human, dwarf, elf and halfling first. |
| D3 | Rolling ability scores: the rule says "the DM can have the scores adjusted" if the modifiers total below +4 or above +8, but not how. | Offer all three methods. With rolling, if the total falls outside +4 to +8, the game rolls again automatically. |
| D4 | Humans: HOFL gives every human *heroic effort*; the PHB (08/2012 update) lets a human choose *heroic effort* **or** an extra 1st-level at-will power. | Offer the PHB choice. |
| D5 | Feats: 1,330 heroic feats exist. | Start with a short list of combat feats that suit these classes and races, such as Weapon Focus, Toughness, Improved Initiative, Power Attack, Durable, Weapon Expertise, Implement Expertise, Backstabber, Human Perseverance, Action Surge, plus the bonus Ritual Caster. Add more with each content step. |
| D6 | Skills don't do anything in combat yet. | Choose and compute them now (they show on the sheet and are ready for exploration), but nothing uses them yet. |
| D7 | Gear: shop item by item with 100 gp, or pick a ready-made kit? | Both: a suggested kit per class that you can then change item by item. Only combat gear (armor, shields, weapons, implements) for now; adventuring gear later. |
| D8 | Out of scope for now? | Rituals, cantrips that only matter outside combat (*ghost sound*, *light*, *mage hand*, *prestidigitation*), languages, alignment rules, backgrounds, themes, hybrid and multiclass. Name, alignment and deity are stored as text. |
| D9 | One hero per fight in this step, with the party next? | Yes, keep them separate: this step ends with your own hero fighting the kobolds; the next step adds a party. |

## 5. Decisions (2026-12-13)

| # | Decision |
|---|---|
| D1 | **All eight PHB classes:** cleric, fighter, paladin, ranger, rogue, warlock, warlord, wizard (classic builds), with their PHB 1st-level powers. Other books' classes and powers come in the later content step. |
| D2 | **All eight PHB races:** dragonborn, dwarf, eladrin, elf, half-elf, halfling, human, tiefling (HOFL reprints where they replace the PHB text). |
| D3 | **Point buy only** (22 points from 8, 10, 10, 10, 10, 10). No standard arrays, no rolling. |
| D4 | As suggested: humans choose *heroic effort* or an extra 1st-level at-will power. |
| D5 | **Feats, middle road:** every heroic feat that a hero buildable with these races and classes could take, whose effect the engine supports. The list grows as classes and races are added. |
| D6–D9 | As suggested: skills chosen and computed now; a suggested kit per class, editable, combat gear only; rituals, non-combat cantrips, languages, backgrounds, themes, hybrid and multiclass left out; one hero per fight, party next. |
| Tooling | Powers are imported from the corpus Markdown into JSON by an editor tool, then checked by tests, instead of being typed by hand. |

## 6. Added classes and races (to be filled in as read)

Rules and gaps for paladin, ranger, warlock, warlord and for dragonborn, half-elf, halfling, tiefling are added here before their code is written.
