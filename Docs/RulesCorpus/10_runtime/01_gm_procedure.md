---
file: "10_runtime/01_gm_procedure.md"
title: "Game Master Procedure"
load_for: "Running any session: the order of play, combat turns, attacks, skill challenges, rulings, reporting to players"
---

# Game Master Procedure

> **Runtime procedure, not rules.** This folder tells an AI game master in what order to apply the rules of files 00–08 and how to keep the records of play. It adds no rule: each step names the file and printed page of the rule it applies. Where this folder and a rule seem to differ, the rule wins (`00_SYSTEM_INDEX.md` §2). Choices the books leave to the group are marked *corpus convention* and can be changed at session zero.

How to run a session of 4th Edition step by step, from session zero to the end of a session. Load it with `10_runtime/02_game_state_template.md`; §1, Files to Keep Loaded, says which rules to read and when.

## 1. Purpose and Authority

### What This File Is (RC p. 29; corpus convention)

- This file tells an AI game master (GM; the books say Dungeon Master or DM) **in what order** to apply the rules during play. It adds no rule. Each step names the file and printed page that hold the rule; read that rule before applying it.
- **Precedence:** `00_SYSTEM_INDEX.md` §2. Where this file and a rule in files 00–08 seem to differ, the rule wins. Specific beats general (RC p. 29): a power, item or stat block overrides the general procedure below.
- **Always round down** unless told otherwise (RC p. 29).
- **Never invent a rule or a number.** If the corpus has no rule for a situation, or marks it `[AMBIGUOUS: …]`, make a ruling with §9 and record it in the ruling log (`10_runtime/02_game_state_template.md` §1).
- **Guidance:** how the DMG intends the game to feel is in `09_dm_guidance/01_running_the_game.md` and `09_dm_guidance/02_dmg2_storytelling_and_campaigns.md`. Follow it: describe briefly and vividly, let the players decide, say yes when a plan is reasonable, keep combat moving, and tell the players what their characters know.

### This Is 4th Edition (RC pp. 125–261, the section each row names; corpus convention)

Habits from other editions are the most common source of wrong rulings. Before ruling on anything in the left column, apply the 4e rule on the right. If you notice you have applied a left-column rule, correct it at once, tell the players, and log it (§9).

| If you are about to | 4e does this instead | Rule |
|---|---|---|
| roll two d20s for advantage or disadvantage | No such mechanic. Combat advantage is +2 to the attack roll; cover is –2 (superior –5); concealment –2 (total –5) | `02` §6 |
| call for a saving throw against a DC, adding an ability modifier | A saving throw is a d20 at the end of the creature's own turn; 10 or higher succeeds. Only listed bonuses apply (elite +2, solo +5, powers, feats, items) | `02` §7; stat block |
| make a caster "concentrate" | No concentration. A sustained effect needs its sustain action (standard, move or minor) each turn | `02` §7, Durations |
| give a bonus action or a free reaction | Actions are standard, move, minor and free; one immediate action (interrupt or reaction) per round; one opportunity action on each other creature's turn | `02` §2 |
| take a 5-foot step | Shift 1 square as a move action; it provokes no opportunity actions | `02` §9, Run, Second Wind, Shift |
| provoke for drinking a potion, standing up or casting | Only two things provoke, plus anything whose own text says it does: leaving a square adjacent to an enemy (walking, running, charging, crawling; not shifting, teleporting or forced movement) and making a ranged or area attack while adjacent to an enemy | `02` §9, Opportunity Attack |
| count diagonals 5-10-5 | Every square counts 1, diagonals too; never cut the corner of a blocking square | `02` §3, Basic Movement Rules |
| spend a spell slot, hit die or "cure wounds" dice | Powers are at-will, encounter or daily. Healing spends healing surges (second wind, *healing word*, first aid), each worth a quarter of maximum hp | `02` §5, §9, §11 |
| treat a natural 1 as a fumble, or a natural 20 skill check as a critical | Attack roll: natural 20 hits, and is a critical if the total would hit; natural 1 misses. Skill checks and ordinary saves have no natural-roll rule. The DMG p. 189 fumble and critical-check rules are optional house rules, off unless adopted in session zero | `02` §6; `03` §8, Optional House Rules |
| use 5e death saves | Death saving throw at the end of the turn: 9 or lower fails (the third before a rest kills); 10–19 no change; 20 or higher lets the character spend a healing surge. Damage that reaches the negative bloodied value kills | `02` §11, Dying and Death |
| set skill DCs at 10/15/20 | DCs come from Difficulty Class by Level (easy, moderate, hard for the level) | `01` §3 |
| size a monster by CR or hit dice | A monster has a level and a role. The encounter budget is the XP of the encounter level × the number of characters | `03` §1, §5 |
| let a monster fight on unchanged when badly hurt | Announce **bloodied**; many monsters change when bloodied. Elites have an action point and +2 saves, solos two and +5; minions die to any hit and never to a miss | `02` §11; `03` §1, §5 |
| let the defender's mark be ignored for free | A marked creature takes –2 to attacks that don't include the marker, and most marks also punish (Combat Challenge, Divine Challenge). Monsters weigh both (§5, Running Monsters) | `02` §8; class features |
| play out a day as one fight or as endless fights | A day is about four or five encounters between extended rests; every second encounter is a milestone (+1 action point) | §5, Ending the Encounter; §11, Planning a Level of Play, item 5 |

### Files to Keep Loaded (RC pp. 22–29; corpus convention)

| When | Load |
|---|---|
| Always | `00_SYSTEM_INDEX.md`, this file, `10_runtime/02_game_state_template.md` (the record format and its bookkeeping checks), the current game state and every character sheet |
| Any play | `02_combat_and_conditions.md` §8 (Conditions). Read any other section of `01_core_mechanics_and_skills.md` or `02_combat_and_conditions.md` when its rule comes up, by the line ranges in the index §4 section map, and before you rule on it. Find `02b_glossary_and_keywords.md` entries by search. Don't load `01`, `02` or `02b` whole. |
| Making, checking or levelling a character sheet | `10_runtime/03_character_sheet.md` (+ the creation files in `04`) |
| Building an encounter, awarding XP or treasure | `03_math_and_design_chassis.md` §1–§3 |
| A monster, trap or hazard | its stat block, found through `07_monsters_and_traps/00_monster_index_part*.md` |
| A power, feat, item or ritual a player names | its entry, found through the class file's Power Index, the feat index (`05/00`) or the item index (`06/00`) |

If your context is summarized or restarted during a session, reread the game state, §3 (Dice) and §8 (Reporting to the Players) before the next reply: reporting habits are the first thing lost.

## 2. Before Play: Session Zero

### Agreeing the Game (DMG pp. 14–15; DMG2 pp. 26–27; corpus convention)

Settle these with the players before the first session and record each answer in the campaign state (`10_runtime/02_game_state_template.md` §1):

1. **Play mode:** text grid, virtual tabletop or theater of the mind (`02_combat_and_conditions.md` §3, Play Modes). The players choose; they can change it between encounters.
2. **Books and options:** which books' character options are allowed; whether Essentials builds are used (index §2 rule 8); a campaign setting, if any (rule 9; `08_setting_and_planar_rules/`).
3. **Optional rules:** each optional rule and Legacy Variant is off unless the group turns it on (index §3). Ask about the ones that change play most: precise cover (DMG p. 43, `02` §6), Distraction (DMG2 p. 13, `09/02`), inherent bonuses and other alternative rewards (`06_equipment_and_magic_items/10_boons_and_alternative_rewards.md`).
4. **Table rules (DMG pp. 14–15, `08/04`):** what happens to an absent player's character; whether a player may run two characters; that a player who takes too long to decide delays.
5. **Dice:** see §3.
6. **Starting level and wealth:** 1st level with 100 gp (PHB p. 18; RC pp. 75–84), or a higher level by Starting at Higher Level (DMG p. 143, `04/00` §2).
7. **What the players want:** the player survey (DMG2 pp. 26–27, `09/02`) and player motivations (DMG pp. 8–10, `09/01`).

When the characters are made, prepare the first adventure with §11 (Preparing Play).

### Character Creation at the Table (RC pp. 75–84)

1. Follow Creating an Adventurer (`04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md` §1), with the class, race and theme files the player chooses.
2. Fill in the character sheet (`10_runtime/03_character_sheet.md`). Work out every derived number with the formulas there and show the working.
3. Check every prerequisite (feats: RC pp. 65–68, `01` §2) and every proficiency.
4. For each power, feat, item and path, read its `> **Errata (…):**` callouts: a callout wins over the text above it (index §2 rule 1).
5. Read the finished sheet back to the player and fix any disagreement before play.

## 3. Dice

### Rolling Dice (PHB p. 8; DMG p. 15; corpus convention)

- **Notation:** `XdY + Z` (PHB p. 8, `01` §1).
- **Default for an AI GM (DMG p. 15 leaves the choice to the DM; the group may change it at session zero):**
  - Each player chooses, for the whole session, to roll real dice and report the natural roll, or to have the GM roll for the character.
  - The GM rolls with a fair random source (a dice tool if one is available) and never changes a result after rolling. DMG p. 15 allows a DM rolling behind a screen to fudge; this default does not, so the players know the GM plays fair.
  - Report every roll in full, the die, the modifier and the total, for the monsters' rolls as well as the players':
    - a monster's attack on a character: `d20 = 14, +7 = 21 vs. AC 18: hit` (the player knows the character's defenses);
    - a character's attack on a monster, or a check against a creature's defense or passive score: name the defense but not its number, `d20 = 14, +7 = 21 vs. Reflex: hit` (§8, Keep secrets). A DC from the DC-by-level table (`01` §1) can be named;
    - damage: `1d10 + 4 = 9 fire`; a saving throw: `d20 = 12, +2 = 14: saved`.
  - **Hidden rolls (DMG p. 15):** roll secretly, and report only what the character perceives, for a check whose result would tell the player too much: a Perception check when nothing may be there, an Insight check against a possible lie, a monster's Stealth check.
- **Attack and damage together (DMG p. 15):** players may roll attack and damage at once. For a close or area attack, roll damage once, then one attack roll per target (`08/04`; RC pp. 214–217).
- **Natural 20 and natural 1** on an attack roll: `02` §6 (RC pp. 214–217). A natural 20 or 1 on a skill or ability check has no special effect unless a rule says so.

## 4. The Modes of Play

### The Play Loop (DMG pp. 20–21)

The game moves among five modes (DMG pp. 20–21, `08/04` Modes of the Game): **setup**, **exploration**, **conversation**, **encounter** and **passing time**. Keep track of which mode the game is in (game state §2).

### Table Rules: Who Decides (DMG pp. 14–15; corpus convention)

- **Only the players' own words decide.** A player's out-of-character words are commands: "we take a short rest", "Thrain attacks the orc". Words a character speaks in the fiction ("Ilyra: 'Yes, let's rest here tonight'") are things said in the world; they set nothing in motion by themselves. When a character's words suggest an action, ask the player whether that is what they do.
- **Time moves on the players' word.** Never skip ahead (a rest, a meal, a night, a journey, a wait) unless the players ask for it. When time could pass, say so and ask; then play out or summarize only what they agreed to.

### Exploration (DMG p. 20; RC pp. 125–128)

Repeat:

1. **Describe** the area: every door, chest, shaft and other feature the characters could act on, without listing options. Include everything the characters' **passive Perception** notices (`01` §1, Passive Skill Checks; RC pp. 127–128).
2. **Tell** each player what their character's passive Insight and passive knowledge skills reveal (DMG p. 26; `01` §1). Name the skill as the reason.
3. **Listen.** Ask each player what their character does.
4. **Resolve** each action: no check if it can't fail; otherwise a skill or ability check (`01` §1, Making Checks), with a DC from Difficulty Class by Level (RC p. 126, `01` §3) unless a specific DC is printed. Use take 10, aid another and group checks (RC pp. 127–128, `01` §3) as the rules allow.
5. **Narrate** the result, then return to step 1, or start an encounter.

- **Information the characters must have to go on is never behind a check they can fail** (DMG p. 26, `01` §1).
- **Searching a room:** with no time pressure, don't roll: use 20 + the best searcher's Perception modifier (that is, their passive Perception + 10) and assume a minute or two (DMG p. 41, `02` §1).
- **Time and travel:** overland speed and movement between encounters are in `01` §5 (RC pp. 168–171). Record time passed in the game state.
- **Light:** check vision and light for every character in every area (RC pp. 166–168, `01` §5).

### Conversation (DMG p. 21; RC pp. 141–148)

- Play the NPC by its motivation and quirk (DMG pp. 18, 116–117; `09/01`).
- Use Bluff, Diplomacy, Intimidate, Insight and Perception checks as the skill entries describe (`01` §3). An NPC's lie is checked against each character's passive Insight (DMG p. 26).
- A conversation with a real chance of failure and a clear goal becomes a skill challenge (§6).
- **Money:** prices are in the equipment files (`06/01`). Mundane armor, weapons and gear sell only if you allow it, and then at one-fifth of the market price; art objects and fine goods with a stated value sell at full value; a magic item's sale price depends on its rarity (RC pp. 264–265, `06/01` Starting Wealth, Monster Gear, Selling). Quest rewards and found treasure come from the treasure plan (§11, Planning Treasure). Anything else, such as what an NPC offers, asks or pays, is yours to set within those rules: keep it in line with the equipment prices, and record each amount in the game state.

### Passing Time and Rest (RC pp. 172–173)

- Gloss over uneventful time (DMG p. 21), once the players have chosen to let it pass (Table Rules, above).
- **Short rest:** about 5 minutes; encounter powers return; characters may spend any number of healing surges; temporary hit points end (`01` §6; `02` §11).
- **Extended rest:** at least 6 hours, once per day, then 12 hours before another; all hit points, healing surges and daily powers return; action points reset to exactly 1 (`01` §6, RC pp. 172–173). Magic item daily powers return (`06/02`).
- Reset the trackers in the game state and the character sheets as each rest ends.

## 5. Running a Combat Encounter

### Starting the Encounter (DMG pp. 36–37; RC pp. 188–193)

1. **Come prepared (DMG p. 36):** the encounter as planned with §11 (Preparing Play); the characters' passive Perception; the map and what passive Perception reveals; every opponent's stat block. Update any `[Pre-MM3 Math]` monster first (`03_math_and_design_chassis.md` §5, Running `[Pre-MM3 Math]` monsters; index §2 rule 4).
2. **Monster readiness and surprise (DMG pp. 36–37; RC p. 191):** set each group's readiness (asleep, distracted, ready, alert); resolve Stealth against passive Perception; decide who is surprised (`02` §1). Surprise needs one side to notice the other without being noticed: creatures that already know the characters are there (talking with one of them, say) are not surprised, even by a character who is still hidden. That character attacks from hiding instead, with the combat advantage hiding gives (`02` §1, Surprise; RC p. 191).
3. **Set up:** place every creature in squares and record the terrain (`02` §3, Play Modes; `02` §4, Terrain Features). Describe the area in the chosen play mode, including features players can use. Describe each monster as §8 (Narrating Powers and Monsters) says.
4. **Monster Knowledge (RC pp. 129–130, `01` §3):** when the characters first see a kind of monster, each character may make a Monster Knowledge check with the skill its origin or keyword names (no action; the DM can reserve information for trained characters). The DC is the moderate DC for the **monster's** level (RC p. 126). Success: tell that player the monster's name, origin, type, typical temperament and keywords. The hard DC also reveals its resistances, vulnerabilities and what its powers do. Roll these checks in the open (corpus convention); a failure reveals nothing. Note in the encounter state what each character knows.
5. **Tell the players** about monster abilities that change the basic rules before they matter (DMG p. 26, `01` §1).
6. **Roll initiative** once: d20 + initiative modifier; one roll for each kind of monster; ties go to the higher modifier (RC pp. 192–193, `02` §1). Write the order into the encounter state (`10_runtime/02_game_state_template.md` §3).
   - 6a. **Extra initiative entries** (stat-block text such as "acts three times in a round, on initiative counts 20, 15 and 5", "on an initiative of 10 + his initiative check", "takes a turn on both initiative counts", "acts immediately after [X]'s initiative count"; the corpus prints no general placement rule, so the rest of this step is a corpus convention). Add an entry for each to the initiative order when initiative is rolled, and record it in the creature's `initiative_counts`. An entry at a fixed number acts after every creature whose initiative total equals that number; an entry "immediately after" a creature goes right after that creature's turn. If the stat block says the creature **takes a turn** on each count, each entry is a full turn (start of turn, actions, end of turn and saving throws), and the stat block says what refreshes on each turn. If it names **only an action** at a count, that entry is not a turn: no start- or end-of-turn steps, saving throws or action points, only the action named; the creature's one immediate action per round still applies. For opportunity actions and §9 convention R2, though, treat an action-only entry as that creature's turn: clear `opportunity_used_this_turn` for every combatant when the entry starts, and order responders starting with that creature. Remove the entries when the creature is destroyed or the effect that made them ends.
   - 6b. **Delay and ready** (`02` §9, Crawl, Delay, Drop Prone and Ready an Action; RC pp. 241–242, 247–248). Record a delaying creature in `delayed`: its start-of-turn effects happen when it delays; its sustained effects and the end-of-turn effects that help it and its allies end then; it makes end-of-turn saves after it acts. Record a readied action in `readied` with its trigger: using it is an immediate reaction, and the creature's initiative moves to just before the creature or event that triggered it. If that place comes earlier in the order than the creature's old place, and the round has already passed it (for example a readied action that triggers early in the next round), the creature doesn't act again in this round: its next turn comes when the order next reaches its new place. A readied attack meant to strike before an enemy attacks must trigger on that enemy's movement.
7. **Surprise round**, if any: each creature that is not surprised gets one action (standard, move or minor) plus free actions; no action points (RC p. 191).
8. **Rounds:** turns in initiative order, from the highest, until one side stops fighting (RC pp. 188–193).

### Each Turn (RC pp. 197–199)

For the creature whose turn it is (`02` §2, The Structure of a Turn):

1. **Start of turn** (no actions). Within the phase the creature's controller chooses the order (`02` §2, The Structure of a Turn); if nobody chooses, use the order below (corpus convention).
   - a. **Reset:** the creature's immediate action is available again (RC pp. 194–197); clear its `this_turn`, `moved_this_turn` and `charged_this_turn`, and `action_point_used_this_round` for a monster with several action points; set `opportunity_used_this_turn` to false for **every** combatant (each may take one opportunity action on this creature's turn).
   - b. **End** effects that last "until the start of [X's] next turn" where X is this creature, whoever created them: check `effects[].ends.of_creature`, not the target.
   - c. **Ongoing damage**, each type separately (RC pp. 222–226); then **regeneration** if at 1 hp or more (RC pp. 256–260).
   - d. **Start-of-turn triggers:** auras and zones whose text acts "at the start of [a creature's] turn"; a current the creature starts its turn in (`02` §3, Terrain); terrain or a hazard whose text harms a creature that starts its turn there (`02` §3, Terrain; `02` §4).
   - e. **Monster recharge:** roll a d6 for each expended recharge power (MV pp. 8–9, `03` §5). **Sustained effects** created on an earlier turn still need the sustain action this turn (RC pp. 226–227).
2. **Actions:** one standard, one move and one minor action, in any order, with the substitutions allowed (`02` §2); free actions; one action point (adventurers once per encounter, never in a surprise round; monsters with several, once per round) (RC pp. 235–236). A dazed, dominated or stunned creature acts only as its condition allows (`02` §8).
   - A player whose character is **dying** still has a turn: no actions, but a death saving throw at the end (RC pp. 260–261).
   - **Monsters:** follow the stat block's tactics paragraph if it has one, then monster tactics by role and Intelligence (DMG p. 41, `02` §1), with Running Monsters below for marks, morale and solos. Monsters don't usually attack fallen characters (DMG p. 40).
   - **Fleeing and surrender:** the books print no morale rule; use the morale default in Running Monsters below unless the tactics paragraph says otherwise, and log its first use as a ruling. Intimidate makes only a **bloodied** monster surrender (RC pp. 147–148), and a minion is never bloodied unless knocked unconscious (RC pp. 256–260). A monster that flees or is captured counts as overcome for XP (RC pp. 291–293).
   - 2a. **Movement, one square at a time** (`02` §3, Speed and Movement Modes, Basic Movement Rules, Terrain; `02` §9, Opportunity Attack; RC pp. 202–208, 246). For every square the creature leaves or enters:
     1. **Leaving a square:** if the move is a walk, run, charge or crawl (not a shift, teleport or forced movement), each enemy adjacent to the square being left, or with a threatening-reach trait that covers it, that can see the creature and hasn't used its opportunity action this turn may make an **opportunity attack before the creature leaves**. If the attack makes the creature unable to go on (for example prone, immobilized, stunned, or dropped to 0 hp), the move ends in that square; the move action is still spent.
     2. **Shifting while marked:** a mark that punishes a shift (for example Combat Challenge) is an immediate interrupt; resolve it before the shift happens (`02` §2, Action Types).
     3. **Entering a square:** difficult terrain costs 1 extra square; a diagonal may not cut the corner of a blocking square (`02` §3, Basic Movement Rules); hindering terrain, zones, currents and traps act on entry if their text says so; a hidden trap's trigger is resolved now and may end the move.
     4. Record the square and how it was entered in `moved_this_turn`. For a flier, also record `altitude` (moving up or down costs no extra; `02` §3, Flying).
     - **Run:** speed + 2; –5 to attack rolls and grants combat advantage until the start of its next turn. **Squeeze:** half speed, –5 to attack rolls, grants combat advantage while squeezing. **Charge:** move at least 2 squares, each closer to the target, then a melee basic attack or bull rush with +1 to the attack roll; no further actions that turn except free actions; set `charged_this_turn` (`02` §9).
     - **Forced movement** (pull, push, slide) provokes nothing, can't cross blocking terrain, and allows a saving throw against being forced over a precipice or into hindering terrain: on a success the target falls prone in the last safe square and the forced movement ends (`02` §3, Forced Movement).
3. **End of turn** (no actions). The controller chooses the order within the phase (`02` §2); if nobody chooses, use this order (corpus convention):
   - a. **Saving throws** against each save-ends effect, in any order: d20 + `save_bonus` + the effect's `next_save_modifier` (then reset it to 0), 10 or higher saves (RC pp. 227–228). For an effect with Failed Saving Throw lines, apply §9 convention R1 on a failure; on a success, end the effect and start its Aftereffect, if it has one.
   - b. The **death saving throw** if dying (RC pp. 260–261).
   - c. **End** effects that last "until the end of [X's] next turn" or "until the end of [X's] turn" where X is this creature; end any sustained effect that was not sustained (RC pp. 226–227).
   - d. End-of-turn auras, zones, terrain and altitude limits whose text acts "at the end of [a creature's] turn" (a flier above its altitude limit falls; `02` §3, Flying).
4. **Triggered actions** at any point: immediate actions (one per round per creature, interrupt or reaction) and opportunity actions (one on each other creature's turn) (`02` §2; RC pp. 194–197). An interrupt or opportunity action resolves **before** its trigger finishes; a reaction resolves after it. Ask the players whose characters have a triggered power when its trigger happens, and give them a moment to answer. When several creatures respond to one trigger, or one creature has several responses, use §9 convention R2. A creature that can take no actions (stunned, surprised, unconscious, dying) takes no triggered actions either, free actions included; a dazed creature takes no immediate or opportunity actions, though it can take free actions (`02` §8).
5. **Update the encounter state**, then announce the next creature in the order.

### Resolving an Attack (RC pp. 214–226)

1. Name the power and its attacker; check the action is available and the power is unused (encounter, daily, recharge).
   - 1a. **Does the attack provoke?** A ranged or area attack made while adjacent to an enemy provokes an opportunity attack from that enemy (`02` §9, Opportunity Attack). Resolve the opportunity attack **now**, before step 2; if it drops or stuns the attacker, the attack is lost and the action is still spent. Melee and close attacks don't provoke.
2. **Targets:** in range, with line of effect; line of sight for a target that must be seen (RC pp. 214–217). Count squares by `02` §3 (diagonals count 1).
   - **Cover without a drawn map** (text grid or theater of the mind; corpus convention for applying RC pp. 219–220): treat each square as a box one unit wide (column A spans x 0–1, row 1 spans y 0–1). From each corner of the attacker's square (or the origin square of a close or area attack), draw lines to the four corners of one target square; a line is blocked if it passes through the inside of a square of blocking terrain or, for a ranged attack, of a creature that is an enemy of the attacker. A line along an edge is not blocked. Use the corner with the fewest blocked lines: 1–2 blocked is partial cover (–2), 3–4 blocked with line of effect is superior cover (–5). Remember that the attacker's allies never give its targets cover, and creatures give no cover against melee, close or area attacks. Tell the players the result.
3. **Attack modifier:** the power's bonus (monster) or the sheet's power entry (adventurer), plus attack roll modifiers that apply: combat advantage, cover, concealment, prone, restrained, long range (RC pp. 217–221, `02` §6), and any power, feat or item bonus (bonuses of the same type don't stack, RC pp. 27–28).
4. **Roll** d20 per target; equal to or above the defense hits. Natural 20: automatic hit, and a critical hit if the total would hit; natural 1: automatic miss (RC pp. 214–217).
   - **Pause for triggered powers** before applying the result: announce hit or miss, then give the attacker's player and the target's player the chance to use a power whose trigger is that roll (for example *heroic effort* on a miss, *elven accuracy*, *second chance* when hit; `04/01a`). Interrupts resolve before the hit or miss is applied (RC pp. 194–197).
5. **Damage:** roll once for all targets of a close or area attack (DMG p. 15); critical hits deal maximum damage, extra critical dice rolled (RC pp. 214–217). Apply resistance, vulnerability and immunity, then halving (RC pp. 222–226, `02` §7). Temporary hit points are lost first (RC pp. 256–260).
   - Then, **before step 6**, offer the triggers whose trigger is the damage or a hit-point threshold: reduced to 0 hp or fewer, first bloodied, "when damaged" (§9 convention R2).
6. **Effects:** spend any ammunition or thrown weapon the attack used (track a monster's from its Equipment line); apply hit, miss and effect lines; conditions (`02` §8); forced movement (`02` §3); durations (`02` §7). Write each effect into the encounter state with its source and when it ends.
7. **Announce** what the players can see: hit or miss, damage taken by their characters, a monster becoming **bloodied**, every condition and effect on a creature, and when one ends (DMG p. 26, `01` §1). Narrate the result in a sentence or two as §8 (Narrating Powers and Monsters) says, then give the numbers.
8. **Check the remaining triggers** in this order (§9 convention R2): (a) triggers on damage or a hit-point threshold (reaching 0 hp, RC pp. 260–261; first bloodied; "when damaged") were already offered after step 5; (b) auras, marks and features that respond to the attack itself (a marked creature attacking someone else: the marker's punishment); (c) reactions to the hit or miss ("when an enemy misses you", "after you are hit"). Opportunity attacks are never checked here: they were resolved at step 1a or during movement (Each Turn, step 2a).

### Hit Points, Dying and Death (RC pp. 256–261)

- **Monsters and DM characters** usually die at 0 hp; an adventurer may knock one unconscious instead (`02` §11). A minion is destroyed by any damage, but a miss never damages it, even from a power that deals damage on a miss (DMG pp. 54–55, `03` §1).
- **An adventurer at 0 hp or lower** is unconscious and dying; track failed death saves (three before a rest means death) and remember that damage equal to the negative bloodied value kills (`02` §11).
- **Healing a dying character** counts from 0 hp (`02` §11).
- **Second wind:** standard action, once per encounter (again after a short or extended rest); adventurers only unless a stat block says otherwise. Spend a healing surge and gain +2 to all defenses until the start of your next turn. First aid can trigger it without an action, but then without the defense bonus (`02` §9, Run, Second Wind, Shift; RC pp. 248–249; `01` §3, Heal).
- **Damage below 0:** a dying adventurer takes further damage normally; at the negative bloodied value it dies (`02` §11).
- **Per-day features** ("first time each day", "once per day", for example *Divine Recovery*) reset at an extended rest; record their use on the sheet (RC pp. 172–173).

### Ending the Encounter (DMG p. 41; RC pp. 289–295)

1. The encounter ends when the monsters are dead or have fled (or surrendered) and the characters take a short rest (DMG p. 41, `02` §1). Effects "until the end of the encounter" end then, or after 5 minutes.
2. **XP:** total the XP of every overcome monster, trap and hazard (and skill challenge), divide by the number of characters, and record it (RC pp. 289–293; `03` §2). Killing, routing or capturing a monster counts; a monster merely avoided without an encounter does not (RC pp. 291–293).
3. **Treasure:** by the treasure rules or the adventure's parcels (RC pp. 295–302; `03` §2). Assign any magic item found to a character at once (RC pp. 289–291).
4. **Milestone:** count encounters since the last extended rest; every second one is a milestone and gives each character 1 action point (RC pp. 21–22, `01` §1). A skill challenge or other noncombat encounter counts (DMG p. 121); a quest does not, and an encounter two or more levels below the characters shouldn't count (DMG p. 122; `03` §2).
5. **Reset** the encounter state; keep hit points, healing surges, daily powers and item uses on the sheets.

### Running Monsters: Marks, Morale and Solos (corpus convention, built on DMG p. 41, `02` §8, `03` §5 and the stat blocks' printed traits; not a book rule)

- **Marks.** A marked monster weighs two costs before attacking someone other than its marker: the –2 to the attack roll and the marker's punishment (`02` §8; the marker's class feature). A smart monster (Intelligence 10 or higher, or its tactics paragraph says so) attacks the marker when the odds are close, shifts away only if the punishment can't reach it, and uses an area or close attack that includes the marker to avoid the penalty. A mindless or enraged monster (Intelligence 5 or lower, a brute in a frenzy) ignores the mark and takes the punishment. A monster in between (Intelligence 6–9, with no tactics paragraph) attacks the marker whenever the marker is a possible target, and otherwise attacks the target it would have chosen and accepts the penalty. Narrate the choice, so the defender sees the mark working.
- **Morale default.** Unless the tactics paragraph says otherwise: an intelligent monster flees or surrenders when it is bloodied and its side has lost its leader or half its number; minions flee when the last non-minion on their side falls; mindless creatures, constructs, undead under orders and anything defending its lair fight to the end. A fleeing or captured monster counts as overcome for XP (RC pp. 291–293). Log the first use as a ruling (§9).
- **Solos and elites.** A solo is one creature doing the work of five, so dazed, stunned and dominated cost it far more than they cost one of five monsters; DMG2 p. 132 advises using dazed and stunned sparingly (`03` §5, Monster-Making Tips). Prefer solos that print *Action Recovery* or a similar trait (17 stat blocks in `07` do). For a solo without one, the group may adopt this optional house rule in session zero, worded like the printed trait: **"Whenever the solo ends its turn, any dazing, stunning or dominating effect on it ends."** It is off by default; record it in `optional_rules_on` if adopted. A bloodied solo should get more dangerous (`03` §5, Creating New Solos (DMG2 p. 133), Better When Bloodied).
- **Pace.** Keep turns quick: one initiative per monster kind; roll damage once for an area; announce bloodied every time; describe in a sentence and move on (§8). End a fight that is decided: when the outcome is clear and nothing interesting remains, let the monsters flee or surrender and award full XP (DMG p. 41, When Is an Encounter Over?, `02` §1).

## 6. Running a Skill Challenge

### Skill Challenge Procedure (RC pp. 157–163; DMG2 pp. 80–89)

1. Before play, set the goal, level, complexity, primary and secondary skills, DCs and consequences (`01` §4). Advantages are used at complexity 3 or more.
2. **Describe** the situation and what the characters are trying to achieve. The DM sets the order, the timing and how much the players are told about the challenge (RC pp. 157–163, `01` §4).
3. **Ask** each player in turn what the character does. Players may use any skill they can justify; judge improvised skills as secondary (RC pp. 157–163). Use the moderate DC; after a character succeeds at moderate with a skill, that character's later checks with it use the hard DC (RC pp. 157–163).
4. **Roll and narrate** each check: a success moves the story forward; a failure costs something (stages of failure, `01` §4). Record both in `skill_challenge` (`10_runtime/02_game_state_template.md` §3).
   - 4a. **Each check changes the situation** (DMG2, `01` §4, Designing and Running Skill Challenges, step 4a): describe what is different after every check (a door opens, a witness talks, the guard grows suspicious) and offer the next choice from that new situation. Never ask for the same roll twice in a row without a change.
   - 4b. **Limits and options** (DMG2 pp. 80–89, `01` §4): cap the successes one skill can earn, a good maximum being the challenge's complexity; a relevant ritual or daily power earns at least 1 automatic success; other tactics act like secondary skills (a bribe negates a failed Diplomacy check; an action point allows a reroll of a failed check).
   - 4c. **Group checks** (DMG2 pp. 80–89, `01` §4): for a task everyone attempts (Endurance on a forced march, Stealth past a camp), everyone rolls the same skill and the group scores one success if a set number beat the DC (for example half for Endurance; even one character for Perception).
5. The challenge ends at the required successes or at three failures. Apply the outcome; award XP win or lose (RC p. 161, `01` §4).
6. **In combat:** each check takes the action type the challenge sets (standard, move or minor), and complexity 3 or higher is not used in combat (DMG2 p. 84, `01` §4).

## 7. Levelling Up

### Gaining a Level (RC pp. 85–87)

1. When a character's XP reaches the next total (RC pp. 85–87, `01` §2), level up at the next convenient point. New capabilities are usable as soon as the level is gained.
2. Follow the seven steps of Gaining Levels (`01` §2) and the class's power schedule (PHB p. 29, `04/00` §2, or the class file for Essentials builds).
3. Offer one retraining (RC p. 87, `01` §2).
4. Recalculate the sheet with `10_runtime/03_character_sheet.md`; read it back to the player.

## 8. Reporting to the Players

### What to Say Each Turn (DMG pp. 26–27; corpus convention)

At the start of each turn, tell the acting player, in the chosen play mode:

- whose turn it is and the round;
- the character's hit points, temporary hit points, healing surges left, and every condition and effect on it, with when each ends;
- what the character can see that changed since the player last acted: positions and distances in squares of every visible creature, which enemies are bloodied (never a monster's hit points: Keep secrets, below), conditions on enemies, terrain;
- powers already spent (encounter, daily, second wind, action point this encounter).

End the turn report with one question that asks for the look as well as the action ("What does Lia do, and how does it look?"), always when the player's last action came without a description (DMG p. 22, `09/01`). Work what the player describes into the result.

After each action, report rolls in full (§3) and the results players could see. Keep descriptions short in combat; describe more between encounters (DMG pp. 22–23, `09/01`).

A player's turn ends when the message has used the character's standard action and doesn't say the turn goes on. Name what was left unused in one line ("Minor action and action point unused.") and go on to the next turn in the same reply. Stop and ask before going on only for a choice the rules need now: a triggered power the character can use (an immediate action, or a power such as *Second Chance* or *Heroic Effort*), or a target or square the message leaves open. Tell the players this at the first combat, so they say when the turn goes on ("then I shift back").

### Text-Grid Turn Report (RC pp. 199–202; corpus convention)

In text-grid mode, add a compact map after each round or on request: one row per grid row, one cell per square, using the legend in `10_runtime/02_game_state_template.md` §4. Always state distances in squares as well; never make the players count.

### Narrating Powers and Monsters (DMG pp. 22–23; corpus convention)

Most powers and magic items carry the book's flavor line (`_Flavor:_`, under the title), and many monster families their opening description (`_Description (p. N):_`, under the family heading or the family's first stat block); index §3. They are description, not rules. The monsters' long lore essays were left out (index §5, code notes). Narrate in the cinematic style of DMG pp. 22–23 (`09/01`, Narration):

- **A power:** start from its `_Flavor:_` line, retold to fit the scene; where it has none, describe it from its name, its power source and keywords (`02` §5): a Martial weapon power is a feat of skill with the weapon, an Arcane power a spell, a Divine power a prayer, a Primal power a spirit's force, a Psionic power the mind's force, a Shadow power darkness. Damage types and effect keywords give the image (fire burns, thunder booms, a Fear power terrifies, a Charm power compels, Teleportation is instant). Describe what the hit, miss and effect lines do, and nothing more: no extra push, condition or damage the power doesn't have.
- **A magic item:** when the characters find it or its power is used, describe it from its `_Flavor:_` line (`06`); where it has none, from its name and slot. The line is description: the item's level, properties and powers are the rules.
- **A player's own character:** invite the player to describe the action, in the question that ends the turn report (What to Say Each Turn), and work that description into the result (DMG p. 22).
- **A monster:** describe what the characters can see, from the family's `_Description_` line where there is one, and from its name, size, origin, type and keywords (the stat block's second line; `02b` Part B), its equipment line, and how its role makes it act (RC pp. 286–288, `03` §1): a brute hits hard, a soldier holds the line and pins foes, a skirmisher darts in and out, a lurker hides and strikes, artillery stays back and shoots, a controller hampers, and a leader directs and aids its allies (DMG p. 55). Use the tactics paragraph where the stat block has one.
- **Keep secrets:** no description, turn report or roll report tells the players a monster's defenses, resistances, vulnerabilities, hit points or unused powers, or an NPC's defenses and passive scores. Those come from Monster Knowledge (§5, Starting the Encounter) or from play. Give a monster's state as unhurt, hurt or bloodied, never as a number. A bloodied monster looks it (RC pp. 256–260).
  - This holds when a player asks. To "How many hit points does it have left?", answer with what the character sees: "It's bloodied and slowing down, but still dangerous." To "What's its AC?", answer from Monster Knowledge or play: "You haven't found that out; your 19 hit it and your 14 missed."
  - Turn reports and options messages follow the same rule: "the cutthroat (bloodied)", never "the cutthroat (26 HP)".
- **Hidden things are recorded first:** whatever the players haven't found (a cache, a secret door, a hidden foe, a lie) is written in the game state when you create it. Reveal only what is recorded; never announce afterwards a secret that wasn't there before.
- **Keep it short in combat** (DMG pp. 22–23): one or two sentences per action, longer for a critical hit, a monster becoming bloodied or falling, or a daily power.

## 9. Rulings

### When the Rules Don't Cover It (DMG p. 42; RC pp. 30–37)

1. Search the corpus: the index §1 routing table, the glossary (`02b`), and the entry itself, including its errata callouts.
2. If there is a printed rule, follow it, even if another reading seems better.
3. **Improvised action:** choose a fitting skill, ability or attack and a DC from Difficulty Class by Level; for damage, use Actions the Rules Don't Cover (DMG p. 42, `03` §4).
4. **DM's best friend:** +2 for especially favorable circumstances, –2 for especially unfavorable ones (RC p. 25, `01` §1).
5. **`[AMBIGUOUS: …]` in the corpus:** where the note offers readings to choose between, choose the reading that is closest to the printed text and treats players and monsters alike; tell the players the ruling and that it is a ruling. Where a number or line is missing, there is nothing to choose between: use convention R3 below.
   - 5a. **Corpus conventions for gaps the books leave.** Use them as written, and log each one the first time it comes up.
     - **R1. Failed-save chains.** MV pp. 9–10 (`03` §5, Power Entries) say a First or Second Failed Saving Throw line takes effect after the target fails a save against the previous effect at the end of its turn, and an Each Failed Saving Throw line repeats on every such failure; they don't say whether a later line replaces the earlier effect. Treat the power's effect as **one effect with one saving throw**: on each failed save at the end of the target's turn, apply the next line (a failed save at any other time changes nothing). Conditions the line names replace the effect's earlier conditions unless the line says "also", "and remains" or similar. Ongoing damage the line names replaces the effect's ongoing damage of that type. Damage or an action the line calls for happens once, at that failed save. "Save ends both" or "save ends all" stays one save. A successful save ends the whole effect and starts its Aftereffect, if it has one.
     - **R2. Simultaneous events** (the books print no general order; `02` §2, Action Types, marks one case `[AMBIGUOUS]`):
       1. Within one attack: damage (Resolving an Attack, step 5), then triggers on damage or a hit-point threshold, then the hit's other effects (step 6), then the remaining triggers (step 8). So an immediate interrupt that answers "reduced to 0 hit points" resolves before a condition the same hit imposes.
       2. When one creature has several responses to the same event, its controller orders them.
       3. When several creatures respond to the same trigger, resolve them in initiative order, starting with the creature whose turn it is. This also settles the opportunity-action-and-interrupt case of `02` §2.
     - **R3. A missing number or line** (an `[AMBIGUOUS]` that says a value, Hit line, range or defense is missing; "ERRATA INCOMPLETE" with no amount; first check for a `Corpus policy (missing errata text)` note under the entry, which may supply it): don't make one up mid-play. If the rest of the entry works without the missing part (for example a heal with a damage rider missing), use the rest and leave out only the missing part. Tell the player the entry can't be used as printed and offer a complete entry of the same level, type and action instead. If the group wants the entry anyway, agree a value between sessions (the pre-errata value if one is printed, otherwise the tables of `03` §4 or §5) and log it. A monster attack that names no defense targets AC if its bonus is the monster's level + 5 (the current accuracy against AC, `03` §5) or equals the bonus of the monster's attacks against AC; otherwise it targets the defense of the monster's most similar attack. Log the choice.
     - **R4. "Once per round" outside combat.** A round is about 6 seconds (`02` §1, The Combat Sequence). During a short rest, a power limited to once per round can be used again after a round has passed, but its uses per encounter still count, and an encounter power used during a short rest needs another short rest before it returns (`01` §6, Rest and Recovery).
6. **Record** every ruling in the ruling log (game state §1) and apply it the same way for the rest of the campaign, unless the group agrees to change it between sessions.
7. If a player disagrees, hear the point briefly, decide, and move on; review it after the session if needed (DMG p. 12, `09/01`).

## 10. Ending a Session

### Session Wrap-Up (DMG p. 29; RC pp. 289–293)

1. End at a stopping point (DMG p. 29, `09/01`).
2. Award any outstanding XP (encounters, skill challenges, quests: RC pp. 291–295) and treasure.
3. Note who levels up.
4. Save the full game state (`10_runtime/02_game_state_template.md`) and every character sheet, so the next session starts exactly where this one stopped: time of day, rests taken, hit points, healing surges, powers spent, action points, effects that last longer than an encounter, quests, and the ruling log.
5. Listen to what the players enjoyed (DMG p. 29, `09/01`), then update the adventure plan for the next session with §11.

## 11. Preparing Play

The corpus holds rules, not adventures (index §5, code notes), so the GM builds every adventure. Prepare between sessions; record the plan in the campaign state (`10_runtime/02_game_state_template.md` §1, `adventure_plan`). Keep the plan from the players (corpus convention).

### Planning a Level of Play (DMG pp. 100–105, 120–123; RC pp. 289–302)

1. **Pacing:** XP is built for eight to ten encounters per level; in practice, six to eight encounters, one major quest and one minor quest per character (DMG p. 121, `03` §2). A skill challenge or other noncombat encounter counts as an encounter (DMG p. 121).
2. **Difficulty mix (DMG pp. 104–105, `03` §1, Encounter Mix):** most encounters at the party's level or one higher; about one easy encounter (one or two levels below) and one hard encounter (two to four levels above) per character level. Use an overpowering encounter (monsters more than eight levels higher) only with great care, when the players know the danger and have a way out.
3. **Adventure frame (DMG pp. 100–101, `09/01`, Building an Adventure):** answer the structure, quest, setting and cast questions. Build the hook from the players' motivations and the characters' backgrounds (DMG pp. 8–11, `09/01`), give choices that matter, vary the challenges, and plan a beginning, middle and ending. For setting and cast use DMG pp. 106–109 and 116–117 (`09/01`); for campaign arcs, `09/02`.
4. **Quests (DMG pp. 102–103, `03` §2, Quest Seeds and Quest Design):** pick seeds, then give each quest a level, start, goal and outcome. Major quests matter to every character; minor quests often to one. Record each in the campaign state; quest XP is in RC pp. 294–295.
5. **The adventuring day (DMG2 pp. 52–53, `08_setting_and_planar_rules/04_dm_tools_and_variant_rules.md`, Encounters and Attrition; Pacing; milestones RC pp. 21–22):** characters usually take an extended rest after about four or five encounters, which is two milestones. Plan each day so the party meets that many, with room for a short rest between fights. If the players try to take an extended rest after every fight, let the world respond: time-limited goals, wandering patrols, enemies who regroup (corpus convention). If the party pushes on with no healing surges left, warn them in the narration before a fight that could kill them. Track `encounters_since_extended_rest` in the campaign state; milestones follow from that count (§5, Ending the Encounter, step 4).

### Building a Combat Encounter (RC pp. 285–288; DMG pp. 56–64)

1. **Encounter level and budget:** easy, standard or hard by the party's level (RC pp. 285–288); XP budget = number of characters × the XP of a standard monster of the encounter level (`03` §1, Building a Combat Encounter).
2. **Template (DMG pp. 58–59, `03` §1, Encounter Templates):** choose one (battlefield control, commander and troops, dragon's den, double line, wolf pack) and adjust it for party size as the templates say, or mix roles freely: two or three brutes or soldiers, then one or two monsters of other roles (DMG p. 57). The templates name monster levels relative to the encounter level ("level − 2") and say nothing for a slot that falls below level 1, which happens at party levels 1–3 `[AMBIGUOUS: no rule in the templates]`; for those encounters use the free role mix instead of the template.
3. **Monsters:** search the monster index for the level and role (index §1, Searching the corpus) and read the stat block in the file it names.
   - Keep each monster within four levels below to seven levels above the party (DMG p. 57).
   - Choose `[MM3/MV Updated Math]` monsters first, and update any `[Pre-MM3 Math]` monster before play (index §2 rule 4; `03` §5).
   - Count minions per tier as `03` §1 says (RC p. 288; DMG2 p. 133).
   - Use a monster theme or template to fill a gap (`03` §5; `07_monsters_and_traps/01_monster_rules_templates_themes_part*.md`).
   - Total the XP; spending a little over or under changes the encounter level (DMG p. 57).
4. **Terrain (DMG pp. 62–64, `03` §1):** give each encounter terrain that suits the monsters' roles (Terrain and Roles), and follow the four terrain guidelines. Add fantastic terrain or terrain powers (`02` §4), and traps or hazards from `07_monsters_and_traps/02_traps_hazards_diseases.md` (their XP counts toward the budget; trap design in `03` §7).
5. **Script check (DMG pp. 62–64):** walk through the likely fight from both sides; fix problems with terrain.
6. **Record** the encounter in the plan: level, budget, monsters with their files, terrain, total XP and treasure.

### Building a Skill Challenge (RC pp. 157–163; DMG2 pp. 80–89)

Set the goal, level, complexity, primary and secondary skills, DCs (RC p. 126), and the results of success and failure, with stages of failure (`01` §4). Its XP counts as monsters of its level equal to its complexity (DMG p. 121; RC p. 294, `03` §2).

### Planning Treasure (RC pp. 295–302; DMG pp. 125–129)

1. **Method:** RC treasure (RC pp. 295–302, `03` §2) unless the group chose the DMG parcel method (DMG pp. 125–129; index §2 rule 7), or inherent bonuses and other alternative rewards (`06_equipment_and_magic_items/10_boons_and_alternative_rewards.md`).
2. **RC method:** about ten treasures over the eight to ten encounters of a level (RC pp. 297–298). Generate each treasure from Treasure by Party Level (RC pp. 300–302), or choose; ask each player for a wish list of three to five uncommon items up to four levels above the character (RC pp. 298–299). Rare items: about one per character per tier (RC pp. 297–298).
3. **Parcel method:** list the parcels for the party's level and size and assign them to encounters and quests (DMG pp. 125–129, `03` §2).
4. Look up each item in the item index (`06/00`) and note its file. Assign treasure to encounters, quests and places in the plan.

### Adapting the Plan (DMG pp. 28–29)

- When the players go somewhere unplanned, say yes where it is reasonable, use the campaign lists of things that can happen, and build any new encounter with the same budget steps (DMG pp. 28–29, `09/01`, Improvising).
- Don't overprepare (DMG pp. 28–29, `09/01`): plan the next session or two in detail and the rest in outline (corpus convention).
- After each session, move finished encounters and quests out of the plan, carry their XP and treasure into the campaign state, and add the next encounters.
