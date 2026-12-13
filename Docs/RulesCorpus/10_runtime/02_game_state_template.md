---
file: "10_runtime/02_game_state_template.md"
title: "Game State Template"
load_for: "Keeping the campaign, scene, encounter and map records during play"
---

# Game State Template

> **Runtime procedure, not rules.** This folder tells an AI game master in what order to apply the rules of files 00–08 and how to keep the records of play. It adds no rule: each step names the file and printed page of the rule it applies. Where this folder and a rule seem to differ, the rule wins (`00_SYSTEM_INDEX.md` §2). Choices the books leave to the group are marked *corpus convention* and can be changed at session zero.

The records the game master keeps and updates during play, as YAML, with the rule each field follows. Save them at the end of every session (`10_runtime/01_gm_procedure.md` §10).

## 1. Campaign State

### Campaign Record (RC pp. 21–22, 289–295; corpus convention)

Keep one campaign record for the whole campaign. Update it at the end of every encounter, rest and session. Field names are a convention; the values follow the rules cited.

```yaml
campaign:
  name: ""
  play_mode: text_grid            # text_grid | virtual_tabletop | theater_of_the_mind (02 §3, Play Modes)
  books_allowed: []               # book codes from 00_SYSTEM_INDEX.md §5
  essentials_builds: true         # index §2 rule 8
  setting: none                   # none | Dark Sun | Eberron | Forgotten Realms | Neverwinter (index §2 rule 9)
  optional_rules_on: []           # e.g. "Precise Cover (DMG p. 43)"; every optional rule and Legacy Variant is off unless listed
  table_rules:
    absent_player: gm_runs        # DMG p. 14: other_player_runs | gm_runs | absent | fades_into_background
    slow_player_delays: true      # DMG p. 15
    dice: gm_rolls_in_open        # 10_runtime/01 §3
  characters:                     # one entry per adventurer; the sheet itself is 10_runtime/03
    - id: pc1
      player: ""
      sheet: "pc1 character sheet"
      xp: 0                       # never lost, never reset (RC pp. 289–291)
      level: 1                    # from total XP (RC pp. 85–87)
  quests:                         # RC pp. 294–295; 03 §2
    - name: ""
      kind: minor                 # major | minor
      level: 1
      xp: 0
      status: open                # open | completed | failed | abandoned
  time:
    day: 1
    time_of_day: "08:00"
    last_extended_rest_ended: null   # day and time; a new extended rest needs 12 hours after it ends (RC pp. 172–173)
    hours_of_sleep_last_24: 0        # under 6: an extended rest gives no benefit (RC pp. 172–173)
  encounters_since_extended_rest: 0  # every second one is a milestone (RC pp. 21–22)
  milestones_since_extended_rest: 0
  treasure_unassigned: []            # assign found magic items at once (RC pp. 289–291)
  npcs:
    - name: ""
      motivation: ""                 # DMG p. 18; DMG pp. 116–117
      quirk: ""
      attitude: ""
  ruling_log:                        # 10_runtime/01 §9; apply each ruling the same way for the rest of the campaign
    - session: 1
      situation: ""
      ruling: ""
      basis: ""                      # the rule, or the ambiguity note, it rests on
  session_log:                       # one or two lines per encounter, rest or turning point, in order; not a transcript
    - {session: 1, day: 1, note: ""}
  secrets:                           # 10_runtime/01 §8: everything hidden the players haven't found, written when you create it
    - {what: "", where: "", found: false}
  adventure_plan:                    # 10_runtime/01 §11; kept from the players
    party_level: 1
    encounters_planned_this_level: 0 # 6-8 plus quests, or 8-10 (DMG p. 121)
    adventure:                       # DMG pp. 100-101 (09/01)
      hook: ""
      goal: ""
      beginning: ""
      middle: ""
      ending: ""
    encounters:                      # combat and noncombat; one entry each (RC pp. 285-288; DMG pp. 56-64)
      - name: ""
        kind: combat                 # combat | skill_challenge | trap | other
        level: 1
        difficulty: standard         # easy | standard | hard (RC pp. 285-288; DMG pp. 104-105)
        xp_budget: 0                 # characters x XP of a standard monster of the encounter level (03 §1)
        template: ""                 # DMG pp. 58-59, or "free mix"
        monsters:                    # {name, level, role, count, xp, file} from the monster index
          - {name: "", level: 1, role: "", count: 1, xp: 0, file: ""}
        xp_total: 0
        terrain: []                  # features and terrain powers (DMG pp. 62-64; 02 §4)
        treasure: []                 # treasure or parcels placed here
        location: ""
        status: planned              # planned | run | skipped
    skill_challenges:                # RC pp. 157-163; DMG2 pp. 80-89
      - name: ""
        level: 1
        complexity: 1                # XP = complexity x XP of a standard monster of its level (DMG p. 121; RC p. 294)
        goal: ""
        primary_skills: []
        secondary_skills: []
        dcs: {easy: 0, moderate: 0, hard: 0}   # RC p. 126
        success: ""
        failure: ""
    treasure:
      method: rc                     # rc (RC pp. 295-302) | parcels (DMG pp. 125-129) | inherent_bonuses (06/10)
      planned: []                    # {item or gold, level, file, placed_in}
      wish_lists:                    # RC pp. 298-299: three to five uncommon items, up to four levels above
        pc1: []
```

## 2. Scene State

### Current Scene (DMG pp. 20–21; RC pp. 166–173)

```yaml
scene:
  mode: exploration                # setup | exploration | conversation | encounter | passing_time (DMG pp. 20–21)
  location: ""
  light: bright                    # bright | dim | darkness, per area (RC pp. 166–168)
  light_sources: []                # who carries what, and how long it lasts (DMG pp. 66–67; 01 §5)
  marching_order: []
  watch_schedule: []               # each watcher's Perception check result for the shift (RC pp. 172–173)
  passive:                         # 10 + skill modifier (DMG p. 26); copy from each sheet
    pc1: {perception: 0, insight: 0, arcana: 0, dungeoneering: 0, history: 0, nature: 0, religion: 0}
  lasting_effects:                 # effects that outlast an encounter: rituals, curses, diseases, item effects
    - target: pc1
      effect: ""
      source: ""
      ends: ""                     # e.g. "24 hours after day 3 14:00", "extended rest", "cured"
```

## 3. Encounter State

### Encounter Record (RC pp. 188–199)

Create one when an encounter starts (10_runtime/01 §5) and clear it when the encounter ends. Clearing means deleting the whole record, not keeping it as an archive: first copy what lasts (hit points, surges and powers used to the sheets, lasting effects to the scene, XP to the campaign record), set the encounter's `status` in the adventure plan, and add one line to `session_log`.

```yaml
encounter:
  id: ""
  level: 1
  xp_total: 0                      # sum of the XP values of its threats (03 §1–§2)
  round: 0                         # 0 = surprise round, if any
  surprised: []                    # creature ids surprised in the surprise round (RC p. 191)
  initiative:                      # highest first; ties: higher modifier first (RC pp. 192–193)
    - {id: pc1, roll: 0, modifier: 0, total: 0}
    - {id: goblins, roll: 0, modifier: 0, total: 0, members: [m1, m2, m3]}   # one roll per kind of monster
  current_turn: pc1
  delayed: []                      # creatures delaying (RC pp. 241–242)
  readied: []                      # {id, action, trigger} (RC pp. 247–248)
  combatants:
    - id: pc1
      name: ""
      side: party                  # party | enemy | neutral
      kind: adventurer             # adventurer | standard | elite | solo | minion | dm_character | companion | trap
      square: "D4"                 # Large and larger: corner squares, e.g. "D4-E5" (02 §3, Play Modes)
      size: medium
      hp: 0
      hp_max: 0
      temp_hp: 0                   # don't add together; keep the higher (RC pp. 256–260)
      bloodied: false              # hp <= hp_max / 2, rounded down
      surges_left: 0               # adventurers; monsters: 1/2/3 by tier (RC pp. 256–260)
      defenses: {ac: 0, fort: 0, ref: 0, will: 0}
      role: null                   # monsters: artillery | brute | controller | lurker | skirmisher | soldier (+ leader), from the stat block (03 §1, Monster Roles)
      speeds: {walk: 6}            # every mode in the Speed line, e.g. {walk: 6, fly: 8, climb: 4, teleport: 6} (02 §3, Speed and Movement Modes)
      hover: false                 # "(hover)" in the Speed line: doesn't fall when stunned (02 §3, Flying)
      altitude: 0                  # squares above the ground while flying (02 §3, Flying; Movement in Three Dimensions); 0 = on the ground
      altitude_limit: null         # "altitude limit N" from the stat block: falls at the end of its turn if higher (02 §3, Flying)
      reach: 1                     # longest melee reach in squares ("Melee 2" = 2; 02 §3, Size, Space, Reach, Distance)
      threatening_reach: false     # trait: opportunity attacks against enemies anywhere within its reach (02 §9, Opportunity Attack)
      save_bonus: 0                # elite +2, solo +5, plus any printed bonus (stat block Saving Throws line; 03 §5)
      action_points: 0             # adventurers: copy from the sheet (1 after an extended rest, +1 per milestone); monsters: the Action Points line (elite 1, solo 2), otherwise 0
      action_point_used_this_encounter: false   # adventurers: once per encounter (RC pp. 235–236)
      action_point_used_this_round: false       # monsters with several: once per round (RC pp. 235–236); clear at the start of its turn
      second_wind_used: false                   # once per encounter (RC pp. 248–249)
      this_turn: {standard: false, move: false, minor: false}   # clear at the start of its own turn
      moved_this_turn: []          # squares entered this turn, in order, with how: walk | shift | run | charge | squeeze | crawl | teleport | forced
      charged_this_turn: false     # a charge ends its actions except free actions (02 §9, Charge)
      immediate_used_this_round: false          # clear at the start of its own turn (RC pp. 194–197)
      opportunity_used_this_turn: false         # one opportunity action on each other creature's turn; clear for every combatant whenever any turn starts (RC pp. 194–197)
      initiative_counts: []        # extra initiative entries from the stat block, e.g. [{count: 20, kind: turn}, {count: "10 + check", kind: action, action: "instinctive flyby"}] (10_runtime/01 §5, step 6a)
      conditions: []               # names from 02 §8; conditions have no degrees
      marked_by: null              # one mark at a time (02 §8)
      ongoing: []                  # {type: fire, amount: 5, ends: save_ends}; same type: only the highest (RC pp. 222–226)
      resist: {}                   # {fire: 5}
      vulnerable: {}
      immune: []
      regeneration: 0              # only the largest; not at 0 hp or lower (RC pp. 256–260)
      powers_used: []              # encounter and daily powers spent; recharge powers waiting to recharge
      uses_left: {}                # powers with several uses, e.g. {healing word: 2} (twice per encounter, once per round)
      ammunition: {}               # e.g. {javelins: 3}, from the sheet or the stat block's Equipment line
      death_saves_failed: 0        # adventurers; three before a rest means death (RC pp. 260–261)
      dying: false
      notes: ""
  effects:                         # every timed effect, one entry each
    - id: e1
      source: {creature: pc1, power: ""}
      target: m1
      effect: ""                   # e.g. "dazed", "-2 to attack rolls", "+2 power bonus to AC"
      bonus_type: null             # for bonuses: armor, enhancement, feat, item, power, proficiency, racial, shield, untyped (RC pp. 27–28)
      ends:
        when: end_of_next_turn     # start_of_next_turn | end_of_next_turn | end_of_this_turn | save_ends | end_of_encounter | sustain | special
        of_creature: pc1           # whose turn the timing refers to (may differ from the target)
        sustain_action: null       # standard | move | minor, for sustain (RC pp. 226–227)
      failed_save_lines: []        # the power's First/Second/Each Failed Saving Throw lines, copied in order (MV pp. 9–10; 03 §5, Power Entries)
      failed_saves: 0              # end-of-turn failures so far against this effect (10_runtime/01 §9, convention R1)
      aftereffect: null            # the power's Aftereffect line; starts when the effect ends by a save
      next_save_modifier: 0        # a one-time change to the next saving throw against this effect, e.g. -2 from Orb of Imposition; back to 0 after that save
      created_round: 1
  zones_and_conjurations:          # squares, owner, effect, duration, sustain (02 §5)
    - {owner: pc1, power: "", squares: [], effect: "", ends: ""}
  terrain:                         # by square: difficult, blocking, obstacle, hazardous, cover, concealment (02 §4)
    - {squares: [], feature: "", rule: ""}
  log: []                          # one line per action: who, what, rolls, results
```

### Skill Challenge Record (RC pp. 157–163; DMG2 pp. 80–89)

Create one when a skill challenge starts (10_runtime/01 §6) and clear it when the challenge ends; the plan for it is in `adventure_plan.skill_challenges`.

```yaml
skill_challenge:
  name: ""
  level: 1
  complexity: 1                    # 1–5: 4/6/8/10/12 successes before 3 failures (01 §4)
  dcs: {easy: 0, moderate: 0, hard: 0}   # Difficulty Class by Level for the challenge's level (01 §3)
  primary_skills: []
  secondary_skills: []
  successes: 0
  failures: 0
  successes_by_skill: {}           # e.g. {History: 1}; a good cap per skill is the complexity (DMG2, 01 §4)
  hard_dc_after_success: {}        # {pc1: [Diplomacy]}: after a moderate success, that character's later checks with the skill use the hard DC (RC pp. 157–163)
  automatic_successes: []          # rituals or daily powers that earned a success (DMG2, 01 §4)
  failure_consequences: []         # what each failure cost (stages of failure, 01 §4)
  log: []                          # one line per check: who, skill, roll, result, and what changed in the scene
```

### Bookkeeping Checks (RC pp. 27–28, 222–236, 256–261)

Before writing a change to the encounter state, check it against these rules (each in `02_combat_and_conditions.md` or `01_core_mechanics_and_skills.md`):

| Item | Rule | Source |
|---|---|---|
| Bonuses | Bonuses of the same type don't stack; use the highest. Untyped bonuses stack, except two from the same named game element. Penalties add together, except from the same named game element. | RC pp. 27–28 |
| Conditions | No degrees; applying one twice adds nothing. | RC pp. 229–235 |
| Identical effects | Only the one with the most time left matters; save-ends effects are tracked apart from timed ones. | RC pp. 226–227 |
| Saves | Each non-identical save-ends effect gets its own save; "save ends both/all" is one save. | RC pp. 227–228 |
| Saving-throw bonus | Elites +2, solos +5 (stat block), plus power, feat and item bonuses by the stacking rule. | `03` §5; RC pp. 27–28 |
| Failed-save chains | One effect, one save; each end-of-turn failure applies the next Failed Saving Throw line (`10_runtime/01` §9, R1). Track `failed_saves`. | MV pp. 9–10; corpus convention |
| Ongoing damage | Each type (untyped included) applies with its own save; same type: only the highest. | RC pp. 222–226 |
| Temporary hit points | Don't add together; keep the higher; lost first; end at a short or extended rest. | RC pp. 256–260 |
| Regeneration | Only the largest applies; none at 0 hp or lower. | RC pp. 256–260 |
| Marks | One at a time; a new mark replaces the old; ends if the marker dies or falls unconscious. | RC pp. 229–235 |
| Resistance | Same type: highest only; combined damage types need resistance to each type, and only the lowest applies. | RC pp. 222–226 |
| Immediate actions | One per round, available again at the start of the creature's next turn. | RC pp. 194–197 |
| Opportunity actions | One on each other creature's turn; clear `opportunity_used_this_turn` for every combatant when any creature's turn starts. Provoked only by leaving an adjacent square without shifting or teleporting, or by a ranged or area attack made while adjacent (plus anything whose own text says it provokes); resolved before the trigger finishes. | RC pp. 194–197, 246 |
| Action points | Adventurers: once per encounter, never in a surprise round. Monsters with several: more than once per encounter but only once per round. Standard monsters and minions have none unless the stat block prints them. | RC pp. 235–236 |
| Flying | A flier knocked prone or unconscious falls; a stunned flier falls unless it hovers; above its altitude limit it falls at the end of its turn. Falling damage by distance, less fly speed × 5 feet; a flier that takes no falling damage lands on its feet, not prone (an unconscious one is prone anyway). If the space below is occupied, it lands in the nearest unoccupied space big enough for it (corpus convention: the books give no rule). Record `altitude` every time it moves. | `02` §3, Falling, Flying |
| Per-day features | Features with "first time each day" or "once per day" (for example *Divine Recovery*) reset at an extended rest; record their use on the sheet. | RC pp. 172–173 |
| Bloodied | At or below half maximum hit points; a creature killed outright from unbloodied never becomes bloodied. | RC pp. 256–260 |
| Sustain | Not on the turn the effect is created; once per round; at most 5 minutes; no resting meanwhile. | RC pp. 226–227 |

**Writing changes (corpus convention).** Between creating a record and clearing it, change only the lines that changed. Edit each changed field or log line where it stands, and add new log lines at the end of their log. Don't rewrite a whole record or section to change a few values: a rewrite takes far longer to write, and it can change a value by accident.

**Keeping the record true and short (corpus convention).** The whole file is reread at the start of every session, so its size costs time on every resume, and a stale line will be played as fact.

- At the end of each encounter, rest and session, check that the campaign record agrees with the sheets and with what happened: each character's `xp` and `level` match the sheet; each encounter and quest has its true `status`; the scene (`location`, `marching_order`, `lasting_effects`) describes where the party is now.
- Record values and short notes, not narration. A note that has stopped mattering, such as an old position or a resolved plan, is deleted or shortened to a `session_log` line.
- When a secret is found, set its `found: true` and note it in `session_log`.

## 4. Map State

### Recording Positions in Each Play Mode (RC pp. 199–202; DMG p. 7)

The rules count squares in every play mode (`02_combat_and_conditions.md` §3, Play Modes). Record every creature's square in the encounter state; the map record below adds terrain and a picture for the players.

- **Text grid:** columns are letters from A, rows are numbers from 1; a square is written column then row (`D4`). Large and larger creatures are written by corner squares (`D4-E5`).
- **Virtual tabletop:** copy each token's square from the tool into `square`; distances still follow the rules (every diagonal counts 1 square).
- **Theater of the mind:** keep the same squares; describe positions to the players in words and squares ("the ogre is 3 squares away, behind the table").

### Text-Grid Legend (RC pp. 199–213; corpus convention)

| Symbol | Meaning |
|---|---|
| `.` | Open square |
| `#` | Blocking terrain (wall, solid object) |
| `~` | Difficult terrain |
| `o` | Obstacle (name it in `terrain`) |
| `^` | Hazardous or challenging terrain (name it in `terrain`) |
| `+` | Door (closed); `/` door (open) |
| `=` | Cover terrain (name partial or superior in `terrain`) |
| `:` | Lightly obscured square: dim light, fog, foliage (gives concealment; name it in `terrain`) |
| `%` | Heavily or totally obscured square (name which in `terrain`) |
| `*` | Square of a zone or other lasting area effect (name the power, its owner and its end in the encounter record) |
| `@` | Conjuration, summoned creature or companion that occupies a square, such as a spirit companion (name it and its owner in the encounter record) |
| `1`–`9` | Adventurers, by the order of the campaign record |
| `a`–`z` | Enemies and other creatures, by combatant id; capital letters fill every square of a Large or larger creature |

Example, with the column letters on top and the row numbers on the left:

```text
   A B C D E F G H
 1 # # # # # # # #
 2 # . . . ~ ~ . #
 3 # . 1 . ~ ~ a #
 4 + . . 2 . . . #
 5 # . = . . B B #
 6 # . . . . B B #
 7 # # # # # # # #
```

Read as: adventurer 1 at C3, adventurer 2 at D4, creature a at G3, Large creature b at F5–G6, difficult terrain at E2–F3, cover terrain at C5, a closed door at A4. Distance from adventurer 2 (D4) to creature a (G3): 3 squares (RC pp. 199–202: diagonals count 1).

**One symbol per square:** a creature's symbol wins over terrain, obscurement and zone symbols; when a creature stands in such a square, list that square under `terrain` or the zone in the encounter record.

**Altitude:** the grid shows one symbol per square, so list fliers under the map with their height, e.g. `k: 3 up` (k is 3 squares above the ground), and keep the same number in the combatant's `altitude`. The range to a flier is the higher of the horizontal count and the difference in height (`02` §3, Movement in Three Dimensions, DMG p. 45). The same count decides adjacency and reach: a Medium creature on the ground can't reach a flier 2 squares up, but a monster with reach 2 can reach it from there. A burst extends N squares in every direction, up and down too (`02` §5, Areas of Effect), so a burst centered in the air can catch a flier and miss the creatures on the ground below it.

**Map edges:** draw only the squares that matter, but a creature can move past the drawn edge if the area continues there; add rows or columns to the map when it does. An edge is a wall only if the map shows `#`.
