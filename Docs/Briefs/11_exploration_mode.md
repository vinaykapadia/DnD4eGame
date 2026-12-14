# Brief 11: Exploration Mode

Status: **approved** (2026-12-14): the user answered E1, E8, E10 and E16 and took every other suggestion in §5.
The decisions are in §6, which wins over §3 where they differ. No code is written for this brief yet.

Goal: the party walks around a small dungeon in the same 3D view and free camera that combat uses. When a fight starts,
the world freezes, the grid fades in over the floor and play becomes turn-based with the rules already built (Briefs
01–10). When the fight is over, the grid fades out and the party walks on. Between fights the party rests and spends
healing surges. A few skill checks that belong to exploration are included, kept small on purpose.

This builds on Brief 06 D1 (one shared world and camera, grid over the ground), D8 (monsters are always run by the
computer in the game) and the user's notes: the grid appears by itself in combat and is hidden out of combat; the manual
grid toggle stays as a test tool only.

## 1. Corpus files consulted

| File | Sections used |
|---|---|
| `10_runtime/01_gm_procedure.md` | §4 The Play Loop, Exploration, Passing Time and Rest; §5 Starting the Encounter (steps 1–8), Ending the Encounter, Running Monsters (morale default) |
| `02_combat_and_conditions.md` | §1 The Combat Sequence, Surprise (RC p. 191), Initiative (RC pp. 192–193), Monster Readiness (DMG p. 36), Blocked Vision and Surprise, Doors and Surprise (DMG p. 37), Searching the Room (DMG p. 41), When Is an Encounter Over? (DMG p. 41); §11 Hit Points and Healing, Dying and Death (RC pp. 256–261) |
| `01_core_mechanics_and_skills.md` | §1 Passive Skill Checks (DMG p. 26); §3 Opposed Checks, Taking 10, Passive Checks, Aid Another, Group Checks (RC p. 128), Knowledge and Monster Knowledge Checks (RC pp. 129–130), Perception (RC pp. 150–151), Stealth (RC pp. 152–154), Thievery (RC pp. 155–156); §5 Vision and Light, Movement between Encounters (RC pp. 168–171), Interacting with the Environment (RC pp. 173–177); §6 Rest and Recovery (RC pp. 172–173), Action Points and Milestones (RC pp. 235–236) |
| Briefs 03, 06, 09, 10 | Turn flow, the shared view (D1), party turns (§6 house rule), learned monster defenses (F8) |

## 2. Rules extracted

**Modes of play.** The game moves among setup, exploration, conversation, encounter and passing time (DMG pp. 20–21,
GM procedure §4). This brief covers exploration, encounter start and end, and passing time (rests).

**Moving between encounters (RC pp. 168–171).** Speed 5 covers 250 feet a minute, speed 6 300 feet (60 squares a
minute, so 1 square a second), speed 7 350 feet. A group moves at its slowest member's pace. Hustling doubles speed for
an hour; trips under an hour can be made at double speed. A marching order is set in advance.

**Noticing things.** Conspicuous things are seen automatically (RC pp. 166–168). Passive check = 10 + skill bonus; passive
Perception decides what the party notices on entering an area, including hidden creatures and objects (DMG p. 26).
A passive Perception that ties a Stealth check notices the creature if its Perception modifier is higher (RC p. 128).

**Stealth (RC pp. 152–154).** Made at the end of a move, opposed by each observer's passive Perception; −5 if the
creature moved more than 2 squares, −10 if it ran. Needs superior cover, total concealment or being out of the
observer's line of sight (outside combat the DM may allow it against a distracted observer). Hidden ends on attacking,
on making noise, and when a passive Perception beats a new check.

**Surprise (RC p. 191).** One side notices the other without being noticed. A sneaking group usually makes a group
Stealth check (or the member with the lowest modifier checks for all) against passive Perception. In the surprise
round, surprised creatures take no actions at all and grant combat advantage; everyone else gets one standard, move or
minor action, no action points. The rules engine already has the surprise round (`ActionBudget`, `ActionPointPool`,
the Surprised condition).

**Group check (RC p. 128).** Everyone rolls; if at least half succeed, the group succeeds.

**Monster readiness (DMG p. 36).** Asleep (−5 Perception, surprised when it wakes), distracted (−2), ready (+0, the
default), alert (active Perception every round; back to ready after 10 minutes with no threat).

**Doors (DMG p. 37; RC pp. 173–175).** A door blocks sight and muffles sound. A party that moves normally is heard by
monsters behind a door on a DC 25 Perception check; a quiet party makes a Stealth check with +5 and the result is the
monsters' DC. Monsters that hear the party can't be surprised; a party that opens a door ready for a fight can't be
surprised unless the monsters are hiding in ambush. Opening a door is a minor action; forcing it is a Strength check
(wooden 13, reinforced 16, barred 20, iron 23); a lock is a Thievery check (listed DC, else hard; +2 with thieves' tools).

**Starting an encounter (GM procedure §5).** Readiness and surprise; place every creature in squares; monster knowledge
checks (no action, moderate DC of the monster's level: name, origin, type, temperament and keywords; hard DC adds
resistances, vulnerabilities and what its powers do); tell the players about rule-changing monster abilities; roll
initiative once (one roll per kind of monster); surprise round; rounds.

**Ending an encounter (DMG p. 41; GM procedure §5).** It ends when the monsters are dead, fled or surrendered and the
heroes take a short rest. "Until the end of the encounter" effects last about 5 minutes, and never carry across a short
rest. XP: total XP of overcome monsters (killed, routed or captured) divided by the number of heroes. Every second
encounter since the last extended rest is a milestone: 1 action point each. Back-to-back fights with no rest between
them are treated as one encounter.

**Morale (corpus convention, GM procedure §5 Running Monsters).** An intelligent monster flees or surrenders when it is
bloodied and its side has lost its leader or half its number; minions flee when the last non-minion falls; mindless
creatures, constructs, undead under orders and lair defenders fight to the end. Fled or captured monsters count as
overcome.

**Rests (RC pp. 172–173).** Short rest: about 5 minutes; encounter powers and second wind return; spend any number of
healing surges; temporary hit points end; three failed death saves only kill "before a short or extended rest". Extended
rest: at least 6 hours, once a day, then 12 hours before another; all hit points, surges and daily powers return; action
points reset to exactly 1. The rules engine already has `Combatant.ShortRest()` and `PowerUsage.ExtendedRest()`.

**Searching (DMG p. 41; RC pp. 173–177).** With no time pressure, use the best searcher's passive Perception + 10 and
count a minute or two. Easy: a valuable in a chest of junk. Moderate: a secret latch or compartment. Hard: a secret door.

**Dying (RC pp. 260–261).** A dying hero makes a death saving throw at the end of each of its turns. The corpus says
nothing about what happens to a dying hero, or to save-ends and ongoing effects, once the monsters are gone and turns
stop (question E9).

## 3. Proposed design

### 3.1 One world, three states
- A pure C# **`ExplorationSession`** in `Core/Exploration/` owns the level, the party, the monster groups and a game
  clock. Its states: **Exploring**, **Combat** (wraps the existing `CombatSession`) and **Resting**. The heroes are
  the same `Combatant` objects in all three, so hit points, surges, expended powers, action points and effects carry
  over between fights with nothing copied.
- **Levels are built on squares.** A level is a larger map in the existing `maps` JSON row format, plus doors (closed,
  locked, secret), the party's start, and monster groups (below). The grid is fixed to the world, so a square out of
  combat is the same square in combat. Walls and floor are drawn from the map as they are now.
- **The grid shows only in combat.** It fades in over the fight's area when combat starts and fades out when it ends.
  The test toggle stays.

### 3.2 Moving the party out of combat
- Click the floor to move. By default the whole party moves, the first hero on the path and the others following in
  **marching order** (the order heroes were picked on the party screen, which can be changed there). Click a hero's
  portrait first to move that hero alone, for example to scout.
- Paths use the existing `Pathfinder` on squares; the creatures glide smoothly along them. There are no actions,
  turns or opportunity attacks out of combat.
- **Game time** runs on its own clock, one game minute per real second while exploring, unless paused (§6 E1).
- **Sneak** toggle for the party (question E4).

### 3.3 Monster groups and awareness
Each monster group in the level data has: its monsters and squares; a **readiness** (asleep, distracted, ready, alert);
an **area** (the room or squares it watches and hears); whether it is **hidden** in ambush; and whether it **joins** a
nearby fight it hears (question E7). Monsters stay at their posts in this brief; patrols come later.

Awareness, checked as the party moves:
- **A ready group sees a hero** who enters its area within its line of sight (all test areas are lit; question E14).
  The heroes see it at the same moment, so neither side is surprised. Combat starts.
- **Sneaking party** (question E4): when it first comes into a group's area out of its sight (behind a door, round a
  corner), it makes one Stealth check against the group; the group's passive Perception has its readiness modifier.
  On a success the group is unaware. An unaware ready group still sees heroes who step into its line of sight; an
  asleep or distracted one may not (RC Stealth, "outside combat the DM may allow it against a distracted target").
- **Doors** follow DMG p. 37: a non-sneaking party is heard on DC 25; a sneaking one makes Stealth +5.
- **Ambush:** a hidden group rolls Stealth against each hero's passive Perception when the party enters its area. Heroes
  who beat it see the group (and are not surprised); heroes who don't will be surprised when it attacks, which it does
  when the first hero comes adjacent or the party would walk past.

### 3.4 Starting combat
Combat starts when a group notices the party, when an ambush springs, or when you start it: with an unaware group in
view, click **Attack** on one of its monsters, or open its door ready to fight (question E6). Then, in the order of the GM
procedure §5:
1. The world freezes; every moving creature stops in the square it is in or entering (question E3).
2. **Surprise**, creature by creature, from §3.3: every monster in an unaware group is surprised, and so is every hero
   who failed to spot an ambush.
3. The grid fades in over the fight's area; the camera keeps its free controls and pans to the first creature.
4. **Monster knowledge** checks for each hero against each new kind of monster (question E13).
5. **Initiative** as now (one roll per hero, one per kind of monster, Brief 09 §6 split turns for heroes next in line).
6. **Surprise round** if anyone is surprised, then rounds.

### 3.5 Ending combat
- Combat ends when every monster is dead, knocked unconscious, fled out of sight of all heroes, or has surrendered
  (morale, question E8). If the whole party is dying or dead, the fight is lost (question E10).
- **Wrap-up:** XP of overcome monsters goes into the party's single XP bank (§6 E16); the encounter count goes up and every second one is a milestone
  (+1 action point each); the log says so.
- "Until the end of the encounter" effects stay until a short rest or 5 minutes of game time.
- A hero still dying, or with save-ends or ongoing effects, when the last monster goes: question E9.
- The grid fades out and the party can move again. A new group that notices the party within 5 minutes with no rest
  between starts a new combat, but the encounter count treats both as one encounter (DMG p. 41).

### 3.6 Between fights
- **Short rest** button (5 minutes of game time), only while no monster group is aware of the party. Encounter powers and
  second wind return, temporary hit points end, "until the end of the encounter" effects end. A panel lets each hero
  spend healing surges: "Heal up" spends the fewest surges to reach full hit points (or as close as the surges allow),
  and each hero's count can be changed before confirming (question E11).
- **Extended rest** button (6 hours), once per 24 hours of game time with 12 hours between starts (question E12).
- Powers out of combat: question E15.

### 3.7 Skill checks in exploration (kept small)
- **Passive Perception** is automatic: spotting hidden monsters (§3.3) and secret doors when a hero comes within a few
  squares (hard DC of the level).
- **Search** button in a room: takes 2 minutes of game time and uses the best passive Perception + 10 (DMG p. 41).
- **Doors:** open (minor action, free out of combat); a stuck or locked door offers **Force** (Strength, RC table) or
  **Pick lock** (Thievery, trained not required unless the DM says so) with the hero you choose; a failed check can be
  retried, but each try is noise that monsters behind the door may hear (DMG p. 37: more than one attempt to break a door
  down gives the party away).
- Out of scope here: traps, light and darkness, skill challenges, conversation and Insight, overland travel.

### 3.8 The test level
A generated scene, **Kobold Warren**, built the same way as the sandbox (CLAUDE.md, scenes from editor scripts): an
entrance, a corridor and three rooms.
- Room 1: a ready group in a lit hall (standard fight for four), seen as soon as the party walks in.
- Room 2: behind a closed door, an asleep group (a chance to surprise it, or to wake it by forcing the door).
- Room 3: behind a secret door, hidden Tunnelers in ambush.
Monsters are the existing kobolds; when the separate monster work adds more level 1–3 creatures, they can be swapped in
through the data files. The sandbox fights stay for testing.

### 3.9 Code and tests
- `Core/Exploration/`: `ExplorationSession`, `GameClock`, `LevelDefinition` (maps, doors, groups), `Awareness`
  (Stealth, passive Perception, readiness, surprise), `EncounterStart` (builds a `CombatSession` from the world),
  `EncounterWrapUp` (XP, milestones, action points), `Rest` (short and extended rests, surge spending).
- `Data/`: loaders for level JSON under `Assets/Content/levels/`, with design notes like the maps.
- `Presentation/`: an exploration controller (click to move, sneak, rest, search, doors), grid fade in and out, and the
  level scene generator.
- EditMode tests: awareness and surprise cases (each readiness, doors, ambush, ties), positions at combat start,
  combat end and wrap-up (XP split, milestones), rests (surges, powers, action points, 24-hour limit), search and doors,
  and a scripted walk through Kobold Warren with autoplay fights.

## 4. Not in this brief
Patrolling and wandering monsters, traps and hazards, light and vision, conversation, skill challenges, treasure and
items, levelling up, saving and loading, overland travel, party retreat (unless E10 says otherwise), and settings for
which interrupt powers the player handles (Brief 06 D9, later).

## 5. Questions and suggested defaults

Answer by number; "all as suggested" takes every suggestion.

| # | Question | Suggestion |
|---|---|---|
| E1 | Game time out of combat: the rules give 1 square a second at speed 6. Should the walk on screen match that? | Count game time by the rules (distance ÷ speed), but let the party walk on screen about twice as fast, so moving around isn't slow. Time matters only for rests and 5-minute effects. |
| E2 | Moving the party: together in marching order by default, with a click on a portrait to move one hero alone? | Yes. Marching order is the order picked on the party screen, changeable there. |
| E3 | Where do heroes stand when combat starts? The rules say "establish positions" but not how. | Each creature stays in the square it is in (or entering) when the world freezes. No rearranging, since that would let you undo a bad approach. |
| E4 | Sneaking: the rules allow a group Stealth check (at least half the heroes succeed) or the lowest modifier rolling for all. Which, and does sneaking slow the party? | Group check: each hero rolls Stealth against the group's best passive Perception (with its readiness modifier), −5 for moving more than 2 squares (RC Stealth), +5 through a door (DMG p. 37). No slowdown, since the corpus has none. |
| E5 | Ambushes: hidden monsters roll Stealth against each hero's passive Perception, and only heroes who fail are surprised? | Yes, as in §3.3. |
| E6 | Starting a fight yourself against an unaware group: an Attack button on a monster, and opening its door ready to fight? | Yes. The monsters in that group are surprised; any other group follows its own awareness. |
| E7 | Other groups nearby: the Listen DC for a battle is 0 (+5 through a door, +10 through a wall, +2 beyond 10 squares), so nearly every group nearby hears a fight. Do they come? | Each group's data says "joins" or "holds". A joining group enters at the start of the next round, rolls its own initiative and is counted in the same encounter. Default "holds" in the test level, with one joining group to test it. |
| E8 | Fleeing and surrender: adopt the corpus's morale default now? | Yes. A fleeing monster runs away from the heroes and is removed once no hero can see it; it counts as overcome for XP and doesn't come back. Surrender ends that monster's part in the fight the same way. |
| E9 | A hero is still dying, or has save-ends or ongoing effects, when the last monster goes. The corpus doesn't say. | Keep the grid and turns for the heroes only (death saves, saves, ongoing damage, first aid) until nobody is dying and no save-ends or ongoing effect is left, with a "Skip rounds" button that plays them out. Then return to exploration. |
| E10 | Losing and leaving: can the party flee a fight? What happens if all heroes are down? Does a dead hero stay dead? | No fleeing in this brief. All heroes dying or dead with nobody able to help is a defeat screen with "Restart level" (there is no saving yet). A dead hero in a won fight stays dead for the run; Raise Dead comes with rituals later. |
| E11 | Short rest: allowed anywhere no monster is aware of the party, with the "Heal up" helper? | Yes. Nothing interrupts a rest in this brief, since there are no wandering monsters yet. |
| E12 | Extended rest: anywhere safe, or only at marked camp spots? | Anywhere no monster is aware of the party, once per 24 hours of game time. Camp spots can come with wandering monsters later. |
| E13 | Monster knowledge checks at the start of a fight? The corpus allows reserving information for trained heroes. | Yes: each hero rolls automatically, trained or not, once per kind of monster; results show in the monster panel (keywords on moderate; resistances, vulnerabilities and power text on hard). Names stay shown as now. Defenses are still learned from attacks (Brief 10 F8). |
| E14 | Light and darkness (torches, darkvision, dim light concealment): now or later? | Later. Every area of the test level is brightly lit. |
| E15 | Using powers out of combat (for example a cleric's healing before a rest, or a wizard's utility): now or later? | Later. Out of combat, healing is surges in a short rest. |
| E16 | XP and levels: XP is recorded per hero and milestones give action points. Levelling up waits for its own brief? And does a hero who died in the fight count in the XP split? I found no rule for that. | Yes, levelling waits. A dead hero counts in the split (it took part), so the survivors' share doesn't grow when someone dies. |
| E17 | The test level: Kobold Warren as in §3.8, with today's kobolds? | Yes; new monsters from the separate monster work can be dropped in through the data files. |
| E18 | Doors: force and pick lock as in §3.7, with each failed try heard by monsters behind the door? | Yes. Locked doors appear only in the test level for now. |

## 6. Decisions (2026-12-14)

- **E1 (user's house rule for time).** Out of combat the clock runs at one game minute per real second while the party
  explores, and stops while the game is paused. The time of day is always on screen. In the final game time will keep
  moving one minute at a time while the party explores; this brief builds that clock at the 1 minute per second rate.
  The corpus ties time to distance walked (RC pp. 168–171), so this is a design choice, not a corpus rule. Readings
  taken for building, to be changed if the user prefers:
  - The clock is independent of walking: the party walks on screen at a comfortable pace, and distance doesn't set time.
  - **Pause** (a button and the Space key) stops the clock and all movement; you can still look around, open panels
    and change marching order. Combat doesn't use the minute clock: each round adds 6 seconds.
  - A short rest moves the clock on 5 minutes and an extended rest 6 hours, at once.
  - "Until the end of the encounter" effects that outlast a fight end after 5 game minutes (about 5 real seconds of
    exploring) or at a short rest, whichever comes first. The extended rest limit counts game hours, so a new one is
    allowed 12 game hours after the last one started (12 real minutes of exploring).
  - The first game starts on day 1 at 8:00 in the morning. The clock shows day and time, for example "Day 1, 8:14 AM".
- **E8.** As suggested. Later, once levels are built, a fleeing monster may run to another group instead of leaving.
- **E10.** As suggested. Party retreat comes later.
- **E16 (user's house rule for XP).** Levelling waits for its own brief. The party has **one XP bank**: the XP of every
  overcome monster goes into it whole, and every hero is always at the party's level. The corpus divides XP among the
  characters (RC pp. 289–293), so this replaces the per-hero split; the question of whether a dead hero counts in the
  split no longer comes up. The bank is shown on the party panel.
- **E2–E7, E9, E11–E15, E17, E18:** as suggested.

## 7. Build notes (2026-12-14)

Built as approved. Core: `Assets/Scripts/Core/Exploration/` (ExplorationSession, GameClock, SkillChecks, Morale,
LevelDefinition, LevelChecks); test level `Assets/Content/levels/kobold-warren.json`; tests
`Assets/Tests/EditMode/ExplorationTests.cs`; presentation `CombatController.Exploration.cs` (the "Explore" buttons on the
hero select screen, or `-level kobold-warren` on the command line). Readings taken where the corpus left a gap, each
easy to change:

- A group that is not sneaked past rolls Perception against DC 20 to hear an ordinary walk (DC 25 through a door); one
  approach check per group, not per square.
- A monster's skill not listed in its stat block is its ability modifier + half its level. No thieves' tools bonus on
  lock picking yet, because the equipment content has none.
- Monster knowledge from Brief 10 (learned defenses) starts fresh in each fight.
- A group that hears a fight joins at the start of the next round (round 2 at the earliest), rolling initiative then.
- Effects that last "until the end of the encounter" end when the fight ends.
- Creatures not in a fight are drawn on the board but are not on the fight's grid.
- "Mindless" for morale means Intelligence 5 or lower; all undead and constructs fight to the end, as do lair defenders.
- Unconscious but stable heroes may spend surges in a short rest; unconscious heroes are carried along when the party walks.
- Rests are refused while any group knows the party is there. In the test level the hall fight wakes the den, so the party
  can't rest until the den is dealt with. Say if that is too strict.
- The elf's group Perception bonus is not applied yet. The grid "fade" is a plain show and hide.
