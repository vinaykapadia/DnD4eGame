---
file: "10_runtime/03_character_sheet.md"
title: "Character Sheet"
load_for: "Making, checking and updating an adventurer's sheet; derived numbers; power and item use"
---

# Character Sheet

> **Runtime procedure, not rules.** This folder tells an AI game master in what order to apply the rules of files 00–08 and how to keep the records of play. It adds no rule: each step names the file and printed page of the rule it applies. Where this folder and a rule seem to differ, the rule wins (`00_SYSTEM_INDEX.md` §2). Choices the books leave to the group are marked *corpus convention* and can be changed at session zero.

The adventurer's record, as YAML, and the printed formula for every number on it. Use it at character creation, at every level and whenever equipment changes.

## 1. How to Use the Sheet

### Filling In and Checking a Sheet (RC pp. 75–87)

- Keep one sheet per adventurer, beside the game state (`10_runtime/02_game_state_template.md`). The player owns the choices; the GM checks the numbers.
- Work out every derived number with the formulas in §3, and write the working beside it (for example `AC 18 = 10 + 1 (half level) + 6 (chainmail) + 1 (shield)`), so anyone can check it.
- **Always round down** (RC p. 29). "Half level" means one-half the character's level, rounded down.
- **Specific beats general** (RC p. 29): a class feature, feat, item or power that changes a number overrides the formula; note which one.
- **Bonuses of the same type don't stack** (RC pp. 27–28): for each number, list each bonus with its type and keep only the highest of each type.
- Recalculate the sheet at every level (RC pp. 85–87) and whenever armor, shield, weapons, implements or magic items change.

## 2. The Sheet

### Character Sheet Record (RC pp. 75–80; PHB p. 18)

```yaml
character:
  name: ""
  player: ""
  level: 1
  xp: 0                         # next level at the Gaining Levels total (RC pp. 85–87)
  class: ""                     # or hybrid: [class A, class B] (PHB3 pp. 134–138)
  build: ""                     # e.g. "great weapon fighter"; tag [Classic AEDU] or [Essentials Build]
  race: ""
  theme: ""                     # optional; themes in 04/01b
  background: ""                # 04/01c
  paragon_path: ""              # chosen at 11th level (PHB pp. 28–29)
  epic_destiny: ""              # chosen at 21st level
  size: medium
  alignment: ""                 # RC pp. 71–73
  deity: ""
  languages: []                 # RC pp. 68–70
  vision: normal                # normal | low-light | darkvision (RC pp. 166–168)

  ability_scores:               # after racial bonuses and level increases
    str: {score: 10, mod: 0}    # mod = (score - 10) / 2, rounded down (RC pp. 62–65)
    con: {score: 10, mod: 0}
    dex: {score: 10, mod: 0}
    int: {score: 10, mod: 0}
    wis: {score: 10, mod: 0}
    cha: {score: 10, mod: 0}
  ability_increases: []         # level and abilities raised, e.g. "4: str, con" (RC pp. 85–87)

  hit_points:
    max: 0                      # §3 Hit Points
    current: 0
    temp: 0
    bloodied: 0                 # max / 2, rounded down
    surge_value: 0              # max / 4, rounded down
    surges_per_day: 0           # class number + Con modifier
    surges_left: 0
    death_saves_failed: 0       # the third failure before a short or extended rest means death (RC pp. 260–261)

  defenses:                     # 10 + half level + the ability and other bonuses in §3
    ac:   {total: 10, working: ""}
    fort: {total: 10, working: ""}
    ref:  {total: 10, working: ""}
    will: {total: 10, working: ""}
  initiative: {total: 0, working: ""}     # half level + Dex modifier + other
  speed: {total: 6, working: ""}          # race speed - armor speed penalty + other
  action_points: 1                        # exactly 1 after an extended rest (RC pp. 235–236)
  per_day_used: {}                        # features usable "once per day" or "the first time each day", e.g. {divine recovery: true}; clear at an extended rest (RC pp. 172–173)

  resistances: {}               # {fire: 5}
  vulnerabilities: {}
  immunities: []
  saving_throw_bonuses: []      # e.g. "+5 against charm (racial)"

  proficiencies:
    armor: []
    shields: []
    weapons: []
    implements: []

  skills:                       # §3 Skills; trained marks +5
    acrobatics:   {trained: false, total: 0, working: ""}
    arcana:       {trained: false, total: 0, working: ""}
    athletics:    {trained: false, total: 0, working: ""}
    bluff:        {trained: false, total: 0, working: ""}
    diplomacy:    {trained: false, total: 0, working: ""}
    dungeoneering: {trained: false, total: 0, working: ""}
    endurance:    {trained: false, total: 0, working: ""}
    heal:         {trained: false, total: 0, working: ""}
    history:      {trained: false, total: 0, working: ""}
    insight:      {trained: false, total: 0, working: ""}
    intimidate:   {trained: false, total: 0, working: ""}
    nature:       {trained: false, total: 0, working: ""}
    perception:   {trained: false, total: 0, working: ""}
    religion:     {trained: false, total: 0, working: ""}
    stealth:      {trained: false, total: 0, working: ""}
    streetwise:   {trained: false, total: 0, working: ""}
    thievery:     {trained: false, total: 0, working: ""}
  passive:                      # 10 + skill modifier (DMG p. 26; RC pp. 127–128)
    perception: 10
    insight: 10

  racial_traits: []             # name and effect, with source page
  class_features: []
  path_and_destiny_features: []
  feats:                        # name, tier, source page, effect; prerequisites checked (RC pp. 65–68)
    - {name: "", level_taken: 1, source: "", effect: ""}

  powers:                       # one entry per power known; §4 Power Entries
    - name: ""
      source: ""                # class, race, theme, path, destiny, feat or item; book and page
      usage: at-will            # at-will | encounter | daily | (item) healing surge | consumable
      kind: attack              # attack | utility
      level: 1
      action: standard          # standard | move | minor | free | immediate interrupt | immediate reaction | opportunity | no action
      keywords: []
      range: ""                 # melee weapon | ranged 10 | close burst 1 | area burst 1 within 10
      target: ""
      attack: {ability: str, vs: ac, total: 0, working: ""}
      hit: {damage: "", working: "", effect: ""}
      miss: ""
      effect: ""
      sustain: ""
      errata: ""                # any errata callout on the entry; the callout wins (index §2 rule 1)
      used: false               # encounter: reset at a short or extended rest; daily: at an extended rest
      uses_per_encounter: 1     # more for powers such as healing word (twice per encounter, once per round)

  equipment:
    armor: {name: "", armor_bonus: 0, check_penalty: 0, speed_penalty: 0, enhancement: 0}
    shield: {name: "", shield_bonus: 0, check_penalty: 0}
    weapons:
      - {name: "", hands: "", proficient: true, proficiency_bonus: 0, damage: "", range: "", group: "", properties: [], enhancement: 0, crit: ""}
    implements:
      - {name: "", kind: "", enhancement: 0, crit: ""}
    magic_items:                # slot items: arms, feet, hands, head, neck, rings (two), waist (RC pp. 275–277)
      - {name: "", level: 0, slot: "", property: "", power: "", power_usage: "", used: false}
    gear: []
    consumables: []
    rituals_known: []           # 05/05 (ritual book and components)
    money: {pp: 0, gp: 0, sp: 0, cp: 0}
    load: {carried_lb: 0, normal: 0, heavy: 0, max_drag: 0}   # Str x10 / x20 / x50 (RC p. 265)

  notes: ""
```

## 3. Derived Numbers

### Ability Modifiers (RC pp. 62–65)

- Modifier = (score − 10) ÷ 2, rounded down (score 10–11: +0; 18–19: +4).
- Scores rise by 1 for two abilities at levels 4, 8, 14, 18, 24 and 28, and by 1 for every ability at 11 and 21 (RC pp. 85–87).

### Hit Points and Healing Surges (RC pp. 79–80, 85–87, 256–260)

- **Maximum hit points:** the class's "Hit Points at 1st Level" (a number + Constitution score), plus the class's "Hit Points per Level Gained" for each level after 1st, plus 1 for each point of Constitution increase after 1st level (class traits in the class file; RC pp. 85–87). A hybrid uses PHB3 pp. 134–138 (`04/00` §4).
- **Bloodied value:** one-half maximum hit points, rounded down. **Healing surge value:** one-quarter maximum, rounded down (RC pp. 79–80).
- **Healing surges per day:** the class's number + Constitution modifier (RC pp. 79–80).

### Defenses (RC pp. 79–80)

Each defense = 10 + half level, plus:

| Defense | Add | Then add |
|---|---|---|
| AC | Armor bonus + shield bonus; in light armor or none, the higher of the Dexterity and Intelligence modifiers | Class, racial, feat, enhancement (magic armor) and other bonuses |
| Fortitude | The higher of the Strength and Constitution modifiers | Class, racial, feat, enhancement (neck item) and other bonuses |
| Reflex | The higher of the Dexterity and Intelligence modifiers + shield bonus | Class, racial, feat, enhancement (neck item) and other bonuses |
| Will | The higher of the Wisdom and Charisma modifiers | Class, racial, feat, enhancement (neck item) and other bonuses |

- **Heavy armor** (chainmail, scale, plate) adds no ability modifier to AC unless an effect says so (RC pp. 265–267).
- **Armor without proficiency:** –2 to attack rolls and Reflex (RC pp. 265–267). **A shield** gives its bonus only if the character is proficient with it (RC pp. 267–268).
- Enhancement bonuses: magic armor to AC; neck items to Fortitude, Reflex and Will (RC pp. 27–28).

### Initiative and Speed (RC pp. 79–80, 202–204, 265–267)

- **Initiative:** half level + Dexterity modifier + other modifiers (RC pp. 79–80).
- **Speed:** the race's speed, reduced by the armor's speed penalty (heavy armor usually has one), plus other modifiers (RC pp. 202–204, 265–267).

### Skills (RC pp. 123–125)

- **Skill modifier** = half level + key ability modifier, + 5 if trained, + the armor check penalty for Strength-, Dexterity- and Constitution-based skills (Athletics, Endurance, Acrobatics, Stealth, Thievery), + racial, feat, item and other bonuses (RC pp. 123–125; armor check penalty: RC pp. 265–267).
- The armor check penalty applies to skill checks only, not ability checks (RC pp. 265–267). Shields can carry one too (RC pp. 267–268).
- **Passive check** = 10 + skill modifier (DMG p. 26; RC pp. 127–128). Track passive Perception and Insight always, and passive Arcana, Dungeoneering, History, Nature and Religion for knowledge (DMG p. 26, `01` §1).
- **Trained skills:** the class's number from its class skills at 1st level, plus any from race, theme, background or feats (PHB p. 18; class traits).

### Attacks and Damage (RC pp. 79–80, 214–217, 268–275)

- **Attack bonus of a power** = half level + the power's ability modifier + proficiency bonus (weapon powers with a proficient weapon) + enhancement bonus of the weapon or implement + racial, feat and other bonuses (RC pp. 79–80). An implement adds no proficiency bonus; a weapon used as an implement adds neither its proficiency bonus nor its nonmagical properties (RC pp. 274–275).
- **Damage** = the power's dice ([W] = the weapon's damage die; 2[W] = twice) + the power's ability modifier (where the power says so) + enhancement bonus + racial, feat and other bonuses. A damage bonus applies once per damage roll, not per die (RC pp. 222–226).
- **Basic attacks:** melee, Strength vs. AC, 1[W] + Strength modifier; ranged, Dexterity vs. AC, 1[W] + Dexterity modifier; 2[W] at 21st level. A heavy thrown weapon uses Strength (RC pp. 238–239).
- **Critical hit:** maximum damage, plus extra critical dice from a magic weapon or implement, rolled (RC pp. 214–217). Note each weapon's critical dice on the sheet.

### Carrying Capacity (RC p. 265)

| Load | Weight | Effect |
|---|---|---|
| Normal load | Strength score × 10 lb. | No penalty |
| Heavy load | Strength score × 20 lb. | Over normal load: slowed, needs both hands |
| Maximum drag load | Strength score × 50 lb. | Slowed when pushing or dragging more than normal load; no more than heavy load over difficult terrain |

## 4. Power Entries and Usage

### Writing a Power Entry (PHB p. 54; RC pp. 89–98)

- Copy the power's lines from its entry (class file, Power Index first; the format is explained in RC pp. 92–98, `02` §5): name, usage, keywords, action, range, target, attack, hit, miss, effect, sustain, special. Read any errata callout; it wins (index §2 rule 1).
- Write the attack bonus and damage as numbers with their working (§3), for each weapon or implement the character might use with it.
- **Usage** (PHB p. 54; `04/00` §3): at-will, as often as wanted; encounter, once until a short rest; daily, once until an extended rest.

### Tracking Use (RC pp. 172–173, 235–236, 248–249)

| Item | Resets |
|---|---|
| Encounter powers | At a short or extended rest (RC pp. 172–173) |
| Daily powers | At an extended rest (RC pp. 172–173) |
| Second wind | Once per encounter; again after a short or extended rest (RC pp. 248–249) |
| Action point spent this encounter | At the end of the encounter; action points themselves: +1 per milestone, exactly 1 after an extended rest (RC pp. 235–236) |
| Healing surges | Regained at an extended rest (RC pp. 172–173) |
| Magic item daily powers | At an extended rest; the old limit of daily item uses per day by tier no longer applies (RU12 errata, `06/02`) |
| Item healing-surge powers | One use per day; recharge with a standard action and a healing surge (`06/02`) |
| Consumables | Used up (`06/02`) |

## 5. Levelling Up the Sheet

### Level-Up Checklist (RC pp. 85–87; PHB p. 29)

At each new level, in order (RC pp. 85–87, `01` §2):

1. Ability scores (levels 4, 8, 11, 14, 18, 21, 24, 28).
2. Half level: rises at each even level; update defenses, attacks, skills, ability checks and initiative.
3. Paragon path at 11th, epic destiny at 21st.
4. Hit points: add the class's per-level amount (and 1 per point of Constitution increase); recompute bloodied and surge values; surges per day if the Constitution modifier changed.
5. Class features gained or improved.
6. Feats: one at each even level, plus one at 11th and 21st.
7. Powers by the class schedule (PHB p. 29, `04/00` §2; the class file for Essentials builds); replacements at 13, 15, 17, 19, 23, 25, 27 and 29 for classic classes.
8. One retraining (RC p. 87).
9. Recalculate every derived number (§3) and read the sheet back to the player.
