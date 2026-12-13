# Rules Brief 04: The Grid, Movement, and Targeting

Status: **approved 2026-12-13**. The user accepted all six proposed readings; they are recorded in §4 as decisions D1–D6.

Scope: a two-dimensional square grid with terrain; creature size, space and reach; adjacency and distance; walking, shifting, running, crawling, standing up, squeezing, double moves and charging; moving through allies and enemies; difficult, blocking, hindering and obscured terrain; opportunity attacks from movement and from ranged or area attacks; forced movement (pull, push, slide); teleportation; line of sight and line of effect; ranges and areas (melee, ranged, close blast and burst, area burst and wall); targeting; flanking, cover and concealment as inputs to the attack-roll modifiers of Brief 01.

Out of scope, for later briefs: elevation, flying, falling, climbing, burrowing and swimming; Tiny creatures; currents; mounted and aquatic combat; special senses (low-light vision, darkvision, blindsight, tremorsense) and light sources; hiding and Stealth; challenging-terrain skill checks; what each power does once it hits.

## 1. Corpus files consulted

| File | Section | Used for |
|---|---|---|
| `00_SYSTEM_INDEX.md` | §1, §2 Precedence | Routing; RC over PHB and DMG; DMG precise cover is optional |
| `02_combat_and_conditions.md` | §3 Play Modes (corpus convention) | Every rule that counts squares works as written; diagonals count 1 |
| `02_combat_and_conditions.md` | §3 Size, Space, Reach, Distance; Speed and Movement Modes; Basic Movement Rules; Terrain (RC pp. 199–208) | Sizes, adjacency, distance, movement, terrain |
| `02_combat_and_conditions.md` | §3 Forced Movement; Teleportation (RC pp. 211–214); Forced Movement and Terrain (DMG p. 44) | Pull, push, slide, teleport, hindering terrain |
| `02_combat_and_conditions.md` | §4 Terrain Categories and Obscured Terrain (DMG pp. 60–62) | Terrain kinds, obscured squares |
| `02_combat_and_conditions.md` | §5 Attack and Utility Types; Choosing Targets; Areas of Effect (RC pp. 99–110) | Ranges, origin squares, line of sight and effect, areas, targets |
| `02_combat_and_conditions.md` | §6 Combat Advantage and Flanking; Cover; Concealment (RC pp. 217–221) | Flanking, cover, concealment |
| `02_combat_and_conditions.md` | §9 Charge; Opportunity Attack; Run, Second Wind, Shift; Squeeze; Stand Up, Walk; Crawl (RC pp. 240–252) | Move actions, charge, opportunity attacks |
| `02b_glossary_and_keywords.md` | Part A: adjacent squares, difficult terrain, flanking, forced movement, line of effect, line of sight, origin square, pull, push, slide, squeeze, threatening reach | Cross-checks |
| `10_runtime/01_gm_procedure.md` | Resolving an Attack step 1a, 2 (cover without a drawn map); Each Turn step 2a (movement one square at a time) | Order of movement checks; corpus cover procedure |

## 2. Rules extracted

### 2.1 Squares, size, space, reach
(`02` §3, RC pp. 199–202)
- One square is 5 feet. There is no facing.

| Size | Space | Reach |
|---|---|---|
| Small | 1 × 1 | 1 |
| Medium | 1 × 1 | 1 |
| Large | 2 × 2 | 1 or 2 |
| Huge | 3 × 3 | 2 or 3 |
| Gargantuan | 4 × 4 or larger | 3 or 4 |

- Reach depends on body shape and comes from the stat block (for example, a Large ogre 2, a Large horse 1).
- **Adjacent:** squares touching by side or corner, or the same square. Two creatures are adjacent if one is in a square adjacent to a square the other occupies, or they share a square. (`02b` "adjacent squares")
- **Distance:** count from an adjacent square to the target square by the shortest path, going around blocking terrain; diagonals count 1. For "nearest" ties, the creature's player chooses.
- **Range:** count distance including one square of the target; any square of a larger target in range is enough. A target is in an area if at least one of its squares is. (`02` §5 Choosing Targets)

### 2.2 Movement
(`02` §3 Speed and Movement Modes, Basic Movement Rules; `02` §9)
- **Walk:** move action; move up to your speed.
- **Shift:** move action; 1 square; provokes no opportunity actions. You can't normally shift into difficult terrain.
- **Run:** move action; speed + 2; –5 to attack rolls and grant combat advantage until the start of your next turn.
- **Crawl:** move action while prone; up to half speed.
- **Stand up:** move action; ends prone. If another creature shares your space, you stand and shift 1 square to an adjacent unoccupied space; if there is none, you can't stand.
- **Squeeze:** move action; a Large or larger creature counts as one size smaller; move up to half speed; while squeezing, –5 to attack rolls and grant combat advantage. Ending it is a free action; the new space must contain the old one.
- **Double move:** take the same move action twice in a row on your turn (the second using the standard action); add the speeds and move the total. The first may end in an ally's space.
- Diagonals cost the same, but you **can't cross the corner** of an obstacle that fills its square (creatures don't).
- You need enough movement to fully enter a square.
- **Allies:** you can move through their spaces; end there only if the ally is prone.
- **Enemies:** you can't enter an enemy's space unless it is helpless or two size categories larger or smaller than you; end there only if it is helpless.
- Movement is resolved one square at a time; opportunity attacks happen before the creature leaves a square, and if one stops the creature (prone, immobilized, stunned, dropped to 0) the move ends there and the action is still spent. (`10_runtime/01` Each Turn step 2a)

### 2.3 Charge
(`02` §9 Charge, RC pp. 240–241)
- Standard action. Figure the distance to the target, counting even through squares of blocking terrain.
- Move up to your speed toward the target; every square must bring you closer, and you must end at least 2 squares from where you started.
- Make a melee basic attack or bull rush against the target with +1 to the attack roll.
- No further actions that turn except free actions.

### 2.4 Terrain
(`02` §3 Terrain, RC pp. 205–208; `02` §4, DMG pp. 60–62)
- **Blocking:** can't be entered; blocks diagonal movement across its corners; blocks line of effect, and line of sight unless transparent; can give cover. *Filling* a square makes it blocking terrain; creatures don't fill their squares.
- **Difficult:** +1 square of movement for each square entered (or to cross such an edge). A large creature entering a mix pays for the most difficult square newly entered. It doesn't block line of sight.
- **Hindering:** harmful (pits, lava, deep water). A saving throw lets a creature avoid being forced into it. Its harm comes from the terrain's own data.
- **Obscured:** lightly obscured (dim light, foliage, fog, smoke, heavy snow, rain): a target in it has partial concealment. Heavily obscured (heavy foliage, fog, smoke): concealment if adjacent to you, total concealment if not. Totally obscured (darkness): total concealment. No effect on movement.
- **Cover terrain:** low walls, rubble piles; gives cover without blocking movement.
- Movement traits that ignore some difficult terrain (earth walk, forest walk, ice walk, swamp walk) and **phasing** (ignore difficult terrain; enter blocking terrain, obstacles and enemy spaces; normal rules for ending the move).

### 2.5 Opportunity attacks
(`02` §9 Opportunity Attack, RC p. 246; `10_runtime/01` steps 1a, 2a)
- **Trigger:** an enemy you can see **leaves a square adjacent to you**, or **uses a ranged or area power while adjacent** to you. **Effect:** a melee basic attack against it.
- Forced movement, shifting and teleportation don't provoke. Entering a non-helpless enemy's space provokes, because you leave an adjacent square.
- Walking, running, charging and crawling provoke.
- **Threatening reach** (trait): opportunity attacks against provoking enemies within the stated reach, not only adjacent.
- Once per turn per creature (Brief 03); a creature that can't take opportunity actions doesn't make one.

### 2.6 Forced movement and teleportation
(`02` §3, RC pp. 211–214; DMG p. 44)
- **Pull:** each square must bring the target closer to the creature or effect pulling it. **Push:** each square must take it farther away. **Slide:** any direction; swapping places is a slide into your space and then a shift so that your space includes a square the target left.
- Distance is a maximum (can be 0); a specified destination is all or nothing.
- Needs line of effect to each destination square; can't pass through blocking terrain; every square of the path must be one the target could normally occupy; ignores difficult terrain and the target's speed; the destination must be unoccupied and big enough; provokes no opportunity actions.
- Forced into hindering terrain or over a precipice: a saving throw immediately before entering the unsafe square; on a success the target falls prone in the last safe square and the forced movement ends. A user that follows the target can't enter the square where it fell prone.
- **Immobilized** doesn't prevent forced movement; **restrained** does.
- **Teleportation:** instantaneous; ignores everything between; the destination must be unoccupied and big enough; needs line of sight (not line of effect) to the destination; provokes nothing; a prone creature arrives prone; immobilized and restrained creatures can teleport. Arriving in hindering terrain allows a saving throw to negate it. Teleportation isn't forced movement.

### 2.7 Line of sight and line of effect
(`02` §5 Choosing Targets, RC pp. 105–108; `02b`)
- **Line of sight:** from one corner of your space, at least one line to any part of the target's space avoids anything that blocks vision ("not passing through or touching" it).
- **Line of effect:** blocked only if every line passes through or touches blocking terrain. Fog and darkness block sight, not effect; a transparent force wall blocks effect, not sight.
- Every power needs line of effect from the origin square to each target; area powers also need it from the user to the origin square. Line of sight isn't required unless stated.

### 2.8 Ranges, origins and areas
(`02` §5, RC pp. 99–110)
- **Melee N:** within N squares. **Melee weapon:** within the weapon's reach (normally 1); a creature with reach over 1 uses its own reach, +1 if the weapon also has reach. **Melee touch:** within your reach.
- **Ranged N:** within N squares. **Ranged weapon:** normal and long range; –2 beyond normal range; nothing beyond long. **Ranged sight:** any target you can see.
- **Close blast N:** an N × N area adjacent to the origin square (the user's space), not including it.
- **Close burst N:** extends N squares in every direction from the origin square (a bigger creature makes a bigger burst); doesn't affect its creator unless stated.
- **Area burst N within M:** a burst N centred on a square within M squares; can affect its creator.
- **Area wall N within M:** N contiguous squares within range, including the origin; each square shares a side with another; no square shares more than two sides with other wall squares; can't be created in creatures' squares if solid.
- A Large or larger creature covering several squares of an area is still one target.
- **Provoking:** ranged and area attacks provoke opportunity attacks from adjacent enemies; melee and close attacks don't.
- **Targets:** "one or two creatures" allows one; "two creatures" requires two; "each creature in the burst" must include every one. Allies can ignore effects of powers that target allies, but not of powers that target creatures.

### 2.9 Flanking, cover, concealment
(`02` §6, RC pp. 217–221; `10_runtime/01` Resolving an Attack step 2)
- **Flanking:** you and an ally are adjacent to the enemy on opposite sides or corners of its space (a line between your spaces' centres crosses opposite sides or corners). A large creature needs only one qualifying square. You can't flank an enemy you can't see, without line of effect, or while unable to take actions (`ConditionSet.CanFlank`). Flankers have combat advantage.
- **Cover (RC procedure, as the corpus applies it):** choose one corner of your square (or of the origin square) and draw lines to the four corners of one of the target's squares. A line is blocked if it passes through the inside of a blocking-terrain square or, for a ranged attack, of a square of a creature that is an enemy of the attacker; a line along an edge isn't blocked. Use the corner with the fewest blocked lines: 1–2 blocked is partial cover (–2); 3–4 blocked with line of effect is superior cover (–5). Your allies never give your enemies cover; creatures give no cover against melee, close or area attacks; against close and area attacks only obstructions between the origin square and the target count. A reach attack through terrain that would give cover counts the target as covered. Superior cover comes only from specific terrain (window, grate, arrow slit, portcullis), marked in the terrain data.
- **Concealment:** from obscured squares (§2.4) or invisibility; applies only to melee and ranged attacks.

## 3. Proposed code shape (for approval, not yet written)

Pure C# in `Assets/Scripts/Core/Grid/`, with NUnit tests:
- `GridPos`, `Size` and `Footprint` (the squares a creature occupies), plus a `BattleGrid` of terrain per square (blocking, transparent, difficult, hindering, obscurement, cover terrain, superior-cover feature) and creature positions.
- `Distance`, adjacency and range helpers.
- `MovementValidator`: checks a path one square at a time for walk, shift, run, crawl, squeeze, double move and charge, and returns the cost, the end square and the opportunity attacks it provokes, in order.
- `ForcedMovement`: pull, push and slide paths, with the hindering-terrain save; `Teleport` checks.
- `Lines`: line of sight and line of effect (see gap 1), and the cover procedure.
- `Areas`: blast, burst and wall shapes, and target selection.
- `Flanking` and a `AttackContext` builder that turns positions into the combat advantage, cover, concealment, long-range and prone modifiers of Brief 01.
- `Encounter` gets positions and move actions, wired to the opportunity-action limits of Brief 03.

## 4. Decisions on gaps and ambiguities (approved by the user, 2026-12-13)

These are project rulings. Code that relies on one cites it as `Brief 04 §4 D<n>`.

- **D1. Drawing lines.** Lines run from the corners of one square of the user's (or origin) space to the corners of the target's squares. A line is blocked only if it passes through the inside of a blocking square, or exactly through the point where two blocking squares meet diagonally. Running along an edge or touching a single corner doesn't block. Line of effect (or sight) exists if at least one line is clear.
- **D2. Distance around walls.** Distance is counted like movement: around blocking squares, without cutting their corners, ignoring creatures and difficult terrain. Charge counts straight through.
- **D3. Closer and farther.** Pulls, pushes and charges measure each step with the plain square count (diagonals 1) that ignores terrain; each step must strictly decrease (pull, charge) or increase (push) it.
- **D4. Push and pull origin.** From the origin square of an area burst; from the user's space for melee, ranged and close attacks.
- **D5. Squeezing.** Only Large and larger creatures can squeeze for now.
- **D6. Vision.** Every creature has normal vision until the senses brief.
