---
file: "01_core_mechanics_and_skills.md"
title: "Core Mechanics and Skills"
system: "D&D 4e"
load_for: "GM play: one section at a time, when its rule comes up (index §4 section map); content design"
authority: "Rules Compendium (RC) is the primary text; DMG, DMG2, PHB and RU12 add rules RC does not cover"
sources: "RC, DMG, DMG2, PHB, PHB2, RU12"
---

# Core Mechanics and Skills

**How to use this file.** Every rule block carries its source and printed page as `(BOOK p. X)`. Text taken from the *Rules Compendium* (RC) is the current rule. Blocks from other books appear only where RC is silent, and older numbers that RC replaced appear only in `> **Legacy Variant (BOOK p. X):**` callouts. Book codes are listed in `00_SYSTEM_INDEX.md`. Wherever an older block says "DC by level" or points to the DMG p. 42 or DMG2 p. 80 DC tables, use the Difficulty Class by Level table (RC p. 126, §3 below).

**Where else to look.** Combat, movement, terrain, attacks, conditions and the general keyword glossary: `02_combat_and_conditions.md` and `02b_glossary_and_keywords.md`. Encounter building, XP, treasure, monster and trap math, sample skill challenges: `03_math_and_design_chassis.md`. How powers work (power formats, attack types, targeting, areas of effect, keywords): `02_combat_and_conditions.md` §5. Character creation and hybrid and multiclass rules: `04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md`.

## 1. Foundations

### Creatures and Characters (RC p. 20)

| Term | Meaning |
|---|---|
| Creature | Any being that can act |
| Character | Usually a non-monstrous person: an adventurer or a DM-controlled character (nonplayer character, NPC) |
| Adventurer | Player-controlled character |
| Monster | DM-controlled creature, usually hostile |

Adventurers use character sheets; monsters and DM characters use stat blocks. Background creatures may have no statistics.

### Levels, Tiers, Milestones, Quests (RC pp. 21–22)

- Creatures have levels; adventurers earn experience points (XP) to level up, at about eight to ten encounters per level.
- Tiers: **heroic** (levels 1–10), **paragon** (11–20), **epic** (21–30).
- **Milestone:** completing two encounters without an extended rest. Each adventurer gains 1 action point; the DM can grant other rewards.
- **Quests** are major or minor and can conflict with one another. Completing one gives XP and possibly other rewards (see Appendix 2). [REF: Dungeon Master's Kit, quest creation]

### Making Checks (RC pp. 22–26)

1. Roll a d20.
2. Add all relevant modifiers, bonuses, and penalties.
3. Compare with the target number. A result equal to or higher than it succeeds.

| Modifier source | Notes |
|---|---|
| One-half level (round down) | Already included in monster stat blocks |
| Ability modifier | See Ability Modifiers (RC p. 63) |
| Persistent modifiers | Feats, curses, skill training, magic items, weapon proficiency |
| Temporary modifiers | Powers, circumstances, conditions (for example, partial cover: –2 to attack rolls) |

- **Attack roll** (RC pp. 24–25): the target number is a defense (AC, Fortitude, Reflex, or Will). Written as "Strength vs. Fortitude" or "+10 vs. Reflex". Combat advantage gives +2.
- **Skill check** (RC pp. 25–26): training gives +5. Adventurers are trained in a number of skills set by class; a typical monster has one or two. Written "DC 15 Athletics check". The DM sets DCs (see Difficulty Class by Level).
- **Opposed check:** each side rolls; the higher result wins.
- **Ability check** (RC p. 26): used when no skill or power applies. Use the most suitable ability modifier; otherwise it follows the skill and opposed check rules.
- **DM's best friend** (RC p. 25): especially favorable circumstances give +2 to a check; especially unfavorable ones give –2.

### Bonuses and Penalties (RC pp. 27–28)

Bonuses of the same type don't stack; use only the highest.

| Bonus type | Applies |
|---|---|
| Armor | AC, while wearing the armor |
| Enhancement | Magic weapon or implement: attack and damage rolls. Magic armor: AC. Neck item: Fortitude, Reflex, Will |
| Feat | From feats |
| Item | From magic items and other equipment |
| Power | From powers; usually temporary |
| Proficiency | Attack rolls with a proficient weapon, including weapon-keyword powers |
| Racial | From race |
| Shield | AC and Reflex while using a shield (other sources of a shield bonus mainly help a creature without a shield) |
| Untyped | Stacks, except with another bonus from the same named game element (only the highest applies) |

- Monster stat blocks already include their relevant bonuses.
- Penalties have no types and add together, except penalties from the same named game element (only the worst applies). Bonuses and penalties offset each other.

### Action Types (RC p. 28)

| Action | When available |
|---|---|
| Standard | One on your turn; the main action, and what attacks almost always require |
| Move | One on your turn; movement |
| Minor | One on your turn; simple activities such as opening a door or picking up an item |
| Immediate | Responds to a trigger on another creature's turn, interrupting or reacting; one per round |
| Opportunity | Like an immediate action but always interrupts; one on each turn other than your own |
| Free | On any turn; the DM can limit the number per round |

### Core Principles (RC p. 29)

- **Specific beats general:** a specific rule overrides a general one.
- **Always round down**, even if the fraction is ½ or larger, unless told otherwise.

### Table Rules and Improvisation (RC pp. 30–37)

- Suggested ways to handle an absent player: another player runs the character, the DM runs it, the character is absent, or the character fades into the background.
- A player who takes too long can be treated as delaying.
- Improvised actions are adjudicated by choosing a fitting skill, ability, or attack and a DC from Difficulty Class by Level. The rest of this section is play advice (omitted).

RC prints no dice notation; the PHB rule (with the percentile roll) is the only one in the library:

### Dice Notation (PHB p. 8)

- Dice are written as "d" + number of sides: **d4, d6, d8, d10, d12, d20**.
- `XdY + Z` = roll X dice with Y sides and add Z (e.g., `3d8 + 5`).
- **Percentile roll:** roll 1d10 for tens and 1d10 for ones to get 1–100. Two 10s = 100; otherwise a 10 on the tens die counts as 0 (tens die 10 + ones die 7 = 7).

> **Detail elsewhere:** action types in play, the structure of a turn and triggered actions are in `02_combat_and_conditions.md` §2.

### Dispensing Information (DMG p. 26–27)

**The Information Imperative (DMG p. 26):** information the PCs absolutely need to continue the adventure is given to them, never gated behind a failable check.

#### Passive Skill Checks (DMG p. 26)

- Track each character's **passive check = 10 + skill check bonus** for Perception, Insight, Arcana, Dungeoneering, History, Nature, and Religion.
- Use passive checks regularly; save active checks for when PCs want to learn more from your cues.
- **Perception:** determines how much of a room or area PCs notice immediately, including hidden creatures or objects.
- **Insight:** a character's passive Insight result often serves as the **DC for an NPC's Bluff check** (opposed Insight vs. Bluff). If the NPC's Bluff result is lower than any character's passive Insight, that character senses the NPC isn't being straightforward. Tell the player Insight is the reason.
- **Knowledge (passive):**

| Skill | Use Passive Check For |
|---|---|
| Arcana | Magic, the elements, the Elemental Chaos, the Feywild, the Shadowfell, the Far Realm; elemental, fey, or shadow monsters |
| Dungeoneering | Underground environments and terrain, navigating underground, stonework, fungi, subterranean animals, aberrant creatures |
| History | Regional history, chronological record, arts, literature, geography, warfare, nations, historical figures, laws, royalty and other leaders, legends, customs, traditions |
| Nature | Natural environments, wilderness navigation, the outdoors, terrain, climate, weather, plants, seasons, natural creatures, handling a natural beast, foraging |
| Religion | Gods, holy symbols, religious ceremonies, clergy, divine effects, theology, the Astral Sea and divine dominions, immortal and undead creatures |

#### Informing Players (DMG p. 26–27)

- **"Gotcha!" abilities:** describe monster abilities that change basic rules or tactics in game terms before they matter (e.g., a pit fiend's fire aura deals fire damage within 5 squares).
- **Game states, conditions, and effects:** always tell players when an enemy is **bloodied** [REF: PHB Bloodied → `02b_glossary_and_keywords.md`], is under a condition or effect, when it ends, and when an enemy heals (especially if it is no longer bloodied).
- **Magic items (DMG p. 27):** tell the players what an item is and does after they examine it over a **short rest** `[REF: PHB p. 263]`. Exception: very special items (including artifacts), but always reveal at least the numerical bonus.

## 2. Creatures, Ability Scores, and Advancement

### Level, Origin, Type, Keywords (RC pp. 60–62)

- Adventurers normally start at level 1 and reach at most level 30. Some monsters exceed 30. A monster's level sets its XP reward.

| Origin | Native to | Examples |
|---|---|---|
| aberrant | Native to or corrupted by the Far Realm | beholders, mind flayers |
| elemental | Elemental Chaos | demons, efreets, elementals, titans |
| fey | Feywild | cyclopes, eladrin, elves, gnomes, hags, treants |
| immortal | Astral Sea; they don't die of age | angels, devils |
| natural | Natural world | dragons, dwarves, goblins, humans, orcs, trolls |
| shadow | Shadowfell | nightmares, wraiths |

| Type | Description | Examples |
|---|---|---|
| animate | Given life by magic; doesn't need to breathe, eat, or sleep | golems, skeletons, zombies |
| beast | Ordinary or similar animals that act on instinct | bears, drakes, owlbears |
| humanoid | Human or humanlike, usually bipedal | elves, gnolls, hobgoblins, humans |
| magical beast | Beastlike but often intelligent, magical, or both | dragons, manticores, umber hulks |

- Adventurers are natural humanoids unless noted otherwise.
- **Race** usually applies only to humanoids and sets traits and starting languages. **Class** sets most statistics (including defenses and hit points) and most powers. A monster with a class has only the class features its stat block includes.
- **Keywords** can further define a creature (for example demon, devil, dragon, undead).
- **Sizes:** Tiny, Small, Medium, Large, Huge, Gargantuan (see Creature Size and Space).
- **Roles:** adventurers are controller, defender, leader, or striker. Monsters are artillery, brute, controller, lurker, skirmisher, or soldier, possibly also elite, solo, or minion, and the leader subrole. Roles don't limit behavior.

### Ability Scores (RC pp. 62–65)

Modifier = (score − 10) ÷ 2, rounded down. A score of 10–11 is the human average.

| Score | Modifier | Score | Modifier |
|---|---|---|---|
| 10–11 | +0 | 24–25 | +7 |
| 12–13 | +1 | 26–27 | +8 |
| 14–15 | +2 | 28–29 | +9 |
| 16–17 | +3 | 30–31 | +10 |
| 18–19 | +4 | 32–33 | +11 |
| 20–21 | +5 | 34–35 | +12 |
| 22–23 | +6 | | |

The pattern continues beyond the table. Monster stat blocks show each score with its modifier plus one-half level in parentheses.

| Ability | Skills | Other uses for adventurers |
|---|---|---|
| Strength | Athletics | Default melee basic attack; Fortitude (or Constitution, if higher) |
| Constitution | Endurance | Score added to 1st-level hit points; modifier affects healing surges per day; Fortitude (or Strength) |
| Dexterity | Acrobatics, Stealth, Thievery | Default ranged basic attack; Reflex (or Intelligence); AC in light or no armor (or Intelligence) |
| Intelligence | Arcana, History, Religion | Reflex (or Dexterity); AC in light or no armor (or Dexterity) |
| Wisdom | Dungeoneering, Heal, Insight, Nature, Perception | Will (or Charisma) |
| Charisma | Bluff, Diplomacy, Intimidate, Streetwise | Will (or Wisdom) |

### Other Creature Statistics (RC pp. 65–68)

- **Hit points:** a creature is **bloodied** at half its maximum hit points or fewer.
- **Defenses:** AC (weapon and weaponlike attacks), Fortitude (often vs. disease, poison, forced movement), Reflex (often vs. area attacks), Will (vs. disorienting, mind-affecting effects).
- **Initiative:** every battle begins with initiative rolls (Dexterity checks) that set turn order.
- **Powers:** every creature has bull rush, grab, melee basic attack, ranged basic attack, and opportunity attack.
- **Skills:** training grants +5.
- **Feats:** a feat's benefit lasts only while you have the feat. A feat can be taken only once unless it says otherwise, and you must meet its prerequisites (race, class, proficiency, class feature, level, ability score, and so on; numeric prerequisites are minimums). Monsters don't have feats; DM characters might.
- **Speed:** squares (5 feet each) moved when walking with a move action. Some creatures have burrow, climb, fly, or swim speeds. Heavy armor usually reduces speed.
- **Action points:** adventurers start with 1. Most monsters have none; elite and solo monsters have 1 or more.
- **Senses:** normal unless noted; races, feats, and features can grant low-light vision, darkvision, and others.
- **Resistance, immunity, vulnerability, special traits:** permanent or temporary; see stat blocks and Chapter 6.
- **Equipment:** each adventurer starts with 100 gp of gear.

### Languages (RC pp. 68–70)

Adventurers start with two or three languages, depending on race, and their scripts; feats can add more. A starting character can't know Abyssal or Supernal unless the DM allows it.

| Language | Spoken by | Script |
|---|---|---|
| Common | Humans, halflings, tieflings | Common |
| Deep Speech | Mind flayers, githyanki, kuo-toas | Rellanic |
| Draconic | Dragons, dragonborn, kobolds | Iokharic |
| Dwarven | Dwarves, galeb duhrs | Davek |
| Elven | Elves, eladrin, fomorians | Rellanic |
| Giant | Giants, orcs, ogres | Davek |
| Goblin | Goblins, hobgoblins, bugbears | Common |
| Primordial | Efreets, archons, elementals | Barazhad |
| Supernal | Angels, devils, gods | Supernal |
| Abyssal | Demons, gnolls, sahuagin | Barazhad |

- A speaker of Supernal can choose to be understood by any creature that understands a language. Immortals who speak Supernal understand all speech and writing. Mortals who learn Supernal read its script and understand immortals speaking it, but don't gain universal comprehensibility.
- Supernal and Abyssal contain words of power that adventurers don't normally know.

### Alignment (RC pp. 71–73)

Alignments: **good**, **lawful good**, **evil**, **chaotic evil**, or **unaligned**. For game effects, a lawful good creature is also good, and a chaotic evil creature is also evil.

### Gaining Levels (RC pp. 85–87)

| Total XP | Level | Ability scores | Total feats | Total XP | Level | Ability scores | Total feats |
|---|---|---|---|---|---|---|---|
| 0 | 1 | See race | 1 | 69,000 | 16 | — | 10 |
| 1,000 | 2 | — | 2 | 83,000 | 17 | — | 10 |
| 2,250 | 3 | — | 2 | 99,000 | 18 | +1 to two | 11 |
| 3,750 | 4 | +1 to two | 3 | 119,000 | 19 | — | 11 |
| 5,500 | 5 | — | 3 | 143,000 | 20 | — | 12 |
| 7,500 | 6 | — | 4 | 175,000 | 21 | +1 to all | 13 |
| 10,000 | 7 | — | 4 | 210,000 | 22 | — | 14 |
| 13,000 | 8 | +1 to two | 5 | 255,000 | 23 | — | 14 |
| 16,500 | 9 | — | 5 | 310,000 | 24 | +1 to two | 15 |
| 20,500 | 10 | — | 6 | 375,000 | 25 | — | 15 |
| 26,000 | 11 | +1 to all | 7 | 450,000 | 26 | — | 16 |
| 32,000 | 12 | — | 8 | 550,000 | 27 | — | 16 |
| 39,000 | 13 | — | 8 | 675,000 | 28 | +1 to two | 17 |
| 47,000 | 14 | +1 to two | 9 | 825,000 | 29 | — | 17 |
| 57,000 | 15 | — | 9 | 1,000,000 | 30 | — | 18 |

New capabilities are usable as soon as the level is gained. When you level up:
1. **Ability scores:** at 4, 8, 14, 18, 24, and 28, two scores of your choice each rise by 1; at 11 and 21, every score rises by 1.
2. **Level modifier:** at each even level, one-half level rises, improving defenses, attack rolls, skill checks, and ability checks.
3. **Tiers:** at 11 choose a paragon path, and at 21 an epic destiny, if your player book calls for it.
4. **Hit points:** add your class's per-level amount. Add 1 hp per point of Constitution increase; if Constitution becomes even, gain 1 healing surge per day.
5. **Class features:** gain or improve them as your class states.
6. **Feats:** one at each even level, plus one at 11th and 21st.
7. **Powers:** gain them at the levels your player book states; you can't choose a power you already have.

### Retraining (RC p. 87)

Each time you gain a level you can change **one** feat, power, or trained skill. A replacement your class requires (swapping in a higher-level power) doesn't count.
- **Feat:** meet the new feat's prerequisites. You can't replace a feat that is a prerequisite for something you have, or one that is a feature of your class, paragon path, or epic destiny.
- **Power:** the new power must be the same type (at-will, encounter, daily, or utility), have a level equal to or lower than the old one, and be from the same class. Powers without a level, features, and paragon path or epic destiny powers can't be replaced, except that a level-less power chosen from a list can be swapped for another from that list.
- **Trained skill:** choose another class skill. You can't replace a skill that is a prerequisite or is fixed by your class; where class requires one of two skills, you can swap only between those two.

> **Detail elsewhere:** the steps for creating an adventurer (classes, roles, ability score generation, filling in the numbers) are in `04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md`.

## 3. Skills

### Skill Check Modifier (RC pp. 123–125)

Modifier = one-half level + key ability modifier, plus where applicable: +5 training, armor check penalty (Strength, Dexterity, and Constitution skills), racial or feat bonuses, item bonus, and other modifiers. A monster without a listed skill modifier uses the key ability modifier from its stat block. Training in a skill can't be gained twice; the Skill Training feat can grant a non-class skill. Perception appears at the top of a monster stat block whether trained or not.

| Skill | Key ability | Skill | Key ability |
|---|---|---|---|
| Acrobatics | Dexterity | Insight | Wisdom |
| Arcana | Intelligence | Intimidate | Charisma |
| Athletics | Strength | Nature | Wisdom |
| Bluff | Charisma | Perception | Wisdom |
| Diplomacy | Charisma | Religion | Intelligence |
| Dungeoneering | Wisdom | Stealth | Dexterity |
| Endurance | Constitution | Streetwise | Charisma |
| Heal | Wisdom | Thievery | Dexterity |
| History | Intelligence | | |

### Using Skills (RC pp. 125–128)

1. Roll d20. 2. Add the skill check modifier. 3. Add situational modifiers. 4. The total is the **check result**. 5. Meet or beat the **Difficulty Class (DC)**.

A failed check can be retried unless noted. Some checks have degrees of success or failure.

#### Difficulty Class by Level (RC p. 126)

Use the level of the creature making the check unless noted.

| Level | Easy | Moderate | Hard |
|---|---|---|---|
| 1 | 8 | 12 | 19 |
| 2 | 9 | 13 | 20 |
| 3 | 9 | 13 | 21 |
| 4 | 10 | 14 | 21 |
| 5 | 10 | 15 | 22 |
| 6 | 11 | 15 | 23 |
| 7 | 11 | 16 | 23 |
| 8 | 12 | 16 | 24 |
| 9 | 12 | 17 | 25 |
| 10 | 13 | 18 | 26 |
| 11 | 13 | 19 | 27 |
| 12 | 14 | 20 | 28 |
| 13 | 14 | 20 | 29 |
| 14 | 15 | 21 | 29 |
| 15 | 15 | 22 | 30 |
| 16 | 16 | 22 | 31 |
| 17 | 16 | 23 | 31 |
| 18 | 17 | 23 | 32 |
| 19 | 17 | 24 | 33 |
| 20 | 18 | 25 | 34 |
| 21 | 19 | 26 | 35 |
| 22 | 20 | 27 | 36 |
| 23 | 20 | 27 | 37 |
| 24 | 21 | 28 | 37 |
| 25 | 21 | 29 | 38 |
| 26 | 22 | 29 | 39 |
| 27 | 22 | 30 | 39 |
| 28 | 23 | 30 | 40 |
| 29 | 23 | 31 | 41 |
| 30 | 24 | 32 | 42 |

- **Easy:** fair for untrained creatures (about 65%); standard for group checks or when everyone is expected to try.
- **Moderate:** fair for trained creatures, or untrained with 18+ in the ability (about 65%); standard for a single creature's check in a skill challenge.
- **Hard:** fair for trained creatures with 18+ in the ability (about 65%); a check only an expert should reliably make.

#### Opposed Checks, Taking 10, Passive Checks (RC pp. 127–128)

- **Opposed:** higher result wins; tie goes to the higher modifier; if still tied, reroll.
- **Take 10:** when not rushed or in an encounter or skill challenge, the result is 10 + modifier.
- **Passive check:** a creature not actively using a skill counts as taking 10 against opposed checks (chiefly Perception and Insight; the DM may also use it for monster knowledge). A passive Perception that ties a Stealth check notices the creature if the Perception modifier is higher than the Stealth modifier.

#### Aid Another (RC p. 128)

- **Action:** standard; choose an adjacent target. **DC:** 10 + one-half your level (skill or ability check).
- **Success:** the target gains +2 to its next check with that skill or ability before the end of your next turn.
- **Failure:** the target takes –1 to that check instead.
- A creature can affect a given check only once; at most four creatures can aid one check (the DM may allow fewer or none).

#### Group Checks (RC p. 128)

Everyone rolls the specified check, almost always against an easy DC. If at least half succeed, the group succeeds.

### Knowledge and Monster Knowledge Checks (RC pp. 129–130)

**Knowledge check** (Arcana, Dungeoneering, History, Nature, Religion): no action. The DM can reserve information for trained creatures. Failure: nothing; new information may allow another check.

| Information | DC |
|---|---|
| General | Easy |
| Specialized | Moderate |
| Esoteric | Hard |

**Monster knowledge check:** no action; DC = moderate DC for the **monster's** level. Success: identify it and learn origin, type, typical temperament, and keywords. Meeting the hard DC also reveals resistances, vulnerabilities, and what its powers do. If origin and keyword suggest different skills, the DM picks one or allows either.

| Monster origin or keyword | Skill | Monster origin or keyword | Skill |
|---|---|---|---|
| Aberrant | Dungeoneering | Immortal | Religion |
| Construct | Arcana | Natural | Nature |
| Elemental | Arcana | Shadow | Arcana |
| Fey | Arcana | Undead | Religion |

Skill uses marked **Trained Only** require training. "Easy/moderate/hard DC" means the table value for the creature's level unless stated. Each skill's improvisation examples show typical DCs; the DM decides actions and consequences.

> **Legacy Variant (PHB pp. 178–189; DMG p. 42, p. 61; DMG2 p. 80):** Before RC, skill DCs were fixed numbers or level brackets (for example DMG2 p. 80: levels 1st–3rd easy 5 / moderate 10 / hard 15, up to 28th–30th 19 / 28 / 33). The PHB gave fixed DCs for knowledge checks, monster knowledge, Acrobatics, Arcana, Insight, Perception, Streetwise and Thievery, and made climbing, swimming and balancing cost half speed. RC replaced all of these with the Difficulty Class by Level table and 1 extra square of movement per square; use RC. The PHB "Cooperation" rule (PHB p. 179) is replaced by Aid Another (RC p. 128).

### Acrobatics (Dexterity; armor check penalty) (RC pp. 131–133)

Slippery surfaces are normally just difficult terrain; extremely slippery ones may require a check.

**Balance** (surface under 1 foot wide, or unstable)
- Part of a move action (or any action with movement). Success: move for the rest of the action, +1 square of movement per square entered. While balancing you grant combat advantage and might fall if damaged.
- Fail by 4 or less: stop, no fall. Fail by 5+: fall off a narrow surface, or fall **prone** on an unstable one that isn't narrow; movement ends.
- **Damaged while balancing:** free action, new check; failure = fall (narrow) or prone (unstable).

| Surface | DC |
|---|---|
| Unstable | Moderate |
| Narrow (under 1 foot) | Moderate (+5 if unstable) |
| Very narrow (under 6 inches) | Hard (+5 if unstable) |

- **Escape from a grab:** see Escape.
- **Escape from restraints:** 5 minutes, or a standard action at DC +5. DC: hard. Failure: retry only with help (such as aid another).
- **Hop down:** part of a move; DC 15; drop of 10 feet or less. Success: land standing, no damage, no movement used. Failure: you fall.
- **Reduce falling damage (Trained Only):** free action when falling; reduce damage by one-half the check result (round down). If reduced to 0, you land standing.

Improvise: slide down stairs on a shield (hard); somersault over a same-size creature (hard); swing from a chandelier (moderate); acrobatic performance (moderate).

### Arcana (Intelligence) (RC pp. 133–136)

Covers magic of any power source and the Elemental Chaos, Feywild, and Shadowfell with their creatures. Far Realm information requires training. Monster knowledge: construct, elemental, fey, shadow.

- **Identify conjuration or zone:** minor action, must perceive it. DC: moderate of its level. Success: identify the power, effects, and keywords. Failure: retry after a short rest.
- **Identify magical phenomenon** (ritual or environmental; not powers or items): standard action. DC: hard of its level (yours if it has none). Success: power source, keywords, purpose; a ritual is identified with its effects. Failure: retry after an extended rest.
- **Sense the presence of magic** (listed under Detect Magic, Trained Only): standard action; radius 5 + your level squares, ignoring barriers. DC: hard (automatic for sources five or more levels below you). Success: detect each source and its power sources; pinpoint those in line of sight, otherwise learn direction only. Failure: retry after a short rest.
- **Magical rituals** (RC p. 134): performed by reading from a ritual book (reusable) or ritual scroll (consumed); require time and components. Residuum, from disenchanting magic items, serves as a component for almost any ritual.

Improvise: alter the look or sound of your powers (moderate); control a phenomenon (hard); aid negotiation with elemental, fey, or shadow creatures (hard).

### Athletics (Strength; armor check penalty) (RC pp. 136–141)

**Climb** (not needed with a climb speed)
- Part of a move. +5 to the check if you can brace between two surfaces. Success: climb, +1 square of movement per square. While climbing you grant combat advantage. Moving onto a horizontal surface, you choose to arrive standing or prone.
- Fail by 4 or less: stop (a climb not yet begun doesn't start). Fail by 5+: if already climbing, you fall but can try to catch hold.
- **Damaged while climbing:** free action check, +5 DC if the damage bloodies you; failure = fall (may catch hold).
- **Catch hold:** free action when falling; DC = surface DC +5; one attempt per fall.

| Surface | DC |
|---|---|
| Ladder | 0 |
| Rope | 10 |
| Uneven surface (cave wall) | 15 |
| Rough surface (brick wall) | 20 |
| Slippery surface | +5 |
| Unusually smooth surface | +5 |

**Jump** (scrambling onto a table or chair needs no check). If movement runs out before you land, you fall, except that a jump in a move action can continue into a double move (one check).
- **High jump:** feet cleared = result ÷ 10 (round down). Running start (move at least 2 squares first): result ÷ 5. All squares use movement.
- **Reach** = height + one-third height (round down to the inch) + feet cleared. If height is unknown, use the Vertical Reach table.
- **Long jump:** squares cleared = result ÷ 10 (round down); land 1 square beyond. Running start: result ÷ 5. Height cleared in feet = result ÷ 10, +2 if that is at least 1. Hitting an obstacle: you fall prone and stop. Ending over a drop: you fall.

| High jump result | Cleared | Long jump cleared | Long jump total move |
|---|---|---|---|
| 9 or lower | 0 ft | 0 squares | 0 squares |
| 10–19 | 1 ft | 1 square (3 ft up) | 2 squares |
| 20–29 | 2 ft | 2 squares (4 ft up) | 3 squares |
| 30–39 | 3 ft | 3 squares (5 ft up) | 4 squares |
| 40–49 | 4 ft | 4 squares (6 ft up) | 5 squares |

| Size | Tiny | Small | Medium | Large | Huge | Gargantuan |
|---|---|---|---|---|---|---|
| Vertical reach | 2½ ft | 10 ft | 10 ft | 15 ft | 25 ft | 35 ft |

**Swim** (includes treading water; not needed with a swim speed)
- Part of a move. Success: swim (+1 square of movement per square) or tread water. Fail by 4 or less: stop, treading water. Fail by 5+: stop and sink 1 square.
- Holding your breath over 3 minutes, or taking damage while holding it, risks suffocation.

| Water | DC |
|---|---|
| Calm | 10 |
| Rough | 15 |
| Stormy | 20 |

Improvise: cling to a moving wagon (hard); force through a too-small earthen tunnel (hard); fly into a strong headwind (moderate).

### Bluff (Charisma) (RC pp. 141–142)

- Standard action (or part of another, DM's call). Opposed by passive Insight, or the target's active Insight check. One check can oppose several targets. Failure by 5+: the DM can forbid more attempts at that deception or give them –5.
- **Gain combat advantage (feint):** standard action, once per encounter; vs. an adjacent target's passive Insight. Success: combat advantage against it until the end of your next turn.
- **Create a diversion to hide:** standard action, once per encounter; vs. passive Insight of targets that can see you. Then make a Stealth check vs. passive Perception of those that failed; success = hidden until the end of the turn or just after you attack.

Improvise: lure a guard from a post (hard); impersonate a voice (hard); tall tale (moderate).

### Diplomacy (Charisma) (RC pp. 142–143)

Standard action (DM may allow free). DC from the Difficulty Class table, modified by attitude, circumstances, and number of targets. Success may be only one of several needed. Monsters rarely use it.

Improvise: comfort someone (moderate); formal etiquette (moderate); pleasing speech (easy); inspiring speech (hard).

### Dungeoneering (Wisdom) (RC pp. 143–144)

Underground knowledge; trained creatures can identify Far Realm creatures. Monster knowledge: aberrant. Examples: directions underground (hard), dangerous plant (moderate), new construction (moderate), change in depth (moderate).
- **Forage:** 1 hour. DC 15 for one person's food and water, DC 25 for up to five (–5 cultivated, +5 barren). Success: 24 hours of supplies. Failure: wait 24 hours to retry in that area.

Improvise: collapse part of a tunnel (hard); find the source of moving air (moderate); leave trail marks (easy).

### Endurance (Constitution; armor check penalty) (RC pp. 144–145)

Used when the DM calls for it (hazards, disease, hunger, thirst); usually no action.
- **Swimming an hour or more** (without a swim speed): free-action check at the end of each hour; DC = Swim DC +2 per hour. Failure: no more Athletics checks to swim until after an extended rest, you sink 1 square and risk suffocation; an ally can drag you at half speed.

Improvise: drain a stein in one go (moderate); roll down a steep slope unhurt (moderate); sustain a fast rowing pace (hard).

### Heal (Wisdom) (RC pp. 145–146)

**First aid:** standard action, adjacent subject.

| Task | DC | Result |
|---|---|---|
| Grant second wind | 10 | Subject uses an available second wind without an action; no defense bonus, other benefits apply |
| Grant a saving throw | 15 | Subject saves immediately, or gains +2 to a save at the end of its next turn |
| Stabilize the dying | 15 | Subject stops making death saving throws until it takes damage; hp unchanged |

- **Treat disease:** attend the patient during an extended rest (you can rest too) and check at its end. If your result is higher than the patient's Endurance (or other) check against the disease, yours determines the effect.

Improvise: tell whether a creature is dead (easy); discern undead (opposed by Bluff); deduce the weapon from a wound (moderate); diagnose a disease (hard DC of its level).

### History (Intelligence) (RC p. 146)

Knowledge checks on history; no monster knowledge. Improvise: inspire a militia (moderate); locate a tomb from chronicles (hard); recite epic poetry (hard); win a strategy game (hard).

### Insight (Wisdom) (RC p. 147)

- Minor action (none when opposing Bluff); needs some interaction with the target. Failure: no retry until circumstances change. Monsters rarely use it.

| Task | DC |
|---|---|
| Sense motives or attitude | Moderate DC of the target's level |
| Sense outside influence | Hard DC of the effect's level |
| Counter a Bluff | Opposed check |

Improvise: read a crowd (easy); spot a group's leader (moderate); interpret hand signs (hard); see that a creature is illusory (moderate DC of the effect's level).

### Intimidate (Charisma) (RC pp. 147–148)

- Standard action (outside combat the DM may allow it as part of another). Opposed: your check vs. the monster's Will, with +5 to Will if unfriendly or +10 if hostile. Roll separately against each monster; each must see and hear you. Without listed defenses, use a moderate or hard DC of your level.
- Automatically fails against immunity to fear (and optionally against magically compelled creatures).
- Success: a bloodied monster surrenders, reveals a secret, or is cowed (it won't immediately harm itself). Failure in combat: no retry against it this encounter.
- Success or failure usually makes the target unfriendly or hostile. Monsters can't intimidate adventurers; adventurers can also target DM characters.

Improvise: move an unruly crowd (hard); push allies to fight (moderate); goad someone into acting (hard).

### Nature (Wisdom) (RC pp. 148–149)

Monster knowledge: natural. Examples: directions or a path (easy), dangerous plant or hazard (moderate), weather change (moderate).
- **Forage** (wilderness): as Dungeoneering (1 hour; DC 15 for one, DC 25 for up to five; ±5; 24 hours of supplies; wait 24 hours after failure).
- **Calm animal:** standard action; hard DC of the beast's level; automatically fails against a beast your group is fighting.
- **Train animal:** teach a natural beast a simple trick, usually through a skill challenge.

Improvise: camouflage a construction (opposed by Perception); build a weather shelter (moderate).

### Perception (Wisdom) (RC pp. 150–151)

- **Perceive something:** minor action (none for passive). Carefully searching your space and adjacent squares takes 1 minute or more and finds whatever is there.
- **Find a hidden creature:** minor action; opposed by its Stealth, modified by the Listen and Spot tables as appropriate. Success: it is no longer hidden from you (you know its location even if you still can't see it). You can point it out to others.
- A naturally sleeping creature can use passive Perception to hear, at –5.

| Listen | DC |
|---|---|
| Battle | 0 |
| Normal conversation | Easy |
| Whispers | Hard |
| Through a door | +5 |
| Through a wall | +10 |
| More than 10 squares away | +2 |

| Spot | DC |
|---|---|
| Barely obscured | Easy |
| Well obscured | Hard |
| More than 10 squares away | +2 |

| Find tracks | DC |
|---|---|
| Soft ground (snow, loose dirt, mud) | Moderate |
| Hard ground (wood or stone) | Hard |
| Rain or snow since tracks were made | +10 |
| Each day since tracks were made | +2 |
| Quarry obscured its tracks | +5 |
| Huge or larger creature | –5 |
| Group of ten or more | –5 |

Improvise: find an echo's true direction (hard); smell a concealed corpse (hard); notice illusory terrain or objects (moderate DC of the effect's level).

### Religion (Intelligence) (RC pp. 151–152)

Gods, ceremonies, theology, undead, Astral Sea. Monster knowledge: immortal origin, undead keyword. Improvise: make a simple holy symbol (moderate); lead a known ceremony (moderate); calm peasants with a hymn (hard).

### Stealth (Dexterity; armor check penalty) (RC pp. 152–154)

- Made at the end of a move (or any action with movement), opposed by each target's passive Perception. Moved more than 2 squares: –5; ran: –10.
- Requires **superior cover** or **total concealment** against the target, or being outside its line of sight (outside combat the DM may allow it against a distracted target).
- Success: **hidden** from that target (silent and invisible).

**Remaining hidden**
- Keep at least partial cover or partial concealment; other creatures can't provide it.
- Speaking louder than a whisper or making noise reveals you to those who hear.
- Moving more than 2 squares requires a new check (–5, or –10 if running); any passive Perception that beats it finds you.
- Attacking ends it.
- An action that ends hiding still benefits from being hidden (such as combat advantage) until it resolves; you can't hide again during that action. An enemy trying to enter your space also ends it.

Improvise: hide an object (opposed by Perception); craft a hidden compartment (moderate); hide a message in a letter (opposed by Insight).

### Streetwise (Charisma) (RC pp. 154–155)

1 hour of effort in a settlement (as a knowledge check, no action, if the DM allows). Success: information, rumors, jobs, or the best deal, usually without unwanted attention. Failure: you can retry but likely attract attention.

| Settlement and information | DC |
|---|---|
| Familiar settlement | Easy |
| Unfamiliar but typical settlement | Moderate |
| Foreign settlement | Hard |
| Secret or closely guarded information | +10 |

Improvise: lose pursuing guards in alleys or a crowd (opposed by Perception); deduce a profession from dress (moderate); pick up a dialect (hard); spot counterfeit goods (hard).

### Thievery (Dexterity; armor check penalty) (RC pp. 155–156)

The DM may require training for specialized uses. All below are standard actions, normally adjacent.

| Use | DC | Result |
|---|---|---|
| Disable trap | Listed by the trap (usually hard DC of its level); +2 with thieves' tools | Success disables (some need several checks); fail by 4 or less: nothing; fail by 5+: triggers it |
| Open lock | Listed, else hard (shoddy: moderate); +2 with thieves' tools | Success opens (complex locks may need several) |
| Pick pocket (small object not held) | Hard DC of the target's level | Success unnoticed; fail by 4 or less: nothing taken, unnoticed; fail by 5+: noticed |
| Sleight of hand (palm a tiny unattended object) | Opposed by passive Perception of each creature present | Failure: done but obvious or unconvincing |

Improvise: fix a wagon (easy); craft a standard lock (moderate); tie up a creature (your result sets the escape DC).

> **Legacy Variant (PHB2 pp. 222–223):** PHB2 published an interim Stealth, Bluff (create a diversion) and Perception update. RC pp. 141–142 and 152–154 (above) is the current text.

## 4. Skill Challenges

### Skill Challenges (RC pp. 157–163)

A series of checks that ends on reaching the required successes (**success**) or **three failures**. Either way the challenge is completed, has consequences, and awards XP. It can stand alone or run inside combat. The DM sets order, timing, and how much the players are told.

**Components**
1. **Goal.** Failure usually still reaches the goal but at a price; degrees of success are best.
2. **Level and DCs.** Level usually equals the party's. Most checks use the moderate DC; after a character succeeds at moderate with a skill, that character's later uses of it should be against the hard DC. Group checks use the easy DC. Include at least four ways to succeed at a moderate DC.
3. **Complexity** (below).
4. **Primary and secondary skills.** Total associated skills = number of adventurers + 2, usually two or three of them secondary. A primary skill can usually be used repeatedly (the DM may cap its successes, up to the complexity). A secondary skill usually gives only one success; improvised skills are usually secondary. A secondary skill might instead give a bonus, a reroll, or add a primary skill.
5. **Consequences.**

| Complexity | Successes | Advantages | Typical DCs |
|---|---|---|---|
| 1 | 4 | — | 4 moderate |
| 2 | 6 | — | 5 moderate, 1 hard |
| 3 | 8 | 2 | 6 moderate, 2 hard |
| 4 | 10 | 4 | 7 moderate, 3 hard |
| 5 | 12 | 6 | 8 moderate, 4 hard |

- Each complexity grade is worth about one monster; complexity 5 matches a typical combat encounter. Inside combat, use complexity 1 or 2 in place of one or two monsters of that level.
- **Advantages** (complexity 3+; one for each success required beyond six; may repeat; set in advance or awarded for creative play):
  - A hard-DC success counts as two (as a hard and a moderate success).
  - A hard-DC success removes a failure instead of counting as a success.
  - An easy-DC success counts as a moderate one.
  - A moderate success counts even though that character already succeeded at moderate with the skill.
- A published complexity 3+ challenge without listed advantages should still get them (for example, count some hard results double). Skilled groups need fewer.
- **Success:** challenge-specific rewards. **Failure:** a price, such as lost healing surges, a lingering penalty, or a harder encounter.
- **XP** (win or lose, RC p. 161): as for a number of monsters equal to the complexity, of the challenge's level (7th-level, complexity 1 = 300 XP; complexity 5 = 1,500 XP). [Ruling: RC p. 293 says XP is earned for successfully completing the challenge; RC p. 161, the skill challenge rules, is followed.]
- **Stages of success:** each success gives partial progress even if the challenge fails.
- **Stages of failure:** each failure has an immediate, worsening cost, such as: lose a healing surge (outside combat) or take damage (in combat); spend time or money; that skill can't earn further successes; a penalty to the next use of a specified skill (for example –2).

> **Legacy Variant (DMG pp. 72–76, first printing):** The original DMG ended a challenge after 2 to 6 failures depending on complexity, had characters roll initiative and act in turn (each PC making a check on their turn), and ran group checks as one leader's check aided by the others (+2 per ally result of 10 or higher, maximum +8). RC and DMG2 replace these: three failures at every complexity, no turn order, and group checks as in RC p. 128. The DMG's complexity-based level adjustments (easy DCs: level –1; hard DCs: level +2; halved failures: level +2) predate the RC DC mix. A total defeat earned no XP under DMG p. 76; RC p. 161 awards XP win or lose.

### Designing and Running Skill Challenges (DMG2 pp. 80–89)

DMG2 updates the DMG rules (its framework already uses three failures). Its DC table is replaced by RC p. 126; the design guidance below still applies.

#### Skills, Consequences, and XP (DMG2 p. 80)

- Plan about seven useful skills (primary or secondary), or the number of characters plus two. Feature skills the PCs are trained in; **if you use skills they aren't trained in, assign easy DCs**.
- **Primary skills** are the most directly related and contribute to the success count. **Secondary skills** are useful but don't always count as successes.
- Other actions can contribute successes or do what secondary skills do: spending money, powers or action points, combat encounters, rituals, and the passage of time.
- The adventure must continue after success or failure. Failure penalties might include lost healing surges, a lingering penalty, or a harder later encounter.
- **XP:** as for defeating a number of monsters of the challenge's level equal to its complexity (7th level: complexity 1 = 300 XP; complexity 5 = 1,500 XP).
- Other rewards: treasure parcels, bonuses or advantages in future encounters, or useful information.

#### Ground Rules (DMG2 pp. 82-83)

1. Skill challenges work best when the DM and players want one; a clever idea may trump it, and the challenge may go unexpected ways or fail outright.
2. If repeating one thing is the best plan (one skill doing all the work), redesign.
3. Offer varied skills, subchallenges, obstacles, and incremental tasks with real decisions.
4. A challenge can cover hours or days (something resolved in minutes may be just a skill check). Spread it over multiple scenes with different approaches.
    - **4a.** Each check should introduce a new path, change the situation (new location, NPC, or complication), or give a tangible consequence that influences later decisions.
    - **4b.** The characters should always be the active party (for example, in an escape, they make checks to foil the pursuit rather than merely outrun it). Create multiple paths.

##### Alternatives to Skill Challenges (DMG2 p. 83)

| Mechanic | Use and Resolution |
|---|---|
| Group check | Everyone uses the same skill over a short span (sneaking up on bandits): if at least half the party beats the DC (for example, passive Perception), the group succeeds. |
| Simple skill test | Requires several successes with no penalty for 3 failures (a trap needing 2, 3, or 4 successes to disable). Let multiple characters contribute, for example by letting a hit on the trap count as a success. |

#### Time Frame and Challenge Types (DMG2 pp. 84-85)

| Type | Rules |
|---|---|
| **In-Combat Challenge** (DMG2 p. 84) | Replaces one or more monsters; XP equals monsters of its level equal to its complexity. **Don't use complexity 3 or higher in combat.** Each check needs an action type (standard, move, or minor). Involve much of the party, or use a single skill check instead. Usable as objectives: Make Peace (interaction skills), Retrieve an Object (open a chest, disable a ward, activate the object), Sneak In (Stealth, Bluff, and others; failed checks cause combats, challenge failure raises the alarm). |
| **Encounter Challenge** (DMG2 p. 84) | An encounter in its own right (probably complexity 4 or 5) that must involve the whole party. A check may represent a standard action, a minute, or several minutes. |
| **Structure Challenge** (DMG2 pp. 84-85) | Gives structure to time between encounters: investigation, overland travel, gathering information (successes determine how much is learned). Can frame a section or a whole adventure in stages, with successes and failures determining events. A check can represent minutes to a week. |

#### Allowing a Variety of Options (DMG2 pp. 85-86)

- Aim for relevant skills equal to the number of characters plus two.
- Aim for at least half the relevant skills from those on six or more class lists: Arcana, Athletics, Diplomacy, Dungeoneering, Endurance, Heal, History, Insight, Intimidate, Nature, Perception, Religion.
- "Rare" skills (three to five classes): Acrobatics, Bluff, Stealth, Streetwise, Thievery.
- Tailor to the actual party's skills.

| Role | Skills Common to Most Classes of the Role |
|---|---|
| Controller | Arcana, Diplomacy, History, Insight |
| Defender | Athletics, Endurance, Heal, Intimidate |
| Leader | Arcana, Diplomacy, Heal, History |
| Striker | Acrobatics, Athletics, Endurance, Intimidate, Perception |

- **Primary and secondary skills:** Aim for two or three secondary skills; the rest are primary (giving successes and failures). A successful secondary check might: cancel a failure from another skill; give characters a bonus to a primary skill check; allow a reroll; open up another skill; or raise the maximum successes a primary skill can contribute.
- **Group checks:** Everyone rolls a specified skill; the group scores a success if at least a set number beat the DC (for example, half for Endurance; even one character for Perception).

#### Options Besides Skills (DMG2 p. 86)

- Treat other tactics (powers, rituals, bribery, combat) like secondary skills: a bribe negates a failed Diplomacy check; a not-directly-relevant encounter power gives a bonus to a later check; an action point allows a reroll of a failed check.
- **Automatic success:** A relevant ritual or daily power earns at least 1 success.
- Also consider: spending money (at least one-tenth the price of a magic item of the character's level); dealing damage to a creature or object; voluntarily taking damage (in combat) or sacrificing a healing surge.

#### Getting Everyone Involved (DMG2 p. 86)

- **Maximum number of successes:** Limit successes from any one skill; a good maximum equals the challenge's complexity.
- **Aid Another:** You may limit how much aid a character can receive when justified (an NPC will hear only one speaker; the group is split up).

#### Preparing for Failure (DMG2 pp. 86-88)

- Failure must leave the characters something to do: the challenge measures how well they succeed (for example, the door opens just as guards arrive; how fast they pass a ward, whether they alert monsters, or how many healing surges remain).
- Prefer consequences that create more fun encounters.

**Consequences for failing the challenge (DMG2 p. 87):**
- Make the next encounter harder, or add one caused by the failure.
- Each character loses one or two healing surges.
- A lingering effect (a disease, or a curse that works like one).
- Story consequences (too late for captives, lost favor, missing information).
- The characters must attempt the challenge again.

**Stages of failure (DMG2 pp. 87-88):** Each failed check brings an immediate, worsening consequence (such as a brief combat), climaxing in the end of the challenge at 3 failures. Per-check penalties:
- The character loses a healing surge or, in combat, takes damage.
- Time or money must be spent to make up for it.
- No more successes with the skill that failed.
- In combat, the character is dazed or stunned until the end of their next turn, or an opponent gains +2 to its next attack roll.
- The next check with a specified skill takes a penalty (for example, after a failed Intimidate check, -2 to the next Diplomacy check).

**Stages of success (DMG2 p. 88):** Each success moves the characters partway to the goal, so a failed challenge still yields something (information tidbits, most valuable last; each success, or every 3, strips a ward or defense from a vampire lord before the fight).

**Telling the players (DMG2 p. 88):** Announce a skill challenge when the structure helps them understand their options; keep it hidden when they already understand the goal and options.

#### Progressive Challenges (DMG2 pp. 88-89)

- Break a challenge into three stages: **introduction** (goal and first skills), **rising action** (more complex and urgent), and **climax** (success or failure). Complexity 5: 4 successes per stage. Complexity 1: for example, the middle stage runs from after the first success to the third, or use two stages.
- Different skills can matter in different stages, and each stage's results should affect the next.
- Stages may be success counts (each a mini-challenge sharing one failure tally) or specific **triggers**: a success or failure with a particular skill; a number of accumulated failures; the characters starting their own scene change (seeking a person or place); each player having taken a turn; an amount of time passing.
- Changes should open new skills or uses (a successful Insight check reveals the duchess's interest in history, opening History checks).

#### Branching Challenges (DMG2 p. 89)

- Two or more possible successful outcomes (failure remains possible). Each outcome has a target number of successes set by complexity; each success counts toward one outcome, and the first target reached determines the result.
- Lets PCs disagree while still cooperating against failure. If you expect the party to split between two goals, keep complexity **no higher than 3**.

### Puzzles (DMG p. 81–84)

- A puzzle tests the **players**, not the characters, and usually involves no die rolling.
- **Is a puzzle an encounter? (DMG p. 81):** treat a puzzle as an encounter if it has a **definite time limit**, especially with physical or other serious risk for failing in time. Otherwise it is an obstacle, not an encounter.
- **The "Get a Clue" Check (DMG p. 81):** let a player make an Intelligence check or skill check to help solve a puzzle (DC from the table on DMG p. 42, **using moderate DCs**). On a success, give a hint: a small part of the puzzle, one right move, or a new way of thinking about it. *(Errata: "leaning toward the hard DCs" became "using moderate DCs," DMG p. 81.)*
- **Puzzle types (DMG p. 82):** riddles, cryptograms, word searches, quotation puzzles and acrostics, crosswords and crisscrosses, number grids (typically 9 × 9 with nine 3 × 3 subsections; each symbol exactly once per row, column, and subsection), logic puzzles, and mazes.
  - The book's sample riddle answer is *darkness*. In the sample logic puzzle, the Crypt of the Disgraced holds Delvan with *Fury's Heart*.
- **Quotation box construction (DMG p. 83–84):** count the message's letters (no spaces or punctuation; include hyphens and apostrophes; more than 120 letters gets unwieldy). Divide by 3 (easy) to 6 (very hard), or a number between. Make a grid of that many rows, with columns equal to the quotient rounded up. Write the message and black out leftover squares. Then sort each column's letters alphabetically.

#### Puzzle as Skill Challenge: The Four Virtues of Keblor Kest (DMG p. 84)

- **Setup:** solve the statue's riddle to open a secret chamber. After each success: "Good, you remember Keblor's greatness." After each failure: "You know nothing of Keblor's greatness and time is running out!"
- **Level:** equal to the party's level. **Complexity:** 1 (4 successes before 2 failures).
- **Primary Skills:** Arcana, History, Insight, Religion.

[Sic: printed "4 successes before 2 failures"; the errata's 3-failure change does not mention this challenge.]

| Skill | DC | Use |
|---|---|---|
| Arcana | Moderate | Recall one of the four virtues through magical lore. |
| History | Hard | Recall forgotten history about the four virtues. |
| Insight | Moderate | Support the party. Counts as neither success nor failure; gives a **+2 bonus or –2 penalty to the next character's Arcana, History, or Religion check**. |
| Religion | Easy | The best route (Keblor Kest is a religious figure). Recall one of the four virtues. |

- **Success:** 4 successes before 2 failures; the statue slides open to reveal the secret chamber.
- **Failure:** 2 failures before 4 successes; the statue animates and attacks (start a combat encounter).

> **Sample skill challenges** from the DMG and DMG2 are in `03_math_and_design_chassis.md` (Appendix: Sample Skill Challenges).

## 5. Exploration and the Environment

### Vision and Light (RC pp. 166–168)

Conspicuous things are seen automatically; otherwise use Perception (passive if not searching). Creatures normally see nothing without light.

- **Bright light:** daylight, most portable sources, fires, lava.
- **Dim light:** moonlight, candles, indirect light, phosphorescent fungi.
- **Darkness:** moonless nights and lightless places.

Unobstructed light sources are visible from at least a quarter mile (exceptionally bright ones up to a mile). A source lights its own space (or the bearer's) and all squares within its radius.

| Light source | Brightness | Radius | Duration |
|---|---|---|---|
| Bonfire | Bright | 20 squares | 4 hours |
| Campfire | Bright | 10 squares | 8 hours |
| Candle | Dim | 2 squares | 1 hour |
| Fireplace | Bright | 5 squares | 8 hours per load of fuel |
| Forge | Bright | 2 squares | 8 hours per load of fuel |
| Lantern | Bright | 10 squares | 8 hours per pint of oil |
| Magma | Bright | 40 squares | Ongoing |
| Phosphorescent fungi | Dim | 10 squares | Ongoing |
| Sunrod | Bright | 20 squares | 4 hours |
| Torch | Bright | 5 squares | 1 hour |

| Vision or sense | Effect |
|---|---|
| Normal vision | Bright: normal. Dim: lightly obscured. Darkness: totally obscured |
| Low-light vision | Sees normally in bright and dim light and ignores concealment from dim light; darkness is totally obscured |
| Darkvision | Sees normally regardless of light; ignores concealment from dim light or darkness |
| Blindsight | Sees normally regardless of obscurement or invisibility |
| Tremorsense | Sees normally regardless of obscurement, invisibility, or line of effect, but only things in contact with the same ground or substance (water, web) as the sensing creature |

A number after a special sense is its radius (beyond it, use normal senses); without one it reaches as far as the creature can see.

#### Additional Light Sources (DMG p. 66–67)

Rows that repeat RC p. 167 are omitted (use RC above). Only creatures made of fire (including most creatures with the fire keyword) shed the light listed for fire creatures.

| Source | Radius (squares) | Brightness | Duration |
|---|---|---|---|
| Torch in wall sconce | 5 | Bright | 1 hour |
| Sacrificial brazier | 10 | Bright | 8 hours |
| Tiny fire creature | 2 | Bright | Ongoing |
| Small fire creature | 5 | Bright | Ongoing |
| Medium fire creature | 10 | Bright | Ongoing |
| Large fire creature | 20 | Bright | Ongoing |
| Huge or Gargantuan fire creature | 40 | Bright | Ongoing |

### Movement between Encounters (RC pp. 168–171)

| Speed | Per day (10 hours) | Per hour | Per minute |
|---|---|---|---|
| 5 | 25 miles | 2½ miles | 250 feet |
| 6 | 30 miles | 3 miles | 300 feet |
| 7 | 35 miles | 3½ miles | 350 feet |
| 8 | 40 miles | 4 miles | 400 feet |

- Other speeds: miles per day = speed × 5; miles per hour = that ÷ 10; feet per minute = miles per hour × 100. [Ruling: RC p. 169's text says × 10, but its table (speed 5 = 2½ miles per hour = 250 feet per minute) uses × 100.]
- A group moves at its slowest member's pace.
- **Forced march:** past 10 hours of walking in a day, make an Endurance check at the end of each hour or part: DC 20, +5 each further hour, until you take an extended rest. Failure: lose a healing surge, or take damage equal to your level if you have none.
- **Hustling:** you can move at double speed for 1 hour; each further hour or part costs a healing surge (or damage equal to your level). Short trips under an hour can be made at double speed.

| Terrain | Distance multiplier |
|---|---|
| Difficult terrain predominates (dense forests, mountains, deep swamps, rubble-choked ruins) | ×0.5 |
| Difficult terrain widespread (forests, hills, swamps, crumbling ruins, caves, city streets) | ×0.75 |
| Difficult terrain rare (open fields, plains, roads, clear dungeon corridors) | ×1 |

Flying creatures and airborne vehicles ignore these multipliers. Set a marching order in advance.

| Mount or vehicle | Speed | Per day | Per hour | Per minute | Carrying capacity |
|---|---|---|---|---|---|
| Airship | 15 | 180 miles | 7½ miles | 750 feet | 20 tons |
| Cart or wagon | 5 | 25 miles | 2½ miles | 250 feet | 1 ton |
| Riding horse | 10 | 50 miles | 5 miles | 500 feet | 237/475/1,187 pounds |
| Rowboat | 3 | 15 miles | 1½ miles | 150 feet | 600 pounds |
| Rowboat downstream | 4–6 | 20–30 miles | 2–3 miles | 200–300 feet | 600 pounds |
| Sailing ship | 7 | 84 miles | 3½ miles | 350 feet | 150 tons |
| Warhorse | 8 | 40 miles | 4 miles | 400 feet | 262/525/1,312 pounds |

Mount capacities are normal load / heavy load / maximum drag; vehicle capacity is maximum cargo. A travel day is 10 hours, but properly crewed sailing ships and airships can travel 24 hours.

### Interacting with the Environment (RC pp. 173–177)

**Searching:** without time pressure, assume the best searcher eventually rolls 20 (20 + best Perception modifier); it takes a couple of minutes.

| Perception DC | Hidden thing |
|---|---|
| Easy | Valuable in a chest of junk; very small or subtle but in plain sight |
| Moderate | Valuable in an unlikely place; secret latch or compartment |
| Hard | Secret door |

**Setting break DCs:** a listed DC is usually the moderate DC for the midpoint of its target levels; tougher tasks are moderate +5.

**Doors:** opening is a minor action; forcing a stuck or locked door is a standard action with a Strength check.

| Force open | Strength DC |
|---|---|
| Wooden door | 13 |
| Reinforced door | 16 |
| Barred door | 20 |
| Iron door | 23 |
| Adamantine door | 27 |
| Force portal | 30 |
| Wooden portcullis | 21 |
| Iron portcullis | 28 |
| Adamantine portcullis | 35 |

**Breaking objects** (usually a standard action):

| Break | Strength DC |
|---|---|
| Wooden chest | 16 |
| Iron box | 23 |
| Adamantine box | 30 |
| Rope bonds | 21 |
| Iron chains | 28 |
| Adamantine chains | 35 |
| Wooden wall (6 inches) | 25 |
| Masonry wall (1 foot) | 35 |

#### Attacking Objects (RC pp. 176–177)

At the DM's discretion a creature-targeting power can target objects. Objects have AC, Fortitude, Reflex, and hit points, but no Will. They are never bloodied. At 0 hp they are destroyed or ruined. The DM may skip attack rolls.

| Size | AC/Reflex | Fortitude | Base hp | Examples |
|---|---|---|---|---|
| Tiny | 10 | 5 | 5 | Bottle, book |
| Small | 8 | 8 | 10 | Treasure chest, manacles |
| Medium | 5 | 10 | 20 | Door, statue |
| Large | 4 | 12 | 40 | Wagon, vault door |
| Huge | 3 | 15 | 100 | Big statue |
| Gargantuan | 2 | 20 | 200 | Bigger statue |

| Hit point multiplier | Composition or material |
|---|---|
| ×0.25 | Very fragile |
| ×0.5 | Fragile or intricate |
| ×1.5 | Reinforced |
| ×0.1 | Paper or cloth |
| ×0.25 | Glass or ice |
| ×0.5 | Leather or hide |
| ×1 | Wood |
| ×2 | Stone |
| ×3 | Iron or steel |
| ×5 | Adamantine |

Apply every fitting multiplier (Large iron clockwork: 40 × 3 × 0.5 = 60).
- **Immunities** (unless noted): necrotic, poison, psychic, and any attack against Will. The DM may add more.
- The DM may assign vulnerability (such as vulnerable 5 fire for dry paper) or resistance (typically 5 or 10).

> **Legacy Variant (DMG pp. 64–65; PHB pp. 262–263):** The DMG and PHB gave older door, portcullis and object DCs (DMG: break down wooden door 16, barred 20, stone or iron 25, adamantine 29, force portal 38; force open portcullis wooden 23, iron 28, adamantine 33). RC p. 174–175 (above) replaces them. The DMG wall table has no RC equivalent for stone walls and can still be used: masonry wall (1 ft.) climb 20 / break 35; hewn stone wall (3 ft.) climb 20 / break 43; natural stone wall (3 ft.) climb 10 / break 43; wooden wall (6 in.) climb 30 / break 26 (RC gives the wooden wall break DC as 25). The DMG's ladders at half speed are replaced by RC pp. 303–305 (1 extra square per square).

### Environmental Dangers (RC pp. 178–180)

- **Harsh environments:** each day or night of exposure, make an Endurance check (also after each extended rest) or lose a healing surge (hit points equal to your level if none). Surges lost this way return only after an extended rest outside the environment.

| Endurance DC | Examples |
|---|---|
| Easy | Driving rain, moderately high altitude, unusual heat or cold |
| Moderate | Freezing rain, pervasive smoke, extreme altitude, arctic or tropical temperature |
| Hard | Pervasive ash clouds, necromantic energy, unearthly temperature |

- **Rain, fog, falling snow:** lightly or heavily obscured squares; possibly difficult terrain; blinding snow may require hourly Endurance checks or Acrobatics checks.
- **Gusting wind:** difficult terrain, or in narrow places a current (see Currents).

#### Starvation, Thirst, and Suffocation (RC p. 180)

- An adventurer lasts 3 weeks without food, 3 days without water, 3 minutes without air, then makes a DC 20 Endurance check.
- Success buys another day (food, water) or round (air); the next check is DC 25, then 30, and so on.
- Failure: lose a healing surge and keep checking at DC 25, 30, and so on. Failing with no surges deals damage equal to your level.
- Surges lost this way return only after eating, drinking, or breathing again. At 0 hp or lower the damage continues until death or rescue.
- **Strenuous suffocation** (such as underwater combat): DC 20 Endurance check at the end of your turn in a round in which you take damage.

#### Weather (DMG p. 158)

- **Rain, fog, or falling snow:** obscured terrain (DMG p. 61), possibly also difficult terrain.
- **Gusting wind:** an obstacle hazard (DMG p. 86). In a narrow pass it can act constantly like a current. Alternatively, it gusts every few rounds: roll **1d4 each round; a 4 indicates a gust**.
- **Blinding snow:** complicates a skill challenge (e.g., Endurance checks every hour, or Acrobatics checks to avoid slipping and taking damage).
- **Living storm:** a blaster trap, possibly a solo trap, that attacks every round. Countermeasures could include Nature checks to predict its attacks. Defenders can use the **aid another** action to shelter others, granting a bonus to their defenses against the storm [REF: PHB Aid Another → `01_core_mechanics_and_skills.md`, "Aid Another"].

> **Legacy Variant (DMG pp. 158–159):** The DMG called for an Endurance check every 8 hours in an environmental danger against fixed DCs (severe weather 20, high altitude 21, extreme altitude 26, cold 22, frigid cold 26, heat 22, stifling heat 26, pervasive smoke or ash 26, pervasive necromantic energy 31), with a +2 bonus during the 6 hours that include an extended rest and a separate check for each danger that applies at once. RC p. 178 (above) replaces the timing and the DCs; the DMG's separate-check rule for simultaneous dangers is not restated in RC.

## 6. Rest, Milestones, and Action Points

### Rest and Recovery (RC pp. 172–173)

| | Short rest | Extended rest |
|---|---|---|
| Length | About 5 minutes | At least 6 hours |
| Limit | Unlimited | Once per day; then wait 12 hours before starting another |
| Activity | Nothing strenuous (may stand guard, ride) | Light activity at most |
| Powers regained | Encounter | Encounter and daily |
| Hit points and surges | Spend any number of healing surges | Regain all hit points and surges |
| Action points | — | Lose unspent ones; start fresh with 1 |
| Interruption | Rest another 5 minutes | Add the interruption's time to the rest |

- An encounter power used during a short rest needs another short rest. A creature out of healing surges needs an extended rest to regain them.
- **Sleep:** at least 6 hours per day. Without 6 hours of sleep in the last 24, an extended rest gives no benefit. Sleepers are unconscious; they wake on damage, on hearing danger (passive Perception at –5), when shaken (standard action), or shouted at (free action).
- **Watch:** make a Perception check at the start of your shift; its result applies to anything that happens during it. With no watch, use passive Perception –5 for sleepers.

### Action Points (RC pp. 235–236)

- **Spend:** free action on your own turn, never in a surprise round. Gain an extra standard, move, or minor action (some features offer other benefits). The point is spent whether or not the action succeeds.
- Adventurers: **once per encounter**. Monsters with several: more than once per encounter but only once per round.
- Earn 1 per milestone (the DM may also award one after an unusually hard encounter). After an extended rest you have exactly 1.

> **Milestones:** two encounters in a row without an extended rest (RC pp. 21–22, p. 291). Each adventurer gains 1 action point; some magic items (rings especially) improve. See §1 above and `03_math_and_design_chassis.md` (Rewards).

## 7. Traps, Hazards, Disease, and Poison

### Traps and Hazards (RC pp. 180–183)

Traps are constructed; hazards are natural or supernatural. Each has a level and XP value and fills a place in an encounter like a monster.

- Either counts as a creature for targeting (the DM may forbid some powers).
- It is immune to attacks against any defense it lacks, and can be attacked only if it has defenses.
- It doesn't provoke opportunity attacks.
- **Roles:** minion (usually inert after one attack; may have more than 1 hp), elite (about two standard), solo (about five standard).
- **Detection:** passive Perception equal to or above the **Detect** DC notices it on gaining line of sight. Other skills (Arcana, Dungeoneering, Nature) may help; some can't be detected by Perception. Active checks are usual once there's a hint.
- **Triggers and powers:** as described; powers follow the normal power rules.
- **Countermeasures:** destroy, disable (Thievery, per stat block; stays disabled until repaired or reset), or avoid.

#### Spear Gauntlet — Level 2 Trap (RC p. 182)

| Field | Value |
|---|---|
| Type / XP | Object; XP 125 |
| Detect | Perception DC 20 |
| Initiative | — |
| HP | 10 per spear, 30 per trigger plate |
| Defenses | AC 13, Fortitude 10, Reflex 10, Will — |
| Immune | necrotic, poison, psychic, forced movement, all conditions, ongoing damage |
| Attack (opportunity action, at-will) | Trigger: a creature enters or starts its turn in a trigger square. Melee 1 (each creature on a trigger square); +7 vs. AC. Hit: 2d8 + 6 damage |
| Disable | Thievery DC 20: that trigger square and spear stop working |

### Additional Trap and Hazard Rules (DMG pp. 85–87)

RC pp. 180–183 is the current summary; these DMG rules add detail RC does not restate.

#### Triggering Traps and Hazards (DMG p. 85)

- A trap goes off when specific conditions are met. When triggered, traps and hazards either **attack**, or **activate and roll initiative**, acting every round in initiative order.

#### Attacks and Effects (DMG p. 85)

- Trap attacks use the same rules as creature attacks, but a trap's **ranged attacks and area attacks don't provoke opportunity attacks**.

#### Countering Traps and Hazards (DMG p. 85)

Three approaches: break it, disable it, or outsmart it.
- **Destroy:** often difficult or impossible, but possible in a pinch.
- **Thievery:** most traps can be **disabled** or **delayed** with Thievery, sometimes supplemented by other skills.
  - **Delayed:** the trap stops functioning **until the end of the character's next turn**. After that, there is a **50% chance each round** that it reactivates.
  - **Disabled:** the trap is out of commission until someone repairs or resets it.
  - While delayed or disabled, the trap effectively isn't there.
- **Outsmart:** avoid pressure plates, or use the trap's listed countermeasures.

#### Placing Traps and Hazards (DMG p. 85–86)

- A trap or hazard has a **level and XP value** and fits into an encounter like an additional monster. Example: four 10th-level monsters plus one 10th-level trap for five 10th-level PCs. Defeating the trap earns **500 XP**.

#### Trap and Hazard Roles (DMG p. 86)

Traps and hazards don't usually choose among attacks, reposition, choose targets, or act outside what their construction defines.

| Role | Description | Pairs With |
|---|---|---|
| **Blaster** | Creates damaging areas of effect or attacks multiple targets from a distance in a regular, programmed way (missile launchers, exploding blasts, spell turrets). | Like artillery; a first or second line of defense for artillery or controllers. |
| **Lurker** | Attacks, then disappears or dissipates, making it hard to attack or counter (retracting pendulums, flickering Shadowfell motes). | Same role as lurker monsters. |
| **Obstacle** | Impedes movement and might stun or daze. Characters can get past with effort, damage, or both (electrified floors, glyphs, falling portcullises). | Brutes and skirmishers; very powerful with soldiers and controllers. |
| **Warder** | An alarm that alerts nearby guards or monsters while damaging whoever triggered it. Attacks to begin the encounter; then it continues attacking or becomes inactive. | Soldiers, controllers, and lurkers. |

#### Elite and Solo Traps (DMG p. 86–87)

- Convert a trap or hazard to elite by adjusting its DCs and attacks; many samples list an upgrade.
- **Solo traps and hazards** are rare and complex and usually occur only as a skill challenge.

**Winging It (DMG p. 86):** when a player suggests a plausible countermeasure not listed, resolve it with a skill check, ability check, attack, or power, using the trap's listed DCs as examples.

#### Using Traps and Hazards (DMG p. 87)

Some act in initiative like monsters, some attack once when triggered, and some behave as skill challenges.

> **Trap design math** (DCs, damage, XP, elite and solo traps) is in `03_math_and_design_chassis.md`; the trap and hazard catalog is in `07_monsters_and_traps/02_traps_hazards_diseases*.md`.

### Disease (RC pp. 184–185)

1. **Exposure** (monster attack or environment): unless stated otherwise, make a saving throw at the end of the encounter; failure means infection. Multiple exposures to the same disease in an encounter need only one save.
2. **Infection:** stages are typically 0 (ends), 1 (initial), 2 (worse), 3 (final). You start at the stated stage, or 1, and suffer its effects at once. It can progress at the end of your next extended rest.
3. **Progression:** Endurance check at the end of each extended rest. Meet the higher DC: stage –1. Meet the lower DC: no change. Below the lower DC: stage +1. Some diseases use other DCs, skills, or timing.
- A new stage's effects apply at once and normally replace the old ones.
- At the final stage you stop checking and remain diseased until cured by a power, ritual, or special cure. Some mild diseases have no final stage.

#### Filth Fever — Variable Level Disease (RC p. 184)

| Stage | Effect |
|---|---|
| 0 | Recovered |
| 1 | Lose a healing surge |
| 2 | Lose a healing surge; –2 to AC, Fortitude, Reflex |
| 3 | Lose all healing surges and can't regain hit points; –2 to AC, Fortitude, Reflex |

Check (end of each extended rest at stage 1 or 2): below easy DC, +1 stage; easy DC, no change; moderate DC, –1 stage.

> **Legacy Variant (DMG pp. 49–50):** The DMG gave diseases an attack roll for non-monster exposure (one per day of prolonged exposure) and drew tracks as left-to-right states with "maintain" and "improve" DCs. RC pp. 184–185 replaces this with a saving throw at the end of the encounter and numbered stages. The DMG's sample diseases are in the disease catalog (`07_monsters_and_traps/`).

### Poison (DMG p. 50–51)

- **Poison vector:** poison can be delivered by a weapon, a trap, darts or needles, contact through the skin, or an inhaled powder or gas.
  - Poison in food or drink takes effect when ingested, unless noted otherwise.
  - Some poisons work only through specific means.
- **Poison characteristics:** poisons are **consumable items** (similar to magic items) that affect you with an attack power. Some have **aftereffects**, which apply after you save against the initial attack.
- **Poisoned weapon attacks:** the poison takes effect the next time the weapon **hits and deals damage**, as a **secondary attack** against the same target. If a poisoned weapon hits multiple targets, the poison attacks **only the first target hit**.
- **Apply a poison:** **standard action**. Poison on a weapon loses its potency at the **end of the encounter or after 5 minutes**.

**Sample Poisons (DMG p. 51)**

| Poison | Level | Price | Attack and Effect | Aftereffect / Failed Saves | Special |
|---|---|---|---|---|---|
| Stormclaw Scorpion Venom | 5 | 250 gp | +5 vs. Fortitude; ongoing 5 poison damage and immobilized (save ends both) | Aftereffect: immobilized (save ends) | — |
| Deathjump Spider Venom | 5 | 250 gp | +8 vs. Fortitude; ongoing 5 poison damage and slowed (save ends both) | — | — |
| Carrion Crawler Brain Juice | 5 | 250 gp | +8 vs. Fortitude; ongoing 5 poison damage and slowed (save ends both) | First failed save: immobilized instead of slowed (save ends). Second failed save: stunned instead of immobilized (save ends) | — |
| Ground Thassil Root | 5 | 250 gp | +8 vs. Fortitude; slowed (save ends) | First failed save: immobilized instead of slowed (save ends). Second failed save: unconscious for 1d4 hours | Delivered only by food or drink. First attack 2d6 minutes after consumption. All saving throws against it take a –2 penalty. |
| Dark Toxin | 10 | 1,250 gp | +13 vs. Fortitude; ongoing 5 poison damage (save ends) | — | — |
| Drow Poison | 10 | 1,250 gp | +13 vs. Fortitude; –2 penalty to attack rolls (save ends) | First failed save: also weakened (save ends). Second failed save: unconscious until the end of the encounter | — |
| Hellstinger Scorpion Venom | 15 | 6,250 gp | +18 vs. Fortitude; ongoing 10 poison damage and weakened (save ends both) | Aftereffect: weakened (save ends) | — |
| Blood of Zehir | 15 | 6,250 gp | +18 vs. Fortitude; ongoing 10 poison damage and dazed (save ends both) | — | — |
| Demonweb Terror Venom (deathblade) | 15 | 6,250 gp | +18 vs. Fortitude; ongoing 10 poison damage, slowed, and –2 penalty to defenses (save ends all) | — | — |
| Black Lotus | 15 | 6,250 gp | +20 vs. Fortitude; while bloodied, the target uses its standard action each round to make a basic attack against the nearest creature, enemy or ally (save ends). The effect applies again each time the target is bloodied until it completes an extended rest. | — | –5 penalty to Perception checks until an extended rest. Delivered only by food or drink. First attack 1d6 rounds after consumption. |
| Insanity Mist | 20 | 31,250 gp | +23 vs. Will; stunned (save ends) | Aftereffect: dazed (save ends) | Works only when inhaled in mist form |
| Pit Toxin | 25 | 156,250 gp | +28 vs. Fortitude; ongoing 15 poison damage and weakened (save ends both) | — | — |

## 8. General Rules Updates (August 2012)

These updates from the 08/2012 Rules Update belong to no single book. Book-specific errata are already applied in the catalog files.

### Implements (RU12 p. 137)

> **4e Rules Update (RU12 p. 137):** Changes the implement rules of PHB and later books.

- You now require only **proficiency** with an implement in order to use it with an implement power.
- You are considered proficient with the implements listed in your class's Class Traits section.
- If a multiclass feat allows you to use an implement with a certain class's powers, you are considered proficient with that implement.
- These feats let you use their implements with **any** powers, rather than just powers related to a given class:

  - Initiate of the Faith
  - Pact Initiate
  - Soldier of Faith
  - Arcane Implement Proficiency
  - Assassin's Challenge
  - Cursed Shadow
  - Deific Instrument
  - Bardic Ritualist
  - Heart of the Blade
  - Learned Spellcaster
  - Soul of Sorcery
  - Student of Malediction
  - Divine Healer
  - Divine Secretkeeper
  - Hero of Faith
  - Soldier of Virtue
  - Shadow Initiate (ki focus only)
  - Student of Artifice
  - Blade Initiate
  - Arcane Initiate
  - Acolyte of Divine Secrets
  - Arcane Prodigy
  - Bardic Dilettante
  - Disciple of Divine Wrath
  - Initiate of the Old Faith
  - Spirit Talker
  - Acolyte of the Veil (ki focus only)
  - Disciplined Talent
  - Monastic Disciple (ki focus only)

- This guideline does **not** apply to feats that allow a character to use a **weapon** as an implement, for example: Eladrin Sword Wizardry, Crossbow Caster, Moonbow Dedicate, Bow Caster, Hell's Implement.

### Dungeon Master's Screen Updates (RU12 p. 49)

| Table | Update |
|---|---|
| Minor Actions | "Ready or stow a shield" belongs in the Standard Actions table |
| DCs for Commonly Used Skills | Replace "Let a character use a healing surge" with "Let a character use his or her second wind" |
| Combat Advantage | Delete "Unaware of you (page 188)" |
| Conditions: prone | Add: "You can't move from your space, although you can teleport, crawl, or be forced to move by a pull, a push, or a slide" |
| Conditions: surprised | Delete "other than free actions" |
| Healing a Dying Character | Regain Hit Points: "If the healing effect requires you to spend a healing surge but you have none left, you are restored to 1 hit point." |

> The Dungeon Master's Kit updates (RU12 p. 48: magic item prices and *staff of storms*) are in `03_math_and_design_chassis.md` and the implement catalog.
