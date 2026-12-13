# Rules Brief 03: Initiative, Rounds, and Actions on a Turn

Status: **approved 2026-12-13**. The user decided §4 D1 and D2 (D1 replaces the printed tie rule) and accepted D3–D6 as proposed.

Scope: starting an encounter (surprise round, initiative), the order of turns and rounds, the actions a creature has on its turn (standard, move, minor, free, substitutions), triggered-action limits (immediate once per round, opportunity once per turn), action points, delay, the timing side of readying an action, power usage tracking (at-will, encounter, daily, recharge) with the monster recharge roll, and two position-free standard actions: second wind and total defense. It plugs in the start-of-turn and end-of-turn steps built in Brief 02.

Out of scope, for later briefs: anything that needs the grid (walk, shift, run, charge, crawl, squeeze, stand up's shift, opportunity attack triggers, bull rush, grab and escape, aid attack and aid defense adjacency), detecting surprise with Stealth and Perception (skills), what each power does (powers brief), matching triggers to events (comes with powers and the grid; this brief only enforces how often triggered actions can be taken), monster AI and tactics, monsters with several initiative entries (solos), rests and milestones outside combat.

## 1. Corpus files consulted

| File | Section | Used for |
|---|---|---|
| `00_SYSTEM_INDEX.md` | §1, §2 Precedence | Routing; RC over PHB |
| `02_combat_and_conditions.md` | §1 The Combat Sequence; Surprise; Initiative (RC pp. 188–193) | Encounter steps, rounds, surprise round, initiative and ties |
| `02_combat_and_conditions.md` | §1 Monster Initiative; When Is an Encounter Over? (DMG pp. 38, 41) | Group initiative for monsters; ending an encounter |
| `02_combat_and_conditions.md` | §2 Action Types; The Structure of a Turn (RC pp. 194–199) | Action types, triggered actions, substitutions, turn phases |
| `02_combat_and_conditions.md` | §5 Usage Types (RC pp. 90–91) | At-will, encounter, recharge, daily |
| `02_combat_and_conditions.md` | §8 Conditions | Dazed, stunned, surprised, dominated and unconscious limits (already in `ConditionSet`) |
| `02_combat_and_conditions.md` | §9 Actions in Combat; Action Points; Crawl, Delay, Drop Prone; Ready an Action; Run, Second Wind, Shift; Stand Up, Total Defense (RC pp. 235–252) | Action list, action points, delay, ready, second wind, total defense |
| `03_math_and_design_chassis.md` | §5 Monster Design, power usage (MV pp. 8–9) | Recharge roll at the start of the monster's turn |
| `10_runtime/01_gm_procedure.md` | Starting the Encounter step 6; Each Turn steps 1–5; §9 R2 | Order within turn phases; simultaneous triggers |

## 2. Rules extracted

### 2.1 The combat sequence
(`02` §1, RC pp. 188–193)
1. Determine surprise. 2. Establish positions. 3. Roll initiative (once per combat). 4. Surprise round, if any. 5. Take turns in initiative order. 6. Next round, from the highest initiative. 7. End when one side stops fighting.
- A **round** is about 6 seconds, in which every combatant takes a turn.
- **Once per round** effects can't be used again until the start of your next turn. **Once per turn** effects can be used once in each turn of the round, not only your own.

### 2.2 Initiative
- d20 + initiative modifier (adventurers: one-half level + Dexterity modifier + other modifiers; monsters: their stat block) + bonuses and penalties. (`02` §1; `04/00` Filling in the Numbers)
- Highest acts first. The order persists unless changed by delaying or readying.
- **Ties:** higher modifier first, then roll or flip.
- The DM rolls **once for each kind of monster**. Individual monsters can still delay and ready, so monsters of one kind may split up. Monsters can coordinate within their shared turn without changing their place in the order. (`02` §1 Monster Initiative, DMG p. 38)

### 2.3 Surprise round
(`02` §1 Surprise, RC p. 191)
- Unaware (surprised) creatures can't act: no actions at all, not even free; they grant combat advantage and can't flank. The surprised condition ends with the surprise round.
- Every other creature gets **one** standard, move or minor action plus free actions on its turn, **can't spend an action point**, and can take immediate and opportunity actions outside its turn.

### 2.4 The structure of a turn
(`02` §2, RC pp. 197–199; order within phases from `10_runtime/01` Each Turn)
- **Start of turn** (always happens; no actions): the immediate action becomes available again; "start of next turn" effects end; ongoing damage; regeneration; monster recharge rolls. (Brief 02 covers ongoing damage, regeneration and effect expiry.)
- **Actions:** one standard, one move, one minor, any free actions, in any order; any can be skipped; an action point can be spent for an extra action.
- **Substitutions:** a move or minor action can replace a standard action; a minor can replace a move. The legal sets: standard + move + minor; standard + two minor; two move + minor; move + two minor; three minor.
- **End of turn** (always happens; no actions): saving throws; death save; "end of turn" effects end. (Brief 02)
- A dying creature still has a turn: no actions, but the death save at the end. (`10_runtime/01` Each Turn step 2)

### 2.5 Action types
(`02` §2, RC pp. 194–197)
- Standard, move and minor actions are normally taken only on your own turn.
- **Free actions:** any number, but only **one free-action attack power per turn** (this limit doesn't apply to free actions an enemy forces on you). The DM may limit free actions further.
- **Immediate actions** (interrupt or reaction): only on another creature's turn; **one per round** in total, available again at the start of your next turn. An interrupt resolves before its trigger finishes; a reaction resolves after it.
- **Opportunity actions:** like interrupts, but **once per turn**, on each other creature's turn.
- Other triggered effects behave like immediate reactions unless they must interrupt to work.
- Several responses to one trigger: resolve in initiative order starting with the creature whose turn it is; one creature's own responses in the order its controller picks (corpus convention R2, which settles the `[AMBIGUOUS]` note in `02` §2).

### 2.6 Conditions that limit actions
(`02` §8; already exposed by `ConditionSet` from Brief 02)
- **Dazed:** only one standard, move or minor action on its turn (free actions allowed); no immediate or opportunity actions.
- **Stunned, surprised, unconscious (and dying, helpless by unconsciousness, petrified), removed from play:** no actions.
- **Dominated:** no voluntary actions; the dominator chooses one standard, move, minor or free action for it on its turn, using only at-will powers and features.
- A creature that can take no actions takes no triggered actions either, free actions included. (`10_runtime/01` Each Turn step 4)

### 2.7 Action points
(`02` §9, RC pp. 235–236)
- Spending one is a **free action on your own turn**, never in a surprise round. It gives an extra standard, move or minor action. The point is spent whether or not the action succeeds.
- Adventurers: **once per encounter**. Monsters with several: more than once per encounter, but only once per round.
- Adventurers start with 1 and have exactly 1 after an extended rest; they gain 1 per milestone. Most monsters have none; elites and solos have 1 or more. (`01` §2 Other Creature Statistics)

### 2.8 Delay
(`02` §9 Crawl, Delay, Drop Prone, RC pp. 241–242)
- A free action taken as your turn is about to start. After any turn finishes you can step back in; that becomes your new initiative. If your original count comes round first, you lose the turn and keep your old initiative.
- Start-of-turn effects happen when you delay.
- **When you delay:** sustained effects end, and end-of-turn effects beneficial to you and your allies end.
- **After you act:** make end-of-turn saves; harmful end-of-turn effects end then.

### 2.9 Ready an action
(`02` §9, RC pp. 247–248)
- Standard action: choose a standard, move or minor action (and target) and a trigger. Taking it is an **immediate reaction**. Your initiative moves to just before the creature or event that triggered it. If it doesn't trigger, you act normally next turn.
- A readied action is the immediate action every creature has, so it uses the once-per-round immediate action. (`02` §2)

### 2.10 Power usage
(`02` §5 Usage Types, RC pp. 90–91; `03` §5, MV pp. 8–9)
- **At-will:** never expended. **Encounter:** once, regained after a short rest. **Daily:** once, regained after an extended rest.
- **Recharge (die results):** at the start of each of the monster's or trap's turns, roll 1d6; on a listed result the power is regained. It also recharges after a short rest.
- **Recharge if/when:** recharges in the stated circumstance, and after a short rest.
- A power can be used only if the creature can take the required action.

### 2.11 Second wind and total defense
(`02` §9, RC pp. 248–252)
- **Second wind:** standard action, once per encounter (again after a short or extended rest); adventurers only unless a stat block says otherwise. Spend a healing surge and gain **+2 to all defenses until the start of your next turn**.
- **Total defense:** standard action; **+2 to all defenses until the start of your next turn**.

### 2.12 Ending an encounter
(`02` §1 When Is an Encounter Over?, DMG p. 41)
- An encounter ends when the monsters are dead or have fled and the characters take a short rest. Back-to-back encounters with no rest between them are treated as a single encounter.
- "End of encounter" effects end then (Brief 02 §4 D7).

## 3. Proposed code shape (for approval, not yet written)

Pure C# in `Assets/Scripts/Core/Combat/`, with NUnit tests:
- `InitiativeTracker`: rolls initiative (one roll per monster group), breaks ties, keeps the order, and supports moving an entry (delay, ready). It tracks rounds and the surprise round.
- `ActionBudget`: per-turn record of the standard, move and minor actions used, with the substitution rules, the action point extra action, the dazed and surprise-round single-action limit, and the one free-action attack power per turn.
- `TriggeredActionLimits`: per creature, the once-per-round immediate action (reset at the start of its turn) and the once-per-turn opportunity action (reset at the start of each creature's turn).
- `ActionPoints`: the count, with the once-per-encounter limit for adventurers and the once-per-round limit for monsters.
- `PowerUsage`: tracks whether each at-will, encounter, daily and recharge power is available; recharge roll at the start of the monster's turn; refresh on short and extended rest.
- `Encounter`: holds the combatants and the tracker, and runs the turn loop: start of turn (Brief 02 steps plus immediate-action reset and recharge rolls), the action phase, end of turn, next creature, next round. It also handles delay and ready, and ends the encounter.
- `Effect` gets an optional defense modifier and a "beneficial" flag, for second wind, total defense, and the delay rule in §2.8.

## 4. Decisions on gaps and ambiguities (approved by the user, 2026-12-13)

These are project rulings. Code that relies on one cites it as `Brief 03 §4 D<n>`.

- **D1. Initiative ties (user house rule; replaces the printed "higher modifier first, then roll or flip").** On equal initiative totals, the higher Dexterity score goes first. If that is also tied, the tied sides roll a d20 each, rerolling until the tie is broken. Once the order is set, allied participants who sit consecutively in it may take their turns in whatever order they choose.
- **D2. Monster groups.** Each monster type (creatures built from the same stat block) shares one initiative roll. Each monster still takes its own full turn in that slot; since they are consecutive allies, their controller picks the order (D1).
- **D3. Dazed and action points.** The action point's extra action counts against dazed's one-action limit: a dazed creature gets one action in total.
- **D4. Beneficial effects.** Each effect's data says whether it helps or hinders its target; delay uses that flag.
- **D5. Free actions.** No limit beyond one free-action attack power per turn.
- **D6. Surprised.** The surprised condition is removed at the end of the surprise round, before round 1 starts.
