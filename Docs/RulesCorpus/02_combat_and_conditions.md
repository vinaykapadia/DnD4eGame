---
file: "02_combat_and_conditions.md"
title: "Combat and Conditions"
system: "D&D 4e"
load_for: "GM play: §8 Conditions always; other sections when their rule comes up (index §4 section map); content design"
authority: "Rules Compendium (RC) is the primary text; DMG and DMG2 add rules RC does not cover"
sources: "RC, DMG, DMG2, PHB"
---

# Combat and Conditions

**How to use this file.** Every rule block carries its source and printed page as `(BOOK p. X)`. *Rules Compendium* (RC) text is the current rule. Blocks from the DMG and DMG2 appear only where they add a rule RC does not state, and are labeled as additions or optional rules. Rules that RC replaced appear only in `> **Legacy Variant (BOOK p. X):**` callouts. Wherever a DMG or DMG2 block says "DC by level", "easy/moderate/hard DC" or points to the DMG p. 42 or DMG2 p. 65 or p. 80 tables, use the Difficulty Class by Level table (RC p. 126, in `01_core_mechanics_and_skills.md` §3); damage by level is in `03_math_and_design_chassis.md`.

**Where else to look.** Skills (including Stealth, Perception and hiding), vision and light, rest, action points, traps, disease and poison: `01_core_mechanics_and_skills.md`. Definitions of every keyword and game term: `02b_glossary_and_keywords.md`. Improvised actions and the damage for them (DMG p. 42), encounter XP with PC mounts, and terrain by monster role: `03_math_and_design_chassis.md`.

## 1. The Combat Sequence, Surprise, and Initiative

### The Combat Sequence (RC pp. 188–193)

A battle grid square (1 inch) = 5 feet. A **round** is about 6 seconds, in which every combatant takes a **turn**. **Once per round** effects can't be used again until the start of your next turn; **once per turn** effects can be used once in each turn of the round, not only your own.

1. Determine surprise. 2. Establish positions. 3. Roll initiative (once per combat). 4. Surprise round, if any. 5. Take turns in initiative order. 6. Next round, from the highest initiative. 7. End when one side stops fighting.

- Encounters are usually separated by a short rest. "Until the end of the encounter" effects don't carry across a short rest; they last about 5 minutes if no rest intervenes (including when used outside combat).

#### Surprise (RC p. 191)

- Occurs if one side notices the other without being noticed. A sneaking group usually makes a group Stealth check (or the member with the lowest modifier checks for all; a member 10 or more squares from the rest may check separately) against passive Perception.
- In the **surprise round**, unaware creatures can't act. Each other creature gets **one** standard, move, or minor action plus free actions on its turn, can't spend an action point, and can take immediate and opportunity actions outside its turn.
- **Surprised:** no actions at all (not even free); grants combat advantage; ends with the surprise round.

#### Initiative (RC pp. 192–193)

d20 + initiative modifier (adventurers: usually includes Dexterity modifier; monsters: stat block) + bonuses and penalties. Highest acts first; order persists unless changed by delaying or readying. Ties: higher modifier first, then roll or flip. The DM rolls once for each kind of monster.

### Running the Encounter (DMG pp. 36–41)

These DMG procedures add to RC pp. 188–193.

#### Combat Encounter Procedure (DMG p. 36)

1. Come prepared.
2. Determine monster readiness and surprise.
3. Set up the encounter.
4. Roll initiative.
5. Run combat.
6. Wrap things up.

**Come Prepared (DMG p. 36):** have on hand:
- the PCs' passive Perception checks `[REF: PHB Perception]`;
- a map and description of the area, including details noticed by passive Perception;
- opponents' statistics, including their passive Perception.

#### Monster Readiness (DMG p. 36)

| State | Perception Modifier | Rules |
|---|---|---|
| **Asleep** | –5 | No prepared defenses. **Surprised** when it wakes. At the start of its next turn, it becomes **ready** if obvious danger is present, or **distracted** if not. |
| **Distracted** | –2 | Occupied or daydreaming. |
| **Ready** | +0 | Has weapons with it but not necessarily in hand; generally prepared. Default state for most monsters unless the PCs are particularly sneaky. |
| **Alert** | +0 (active checks) | Has perceived a possible threat: weapons ready, in the best positions, defenses prepared (possibly including enhancing powers). Rolls **active Perception checks each round**. If no threat appears after **10 minutes**, most revert to ready. |

#### Blocked Vision and Surprise (DMG p. 37)

- **Blocked Vision (DMG p. 37):** blocked vision provides an opportunity for characters or creatures to make Stealth checks to try to become **hidden**. Simply being out of sight doesn't make a character or a creature hidden. Beyond the lowest character levels, surprise is rare without some attempt at stealth. Creatures that want to achieve surprise in heavy fog or similar conditions must make an effort to be quiet and stay out of sight, making Stealth checks.

#### Doors and Surprise (DMG p. 37)

- A dungeon door blocks sight and muffles sound. Reasonably quiet PCs can move up to the door unnoticed, listen (active Perception), and barge in ready.
- **PCs can't be surprised when they open a dungeon door prepared for a fight**, unless monsters inside are actively hiding to ambush them.
- **Do the monsters hear the PCs approach?**
  - PCs moving at normal speed without stealth: monsters behind the door hear them with a **DC 25 Perception check** (active or passive).
  - Quiet PCs make a **Stealth check with a +5 bonus** (door muffling); the result sets the monsters' Perception DC.
  - If the monsters hear them, the monsters can't be surprised.
- **Do the PCs give their presence away?** The monsters can't be surprised if the PCs:
  - set off a trap on the door;
  - trigger an alarm outside the room; or
  - need more than one attempt to break the door down.

**Listening Through a Door (DMG p. 37)**

| Perception DC* | Sounds the PCs Hear |
|---|---|
| Monsters' Stealth check + 5 | Monsters moving quietly around the room |
| 5 | Battle in progress, or agitated or dramatic conversation** |
| Easy + 5 | Normal conversation or ritual casting** |
| Easy + 5 | Doors opening or closing (and similar sounds) |
| Hard + 5 | Quiet conversation, whispers** |
| Hard + 10 | Battle preparations (weapons being drawn, and so on) |

\* Add 2 to the DC if the characters are more than 10 squares away.
\*\* If you succeed by 5 or more and know the language spoken, you understand what the creatures are saying.

"Easy" and "Hard" are the Easy and Hard DCs for the characters' level from the Difficulty Class and Damage by Level table (DMG p. 42). [REF: RC p. 126: the DC columns of the DMG p. 42 table are superseded by the Difficulty Class by Level table in `01_core_mechanics_and_skills.md` §3.]

[Sic: "Quiet conversation, whispers" is printed with a single asterisk.]

#### Monster Initiative (DMG p. 38)

- Individual monsters can **delay** and **ready** like other creatures, so monsters of one kind may split up in the order `[REF: PHB Delay, Ready an Action]`.
- Monsters can coordinate within their shared turn without changing their place in the order (e.g., two orc raiders both move into flanking positions and attack with combat advantage).

#### Running Combat (DMG p. 40–41)

- **Monsters and fallen characters (DMG p. 40):** monsters don't usually intentionally deal damage to fallen (unconscious) foes; they turn to enemies still fighting.
  - Some eating-focused monsters (usually lurkers) may drag a fallen character away. This is slow unless the monster is very strong, so allies always get a chance to rescue them.
- **Legitimate Targets (DMG p. 40):** a power effect that triggers on hitting a target, or on reducing it to 0 hit points, works only when the target is a **meaningful threat** (no hitting a sack of rats to trigger healing).
  - Power effects on "allies" are limited to a **squad-sized group**: the PC group plus perhaps one or two friendly NPCs, not hired soldiers or lantern-bearers.
- **Recharge tracking tip (DMG p. 40):** have all identical monsters use a rechargeable power in the same round. Then roll recharge for each one individually at the start of its turn.
- **Monster tactics by role (DMG p. 41):**
  - Artillery avoid melee and favor ranged attacks.
  - Skirmishers move a lot and avoid the front line.
  - Soldiers and brutes engage defenders and leaders.
  - Controllers position themselves to use their abilities.
  - Use Intelligence to decide whether a monster plans (smart) or merely reacts, e.g., attacking the last creature that hurt it or the nearest enemy.

#### Searching the Room (DMG p. 41)

- Unless the PCs are under a time constraint, assume they eventually roll a 20. Use the party's best possible Perception result: effectively **the best passive Perception + 10**.
- Assume searching takes a minute or two.

**Search the Room DCs (DMG p. 41)** (values from the Difficulty Class and Damage by Level table, DMG p. 42)

| Perception DC | What the PCs Might Find |
|---|---|
| Easy | Anything valuable in a chest full of junk |
| Moderate | A valuable item tucked away in an unlikely place |
| Moderate | A secret latch or compartment |
| Hard | An average secret door |

#### When Is an Encounter Over? (DMG p. 41)

- An encounter ends when the monsters are dead or have fled and the characters take a **short rest**. The next encounter begins when the characters engage new opponents.
- Effects lasting "**until the end of the encounter**" last about **5 minutes**.
  - They never carry over between encounters separated by a short rest.
  - Outside combat, or across multiple encounters without a short rest, they last the full 5 minutes.
- Starting a new encounter without a short rest makes it more challenging.
  - If you design back-to-back encounters with no rest between them, **treat them as a single encounter**.
  - If the characters unexpectedly press on without resting, consider scaling back the new encounter.

> **Legacy Variant (PHB pp. 266–267):** The PHB surprise round and initiative rules match RC pp. 188–193 except that RC states the surprised condition in full (no actions at all, grants combat advantage). Use RC.

## 2. Action Types and the Structure of a Turn

### Action Types (RC pp. 194–197)

| Action | Examples |
|---|---|
| Standard | Most attack powers, second wind, first aid |
| Move | Walk, run, shift |
| Minor | Draw an item, open a door or chest, pick up an item |
| Free | Speak a few sentences, drop a held item, release a grabbed creature |

- Standard, move, and minor actions are normally only on your turn.
- Free actions: any number, but only **one free-action attack power per turn** (this limit doesn't apply to free actions an enemy forces on you). The DM may limit free actions further.
- **Triggered actions** can be used only when the trigger occurs.
- **Immediate actions** (interrupt or reaction): only on another creature's turn; **one per round** total (again available at the start of your next turn). A readied action is the one every creature has.
  - **Interrupt:** resolves before the trigger finishes; if it invalidates the triggering action, that action is lost.
  - **Reaction:** resolves after the trigger is completely resolved (not necessarily the whole action containing it). It can respond to a single square of movement (after at least 1 square is moved).
- **Opportunity actions:** like interrupts, but **once per turn** (on each other creature's turn). The universal one is the opportunity attack.
- Other triggered effects behave like immediate reactions, unless they must interrupt to function (such as rerolling a missed attack).

[AMBIGUOUS: RC pp. 194–197 don't say in what order an opportunity action and an immediate interrupt resolve when both answer the same trigger (for example the same square of movement).]

### The Structure of a Turn (RC pp. 197–199)

| Phase | What happens (you choose the order within a phase) |
|---|---|
| Start of turn (always occurs; no actions) | Take ongoing damage; regenerate; "start of your next turn" effects end |
| Actions | One standard, one move, one minor, any free actions, in any order; any may be skipped; an action point can be spent for an extra action |
| End of turn (always occurs; no actions) | Make saving throws; "end of your next turn" effects end |

Other creatures may have abilities usable at the start or end of your turn.

**Substituting:** a move or minor action can replace a standard action; a minor action can replace a move action. Options: standard + move + minor; standard + two minor; two move + minor; move + two minor; three minor.

> **Legacy Variant (PHB pp. 267–269):** The PHB action types and turn structure are restated by RC pp. 194–199. Delay as a separate action is in §9 below.

## 3. Movement, Distance, Falling, Flying, and Forced Movement

### Play Modes: Text Grid, Virtual Tabletop, Theater of the Mind (DMG p. 7; PHB p. 9; corpus convention)

> **Corpus convention (adopted 2026-12-05; the rules themselves are unchanged):** The books assume a battle grid of 1-inch squares, each square 5 feet (DMG p. 7; PHB p. 9; RC pp. 188–193). The players choose how the map is shown. In every mode, every rule that counts squares (speed, reach, ranges, bursts, blasts, walls, forced movement, flanking, cover, line of sight and line of effect) works exactly as written in this section, and the game master records each creature's square in the encounter state.

- **Text grid.** Name squares by coordinates: a column letter and a row number, starting from A and 1. A Medium creature occupies one square (e.g., D4); a larger creature is named by its corner squares (e.g., a Large creature at D4–E5). Record terrain by square (difficult terrain, blocking terrain, obstacles, hazards). Count distance with the Distance rule below: diagonals count 1 square.
- **Virtual tabletop.** Token positions on a 5-foot square grid are the creatures' squares. If the tool measures distance differently from these rules (for example, alternate 5-10-5 diagonals or straight-line measurement), the rules below govern: every diagonal counts 1 square.
- **Theater of the mind.** [AMBIGUOUS: the books print no rules for play without a grid; DMG p. 7 lists a battle grid among the things needed to play.] The game master still places each creature in squares, tells the players the square distances that matter ("the ogre is 3 squares away, behind the table"), and resolves ranges, areas and forced movement by squares, so results match grid play. Players can ask for any distance at any time.

### Movement, Distance, and Terrain (RC pp. 199–213)

#### Size, Space, Reach, Distance (RC pp. 199–202)

| Size | Space | Reach |
|---|---|---|
| Tiny | ½ × ½ | 0 |
| Small | 1 × 1 | 1 |
| Medium | 1 × 1 | 1 |
| Large | 2 × 2 | 1 or 2 |
| Huge | 3 × 3 | 2 or 3 |
| Gargantuan | 4 × 4 or larger | 3 or 4 |

- Four Tiny creatures fit in a square; reach 0 limits Tiny creatures to attacking within their own space. Small creatures have weapon restrictions. Reach depends on body shape (Large ogre 2, Large horse 1).
- There is no facing.
- **Adjacent:** squares touching by side or corner (or the same square).
- **Distance:** count from an adjacent square to the target square by the shortest path, going around blocking terrain; diagonals count 1. For "nearest" ties, the creature's player chooses.
- **Terms:** *filling* a square makes it blocking terrain (creatures don't fill their squares). *Forced movement* is only pull, push, and slide. *Willing movement* is movement of your own free will. *Move* covers any change of square, including shifting, teleporting, and being pushed.

#### Speed and Movement Modes (RC pp. 202–204)

Speed comes from race plus modifiers (monsters: stat block); heavy armor can reduce it.

| Default move action | Effect |
|---|---|
| Walk | Move up to your speed |
| Shift | Move 1 square (some powers more); no opportunity actions |
| Run | Move speed + up to 2; grant combat advantage and take –5 to attack rolls until the start of your next turn |
| Crawl (prone only) | Move up to half speed while prone |
| Stand Up (prone only) | End prone |

- With a special movement mode you can walk, run, charge, shift, and so on using that mode.
- **Burrow:** loose earth at that speed, solid stone at half; no shifting or charging.
- **Climb speed:** no Athletics checks, ignore difficult terrain while climbing, no combat advantage granted for climbing.
- **Fly speed:** see Flying. **Swim speed:** no Athletics checks to swim.
- **Combining modes:** the move's total is the highest speed used (not the sum), and each mode's segment can't exceed that mode's speed.

#### Basic Movement Rules (RC pp. 204–205)

- Diagonals cost the same, but you can't cross the corner of an obstacle that fills its square (creatures don't).
- You need enough movement to fully enter a square.
- **Allies:** you can move through their spaces; end there only if the ally is prone.
- **Enemies:** you can't enter unless it is helpless or two size categories larger or smaller than you; end there only if it is helpless.
- **Tiny creatures** can enter and end in a larger creature's space.
- A prone creature sharing a space can crawl or stand to leave.
- **Double move:** take the same move action twice in a row on your turn (using the standard action for the second). Add the speeds and move with the total; the first action may end in an ally's space.

#### Terrain (RC pp. 205–208)

- **3D distance:** use the larger of horizontal squares and elevation difference.
- **Blocking terrain:** can't be entered; blocks diagonal movement across its corners; blocks line of effect, and line of sight unless transparent; can give cover.
- **Difficult terrain:** +1 square of movement per square (or to cross such an edge). You can't normally shift into it (a 2-square shift can). A large creature entering mixed squares pays for the most difficult one newly entered.
- **Hindering terrain:** harmful (pits, lava, deep water, runes). Make a saving throw to avoid being forced into it. It usually deals damage or imposes a condition.
- **Currents:** entering or starting a turn in one slides you its distance and direction. Spend movement to reduce the slide (even to 0). Ignore other currents you're slid through; starting in overlapping currents, the strongest applies (you choose among equals).

| Movement trait | Effect |
|---|---|
| Clumsy | –4 to attack rolls and all defenses while using the noted mode (or on the ground) |
| Earth walk | Ignore difficult terrain of rubble, uneven stone, earthen construction |
| Forest walk | Ignore difficult terrain of trees, underbrush, forest growth |
| Ice walk | Ignore difficult terrain that is icy or snowy |
| Swamp walk | Ignore difficult terrain of mud or shallow water |
| Phasing | Ignore difficult terrain; can enter blocking terrain, obstacles, and enemy spaces; normal rules for ending the move |
| Spider climb | Use climb speed across overhanging horizontal surfaces (such as ceilings) without Athletics checks |
| Tunneling | Burrowing leaves tunnels; you and smaller creatures use them at full speed, same-size creatures must squeeze, larger can't pass |

#### Falling (RC p. 209)

- 1d10 damage per 10 feet fallen (max 50d10); land **prone** unless you take no damage.
- Fast alternative above 50 feet: 25 damage per 50 feet + 1d10 per extra 10 feet.
- Large or larger creatures partly over a drop don't fall; on their turn they must move to a space at least their size or squeeze.
- Trained Acrobatics can reduce damage. Falling past enemies provokes no opportunity actions.
- **High-altitude falls:** fall 500 feet on the first turn; if still falling at the start of your turn you act normally, then fall another 500 feet at its end unless an action stops you.
- **Flying creatures:** subtract fly speed × 5 feet from the fall distance; 0 or less means no damage. In a high-altitude fall, one DC 30 Athletics check (immediate reaction; bonus equal to fly speed) halts it after 100 feet.

#### Flying (RC pp. 210–211)

- Use walk, run, or charge with fly speed; shifting and other move actions work. Moving up or down costs no extra.
- Knocked **prone** (including unconsciousness) = fall; not actually prone until landing and taking damage.
- No action is needed to stay aloft, but a **stunned** flyer falls unless it can **hover**.
- Can land on any surface that can be held or rested on. Ground terrain doesn't affect flyers unless tall enough.
- **Altitude limit N:** falls at the end of its turn if flying higher than N squares.
- **Aerial terrain:** clouds give concealment; towers and the like give cover; strong winds act as currents; debris or swirling winds can be difficult terrain.

#### Forced Movement (RC pp. 211–213)

| Kind | Rule |
|---|---|
| Pull | Each square must bring the target closer |
| Push | Each square must move it farther away |
| Slide | Any direction. Swapping places: slide the target into your space, then shift to include a square it left |

- Distance is a maximum (can be 0); a specified destination is all or nothing.
- Needs line of effect to destination squares; can't pass through blocking terrain; ignores difficult terrain and the target's speed; destination must be unoccupied and big enough; provokes no opportunity actions.
- Forced over a precipice or into hindering terrain: saving throw; success = fall **prone** in the last safe square. The forced movement then ends.
- Normally two-dimensional; three-dimensional if the target flies, is in water, or is on an incline.
- **Immobilized** doesn't prevent it; **restrained** does.

#### Teleportation (RC pp. 213–214)

- Instantaneous; ignores intervening creatures, objects, and terrain. Destination must be unoccupied and big enough.
- The user needs line of sight to the destination; no line of effect is needed. No opportunity actions. A prone creature arrives prone.
- Arriving where you'd fall or in hindering terrain: saving throw to negate it.
- Immobilized or restrained creatures can teleport; teleporting away from a restraint or grasp in a specific place ends the condition, otherwise it persists.
- Teleportation isn't forced movement.

> **Legacy Variant (PHB pp. 284–285):** PHB falling damage had no maximum; RC p. 209 caps it at 50d10. The DMG flight rules (DMG pp. 47–48) as first printed had a separate fly action, a 2-square minimum move, "crashing", and no opportunity attacks while flying; the 08/2012 Rules Update and RC pp. 210–211 (above) replace them.

### Additional Movement Rules (DMG pp. 44–49)

These DMG rules (as amended by the 08/2012 Rules Update) add detail RC pp. 199–214 does not state.

#### Movement in Three Dimensions (DMG p. 45)

- Define an arbitrary elevation as "ground" level. Mark each creature's squares above or below it with a die (one color for above, another for below).
- **Range between elevations:** count the horizontal distance in squares as if both creatures were at the same elevation, then count the elevation difference. **Use the higher of the two numbers.**

#### Forced Movement and Terrain (DMG p. 44)

`[REF: PHB Pull, Push, and Slide, PHB p. 285]`

- **Difficult terrain:** doesn't hinder forced movement.
- **Blocking terrain (DMG p. 61):** forced movement can't move a creature through it. Every square of the path must be one the creature could normally occupy.
- **Challenging terrain (DMG p. 61):** the DM can require the target to make a check as if moving voluntarily across the terrain, with the same consequence for failure.
  - Example: Acrobatics or fall prone when pushed across slick ice.
  - Terrain can also hinder forced movement, e.g., thick mud reduces the push distance by 1 square.
- **Hindering terrain (DMG p. 61):** forced movement can force targets into hindering terrain (pits, precipices, fire).
  - The target makes a **saving throw immediately before entering the unsafe square**. On a success, it falls **prone** at the edge instead of entering.
  - If the power lets its user follow the target into the square the target left, the user **can't enter the square where the target fell prone**.
  - A Large or larger creature pushed over an edge doesn't fall until its **entire space** is over the edge. On its next turn, it must either move to a space it can occupy or use a **move action** to squeeze into the smaller space at the edge.
  - **Optional:** the DM can let a power that pushes more than 1 square carry the target completely over hindering terrain. This is recommended only where the power plausibly lifts the target, especially if the target ends prone.

#### Precipitous Terrain (DMG p. 44)

- **Painful fall:** deals significant damage, but shouldn't kill a character who isn't bloodied.
- **Perilous fall:** might kill a bloodied character, and could bloody one at full health.
- **Deadly fall:** could kill a fragile character, probably bloodies any character, and threatens significant harm even to the toughest PC.
- Example: an 80-foot fall (8d10 damage) is lethal to 1st-level characters.

**Fall Severity by Character Level (DMG p. 44)**

| Level | Painful | Perilous | Deadly |
|---|---|---|---|
| 1st–5th | 20 ft. | 30 ft. | 40 ft. |
| 6th–10th | 30 ft. | 50 ft. | 70 ft. |
| 11th–15th | 40 ft. | 70 ft. | 110 ft. |
| 16th–20th | 60 ft. | 90 ft. | 140 ft. |
| 21st–25th | 80 ft. | 110 ft. | 170 ft. |
| 26th–30th | 90 ft. | 130 ft. | 200 ft. |

#### Overland Flight (DMG p. 48)

- **Overland flight:** for creatures that fly to travel but fight on the ground.
  - While flying, it loses its minor, immediate, and standard actions and can use its move action only to fly.
  - The listed number is the squares moved per move action.
  - If it takes actions to do anything else, it falls. *(Errata: the update replaces "crash" with "fall" throughout the flight rules, DMG p. 47–48.)*

#### Using a Reference Point (DMG p. 48–49)

- For a moving vehicle (e.g., an airship), keep the vehicle stationary on the grid.
- On its initiative count, reposition all creatures around it by the opposite of its movement. If the ship moves 10 squares east, move the fliers 10 squares west.

## 4. Terrain Features

### Terrain Features (RC pp. 303–307)

#### Constructed Terrain (RC pp. 303–305)

| Feature | Rules |
|---|---|
| Arrow slits | Superior cover; the one firing through determines a target's cover as if standing just outside the slit |
| Catwalks | Narrow: difficult terrain; exceptionally narrow may need Acrobatics |
| Doors | Minor action to open; standard and a Strength check if stuck. A window gives superior cover against return fire. Locked doors: Thievery |
| Furniture | 1 extra square to move onto a table or chair, none to move off; crawling under a table gives cover |
| Ladders | No Athletics check normally; each square costs 1 extra |
| Ledges and platforms | Below waist height: difficult terrain; higher needs Athletics to jump or climb |
| Murder holes | As arrow slits, in the ceiling |
| Pools | Waist-deep or shallower: difficult terrain; deeper needs Athletics without a swim speed |
| Portcullises | Partial cover; Strength check to lift or pull open |
| Secret doors and trapdoors | Perception (usually hard DC) to spot an average one |
| Stairs | Difficult terrain unless broad or gently sloped |
| Statues and pillars | Filling 1 square or more: blocking terrain; smaller: difficult. Normally provide cover |
| Streets | Normal terrain; poorly kept ones can be difficult |
| Tapestries and curtains | 1 square of movement to pass through; normally block line of sight |
| Walls | Athletics to climb without a climb speed |
| Windows | Minor action to open; moving through one large enough costs 1 extra square |

#### Natural Terrain (RC p. 305)

| Feature | Rules |
|---|---|
| Foliage, leaves, vines | Concealment if they interfere with sight; thick growth may be difficult terrain |
| Hills | Slope is difficult terrain; shallow slopes normal |
| Ice | Slick patch: difficult terrain; very slippery may need Acrobatics |
| Lakes and ponds | As pools |
| Sand and dirt | Soft: difficult terrain; hard-packed: normal |
| Swamp | Difficult terrain |
| Trees | Trunk filling 1 square or more: blocking; smaller: difficult. Normally provide cover |
| Undergrowth | Difficult terrain |

#### Fantastic Terrain (RC pp. 305–307)

**Per tier:** multiply "per tier" values by 1 (heroic), 2 (paragon), or 3 (epic). For checks the DM usually picks the easy DC for the creature's level (DC by Level table).

| Terrain | Effect |
|---|---|
| Blood rock | A creature on it can score a critical hit on a natural 19–20 |
| Bolt stone | Entering: 5 lightning damage per tier. DM rolls d20: 10+ the stone goes inert; otherwise all adjacent unoccupied squares become bolt stone |
| Cave slime | Entering: Acrobatics check or fall prone |
| Defiled ground | Undead get +1 to recharge rolls. An undead dropped to 0 hp here: DM rolls d20, 10+ it revives with 1 hp at the start of its next turn. No revival if radiant damage dropped it |
| Fey circle | Minor action while on it: teleport 5 squares |
| Mirror crystal | A creature on it sees all mirror crystal squares within 20 and can use ranged attack powers against targets on or adjacent to them, at a distance of 1 |
| Spiderwebs (giant) | Difficult, lightly obscured. Entering: Athletics or Acrobatics check; failure = immobilized until a successful escape (usually moderate DC) |

**Illusions**
- A creature that realizes an illusion ignores it; otherwise it reacts as if real.
- Passive Perception (objects, terrain) or passive Insight (creatures) to notice something is off; once suspicious, a minor action Insight check to disbelieve.
- Illusions deal no actual damage unless noted.
- **Illusory wall:** blocks line of sight but not movement; some are transparent from one side.

> **Legacy Variant (DMG pp. 64–66):** The DMG's Dungeon Dressing, Outdoor Terrain and Constructed Terrain lists are restated by RC pp. 303–305 (above); RC's versions are current (for example ladders cost 1 extra square per square rather than half speed, and a portcullis gives partial cover). The DMG's door, portcullis and wall DCs are in the Legacy Variant callout in `01_core_mechanics_and_skills.md` §5.

### Terrain Categories and Obscured Terrain (DMG pp. 60–62)

| Type | Rule |
|---|---|
| **Difficult Terrain** | Costs **1 extra square of movement** to enter a square. |
| **Blocking Terrain** | Prevents movement, blocks line of sight and line of effect, and provides cover. |
| **Challenging Terrain** | Requires a skill check or ability check to cross successfully. |
| **Hindering Terrain** | Prevents movement or damages creatures that enter it. |
| **Obscured Terrain** | Provides concealment and blocks line of sight if a target is far enough away; no effect on movement. |
| **Cover Terrain** | Provides cover (DMG p. 43), making ranged attacks more difficult. |

- **Difficult terrain (DMG p. 60–61):** doesn't block line of sight. It prevents shifting [REF: PHB Shift → `02b_glossary_and_keywords.md`], so avoid it where you expect melee. Examples: rubble, uneven ground, shallow water, fallen trees, a steep slope.
- **Blocking terrain (DMG p. 61):** characters might climb over it with Athletics. Examples: walls, doors, impassable rubble.
- **Challenging terrain (DMG p. 61):** failing the check causes something bad. A successful check lets a character move at his speed across it. Some challenging terrain is also difficult terrain.
  - Failure examples: climbing characters might fall; characters in mud pay 1 extra square to enter the square; characters on ice **fall prone in the first square of ice they enter**.
  - With a high DC or cautious characters, it can be treated as hindering terrain instead.
  - Examples: ice, deep water, deep mud, a thin beam across a chasm.
- **Hindering terrain (DMG p. 61):** prevents or severely punishes movement, or damages creatures that enter it, but allows line of sight. Examples: pits, deep water, lava, fire.
- **Cover terrain (DMG p. 62):** examples: low walls, piles of rubble.

**Skill check DCs:** use the Difficulty Class by Level table (RC p. 126). The DMG p. 61 table was replaced by it.

#### Obscured Terrain (DMG p. 61–62)

`[REF: PHB Chapter 9 Concealment]` These rules expand on the PHB.

- **Lightly obscured:** squares of dim light, foliage, fog, smoke, heavy falling snow, or rain.
  - **Concealment:** a target in a lightly obscured space has **concealment**.
- **Heavily obscured:** squares of heavy foliage, heavy fog, or heavy smoke.
  - **Concealment:** a target in a heavily obscured space but **adjacent to you** has **concealment**.
  - **Total concealment:** a target in a heavily obscured space and **not adjacent to you** has **total concealment**.
- **Totally obscured:** squares of darkness.
  - **Total concealment:** a target in a totally obscured space has **total concealment**.

- Examples: fog, mist, zones of magical darkness.

#### Improvised Terrain Effects (DMG p. 65)

- **Find a match:** use the closest sample terrain's rules.
- **Charge extra movement:** increase the squares of movement needed by 1, 2, or 3.
- **Skill and ability checks:** if a character could fail to enter a space, ask for a check (Athletics for leaping or climbing, Acrobatics for finesse), with a DC from the table on DMG p. 42.

### Fantastic Terrain from the DMG and DMG2

Rows that repeat RC pp. 305–307 (above) are omitted; use RC for blood rock, bolt stone, cave slime, defiled ground, fey circle, illusions, illusory walls, mirror crystal and spiderwebs.

#### Sample Fantastic Terrain (DMG pp. 67–69)

**Per tier:** multiply the per-tier value by 1 at heroic tier, 2 at paragon, and 3 at epic (e.g., +1 per tier = +1/+2/+3).

| Terrain | Rules |
|---|---|
| **Choke Frost** (DMG p. 67) | Each time a creature enters a square, it takes a **–1 penalty to speed**. A creature can negate this penalty as a **move action**. Creatures with the cold keyword are **immune**. |
| **Cloudspore** (DMG p. 67) | Normal terrain. When a creature enters the square, the spores create a cloud that gives **concealment** `[REF: PHB p. 281]` for **5 minutes**. The square can't discharge again for **24 hours**. |
| **Ember Moss** (DMG p. 67–68) | A character in its square takes an **extra 5 damage from all fire attacks** and a **–4 penalty to saving throws to end ongoing fire damage**. |
| **Font of Power** (DMG p. 68) | Pick one power keyword (e.g., fire, charm, arcane). Attacks with that keyword gain a **+5 bonus per tier to damage**. |
| **Grab Grass** (DMG p. 68) | A creature that falls prone in a square must make a **Strength check** to stand up (DC by level, DMG p. 42). |
| **Grasping Slime** (DMG p. 68) | Difficult terrain. An **Athletics** check is needed to pass through (DC by level, DMG p. 42). On a failure, the creature enters the slime but its **move ends immediately**. |
| **Loadstone** (DMG p. 68) | Difficult terrain. Ranged attacks that trace line of sight through it take a **–2 penalty to attack rolls**. |
| **Pillar of Life** (DMG p. 68) | A creature that begins its turn adjacent to it regains **5 hit points per tier**. |
| **Sacred Circle** (DMG p. 68) | Dedicated to a deity. A creature sharing that deity's alignment gains a **+2 bonus to attack rolls** while standing in it. Typically fills **3 × 3 squares**. |
| **Slides** (DMG p. 68) | Difficult terrain. A character entering a slide square must make an **Acrobatics** check (DC by level, DMG p. 42). On a failure, it immediately moves to the end of the slide, **falls prone**, and its move ends. |
| **Teleporters** (DMG p. 69) | A creature entering the teleporter's space immediately moves to its destination square. If the destination is another teleporter (two-way travel), the creature moves adjacent to it. |
| **Whirlwind** (DMG p. 69) | A **slide** effect: an entering creature moves a distance and direction set by the whirlwind's strength. It can spend squares of movement to reduce the slide. Only one whirlwind square affects a creature at a time; further whirlwind squares it is slid into have no effect. A whirlwind can move creatures upward. A non-flying creature that ends its turn aloft outside a whirlwind square falls (see "Flying," DMG p. 47). |

#### More Fantastic Terrain (DMG2 pp. 58-62)

Supplements the terrain of [REF: Fantastic Terrain, DMG pp. 64-69 → `02_combat_and_conditions.md`, "Fantastic Terrain"].

- Players should be aware that obvious terrain squares aren't normal and get a chance to identify them by interacting with them or watching their effects. When a monster uses terrain, describe how it affected the action.
- Without such clues, a character can make a **Dungeoneering**, **Nature**, or **Arcana** check (chosen by environment or terrain) against the **hard DC** for their level (see Difficulty Class and Damage by Level). Success gives a general idea of the effects and how to avoid them.
- **Per tier:** multiply the value by 1 (heroic), 2 (paragon), or 3 (epic).

| Terrain | Effect | Usage |
|---|---|---|
| **Blast Cloud** (DMG2 p. 58) | Squares are lightly obscured. When a blast or a burst created by a fire, force, lightning, psychic, or thunder power includes a square that is adjacent to one or more squares of blast cloud, the size of the blast or burst increases by 1. *(Text as amended by the 08/2012 Rules Update.)* | Pushes combatants farther apart; pair with monsters or PCs that benefit from larger areas. |
| **Blood Midge Cloud** (DMG2 p. 58) | Squares are lightly obscured and difficult terrain. If no creature is in the cloud when a creature starts its turn within 3 squares of it, the cloud moves 5 squares and tries to cover as many living creatures as possible. An area or close attack including cloud squares destroys the cloud in those squares; pieces split apart by an attack act as separate terrain features. | Mobile concealment, good for ranged attackers inside it. |
| **Creeping Ice** (DMG2 pp. 58-59) | A creature that starts and ends its turn in any creeping ice square takes 5 cold damage per tier. (The ice crawls toward heat.) | Forces movement, especially from ranged positions. |
| **Dimensional Turbulence** (DMG2 p. 59) | A creature that teleports into a square slides 1d4 squares in a random direction after teleporting. | Mostly paragon and epic tiers. |
| **Doomlight Crystal** (DMG2 p. 59) | Emits dim light in a 3-square radius. If a character in a square with a crystal is hit by a close or area attack, the crystal is destroyed and explodes, dealing 5 damage per tier to the character in its square. | Strengthens area and close attacks; as sole light source, darkness grows as they break. |
| **Eldritch Influx** (DMG2 p. 59) | Standard action by a character in the square: recharge an expended magic item power. This grants no extra daily item power uses between milestones. *(The magic item daily power limit no longer applies, Rules Update 08/2012: `06_equipment_and_magic_items/02_magic_item_rules.md`.)* The influx is then depleted for 24 hours. | Draws PCs forward; paragon characters or the first encounter after a milestone. |
| **Elemental Windchurn** (DMG2 p. 59) | Difficult terrain for flying creatures; a creature that ends its turn aloft in it slides 1d6 squares in a random direction. | Grounds fliers (heroic); chaotic aerial duels (higher tiers). |
| **Energy Node** (DMG2 pp. 59-60) | A creature that starts its turn in the square can spend a minor action while there to regain one encounter or recharge power. The node is then depleted for 24 hours. | Long running battles and solo fights; place several around the perimeter or in hard-to-reach places. |
| **Grasping Bog** (DMG2 p. 60) | Difficult terrain. A creature that falls prone in it is restrained (save ends). | Pair with monsters that knock prone. |
| **Healing Ground** (DMG2 p. 60) | A creature in it that spends a healing surge regains an additional 2 hp per tier. Also difficult terrain. | Attractive terrain, if the PCs can recognize it. |
| **Infernal Fumes** (DMG2 p. 60) | Squares are lightly obscured. Fumes can move up to 4 squares each round. A creature that ends its turn in them takes 5 fire and poison damage per tier and is dazed until the end of its next turn. | Chases combatants around; challenges both sides. |
| **Jade Flame** (DMG2 p. 60) | A creature that enters a square or starts its turn adjacent to one takes ongoing 5 radiant damage per tier (save ends); until it saves, it has resist 10 fire per tier. | Trade radiant damage for protection from lava or fire hazards. |
| **Martyr's Monument** (DMG2 p. 60) | All creatures within 5 squares gain +2 to saving throws. An adjacent creature can touch it as a minor action to make a saving throw; each time, roll a d20: on 5 or lower the monument loses all magic for 24 hours. | Use with save-ends effects; forced movement drives foes away. |
| **Necrotic Ground** (DMG2 pp. 60-61) | A creature that spends a healing surge in the area regains only half the normal hit points (other effects, such as extra hit points regained or second wind's defense bonus, are unaffected). | Put it on a strong position to force a choice. |
| **Needle Hedge** (DMG2 p. 61) | Difficult terrain; grants cover to a creature within or behind it. A creature that moves through more than 1 square of it during one move action or instance of forced movement takes 5 damage per tier. | Pair with forced movement, elves, or forest walkers. |
| **Phase Mist** (DMG2 p. 61) | Lightly obscured. A creature that starts its turn in it gains phasing until the end of the turn. | Split parties, sealed chambers, phasing ambushers. |
| **Quick Sear** (DMG2 p. 61) | A single-square puddle. A creature that starts its turn in or adjacent to it takes 5 acid damage per tier. If its square is in the area of a close or area attack, it moves 1d6 squares in a random direction. | Adds randomness to static fights. |
| **Rage Stone** (DMG2 p. 61) | A creature that starts its turn on it must make a melee attack on that turn or take 5 psychic damage per tier. | At the periphery, punishes ranged combatants. |
| **Thunder Shards** (DMG2 pp. 61-62) | Difficult terrain. When a creature makes a melee attack against a target in a shard square, roll a d20: on 10 or higher, attacker and target take 5 thunder damage and are pushed 1d4 squares from each other. | Barriers and random pushes near pits. |

#### Terrain Powers (DMG2 pp. 62-63)

A **terrain power** describes a creature using part of the terrain to attack. It may be prepared or improvised. Terrain powers work like character or monster powers, except that **any creature in or adjacent to the terrain can use one without special training**.

| Entry | Meaning |
|---|---|
| Name and Usage | **Single-Use Terrain:** after the first successful check (or first attack, if no check is required), the terrain is destroyed or ineffective and can't attack again. **At-Will Terrain:** can be used repeatedly; the object or area stays intact (though it might take damage). |
| Action | Action type needed. |
| Requirement | Precondition, if any. |
| Check | Attack roll, skill check, or ability check. DCs are usually easy, moderate, or hard for the encounter's level (see Difficulty Class and Damage by Level). |
| Success | What happens on a successful check; the character then uses the power. |
| Failure | By default the power can't be used (a single-use power is not expended). Listed only when more explanation is needed. |
| Attack and Hit | The attack is part of the same action as the check. "Level" means the encounter's level (example: a falling chandelier at level + 3 vs. Reflex for 2d8 + one-half level is +13 and 2d8 + 5 in a 10th-level encounter). |
| Miss | Listed only if a miss deals half damage or imposes damage or a condition. |
| Effect | Happens on a hit or miss. |

##### Sample Terrain Powers (DMG2 p. 63)

Reskin freely (a pushed wagon uses *Boulder*; any heavy suspended object uses *Chandelier*).

**Boulder** — Single-Use Terrain
- **Standard Action** · **Requirement:** You must be adjacent to the boulder.
- **Check:** Athletics (hard DC) to shove the rock.
- **Success:** The boulder rolls forward and down the slope, stopping after moving 1d6 squares away from the slope's base. It can move through creatures' spaces; when it does, make the following attack.
- **Target:** Each creature whose space the boulder enters · **Attack:** level + 3 vs. Fortitude
- **Hit:** 2d10 + one-half level damage, and the target is knocked prone.
- **Miss:** Slide the target 1 square out of the boulder's path.

**Chandelier** — Single-Use Terrain
- **Standard Action**
- **Check:** From a distance, make a ranged attack to sever or loosen the rope or chain (the chandelier's defenses are level + 5). Alternatively, spend a standard action to cut the rope while adjacent to the chandelier or the rope or chain.
- **Success:** The chandelier falls and smashes.
- **Target:** Each creature in an area burst 1 beneath it · **Attack:** level + 3 vs. Reflex
- **Hit:** 2d8 + one-half level damage. **Miss:** Half damage.
- **Effect:** The area where it fell becomes difficult terrain.

**Rope Bridge** — At-Will Terrain
- **Standard Action** · **Requirement:** You must be on or adjacent to the bridge.
- **Check:** Athletics (moderate DC) to sway the bridge. **Success:** The bridge sways.
- **Target:** Each creature standing on the bridge (including you, if applicable) · **Attack:** level + 3 vs. Reflex
- **Hit:** The target is knocked prone. If already prone, it falls off the bridge.

**Ruined Wall** — Single-Use Terrain
- **Standard Action** · **Requirement:** You must be adjacent to the wall.
- **Check:** Athletics (hard DC) to topple the wall. **Success:** The wall collapses.
- **Target:** Each creature in a close blast 3 in the direction the wall fell · **Attack:** level + 3 vs. Reflex
- **Hit:** 1d10 + one-half level damage, and the target is knocked prone. **Miss:** Half damage.
- **Effect:** The space the wall covered and the area of the blast become difficult terrain.

**Swinging Rope or Vine** — At-Will Terrain
- **DM Note:** Set the starting square, path, and ending square; some ropes travel both directions.
- **Move Action** · **Requirement:** You must be in the vine or rope's starting square.
- **Check:** Athletics (moderate DC) to swing to the ending square.
- **Success:** You move from the starting square to the ending square along the path. This movement provokes opportunity attacks, and you can let go at any point. If you reach the ending square, you can make an Athletics check to jump at the end of the swing (as a jump with a running start, in the direction of the swing).
- **Failure:** You do not move, and your move action ends.

**Table of Combustibles** — Single-Use Terrain
- **Standard Action** · **Requirement:** You must be adjacent to the table.
- **Check:** Athletics (hard DC) to overturn the table. You can drop prone as part of the standard action to avoid the attack.
- **Success:** The table is overturned.
- **Target:** Each creature in a close burst 2 centered on the table · **Attack:** level + 3 vs. Reflex
- **Hit:** Ongoing 5 fire and poison damage per tier (save ends).

**Tapestry** — Single-Use Terrain
- **Standard Action** · **Requirement:** You must be adjacent to the tapestry.
- **Check:** Athletics (moderate DC) to pull it down. **Success:** The tapestry falls.
- **Target:** Each creature in a close blast 3 out from the tapestry · **Attack:** level + 3 vs. Reflex
- **Hit:** The target is blinded and slowed until it is no longer underneath the tapestry.

## 5. Understanding Powers

### Power Types and Swapping (RC pp. 89–90)

- **Attack powers** damage or hinder (some also help). **Utility powers** do other things.
- If a power's type isn't stated, it's an attack power if it has an attack roll or deals damage; otherwise it's a utility power.
- A conscious creature affected by a power knows what the power has done to it.
- **Swapping:** you can't swap away your last class power of a given type (utility, at-will attack, encounter attack, or daily attack). Unless told otherwise, you can't replace paragon path or epic destiny powers.

### Usage Types (RC pp. 90–91)

A power can be used only if the creature can take the required action.

| Usage | Rule |
|---|---|
| At-will | Never expended |
| Encounter | Once; regained after a short rest |
| Recharge (die results) | At the start of each of the monster's or trap's turns, roll 1d6; on a listed result the power is regained. Also recharges after a short rest |
| Recharge if/when | Recharges in the stated circumstance, and after a short rest |
| Daily | Once; regained after an extended rest. Daily attack powers usually have an effect that happens hit or miss, or aren't expended on a miss |

### Power Formats (RC pp. 92–98)

Entry order is a general guide to sequence; an indented entry depends on the entry above it.

- **Title bar:** name, type, source, level. Color: green = at-will, red = encounter, black = daily. A non-adventurer power without a level has the level of the thing it's in (a level 15 armor's powers are level 15).
- **Action type:** standard, move, minor, free, immediate reaction, immediate interrupt, opportunity, or none.
- **Trigger:** when an immediate or opportunity action (and some free or no actions) can be used.
- **Prerequisite:** needed to select the power. **Requirement:** needed every time you use it.
- **Target / Primary Target:** present if the power directly affects creatures other than the user.
- **Attack:** ability and defense. Make a separate attack roll per target. If several abilities are offered, choose one (usually the highest).
- **Hit:** applies to each target hit. **Miss:** applies to each target missed. **Half damage:** roll the Hit damage with modifiers and halve it (round down).
- **Effect:** happens whether or not the attack hits; not repeated for multiple targets or attacks unless stated.
- **Secondary/tertiary attacks:** made when an entry says to; same attack type, range, keywords, and targets as the primary unless noted, and no separate action.
- **Secondary powers:** usable only through the main power and need their own action; same keywords unless noted.
- **Sustain:** take the listed action before the end of each of your turns, starting on the turn after you use the power, no more than once per round.
- **Class feature rider:** applies only if you have that feature; an unindented rider is treated like an Effect.
- **Aftereffect:** happens automatically after the preceding effect ends. If caused by a save during a series of saving throws, it takes effect after all of them, so you usually can't save against it that same turn.
- **Failed Saving Throw:** applies only when the target fails the save at the end of its own turn, after all its saves; not on a failed save granted at another time.
- **Level:** listed lines change the power at those levels.
- **Special:** unusual rules (such as use as a basic attack).

### Attack and Utility Types (RC pp. 99–105)

**Key terms:** *origin square* (where an effect starts), *range*, *line of effect*, *line of sight*, *area of effect* (blast, burst, or wall).

| Type | Origin square | Targets | Provokes opportunity attacks | Rolls vs. multiple targets |
|---|---|---|---|---|
| Melee | User's space | Individuals | No | Separate attack and damage rolls |
| Ranged | User's space | Individuals | Yes | Separate attack and damage rolls |
| Close | User's space (usually) | Specific creatures in the area | No | Separate attacks, one damage roll |
| Area | A square within the stated range | Specific creatures in the area | Yes | Separate attacks, one damage roll |
| Personal | User | Usually only the user | — | — |

All require line of effect from the origin square to the target (area powers also need line of effect from the user to the origin square). Line of sight isn't required unless stated. Concealment can apply to melee and ranged attacks; concealment between origin square and target doesn't apply to close or area powers.

| Range notation | Meaning |
|---|---|
| Melee N | Target within N squares (0 = sharing your space) |
| Melee weapon | Within the weapon's reach (normally 1, including unarmed limbs). A creature with reach over 1 uses its own reach, +1 if the weapon also has reach over 1 |
| Melee touch | Within your reach (normally 1) |
| Ranged N | Within N squares |
| Ranged weapon | Weapon's normal/long range; –2 to attack rolls beyond normal; nothing beyond long |
| Ranged sight | Any target you can see |
| Close blast N | N×N blast adjacent to the origin square |
| Close burst N | Burst N centered on the origin square (bigger creatures make bigger bursts); N also serves as its range |
| Area burst N within M | Burst N centered on a square within M squares |
| Area wall N within M | Wall of N squares, all within M squares; only the origin square needs line of effect from the user |

- **Ammunition:** one piece (or thrown weapon) per target; the DM can ignore this.

### Choosing Targets (RC pp. 105–108)

Each target must match the target entry, be in range or in the area, and have line of effect from the origin square.
- **Creature** = any creature; **enemy** = opponent; **ally** = companion. Allies can ignore effects of powers that target allies, but not of powers that target creatures.
- "One or two creatures" allows one; "two creatures" requires two.
- "Each creature in the burst" must include every one.
- **Line of sight:** from one corner of your space, at least one line to any part of the target's space avoids anything that blocks vision. Partially obstructed targets have cover or concealment.
- **Objects:** the DM can let a creature-targeting power target objects, within the same target count (see Attacking Objects).
- **Range:** count distance including one square of the target; any square of a larger target within range suffices. A target is in an area if at least one of its squares is.
- **Line of effect:** blocked only if every line passes through or touches blocking terrain. Fog and darkness block sight, not effect; a transparent force wall blocks effect, not sight.
- **Legitimate targets** (RC p. 108): hit, miss, and similar benefits trigger only off a meaningful threat (no "sack of rats"). Limit effects on allies to about eight (the party plus a couple of friendly NPCs).

### Areas of Effect (RC pp. 108–110)

- A Large or larger creature covering several squares of an area is still one target.
- **Blast N:** N×N area adjacent to the origin square (not including it); needs line of effect from the origin square.
- **Burst N:** extends N squares in every direction from the origin square. A close burst doesn't affect its creator unless stated; an area burst can.
- **Wall N:** N contiguous squares within range, including the origin square, horizontal or stacked, at least 1 high (any maximum height is stated). Each square shares a side (not only a corner) with another; no square shares more than two sides with other wall squares (stacking excepted). A solid wall can't be created in creatures' squares.

### Keywords (RC pp. 110–121)

A power with several power source keywords belongs to each. Most non-adventurer powers lack them.

| Power source | Powers are called | Examples / basis |
|---|---|---|
| Arcane | spells | wizards, warlocks |
| Divine | prayers | clerics, paladins |
| Martial | exploits | fighters, rangers, rogues |
| Primal | evocations | spirits of nature |
| Psionic | disciplines | the mind |
| Shadow | hexes | Shadowfell energy |

**Schools of magic:** Enchantment (emotions, thoughts, actions), Evocation (conjured magical effects), Illusion (deceives senses; also an effect type), Transmutation (changes form or composition; may or may not be polymorph).

**Accessories**
- **Implement:** usable through an implement you're proficient with (proficiency from class and feats).
- **Weapon:** used with a weapon, including improvised weapons and unarmed strikes; [W] = the weapon's damage die; add the proficiency bonus with a proficient weapon.

**Damage types:** acid, cold, fire, force, lightning, necrotic, poison, psychic, radiant, thunder. A power with the keyword deals that damage (poison is also an effect type). "Varies" means the type is set by the user or circumstances.
- If a power gains or loses a damage type, it gains or loses that keyword for that use. It loses poison only if it deals no poison damage and has no nondamaging effects.

#### Effect Type Keywords (RC pp. 115–121)

| Keyword | Rules |
|---|---|
| Augmentable | See below |
| Aura | See below |
| Beast | Usable only while your beast companion is conscious and present |
| Beast Form | Usable only while in beast form |
| Channel Divinity | No more than one channel divinity power per encounter |
| Charm | Controls actions (forced movement, attacking allies, dominated, unconsciousness) |
| Conjuration | See below |
| Disease | Unless told otherwise, save at the end of the encounter or contract the disease |
| Fear | Inspires fright |
| Full Discipline | See below |
| Healing | Restores hit points, immediately or through regeneration |
| Illusion | Deceives mind or senses; any damage it deals is real |
| Invigorating | If trained in Endurance, gain temporary hit points equal to Constitution modifier when you hit; once per turn at most |
| Poison | Nondamaging poison effect, poison damage, or both |
| Polymorph | See below |
| Rage | You enter the rage; it lasts until you enter another or the encounter ends |
| Rattling | If trained in Intimidate and you deal damage, the target takes –2 to attack rolls until the end of your next turn (not if immune to fear) |
| Reliable | Not expended if it misses every target |
| Runic | Choose a rune before using the power and apply its effect when stated; you stay in that rune state until you enter another or the encounter ends |
| Sleep | Causes unconsciousness that isn't normal sleep; the power states how it ends |
| Spirit | Usable only while your spirit companion is present. If "spirit" is in the range, the companion's space is the origin square for line of sight and effect |
| Stance | Lasts until you assume another stance, fall unconscious, or die; also ends with the encounter unless it can be assumed at will. One per turn |
| Summoning | See below |
| Teleportation | Uses the teleportation rules |
| Zone | See below |

**Augmentable** (RC pp. 115–116)
- Decide whether and how to augment when you use the power, before any attack roll or effect. "Augment 1" costs 1 power point, paid then. Only one augmentation per use.
- Noted augmentation entries replace the base entry of the same name; everything else is unchanged.
- Used without augmentation, it's **unaugmented** (non-augmentable powers never count as unaugmented).
- An effect that grants an at-will attack lets you use an augmentable one only unaugmented. A racial extra at-will that is augmentable loses the keyword and augmentations.

**Aura** (RC p. 116)
- Fills your space and squares within the stated distance that you have line of effect to; you're normally unaffected by your own aura.
- Unaffected by environment and terrain, though blocking terrain blocks it.
- Overlapping auras that penalize the same statistic: only the worst penalty.
- A minor action deactivates or reactivates it (auras with set durations can't be reactivated once ended).
- Ends when you fall unconscious or die.

**Conjuration** (RC p. 117)
- Not a creature; occupies no squares, needs no support, unaffected by terrain and environment.
- Normally can't be attacked or affected. If it can, it uses your defenses, and only attack damage (not ongoing damage) affects it unless an attack specifically targets conjurations.
- Normally can't attack. If it can, you attack, using line of effect from the conjuration and your own line of sight.
- Movable: ends at the end of your turn if you lack line of effect to at least 1 of its squares or aren't within the power's range of one. Can't move through blocking terrain.
- Ends if you die.

**Full Discipline** (RC p. 118)
- Contains an attack technique and a movement technique, each with its own action, usable in either order or only one.
- One full discipline power per round; if you spend an action point for an extra action, you can switch to another.
- At-will: use techniques as often as your actions allow. Encounter: each technique once, in that round.

**Polymorph** (RC pp. 118–119)
- Only the most recent polymorph effect applies; earlier ones are suppressed (their durations still run) and resume when it ends.
- Shrinking doesn't provoke opportunity attacks for leaving squares.
- If you would become too large for the space, the effect fails but you're stunned (save ends).
- Ends if the affected creature dies.

**Summoning** (RC pp. 120–121)
- The creature is an ally of you and your allies; the power sets size, speed, and position.
- Its defenses equal yours without temporary bonuses or penalties. Its maximum hp equals your bloodied value. At 0 hp it's destroyed and you lose a healing surge (if none left, take damage equal to half your bloodied value).
- It has no healing surges; you can spend one for it and it gets the benefit.
- It has no actions: you command it with your actions, needing line of effect to it; you share your knowledge with it but not its senses. A minor-action command can be given once per round.
- If it has no move command, a minor action can order it to crawl, escape, run, stand up, shift, squeeze, or walk.
- You make its attacks and checks with your statistics (without temporary bonuses or penalties) unless stated otherwise.
- Lasts until you dismiss it (minor action) or the encounter ends.

**Zone** (RC p. 121)
- Fills the stated area (squares within line of effect of the origin); can't be attacked or affected by environment.
- Overlapping zones that penalize the same statistic: only the worst penalty.
- Movable: same end conditions and blocking-terrain limit as a movable conjuration. Ends if you die.

> **See also:** *Move* covers any change of square, including shifting, teleporting and being pushed (§3, RC pp. 199–213); *forced movement* is pull, push and slide.

> **Legacy Variant (PHB pp. 54–59, 269–273):** The PHB's power format, attack types, areas of effect and targeting rules are restated and clarified by RC pp. 89–121 (above). Use RC.

## 6. Making Attacks and Attack Modifiers

### Making Attacks (RC pp. 214–217)

1. Choose a power. 2. Choose targets in range with line of effect. 3. Roll d20 + the attack modifier (adventurer: ability modifier + one-half level; monster: as listed) + other bonuses and penalties. 4. Compare with the listed defense: equal or higher hits. 5. Apply hit (or miss) effects. 6. Repeat for each target. Powers without attack rolls work automatically.

- **Default attack powers:** melee basic attack, ranged basic attack, opportunity attack, bull rush, grab (see Actions in Combat).
- **Natural 20:** automatic hit. It is also a **critical hit** if the total would hit the defense; otherwise a normal hit.
- **Natural 1:** automatic miss.
- Some abilities allow critical hits on other rolls, but only a natural 20 hits automatically.
- **Critical hit:** maximum damage (no damage roll); attacks that deal no damage still deal none. Extra critical dice (magic weapons and implements, high crit) are rolled, not maximized.

### Attack Roll Modifiers (RC pp. 217–221)

| Circumstance | Modifier |
|---|---|
| Combat advantage against target | +2 |
| Attacker is prone | –2 |
| Attacker is restrained | –2 |
| Target has partial cover | –2 |
| Target has superior cover | –5 |
| Target has partial concealment (melee and ranged only) | –2 |
| Target has total concealment (melee and ranged only) | –5 |
| Long range (weapon attacks only) | –2 |

#### Combat Advantage and Flanking (RC pp. 217–218)

- +2 to attack rolls against a target granting it; you must be able to see the target. It is relative to each pair of combatants.
- **Flanking:** you and an ally adjacent to the enemy on opposite sides or corners (a line between your spaces' centers crosses opposite sides or corners) both have combat advantage. A large creature needs only one qualifying square. You can't flank an enemy you can't see, without line of effect, or while unable to take actions.

#### Cover (RC pp. 219–220)

- **Partial cover (–2):** around a corner or behind terrain. **Superior cover (–5):** window, portcullis, grate, arrow slit.
- Choose one corner of your square (or of the origin square) and trace lines to every corner of one of the target's squares: 1–2 blocked = partial; 3–4 blocked with line of effect = superior. Lines along an obstacle's or enemy's edge aren't blocked.
- A reach attack through terrain that would give cover from that position counts the target as covered.
- Against area and close attacks, only obstructions between the origin square and the target count.
- For ranged attacks, other enemies in the way give the target partial cover. Your allies never give your enemies cover; creatures give no cover against melee, close, or area attacks.

#### Concealment (RC pp. 220–221)

Doesn't affect area or close powers unless noted.

| Obscurement | Examples |
|---|---|
| Lightly obscured | Dim light, foliage, fog, smoke, heavy falling snow, rain |
| Heavily obscured | Heavy fog, thick smoke, dense foliage |
| Totally obscured | Darkness |

- **Partial concealment (–2):** target in a lightly obscured square, or in a heavily obscured square adjacent to you.
- **Total concealment (–5):** you can't see the target (invisible, totally obscured, or heavily obscured and not adjacent).
- **Invisible:** can't be seen by normal vision; total concealment and combat advantage against enemies that can't see it (it must still see them); provokes no opportunity attacks from them.

**Targeting what you can't see:** if the target is hidden you must guess its position; if not hidden, you know where it is. A minor-action Perception check can locate a hidden invisible creature. Choose a square and attack (–5); a wrong square misses automatically, known only to the DM. Close and area attacks that include the square take no concealment penalty.

### Optional Rule: Precise Cover (DMG p. 43)

These optional precise cover rules are the same as in the D&D Miniatures game. By default, the DM decides cover by common sense [REF: PHB Cover → `02_combat_and_conditions.md`, "Cover"].

**Melee Attacks (DMG p. 43)**
- **Defender's burden:** the target must prove it has cover: a line between attacker and defender blocked by a solid object.
- **Corner to corner:** the defender has cover if an imaginary line from a corner of the attacker's space to a corner of the defender's space is blocked.
- **Getting technical:** choose a square in each creature's space. Draw lines from every corner of the attacker's square to every corner of the defender's square. If even one line is obstructed, the defender has cover. A line running parallel along a wall isn't blocked.
- **Superior cover:** only specific terrain features (such as grates and arrow slits) grant superior cover against melee attacks.
  - A target in the same square as a pillar or tree has cover.
  - A target attacked between the bars of a portcullis has superior cover.

**Ranged Attacks (DMG p. 43)**
- **Attacker's burden:** the attacker must prove a clear shot: one corner of a square in his space with clear lines to every corner of the target's space.
- **Choose a corner:** draw lines from one corner of a square the attacker occupies to every corner of any one square the defender occupies.
  - If no line is blocked by a solid object **or an enemy creature**, the shot is clear and the defender has no cover.
  - Lines along a wall aren't blocked.
- **Cover:** if no clear shot exists, the target has cover; from any corner you choose, one or two lines are blocked.
- **Superior cover:** from every corner, and to every square of the target's space, three or four lines are blocked.
  - If **four lines are blocked from every corner**, the attacker **can't target** the defender.

**Close and Area Attacks (DMG p. 43)**
- Determine cover as for ranged attacks, with two exceptions:
  - **Origin, not attacker:** treat the effect's origin square as the attacker's square.
  - **Creatures aren't cover** against close and area attacks.

> **Legacy Variant (PHB pp. 279–281):** PHB combat advantage, cover, concealment and targeting rules are restated by RC pp. 217–221 (above). Use RC; the DMG precise cover rules are optional.

## 7. Damage, Durations, and Saving Throws

### Damage (RC pp. 222–226)

- Adventurer damage can add the power's ability modifier and enhancement, feat, item, and power bonuses; monster damage is rarely modified except by temporary effects.
- A damage bonus applies once to each damage roll (not per die), including every roll of a multiattack power.
- **[W]:** the weapon's damage die; 2[W] with a d4 = 2d4, with 2d6 = 4d6.
- A power without a stated damage type deals untyped damage.
- **Extra damage:** added to other damage and shares its types unless noted; needs damage to be dealt (not necessarily a hit).

**Ongoing damage**
- Taken at the start of each of your turns, not when applied; lasts until saved against unless noted.
- Different types (including untyped) all apply, each with its own save. Same type: only the highest.

**Resistance (Resist X type)**
- Reduces that damage by X (minimum 0). Same-type resistances don't add; use the highest (resist all doesn't add to a specific resistance).
- Against combined damage types, you need resistance to every type, and only the lowest applies.

**Vulnerability (Vulnerable X type)**
- Take X extra damage. Applies even when that type is combined with others. Same-type vulnerabilities don't add; use the highest.
- Resistance and vulnerability to one type: subtract the smaller from the larger.

**Immunity**
- Immune to a damage type: take none. Immune to charm, fear, illusion, or poison: unaffected by nondamaging effects of powers with that keyword. Immune to a condition or effect: unaffected by it. Other parts of the power still apply.

**Half damage** (misses, weakened, and so on): apply all modifiers including resistance and vulnerability first, then halve (round down).

**Insubstantial:** takes half damage from attacks and from ongoing damage.

### Durations (RC pp. 226–227)

| Duration | Ends |
|---|---|
| Until the start/end of a creature's next turn | At that point |
| Until the end of the encounter | At encounter's end or after 5 minutes, whichever first |
| Save ends | On a successful saving throw |
| Sustain (action type) | See below |

- **Sustain:** you can't sustain on the turn you create the effect; it lasts to the end of your next turn. From that turn on, take the stated action to extend it to the end of your next turn (with any listed consequences). Once per round, for at most 5 minutes, during which you can't rest.
- **Identical effects with different end times:** only the one with the most time left matters. "Save ends" effects are tracked separately from timed ones.

### Saving Throws (RC pp. 227–228)

- Roll d20 with no level or ability modifiers (only bonuses and penalties specific to saves). **10 or higher** saves.
- Made at the end of your turn against each effect a save can end, in any order; some rules call for immediate saves.
- "**Save ends both/all**" effects are one effect with one save.
- A granted single save: you choose the effect.
- Identical save-ends effects don't stack. Non-identical effects are saved separately, even if they share a condition.

> **Note:** RC pp. 227–228 print no exception for unconscious, dying or dominated creatures. A dying creature makes its death saving throw while unconscious (§11, RC pp. 260–261).

## 8. Conditions

### Conditions (RC pp. 229–235)

Conditions have no degrees; applying one twice adds nothing. Some include others.

| Condition | Effects |
|---|---|
| Blinded | Can't see (targets have total concealment); –10 Perception; grants combat advantage; can't flank or have combat advantage. Not for naturally blind creatures |
| Dazed | Only one standard, move, or minor action on its turn (free actions allowed); no immediate or opportunity actions; grants combat advantage; can't flank |
| Deafened | Can't hear; –10 Perception |
| Dominated | No voluntary actions; the dominator chooses one standard, move, minor, or free action on its turn, using only at-will powers and features; grants combat advantage; can't flank. Allies and enemies are unchanged. Forced into hindering terrain: save to resist |
| Dying | Unconscious; makes death saving throws; ends on regaining hit points |
| Grabbed | Immobilized; occupies the grabber's appendage, object, or effect; ends if the grabber can't take actions or the target ends up out of the grab's range. Escape, teleport, or forced movement can break it |
| Helpless | Grants combat advantage; allows coup de grace |
| Immobilized | Can't move except by teleporting or being pulled, pushed, or slid |
| Marked | –2 to attack rolls for attacks that don't include the marker; only one mark at a time (new replaces old); ends if the marker dies or falls unconscious |
| Petrified | Unconscious; resist 20 to all damage; doesn't age (DM may have it stay upright) |
| Prone | Lying down (a climber or flyer falls); can move only by crawling, teleporting, or forced movement; –2 to attack rolls; grants combat advantage to melee attackers; +2 to all defenses against ranged attacks from nonadjacent attackers. Stand up to end it; dropping prone is a minor action |
| Removed from Play | No actions; no line of sight or effect to or from anything; turns still start and end. Returns to its space or the nearest unoccupied one |
| Restrained | Can't move except by teleporting (not even forced movement); –2 to attack rolls; grants combat advantage |
| Slowed | Speed becomes 2 if higher (all modes; not forced movement or teleportation); stops if it has already moved 2 or more squares; no speed bonuses, though actions such as run still add distance |
| Stunned | No actions; grants combat advantage; can't flank; falls if flying unless it can hover |
| Surprised | No actions; grants combat advantage; can't flank |
| Unconscious | Helpless; no actions; –5 to all defenses; unaware; falls prone if possible; can't flank. Natural sleepers can use passive Perception to hear at –5 |
| Weakened | Attacks deal half damage (not ongoing damage or damage not generated by an attack roll) |

> **Legacy Variant (PHB p. 277):** The PHB condition list lacked **Grabbed** and **Removed from Play** and gave an incomplete **Prone** entry; a PHB grab made the target **immobilized**. RC pp. 229–235 (above) is the current list. Other status terms (for example bloodied, hidden, invisible, insubstantial, ongoing damage and phasing) are defined in `02b_glossary_and_keywords.md`.

## 9. Actions in Combat

### Actions in Combat (RC pp. 235–250)

Creatures can attempt anything imaginable; these are the common actions.

| Standard action | Description |
|---|---|
| Administer a potion | Help an unconscious creature drink a potion |
| Aid another | Improve an ally's skill or ability check |
| Aid attack | Improve an ally's attack roll |
| Aid defense | Improve an ally's defenses |
| Basic attack | Make a basic attack |
| Bull rush | Push 1 square and shift into the vacated space |
| Charge | Move, then melee basic attack or bull rush |
| Coup de grace | Critical hit against a helpless enemy |
| Equip or stow a shield | Use or put away a shield |
| Grab | Seize and hold an enemy |
| Ready an action | Prepare an action for a trigger |
| Second wind | Spend a healing surge and gain a defense bonus (once per encounter) |
| Total defense | +2 to all defenses until your next turn |

| Move action | Description |
|---|---|
| Crawl | While prone, move up to half speed |
| Escape | Escape a grab and shift 1 square |
| Run | Move speed + 2; grant combat advantage and –5 to attack rolls until next turn |
| Stand up | Rise from prone |
| Shift | Move 1 square without provoking |
| Squeeze | Reduce size by one category, move up to half speed, grant combat advantage |
| Walk | Move up to speed |

| Other actions | Action type |
|---|---|
| Readied action | Immediate |
| Opportunity attack | Opportunity |
| Delay, drop held items, end a grab, spend an action point, talk | Free |

#### Action Points (RC pp. 235–236)

- **Spend:** free action on your own turn, never in a surprise round. Gain an extra standard, move, or minor action (some features offer other benefits). The point is spent whether or not the action succeeds.
- Adventurers: **once per encounter**. Monsters with several: more than once per encounter but only once per round.
- Earn 1 per milestone (the DM may also award one after an unusually hard encounter). After an extended rest you have exactly 1.

#### Aid Another, Aid Attack, Aid Defense (RC pp. 237–238)

- **Aid another:** see Skills.
- **Aid attack:** standard; choose an adjacent enemy and an ally. The ally gains +2 to its next attack roll against it, before the end of your next turn.
- **Aid defense:** standard; choose an adjacent enemy and an ally. The ally gains +2 to all defenses against that enemy's next attack on it, before the end of your next turn.
- Each can affect a given roll or ally only once per creature; at most four creatures can contribute.

#### Basic Attacks (RC pp. 238–239)

An effect granting "a basic attack" allows melee or ranged unless it specifies. Some classes and monsters have their own basic attacks.

| Power | Melee Basic Attack | Ranged Basic Attack |
|---|---|---|
| Usage, keyword | At-Will, Weapon | At-Will, Weapon |
| Action, range | Standard, Melee weapon | Standard, Ranged weapon |
| Target | One creature | One creature |
| Attack | Strength vs. AC | Dexterity vs. AC |
| Hit | 1[W] + Strength modifier damage | 1[W] + Dexterity modifier damage |
| Level 21 | 2[W] + Strength modifier damage | 2[W] + Dexterity modifier damage |

Unarmed or improvised attacks are allowed. A heavy thrown weapon uses Strength for the ranged basic attack. Opportunity attacks and charges use the melee basic attack.

#### Bull Rush (RC p. 239)

At-Will; Standard Action; Melee 1; one creature. **Attack:** Strength vs. Fortitude. **Hit:** push the target 1 square and then shift into the space it left.

#### Charge (RC pp. 240–241)

Standard action; choose a target. Figure the distance to the target, counting even through squares of blocking terrain.
1. Move up to your speed toward the target; every square must bring you closer, and you must end at least 2 squares from where you started.
2. Make a melee basic attack or bull rush against the target, with +1 to the attack roll.
3. No further actions this turn except free actions (some of which can extend the turn).

Powers usable in place of the melee basic attack on a charge keep all charge rules.

[AMBIGUOUS: RC doesn't say whether a charge goes on when an immediate interrupt moves the charger but the target can still be reached; under Action Types (RC pp. 194–197), a triggering action is lost only when the interrupt invalidates it.]

#### Coup de Grace (RC p. 241)

Standard action: use an attack power against an adjacent helpless target. A hit is automatically a critical hit. If the critical damage is at least the target's bloodied value, it dies.

#### Crawl, Delay, Drop Prone (RC pp. 241–242)

- **Crawl:** move action while prone; move up to half speed.
- **Drop prone:** minor action.
- **Delay:** free action as your turn is about to start. After any turn finishes you can step back in; that becomes your new initiative. If your original count comes round first, you lose the turn and keep your old initiative.
  - Start-of-turn effects happen when you delay.
  - **When you delay:** sustained effects end, and end-of-turn effects beneficial to you and your allies end.
  - **After you act:** make end-of-turn saves; harmful end-of-turn effects end then.

#### Escape (RC p. 243)

Move action: Acrobatics or Athletics check against the effect's DC. With none stated, Acrobatics vs. the immobilizer's Reflex, Athletics vs. its Fortitude. Several grabbers: one check against the highest DC, +2 per extra grabber (max +8). Success ends the effect and you can shift 1 square. Other immobilizing effects may also allow escape.

#### Grab (RC pp. 243–244)

At-Will; Standard Action; Melee touch. **Requirement:** a free hand. **Target:** one creature no more than one size larger than you. **Attack:** Strength vs. Reflex. **Hit:** you grab the target until the end of your next turn; ending it is a free action. **Sustain Minor.**

- **Move a grabbed target:** standard action; Strength check vs. its Fortitude (automatic against a helpless ally). Success: move up to half speed and pull it with you; no opportunity attack from the target, others as normal.

#### Manipulating Objects (RC pp. 244–246)

Difficult tasks may need a check and more time.

| Action | Type | Notes |
|---|---|---|
| Administer a potion | Standard | Potion in hand; adjacent target helpless or willing |
| Drink a potion | Minor | Potion in hand |
| Draw or sheathe a weapon | Minor | Drawing needs a free hand; includes unslinging |
| Drop a held item | Free | Lands in your space (you choose the square) |
| Equip or stow a shield | Standard | Needs the shield hand free. A light shield's hand can later hold an item; a heavy shield's can't. Bonus applies if proficient |
| Load a crossbow | Minor | Includes drawing an accessible bolt |
| Open or close | Minor | Door, container, lever, book; stuck or locked usually needs a standard action and a check |
| Pick up an item | Minor | In reach or your space; not from an enemy's space or another creature unless it is willing or helpless |
| Retrieve or stow an item | Minor | To or from an easily accessible place on your person |

#### Opportunity Attack (RC p. 246)

At-Will; Opportunity Action; Melee 1. **Trigger:** an enemy you can see leaves a square adjacent to you, or uses a ranged or area power while adjacent. **Target:** the triggering enemy. **Effect:** melee basic attack against the target.
- Forced movement, shifting, and teleportation don't provoke. Entering a non-helpless enemy's space provokes, because you leave an adjacent square.
- **Threatening reach** (trait): opportunity attacks against nonadjacent enemies within the stated reach.

#### Ready an Action (RC pp. 247–248)

Standard action. Choose a standard, move, or minor action (and target) and a trigger. Using it is an **immediate reaction**. Your initiative then moves to just before the creature or event that triggered it. If it doesn't trigger, you act normally next turn.
- A readied action that provokes does so twice: when readied and when taken.
- To strike before an enemy attacks, trigger on its movement; a trigger on its attack resolves after the attack.

#### Run, Second Wind, Shift (RC pp. 248–249)

- **Run:** move action; speed + 2; –5 to attack rolls and grant combat advantage until the start of your next turn. Works with other movement modes.
- **Second wind:** standard action, once per encounter (again after a short or extended rest); adventurers only unless a stat block says otherwise. Spend a healing surge and gain +2 to all defenses until the start of your next turn. First aid can trigger it without an action, but then without the defense bonus.
- **Shift:** move action, 1 square, no opportunity actions. Can't shift in a movement mode that needs a skill check (a climb speed is fine), or normally into difficult terrain.

#### Squeeze (RC pp. 249–250)

- Move action. A Large or larger creature counts as one size smaller (shrinking can provoke; impossible if it can't move); for smaller creatures the DM decides how narrow a space fits. Move up to half speed.
- While squeezing: –5 to attack rolls; grant combat advantage.
- **End:** free action; the new space must contain the old one; doesn't provoke.

#### Stand Up, Talk, Total Defense, Powers, Skills, Walk (RC pp. 250–252)

- **Stand up:** move action. If another creature shares your space, stand and shift 1 square to an adjacent unoccupied space; if none, you can't.
- **Talk:** free action, including telepathy and nonverbal communication; the DM limits length.
- **Total defense:** standard action; +2 to all defenses until the start of your next turn.
- **Use a power / use a skill:** action as the power or skill states. Monsters rarely use skills other than Athletics, Perception, and Stealth.
- **Walk:** move action; move up to speed, with any movement mode.

> **Legacy Variant (PHB pp. 288–290):** PHB **delay** was "no action" with the same timing; RC p. 242 makes it a free action taken as your turn is about to start. PHB **escape** was always Acrobatics vs. Reflex or Athletics vs. Fortitude, and success let you shift as part of the move action; RC p. 243 checks the effect's stated escape DC if there is one, adds +2 per extra grabber (maximum +8), and allows a 1-square shift. A PHB **grab** made the target immobilized until it escaped, ended if the grabber was affected by a condition that prevents opportunity actions, and moving a grabbed target was a Strength vs. Fortitude attack; RC pp. 231, 243–244 give the grabbed condition until the end of your next turn (Sustain Minor) and make moving the target a Strength check vs. Fortitude.

> **Actions the rules don't cover:** the DMG p. 42 guidance and improvised damage table are in `03_math_and_design_chassis.md`.

## 10. Mounted and Aquatic Combat

### Mounted Combat (RC pp. 252–255)

A mount must be at least one size larger than its rider and willing; it is the rider's ally.
- **Mount / Dismount:** move actions (enter an adjacent mount's space / move to an adjacent square).

| Topic | Rule |
|---|---|
| Space | Both occupy the mount's space and are adjacent. For each rider effect with an origin square, the rider picks one square in that space (a close burst can hit the mount) |
| Initiative | Both act on the rider's count, even after dismounting. A monster and its mount have separate turns; an adventurer and mount share one turn |
| Actions (adventurers) | One shared standard, move, and minor action; separate free actions; one shared immediate action per round and opportunity action per turn. If one can't act, the other still has the shared set; if either is dazed, that one can take only one of the shared actions. After dismounting, separate sets from the next turn |
| Mount attacks | Mount takes –2 to attack rolls. Untrained mounts rarely fight unridden |
| Charge | Rider charges: both move up to the mount's speed, then the rider attacks. Mount charges: normal rules |
| Squeeze | If the mount squeezes, so does the rider |
| Targeting | Separate creatures: single-target attacks hit one; area and burst attacks can hit both |
| Opportunity attacks | Mount's movement provokes: attacker picks either. A ranged or area power provokes: target only its user |
| Forced movement | Moving the mount moves the rider. If only the rider is forced, they may move together; otherwise the rider is dismounted and falls prone at the destination |
| Teleport | Neither carries the other; teleporting the mount alone leaves the rider dismounted and prone |
| Mount knocked prone | Rider is dismounted and falls prone in an unoccupied space of their choice adjacent to the mount. A flying mount falls instead; the rider stays on unless the mount lands prone |
| Rider knocked prone | Saving throw: 9 or lower, dismounted and prone adjacent; 10+, neither dismounted nor prone |
| Rider drops prone voluntarily | Falls prone in an adjacent unoccupied space |

### Additional Mount Rules (DMG pp. 46–47)

These DMG rules (as amended by the 08/2012 Rules Update) add detail RC pp. 252–255 does not state.

#### Mounts (DMG p. 46)

- **Size:** the mount must be larger than you.
- **Adjacent:** you must be adjacent to a creature to mount it.
- **Willing:** the mount must be willing.
- **Mounted Combat feat:** anyone can ride a beast of burden without the feat. With **Mounted Combat**:
  - you gain access to the mount's special mount abilities;
  - the mount can use your base skill check bonus for Athletics, Acrobatics, Endurance, or Stealth checks if yours is better.

#### Mount Benefits (DMG p. 46)

- **Mount benefits:** many mounts offer special attacks or benefits they use or grant to riders (from flat bonuses such as an AC bonus to special mount attacks). The Monster Manual details the benefits creatures grant if the rider meets a minimum level and has the **Mounted Combat** feat. A rider who doesn't meet a mount's prerequisites can ride it but gains no special benefits.

#### Mount Attacks (DMG p. 47)

- **Mount attacks:** the mount takes a **–2 penalty to attack rolls** unless the rider has the **Mounted Combat** feat. While not being ridden, a typical mount (such as a riding horse) rarely attacks on its own unless trained for battle, defending itself, or unusually protective of its rider; left to itself, it avoids combat.

> **Encounters with PC mounts** (how mounts affect encounter XP, DMG p. 46) are in `03_math_and_design_chassis.md`.

### Aquatic Combat (RC pp. 255–256)

- Move by swim speed, or Athletics without one.
- –2 to attack rolls with fire powers underwater.
- –2 to attack rolls with any weapon outside the spear and crossbow groups.
- **Aquatic** creatures breathe underwater and gain +2 to attack rolls against nonaquatic creatures. Others hold their breath (see Suffocation).
- Underwater terrain: currents, cover (wrecks), concealment (silt), difficult terrain (choppy water); movement is three-dimensional.

## 11. Hit Points, Healing, Dying, and Death

### Hit Points and Healing (RC pp. 256–260)

- Current hp can't exceed maximum. Bloodied value = one-half maximum. A creature killed outright from unbloodied never becomes bloodied (a 1-hp minion is bloodied only if knocked unconscious).
- **Healing surge value:** one-quarter maximum hp, rounded down.
- Surges per day come from class and Constitution modifier; an extended rest replenishes them. Spend any number during a short rest; in combat usually via second wind or a healing power (no action needed, even while unconscious).
- Healing "as if you had spent a healing surge" costs no surge. Some healing needs none.
- **Monsters and DM characters:** 1 surge (heroic), 2 (paragon), 3 (epic), though they rarely can use them.

**Temporary hit points**
- A separate pool, not healing; lost first.
- Don't count toward current or maximum hp or bloodied status.
- Don't add together; keep the higher value.
- Last until used up or until a short or extended rest.

**Regeneration:** regain the amount at the start of your turn if you have at least 1 hp (not at 0 or lower). Only the largest regeneration applies.

### Dying and Death (RC pp. 260–261)

- Adventurers at 0 hp or lower fall unconscious and are **dying**; further damage lowers hp. Monsters and DM characters usually die at 0.
- **Death saving throw** (end of your turn, normal save):

| Result | Effect |
|---|---|
| 9 or lower | A failure; the third before a short or extended rest means death |
| 10–19 | No change |
| 20 or higher | May spend a healing surge: count as 0 hp, regain surge hp; conscious but still prone |

- **Death:** damage that takes you to negative hp equal to your bloodied value kills you.
- **Healing the dying:** any healing counts you as at 0 hp and then adds it, so you reach at least 1 hp. If it needs a surge and you have none, you are restored to 1 hp. Above 0 hp you are conscious and no longer dying (still prone).
- A stabilized character who gets no healing regains hit points after an extended rest.
- **Knocking out:** an adventurer who drops a monster or DM character to 0 hp may knock it unconscious instead. Healing wakes it; without healing it regains 1 hp and wakes after a short rest.

> **Legacy Variant (PHB pp. 293–295):** PHB hit point, healing surge, temporary hit point, dying and death rules are restated by RC pp. 256–261 (above). Use RC.
