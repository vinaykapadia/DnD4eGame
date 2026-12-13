---
file: "07_monsters_and_traps/02_traps_hazards_diseases.md"
title: "Traps, Hazards, Diseases, Curses and Terrain"
load_for: "Placing or running traps, hazards, diseases and curses"
---

# Traps, Hazards, Diseases, Curses and Terrain

Book by book: traps and hazards (DMG, DMG2, DMA2009, plane books), diseases and afflictions (DMG, ECG, FRCG, MOTP, BOVD), vile curses, terrain and encounter rules (BOVD), Athasian fantastic terrain and hazards (DSCC), and the hazards printed in setting and plane chapters. A disease or hazard that a monster book prints inside a monster family (for example MM Filth Fever, MVNV Living Walls) stays with that family in the tier files; the index lists every one. General trap and hazard rules: `01_core_mechanics_and_skills.md`; disease track rules: `02_combat_and_conditions.md`.

## DMG: Dungeon Master's Guide (Dungeons & Dragons 4th Edition Roleplaying Game Core Rules)

### Example Diseases (DMG p. 49–50)

Track states run from left (cured) to right (final state).

| Disease | Level | Attack | Endurance DCs | Track (left → right) |
|---|---|---|---|---|
| **Blinding Sickness** (often spread in tainted water) | 9 | +12 vs. Fortitude | Improve 20, maintain 15, worsen 14 or lower | Cured → **Initial Effect:** loses one healing surge that it can't regain until cured → Vision blurred: creatures beyond 10 squares of it have concealment → **Final State:** blinded |
| **Mummy Rot** (delivered by a mummy's attack) | 11+ | See mummy lord and mummy champion templates (DMG p. 179) | Improve 15 + two-thirds mummy's level, maintain 10 + two-thirds mummy's level, worsen 9 + two-thirds mummy's level or lower | Cured → **Initial Effect:** regains only half the normal hit points from healing effects → Regains only half the normal hit points from healing effects; also takes 10 necrotic damage, which can't be healed until cured → **Final State:** dies |
| **Cackle Fever** | 12 | +16 vs. Fortitude | Improve 22, maintain 17, worsen 16 or lower | Cured → **Initial Effect:** begins each day with no action points; each time it becomes bloodied, it laughs uncontrollably and is dazed (save ends); both apply until cured → Can't gain or use action points → **Final State:** catatonic and unable to take any actions |
| **Shakes** | 14 | +18 vs. Fortitude | Improve 23, maintain 18, worsen 17 or lower | Cured → **Initial Effect:** speed reduced by 1 until cured → Slowed → **Final State:** immobilized |
| **Mindfire** | 16 | +18 vs. Will | Improve 25, maintain 20, worsen 19 or lower | Cured → **Initial Effect:** vulnerable 10 psychic until cured → Each time it becomes bloodied, it is dazed and takes ongoing 10 psychic damage (save ends both) → **Final State:** dazed |
| **Hellfever** | 21 | +24 vs. Fortitude | Improve 28, maintain 23, worsen 22 or lower | Cured → The initial effect's penalty becomes –1 → **Initial Effect:** –2 penalty to attacks and checks until cured → Weakened → **Final State:** dazed |
| **Slimy Doom** (Abyssal parasites) | 23 | +26 vs. Fortitude | Improve 30, maintain 25, worsen 24 or lower | Cured → Regains one of its lost healing surges (loses that surge again if its condition worsens) → **Initial Effect:** loses two healing surges until cured → Each time it becomes bloodied, it gains ongoing 10 necrotic damage (save ends); if this reduces it to 0 hit points, it turns into infectious slime from the inside out and dies → **Final State:** at the moment of the failed Endurance check and each time it takes damage, it gains ongoing 30 necrotic damage (save ends); if this reduces it to 0 hit points, it turns into infectious slime from the inside out and dies |

> **Errata (Rules Update 08/2012):** The Endurance DC lines of all seven example diseases were replaced with lower DCs (Mummy Rot now scales with two-thirds of the mummy's level) (DMG p. 49–50).

### Sample Traps and Hazards (DMG p. 87–93)

#### False-Floor Pit Trap (DMG p. 87) [Pre-MM3 Math]
**Level 1 Warder — XP 100**
- **Trap:** a 2-by-2 section of floor hides a 10-foot-deep pit.
- **Perception:** DC 20: the character notices the false stonework.
- **Trigger:** the trap attacks when a creature enters one of its four squares.
- **Attack:** Immediate Reaction · Melee
  - **Target:** the creature that triggered the trap
  - **Attack:** +4 vs. Reflex
  - **Hit:** the target falls into the pit, takes 1d10 damage, and falls prone.
  - **Miss:** the target returns to the last square it occupied, and its move action ends immediately.
  - **Effect:** the false floor opens and the pit is no longer hidden.
- **Countermeasures:**
  - An adjacent character can trigger the trap with a DC 10 Thievery check (standard action); the floor falls into the pit.
  - An adjacent character can disable the trap with a DC 25 Thievery check (standard action); the floor becomes safe.
  - A character who makes an Athletics check (DC 11, or DC 21 without a running start) can jump over the pit.
  - A character can climb out with a DC 15 Athletics check.
- **Upgrade to Elite (200 XP):** increase the Perception and Thievery DCs by 2. The pit is 20 feet deep and filled with poisoned spikes. A character who falls in takes 3d10 damage + ongoing 5 poison damage (save ends).

#### Rockslide Hazard (DMG p. 87) [Pre-MM3 Math]
**Level 1 Lurker — XP 100**
- **Hazard:** rocks tumble down to a target square and make a burst 3 attack.
- **Perception:** characters can't use Perception to detect this hazard.
- **Additional Skills:** DC 20 Nature or Dungeoneering: the character notices an unstable rock formation.
- **Initiative:** +3
- **Trigger:** random, caused by others' actions, or timed. When triggered, the rockslide rolls initiative. Between the trigger and its attack, characters in the area know a rockslide is beginning and the area it will affect.
- **Attack:** Standard Action · Close burst 3
  - **Targets:** creatures in burst
  - **Attack:** +4 vs. Reflex
  - **Hit:** 2d6 + 2 damage
  - **Miss:** half damage
  - **Sustain Standard:** the rockslide continues for 1d4 rounds. The burst area is difficult terrain during and after the rockslide.
- **Countermeasures:** a character in the area can use natural openings to avoid damage with a DC 25 Nature or Dungeoneering check. On a success, the character takes half damage (no damage if the attack misses).

[Sic: printed "Standard Reaction"; the action is taken on the rockslide's initiative.]

#### Spear Gauntlet Trap (DMG p. 87) [Pre-MM3 Math]
**Level 2 Obstacle — XP 125**
- **Trap:** five squares in the room contain hidden spears that thrust up when triggered. The trigger plates and spear devices connect to a key-operated control panel on a nearby wall.
- **Perception:** DC 20: the character notices the trigger plates. DC 25: the character notices the hidden control panel.
- **Trigger:** the trap (five randomly placed squares) attacks when a creature enters a trigger square or starts its turn on one. All five spears thrust up at once, attacking anyone on a trigger square.
- **Attack:** Opportunity Action · Melee
  - **Target:** all creatures on trigger squares when the trap activates
  - **Attack:** +7 vs. AC
  - **Hit:** 1d8 + 3 damage
- **Countermeasures:**
  - A successful Athletics check (DC 6, or DC 11 without a running start) jumps over a single pressure plate square.
  - An adjacent character can disable a trigger plate with a DC 25 Thievery check.
  - A creature adjacent to the control panel can disable the entire trap with a DC 20 Thievery check.
  - A DC 20 Dungeoneering check grants the party a +2 bonus to Thievery checks to delay or disable the trap.
  - A character can ready an action to attack the spears (AC 13, other defenses 10; hp 10). Destroying the spears in one square makes that trigger plate useless.
  - A character can attack a trigger plate or the control panel (AC 12, other defenses 10; hp 30; resist 5 all). Destroying a trigger plate makes it useless; destroying the control panel disables the entire trap.
- **Upgrade to Elite (250 XP):** increase the trapped squares to 10 and the Perception and Thievery DCs by 2.

#### Magic Crossbow Turret Trap (DMG p. 88) [Pre-MM3 Math]
**Level 3 Blaster — XP 150**
- **Trap:** two crossbows attack each round on their initiative after they are triggered.
- **Perception:** DC 20: the character notices the trigger plates. DC 25: the character notices the hidden turret emplacements. DC 25: the character notices the hidden control panel.
- **Initiative:** +3
- **Trigger:** the trap activates and rolls initiative when a character enters one of the four trigger squares in the room.
- **Attack:** Standard Action · Ranged 10
  - **Targets:** each crossbow attacks one intruder; it magically distinguishes intruders from natives of the dungeon.
  - **Attack:** +8 vs. AC
  - **Hit:** 1d8 + 3 damage
- **Countermeasures:**
  - A successful Athletics check (DC 6, or DC 11 without a running start) jumps over a single trigger plate square.
  - An adjacent character can disable a trigger plate with a DC 25 Thievery check.
  - Attacking a trigger plate (AC 12, other defenses 10) only triggers the trap.
  - A character can attack a turret (AC 16, other defenses 13; hp 38). Destroying a turret stops its attacks.
  - A skill challenge can deactivate the control panel: DC 20 Thievery, complexity 2 (6 successes before 3 failures). Success disables the trap. Failure makes the control panel explode (close blast 3, 2d6 + 3 damage to all creatures in the blast), and the trap remains active.
- **Upgrade to Elite (300 XP):** increase the Perception and Thievery DCs by 2. Increase the turrets to four.

> **Errata (Rules Update 08/2012):** The Hit line changed from 2d8 + 3 to 1d8 + 3 damage (DMG p. 88).

#### Doomspore Hazard (DMG p. 88) [Pre-MM3 Math]
**Level 3 Obstacle — XP 150**
- **Hazard:** a doomspore fills a square (difficult terrain). When triggered, it releases a cloud of spores.
- **Perception:** no check is necessary to notice the fungus.
- **Additional Skill:** Dungeoneering DC 20: the character identifies the fungus as doomspore.
- **Trigger:** a creature enters its square, kicks or pokes it from an adjacent square, or attacks it in any way. A **bloodied** character in the initial burst, or one that begins its turn in a doomspore cloud, is attacked by the poison.
- **Attack:** Standard Action · Close burst 1
  - **Target:** bloodied creature in burst
  - **Attack:** +6 vs. Fortitude
  - **Hit:** 1d10 poison damage and ongoing 5 poison damage (save ends).
  - **Effect:** the cloud provides concealment for creatures inside it. It persists until the end of the encounter or for 5 minutes. Once a patch creates a cloud, it can't create another for 24 hours.
- **Countermeasures:** a character can move into a doomspore square without triggering it with a DC 25 Dungeoneering check; the move must end in the doomspore's square.
- **Upgrade to Elite (300 XP):** increase the Dungeoneering DCs by 2. Increase the damage to 3d10 poison damage and ongoing 5 poison damage (save ends).

> **Errata (Rules Update 08/2012):** XP 350 became XP 150, and "Upgrade to Elite (700 XP)" became 300 XP (DMG p. 88).

#### Pendulum Scythes Trap (DMG p. 88) [Pre-MM3 Math]
**Level 4 Lurker — XP 175**
- **Trap:** each row of squares in the chamber has a scything blade. On its turn, a blade sweeps through one random row, attacking all creatures in it.
- **Perception:**
  - DC 17: thin, shallow cuts across the floor at 5-foot intervals.
  - DC 22: thin slots across the ceiling matching the floor cuts. A DC 15 Dungeoneering check then recognizes these as signs of a scything blades trap.
  - DC 22: the pressure plates at the room's entrance.
  - DC 27: the hidden control panel, if within line of sight.
- **Initiative:** +6
- **Trigger:** the trap rolls initiative when a creature enters one of the six pressure plate squares at the room's entrance. A creature with the key can trigger it from the control panel at the far end of the room as a standard action.
- **Attack:** Standard Action · Melee
  - **Targets:** all creatures in a row of squares (roll randomly each round)
  - **Attack:** +9 vs. AC
  - **Hit:** 2d8 + 4 damage and secondary attack
  - **Secondary Attack:** +7 vs. Fortitude. **Hit:** push 1 (in the direction of the blade's movement), knock the target prone, and ongoing 5 damage (save ends).
- **Countermeasures:**
  - A DC 22 Dungeoneering check as a minor action determines the row the trap will attack on its next turn.
  - A character can ready an action to attack a pendulum blade (AC 15, other defenses 12; hp 48). Destroying a blade makes that row safe.
  - A skill challenge can deactivate the control panel: DC 22 Thievery, complexity 1 (4 successes before 3 failures). Success disables the trap. Failure causes 1d4 + 1 blades to attack each round. *(Errata: "2 failures" became "3 failures," DMG p. 88.)*
- **Upgrade to Elite (350 XP):** two blades attack each round on separate initiative counts. The characters' enemies know the blades' logic and avoid the rows they attack.

#### Whirling Blades Trap (DMG p. 89) [Pre-MM3 Math]
**Level 5 Obstacle — XP 200**
- **Trap:** a whirling blades contraption emerges and spins like a top, moving its speed in a random direction and attacking each round.
- **Perception:** DC 22: trigger plates around the chamber. DC 27: the hidden control panel.
- **Initiative:** +7 · **Speed:** 4
- **Trigger:** when a character moves into a trigger square, the contraption emerges and attacks.
- **Attack:** Standard Action · Close burst 1
  - **Targets:** all creatures in burst
  - **Attack:** +10 vs. AC
  - **Hit:** 3d8 + 3 damage
- **Countermeasures:**
  - A skill challenge can deactivate the control panel: DC 22 Thievery, complexity 2 (6 successes before 3 failures). Success disables the trap. Failure makes the blades act twice in the round (roll a second initiative for the trap).
  - A character can attack the contraption (AC 16, other defenses 13; hp 55; resist 5 all) or the control panel (AC 14, other defenses 11; hp 35; resist 5 all). Destroying either disables the entire trap.

#### Treacherous Ice Sheet Hazard (DMG p. 89) [Pre-MM3 Math]
**Level 5 Obstacle — XP 200**
- **Hazard:** a sheet of ice fills 10 contiguous squares, turning them into difficult terrain.
- **Perception:** no check is necessary to notice the ice.
- **Additional Skill:** Nature DC 22: the character identifies the squares of treacherous ice.
- **Trigger:** the ice attacks when a creature enters or begins its turn in a square of treacherous ice, or stands up from prone in one.
- **Attack:** Opportunity Action · Melee
  - **Target:** creature on the ice
  - **Attack:** +8 vs. Reflex
  - **Hit:** 1d6 + 2 damage and the target falls prone. If the creature is already prone, it takes no damage, but its turn ends immediately.
- **Countermeasures:** with a DC 27 Acrobatics check and a move action, a character can move into a square of treacherous ice without risk of falling. If the check fails or the character moves more than 1 square, the ice attacks.
- **Upgrade to Elite (400 XP):** increase the Nature checks and attack modifiers by 2. Increase the sheet to 20 squares.

#### Poisoned Dart Wall Trap (DMG p. 89) [Pre-MM3 Math]
**Level 6 Blaster — XP 250**
- **Trap:** each round on its initiative, the trap fires a barrage of poison darts that randomly attack 2d4 targets in range.
- **Perception:** DC 22: the small holes in the walls. DC 27: the tripwire trigger.
- **Initiative:** +7
- **Trigger:** when a character moves across the tripwire at the chamber's entrance, the trap rolls initiative.
- **Attack:** Standard Action · Ranged 20
  - **Targets:** 2d4 targets in range
  - **Attack:** +11 vs. AC
  - **Hit:** 1d8 + 2 damage and ongoing 5 poison damage (save ends).
- **Countermeasures:**
  - An adjacent character can disable the tripwire with a DC 30 Thievery check.
  - A character who moves no more than 1 square on a turn gains a +5 bonus to AC against the darts.
- **Upgrade to Elite (500 XP):** increase the Perception and Thievery DCs by 2. The trap fires 4d4 darts that deal 1d8 + 2 damage and ongoing 10 poison damage (save ends).

#### Glyph of Warding Trap (DMG p. 90) [Pre-MM3 Math]
**Level 7 Warder — XP 300**
- **Trap:** a magical glyph wards a portal and explodes with arcane fury when triggered.
- **Perception:** DC 28: the character notices the glyph.
- **Additional Skill:** Arcana DC 24: the character spots the glyph and provides a +2 bonus to Thievery checks to disable it.
- **Trigger:** a creature tries to open or pass through the guarded portal.
- **Attack:** Immediate Reaction · Close burst 3
  - **Targets:** all creatures in burst
  - **Attack:** +10 vs. Reflex
  - **Hit:** the glyph is designed with one of these effects:
    - 4d6 + 4 fire damage and ongoing 5 fire damage (save ends)
    - 4d6 + 4 cold damage and immobilized (save ends)
    - 4d6 + 4 thunder damage and dazed (save ends)
    - 4d6 + 4 lightning damage and dazed (save ends)
    - 4d6 + 4 acid damage and ongoing 5 acid damage (save ends)
    - 4d6 + 4 necrotic damage and –2 attack penalty (save ends)
    - 4d6 + 4 radiant damage and blinded (save ends)
- **Countermeasure:** an adjacent character can disable the glyph with a DC 28 Thievery check.
- **Upgrade to Elite (600 XP):** increase the Perception, Thievery, and Arcana DCs by 4. Add to the attack — **Aftereffect:** 4d6 + 4 damage of the same type as the glyph's original damage.

#### Daggerthorn Briar Hazard (DMG p. 90) [Pre-MM3 Math]
**Level 7 Obstacle — XP 300**
- **Hazard:** a single patch fills 10 contiguous squares, turning them into difficult terrain.
- **Perception:** no check is necessary to notice the briars.
- **Additional Skill:** Nature DC 24: the character identifies the patch as daggerthorn briar.
- **Trigger:** the briars attack when a creature enters or begins its turn in or adjacent to a daggerthorn square.
- **Attack:** Opportunity Action · Melee
  - **Target:** creature in or adjacent to the briar
  - **Attack:** +12 vs. AC
  - **Hit:** 2d10 + 5 damage, and the target is immobilized until it escapes. The attack deals 3d10 + 5 damage if the target is bloodied.
- **Countermeasures:**
  - Immobilized characters can use Acrobatics or Athletics (DC 20) to free themselves.
  - A character can attack a square of briar (AC 18, other defenses 15; hp 70; vulnerable 10 fire). A destroyed square can't attack and is no longer difficult terrain.
- **Upgrade to Elite (600 XP):** increase the Nature DCs and attack rolls by 2. Increase the size to 15 squares. Elite daggerthorn is not vulnerable to fire.

#### Flame Jet Trap (DMG p. 90) [Pre-MM3 Math]
**Level 8 Blaster — XP 350**
- **Trap:** when triggered, two hidden nozzles in the walls attack each round on their initiative.
- **Perception:** DC 24: the nozzles. DC 28: the control panel on the far side of the room.
- **Initiative:** +5
- **Trigger:** when a character enters a flame jet's blast area, the jet makes its first attack as an immediate reaction, then rolls initiative and attacks each round.
- **Attack:** Immediate Reaction or Standard Action · Close blast 3
  - **Targets:** all creatures in blast
  - **Attack:** +11 vs. Reflex
  - **Hit:** 3d8 + 4 fire damage and ongoing 5 fire damage (save ends).
  - **Miss:** half damage, no ongoing damage.
- **Countermeasures:**
  - An adjacent character can disable one flame jet with a DC 24 Thievery check.
  - A skill challenge can deactivate the control panel: DC 28 Thievery, complexity 1 (4 successes before 3 failures) *(errata, DMG p. 90)*. Success disables the trap. Failure makes the control panel explode (close blast 3, 3d8 + 4 damage to all creatures in the blast), and the trap remains active.
- **Upgrade to Elite (700 XP):** increase the Perception and Thievery checks by 2. Increase the nozzles to 6, or to 3 with a larger area of close blast 5.

#### Caustic Geyser Hazard (DMG p. 91) [Pre-MM3 Math]
**Level 9 Blaster — XP 400**
- **Hazard:** the geyser becomes active when triggered, then attacks every round on its initiative.
- **Perception:** DC 28: the character detects the geyser before moving within 6 squares of it.
- **Additional Skill:** Nature or Dungeoneering DC 24: the character recognizes the danger before moving within 6 squares of it.
- **Initiative:** +3
- **Trigger:** the geyser rolls initiative when one or more characters move within 6 squares of it.
- **Attack:** Standard Action · Close burst 3
  - **Targets:** creatures in burst
  - **Attack:** +12 vs. Reflex
  - **Hit:** 3d8 + 4 acid damage and followup.
  - **Followup:** +10 vs. Fortitude. **Hit:** ongoing 5 acid damage and blinded (save ends).
  - **Miss:** half damage.
- **Countermeasure:** a character in the burst can make a DC 28 Acrobatics check as an immediate interrupt before the attack. On a success, the character takes half damage if the geyser hits and none if it misses.

#### Electrified Floor Trap (DMG p. 91) [Pre-MM3 Math]
**Level 10 Obstacle — XP 500**
- **Trap:** 10 randomly positioned squares contain electrified tiles. When triggered, the trap attacks.
- **Perception:** DC 26: the character can tell whether any adjacent squares contain electrified tiles.
- **Additional Skill:** Arcana DC 22: provides a +2 bonus to Thievery checks to disable a tile.
- **Trigger:** a creature enters or begins its turn in an electrified square.
- **Attack:** Opportunity Action · Melee 1
  - **Target:** creature in a trapped square
  - **Attack:** +13 vs. Fortitude
  - **Hit:** 2d10 + 6 lightning damage. On a critical hit, the target is stunned (save ends).
  - **Miss:** half damage.
- **Countermeasures:**
  - A successful Athletics check (DC 6, or DC 11 without a running start) jumps over a single trapped square.
  - An adjacent character can disable a tile with a DC 26 Thievery check.
- **Upgrade to Elite (1,000 XP):** increase the Perception and Thievery DCs by 2. The attacks deal 3d10 + 6 lightning damage, and the target is stunned (save ends).

#### Spectral Tendrils Trap (DMG p. 91) [Pre-MM3 Math]
**Level 13 Obstacle — XP 800**
- **Trap:** a continuous field of 10 squares. When a creature steps into the area, spectral tendrils lash out and attack it.
- **Perception:** DC 27: something strange about the area ahead, as though a ghostly mist hangs just above the ground.
- **Additional Skill:** Arcana DC 23: the character recognizes the terrain feature (usually a fresco or other art) that is the trap's focus. Arcana DC 31: provides a +2 bonus to Thievery checks to disable the trap.
- **Trigger:** a creature enters or begins its turn in a trapped square.
- **Attack:** Opportunity Action · Melee
  - **Target:** creature in trapped square
  - **Attack:** +18 vs. AC
  - **Hit:** 2d10 + 6 necrotic damage, and the target is dazed until the end of its next turn.
  - **Aftereffect:** dazed until the end of the target's next turn.
- **Countermeasures:**
  - A DC 27 Acrobatics check lets a character move through a trigger square without provoking the attack; the squares count as difficult terrain.
  - An adjacent character can disable a trigger plate with a DC 31 Thievery check.

#### Cave-In Hazard (DMG p. 91) [Pre-MM3 Math]
**Level 13 Lurker — XP 800**
- **Hazard:** when triggered, rocks and debris fall from above, attacking a different part of the area each turn on its initiative.
- **Perception:** DC 31: the ceiling appears unstable.
- **Additional Skill:** Dungeoneering DC 26: same as for Perception.
- **Initiative:** +6
- **Trigger:** random, caused by others' actions, or timed. When triggered, the cave-in rolls initiative. Between the trigger and its attack, characters in the area know a cave-in is beginning. On its turn, it attacks a random square within the encounter area.
- **Attack:** Standard Action · Close burst 1
  - **Targets:** all creatures in burst
  - **Attack:** +16 vs. Reflex
  - **Hit:** 2d12 + 8 damage
  - **Miss:** half damage
  - **Effect:** the burst area becomes difficult terrain.
  - **Sustain Standard:** the cave-in attacks each round, targeting a different square.
- **Countermeasure:** a DC 31 Dungeoneering check as a minor action determines the square the trap will attack on its next turn.

#### Altar of Zealotry Trap (DMG p. 92) [Pre-MM3 Math]
**Level 15 Lurker — XP 1,200**
- **Trap:** a large altar devoted to a dread god tries to dominate those who approach. The trigger area is the entire shrine. It draws energy from living creatures not devoted to its deity and functions only while such creatures are within the shrine.
- **Perception:** no check is required to see the altar.
- **Additional Skill:** Religion DC 27: the character recognizes the altar's nature.
- **Initiative:** +6
- **Trigger:** when characters enter the area, the trap activates and rolls initiative. It keeps attacking until no living unbelievers remain in the area.
- **Attack:** Standard Action · Ranged sight
  - **Target:** a random creature not wearing the holy symbol of the altar's deity
  - **Attack:** +19 vs. Will
  - **Hit:** the target is dominated (save ends).
  - **Aftereffect:** the target is dazed (save ends).
- **Countermeasure:** a character can attack the altar (AC 26, other defenses 24; hp 125; resist 10 all). Destroying the altar disables the trap.
- **Upgrade to Elite (2,400 XP):** the altar can attack twice each round.

#### Field of Everflame Hazard (DMG p. 92) [Pre-MM3 Math]
**Level 18 Blaster — XP 2,000**
- **Hazard:** forms around a gate or portal to a fiery region of the Elemental Chaos left open for centuries. It is usually 20 contiguous squares and appears normal to all but the most knowledgeable observer.
- **Perception:** DC 33: the faintest shimmer in the air marks the area as a hazard of some sort.
- **Additional Skill:** Arcana DC 29: the character recognizes a field of everflame.
- **Trigger:** a living creature enters or begins its turn within the area; the hazard bursts into visible flame around that creature (the rest of the area remains hard to see).
- **Attack:** Opportunity Action · Melee
  - **Target:** living creature within the field
  - **Attack:** +21 vs. Fortitude
  - **Hit:** 2d10 + 5 fire damage and ongoing 10 fire damage (save ends).
  - **Miss:** half damage.
- **Upgrade to Elite (4,000 XP):** increase the attack bonus by 2. The field ignores fire resistance.

#### Kinetic Wave Trap (DMG p. 92) [Pre-MM3 Math]
**Level 19 Blaster — XP 2,400**
- **Trap:** when a creature steps within 5 squares of a particular object (often an altar, portal, or other obvious item of power), the object exudes kinetic energy that pushes living creatures away.
- **Perception:** characters can't use Perception to detect this trap.
- **Additional Skill:** Arcana DC 31: the character recognizes the object as the focus of a kinetic trap.
- **Initiative:** +8
- **Trigger:** a creature comes within 5 squares of the focus object; the trap activates and rolls initiative.
- **Attack:** Standard Action · Close burst 5
  - **Target:** all creatures in burst
  - **Attack:** +22 vs. Reflex
  - **Hit:** 3d12 + 5 damage, push 3 squares, and knock prone.
- **Countermeasures:**
  - An adjacent character can disable the trap with a DC 31 Thievery check.
  - A character can attack the focus object (AC 30, other defenses 27; hp 69). Destroying the focus disables the trap.

#### Entropic Collapse Hazard (DMG p. 92) [Pre-MM3 Math]
**Level 23 Warder — XP 5,100**
- **Hazard:** casting a spell, or carrying a magic item, into an ancient dusty room triggers a temporary unweaving of time. The dust typically covers 10 contiguous squares.
- **Perception:** DC 36: the swirling dust appears to glow faintly.
- **Additional Skill:** Arcana DC 32: the character identifies the telltale dust glow that often presages entropic collapses.
- **Trigger:** a character carrying a magic item enters a dust square, or a character in a dust square casts a spell.
- **Attack:** Opportunity Action · Close burst 5
  - **Targets:** all creatures in burst
  - **Attack:** +29 vs. Will
  - **Hit:** 5d6 + 8 psychic damage and dazed (save ends).
  - **Miss:** half damage and dazed (save ends).
  - **Special:** immortals, animates, and undead are immune.

#### Symbol of Suffering Trap (DMG p. 93) [Pre-MM3 Math]
**Level 24 Warder — XP 6,050**
- **Trap:** anyone familiar with magic recognizes the glowing symbol as a powerful ward. Its exact nature isn't known until a creature steps close enough to comprehend it. Once triggered, it inflicts excruciating pain.
- **Perception:** DC 28: the character notices the glowing symbol.
- **Additional Skill:** Religion DC 32: the character recognizes the symbol's nature.
- **Trigger:** a creature approaches within 5 squares of the symbol. Once inside, a creature can remain without further attacks. The trap attacks again when another creature enters the area, or when a creature leaves and reenters it.
- **Attack:** Opportunity Action · Close burst 5
  - **Attack:** +27 vs. Will
  - **Hit:** 3d6 + 9 psychic damage, and the target is slowed until the beginning of its next turn.
  - **Aftereffect:** ongoing 15 psychic damage and immobilized (save ends both).
- **Countermeasure:** an adjacent character can disable the trap with a DC 36 Thievery check or a DC 32 Arcana check.

#### Soul Gem Trap (DMG p. 93) [Pre-MM3 Math]
**Level 26 Solo Blaster — XP 45,000**
- **Trap:** a fist-sized cut crystal, often in a statue or on a pedestal at a room's center. When a creature steps within 5 squares, it emits blasts of radiant power.
- **Perception:** DC 29: the character spots the strange gem.
- **Additional Skill:** Arcana DC 33: the character recognizes the soul gem.
- **Initiative:** +8
- **Trigger:** a creature moves within 5 squares of the soul gem; it rolls initiative and attacks.
- **Attack:** Standard Action · Close blast 5
  - **Target:** all creatures in blast
  - **Attack:** +29 vs. Fortitude
  - **Hit:** 4d10 + 5 radiant damage, ongoing 5 radiant damage, and stunned (save ends).
  - **Aftereffect of stun:** dazed (save ends).
  - **Special:** each round, roll 1d8 to determine the blast's direction. The blast is centered on one square of the gem's space, starting with the north square and moving clockwise around the gem's space.
- **Countermeasures:**
  - A skill challenge can detach the gem from its socket and disable it: DC 37 Thievery, complexity 1 (4 successes before 3 failures) *(errata, DMG p. 93)*. Success detaches the gem and disables the trap. Failure makes the gem explode (close burst 8, 4d10 + 5 radiant damage and stunned (save ends) to all creatures in the burst).
  - A character can attack the gem (AC 33, other defenses 29; hp 100; resist 15 all). At 0 hit points, the gem explodes in a close burst 8 as above. Destroying the gem disables the trap.

#### Sphere of Annihilation Hazard (DMG p. 93) [Pre-MM3 Math]
**Level 29 Lurker — XP 15,000**
- **Hazard:** a sphere of pure blackness fills one square, or is set into the wall of one square. It doesn't provide cover or block movement.
- **Perception:** no check is required to see the sphere.
- **Additional Skill:** Arcana DC 34: the character recognizes the sphere's nature.
- **Trigger:** a creature enters the sphere's square, or the sphere enters a creature's square.
  - **Special:** a character holding a talisman attuned to the sphere can control it. With a move action and a DC 25 Arcana check, he moves the sphere up to 6 squares; it hovers in the air. A special ritual is required to create and attune the talisman, which is a level 29 magic item.
- **Attack:** Opportunity Action · Melee 0
  - **Target:** one creature
  - **Attack:** +32 vs. Fortitude
  - **Hit:** 6d6 + 10 damage and ongoing 15 damage (save ends). A creature reduced to 0 hit points by the sphere's damage is destroyed, reduced to a pile of fine gray dust.
- **Countermeasure:** destroying or disenchanting the talisman is the only way to destroy the sphere. The talisman has AC 38, other defenses 35, hp 200, resist 15 all.

## FRCG: Forgotten Realms Campaign Guide — Setting: Forgotten Realms

### Diseases (FRCG pp. 103–136)

#### Brain Fluke — Level 12 Disease (FRCG p. 103) [Pre-MM3 Math] — Setting: Forgotten Realms
*A minuscule parasite that ends its adult life in a victim's brain. Common on the Chultan Peninsula, where disease is carried by plant spines, insect bites, jungle mists, and unboiled water.*
- **Attack:** +17 vs. Fortitude
- **Endurance:** improve DC 27, maintain DC 22, worsen DC 21 or lower

| Stage | Effect |
|---|---|
| Cured | The target is cured. |
| Initial Effect | The brain fluke bores into the target's brain. The target gains vulnerable 5 psychic and takes a –2 penalty to Will defense until cured. |
| Worsened | When the target is under a charm or fear effect that allows a saving throw, it must succeed on two saving throws instead of one to end the effect. |
| Final State | The target is **Dominated** by the brain fluke. It spends most of its time eating to nourish the parasite, until the fluke's spawn burst from its brain two weeks later, killing the host. |

#### Halruaan Consumption — Level 11 Disease (FRCG p. 136) [Pre-MM3 Math] — Setting: Forgotten Realms
*Causes sudden weight loss, vomiting, and finally disintegration.*
- **Attack:** +15 vs. Will
- **Endurance:** improve DC 26, maintain DC 22, worsen DC 21 or lower

| Stage | Effect |
|---|---|
| Cured | The target is cured and also gains a spellscar. [REF: Spellscar (FORGOTTEN REALMS Player's Guide)] |
| Initial Effect | The target regains only half the normal hit points from healing effects and takes a –2 penalty to Fortitude and Will defenses. It also gains a +1 bonus to damage per die when using arcane attack powers. |
| Worsened | The target regains only half the normal hit points from healing effects and takes a –2 penalty to Fortitude and Will defenses. It also takes 15 damage, which can't be healed until it is cured of the disease, and gains a +1 bonus to damage per die when using arcane attack powers. |
| Final State | The target dies, disintegrating into luminous blue dust. |

## MOTP: Manual of the Planes

### Planar Hazards (MOTP pp. 22–25, 67)

#### Burning Vapor — Level 11 Obstacle (MOTP p. 22) [Pre-MM3 Math]
**Hazard** · XP 600

- **Hazard:** A field of burning vapor fills 10 contiguous squares (printed "contagious"). Creatures within it gain concealment.
- **Perception:** No check needed. **Arcana DC 16:** identifies it.
- **Trigger:** A creature enters or starts its turn in the field.
- **Attack** (Opportunity Action, melee): each creature in the vapor; +14 vs. Fortitude. Hit: 2d8 + 6 fire damage, ongoing 5 fire damage (save ends), and the vapor moves 3 squares in a random direction.
- **Countermeasures:** A character successfully holding their breath [REF: Endurance, PHB pp. 184–185] takes no ongoing fire damage on a hit. A zone created with the cold keyword (such as *ice storm*) destroys the vapor squares within it.

#### Vacuum Rift — Level 14 Obstacle (MOTP p. 23) [Pre-MM3 Math]
**Hazard** · XP 1,000

- **Hazard:** Focused in 1 space; affects a 5-square burst around it.
- **Perception:** No check normally needed. **Arcana DC 23:** identifies it.
- **Initiative** +20. It rolls initiative when a creature ends its move within 10 squares.
- **Attack** (Standard Action, close burst 5): each creature or unattended object; +17 vs. Fortitude. Hit: pulled 5 squares toward the focus square and immobilized (until the end of the target's next turn).
- **Attack** (Opportunity Action, melee) when a creature or object enters or starts its turn in the focus square: +19 vs. Fortitude. Hit: 4d6 + 5 damage. Miss: Half damage.
- **Countermeasures:** Skill challenge (trained in Arcana): DC 25 Arcana, complexity 2 (6 successes before 3 failures), each check a standard action. Success banishes the rift. Failure: it explodes (close burst 10; 3d6 + 5 damage and knocked prone) and disappears.

#### Demonic Slime — Level 16 Obstacle (MOTP p. 23) [Pre-MM3 Math]
**Hazard** · XP 1,400

- **Hazard:** A pool of up to 5 contiguous squares; difficult terrain.
- **Perception:** No check needed. **Arcana DC 25:** identifies it.
- **Trigger:** A creature enters or starts its turn in the slime.
- **Attack** (Opportunity Action, melee): +20 vs. Will. Hit: The target is dominated and must attack an adjacent creature or charge the nearest creature. If it can do neither, it stands dumbfounded, granting combat advantage to all creatures until the start of its next turn (or until it saves).
- **Countermeasures:** Immune to all but radiant damage. Each square: AC 5, Fortitude 10, 30 hit points.

#### Avernus Cinderstorm — Level 18 Blaster (MOTP p. 23) [Pre-MM3 Math]
**Hazard** · XP 2,000

- **Hazard:** Occurs only outdoors. It appears when a creature in a battle is bloodied, focused in a square adjacent to that creature, affecting a 3-square burst.
- **Perception DC 20:** notices ashen clouds gathering. **Arcana DC 25:** identifies it.
- **Initiative** +9. It enters and rolls initiative when a creature is bloodied.
- **Attack** (Standard Action, close burst 3): each creature; +22 vs. Reflex (+24 against bloodied creatures). Hit: 2d6 + 18 damage and ongoing 10 fire damage (save ends).
- **Special:** Attacks each round until no creature is bloodied, then disappears.
- **Upgrade to Elite (4,000 XP):** +2 to initiative and attack rolls; burst increases to 5.

#### Entropic Fissure — Level 22 Lurker (MOTP p. 24) [Pre-MM3 Math]
**Hazard** · XP 4,150

- **Hazard:** A mobile gate to the Far Realm filling 1 square.
- **Perception:** No check needed. **Arcana DC 24:** identifies it.
- **Initiative** +17. It rolls initiative when a creature ends its move within 10 squares.
- **Move Action:** Slides up to 6 squares toward the nearest living creature each round.
- **Primary Attack** (Standard Action, melee reach 3, one living creature): +27 vs. AC. Hit: 2d10 + 8 damage, and the target is grabbed (until escape) and pulled adjacent. On later turns it deals 2d10 + 8 damage to targets it is grabbing. It can grab up to 8 targets. Make a secondary attack against each grabbed and bloodied target.
- **Secondary Attack:** +25 vs. Fortitude. Hit: The target is pulled into the Far Realm until the end of the fissure's next turn, then returned to a vacant adjacent square, mutated and helpless until a *Remove Affliction* ritual is performed, which restores it.
- **Countermeasures:** Skill challenge (trained in Arcana): DC 29 Arcana, complexity 2 (6 successes before 3 failures), each check a standard action. Success banishes it. Failure splits it into two unstable fissures in adjacent squares; each makes a saving throw at the end of its turn and vanishes on a failure.

#### Time Wrinkle — Level 26 Lurker (MOTP p. 25) [Pre-MM3 Math]
**Hazard** · XP 9,000

- **Hazard:** Fills 1 square.
- **Perception DC 17:** notices a faint disturbance. **Arcana DC 26:** sees the wrinkle. **Arcana DC 31:** identifies it.
- **Initiative** +10. It rolls initiative when a creature comes within 10 squares.
- **Move Action:** Moves 1d6 squares in a random direction each round; if that would place it in a solid obstacle, it moves to the closest unoccupied space.
- **Attack** (each creature in its path): +25 vs. Reflex. Hit: The target immediately rerolls initiative and takes its next action on the new count, even if it already acted this round.
- **Countermeasures:** A character who notices it may make a DC 26 Acrobatics check to duck out of its way. A DC 31 Arcana check delays it to the end of the round. A DC 33 Arcana check destroys it.
- **Upgrade to Elite (4,000 XP):** +2 to initiative and attack rolls; movement 1d10 squares. [Sic: the printed elite XP (4,000) is lower than the standard value (9,000).]

#### Chaos Storm — Level 16 Blaster (MOTP p. 67) [Pre-MM3 Math]
**Hazard** · XP 1,400

- **Hazard:** Fills a single square, with tendrils reaching every square within 3 of it. Slaads are immune to chaos storms.
- **Perception:** Its effects are obvious.
- **Initiative** +10.
- **Attack** ✦ Zone (No Action, close burst 3). Each round on its turn the origin square slides 2d6 squares in a random direction as a move action. In the burst:
  - A creature teleports 1d6 squares in a random direction (roll 1d8 for direction) and takes 2d12 psychic damage. Slaads are immune.
  - Unattended objects not native to the Elemental Chaos are teleported like creatures.
  - A significant terrain feature of a single elemental substance wholly within the burst changes into a different elemental substance or energy (DM's choice); its effects may stay similar or change.
- **Countermeasure:** DC 20 Intelligence check (standard action): the character becomes stabilized and immune to the storm's teleportation and damage until the start of their next turn.

#### Cloud of Elemental Steam — Level 14 Blaster (MOTP p. 67) [Pre-MM3 Math]
**Hazard** · XP 1,000

- **Hazard:** A 3-square-by-3-square zone of steam that seeks creatures.
- **Perception DC 23:** notices it before moving within 6 squares and recognizes that it is moving.
- **Initiative** +6. It rolls initiative when a creature moves within 6 squares.
- **Attack** ✦ Fire, Zone (No Action, close burst 2). Each round on its turn the middle square slides 5 squares toward the nearest creature as a move action. Creatures that start their turn in the zone take 2d8 + 6 fire damage. Squares in the zone are heavily obscured.

### Soul Rot — Level 11 Disease (MOTP p. 52) [Pre-MM3 Math]

**Endurance** improve DC 21, maintain DC 16, worsen DC 15 or lower

| Stage | Effect |
|---|---|
| Cured | The target is cured |
| Initial Effect | The target takes 5 necrotic damage and loses one healing surge that it cannot regain until cured of the disease |
| Second stage | The target is weakened until cured |
| Final State | The target dies and rises as a wraith [REF: Wraith, MM p. 266 → `07_monsters_and_traps/10_heroic_part9of10.md`, "Wraith"] |

## ECG: Eberron Campaign Guide — Setting: Eberron

### Dead-Gray Mist — Level 11 Obstacle (ECG p. 94) [Pre-MM3 Math] — Setting: Eberron
*Hazard* · **XP 600**

- **Hazard:** The mist forms the borders of the Mournland and appears in drifting clouds inside it. Misty tendrils coil around characters within it, slowing their movement. Squares of dead-gray mist are heavily obscured, difficult terrain.
- **Perception DC 10:** The mist does not move in response to movements of air but writhes of its own accord.
- **Additional Skill, Insight DC 17:** A definite sense of a presence within the mist.
- **Trigger:** The mist attacks when a creature begins its turn in a square obscured by the hazard.
- **Attack** (Opportunity Action · Melee). **Target:** Each creature within the mist. +14 vs. Fortitude.
  - **Hit:** The target is slowed (save ends). *First Failed Saving Throw:* The target is dazed and slowed (save ends both). *Second Failed Saving Throw:* The target is dazed and slowed (save ends both) and is exposed to Mournland affliction.
- **Countermeasure:** A strong wind created through the use of a power clears the mist from its area while the wind lasts.

### Mournland Affliction — Level 11 Disease (ECG p. 93) [Pre-MM3 Math] — Setting: Eberron

- Contracted by being wounded in certain areas or by certain creatures of the Mournland.
- It has no final state: a victim keeps making Endurance checks until cured. Creatures that spend a long time in the Mournland can become immune.
- **Attack:** +14 vs. Will
- **Endurance:** improve DC 22, stable DC 17, worsen DC 16 or lower

| Stage | Effect |
|---|---|
| Cured | The target is cured. |
| Initial Effect | The target's healing surge value is reduced to half of its full normal value. |
| 2 | The target's healing surge value is reduced to half of its full normal value. The target loses two healing surges and cannot regain them until cured. |
| 3 | The target cannot spend healing surges. |

### 6. Diseases and Afflictions (ECG pp. 121–190)

Mournland Affliction (ECG p. 93) is listed with the Mournland rules (section 5).

#### Filth Plague — Level 14 Disease (ECG p. 121) [Pre-MM3 Math] — Setting: Eberron

- **Attack:** +17 vs. Fortitude
- **Endurance:** improve DC 29, maintain DC 24, worsen DC 23 or lower

| Stage | Effect |
|---|---|
| Cured | The target is cured. |
| Initial Effect | The target loses one healing surge. |
| 2 | The target takes a -2 penalty to attack rolls and a -2 penalty to its speed. |
| Final State | The target takes a -4 penalty to attack rolls, is slowed, and takes 5 extra damage from all damage-dealing attacks. The target loses all healing surges and cannot regain hit points. If subsequently reduced to 0 hit points, the target is dead and bursts, with all creatures within 5 squares of the target contracting filth plague (no attack roll). |

#### Winter Fugue — Level 10 Disease (ECG p. 137) [Pre-MM3 Math] — Setting: Eberron

- **Endurance:** improve DC 27, maintain DC 21, worsen DC 18 or lower

| Stage | Effect |
|---|---|
| Cured | The target is cured. |
| Initial Effect | The target takes a -2 penalty to skill checks and a -1 penalty to its speed. |
| 2 | The target takes a -5 penalty to skill checks and a -2 penalty to attack rolls, and is slowed. |
| Final State | The target takes a -5 penalty to skill checks and a -2 penalty to attack rolls, and is slowed. In addition, whenever it takes damage, the target makes a melee basic attack against an adjacent ally. |

#### Mind Seed — Level 20 Disease (ECG p. 190) [Pre-MM3 Math] — Setting: Eberron

Created by a kalaraq quori. It works like a disease, except:

- The victim makes **Wisdom checks** in place of Endurance checks to recover, and the Heal skill cannot help.
- **Cure Disease** does not remove it, but **Remove Affliction** affects it normally.
- No physical symptoms appear.
- If a PC succumbs, options include: treat it as character death with no hope of resurrection; let the player keep the character with new hidden motivations; or have the player run a new character until the party frees the original.

- **Attack:** +23 vs. Fortitude
- **Wisdom:** improve DC 30, maintain DC 22, worsen DC 21 or lower

| Stage | Effect |
|---|---|
| Cured | The target is cured and gains immunity to mind seed for one year. |
| Initial Effect | None. The target sleeps fitfully and has disturbing dreams. |
| 2 | The target takes a -2 penalty to Will and to all skill checks. |
| Final State | The target becomes a faithful servant of the quori in all things. |

### Eldritch Machine — Level 2 Elite Blaster (ECG p. 279) [Pre-MM3 Math] — Setting: Eberron
*Trap* · **XP 250**

- **Trap:** Each round, a bolt of energy extends between two portions of the machine (four devices), followed by a minor earthquake around one part.
- **Perception DC 10:** The energy crackling around each part is concentrated in a specific location in that section.
- **Initiative** +5
- **Trigger:** Roll initiative for the trap when the characters enter the room. On its turn, randomly determine which part the bolt originates from (roll a d4) and which of two parts it travels toward (north–south or east–west). The trap first attacks each creature on the path, then each creature in a burst 2 around the second part.
- **First Attack** (Standard Action · Ranged 6). **Target:** Each creature on the path connecting the two parts. +5 vs. Reflex.
  - **Hit:** 1d8 + 3 lightning and necrotic damage, and the target is weakened until the end of the trap's next turn.
- **Second Attack** (Minor Action · Close burst 2). **Target:** Each creature in burst. +5 vs. Fortitude.
  - **Hit:** 1d8 + 3 thunder damage, and the target is knocked prone.
  - **Miss:** Half damage.
- **Countermeasure:** A character adjacent to a square where bolts originate can make a DC 10 Arcana check (standard action); until the end of the encounter, that part's damage is halved.
- **Countermeasure:** A character adjacent to such a square can disable that part with a DC 10 Thievery check (standard action); it produces no more bolts.

## DMG2: Dungeon Master's Guide 2 (Dungeons & Dragons 4th Edition)

### Sample Traps (DMG2 pp. 66-75)

Each trap includes tactics, and most include a sample encounter. [REF: Monster Manual] supplies the other creatures listed.

#### Kissing Maiden — Level 4 Lurker (DMG2 p. 66) [Pre-MM3 Math]
*Trap* · **XP 175**

- **Trap:** A square hides a post that deals damage and pushes a creature. The post provides cover while the creature is in the square.
- **Perception:**
    - DC 17: A panel in the floor ahead of you is loose, suggesting that it slides to one side.
    - DC 22: Another portion of the floor gives in when pressed down. It might be a trapdoor or a pressure plate.
- **Trigger:** The floor panel slides aside and the post swings up when a creature enters the square.
- **Attack:**
    - Opportunity Action · Melee
    - **Target:** The creature that triggered the trap
    - **Attack:** +7 vs. Fortitude
    - **Hit:** 1d10 + 4 damage, and the target is pushed 2 squares in the direction the trap is set to push.
- **Countermeasures:**
    - A character standing in the square of a triggered kissing maiden that missed can keep it from resetting by jamming an object in the way of the post or the sliding section of floor that hid the post, requiring a DC 12 Thievery check.
    - A character adjacent to the trap can delay or disable a kissing maiden with a DC 17 Thievery check.

**Kissing Maiden Tactics:** Use a kissing maiden with other traps or terrain powers, so that a pushed PC lands in another dangerous square. Place the kissing maiden in a space the PCs have to cross, so they need to disable it or risk triggering it multiple times. An encounter could include multiple kissing maidens teamed with creatures that fly or hover.

**Encounter note:** A group of evil dwarves defends a fortified chamber that is rife with traps. The dwarfhammerers use their shield bash attacks to push enemies into kissing maidens, while the dwarfbolters position themselves behind the traps.

**Sample Level 8 Encounter (XP 1,825):** 2 dwarfbolters (level 4 artillery; Monster Manual, page 97); 3 dwarfhammerers (level 5 soldier; Monster Manual, page 97); 5 kissing maiden traps (level 4 lurker).

#### Falling Iron Portcullis — Level 7 Minion Obstacle (DMG2 p. 67) [Pre-MM3 Math]
*Trap* · **XP 75**

- **Trap:** A portcullis drops into 2 adjacent squares when a 2-square-wide pressure plate is stepped on. A secret panel hides the winch that raises the portcullis.
- **Perception:**
    - DC 14: The ceiling has a 2-inch-wide slot packed with gray dirt and small stones.
    - DC 19: A portion of the floor gives in when pressed down. It might be a trapdoor or pressure plate.
    - DC 24: A secret panel in the wall beyond the pressure plate hides the winch that raises the portcullis.
- **Trigger:** A portcullis falls and blocks the passage when a creature steps on a pressure plate.
- **Attack:**
    - Immediate Reaction · Area 2 adjacent squares
    - **Target:** Each creature in the area
    - **Attack:** +10 vs. Reflex
    - **Hit:** 3d8 + 5 damage, and the target is restrained and falls prone. If the target is already prone, it takes no damage, but its turn ends immediately.
    - **Miss:** Half damage, and the target is pushed 1 square (roll a d20: 1-10 push forward, 11-20 push back).
- **Countermeasures:**
    - A character who finds the winch can crank it up with a DC 8 Athletics check.
    - A character adjacent to the trap can delay or disable one portcullis or pressure plate with a DC 19 Thievery check.
    - A restrained character can use the escape action (DC 19) to free himself, moving 1 square but remaining prone.
    - A character not restrained by the portcullis can force it open with a successful DC 24 Strength check.
    - A character can attack a portcullis bar (AC 8, Reflex 8, Fortitude 8; hp 45). Destroying a bar opens enough room for a Small or Medium creature to squeeze through with an escape action (DC 14). Destroying two bars allows a large creature to squeeze through (DC 19), and Small and Medium creatures count the square as difficult terrain.

**Falling Iron Portcullis Tactics:** Place the triggering pressure plate beyond the portcullis so that it can divide the party, then start a combat encounter. Alternatively, have a monster run away from the PCs and trigger the portcullis to fall on the PCs who follow. Use multiple portcullises to isolate the PCs within a room, and have monsters with ranged attacks or insubstantial monsters attack.

**Encounter note:** An adventurer fell prey to a falling portcullis, was eaten by carrion crawlers, and then rose as a ghost. Now he lures other adventurers to a similar fate, and the carrion crawlers, with their troglodyte handlers, come to investigate the sound of the gate crashing down.

**Sample Level 7 Encounter (XP 1,525):** 2 carrion crawlers (level 7 controller; Monster Manual, page 40); 1 falling iron portcullis trap (level 7 obstacle); 1 trap haunt ghost (level 8 lurker; Monster Manual, page 116); 2 troglodyte maulers (level 6 soldier; Monster Manual, page 252).

#### Water-Filling Chamber — Level 8 Elite Blaster (DMG2 p. 67) [Pre-MM3 Math]
*Trap* · **XP 700**

- **Trap:** The chamber seals off and fills with water when a pressure plate is stepped on.
- **Perception:**
    - DC 14: The face carved in the stone walls looks like it has a movable jaw.
    - DC 19: A portion of the floor gives in when pressed down. It might be a trapdoor or pressure plate.
    - DC 24: A hidden slot is above each doorway. Something might fall out of it.
- **Initiative** +4
- **Trigger:** The trap is triggered when a creature enters the trapped square. When triggered, the iron doors fall into place. Roll initiative. On the trap's initiative count, water begins to pour from the faces in the walls.
- **Attack:**
    - Standard Action · Area the entire room
    - **Target:** Each creature in the area
    - **Effect:** On the trap's initiative count, the water level in the room rises. The water has the following effects each round.
    - *Round 1:* No effect on Medium creatures. The room is difficult terrain for Small creatures.
    - *Round 2:* The room is difficult terrain for Medium creatures. Small creatures must swim.
    - *Round 3:* All creatures must swim.
    - *Round 4:* The room is filled with water. All creatures are considered to be swimming underwater.
- **Countermeasures:**
    - A character adjacent to the trapped square can delay the trigger with a DC 19 Thievery check.
    - A character adjacent to one of the doors can partially prop it open with a DC 24 Thievery check. This causes the room to fill with water in twice as many rounds, with each round's result occurring on the round twice its number (the round 1 result on round 2, the round 2 result on round 4).
    - A character adjacent to one of the doors can use a key to open one of its three locks, assuming the character has the right key.
    - A character adjacent to one of the doors can open one of its locks with a DC 19 Thievery check.
    - A character adjacent to the carving on the wall can reduce the flow of water into the room for 1 round by partially closing the carving's mouth with a DC 14 Strength check. For each round that the mouth is held partially closed, water still flows in but at a slower rate. For every 3 rounds that the mouth is held partially closed, the water rises as though a single round had passed (see "Effect," above).
    - A character adjacent to one of the doors can attempt to break it down with a DC 30 Strength check.
    - A character adjacent to one of the doors can attack it in an attempt to break it open (AC 5, Fortitude 10, Reflex 5; hp 80).

**Water-Filling Chamber Tactics:** Don't worry about the physics here. A water-filling chamber is about a cool scene, not the minutia of water pressure or cubic volume. That said, consider the dungeon design and the location from which the water is flowing. Perhaps setting off this trap allows the PCs to access a previously flooded section of the dungeon.

#### Crushing Walls Room — Level 11 Elite Blaster (DMG2 p. 68) [Pre-MM3 Math]
*Trap* · **XP 1,200**

- **Trap:** One square in the room is a pressure plate that makes the walls press together when it is stepped on.
- **Perception:**
    - DC 16: Slight scratches in the floor and ceiling suggest that the walls can move inward.
    - DC 21: A portion of the floor gives in when pressed down. It might be a trapdoor or pressure plate.
    - DC 26: A hidden slot is above each door. Something might fall out of it.
- **Initiative** +4 · **Speed** 1 (consider altering this based on the size of the room)
- **Trigger:** The trap is triggered when a creature enters the trapped square, which is typically in the center of the room. When triggered, the iron doors fall into place. Roll initiative. On the trap's initiative count, the walls move inward.
- **Attack:**
    - Standard Action · Area the entire room
    - **Target:** Each creature in the area
    - **Effect:** On the trap's initiative count, each wall moves inward 1 square. Creatures adjacent to the wall are automatically pushed 1 square. When the crushing walls are 1 square apart, they attack all creatures in the room until all are crushed to death.
    - **Attack:** +14 vs. Fortitude
    - **Hit:** 3d6 + 5 damage.
    - **Miss:** Half damage.
- **Countermeasures:**
    - A character adjacent to the trapped square can delay or disable the trigger with a DC 26 Thievery check.
    - A character adjacent to one of the doors can disable it with a DC 26 Thievery check.
    - A character adjacent to one of the doors can use a key to open one of its three locks, assuming the character has the right key.
    - A character adjacent to one of the doors can open one of its locks with a DC 21 Thievery check.
    - A character adjacent to one of the moving walls can prevent its inward movement with a DC 21 Strength check. If the walls are 1 square apart, the DC increases to 26. Any number of characters can aid the one making the check.
    - A character adjacent to one of the doors can attempt to break it down with a DC 25 Strength check.
    - A character adjacent to one of the doors can attack it in an attempt to break it open (AC 5, Fortitude 10, Reflex 5; hp 80).

**Crushing Walls Room Tactics:** The danger of this trap depends on the size of the room and the speed of the walls. At least one doorway should be accessible when the walls are still 1 square apart, allowing the PCs a chance to escape. You could change the trigger to something active, such as a lever that an enemy might pull. This becomes even more interesting if the enemy is still engaged in the fight. Maybe the room has high walls but an open top. Then the villain and his allies can watch from above and attack the PCs, or the PCs can attempt to move out of the trap by going up. For a double whammy, put the PCs up against this trap and a group of monsters that have phasing. The phasing creatures move into and out of the room through the crushing walls, taking advantage of the space behind the walls for refuge from attacks.

#### Giant Rolling Boulder — Level 14 Minion Blaster (DMG2 p. 69) [Pre-MM3 Math]
*Trap* · **XP 250**

- **Trap:** A trigger you define releases a distant boulder that begins rolling toward the trigger area, and it rolls until stopped.
- **Perception:**
    - DC 23: A character near the distant false wall can determine that it is thin and that a large space is behind it.
    - DC 28: A character realizes that the trigger is in tension and that setting it off releases something.
- **Initiative** +2 · **Speed** 8 (consider altering this based on the length of the roll and the PCs' speeds)
- **Trigger:** The trigger might be an enemy pulling on a lever, a character pressing the wrong button, or someone taking the gem from a statue's eye. When the trap is triggered, roll initiative. On its initiative count, the boulder moves.
- **Attack:**
    - Standard Action · Area trample attack in squares
    - or Immediate Interrupt · entered by the boulder
    - **Trample:** Each turn, the boulder moves its speed and enters creatures' spaces. This movement does not provoke opportunity attacks. The boulder can end its move in an occupied space. Creatures in the boulder's space at the start of their turns have cover and can act normally. When the boulder enters a creature's space, the boulder makes a trample attack. If a creature enters a square of the boulder's space, the boulder makes a trample attack as a free action.
    - **Trample Attack:** +17 vs. Reflex
    - **Hit:** 3d10 + 6 damage, and the target is knocked prone.
    - **Miss:** Half damage.
- **Countermeasures:**
    - A character adjacent to the rolling boulder can stop it with a DC 28 Athletics check. Making this attempt provokes a trample attack as an immediate interrupt, and the character's Athletics check fails if the boulder's trample attack hits.
    - A character adjacent to the trigger (or the location from where the trigger is activated) can delay the trigger with a DC 23 Thievery check.
    - A character adjacent to the boulder before it begins to roll can disable the trap with a DC 23 Thievery check. The character must have broken through the false wall first (AC 4, Fortitude 12, Reflex 4; hp 30).

**Giant Rolling Boulder Tactics:** This trap is straightforward. The big boulder rolls down, crushing all in its wake. Consider how the boulder stops. Does it come crashing to a halt, smash through a wall into an unexplored room, roll up a ramp and reverse direction, or even go careening off a cliff to slam into structures far below? You can combine several boulder traps in a room that has ramps on either side, causing the boulders to roll back and forth across the room. A more complex room might contain boulders with crisscrossing paths, forcing creatures in the room to be constantly moving.

#### Death Strangler Statue — Level 16 Blaster (DMG2 p. 70) [Pre-MM3 Math]
*Trap* · **XP 1,400**

- **Trap:** When the trap is triggered, this Medium statue lashes its chains at nearby enemies, holding them in place and slowly squeezing the life out of them.
- **Perception:**
    - DC 20: Just before a character enters the statue's attack area, the character notices that the statue moves slightly, as if it were ready to pounce.
    - DC 25: The character notices a group of spidery runes carved lightly on the statue's base.
- **Additional Skill: Arcana:**
    - DC 25: The character realizes that the statue is made with the help of magic, and it might be dangerous or even animate in nature.
    - DC 28: An Arcana check to detect magic sees an arcane aura that surrounds the trap (5 squares in every direction) and recognizes that this might be a trigger area for an effect.
- **Trigger:** When an enemy enters the magical aura radiating 5 squares around the statue, the statue animates and attacks that creature with the following attack, but as an immediate reaction instead of a standard action. Then roll for the statue's initiative. It acts each round on that turn, until no creature is within its trigger area.
- **Initiative** +2
- **Attack ✦ Necrotic**
    - Immediate Reaction · Melee 5
    - or Standard Action
    - or Opportunity Action
    - or Free Action
    - **Target:** One creature
    - **Attack:** +19 vs. Reflex
    - **Hit:** 1d10 + 7 damage, and the target is restrained and takes ongoing 10 necrotic damage.
    - **Special:** The statue can have only two creatures restrained at one time, and if two are restrained, it cannot make another attack until it releases a creature or a creature escapes. The statue can release a creature from being restrained at any time with a free action.
- **Countermeasures:**
    - A restrained character can use an escape action (DC 25 check) to free himself and end the necrotic damage.
    - As a standard action, a creature adjacent to the statue can disrupt the controlling enchantment with a DC 20 Thievery or Arcana check. Doing so renders the statue inert until the start of that creature's next turn and causes the statue to release any creatures it currently has restrained. If this check fails by 5 or more, the statue can instead make the above attack against the creature, but as an opportunity action instead of a standard action.
    - Succeeding on a complexity 1 skill challenge (4 successes before 3 failures) using either Thievery or Arcana successfully disables the statue. The characters disabling the statue must be adjacent to it. Each attempt takes a standard action, and with each failure, the statue can make an attack as a free action against the failing creature (if it already has two creatures restrained, it releases one before making this attack).
    - The statue has AC 10, Reflex 10, Fortitude 28, and hp 200. When it is reduced to 0 hit points, the trap is destroyed.

**Death Strangler Statue Tactics:** These simple but effective guardians are often found in pairs next to a doorway or looming over a treasure trove. The trap has a glimmer of magically granted intelligence, and it is magically programmed with rudimentary self-preservation. When a creature tries to disable the trap, the death strangler statue typically lets go of other restrained creatures to attack the threat. This glimmer of intelligence also allows the statue to tell friend from foe.

**Encounter note:** Typically placed by an evil leader or by a creature that values property or solitude, these traps can be accompanied by a number of monsters, but they work best with a mix of controllers, artillery, and even the occasional lurker or skirmisher.

**Sample Level 16 Encounter (XP 7,000):** 1 bodak skulk (level 16 lurker; Monster Manual, page 36); 2 death strangler statues (level 16 blaster); 1 yuan-ti malison disciple of Zehir (level 17 controller; Monster Manual, page 270); 1 yuan-ti malison incanter (level 15 artillery; Monster Manual, page 269).

#### Elemental Tiles — Level 16 Obstacle (DMG2 p. 71) [Pre-MM3 Math]
*Trap* · **XP 1,400**

- **Trap:** Each of these traps has eight strategically placed tiles, and whenever a creature enters a tile space, it is attacked by a random form of elemental energy. Also, when creatures are in close proximity to the tiles, every so often a random tile erupts, spewing an area with hazardous elemental energy. This trap has two triggers and two attacks.
- **Perception:**
    - No Perception check is needed to notice the tiles, because they are readily apparent.
    - DC 25: The character notices a focus device located in an out-of-the-way place. The device likely controls the magic of the tiles.
- **Additional Skill: Arcana:**
    - DC 25: The character realizes that the tiles are channeling the energy of the Elemental Chaos, and each does so in a dangerously unstable way.
    - DC 30: The character recognizes the focus device as a chaos stone—the controlling focus for this type of trap—which can be overloaded with the right kind of attacks or through careful manipulation. Successful manipulation requires a character to use the same energy that the tiles spew during the round in which that character attempts to manipulate the focus device.
- **Trigger 1:** A creature enters a square that contains an elemental tile. The trap then makes the following attack.
- **Attack ✦ Varies**
    - Opportunity Action · Melee 1
    - **Target:** The creature that triggered the trap
    - **Attack:** +19 vs. Fortitude
    - **Hit:** 2d8 + 7 damage of a type determined by a d6 roll (1, acid; 2, cold; 3, fire; 4, force; 5, lightning; 6, thunder damage), and the target is slowed (save ends).
- **Trigger 2:** Once enemy creatures are in the encounter area, roll initiative. On the trap's initiative count, a random elemental tile explodes with primordial energy, making the following attack.
- **Initiative** +2
- **Attack ✦ Varies**
    - Standard Action · Close burst 5
    - **Target:** Each creature in burst
    - **Attack:** +19 vs. Reflex
    - **Hit:** 1d10 + 7 damage of a type determined by a d6 roll (1, acid; 2, cold; 3, fire; 4, force; 5, lightning; 6, thunder damage), and the target is slowed (save ends). The burst creates a zone of difficult terrain until the end of the trap's next turn. The type of energy also determines the current vulnerabilities of the chaos stone (see Countermeasures).
- **Countermeasures:**
    - Succeeding on a complexity 1 skill challenge (4 successes before 3 failures) using either Thievery or Arcana disables the trap. The characters disabling the elemental tiles must be adjacent to the chaos stone to make an attempt. Each attempt takes a standard action. On a failed check, all the tiles explode in the close burst attack.
    - The chaos stone has AC 14, Reflex 14, Fortitude 28, and hp 100. When it is reduced to 0 hit points, the trap is destroyed. When the elemental tiles trap makes a close burst attack, its chaos stone focus is especially susceptible to the same kind of attack until the start of the trap's next turn. During that time, a successful attack against the chaos stone that deals the same type of damage as the trap's most recent attack automatically scores a critical hit on the chaos stone.

**Elemental Tiles Tactics:** The placement of these tiles appears random, but cunning trapmakers have a method to the mad scattering. The tiles are placed to work well with powers that cause forced movement or that cut off flanking and other combat positioning options.

**Encounter note:** These traps are found in the lairs of elemental creatures or demons, and they work well with those creatures due to their natural resistances to the damage types these unstable tiles spew forth.

**Sample Level 15 Encounter (XP 6,600):** 2 earth titans (level 16 elite brute; Monster Manual, page 122); 1 elemental tiles trap (level 16 obstacle); 2 immoliths (level 15 controller; Monster Manual, page 56).

#### Phantom Hunter — Level 18 Lurker (DMG2 p. 72) [Pre-MM3 Math]
*Trap* · **XP 2,000**

- **Trap:** A phantom hunter fades in and out of existence, and it attacks creatures within a defined area that is normally no larger than an 8-by-8-square section.
- **Perception:**
    - DC 20: The character notices that the shadows play strangely in the area, as if ghostly figures move within it.
    - DC 25: The character notices a strange totem tucked away in the area.
- **Additional Skill: Arcana:**
    - DC 29: After the characters spot the totem, an Arcana check to detect magic determines that it courses with primal power.
- **Trigger:** When an enemy enters the trap area, the phantom hunter makes the following two attacks on initiative counts 25 and 20. If an enemy is currently adjacent to the trap's focus totem or holding it, the phantom hunter attacks that creature instead of attacking a random enemy.
- **Attack 1:**
    - Standard Action · Melee 1
    - **Special:** This attack recharges on a roll of 6 on a d6. The phantom hunter uses this attack first during an encounter. Then, on each of the trap's subsequent turns, make a recharge roll before the attack. If the recharge is successful, it uses this attack instead of the one noted below.
    - **Target:** One creature
    - **Attack:** +23 vs. AC
    - **Hit:** 3d8 + 7 damage, and the target is weakened and slowed (save ends both).
- **Attack 2:**
    - Standard Action · Melee 1
    - **Target:** One creature
    - **Attack:** +23 vs. AC
    - **Hit:** 2d8 + 7 damage.
- **Countermeasures:**
    - Succeeding on a complexity 1 skill challenge (4 successes before 3 failures) using either Nature or Arcana on the totem disables the trap. The characters disabling the phantom hunter must be holding the totem. Each attempt takes a standard action. If the skill challenge results in failure, the totem explodes, making the following attack.
    - Immediate Reaction · Close burst 5
    - **Target:** Each creature in burst
    - **Attack:** +21 vs. Reflex
    - **Hit:** 3d8 + 7 damage.
    - The phantom hunter does not attack anywhere outside the trap area, unless the totem is taken outside the area. If the latter is true, the phantom hunter attacks only a creature standing adjacent to the totem or holding it.

**Phantom Hunter Tactics:** Both the haunting nature of the phantom hunter and its connection to an area make it optimal for guarding places that have treasure, to protect areas where rituals are performed, or to defend devices and spots of major importance. Craftier trap setters might have the totem focus readily displayed, tempting those trained in Nature or Arcana to attempt to disable it, knowing that the phantom hunter will harry them until the task is complete.

**Encounter note:** Dragons and other powerful creatures that have hoards, or those with cluttered lairs, use these traps to guard themselves and their treasures.

**Sample Level 20 Encounter (XP 15,400):** 1 elder green dragon (level 19 solo controller; Monster Manual, page 80); 1 phantom hunter trap (level 18 lurker); 4 ogre bludgeoneers (level 16 minion; Monster Manual, page 198).

#### Pain Vault — Level 20 Warder (DMG2 p. 72) [Pre-MM3 Math]
*Trap* · **XP 2,800**

- **Trap:** This complex lock takes a skill challenge to unlock, and each wrong move has dire consequences for those attempting to open it as well as those nearby.
- **Perception:**
    - No check is necessary to notice that this is a complicated vault-style lock, with numerous devices that need to be picked or disabled before the door can be opened.
    - DC 22: The character notices that some of the lock's devices are adorned with magical runes.
- **Additional Skill: Thievery:**
    - DC 22: Six separate locks need to be disabled in the right order before the door can be opened.
- **Additional Skill: Arcana:**
    - DC 27: Once the runes are spotted, they can be identified as Abyssal symbols of pain, terror, and death.
- **Trigger:** The trap is a complexity 2 skill challenge (6 successes before 3 failures) that requires a DC 22 Thievery check for each success. With each failed check, the trap makes the following attack. Each attempt to disable a lock takes a standard action. With each success or failure, another attempt to disable a lock must be made before the end of the attempting creature's next turn, or a failure in the challenge is accrued. On the third failure all the locks reset, requiring the skill challenge to be performed anew, but ending the immediate threat.
- **Attack ✦ Necrotic, Psychic**
    - Immediate Reaction · Close blast 5
    - **Target:** Each creature in blast
    - **Attack:** +21 vs. Fortitude
    - **Hit:** 2d6 + 7 necrotic damage, and the target takes ongoing 10 psychic damage and a -2 penalty to ability checks and skill checks (save ends both).
- **Countermeasures:**
    - A character can ready a standard action to make a DC 22 Arcana check when someone fails a Thievery check during the skill challenge to open the pain vault. On a successful Arcana check, the failure in the challenge is still accrued, but the succeeding character negates the blast attack.
    - The lock has AC 20, Reflex 20, Fortitude 25, and hp 400. If it is destroyed, the trap is disabled.

**Pain Vault Tactics:** Simple, versatile, and effective, the pain vault is a great way to keep intruders away from valuables and sensitive areas. Creatures create or modify a pain vault with triggers that warn nearby monsters or guards when someone fails the first attempt in a skill challenge, which increases the danger at the most inopportune time.

**Encounter note:** Controllers and soldiers typically guard a pain vault because their control over movement makes the trap's debilitating blast hard to avoid.

**Sample Level 21 Encounter (XP 17,600):** 1 death priest hierophant (level 21 elite controller; Monster Manual, page 209); 1 pain vault trap (level 20 warder); 3 rot harbingers (level 20 soldier; Monster Manual, page 223).

#### Life Eater Haze — Level 22 Obstacle (DMG2 p. 73) [Pre-MM3 Math]
*Hazard* · **XP 4,150**

- **Hazard:** This strange gas steals the life from those within it.
- **Perception:**
    - It takes no check to see the gas.
- **Additional Skill: Arcana:**
    - DC 24: The character recognizes the life-draining traits of the haze.
- **Trigger:** When a living creature starts its turn in the gas, the gas makes the following attack.
- **Attack ✦ Necrotic, Poison**
    - Opportunity Action · Area the entire room
    - **Target:** Each living creature that starts its turn in the gas
    - **Attack:** +23 vs. Fortitude
    - **Hit:** 1d10 + 6 poison damage, and ongoing 10 necrotic damage (save ends). First Failed Saving Throw: The ongoing damage increases to 15 necrotic. Second Failed Saving Throw: The target loses a healing surge.
- **Countermeasures:**
    - Making a close or an area attack that has the radiant keyword nullifies the haze in the affected squares until the end of the attacker's next turn (or, in the case of a zone, until the zone ends). Those who start their turns in nullified areas are not attacked.

**Life Eater Haze Tactics:** Undead use these hazards to obscure places of power and treasure troves because of the obstacle's ability to deal damage to the living. A lich might hide its phylactery in a large field of these mists.

**Encounter note:** Undead lurk within these strange purple mists.

**Sample Level 22 Encounter (XP 22,650):** 4 abyssal ghoul myrmidons (level 23 minion; Monster Manual, page 119); 1 giant mummy (level 21 brute; Monster Manual, page 193); 1 life eater haze trap (level 22 obstacle); 2 voidsoul specters (level 23 lurker; Monster Manual, page 244).

#### Far Realm Star Trap — Level 26 Elite Blaster (DMG2 p. 74) [Pre-MM3 Math]
*Trap* · **XP 18,000**

- **Trap:** When a creature enters a square that has a mote of starlight, that light attaches itself to the creature and begins to burn. Each round, another mote is drawn to the afflicted creature; when all six motes are on the creature, the motes explode.
- **Perception:**
    - No Perception check is needed to notice the motes, unless they are hidden.
- **Additional Skill: Arcana:**
    - DC 26: The character identifies the nature of the starlight motes, and realizes that if all six latch on to the same creature, they'll explode.
- **Trigger:** When a creature enters a square with a mote in it or starts its turn there, the mote makes the following attack. If the attack is successful, the starlight mote latches on. At the start of a creature's turn, if it has at least one mote upon it, the nearest mote moves to enter the creature's space and makes the same attack, attempting to latch on to that creature.
- **Attack ✦ Radiant**
    - Opportunity Action · Melee 1
    - **Target:** One creature
    - **Attack:** +31 vs. Reflex
    - **Hit:** 1d8 + 9 radiant damage, and the mote latches on to the target. While a mote is latched on to a creature, that creature is dazed, and at the start of its turn it takes 1d8 + 9 radiant damage. The mote is removed when it is destroyed (see Countermeasures) or when the target or a creature adjacent to the target succeeds on a DC 20 Athletics check to pull the mote off the target. A mote that is pulled off occupies the target's square, but for every 5 points by which the check result exceeds 20, the creature removing the mote can push the mote 1 square.
- **Secondary Trigger:** When all six star motes latch on to the same creature, they make the following attack.
    - Opportunity Action · Close blast 5
    - **Target:** Each creature in blast
    - **Attack:** +31 vs. Reflex
    - **Hit:** 4d8 + 10 radiant damage, and the target is knocked prone.
    - **Miss:** Half damage.
    - **Effect:** All the motes are destroyed.
- **Countermeasures:**
    - The starlight motes are bound to a particular location, and while that location can be somewhat large, the motes do not pass its boundaries. If a creature with attached motes leaves the area, the motes unlatch at the boundary.
    - A DC 31 Arcana check made as a standard action by a creature sharing the same space with a mote or adjacent to one can calm it for a short time. With a success, the mote unlatches from a creature (if it is attached) and does not move or attack until the end of the next turn of the creature that succeeded on the check.
    - Each mote has AC 33, Reflex 33, Fortitude 30, hp 75, and immune radiant. While attached to a creature, a mote gains a +5 bonus to AC and Reflex.

**Far Realm Star Trap Tactics:** Defeating a Far Realm star trap forces the PCs to split up, take damage, and keep the starlight motes apart. Evil creatures place this trap in areas guarded by lurkers and artillery creatures, where splitting up enemies is optimal.

**Encounter note:** These traps work best with controllers and soldiers that can force movement into the starlight motes, or limit the range of movements and actions, making the motes more dangerous. Since they are things of the Far Realm, they commonly are encountered with creatures from beyond the boundaries of the known universe.

**Sample Level 28 Encounter (XP 73,000):** 1 Far Realm star trap (level 26 elite blaster); 1 gibbering orb (level 27 solo controller; Monster Manual, page 127).

#### Maddening Mural — Level 29 Warder (DMG2 p. 74) [Pre-MM3 Math]
*Trap* · **XP 15,000**

- **Trap:** This strange painting threatens the sanity of those who wander too close.
- **Perception:**
    - No check is needed to notice the painting.
    - DC 19: A character more than 10 squares away sees that the images in the painting twist and writhe. Something is definitely strange about the painting.
- **Additional Skill: Arcana:**
    - DC 33: The character identifies the painting as a maddening mural and knows the risks of getting too close to it.
- **Trigger:** The trap is triggered when an enemy ends its turn within 10 squares of the painting. The trap's psychic attack then lashes out at the creature in an attempt to snare and devour its sanity.
- **Attack ✦ Psychic**
    - Opportunity Action · Ranged 10
    - **Target:** The creature that triggered the trap
    - **Attack:** +32 vs. Will
    - **Hit:** 2d8 + 10 psychic damage, and the target's sanity is entrapped within the painting. While the target's sanity is entrapped, the target is dazed and slowed and can spend actions in only the following three ways:
    - **Stumble Away (Move Action):** The entrapped creature cannot run.
    - **Fight the Painting (Standard Action):** The entrapped creature can make any at-will attack against the painting. The attack deals damage to the painting's physical statistics (see Countermeasures).
    - **Free Itself (Standard Action):** A DC 19 Intelligence, Wisdom, or Charisma check frees the creature from the entrapment. When a creature frees itself from the prison, it is still dazed until the start of its next turn.
- **Countermeasures:**
    - An entrapped character who is trained in Arcana or Thievery can use a standard action to attempt to disable the painting. A DC 28 success with Arcana or Thievery gains 1 success on a complexity 1 skill challenge (4 successes before 3 failures). After 4 successes, the painting is disabled. After 3 failures, each entrapped character takes 3d8 + 10 psychic damage, and the skill challenge must be started again.
    - The painting can be attacked. It has AC 20, Reflex 20, Fortitude 30, and hp 300.

**Maddening Mural Tactics:** Frequently used by the insane or depraved, these paintings are typically placed in grand audience halls or despicable temples. Since it attacks only the enemies of its maker, the painting allows skirmishers and soldiers to position themselves with debilitating effect, and brutes to strike with impunity.

**Encounter note:** Because this trap is ideal for controlling large areas of the battlefield, it works well with groups that lack a controller. Its strange and disturbing nature lends itself well to the lairs of depraved cults, undead tyrants, devils, and Far Realm monstrosities.

**Sample Level 30 Encounter (XP 96,000):** 1 atropal (level 28 elite brute; Monster Manual, page 11); 1 maddening mural trap (level 29 warder); 5 sorrowsworn reapers (level 27 soldier; Monster Manual, page 242).

## DMA2009: Dragon Magazine Annual (2009): The Best of D&D Insider

### Tricks and Traps (DMA2009 pp. 86-89)

These supplement the traps and hazards in the *Dungeon Master's Guide*.

#### Forest of Stone — Level 1 Obstacle (DMA2009 p. 86) [Pre-MM3 Math]
*Trap* · **XP 100**

- **Trap:** Four squares scattered across the battlefield conceal a magic pressure plate.
- **Perception:** DC 10: notice a pressure plate.
- **Additional Skill: Arcana:** DC 15: sense the presence of magic.
- **Trigger:** A creature enters one of the trap's 4 squares.
- **Attack** (Opportunity Action, Melee). **Target:** The triggering creature. **Attack:** +4 vs. Reflex
- **Hit:** 1d6 + 3 damage, the trap slides the target 1 square, and the target falls prone.
- **Miss:** The target returns to the last square it occupied and its move action ends immediately.
- **Effect:** Each trapped square fills with a 20-foot column of stone that blocks movement (climbable with DC 15 Athletics) and grants cover until the end of the triggering creature's next turn, when the trap resets.
- **Countermeasures:** An adjacent character can trigger the trap with DC 10 Thievery (standard action; columns appear in each trapped square). An adjacent character can disable a square with DC 15 Thievery (standard action). A DC 6 Athletics check (DC 11 without a running start) jumps over a trapped square.
- **Upgrade to Elite (200 XP):** Perception and Thievery DCs +2, double the trapped squares; a creature that triggers the trap takes 1d10 + 5 damage, slides 2 squares, and falls prone.

#### Razor Spores — Level 1 Lurker (DMA2009 p. 86) [Pre-MM3 Math]
*Hazard* · **XP 100**

- **Hazard:** A boulder filling 1 square makes a burst 3 attack and creates a zone of difficult terrain.
- **Perception:** No check is required to see the stone.
- **Additional Skill: Arcana:** DC 15: recognize the stone's nature.
- **Initiative** +5
- **Trigger:** When a creature moves adjacent to the stone, it rolls initiative and attacks.
- **Attack** (Standard Action, Close burst 3). **Targets:** All creatures in burst. **Attack:** +4 vs. Reflex
- **Hit:** 1d8 + 3 damage.
- **Effect:** The burst creates a zone of difficult terrain until the end of the encounter.
- **Countermeasures:** A character can attack the stone (AC 20, other defenses 15; hp 20; resist 5 all). At 0 hit points it explodes in a close burst 3, as above.
- **Upgrade to Elite (200 XP):** Burst 5; damage 1d12 + 3.

#### Glittermist — Level 2 Warder (DMA2009 p. 86) [Pre-MM3 Math]
*Hazard* · **XP 125**

- **Hazard:** A cloud filling 1 square drifts toward creatures, foiling concealment and making them vulnerable to attack.
- **Perception:** No check is required to see the glittermist.
- **Additional Skill: Arcana:** DC 15: recognize the mist's nature.
- **Initiative** +4
- **Trigger:** Rolls initiative at the start of the encounter.
- **Attack** (Standard Action, Melee special). **Special:** Each turn the glittermist moves up to 4 squares toward the nearest creature, ending in that creature's space if possible. **Target:** One creature. **Attack:** +5 vs. Reflex
- **Hit:** The target gains no benefit from invisibility or concealment and grants combat advantage to all enemies until the start of its next turn.
- **Miss:** The glittermist moves into the last square it occupied.
- **Countermeasures:** Attack the mist with close or area attacks (AC 20, other defenses 15; hp 25); at 0 hit points it vanishes. A character attacked by the mist can make a DC 17 Acrobatics check as an immediate reaction to make the attack miss.

#### Vicious Animal — Level 3 Warder (DMA2009 p. 87) [Pre-MM3 Math]
*Hazard* · **XP 150**

- **Hazard:** An animal chained to an iron spike can move up to 3 squares from the spike and attack.
- **Perception:** No check is required to see the animal.
- **Initiative** +4
- **Trigger:** Rolls initiative when a character comes within 3 squares; thereafter it attacks any creature it can reach.
- **Attack** (Standard Action, Melee). **Special:** Can move up to 3 squares before the attack. **Target:** One creature. **Attack:** +8 vs. AC
- **Hit:** 1d8 + 3 damage, and the target is knocked prone.
- **Effect:** Each round on its turn the animal attacks the closest creature it can reach.
- **Countermeasures:** Skill challenge to handle and disable it (DC 15 Nature; complexity 1, 4 successes before 3 failures; success calms it, failure causes an attack). Attack the animal (AC 15, other defenses 11; hp 15); at 0 hit points the hazard ends. Break or destroy the chain at the spike (break DC 30 Strength; AC 5, Fortitude 10; hp 60); a freed animal moves up to 8 squares each round to attack the closest creature.
- **Upgrade to Elite (300 XP):** Add a second animal; both attack when one is triggered.

#### Pyrotechnics Trap — Level 4 Lurker (DMA2009 p. 87) [Pre-MM3 Math]
*Trap* · **XP 175**

- **Trap:** Pressure on any of the 6 squares around a nozzle releases a fountain of blinding flames, attacking all creatures in a close burst 5.
- **Perception:** DC 12: notice the nozzle. DC 17: notice the pressure plates.
- **Initiative** +6
- **Trigger:** Rolls initiative when a creature enters a square surrounding the nozzle.
- **Attack** (Standard Action, Close burst 3). **Targets:** All creatures in burst. **Attack:** +7 vs. Fortitude
- **Hit:** 1d4 + 4 fire damage, and the target is blinded until the end of its next turn.
- **Miss:** Half damage.
- **Countermeasures:** Adjacent to a pressure plate: DC 12 Thievery (standard action) triggers the trap; DC 17 Thievery (standard action) disables it. Attack the nozzle (AC 21, other defenses 19; hp 10) to disable the trap.
- **Upgrade to Elite or Solo** (DMG p. 56 for XP): Close burst 5; Perception and Thievery DCs +2.

[Sic: the description says close burst 5; the attack line's close burst 3 is the base value, and the upgrade raises it to 5.]

#### Leg Breaker Trap — Level 5 Lurker (DMA2009 p. 87) [Pre-MM3 Math]
*Trap* · **XP 200**

- **Trap:** A concealed animal trap attacks whenever a creature enters its square.
- **Perception:** DC 17: notice the trap.
- **Trigger:** The first creature that enters its space.
- **Attack** (Immediate Reaction, Melee). **Target:** The triggering creature. **Attack:** +8 vs. Reflex
- **Hit:** 1d10 + 4 damage, and ongoing 5 damage and the target is slowed (save ends both).
- **Countermeasures:** Adjacent to a pressure plate: DC 17 Thievery (standard action) disables the trap.
- **Upgrade to Elite (400 XP):** Area becomes 2-by-2 squares; Perception and Thievery DCs +2.

#### Gravity Sphere — Level 7 Obstacle (DMA2009 p. 88) [Pre-MM3 Math]
*Trap* · **XP 300**

- **Trap:** A gravity sphere disrupts ranged attacks and pulls nearby creatures.
- **Perception:** No check is necessary to notice it.
- **Additional Skill: Arcana:** DC 14: identify it as a gravity sphere.
- **Initiative** +5
- **Trigger:** Rolls initiative at the start of the encounter and attacks on its turn.
- **Attack** (Standard Action, Close burst 5). **Targets:** All creatures in burst. **Attack:** +10 vs. Fortitude
- **Hit:** The target is pulled 4 squares and slowed.
- **Effect:** The burst creates a magical zone imposing a -2 penalty to ranged attacks made inside it until the start of the trap's next turn.
- **Countermeasures:** A DC 19 Strength check (immediate reaction) reduces the pull by 1 square. Attack the sphere (AC 23, other defenses 11; hp 50); destroying it causes an explosion: close burst 5, +10 vs. Reflex, 2d10 + 5 damage, target pushed 2 squares.
- **Upgrade to Elite (600 XP):** Strength DC +2; a hit also knocks the target prone; ranged penalty becomes -4.

#### Madness Gas — Level 9 Lurker (DMA2009 p. 88) [Pre-MM3 Math]
*Hazard* · **XP 400**

- **Trap:** Four concealed nozzles dispense madness-inducing poison, each creating a cloud in a 4-by-4 square area.
- **Perception:** DC 14: notice vapor in the air. DC 19: notice the four nozzles.
- **Additional Skill: Nature:** DC 19: identify madness gas.
- **Initiative** +5
- **Trigger:** Rolls initiative at the start of the encounter and attacks any creature in a cloud each round on its turn.
- **Attack** ✦ Poison (Standard, Special). **Targets:** All creatures within a cloud. **Attack:** +12 vs. Fortitude
- **Hit:** 1d6 + 5 poison damage, and the target makes a melee basic attack against a random adjacent creature as a free action.
- **Countermeasures:** Holding breath avoids the attack, but a character who takes damage must succeed on a DC 19 Endurance check or be unable to hold breath until the start of his or her next turn. DC 19 Thievery disables a nozzle; once all four are disabled, the gas clears after its next action.

#### Fighter-Flinger — Level 10 Lurker (DMA2009 p. 88) [Pre-MM3 Math]
*Trap* · **XP 500**

- **Trap:** A spring-loaded platform under the sand flings a creature through the air.
- **Perception:** DC 21: notice the trap.
- **Trigger:** A creature enters its space.
- **Attack** (Opportunity Action, Melee). **Target:** The triggering creature. **Attack:** +13 vs. Reflex
- **Hit:** The target flies 2d6 squares in a random direction, takes 2d8 + 5 damage, and lands prone at the end of the movement.
- **Miss:** The target falls prone in a space adjacent to the trap.
- **Countermeasures:** Adjacent: DC 16 Thievery (standard action) triggers it; DC 21 Thievery (standard action) disables it, making the square safe. A DC 5 Athletics check (DC 11 without a running start) jumps over it.
- **Upgrade to Elite (1,000 XP):** Perception and Thievery DCs +2; the trap attacks the triggering creature and all adjacent creatures.

#### Spinning Column of Death — Level 15 Elite Blaster (DMA2009 pp. 88-89) [Pre-MM3 Math]
*Trap* · **XP 1,200**

- **Trap:** A 10-foot column filling a 2-by-2 area activates and attacks all creatures within reach.
- **Perception:** No check is necessary to notice it.
- **Initiative** +5
- **Trigger:** Rolls initiative at the start of the encounter and attacks on its turn.
- **Attack** (Standard Action, Close burst 2). **Targets:** All creatures in burst. **Attack:** +20 vs. AC
- **Hit:** 2d8 + 8 damage (crit 1d8 + 24), and push the target 1 square.
- **Miss:** Half damage, and the target is not pushed.
- **Countermeasures:** Attack the trap (AC 29, other defenses 17; hp 100) to destroy and disable it. An adjacent character can run a skill challenge to disable it (DC 23 Thievery; complexity 1, 4 successes before 3 failures); failure causes a close burst 2 attack as an immediate reaction.

[Sic: printed XP 1,200; the standard level 15 elite award is 2,400.]

#### Bouncing Barrage — Level 20 Elite Blaster (DMA2009 p. 89) [Pre-MM3 Math]
*Trap* · **XP 5,600**

- **Trap:** Six hidden pressure plates. Stepping on one fires a ball that releases poisoned needles at its apex, then bounces in a random direction and fires again each round until neutralized.
- **Perception:** DC 22: notice the firing mechanism. DC 27: notice a pressure plate.
- **Initiative** +9
- **Trigger:** Rolls initiative when a creature enters a square containing a pressure plate.
- **Attack** ✦ Poison (Standard Action, Close burst 2). **Targets:** All creatures in burst. **Attack:** +23 vs. Reflex
- **Hit:** 1d6 + 8 damage, and ongoing 10 poison damage (save ends).
- **Effect:** The trap moves 1d6 squares in a random direction.
- **Countermeasures:** Adjacent: DC 22 Thievery (standard action) triggers it; DC 27 Thievery (standard action) disables it (that plate becomes safe; others remain active). Attack the ball (AC 36, other defenses 32; hp 50) to disable the trap.

## PLB: The Plane Below: Secrets of the Elemental Chaos

### Demon Pox — Level 5+ Disease (PLB p. 16) [Pre-MM3 Math]

Typically delivered by infectious pallors in the Abyss; it can also be contracted from the melee attacks of infected demons.

- **Attack:** Encounter level + 3 or demon level + 3 vs. Fortitude
- **Endurance:** improve DC 15 + encounter level or demon level; maintain DC 10 + encounter level or demon level; worsen DC 9 + encounter level or demon level or lower.

| Stage | Effect |
|---|---|
| The target is cured. | — |
| Initial Effect | The target develops a multicolored rash of disgusting pox. Whenever a critical hit is scored against the target, it takes 1d10 extra damage and is **dazed** (save ends). |
| Intermediate | The pox begins to ooze and scab over. The target loses a healing surge until it is cured. Whenever a critical hit is scored against the target, it takes 1d10 extra damage and is **dazed** (save ends). While the target is **bloodied**, it is also **slowed**. |
| Final State | The target dies and 1d6 dretches [REF: MM2 p. 54] tear free from its corpse. |

### Elemental Hazards (PLB pp. 18–24)

These hazards expand on those in the *Dungeon Master's Guide* and *Manual of the Planes* [REF: DMG hazards; MP hazards → `07_monsters_and_traps/02_traps_hazards_diseases.md`, "Hazards"]. The dangers in this section can be transformed in style or approach without significantly altering their mechanics; often adjusting the damage type is the only change needed (*Elemental Flexibility*, PLB p. 19).

#### Gorgon Mud (PLB p. 18)

**Level 8 Obstacle Hazard** — XP 350

- **Hazard:** This hazard consists of 10 squares positioned in a larger field of mud or soft earth. The hazard affects any creature that enters one of its squares.
- **Perception:** DC 19: the character can discern if any adjacent squares contain gorgon mud.
- **Additional Skill (Arcana):** DC 14: the character recognizes the hazard's nature.
- **Trigger:** When a creature enters a square of gorgon mud, the hazard attacks.
- **Attack (Opportunity Action, Melee):** Target: The triggering creature. Special: A creature that has earth walk or that is immune to petrification is immune to the effect of gorgon mud. Attack: +11 vs. Fortitude. Hit: The target is **immobilized** (save ends). First Failed Saving Throw: The target is **restrained** (save ends). Second Failed Saving Throw: The target is **petrified** (save ends). Miss: The target is **slowed** (save ends).
- **Countermeasures:**
  - A character can make a DC 14 Athletics check to grant himself or herself or an adjacent creature a +2 bonus to the next saving throw against the mud's effect.
  - A character who makes a DC 19 Arcana check siphons the elemental energy from the mud, rendering inert 1 square, plus 1 square for every 5 points by which the check result beats the DC.
- **Upgrade to Elite (700 XP):**
  - Increase the DCs for Perception, Athletics, and Arcana checks by 2.
  - If the target fails a saving throw against the petrified effect, a save can no longer end that effect. The target's allies must physically break away the hardened mud (AC 2; Reflex 2, Fortitude 15; hp 90). Each attack that deals damage to the hardened mud deals the same amount of damage to the trapped target (reduced by the petrified condition's resist 20 to all damage). [Sic: printed "AC 2; Reflex 2".]

#### Luminous Node (PLB p. 18)

**Level 11 Blaster Hazard** — XP 600

- **Hazard:** The node usually occupies 1 square, but it can be as big as 3 squares on a side. The node deals fire, force, lightning, or radiant damage (choose one or roll a d4). Its energy is attracted to moving bodies within range. Creatures can enter the node's space.
- **Perception:** A luminous node sheds bright light in a 10-square radius. No check is required to notice it.
- **Additional Skill (Arcana):** DC 21: the character recognizes the hazard's nature.
- **Initiative:** +2
- **Trigger:** When a creature enters a square within 10 squares of the luminous node's space, the hazard rolls initiative. The hazard also makes an opportunity attack against a creature that enters or starts its turn in the node's space.
- **Attack (Standard Action or Opportunity Action, Ranged 10):** Target: One creature or the triggering creature. Attack: +15 vs. Reflex. Hit: 2d8 + 5 damage of a type from the following list, and an effect determined by that type.
  - **Fire:** 1d8 extra fire damage, and the target gains vulnerable 5 fire (save ends).
  - **Force:** The target is pushed 2 squares, knocked **prone**, and **slowed** (save ends).
  - **Lightning:** The target is **dazed** (save ends).
  - **Radiant:** The target is **blinded** (save ends).
  - Miss: Half damage.
- **Countermeasures:**
  - With a DC 21 Acrobatics check made as part of a move action, a character can enter the node's space without triggering an opportunity attack.
  - A character adjacent to or within the node's space can attempt a DC 16 Arcana check as a move action. If the check succeeds and the node's next attack hits, treat the attack as a miss. If the check succeeds and the node's next attack misses, the attack deals no damage.
  - A character within the node's space can attempt a DC 21 Arcana check as a move action. Results are as for a DC 16 Arcana check. In addition, three successful checks cause the node to dissipate, eliminating the hazard.
  - A character within the node's space can attempt a DC 26 Arcana check as a standard action. Results are as for a DC 21 Arcana check. In addition, a character who makes a successful check can force the node to attack any target in range.
- **Upgrade to Elite (1,200 XP):**
  - The node attacks twice per turn. Each attack can have a different damage type.
  - Dissipating the node requires six successful DC 21 Arcana checks instead of three.

#### Steel Rain (PLB p. 19)

**Level 15 Blaster Hazard** — XP 1,200

- **Hazard:** Tiny shards of sharp metal drop from the sky and burrow into the ground or into any creatures they hit. The hazard occupies three areas, each 3 squares on a side. Steel rain squares are **lightly obscured**. At the start of each round, the hazard moves 1d8 squares in a random direction or in a direction you choose.
- **Perception:** No check is necessary to notice the rain. DC 23: the creature sees that the "raindrops" are metallic.
- **Additional Skill (Arcana):** DC 23: the character recognizes the hazard's nature.
- **Trigger:** When a creature enters a square of steel rain or starts its turn there, the hazard attacks.
- **Attack (Opportunity Action, Melee):** Target: The triggering creature. Attack: +20 vs. AC. Hit: 1d10 + 5 damage, and ongoing 10 damage (save ends). Miss: Half damage.
- **Countermeasures:**
  - A character using a shield can hold it overhead as a minor action, gaining a +1 bonus to AC against the steel rain but losing any shield bonus to AC and Reflex against other attacks. These adjustments last until the start of the creature's next turn.
  - If a character makes a DC 23 Acrobatics check as part of a move action and ends the move outside the area of steel rain, he or she does not trigger an attack when moving through the hazard.
  - With a successful DC 18 Arcana check as a minor action, a character can force one area of steel rain not to move at the start of the next round. With a successful DC 27 check, the character can move that area 1d4 squares in a direction of his or her choice.
- **Upgrade to Elite (2,400 XP):**
  - Increase the DCs for Perception, Acrobatics, and Arcana checks by 2.
  - The steel rain occupies four areas, each 4 squares on a side.
  - Harmless precipitation lightly obscures the entire encounter area. When a creature is about to enter an adjacent square of steel rain, it makes a DC 23 Perception check as a free action; on a success, the creature spots the metal needles before moving into that square.

#### Voidblight (PLB p. 19)

**Level 15 Blaster Hazard** — XP 1,200

- **Hazard:** The voidblight occupies 9 contiguous squares. Each voidblight square must share a side, not just a corner, with at least one other voidblight square.
- **Perception:** No check is necessary to notice the mass.
- **Additional Skill (Arcana):** DC 23: the character recognizes the hazard's nature.
- **Initiative:** +2
- **Trigger:** The voidblight can sense nondemon living creatures within 20 squares, whether or not it has line of sight to them. When it does, the hazard rolls initiative. The mass moves on its turn, oozing through the air or dragging along the surface to a square occupied by a nondemon living creature. It has a speed of 5, fly 5 (hover). It then attacks such creatures that start their turns within its area.
- **Attack (Opportunity Action, Melee):** Target: Each nondemon living creature that starts its turn in the voidblight's square. Attack: +18 vs. Fortitude. Hit: 1d10 + 6 psychic damage, and ongoing 10 psychic damage and the target is affected by *voidblight insanity* (save ends both). While a conscious target is affected by the insanity, it must make a basic attack against an ally during its turn or take 10 extra psychic damage at the end of its turn. Special: A creature cannot make a saving throw against the voidblight's effect while within the hazard's square.
- **Countermeasure:** A character can attack a square of voidblight (AC 29; other defenses 27; hp 30; half damage from melee and ranged attacks). When reduced to 0 hit points, that square of voidblight is destroyed.
- **Upgrade to Elite (2,400 XP):** The voidblight fills 18 contiguous squares. Increase the voidblight's bonuses to attack rolls by 2. Increase all the voidblight's defenses by 2.

#### Gates of Winter (PLB pp. 19–20)

**Level 16 Lurker Hazard** — XP 1,400

- **Hazard:** On the hazard's turn, a wall of jagged ice rises from the ground. This hazard has a single origin square, but its effect is widespread.
- **Perception:** No check is necessary to notice the area of the hazard. Between the triggering of the hazard and its attack, creatures can see the frost on the ground shift, rise, and crack. DC 25: the character notices an area of thick frost, which is the hazard's origin square.
- **Additional Skill (Arcana):** DC 25: if the character is aware of the thick frost in the origin square, he or she recognizes the hazard's nature.
- **Initiative:** +2
- **Trigger:** The hazard normally triggers when a creature without the cold keyword comes within 20 squares of the origin square while the origin square has line of effect to that creature. Other triggers are possible. When triggered, the hazard rolls initiative. On its turn, the hazard creates an ice wall in a random part of the encounter area.
- **Attack (Standard Action, Area wall 10 within 20 squares):** Effect: A wall of ice erupts to a height of 6 squares. Any creature that starts its turn adjacent to the wall takes 2d6 + 6 cold damage. The wall blocks line of sight and blocks movement. If the wall appears in a space that a creature occupies, the creature slides to one side of the wall (roll randomly for direction) and is knocked **prone**. The wall remains until the start of the hazard's next turn and then crumbles into broken ice. The space formerly occupied by the wall is **difficult terrain**, which lasts until the end of the encounter.
- **Countermeasures:**
  - A character can make a DC 20 Acrobatics check or a DC 25 Athletics check as an opportunity action when the wall appears in that character's space; if the check succeeds, the character can shift 2 squares away from the wall and make a saving throw to avoid being knocked prone. A character who is normally allowed a saving throw to avoid being knocked prone gains a +2 bonus to the roll.
  - With a DC 20 Arcana check or Nature check made as a minor action, a character can determine the rough shape and location of the next wall.
  - A character can attempt a DC 22 Arcana check as an immediate interrupt when the wall appears; if the check succeeds, the character places 1 square of the wall in a different contiguous square. The wall cannot enter the original square. For every 5 points by which the check result beats the DC, the character can alter the location of 1 extra square.
  - With a DC 25 Arcana check as a standard action, a character can siphon energy from the origin square. After three such successful checks, the hazard is disabled for 24 hours.
  - A character who makes a DC 20 Athletics check as part of a move action can smash through part of the wall, leaving a hole and treating the square as difficult terrain instead of blocking terrain. The character takes 1d6 + 6 cold damage for moving through the wall this way.
- **Upgrade to Elite (2,800 XP):** Increase the DCs for Perception, Acrobatics, Athletics, Arcana, and Nature checks by 2. The walls crumble into difficult terrain after 2 rounds, so after the first round the hazard has two walls in existence at a time rather than one. These walls can cross each other.

#### Elemental Eruptions (PLB pp. 20–21)

**Level 18 Obstacle Hazard** — XP 2,000

- **Hazard:** A surface contains unstable elements in an area 10 squares on a side. Five squares within that area are ready to burst.
- **Perception:** No check is required to notice the area of the hazard. DC 25: the character can discern if any adjacent squares are ready to burst.
- **Additional Skill (Arcana):** DC 25: the character recognizes the hazard's nature.
- **Trigger:** When a nonelemental creature enters a square that is ready to burst, that square attacks with a random effect. Once it attacks, the square is no longer ready to burst, but a secondary effect persists (see below).
- **Primary Attack (Opportunity Action, Melee):** Primary Target: The triggering creature. Primary Attack: +22 vs. Fortitude. Hit: Roll a d8 to determine the attack's effect.

| d8 | Effect |
|---|---|
| 1 — Acid | 2d6 + 5 acid damage, and ongoing 10 acid damage (save ends). |
| 2 — Cold | 2d8 + 5 cold damage, and the primary target is **immobilized** until the end of its next turn. Aftereffect: The primary target is **slowed** (save ends). |
| 3 — Fire | 2d10 + 5 fire damage, and ongoing 5 fire damage (save ends). Whenever the primary target takes the ongoing damage, each creature adjacent to it takes 5 fire damage. |
| 4 — Force | 1d10 + 5 force damage, and the primary target is hurled 20 feet into the air, falls back into its original square (taking 2d10 damage), and is knocked **prone**. |
| 5 — Lightning | 3d6 + 5 lightning damage, and the primary target is **dazed** (save ends). |
| 6 — Poison | 3d6 + 5 poison damage, and ongoing 5 poison damage (save ends). Whenever the primary target takes the ongoing damage, each creature adjacent to it takes 5 poison damage. |
| 7 — Radiant | 2d6 + 5 radiant damage, and the primary target is **blinded** until the end of its next turn. Aftereffect: The primary target takes a −2 penalty to attack rolls (save ends). |
| 8 — Thunder | 3d6 + 5 thunder damage, and the primary target is pushed 1d6 squares, knocked **prone**, and **deafened** (save ends). |

  - Miss: Half damage.
  - Effect: The hazard makes a secondary attack that is a close burst 1 centered on the primary target.
- **Secondary Attack:** Secondary Target: Each creature in burst. Secondary Attack: +21 vs. Reflex. Hit: 1d8 + 5 damage of the same type as the primary attack. Effect: The burst creates an area of **difficult terrain** that lasts until the end of the encounter. When any creature enters the area or starts its turn there, the hazard makes another secondary attack as an opportunity action. On the hazard's turn each round, this area of effect expands by 1 square to a maximum of 4 squares.
- **Countermeasures:**
  - With a DC 25 Acrobatics check made as part of a move action, a character can move through the hazard's area without triggering the primary attack. If the character ends its movement in an untriggered square that is ready to burst, it triggers that square's primary attack.
  - A character who makes a DC 20 Arcana check as a minor action can choose 1 square of the hazard's area that does not erupt this round.
  - A character who makes a DC 25 Arcana check as a standard action can force 1 square that is ready to burst to erupt immediately, or can disperse its elemental energy so that the square cannot erupt for 24 hours.
- **Upgrade to Elite (4,000 XP):** Increase the DCs for Perception, Acrobatics, and Arcana checks by 2. 10 squares within the area are ready to burst.

#### Elemental Transformation Field (PLB p. 21)

**Level 18 Lurker Hazard** — XP 2,000

- **Hazard:** The air shimmers over a wide area, concealing 10 random squares of this hazard.
- **Perception:** No check is required to see the air shimmering. DC 25: the character can discern if any adjacent squares contain an elemental transformation field.
- **Additional Skill (Arcana):** DC 25: the character recognizes the hazard's nature.
- **Trigger:** When a creature enters one of the field's squares, the hazard attacks.
- **Attack (Opportunity Action, Melee):** Target: The triggering creature. Attack: +21 vs. Will. Hit: The target becomes a creature of flame, taking ongoing 15 fire damage (save ends). Until it saves against the ongoing fire damage, the following effects also apply:
  - The target is immune to fire damage from any source other than this hazard.
  - All the target's attacks deal fire damage rather than their normal type.
  - Any creature that starts its turn adjacent to the target takes 10 fire damage.
  - **First Failed Saving Throw:** The target is also **slowed** (save ends both), as more of its substance is transformed into fire.
  - **Second Failed Saving Throw:** The target is also **immobilized** (save ends all).
  - **Third Failed Saving Throw:** The target is permanently transformed into a nonliving column of semisolid fire and stops taking the ongoing fire damage from this hazard. Each creature that begins its turn adjacent to the column of fire takes 10 fire damage. The *Remove Affliction* ritual [REF: Remove Affliction ritual → `05_feats_and_rituals/05_rituals_and_martial_practices.md`, "Remove Affliction"] can restore the target to normal.
  - **Special:** The field does not attack creatures that are already under the effect of a previous successful attack by this hazard. Creatures already immune to fire are unaffected.
- **Upgrade to Elite (4,000 XP):** Increase the DCs for Perception and Arcana checks by 2. The hazard deals an additional type of damage. Each attack has a single damage type, but the hazard can target a creature already under the effect of one attack with another that deals the second damage type. (Replace "fire" with the appropriate type.)

#### Skystone Field (PLB p. 22)

**Level 19 Lurker Hazard** — XP 2,400

- **Hazard:** When triggered, bits of a solid horizontal surface shoot upward, potentially taking creatures with them. The hazard occupies an area at least 10 squares on a side; random squares within the area attack.
- **Perception:** DC 22: the character notices an array of cracks running throughout the surface and sees that certain blocks bounded by the cracks twist and shudder.
- **Additional Skill (Nature):** DC 27: as Perception, above.
- **Initiative:** +2
- **Trigger:** The trigger can be random, caused by the actions of creatures, or timed. When triggered, the field rolls initiative. Between the triggering and its attack, characters in the area know that something is amiss — different bits of ground begin to vibrate and twitch violently. On the field's turn, a random square within the skystone field is the origin of a close burst attack. The same square cannot attack more than once in an encounter.
- **Attack (Standard Action, Close burst 1):** Target: Each creature in burst. Attack: +22 vs. Reflex. Hit: The target is flung 30 feet into the air, then falls back down. It takes 3d10 damage and falls **prone** in a random square within 3 squares of its starting position. Miss: The target slides to an unoccupied square adjacent to the burst. If no such square is available, the attack hits automatically. Effect: The burst creates an area of **difficult terrain**.
- **Countermeasures:**
  - With a DC 27 Nature check as a minor action, a character can determine the square on which the hazard will center its attack during its next turn.
  - A character who knows which square will attack next can attempt a DC 22 Arcana check or Thievery check as a standard action. On a success, the character stabilizes that square so that the hazard does not attack in that round.
- **Upgrade to Elite (4,800 XP):** Increase the DCs for Perception and Nature checks by 2. The hazard attacks twice each round.

#### Lightningstone Field (PLB p. 22)

**Level 21 Warder Hazard** — XP 3,200

- **Hazard:** An area charged with the potential of a lightning storm. When a creature enters the area, it disrupts the field, causing a thunderous lightning discharge. The field usually occupies an area 10 squares on a side. Predators and scavengers near a lightningstone field are attracted by the sound of the explosion.
- **Perception:** DC 22: the character recognizes that something is amiss in the area.
- **Additional Skill (Arcana):** DC 27: the character recognizes the hazard's nature.
- **Initiative:** +2
- **Trigger:** When a creature enters a square of the lightningstone field, the hazard rolls initiative.
- **Attack (Standard Action, Melee):** Target: Each creature in the hazard's area. Attack: +26 vs. Fortitude. Hit: 1d10 + 3 lightning damage. Each creature adjacent to the target takes 5 thunder damage and is pushed 1 square. Miss: Half damage.
- **Upgrade to Elite (6,400 XP):** Increase the field's bonus to attack rolls by 2. A target hit by the hazard is also **dazed** until the end of its turn.

#### Void Crust (PLB p. 22)

**Level 22 Obstacle Hazard** — XP 4,150

- **Hazard:** When a creature within the hazard acts violently, the area beneath the creature gives way, dropping it into a seething void below. A void crust typically occupies 20 to 30 contiguous squares, each of which must share a side, not just a corner, with at least one other void crust square.
- **Perception:** DC 24: the character notices that the area ahead is treacherous and fragile.
- **Trigger:** If a creature attempts to move out of a square of void crust without shifting, makes an attack while in a square of void crust, or is hit by an attack while in a square of void crust, the hazard attacks.
- **Attack (Opportunity Action, Melee):** Target: The triggering creature. Attack: +25 vs. Reflex. Hit: 1d8 + 3 damage, and the target disappears into the void. It instantly reappears 20 feet above a random square 1d4 − 1 squares away and falls back to the surface, taking 2d10 damage. If the creature falls into its original space, it again takes damage and disappears into the void, falling again in another square. Miss: The target slides to an unoccupied adjacent square. If no such square is available, the attack hits automatically. Effect: The space vacated by the target remains open to the void. A creature forced into the opening can try to catch itself by attempting a saving throw before falling in. If it fails the saving throw, it is automatically hit by the void crust's attack.

#### Chaotic Planar Rift (PLB p. 23)

**Level 23 Elite Blaster Hazard** — XP 10,200

- **Hazard:** An unstable, plane-crossing phenomenon that randomly steals objects and energy from elsewhere and deposits them to harmful effect in the Elemental Chaos. The hazard typically covers a space at least 10 squares on a side.
- **Perception:** Change occurs so rapidly and wildly that an active rift is impossible to miss. DC 29: the character detects subtle changes in the air and nearby surfaces that herald the imminent opening of a chaotic planar rift.
- **Initiative:** +4
- **Trigger:** The trigger might be random or the result of a living creature first entering the field. Once triggered, the hazard rolls initiative. On its turn, the rift attacks from a random square within its area.
- **Attack (Standard Action, Close burst 1):** Target: Each creature in burst. Attack: +26 vs. Reflex. Hit: Roll a d6 to determine the attack's effect. Miss: Roll a d4 to determine the attack's effect.

| d6 (Hit) | Effect |
|---|---|
| 1 — Greatsword | 2d10 + 8 damage, and one creature adjacent to the target takes 5 damage. The sword then vanishes. |
| 2 — Sprouting Tree | 1d8 + 5 damage, and the target is knocked **prone**. One square of the target's space becomes **difficult terrain** until the end of the encounter. |
| 3 — Swarm of Acid Toads | 2d8 acid damage, and ongoing 10 acid damage (save ends). The toads then burrow into the ground and disappear. |
| 4 — Quicksand | The target is **restrained** (save ends). Aftereffect: The target is **immobilized** (save ends). A close burst 2 centered on the target is difficult terrain until the end of the encounter. |
| 5 — Stone Casket | Ongoing 10 damage, and the target is entombed within the casket (save ends both). While entombed, the target has line of sight or line of effect to no creature, and no creature has line of sight or line of effect to the target. Other creatures can attack the casket to release the entombed target (AC 5; Reflex 5, Fortitude 10; hp 40). |
| 6 — Silver Headband | The target gains vulnerable 20 to all damage (save ends). |

| d4 (Miss) | Effect |
|---|---|
| 1 — Undead Shield | Zombie arms claw free of the ground in the target's space. When the target moves, the undead arms move with it. They do not attack the target. The next attack against the target hits the arms instead, and they dissolve into dust. |
| 2 — Refreshed | The target regains a healing surge and, if expended, its second wind. |
| 3 — Simulacrum | A duplicate of the target appears 1d6 squares away from it. On the target's next turn, both it and the simulacrum take actions simultaneously; these actions need not be the same. The simulacrum can make attacks just as the original can. The simulacrum then vanishes. |
| 4 — Roots and Branches | Grasping vegetation fills a close burst 3 centered on the target; +28 vs. AC; 1d10 + 6 damage, and the target is **grabbed** (escape DC 33). |

#### Corruption Sludge Pool (PLB p. 23)

**Level 28 Obstacle Hazard** — XP 13,000

- **Hazard:** Brackish, pulsating puddles of hate, madness, and decay that inundate the lower regions of the Abyss; less frequently found in other parts of the Elemental Chaos and on other planes. Pools are typically 5 squares on a side but can grow larger, especially in the most dangerous parts of the Abyss.
- **Perception:** No check is required to notice the pool.
- **Additional Skill (Arcana):** DC 28: the character recognizes the hazard's nature.
- **Initiative:** +2
- **Trigger:** At the start of the encounter, roll initiative for the hazard. It makes a *lashing tendril* attack once each round when creatures are within reach. When any creature enters the pool's area or begins its turn there, the hazard makes a *sludge latch* attack.
- **Lashing Tendril Attack (Standard Action, Melee 3):** Target: One nondemon creature. Attack: +31 vs. Reflex. Hit: 1d8 + 6 acid damage, and ongoing 15 acid damage (save ends). The target is pulled 4 squares toward any square of the pool.
- **Sludge Latch Attack (Opportunity Action, Melee):** Target: The triggering creature. Attack: +31 vs. Fortitude. Hit: 2d8 + 10 acid damage, and the target is **grabbed** (escape DC 26), takes ongoing 15 poison damage (save ends), and is exposed to level 28 demon pox (see Demon Pox, PLB p. 16).
- **Countermeasure:** A character can ready a melee attack against a tendril that attacks him or her or attacks any ally adjacent to that character (an attack against any of these targets counts as one trigger for this readied action). On a hit (all the tendril's defenses are 40), the hazard can't make *lashing tendril* attacks (save ends).
- **Upgrade to Elite (26,000 XP):** Increase the hazard's bonus to attack rolls by 2. The pool makes two *lashing tendril* attacks each round; a separate readied action is required to attack and suppress each tendril. Increase the damage of the *sludge latch* attack to 3d8 + 10.

#### Multielemental Transformation Field (PLB pp. 23–24)

**Level 28 Lurker Hazard** — XP 13,000

- **Hazard:** The air shimmers over a wide area, concealing 10 random squares of this hazard.
- **Perception:** No check is required to see the air shimmering. DC 33: the character can discern if any adjacent squares contain a multielemental transformation field.
- **Additional Skill (Arcana):** DC 33: the character recognizes the hazard's nature.
- **Trigger:** When a creature enters one of the field's squares, the hazard attacks.
- **Attack (Opportunity Action, Melee):** Target: The triggering creature. Attack: +31 vs. Will. Hit: The target becomes a creature of mixed elements, taking ongoing 5 acid damage, ongoing 5 cold damage, ongoing 5 fire damage, ongoing 5 lightning damage, ongoing 5 poison damage, and ongoing 5 thunder damage (save ends all). Until it saves against the ongoing damage, the following effects also apply:
  - The target is immune to acid, cold, fire, lightning, poison, and thunder damage from any source other than this hazard.
  - Any creature that starts its turn adjacent to the target takes 15 damage of one of the following types, determined randomly: acid, cold, fire, lightning, poison, or thunder.
  - **First Failed Saving Throw:** The target is also **immobilized** (save ends both).
  - **Second Failed Saving Throw:** The target is permanently transformed into a nonliving column of mixed elements and stops taking ongoing damage. The transformation field repeats the attack against each creature adjacent to the target. In addition, each creature that begins its turn adjacent to the column of elements takes 10 damage of one of the following types, determined randomly: acid, cold, fire, lightning, poison, or thunder. The *Remove Affliction* ritual can restore the target to normal.
  - **Special:** A multielemental transformation field does not attack creatures that are already under the effect of a previous successful attack from the hazard.

## DSCC: Dark Sun Creature Catalog — Setting: Dark Sun

### Athasian Fantastic Terrain (DSCC p. 134)

[REF: Dungeon Master's Guide, terrain; Dungeon Master's Guide 2, terrain] These DARK SUN terrain features supplement the generic ones in the Dungeon Master's Guide and Dungeon Master's Guide 2. In terrain effects, "per tier" means per tier of play (heroic, paragon, epic) [REF: tier damage scaling, Dungeon Master's Guide]; "(easy/moderate/hard DC)" refers to the DC table of the Dungeon Master's Guide [REF: Dungeon Master's Guide, skill check DCs by level].

#### Barbed Cacti (DSCC p. 134)

- **Effect:** A creature that enters a square of barbed cacti takes 3 damage per tier and a -2 penalty to attack rolls (save ends). Patches cover 3 or 4 squares.
- **Usage:** Cordon off areas of the battlefield; cacti-covered squares can be accessed only by accepting damage and an attack hindrance.

#### Brambleweed (DSCC p. 134)

- **Effect:** Brambleweed squares are difficult terrain. A creature that starts its turn in a brambleweed square takes 5 damage per tier. A creature that ends its turn in a brambleweed square is restrained until the start of its next turn.
- **Usage:** Survives in areas of defiled ground; defilers use it to ward territory, and predators herd prey into it.

#### Defiled Terrain (DSCC p. 134)

Created by powerful defiling magic. Typically only major acts of defiling (such as arcane defiling) create defiled terrain. When a character or creature uses powerful defiling magic in a dramatic fashion, you can designate the area where the defiling took place as defiled terrain, choosing one of four types and applying its effects. It can also be used in encounter design to indicate past defiling. [REF: arcane defiling, Dark Sun Campaign Setting → `08_setting_and_planar_rules/02_dark_sun.md`, "Arcane Defiling — Arcane Feature"]

##### Ash Field (DSCC p. 135)

- **Effect:** Over time, wind blows the ash into lowlands where it gathers to form silt pools. Occasionally, squares of settled ash form in areas the wind rarely reaches.
- **Usage:** Found in canyons and other sheltered areas.

**Settled Ash** (single-use terrain): Ash from plants destroyed by defiling magic coats the ground. The slightest disturbance kicks up an obscuring cloud.
- _Standard Actions_ — **Requirement**: You must be adjacent to a square of settled ash. **Check**: Athletics check (easy DC) to raise a cloud of ash. **Success**: The ash fills the air, obscuring vision. **Target**: Each creature in a close blast 3 **Attack**: Level + 3 vs. Fortitude **Hit**: The target is blinded until the end of your next turn. **Effect**: The area of the blast is heavily obscured until the end of the encounter.

##### Black Sand (DSCC p. 135)

- **Effect:** A creature in a square of black sand regains half the normal number of hit points.
- **Usage:** Characters must consider positioning before using second wind or healing powers.

##### Dead Magic (DSCC p. 135)

- **Effect:** A creature in a square of dead magic takes a -5 penalty to the attack roll of any arcane or primal attack power. The arcane defiling power cannot be used in squares of dead magic.
- **Usage:** Use sparingly, especially when the party includes arcane and primal heroes. Requires an extremely powerful defiler (such as a sorcerer-king) to create.

##### Sickening Heat (DSCC p. 135)

- **Effect:** A creature that ends its turn in a square of sickening heat is weakened until the end of its next turn.
- **Usage:** Debilitating to strikers and other high-damage specialists; a monster with a power that slides and then immobilizes enemies is particularly effective there.

#### Glimmering Mirage (DSCC p. 135)

- **Effect:** A glimmering mirage is a wall 4 or more squares long, which blocks line of sight. A creature adjacent to this terrain gains concealment against ranged attacks. At the end of each round, roll a d6. On a result of 1, the glimmering mirage vanishes until the end of the encounter; on a result of 6, the mirage moves 5 squares in a random direction. Other results leave the scene unchanged.
- **Usage:** Lure adventurers to a location; conceal creatures; add a random element.

#### Lightning Pillar (DSCC p. 135)

- **Effect:** A lightning pillar occupies 1 square and is capable of delivering a lightning pillar strike attack.
- **Usage:** Gives characters and enemies an extra weapon.

**Lightning Pillar Strike** (at-will terrain): At your command, lightning lashes out from an ancient stone monolith.
- _Standard Actions_ — **Requirement**: You must be within 5 squares of a lightning pillar. **Check**: Arcana, Nature, or Religion check (hard DC) to trigger the pillar's attack. **Success**: You activate the lightning pillar. **Target**: One creature you choose in a close burst 5 **Attack**: Level + 3 vs. Reflex **Hit**: 2d6 + one-half level lightning damage.

#### Mudflats (DSCC p. 135)

- **Effect:** Particularly thick sections of mudflats are difficult terrain. The mire also hides mud sinks, occupying 2-by-2-square or larger areas.
- **Usage:** Scattered around the Sea of Silt; rarer inland ones draw settlers.

**Mud Sink** (at-will terrain; DSCC p. 136): A patch of innocuous mud conceals a clinging morass that proves hard to escape.
- _Standard Actions_ — **Target**: One creature adjacent to you and to a mud sink **Check**: Athletics check (moderate DC) to maneuver the target into the mud sink. **Success**: You slide the target 1 square to a mud sink square adjacent to it. **Attack**: Level + 3 vs. Reflex **Hit**: The target is immobilized (save ends). **Aftereffect**: The target is slowed (save ends).

#### Psychic Reservoir (DSCC p. 136)

- **Effect:** With a minor action, a character adjacent to a psychic reservoir can extract the energy from it, causing it to crumble to dust. If that character uses power points, he or she gains 1 power point that lasts until the end of the encounter or until expended. Otherwise, the character adds 5 psychic damage per tier to his or her next damage roll.
- **Usage:** Place in scattered spots to encourage quick action and maneuverability; valuable in encounters with creatures vulnerable to psychic damage.

#### Rocky Badlands (DSCC p. 136)

- **Effect:** Rocky badlands contain numerous teetering stone pillars.
- **Usage:** Ambush sites or locales for monster or bandit lairs.

**Teetering Stone Pillar** (single-use terrain): This towering stone column narrows at its base, making it top-heavy and unstable.
- _Standard Actions_ — **Requirement**: You must be adjacent to the pillar. **Check**: Athletics check (moderate DC) to collapse the pillar. **Success**: The pillar topples over. **Target**: One or two creatures, which must be adjacent to each other; one of the creatures must also be adjacent to the pillar **Attack**: Level + 3 vs. Reflex **Hit**: 1d10 + one-half level damage, and the target is dazed (save ends).

#### Salt Flats (DSCC p. 136)

- **Effect:** Violence in salt flats invariably results in painful injuries: salt crystals permeate whatever covering is placed over wounds, causing unending agony; clean water to wash away the salt or aid recovery is nonexistent. Dunes of the finest particulates, called salt piles, collect throughout the flats. [AMBIGUOUS: no numeric injury or healing penalty is stated in the text.]
- **Usage:** Vast regions of salt flats challenge travelers even without opponents or hazards.

**Salt Pile** (single-use terrain): A pile of wind-blown salt rests on the ground. A savvy combatant can use it to blind a foe or harm an injured foe.
- _Standard Actions_ — **Requirement**: You must be adjacent to the salt pile. **Check**: Athletics check (easy DC) to toss or kick a spray of particles. **Success**: The salt showers the target. **Target**: One creature in a close blast 3 **Attack**: Level + 3 vs. Reflex **Hit**: The target is blinded (save ends). If the target is bloodied, it is instead blinded and slowed (save ends both).

#### Sandy Wastes (DSCC p. 136)

- **Effect:** Sandy wastes are covered in rolling dunes that can hide bandits, raiders, and desert predators. A small dune covers a 3-by-3-square or larger area.
- **Usage:** Small dunes are ideal ambush spots.

**Small Dune** (terrain): A small, slowly shifting dune is formed from loose sand that parts easily, then flows back to erase any trace of disturbance.
- _Standard Actions_ — **Requirement**: You must be in a square of the dune. **Check**: Athletics check (easy DC) to burrow into the dune. **Success**: You bury yourself beneath the sand. You fall prone and have total concealment until you move or attack.

#### Silt Pool (DSCC p. 136)

- **Effect:** Silt pools are difficult terrain, and occasionally hide silt deep spots. They can also contain silt sink hazards (see Silt Sink, DSCC p. 140).
- **Usage:** Larger pools rarely go unnoticed; wading through one and risking deep spots might be the only path.

**Silt Deep Spot** (at-will terrain; DSCC p. 137): Within a shallow pool of silt, occasional deep spots can be exploited by observant combatants.
- _Standard Actions_ — **Check**: Nature check (hard DC) to recognize a deeper spot in the silt pool. **Target**: One creature you choose within a silt pool **Attack**: Level + 3 vs. Reflex **Hit**: The target is restrained (save ends).

#### Slipsand (DSCC p. 137)

- **Effect:** A creature that enters a square containing slipsand must make an Acrobatics check (moderate DC). On a failure, the creature falls prone and takes 5 damage per tier from the glass fragments.
- **Usage:** Greatly inhibits creatures untrained in Acrobatics or with low Dexterity; use judiciously because it can drastically reduce mobility.

#### Tree of Life (DSCC p. 137)

- **Effect:** A tree of life emits a 5-square aura. Creatures within the area regain the maximum possible number of hit points from healing effects. When making a skill check during the performance of a divination ritual, a character within the tree's aura gains a +5 bonus. Also, a character who takes an extended rest within the aura gains an extra healing surge that lasts until he or she takes another extended rest. A tree of life has 500 hit points and vulnerable 10 necrotic. It regenerates 5 hit points per hour. If the tree's hit points drop to 0, it dies.
- **Usage:** Rare; most are hoarded by sorcerer-kings. Defilers can draw on their magic more freely within the aura using tree of life defiling.

**Tree of Life Defiling** (at-will terrain): The tree of life pulses with vitality, fueling the powers of a greedy defiler.
- _Free Actions_ — **Requirement**: You must be within 5 squares of a tree of life. **Trigger**: You use arcane defiling or a power that deals necrotic damage to one or more of your allies **Effect**: For each ally that would take damage from the triggering effect, the tree of life takes that damage instead.

#### Z'tal Horde (DSCC p. 137)

- **Effect:** Each square of a z'tal horde is difficult terrain. A creature that ends its turn in a horde square takes 5 poison damage per tier. A creature that starts its turn in a horde square must make a saving throw before taking any other actions. If the saving throw fails, the creature falls prone. A close or an area attack that deals at least 1 point of damage destroys squares of a z'tal horde within the attack's area of effect. A z'tal horde remains undisturbed by creatures passing through it.
- **Usage:** Sometimes guardians for intelligent creatures; more often a scavenging horde near large predators' lairs.

### Hazards (DSCC p. 138)

[REF: Dungeon Master's Guide, hazards] Hazards are presented in the Dungeon Master's Guide stat block format: Level, role (Obstacle, Lurker, Warder, Blaster), XP, Perception / Additional Skill DCs, Trigger(s), Attack, and Countermeasures. Two additional web hazards appear in the Spider entry (DSCC p. 91; see Section 1).

#### Arena Hazards (DSCC p. 138)

##### Worthy Sacrifices — Level 8 Obstacle, Hazard, XP 350 (DSCC p. 138) [MM3/MV Updated Math] — Setting: Dark Sun

Bloated, maggot-ridden corpses litter the arena floor of Tectuktitlay's arena.

- **Hazard:** Piled corpses cover a 3-by-6-square area.
- **Perception:** No check is necessary to notice the corpses.
- **Additional Skill — Religion:** DC 14: The character notices purposeful movement, grasping limbs, and necrotic energy among the corpses.
- **Trigger 1:** When a living creature enters a square adjacent to the hazard, the hazard makes the following attack.
  - **Attack** (opportunity action; Melee 1): **Target**: The triggering creature **Attack**: +13 vs. AC **Hit**: 2d8 + 7 damage, and the hazard grabs the target.
- **Trigger 2:** After the hazard's first opportunity attack, roll initiative. On the hazard's initiative count, it makes the following attack. **Initiative** +10
  - **Attack** (necrotic; standard; Melee 1): **Target**: One creature grabbed by the hazard **Attack**: +11 vs. Fortitude **Hit**: 2d8 + 7 damage, and the hazard pulls the target into the hazard's space. A creature that starts its turn in the hazard's space takes 10 necrotic damage. **Miss**: Half damage.
- **Countermeasures:**
  - A character can move to a square adjacent to the hazard without triggering its opportunity attack by succeeding on a DC 19 Acrobatics check.
  - Succeeding on a complexity 1 skill challenge (4 successes before 3 failures) using either Nature or Religion destroys the hazard. The characters destroying the hazard must be adjacent to it. Each attempt takes a standard action. On a failed check, the character takes 5 necrotic damage.
  - The hazard has AC 14, Fortitude 19, Reflex 14, hp 70, resist 10 necrotic, and vulnerable 10 radiant. When the hazard is reduced to 0 hit points, it is destroyed.

##### Blood Tree — Level 9 Warder, Hazard, XP 400 (DSCC p. 138) [MM3/MV Updated Math] — Setting: Dark Sun

A dozen large trees in Gulg's Field of Spears, 30 feet tall, fill their squares and count as blocking terrain; their branches extend 3 squares in all directions. Only two or three are dangerous at any time.

- **Hazard:** A blood tree fills a square and is blocking terrain. All squares adjacent to the tree are difficult terrain. When a creature draws near, the hazard lashes out with its branches.
- **Perception:** No check is necessary to notice the tree.
- **Additional Skill — Nature:** DC 19: The character identifies the coiled threat of the blood tree's branches and correctly estimates the hazard's reach.
- **Trigger 1:** When a creature enters a square within the blood tree's reach, the hazard makes the following attack.
  - **Attack** (opportunity action; Melee 3): **Target**: The triggering creature **Attack**: +14 vs. AC **Hit**: 2d6 + 10 damage, and the target falls prone.
- **Trigger 2:** After the hazard's first opportunity attack, roll initiative. On the hazard's initiative count, it makes the following attack. **Initiative** +10
  - **Attack** (poison; standard; Melee 3): **Target**: One creature **Primary Attack**: +12 vs. Fortitude **Hit**: 2d8 + 3 damage, and ongoing 5 poison damage (save ends). The blood tree makes a secondary attack against the target. **Secondary Attack**: +12 vs. Fortitude **Hit**: The tree pushes the target 5 squares and knocks it prone.
- **Countermeasures:**
  - A character can move to a square within the hazard's reach without triggering its opportunity attack by succeeding on a DC 19 Nature check. Once a character succeeds on this check, it is not targeted by the blood tree's attacks for the rest of the encounter.
  - The blood tree has AC 14, Fortitude 19, Reflex 14, hp 100, and resist 10 poison. When the hazard is reduced to 0 hit points, it is destroyed.

##### Obsidian Facades — Level (Level) Obstacle, Hazard, XP Varies (DSCC p. 139) [MM3/MV Updated Math] — Setting: Dark Sun

Urik's arena walls and pillars are covered in jagged obsidian chunks that absorb the sun's heat. Arena combatants are subject to sun sickness [REF: Sun Sickness, DSCS p. 199 → `08_setting_and_planar_rules/02_dark_sun.md`, "Sun Sickness"] as well as the sharp walls.

- **Hazard:** Arena masters arrange tall, black pillars around the arena floor. Like the walls, the pillars bristle with jagged obsidian points that can cut when they are touched. (Note: level and XP are set by the DM; the header prints "Level (Level) Obstacle, XP Varies".)
- **Perception:** No check is necessary to notice the obsidian facades.
- **Trigger:** A creature enters a square adjacent to a pillar or a wall.
  - **Attack** (opportunity action; Melee 1): **Target**: The triggering creature **Attack**: Level + 3 vs. Reflex **Hit**: The target takes 2d4 damage per tier plus 2d4 fire damage per tier.
- **Countermeasures:** A character can move to a square adjacent to the hazard without triggering its opportunity attack by succeeding on an Acrobatics check (moderate DC).

#### Wilderness Hazards (DSCC p. 139)
_Description (DSCC p. 139):_ The following hazards are found outside the city-states and settlements of Athas. Some wasteland threats are specific to a particular region, but the majority can be located anywhere.

##### Chokedust Cloud — Level 2 Lurker, Hazard, XP 125 (DSCC p. 139) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** These areas of sand or dust, typically 3 squares by 3 squares in size, contain extremely fine particles. The slightest disturbance kicks up a stifling haze.
- **Perception:** DC 15: The character determines that the dust or sand in the area is particularly powdery.
- **Additional Skill — Nature** (only if the character succeeds on the Perception check): DC 12: The character identifies the nature of the chokedust area and realizes the risk of disturbing it.
- **Trigger:** When a character enters a square containing chokedust or when a square in the area is included in a blast or a burst attack, the hazard makes the following attack.
  - **Attack** (zone; opportunity action; Area the entire chokedust area): **Target**: Each creature in the area **Attack**: +4 vs. Fortitude **Hit**: The target is blinded and takes ongoing 5 damage (save ends both). A creature cannot save against this hazard's effect while it is within the cloud.
- **Countermeasures:**
  - A character can move into an area of chokedust without triggering its attack by succeeding on a DC 15 Acrobatics check as part of the move action.
  - A character can make a DC 10 Endurance check as a minor action to gain a +2 bonus to Fortitude against the chokedust cloud's attack. The bonus lasts until the end of the character's next turn.

##### Badlands Tremor — Level 5 Lurker, Hazard, XP 200 (DSCC p. 139) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** When a badlands tremor is triggered, the area shakes so violently it slams creatures painfully to the ground. The hazard is composed of four 1-square epicenters scattered about the encounter area.
- **Perception:** DC 17: The character notices a groaning noise in the earth moments before the ground begins to shake.
- **Additional Skill — Nature** (only if the character succeeds on the Perception check): DC 12: The character recognizes that a tremor is about to occur. DC 17: The character identifies the epicenters.
- **Trigger:** Once a creature enters the encounter area, roll initiative. On the hazard's initiative count, a random epicenter makes the following attack. **Initiative** +6
  - **Attack** (standard; Close burst 5): **Target**: Each creature in burst **Attack**: +8 vs. Reflex **Hit**: 2d10 + 2 damage, and the target falls prone. If the target was already prone, it is instead slowed until the end of its next turn. **Miss**: Half damage. **Effect**: Squares in the burst are difficult terrain.
- **Countermeasures:** A character can spend a minor action to make a DC 15 Acrobatics check to gain a +4 bonus against the hazard's attack.

##### Silt Sink — Level 8 Obstacle, Hazard, XP 350 (DSCC p. 140) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** A 4-by-4-square section of silt-covered ground conceals a 30-foot-deep pit.
- **Perception:** DC 19: The character detects a subtle difference in the silt flow over the area of the pit.
- **Additional Skill — Nature** (only if the character succeeds on the Perception check): DC 15: The character realizes that the silt sink is deep enough to bury a creature.
- **Trigger:** When a creature enters one of the hazard's squares, the hazard makes the following attack.
  - **Attack** (opportunity action; Melee): **Target**: The triggering creature **Attack**: +11 vs. Reflex **Hit**: 3d10 damage, and the target is immobilized and takes ongoing 5 damage (until escape; see "Countermeasures"). The target falls to the bottom of the silt-filled pit. **Miss**: The target returns to the last space it occupied, and its move action ends.
- **Countermeasures:**
  - A trapped character can make a DC 19 escape check as a move action to end the immobilized condition and rise 10 feet up the silt pit. The character is immobilized again if still in the pit at the end of his or her turn.
  - A nontrapped character who can reach someone in the pit (perhaps with a pole, a branch, or a similar tool) can spend a move action to pull a trapped creature 10 feet up the silt pit.

##### Devil Dune — Level 9 Obstacle, Hazard, XP 400 (DSCC p. 140) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** This heap of sand, up to 4 squares by 4 squares in size, is mobile enough to be pushed about by the relentless currents of air. It is also voluminous enough to swallow creatures in its flow.
- **Perception:** No check is necessary to spot the large mound of sand or to notice the high winds.
- **Additional Skill — Nature:** DC 19: The character realizes the suffocating danger posed by the devil dune.
- **Trigger 1:** Once a creature enters the encounter area, roll initiative. On the devil dune's initiative count, it moves and makes the following attack. **Initiative** +6
  - **Attack** (standard; Melee): **Effect**: The devil dune shifts 4 squares toward the nearest creature. This movement does not provoke opportunity attacks. **Target**: Each creature whose space the devil dune enters **Attack**: +12 vs. Reflex **Hit**: 2d6 + 3 damage, and the target is slowed, takes ongoing 5 damage, and treats all creatures more than 2 squares away as having concealment (save ends all). **Miss**: The target is slowed until the end of its next turn.
- **Trigger 2:** When a creature starts its turn entirely within the devil dune, the hazard makes the following attack.
  - **Attack** (opportunity action; Melee): **Target**: The triggering creature **Attack**: +12 vs. Fortitude **Hit**: 4d6 + 3 damage, and the target is restrained (escape DC 19).
- **Countermeasures:** As an immediate interrupt when the devil dune attacks, a character trained in Acrobatics can substitute an Acrobatics check result for his or her Reflex defense. The character must accept the result even if it is lower than his or her Reflex.

##### False Oasis — Level 13 Elite Lurker, Hazard, XP 1,600 (DSCC p. 140) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** A false oasis is 6 squares by 6 squares in size. The inviting illusion hides a cluster of bloodsucking desert creepers filling a 2-by-2-square area of blocking terrain at the center of the mirage.
- **Perception:** No check is necessary to notice the tranquil, compelling vision.
- **Additional Skill — Arcana:** DC 23: The character realizes that the oasis is an illusion and identifies the threat at the center of the area.
- **Additional Skill — Insight:** DC 18: The character recognizes the telltale signs that the oasis is an illusion, but can't sense the threat it conceals.
- **Trigger 1:** When a character approaches within 3 squares of the false oasis, roll initiative. On the hazard's initiative count, it makes the following attack. **Initiative** +10
  - **Attack** (charm, illusion; standard; Close burst 3): **Target**: One, two, or three creatures in burst **Attack**: +18 vs. AC **Hit**: The hazard pulls the target 2 squares toward its center. If the target ends this movement in a square adjacent to the area containing the creepers, the target is restrained (escape DC 27).
- **Trigger 2:** When a character starts its turn in a square adjacent to the area containing the creepers, the hazard makes the following attack.
  - **Attack** (necrotic; opportunity action; Melee): **Target**: The triggering creature **Attack**: +16 vs. Fortitude **Hit**: The target is weakened and takes ongoing 10 necrotic damage (save ends both). **Miss**: The target takes 5 necrotic damage.
- **Countermeasures:** The false oasis has AC 30, Fortitude 24, Reflex 24, Will 24, hp 105, and vulnerable 15 radiant. If the hazard is reduced to 0 hit points, the illusion dissipates.

##### Dust Funnel — Level 15 Blaster, Hazard, XP 1,200 (DSCC p. 141) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** The dust funnel is a zone created by an area burst 2 around a random square.
- **Perception:** DC 18: Before the first time the funnel manifests, the character recognizes the sound of the forces building and knows where it will appear.
- **Additional Skill — Nature:** DC 11: As Perception, above. [Sic: printed DC 11, lower than the Perception DC.]
- **Trigger:** Once a creature enters the encounter area, roll initiative. On the hazard's first turn, it manifests centered on a random square. In subsequent rounds, it makes the following attack.
  - **Attack** (standard; Close burst 2): **Effect**: Before the attack, the hazard moves 1d10 squares. **Target**: Each creature in burst **Attack**: +18 vs. Reflex **Hit**: 3d10 + 7 damage, and the target is immobilized and falls prone (save ends). Until the target saves, it moves with the funnel on the hazard's turn. **Miss**: Half damage, and the hazard pushes the target 3 squares and knocks it prone.
- **Countermeasures:**
  - A character can make a DC 23 Nature check as a minor action to find out which way the funnel will move on its next turn.
  - A character can grab hold of a sturdy object (such as a rocky outcropping) as a standard action. The character is immobilized, but he or she gains a +4 bonus to Reflex against the hazard's attack. A character can release his or her hold as a free action.

##### Desert Glass — Level 17 Obstacle, Hazard, XP 1,600 (DSCC p. 141) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** Desert glass covers 20 contiguous squares. The squares in this nearly frictionless area are difficult terrain.
- **Perception:** No check is necessary to notice that certain portions of the area contain broken, glasslike surfaces.
- **Additional Skill — Nature:** DC 20: The character identifies the squares of desert glass.
- **Trigger 1:** A creature starts its turn in a square of desert glass, stands up in a square of desert glass, or enters such a square.
  - **Attack** (opportunity action; Melee): **Target**: The triggering creature **Attack**: +20 vs. Reflex **Hit**: 2d6 + 7 damage, and the target falls prone and takes ongoing 10 damage (save ends). If the target is already prone, it is instead dazed until the end of its next turn.
- **Trigger 2:** When one or more squares of the hazard are included within a blast or a burst that has the cold, force, or thunder keyword, the hazard makes the following attack.
  - **Secondary Attack** (free; Close burst 1 centered on the triggering square or squares): **Target**: Each creature in burst **Attack**: +20 vs. Reflex **Hit**: 2d6 + 7 damage, and ongoing 10 damage (save ends). **Effect**: The desert glass is eliminated from the triggering square or squares.
- **Countermeasures:** A square of desert glass has AC 25, Fortitude 25, Reflex 25, hp 18. If a square of desert glass is reduced to 0 hit points, the hazard is eliminated from that square.

##### Venomous Spines — Level 21 Elite Blaster, Hazard, XP 6,400 (DSCC p. 141) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** One or more squares within a jungle area act as triggers for the nearby foliage. When activated, the triggers cause a flurry of poison-tipped spines to explode from the trees.
- **Perception:** DC 22: The character detects an odd, loose quality to the bark of some of the trees in the area.
- **Additional Skill — Nature:** DC 27: The character recognizes the nature of the venomous spine trees before moving within 6 squares of a trigger square.
- **Trigger:** When any character moves within 6 squares of a trigger square, roll initiative. On the hazard's initiative count, it makes the following attack. **Initiative** +14
  - **Attack** (poison; standard; Close burst 5): **Target**: Each creature in burst **Attack**: +24 vs. Reflex **Hit**: 4d10 + 3 poison damage. The hazard makes a secondary attack against the same target. **Secondary Attack**: +24 vs. Reflex **Hit**: The target is blinded and takes ongoing 5 poison damage (save ends both). **Miss**: Half damage.
- **Countermeasures:**
  - As a standard action, a character adjacent to a trigger square can reduce the size of the hazard's burst by 2 squares with a successful DC 32 Nature check. After three such successes, the hazard is neutralized.
  - A character who recognizes the nature of the hazard or has it pointed out to him or her can move within 6 squares of a trigger square without activating the hazard by succeeding on a DC 27 Acrobatics or Stealth check.

##### Defiled Plain — Level 24 Obstacle, Hazard, XP 6,050 (DSCC p. 142) [MM3/MV Updated Math] — Setting: Dark Sun

- **Hazard:** An area from 5 to 20 squares on a side has been denuded by the energy of defiling magic.
- **Perception:** DC 16: The character senses that the area's barrenness is unnatural. [Sic: printed DC 16; possibly a misprint of a higher DC.]
- **Additional Skill — Arcana:** DC 23: The character recognizes the stain of defiling magic on the land and the debilitating influence that remains.
- **Trigger:** When a creature enters one of the hazard's squares or starts its turn there, the hazard makes the following attack.
  - **Attack** (necrotic; opportunity action; Melee): **Target**: The triggering creature **Attack**: +27 vs. Fortitude **Hit**: 4d12 + 6 necrotic damage, and the target gains vulnerable 10 to all damage (save ends). **First Failed Saving Throw**: The target loses a healing surge. **Second Failed Saving Throw**: The target gains vulnerable 10 to all damage until cured by means of a ritual, such as Remove Affliction. The target cannot be attacked again by this hazard until cured. **Miss**: Half damage.
- **Countermeasures:** A character adjacent to or in a hazard square can make a DC 29 Arcana check as a standard action. If the check is successful, the hazard becomes inactive until the end of the character's next turn. An arcane character who has no arcane defiling feats (see Dark Sun Campaign Setting) gains a +2 bonus to this check; other characters take a -2 penalty for each arcane defiling feat they have. If a preserver spends two healing surges after making this check, he or she destroys the hazard. Healing surges spent in this manner can be regained only through an extended rest. [REF: Remove Affliction ritual; preserver; arcane defiling feats → `05_feats_and_rituals/05_rituals_and_martial_practices.md`, "Remove Affliction"; `08_setting_and_planar_rules/02_dark_sun.md`, "Arcane Defiling — Arcane Feature"]

## NCS: Neverwinter Campaign Setting — Setting: Forgotten Realms (Neverwinter)

### Creeping Madness — Level 5 Disease (NCS p. 160) [MM3/MV Updated Math] — Setting: Forgotten Realms (Neverwinter)

- **Stage 0:** The target recovers from the disease. Optional Rule: If the disease had progressed to stage 3 or higher, the target also gains a spellscar (see “Gaining a Spellscar,” page 42).
- **Stage 1:** While affected by stage 1, the target takes a –2 penalty to initiative checks and Will. The target gains a +1 bonus to the attack rolls of powers that have the psychic keyword.
- **Stage 2:** While affected by stage 2, the target loses one healing surge that cannot be regained until the target recovers from the disease. The target takes a –4 penalty to Perception checks and Insight checks.
- **Stage 3:** While affected by stage 3, the target takes a –2 penalty to skill checks. The target’s attacks deal 1d6 extra psychic damage.
- **Stage 4:** While affected by stage 4, the target descends into madness and is dazed.
- **Check:** At the end of each extended rest, the target makes an Endurance check:
  - **9 or Lower:** The stage of the disease increases by 1.
  - **10–14:** No change.
  - **15 or Higher:** The stage of the disease decreases by 1.

### Corpse Wall — Level 6 Elite Trap (NCS p. 181) [MM3/MV Updated Math] — Setting: Forgotten Realms (Neverwinter)

*Object* · **XP 500**

- **Detect** Perception DC 11 · **Initiative** +7
- **HP** 56 per square of the wall
- **AC** 18, **Fortitude** 20, **Reflex** 15, **Will** —
- **Immune** necrotic, poison, psychic, forced movement, all conditions; **Resist** 10 to all damage but fire and radiant; **Vulnerable** 5 radiant
- **Traits**
  - **Burned in Light:** When the wall takes radiant damage, saving throws against its grasp of the dead made before the start of its next turn gain a +2 bonus.
- **Standard Actions**
  - **Grasp of the Dead** (melee basic attack; necrotic) ✦ At-Will
    - **Attack:** Melee 2 (one creature); +9 vs. Reflex
    - **Hit:** 2d10 + 3 necrotic damage, and the target is immobilized (save ends).
    - **First Failed Saving Throw:** The target is restrained instead of immobilized (save ends).
    - **Second Failed Saving Throw:** The target is removed from play instead of restrained (save ends). It then reappears in the last space it occupied, or the nearest unoccupied space.
  - **Thrashing Hands** (melee) ✦ At-Will
    - **Effect:** The wall uses grasp of the dead twice.
- **Countermeasures**
  - **Delay:** Arcana or Religion DC 23 (standard action) against 1 square. **Success:** that square cannot attack until the end of the character's next turn.

### Hungry Shadow — Level 7 Minion Hazard (NCS p. 186) [MM3/MV Updated Math] — Setting: Forgotten Realms (Neverwinter)

*Terrain* · **XP 75** — Arcana DC 16 (after detecting it) identifies the hazard.

- **Detect** Perception DC 23 · **Initiative** +10
- **HP** 1; a missed attack never damages it
- **AC** 21, **Fortitude** 19, **Reflex** 19, **Will** —
- **Resist** 10 force, 10 radiant; **Immune** all damage except force and radiant, forced movement, all conditions, ongoing damage, teleportation
- **Traits**
  - **Color of Night:** The shadow is always hidden (invisible and silent), except from creatures whose space it shares.
  - **Planar Anchor:** It cannot move more than 20 squares from its starting point.
- **Standard Actions**
  - **Life Consumed** (melee; necrotic, psychic) ✦ At-Will
    - **Effect:** Before the attack, the shadow shifts 1 square into the space of a living creature.
    - **Attack:** Melee 0 (one living creature); +10 vs. Fortitude
    - **Hit:** The target is removed from play and takes ongoing 5 necrotic and psychic damage (save ends). When it saves, it reappears in a random unoccupied square within 5 squares of where it disappeared.
    - **Miss:** The shadow shifts 1 square to an unoccupied square.
- **Move Actions**
  - **Drawn to the Living** ✦ At-Will
    - **Effect:** The shadow shifts 1d6 squares toward the nearest living creature.
- **Countermeasures**
  - **Delay:** Arcana DC 23 (standard action) if the shadow is within 5 squares. **Success:** it vanishes and reappears at the start of its turn in 1d4 + 1 rounds.

### Ash Tree — Level 9 Hazard (NCS p. 210) [MM3/MV Updated Math] — Setting: Forgotten Realms (Neverwinter)

*Terrain* · **XP 400**

- **Detect** Perception DC 12 · **Initiative** +7
- **HP** 100
- **AC** 23, **Fortitude** 21, **Reflex** 14, **Will** —
- **Immune** fire, necrotic, poison, psychic, forced movement, all conditions, ongoing damage (except cold)
- **Minor Actions**
  - **Contracting Branch** (melee; fire, necrotic) ✦ At-Will
    - **Attack:** Melee 3 (one creature grabbed by the tree); +12 vs. Fortitude
    - **Hit:** The tree pulls the target adjacent to it, and the ongoing fire and necrotic damage increases to 10.
- **Triggered Actions**
  - **Burning Branch** (melee; fire, necrotic) ✦ At-Will
    - **Trigger:** A creature enters a square within 3 squares of the tree or starts its turn there.
    - **Attack (Opportunity Action):** Melee 3 (triggering creature); +12 vs. Reflex
    - **Hit:** 2d8 + 3 fire and necrotic damage, and the target is grabbed (escape DC 17) and takes ongoing 5 fire and necrotic damage until the grab ends.
- **Countermeasures**
  - **Delay:** If the tree takes 15 or more cold damage from one attack, it cannot use burning branch until after its next turn.

### Charnel Fields Filth Fever — Level 8 Disease (NCS p. 220) [MM3/MV Updated Math] — Setting: Forgotten Realms (Neverwinter)

- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target loses a healing surge.
- **Stage 2:** While affected by stage 2, the target loses a healing surge and takes a –2 penalty to AC, Fortitude, and Reflex.
- **Stage 3:** While affected by stage 3, the target loses all healing surges and cannot regain hit points. The target also takes a –2 penalty to AC, Fortitude, and Reflex.
- **Check:** At the end of each extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **11 or Lower:** The stage of the disease increases by 1.
  - **12–15:** No change.
  - **16 or Higher:** The stage of the disease decreases by 1.

## UD: Underdark

### Echo Madness — Level 9+ Disease (UD p. 46) [Pre-MM3 Math]

*This mental illness, brought on by the endless echoes of the Howling Warrens, slowly drives its victims insane, compelling them to remain within the Warrens.*

- **Endurance:** improve DC 20, maintain DC 15, worsen DC 14 or lower
- **Attack:** +12 vs. Will; add +2 to the attack bonus for each additional extended rest beyond the first one taken within the warrens.

| Disease state | Effect |
|---|---|
| The target is cured. | — |
| Initial Effect | The target takes a −2 penalty to Will and to all skill checks. |
| Normal state | The target gains the normal benefits of an extended rest, but only while taken within the Howling Warrens. |
| Final State | The penalty to Will and to all skill checks is eliminated. The target cannot gain the benefits of any rest except while in the Howling Warrens. |

### Typical Shallows Encounter Hazard — Deathcap (UD p. 31)

#### Deathcap — Level 12 Blaster Hazard (UD p. 31) [Pre-MM3 Math]
**XP 700**

- **Hazard:** a deathcap fills 1 square with difficult terrain. Any creature in the deathcap's space gains cover.
- **Perception:** no check is necessary to notice the deathcap. **Additional skill — Nature:** DC 16: the character identifies the mushroom as a deathcap.
- **Trigger:** when a creature enters the deathcap's space or an adjacent square, one of the deathcap's yellow spore pods ruptures, spewing toxic spores.
- **Attack** (immediate reaction; close burst 3): **Target:** each creature in the burst. **Attack:** +15 vs. Fortitude. **Hit:** 2d8 + 5 poison damage, and ongoing 10 poison damage (save ends). **Miss:** half damage.
- **Countermeasures:** a character who moves past a deathcap (but not into its space) can make a DC 22 Acrobatics check to avoid triggering the spores. A character can attack the deathcap (AC 5, other defenses 10; hp 70; resist 20 poison). Destroying the deathcap stops further spore pods from bursting.
- **Upgrade to Elite (1,400 XP):** the deathcap's attack becomes an opportunity action; increase the deathcap's damage by 1d8; increase the Acrobatics DC by 2.

#### Troglodyte Savage — Level 9 Skirmisher (UD p. 30) [Pre-MM3 Math]
*Medium natural humanoid (reptile)* · **XP 400**

- **HP** 98; **Bloodied** 49 · **Initiative** +10
- **AC** 23, **Fortitude** 21, **Reflex** 21, **Will** 20; see also slimecoated · **Perception** +7; darkvision
- **Speed** 6
- **Traits**
  - **Troglodyte Stench** ✦ Aura 1: each living enemy within the aura takes a −2 penalty to attack rolls.
  - **Slimecoated:** the troglodyte savage has a +4 bonus to escape attempts. In addition, it has a +4 bonus to AC and Reflex when targeted by an attack while it is moving.
  - **Combat Advantage:** a troglodyte savage deals 1d8 extra damage against any target it has combat advantage against.
- **Standard Actions**
  - **Spear** (melee basic attack; at-will) ✦ Weapon — +14 vs. AC; 1d8 + 8 damage.
  - **Javelin** (ranged basic attack; at-will) ✦ Weapon — Ranged 10/20; +14 vs. AC; 1d6 + 9 damage.
  - **Savage Leap** (melee; recharge 4 5 6) — The troglodyte savage charges. +15 vs. AC; 2d8 + 8 damage. During the charge, the troglodyte savage ignores difficult terrain and hindering terrain, and its movement does not provoke opportunity attacks.
- **Skills** Athletics +12, Endurance +13, Stealth +13
- **Alignment** chaotic evil · **Languages** Draconic
- **Ability Scores** Str 16 (+7), Dex 19 (+8), Wis 16 (+7), Con 18 (+8), Int 10 (+4), Cha 11 (+4)
- **Equipment** spear, 6 javelins

> The troglodyte deepscourge in the same encounter (level 9 artillery leader, UD p. 30) is also printed in Monster Manual 2 (UD p. 200). [REF: Troglodyte Deepscourge, MM2 → `07_monsters_and_traps/10_heroic_part9of10.md`, "Troglodyte Deepscourge — Level 9 Artillery (Leader) (MM2 p. 200) [Pre-MM3 Math]"]

### Death Frost — Level 13 Obstacle Hazard (UD p. 120) [Pre-MM3 Math]
**XP 800**

*Black frost creeps across the cold stone, hungry for the warmth of life.*

- **Hazard:** an area of 2 to 5 contiguous squares. When a living creature moves adjacent to a square of death frost, the hazard grows outward.
- **Perception:** DC 21: the character spots the dark sparkling of light reflecting off a black sheet of frost on a surface. **Additional skills — Arcana or Dungeoneering:** DC 23: the character recognizes and identifies the danger before moving adjacent to the death frost.
- **Trigger:** when a living creature enters a square adjacent to the death frost or starts its turn there, the hazard attacks.
- **Attack** (opportunity action; melee): **Target:** the triggering creature. **Attack:** +16 vs. Fortitude. **Hit:** 2d8 + 6 cold and necrotic damage. **Miss:** half damage. **Effect:** the death frost increases in size to include the space of the triggering creature.
- **Countermeasures:**
  - An attack that deals fire or radiant damage to a target in an area of death frost, or a burst or a blast that deals fire or radiant damage in an area of death frost, renders the entire hazard inert until the end of the attacker's next turn.
  - A character can melt or scrape away the death frost in 1 square of his or her space by making a successful DC 23 Thievery check as a standard action.
  - A campfire or similar blaze destroys the death frost in its square and adjacent squares after an hour of burning.

### The Worm Bridge — Level 10 Elite Obstacle Hazard (UD p. 131) [Pre-MM3 Math]
**XP 1,000**

*The gaping maw of an enormous undead purple worm forms the entrance to a covered bridge across troubled waters.*

- **Hazard:** a 2-by-2-by-2-square space occupied by the purple worm's head. A creature can freely enter or exit the area, but does so at its own peril. **Initiative** +5.
- **Perception:** DC 18: the character spots movement in the purple worm and realizes it is undead. **Additional skill — Arcana:** DC 21: the character recognizes the danger, knows its effect, and understands its countermeasures.
- **Trigger:** the worm bridge attacks any creature not given permission to cross it by Bragarra. It attacks when a creature enters or leaves its head's space, and it attacks any creatures within 2 squares of its head's space on its initiative count.
- **Attack** (standard action or free action; melee): **Target:** the triggering creature. **Attack:** +17 vs. AC. **Hit:** 2d6 + 5 damage, and the target is pushed 2 squares. A creature pushed behind the head is moved into its body, a 1-square-wide tunnel of dead flesh. Creatures in the body lack line of sight and line of effect to creatures outside the body. Damage dealt to the body does not harm the head.
- **Countermeasures:** a character in the head's space can use a standard action to attempt a DC 21 Athletics check. On a success, the character can either keep the mouth open or closed; either way, the Worm Bridge cannot attack until the end of the character's next turn. A character can attack the Worm Bridge's head (AC 24, other defenses 22; hp 220; resist 10 necrotic, resist 5 all). When the head is bloodied, it loses the ability to make attacks on its initiative count.

## PLA: The Plane Above: Secrets of the Astral Sea

### Environmental Hazards (PLA p. 28)

#### Storms, Whirlpools, and Other Anomalies (PLA p. 28)

- The Astral Sea continually generates arcane storms. Storms move fast and tend to sweep through an area; some dissipate on the spot, leaving a ship becalmed.
- **Whirlpools** are stationary, permanent swirling vortexes of energy that draw objects to their center.
- **Anomalies** are other permanent astral hazards; most move slowly (a third stay in place for months or years before drifting again).
- Skill checks used in challenges to avoid these hazards:

| Skill | Use |
|---|---|
| Arcana | Employ the vessel's magical instruments to detect oncoming hazards. |
| Endurance | Physically shield an ally from harmful or disorienting energy, bearing the brunt of the damage. |
| History | Recall the location of anomalies to be avoided. |
| Nature | Predict oncoming weather by observing astral eddies and astral wildlife. |
| Religion | Sense divine energy indicating the presence or past activities of deities and champions; identify mythic ruins floating since the Dawn War. |

- **Success:** the vessel avoids or effectively minimizes the ill effects of the storm, whirlpool, or anomaly. **Failure:** the characters suffer the results associated with the hazard.

#### Specific Astral Sea Hazards (PLA p. 29)

##### Brainswell Nebula (PLA p. 29)

Gigantic cloud formations resembling a diseased, pulsing brain, often encountered in githyanki-controlled sectors.

- **Effect:** When a creature uses a **daily power** or a **random recharge power** within a brainswell nebula, it takes **10 psychic damage per tier**.
- **Usage:** Add to a difficult encounter with githyanki pirates that understand the danger and change tactics.

##### Chainstorm (PLA p. 29)

Phantasmal shrieking chains (echoes of an imprisoned deity's rage); typically at least 10 by 10 squares; last minutes, days, or weeks.

- **Effect:** When a creature scores a **critical hit** or uses an **action point** while within a chainstorm, spectral chains manifest around it, **restraining** it (save ends).
- **Usage:** Slows mobile characters; works well with creatures that exploit immobilized enemies or combat advantage.

##### Devouring Cloud (PLA p. 29)

A chittering cloud of bright-red astral beetles; small wisps of about 10 contiguous squares up to areas hundreds of feet across.

- **Effect:** Devouring clouds are **difficult terrain** affecting both overland movement and flight. When a creature is **bloodied** or takes **ongoing damage** within a devouring cloud, the beetles frenzy: the triggering creature and each creature within 2 squares of it take **5 damage per tier**.
- **Usage:** Replaces a controller to divide a group fighting brutes and soldiers.

##### Mask of Zorthos (PLA p. 29)

A Gargantuan phantasmal clay mask spinning through the Astral Sea.

- **Effect:** When a creature touches the mask or ends its turn adjacent to it, it suffers this effect until it reaches **three milestones** or the effect is negated with a **Remove Affliction** ritual or similar effect: whenever the creature **saves against an effect that includes a dazing or stunning effect**, it takes **10 psychic damage per tier**.
- **Usage:** A surface on which an encounter takes place; astral marauders that daze or stun enemies take full advantage.

##### Nihilath Shroud (PLA p. 29)

A roiling wave of gray ectoplasmic matter that sprouts tentacles; usually a Huge piece of mobile terrain (some move randomly, others hunt githyanki and githzerai).

- **Effect:** When a creature starts its turn in a square of Nihilath shroud, it is **slowed** until the end of its next turn or until it hits a githyanki or githzerai with an attack. Any creature that **ends its turn** within a Nihilath shroud **loses a healing surge**.
- **Usage:** Works well in an encounter with mind flayers.

##### Psychic Storm (PLA p. 29)

Darkens astral clouds and reaches the size of earthly hurricanes. Escaping requires outrunning the storm's leading edge.

- **Effect:** When the escape attempt fails, the cloud either pushes the vessel or creature through a nearby color veil or leaves it in the area of effect. In the latter case, a creature that **starts its turn** within a psychic storm is **dazed** until the end of its next turn. In addition, **psychic attacks** made within a psychic storm gain a **+2 bonus to the attack roll** and **deal half damage**.
- **Usage:** Good for introducing a skill challenge; failure can lead to an unwanted location or an encounter with creatures hiding in the clouds.

##### Sehil's Guts (PLA p. 29)

A Huge phantasmal knot of blood-red tubes (the remains of the primordial Sehil).

- **Effect:** When a creature comes into contact with Sehil's guts or **ends its turn adjacent** to them, it suffers this effect until it reaches **three milestones** or the effect is negated with a Remove Affliction ritual or similar effect: **when the creature becomes bloodied, it and each of its allies within 3 squares of it grant combat advantage (save ends)**.
- **Usage:** Fitting set piece with aberrations or abominations that benefit from enemies granting combat advantage.

## BOVD: Book of Vile Darkness

### 7. Vile Encounters (DM's Book, Chapter 3) (PB pp. 24–39)

#### Building a Vile Encounter (DMB pp. 24–26)

A vile encounter expresses **Domination** (spreading evil, taking control or tempting), **Corruption** (magnifying an existing evil; often subtle, stakes revealed late), or **Annihilation** (destroying something good, innocent, or pure for its own sake). Include one or two of these elements:

- **Objective:** Make the opposition's goal one of the three expressions above.
- **Tactics:** Betrayal (exploiting or attacking its own allies); disturbing descriptions of effects; killing dying characters (use sparingly); lingering effects (scars, diseases, curses).
- **Opposition:** Use creatures whose story serves the objective; favor monsters that spread disease, drain healing surges, spawn allies from dead adventurers, or deliver effects that outlast the encounter.
- **Environment:** Should establish the stakes, reveal the enemy's objective, and reinforce the threat.
- **Consequences:** Failure should leave the world worse off; tell or foreshadow the stakes and follow through.

#### Vile Terrain (DMB pp. 27–29)

##### Agony Amplifier (DMB p. 27)
- **Effect:** An agony amplifier typically covers a space 3 squares on a side. Whenever a creature in that space takes damage, each other creature in the space takes 5 psychic damage per tier. If no other creature is in the agony amplifier, the triggering creature takes 5 extra psychic damage per tier.

##### Carnage Stone (DMB p. 27)
- **Effect:** Whenever a creature ends its turn on a square containing carnage stone, roll a d6. On an odd number, the creature falls prone. On an even number, the creature must make a melee basic attack as a free action against a random adjacent creature. If there are no adjacent creatures, the creature takes 5 psychic damage per tier.

##### Festering Corruption (DMB p. 27)
- **Effect:** An area of festering corruption is usually no larger than 4 squares on a side. Festering corruption has two effects, one for the living and one for the undead. Whenever a living creature ends its turn in an area of festering corruption, it must make a saving throw. On a save, there is no effect. On a failed saving throw, the creature takes 5 necrotic damage per tier and is slowed until the end of its next turn. Whenever an undead creature ends its turn in an area of festering corruption, it gains a +2 bonus to attack rolls and its speed until the end of its next turn.

##### Forgotten Soul (DMB p. 27–28)
- **Effect:** A forgotten soul typically occupies 1 square. It does not block line of sight or effect, but creatures cannot move through its space. On initiative count 10, a forgotten soul moves 1 square in a random direction into an unoccupied space. Creatures adjacent to a forgotten soul grant combat advantage and take a –2 penalty to attack rolls. As well, any creature that starts its turn adjacent to a forgotten soul must make a saving throw. On a save, nothing happens. On a failed saving throw, the creature is immobilized until the start of its next turn, and it takes 5 psychic damage per tier. A creature can use a melee or a ranged attack to destroy a forgotten soul. The attack hits automatically, and the forgotten soul is removed from play. Forgotten souls are immune to close and area attacks.

> **Errata (Rules Update 08/2012):** *Forgotten Soul* (BOVD p. 28): the failed-save sentence now gives the immobilization a duration ("until the start of its next turn"). Applied above.

##### Green Fog (DMB p. 28)
- **Effect:** A patch of green fog covers an area 4 squares on a side. Squares in the fog are lightly obscured. Each round on initiative count 10, roll a d4. The green fog moves a number of squares equal to the die result in a random direction. Should the green fog move entirely out of the encounter area, remove the fog from play. Any living creature that starts its turn in the green fog must make a saving throw. On a save, there is no effect. On a failed saving throw, the creature becomes a green fog mutant (save ends). Until the effect ends, the creature takes a –2 penalty to attack rolls, speed, and skill checks, but gains a +2 bonus per tier to damage rolls. If a creature ends the encounter still subjected to the green fog’s effects, the effects are permanent until the creature is the recipient of a Remove Affliction ritual or similar magic.

##### Hellfire (DMB p. 28)
- **Effect:** Whenever a creature that is not a devil enters a square containing hellfire or starts its turn there, it takes ongoing 5 fire and psychic damage per tier (save ends). If the creature is bloodied, the damage increases by 5. In addition, whenever a creature takes ongoing damage from hellfire, the creature cannot take opportunity actions or immediate actions until the start of its next turn.

##### Larvae Pool (DMB p. 28)
- **Effect:** A larvae pool covers a 2-square-by-2-square area and is difficult terrain. Any creature that ends its turn prone in the pool cannot crawl or stand up (save ends). Each time the creature fails a saving throw against this effect, the creature takes 5 damage per tier.

##### Lingering Evil (DMB p. 29)
- **Effect:** An area of lingering evil can be any size, though a 4-square-by-4-square space is common. Good creatures take a –1 penalty to ability checks and skill checks made in the area of lingering evil. In addition, a natural or fey beast will not willingly enter its space. If forced, the beast is dazed until it exits.

#### Vile Curses (DMB pp. 29–32)

##### Curse Rules (DMB pp. 29–30)

- A curse is an affliction gained from a specific action or event. Ways to impose one:
  - **Bestow Curse** (standard action ✦ Encounter) — **Attack:** Ranged 10 (one enemy); the curser's level + 3 vs. Will. **Hit:** At the end of the encounter, the target makes a saving throw; on a failed save, it gains the curse (stage 1).
  - **Dying Curse** (triggered ✦ Encounter; major villains) — **Trigger:** An enemy drops the curser below 1 hit point. **Attack (No Action):** Close burst 3 (triggering enemy in the burst); the curser's level + 3 vs. Will. **Hit:** At the end of the encounter, the target makes a saving throw with a –2 penalty; on a failed save, it gains the curse (stage 1).
  - **Cursed Locations:** Performing the triggering action subjects the character to an attack: the character's level + 3 vs. Fortitude; on a hit, the character makes a saving throw; on a failed save, the target gains the curse (stage 1). (Ruling: the book prints "on a hit, the character makes a saving throw. On a miss, the target gains the curse (stage 1)".)
- **Stages:** Stage 0 (dormant), 1 (initial), 2 (more severe), 3 (worst); most curses have four stages. The source specifies the starting stage.
- **Progression:** At the end of each extended rest, the cursed creature makes the curse's skill check, with no aid from allies. At or above the higher DC: stage decreases by 1. From the lower DC up to below the higher: no change. Below the lower DC: stage increases by 1. Some curses use more than two DCs or other times.
- **New stage:** Its effects apply at once and replace the previous stage's unless the curse says otherwise.
- **Dormancy:** Stage 0 does not end the curse; keep checking after each extended rest. The stage cannot go below 0. There is no final stage.
- **Lifting:** The curse persists for life, even through death and raising. It ends by completing its quest (the DM can substitute another) or by a Remove Affliction ritual or similar magic (the DM can rule a curse too potent). Ending a curse awards XP equal to a minor quest of your level.
- **Level:** A curse's level equals its source's level; use skill DCs for that level. [REF: Difficulty Class by Level, Rules Compendium → `01_core_mechanics_and_skills.md`, "Difficulty Class by Level"]

##### Accumulated Years — Variable Level Curse (DMB p. 30) [MM3/MV Updated Math]
- **Stage 0:** The curse is dormant.
- **Stage 1:** While affected by stage 1, the target takes a –2 penalty to Strength, Dexterity, and Constitution ability checks and skill checks.
- **Stage 2:** While affected by stage 2, the target takes a –2 penalty to Strength, Dexterity, and Constitution ability checks and skill checks. In addition, creatures more than 5 squares away from the target have partial concealment against it.
- **Stage 3:** While affected by stage 3, the target takes a –2 penalty to Strength, Dexterity, and Constitution ability checks and skill checks as well as weapon attack rolls. The target is slowed, and creatures more than 5 squares away from the target have partial concealment against it.
- **Stage 4:** While affected by stage 4, the target takes a –5 penalty to Strength, Dexterity, and Constitution ability checks and skill checks. In addition, the target is blinded, slowed, and weakened.
- **Check:** At the end of each extended rest, the target makes an Arcana or Endurance check.
  - **Lower than Easy DC:** The stage of the curse increases by one.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the curse decreases by one (if at stage 0, there is no change).
- **Lifting the Curse:** Perform a service for an evil hag (heroic tier), steal a kiss from an archfey (paragon tier), or bathe in the Pool of Eternal Youth (epic tier).

##### Misery Eternal — Variable Level Curse (DMB p. 31) [MM3/MV Updated Math]
- **Stage 0:** The curse is dormant.
- **Stage 1:** While affected by stage 1, whenever the target rolls a natural 20 on an attack roll, skill check, or ability check, the target must roll again and use the second result, even if it is also 20.
- **Stage 2:** While affected by stage 2, the target is affected by stage 1, and the target’s normal complement of actions on its turns does not include a minor action.
- **Stage 3:** While affected by stage 3, the target is affected by stages 1 and 2. In addition, the target becomes insubstantial against all damage except force damage and radiant damage. If the target drops below 1 hit point, it dies.
- **Check:** At the end of each extended rest, the target makes a Religion check.
  - **Lower than Easy DC:** The stage of the curse increases by one.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the curse decreases by one (if at stage 0, there is no change).
- **Lifting the Curse:** Drop a good creature to 0 hit points (heroic tier), spend a day and a night in the dark lands (paragon tier), or travel to the Empyron on Celestia and drink ambrosia from a sacred cup (epic tier).

##### Noisome Vapors — Variable Level Curse (DMB p. 31) [MM3/MV Updated Math]
- **Stage 0:** The curse is dormant.
- **Stage 1:** While affected by stage 1, all living creatures adjacent to the target take a –2 penalty to attack rolls.
- **Stage 2:** While affected by stage 2, all living creatures within 2 squares of the target take a –2 penalty to attack rolls. In addition, when a living creature ends its turn in a square adjacent to the target, that creature is weakened until the end of its next turn.
- **Stage 3:** While affected by stage 3, all living creatures within 3 squares of the target take a –2 penalty to attack rolls. In addition, any creature that ends its turn within 3 squares of the target takes 5 poison damage (10 at 11th level, 15 at 21st level), and it is weakened until the end of its next turn.
- **Check:** At the end of each extended rest, the target makes an Arcana check.
  - **Lower than Easy DC:** The stage of the curse increases by one.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the curse decreases by one (if at stage 0, there is no change).
- **Lifting the Curse:** Carry a toad in your pocket for a week (heroic tier), kill a slaad of your level or higher in single combat (paragon tier), or swallow a single drop of the River Styx (epic tier).

##### Sentient Tumor — Variable Level Curse (DMB p. 31) [MM3/MV Updated Math]
- **Stage 0:** The curse is dormant.
- **Stage 1:** While affected by stage 1, the target gains an unsightly growth bearing an eye in the center. The target gains a +2 bonus to Insight checks and Perception checks.
- **Stage 2:** While affected by stage 2, the growth swells in size. Whenever the target is first bloodied, it is dominated until the end of its next turn. The tumor always directs the target to attack an ally.
- **Stage 3:** While affected by stage 3, the target rolls two initiative checks at the start of combat. On each of its turns, it rolls a d6. On an odd number, the tumor chooses the target’s actions, causing it to attack its allies or approach them if they are out of range. On an even number, the target acts normally.
- **Check:** At the end of each extended rest, the target makes an Arcana or a Dungeoneering check.
  - **Lower than Easy DC:** The stage of the curse increases by one.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the curse decreases by one (if at stage 0, there is no change).
- **Lifting the Curse:** Convince a foulspawn to accept the tumor as a gift (heroic tier), cut a portion of the tumor away and fling it into the Far Realm (paragon tier), or shatter one of the seals containing the Chained God (epic tier).

##### Tomb King’s Wrath — Variable Level Curse (DMB p. 31) [MM3/MV Updated Math]
- **Stage 0:** The curse is dormant.
- **Stage 1:** While affected by stage 1, the target has vulnerable 5 to all damage.
- **Stage 2:** While affected by stage 2, the target has vulnerable 10 to all damage and takes a –2 penalty to attack rolls.
- **Stage 3:** While affected by stage 3, the target has vulnerable 10 to all damage, takes a –2 penalty to attack rolls, and is weakened. If the target drops below 1 hit point, it dies instantly, and its remains turn to dust.
- **Check:** At the end of each extended rest, the target makes a Religion check.
  - **Lower than Easy DC:** The stage of the curse increases by one.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the curse decreases by one (if at stage 0, there is no change).
- **Lifting the Curse:** Spend one week in the desert without food or water (heroic tier), convince a mummy to lift the curse (paragon tier), or travel to the Forgotten City and place a sacrificial offering on the altar of a dead god (epic tier).

##### Werewolf Lycanthropy — Variable Level Curse (DMB p. 32) [MM3/MV Updated Math]
- **Stage 0:** The curse is dormant.
- **Stage 1:** While affected by stage 1, the target takes a –2 penalty to Will.
- **Stage 2:** While affected by stage 2, whenever the target becomes bloodied, it makes a melee basic attack as a free action against an ally adjacent to it.
- **Stage 3:** While affected by stage 3, whenever the target is hit by an attack, it makes a melee basic attack as a free action against an ally adjacent to it.
- **Stage 4:** While affected by stage 4, the target becomes a werewolf under the DM’s control, but only on nights of the full moon. The werewolf’s bite exposes targets to this curse, rather than werewolf moon frenzy.
- **Check:** At the end of each extended rest, the target makes a Nature check if it is at any stage but 4.
  - **Lower than Easy DC:** The stage of the curse increases by one.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the curse decreases by one (if at stage 0, there is no change).
- **Lifting the Curse:** Bestow the curse to one good creature of your level or higher (heroic), seek out a werewolf lord and convince it to lift the curse (paragon), or gain an audience with the Maiden of the Moon and subject yourself to her judgment (epic). At the DM’s discretion, a Remove Affliction ritual performed on the target also lifts the curse.

##### Werewolf Bite (curse power) (DMB p. 32)

- At-Will · Standard Action · Melee 1
- **Target:** One creature
- **Attack:** Your level + 5 vs. AC
- **Hit:** 2d6 + your level damage. If this attack bloodies the target, it must make a saving throw at the end of the encounter with a –2 penalty. On a failed saving throw, it contracts the curse of werewolf lycanthropy (stage 1).

#### Vile Diseases (DMB pp. 32–34)

##### Contracting Vile Diseases (DMB p. 32)

- Monster-borne diseases need close contact: melee attacks without the weapon keyword.
- Add to a monster with such an attack — **Spreading the Disease** (disease; triggered): **Trigger:** This creature hits an enemy with a melee attack that lacks the weapon keyword. **Effect (No Action):** At the end of the encounter, the target makes a saving throw; on a failure, it contracts the disease (stage 1).
- Add to a monster without one — **Infectious Touch** (melee; disease) ✦ At-Will: **Attack:** Melee 1 (one creature); monster's level + 3 vs. Fortitude. **Hit:** At the end of the encounter, the target makes a saving throw; on a failure, it contracts the disease (stage 1).
- A disease's level equals its source's level; use skill DCs for that level. [REF: diseases, Rules Compendium → `07_monsters_and_traps/02_traps_hazards_diseases.md`, "Diseases"]

##### Deathsong — Variable Level Disease (DMB p. 33) [MM3/MV Updated Math]
- **Exposure:** An infected creature automatically exposes any character it touches. At the end of that creature's next short or extended rest, it makes a saving throw; on a failure, it contracts deathsong (stage 1).
- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target takes a –2 penalty to skills checks and ability checks based on Strength, Dexterity, and Constitution.
- **Stage 2:** While affected by stage 2, the target takes a –2 penalty to attack rolls, skills checks, and ability checks based on Strength, Dexterity, and Constitution. In addition, the target is dazed.
- **Stage 3:** The target dies.
- **Check:** At the end of each short rest and extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **Lower than Easy DC:** The stage of the disease increases by 1.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the disease decreases by 1.

##### Demon Fever — Variable Level Disease (DMB p. 33) [MM3/MV Updated Math]
- **Exposure:** Carried by some demons and transmitted through their natural attacks.
- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target takes a –2 penalty to attack rolls. In addition, the target loses a healing surge.
- **Stage 2:** While affected by stage 2, the target loses a healing surge. Whenever the target is first bloodied during an encounter, it takes 5 extra damage per tier, and the target must spend its standard action each round to make either a charge attack or a melee basic attack against the nearest ally (save ends).
- **Stage 3:** While affected by stage 3, the target loses all healing surges. Whenever the target is first bloodied during an encounter, it takes 10 extra damage per tier, and until the end of the encounter, the target must spend its standard action each round to make either a charge attack or a melee basic attack against the nearest ally.
- **Check:** At the end of each extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **Lower than Easy DC:** The stage of the disease increases by 1.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the disease decreases by 1.

##### Faceless Hate — Variable Level Disease (DMB p. 33) [MM3/MV Updated Math]
- **Exposure:** A creature that kills an infected creature is exposed; it makes a saving throw at the end of the encounter and on a failure contracts faceless hate (stage 1).
- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target must make every opportunity attack that it can, and its allies provoke opportunity attacks from it as if they were its enemies (they are not otherwise considered its enemies).
- **Stage 2:** While affected by stage 2, the target must make every opportunity attack that it can, and its allies provoke opportunity attacks from it as if they were its enemies (they are not otherwise considered its enemies). In addition, while the target is bloodied, it is blinded but has blindsight 5. If the target does not hit with an attack on its turn while bloodied, it takes 5 psychic damage per tier at the end of its turn.
- **Stage 3:** While affected by stage 3, the target’s eyes and mouth vanish. The target is blinded but has blindsight 5. The target’s alignment changes to evil if it wasn’t evil already, and it treats all creatures as enemies. Finally, whenever the target starts its turn with at least one creature within 5 squares of it, the target must use its standard action on its turn to make an attack if possible.
- **Check:** At the end of each extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **Lower than Easy DC:** The stage of the disease increases by 1.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the disease decreases by 1.

##### Melting Fury — Variable Level Disease (DMB p. 34) [MM3/MV Updated Math]
- **Exposure:** Touching or ingesting infected undead flesh (common to creatures associated with Kyuss): disease's level + 3 vs. Fortitude; on a hit, contract melting fury (stage 1).
- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target has vulnerable 5 to all damage.
- **Stage 2:** While affected by stage 2, the target has vulnerable 10 to all damage, and when the target takes damage from an attack that lacks a damage type, each creature adjacent to the target is exposed to the disease. At the end of the encounter, an exposed creature must make a saving throw. On a failed saving throw, the target contracts melting fury (stage 1).
- **Stage 3:** The target dies as the flesh melts away into a fetid pool. After 24 hours, the remains animate to become a decrepit skeleton (Monster Vault, page 255).
- **Check:** At the end of each extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **Lower than Easy DC:** The stage of the disease increases by 1.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the disease decreases by 1.

##### Psychic Parasites — Variable Level Disease (DMB p. 34) [MM3/MV Updated Math]
- **Exposure:** An infected creature's bite attacks, claw attacks, and the like, and its psionic attack powers that target Will; or inhaling air in places inhabited by aberrant creatures: disease's level + 3 vs. Will; on a hit, contract psychic parasites (stage 1).
- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target takes a –2 penalty to Insight checks and Perception checks. If the target has the Psionic Augmentation class feature, it regains 1 less power point after a short rest, though not after an extended rest.
- **Stage 2:** While affected by stage 2, the target takes a –5 penalty to knowledge checks, monster knowledge checks, Insight checks, and Perception checks. If the target has the Psionic Augmentation class feature, it cannot regain power points by taking a short rest.
- **Stage 3:** While affected by stage 3, the target is unconscious and cannot be awakened.
- **Check:** At the end of each extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **Lower than Easy DC:** The stage of the disease increases by 1.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the disease decreases by 1.

##### Scarlet Plague — Variable Level Disease (DMB p. 34) [MM3/MV Updated Math]
- **Exposure:** Inhaling the breath of an infected creature; proximity is usually enough to require a saving throw; on a failure, contract "red death" (stage 1).
- [Sic: the exposure text calls the Scarlet Plague "red death"; same disease.]
- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target takes a –2 penalty to attack rolls, skill checks, and ability checks.
- **Stage 2:** While affected by stage 2, the target takes a –2 penalty to attack rolls, skill checks, and ability checks. In addition, whenever the target misses with an attack or is moved by a pull, push, or slide, the target falls prone.
- **Stage 3:** The target dies.
- **Check:** At the end of each extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **Lower than Easy DC:** The stage of the disease increases by 1.
  - **Easy DC:** No change.
  - **Moderate DC:** The stage of the disease decreases by 1.

#### Vile Traps and Hazards (DMB pp. 35–39)

##### Crypt Thing — Level 18 Trap (DMB p. 35) [MM3/MV Updated Math]
- **Object** · **XP 2,000**
- **Detect** automatic **Initiative** +10
- **HP** 100
- **AC** 30, **Fortitude** 30, **Reflex** 25, **Will** —
- **Immune** necrotic, poison, psychic, forced movement, all conditions, ongoing damage
- **Standard Actions**
- **False Disintegrate** (illusion) [ranged] ✦ At-Will
- **Attack:** Ranged 5 (one creature); +21 vs. Will
- **Hit:** The target is stunned and invisible (save ends both).
- **Baleful Teleport** (force, teleportation) [ranged] ✦ Recharge 4 5 6
- **Attack:** Ranged 5 (one creature); +21 vs. Will
- **Hit:** The crypt thing teleports the target 4d20 squares in a random direction. Roll a d6 to determine direction: 1, up; 2, down; 3, north; 4, south; 5, east; 6, west. The crypt thing does not need line of sight to the destination space. If that space is occupied or is blocking terrain, the target takes 20 force damage and is thrust into the nearest unoccupied space. If the target is teleported into open air, it falls. The target does not get a saving throw to negate the teleportation.
- **Triggered Actions**
- **Claw** [melee] ✦ At-Will
- **Trigger:** A creature adjacent to the crypt thing attacks it.
- **Attack (Immediate Reaction):** Melee 1 (triggering creature); +23 vs. AC
- **Hit:** 4d8 + 8 damage.
- **Effect:** The crypt thing can push the target 1 square.
- **Countermeasures**
  - **Disable:** Arcana or Religion DC 32. Allies can use Arcana, Religion, or Thievery to aid the Arcana or Religion check, using the aid another action. Failure (27 or lower): The crypt thing recharges baleful teleport and uses it as a free action.
  - **Trace:** Arcana DC 32. Success: The character discovers the destination space of a creature hit by either of the crypt thing’s standard action attacks.
  - **Negotiate:** Diplomacy DC 32 (standard action). Success: The crypt thing truthfully answers one question about the room it occupies, what it guards, and about its nature. If asked about one of its victims, it insists the creature was disintegrated.
- A crypt thing rolls initiative and attacks on its turn when a living creature enters its room. It can speak and answers one question about its location and adjacent rooms per turn as a free action, without breaking off its attack. Identify: DC 32 Arcana or Religion.

##### Death Mold — Level 12 Hazard (DMB p. 36) [MM3/MV Updated Math]
- **Terrain** · **XP 700**
- **Detect** **Perception** DC 20 **Initiative** —
- **Immune** attacks
- **Triggered Actions**
- **Attack** (necrotic) [close] ✦ At-Will
- **Trigger:** A living creature enters or starts its turn within 3 squares of the death mold.
- **Attack (Immediate Reaction):** Close blast 3 (living creatures in the blast, including the triggering creature); +15 vs. Fortitude
- **Hit:** 2d6 + 14 necrotic damage. A Small or Medium target dropped below 1 hit point by this attack dies and immediately becomes a death mold zombie. The zombie rolls initiative and acts on its turn under the Dungeon Master’s control.
- **Miss:** Half damage.
- **Countermeasures**
  - **Dormant:** A character can use a radiant attack power to render the death mold dormant in a target square or squares in the attack’s area. No attack roll is necessary. Until the end of the character’s next turn, creatures do not trigger attacks from the dormant mold.
  - **Destroy:** A character can use a fire attack power to destroy the death mold in a target square or squares in the attack’s area. No attack roll is necessary.
- Typically covers 8 contiguous squares. Identify: DC 28 Dungeoneering or Nature.

##### Death Mold Zombie — Level 12 Brute (DMB p. 36) [MM3/MV Updated Math]
*Medium natural humanoid (undead)* · **XP 700**
- **HP** 147; **Bloodied** 73 **Initiative** +7
- **AC** 24, **Fortitude** 25, **Reflex** 21, **Will** 22 **Perception** +8
- **Speed** 4
- **Resist** 10 necrotic; **Vulnerable** 10 fire
- **Traits**
- **Dormant Corpse:** Whenever the zombie takes radiant damage, it falls prone.
- **Standard Actions**
- **Slam** [melee basic] ✦ At-Will
- **Attack:** Melee 1 (one creature); +17 vs. AC
- **Hit:** 2d12 + 12 damage.
- **Triggered Actions**
- **Spore Burst** (necrotic) [close] ✦ Recharge 5 6
- **Trigger:** An enemy hits the zombie with a weapon attack.
- **Attack (Immediate Reaction):** Close burst 2 (living creatures in the burst); +15 vs. Fortitude
- **Hit:** 3d6 + 12 necrotic damage. A Small or Medium target dropped below 1 hit point by this attack immediately dies and becomes a death mold zombie. The zombie rolls initiative and acts on its turn under the Dungeon Master’s control.
- **Str** 22 (+12) **Dex** 12 (+7) **Wis** 15 (+8)
- **Con** 17 (+9) **Int** 1 (+1) **Cha** 1 (+1)
- **Alignment** unaligned **Languages** —

##### Far Realm Anomaly — Level 15 Hazard (DMB pp. 36–37) [MM3/MV Updated Math]
- Hovers about four feet from the ground. Identify: DC 30 Arcana or Dungeoneering.
- **Object** · **XP 1,200**
- **Detect** Arcana or **Perception** DC 22 **Initiative** +9
- **Immune** attacks
- **Traits**
- **Distortion Field ✦ Aura 3:** Ranged attacks against creatures in the aura take a –2 penalty to the attack roll.
- **Standard Actions**
- **Attack** (polymorph, psychic) [close] ✦ Recharge 5 6
- **Attack:** Close burst 3 (non-aberrant creatures in the burst); +18 vs. Fortitude
- **Hit:** 2d6 damage plus 2d6 psychic damage, and the target mutates. Roll a d20 on the Far Realm Anomaly Mutation table. Unless otherwise specified in the mutation, the effects are permanent. The cleric power holy cleansing, the Remove Affliction ritual, or similar magic can end the effect.
- **Countermeasures**
  - **Disable:** Arcana DC 30. Failure (25 or less): The anomaly’s attack recharges and it uses it immediately as a free action.

###### Far Realm Anomaly Mutation (d20) (DMB p. 36)
Effects are permanent unless the mutation says otherwise. *Holy cleansing*, the Remove Affliction ritual, or similar magic can end them.

| d20 | Result |
|---|---|
| 1 | The target bleeds internally, instantly taking damage equal to its bloodied value. |
| 2 | One of the target’s arms becomes useless. The target cannot use the arm. |
| 3 | One of the target’s legs becomes useless. The target is slowed. |
| 4 | The target’s eyes explode as stubby tentacles erupt from its eye sockets. The target is blinded. |
| 5 | The target’s mouth seals shut. The target cannot speak. |
| 6 | The target’s ears grow wings and fly away. The target is deafened. |
| 7 | The target’s legs fuse into a fish tail or a snake tail. The target takes a –3 penalty to speed. |
| 8 | The target’s tongue grows too long for its mouth. |
| 9 | The target grows an unsightly growth on its head. The target cannot wear hats or head slot magic items. |
| 10 | The target loses all its body hair. |
| 11 | The target grows profuse body hair. |
| 12 | A small, screaming vestigial twin protrudes from the target’s torso. The target cannot gain surprise unless the vestigial twin is silenced or killed. The twin has 1 hit point, defenses equal to the target’s, and no attacks. If the twin is killed, the target loses a healing surge and takes damage equal to its healing surge value. |
| 13 | The target grows a strange hump on its back. |
| 14 | The target’s arms become tentacles. The target can no longer wear gloves, gauntlets, or rings, and weapon attacks made by the target take a –2 penalty. |
| 15 | The target acquires an extra eye in an unusual place, gaining a +1 item bonus to Perception checks. |
| 16 | The target’s legs become freakish and muscular until the end of the encounter. While its legs are altered, the target gains a +1 item bonus to speed. |
| 17 | The target’s skin thickens until the end of the encounter. While its skin is thick, the target gains a +1 item bonus to AC and Fortitude. |
| 18 | The target gains 15 temporary hit points. |
| 19 | The target grows wings until the end of the encounter. While it has wings, the target gains a speed of fly 4 (clumsy). |
| 20 | The target vanishes into the Far Realm. It is removed from play and takes ongoing 10 acid and psychic damage (save ends both). When the effect ends, the target returns to play in an unoccupied space of the DM’s choice within 3 squares of the space where it vanished from. |

##### Glyph of Changes — Level 20 Minion Trap (DMB p. 37) [MM3/MV Updated Math]
- **Object** · **XP 700**
- **Detect** **Perception** DC 34 **Initiative** —
- **Immune** attacks
- **Triggered Actions**
- **Attack** (polymorph) [close] ✦ Encounter
- **Trigger:** A creature enters a square containing the glyph.
- **Attack (Immediate Reaction):** Close burst 5 (creatures in the burst); +23 vs. Fortitude
- **Hit:** The target turns into a Tiny mouse for 1d6 hours.
- **Miss:** The target turns into a Tiny mouse (save ends).
- **Effect:** As a mouse, the target is dazed, and the only actions it can take are to shift or walk. All of the target’s equipment transforms with it. The cleric power holy cleansing, the Remove Affliction ritual, or similar magic can end the effect.
- **Countermeasures**
  - **Disable:** Thievery DC 34. Failure (29 or less): The glyph is triggered. Allies can use Thievery or Arcana to aid the Thievery check, using the aid another action.

##### Iron Boot — Level 2 Minion Trap (DMB p. 37) [MM3/MV Updated Math]
- **Object** · **XP 31**
- **Detect** **Perception** DC 20 **Initiative** —
- **Immune** attacks
- **Triggered Actions**
- **Attack** [melee] ✦ Encounter
- **Trigger:** A creature enters the trap’s square.
- **Attack (Immediate Reaction):** Melee 1 (triggering creature); +5 vs. Reflex
- **Hit:** 1d6 + 2 damage, and the target is grabbed by its foot, if it has one (escape DC 18). Until the grab ends, the target takes ongoing 5 damage. Each time the target makes an escape attempt against the grab, the target takes 5 damage. If the trap drops the target below 1 hit point, the target loses the foot. A creature with a lost foot is considered to be balancing and treats all surfaces as unstable (see the Acrobatics skill in the Rules Compendium). A creature can regain the missing foot through the cleric power holy cleansing or similarly powerful restorative magic.
- **Miss:** Half damage, and the target is immobilized until the end of its next turn.
- **Countermeasures**
  - **Disable:** Thievery DC 20. Success: The iron boot is jammed and cannot attack.

##### Lunacy Mist — Level 6 Hazard (DMB p. 38) [MM3/MV Updated Math]
- Typically covers 20 contiguous squares. Spot the golden motes: DC 15 Perception. Identify: DC 23 Arcana or Nature. Holding one's breath does not help.
- **Terrain** · **XP 250**
- **Detect** automatic **Initiative** —
- **Immune** attacks
- **Traits**
- **Lightly Obscured:** Squares in the mist are lightly obscured.
- **Triggered Actions**
- **Attack** (poison) [melee] ✦ At-Will
- **Trigger:** A creature starts its turn in the mist’s space.
- **Attack (Opportunity Action):** Melee 0 (triggering creature); +9 vs. Will
- **Hit:** 1d8 + 4 poison damage, and the target is subjected to lunacy (save ends). Until the effect ends, the target rolls a d6 at the start of its turn before taking any actions to determine the mist’s effects.
  - **1:** The target is stunned until the start of its next turn.
  - **2:** The target is dazed until the start of its next turn.
  - **3:** The target takes 5 poison damage and is slowed until the start of its next turn.
  - **4:** The target’s first action this turn must be a basic attack or a charge against the creature closest to it. If no creature is within range, the target is dazed until the start of its next turn.
  - **5:** The target takes a –2 penalty to attack rolls until the start of its next turn.
  - **6:** No effect.
- **Countermeasures**
  - **Avoid:** Endurance DC 23. The target can make an Endurance check when entering the mist as a free action. Success: The target gains a +4 bonus to Will against the mist until the end of the target’s next turn.

##### Mirror of Life Trapping — Level 10 Trap (DMB p. 38) [MM3/MV Updated Math]
- **Object** · **XP 500**
- **Detect** automatic **Initiative** —
- **HP** 50
- **AC** 5, **Fortitude** 10, **Reflex** 5, **Will** —
- **Immune** necrotic, poison, psychic, forced movement, all conditions, ongoing damage; **Vulnerable** 10 thunder
- **Triggered Actions**
- **Attack** [melee] ✦ At-Will
- **Trigger:** A creature that is not blind or blinded starts its turn adjacent to the mirror.
- **Attack (Opportunity Action):** Melee 1 (triggering creature); +13 vs. Will
- **Hit:** The target is trapped in the mirror. While trapped in the mirror, the target is removed from play. If there is already a creature trapped in the mirror, the effect ends for that creature, which returns to play in an unoccupied space within 3 squares of the mirror.
- **Miss:** The target is dazed until the start of its next turn.
- **Countermeasures**
  - **Destroy:** Reducing the mirror to 0 hit points destroys it but automatically kills any creature trapped inside.
- Identify: DC 26 Arcana.

##### Rot Grub Pit — Level 4 Trap (DMB p. 38) [MM3/MV Updated Math]
- **Object** · **XP 175**
- **Detect** **Perception** DC 21 **Initiative** —
- **Immune** attacks
- **Triggered Actions**
- **Attack** [melee] ✦ Encounter
- **Trigger:** A creature enters one of the trap’s four squares.
- **Attack (Immediate Reaction):** Melee 1 (triggering creature); +7 vs. Reflex
- **Hit:** The target falls 20 feet to the bottom of the pit, taking 2d10 damage and falling prone.
- **Miss:** The target returns to the last square it occupied, and its movement ends immediately.
- **Effect:** The false floor opens, and the pit is no longer hidden. Any creature that starts its turn in the pit is exposed to rot grub infestation. At the end of the encounter, the target must make a saving throw. On a failed saving throw, it contracts rot grub infestation (stage 1).
- **Countermeasures**
  - **Disable:** Thievery DC 21. Success: The false floor is jammed and cannot attack.
  - **Destroy:** Dealing 10 or more fire damage removes the rot grub infestation from the bottom of the pit.
- Identify the rot grubs (if visible): DC 14 Nature.

##### Rot Grub Infestation — Level 4 Disease (DMB p. 39) [MM3/MV Updated Math]
- **Stage 0:** The target recovers from the disease.
- **Stage 1:** While affected by stage 1, the target loses a healing surge and gains vulnerable 5 necrotic.
- **Stage 2:** While affected by stage 2, the target loses two healing surges. The target also takes a –4 penalty to skill checks.
- **Stage 3:** The target dies and, if Small or Medium in size, immediately becomes a rot grub zombie under the DM’s control.
- **Check:** At the end of each extended rest, the target makes an Endurance check if it is at stage 1 or 2.
  - **11 or Lower:** The stage of the disease increases by 1.
  - **12 to 17:** No change.
  - **18 or Higher:** The stage of the disease decreases by 1.

##### Rot Grub Zombie — Level 8 Skirmisher (DMB p. 39) [MM3/MV Updated Math]
*Medium natural humanoid (undead)* · **XP 350**
- **HP** 86; **Bloodied** 43 **Initiative** +9
- **AC** 22, **Fortitude** 20, **Reflex** 19, **Will** 17 **Perception** +2
- **Speed** 6
- **Immune** rot grub infestation
- **Standard Actions**
- **Slam** [melee basic] ✦ At-Will
- **Attack:** Melee 1 (one creature); +13 vs. AC
- **Hit:** 2d6 + 9 damage.
- **Flailing Slam** [melee] ✦ At-Will
- **Attack:** Melee 1 (one creature); +13 vs. AC
- **Hit:** 2d6 + 9 damage.
- **Effect:** Before or after the attack, the zombie can shift 1 square.
- **Rot Grub Hunger** (disease, necrotic) [melee] ✦ Recharge 5 6
- **Attack:** Melee 1 (one creature); +13 vs. AC
- **Hit:** 2d6 + 9 damage plus 2d6 necrotic damage.
- **Effect:** If the target is bloodied, it must make a saving throw at the end of the encounter. On a failed saving throw, it contracts rot grub infestation (stage 1).
- **Triggered Actions**
- **Corpse Collapse** ✦ Encounter
- **Trigger:** The zombie drops to 0 hit points.
- **Effect (No Action):** A rot grub swarm appears in an unoccupied square adjacent to the zombie.
- **Str** 20 (+9) **Dex** 16 (+7) **Wis** 6 (+2)
- **Con** 14 (+6) **Int** 4 (+1) **Cha** 13 (+5)
- **Alignment** unaligned **Languages** —

##### Rot Grub Swarm — Level 4 Brute (DMB p. 39) [MM3/MV Updated Math]
*Medium natural beast (swarm)* · **XP 175**
- **HP** 63; **Bloodied** 31 **Initiative** +3
- **AC** 15, **Fortitude** 15, **Reflex** 14, **Will** 15 **Perception** +2
- **Speed** 5; darkvision
- **Resist** half damage from melee and ranged attacks; **Vulnerable** 10 against close and area attacks
- **Traits**
- **Swarm Attack ✦ Aura 1:** Any enemy that starts its turn in the aura takes 5 damage plus 2 damage for each additional rot grub swarm adjacent to the enemy.
- **Swarm:** The swarm can occupy the same space as another creature, and an enemy can enter its space, which is difficult terrain. The swarm cannot be pulled, pushed, or slid by melee or ranged attacks. It can squeeze through any opening that is large enough for at least one of the creatures it comprises.
- **Clumsy Attacker:** The rot grub swarm cannot make basic attacks.
- **Standard Actions**
- **Infesting Bite** [melee] ✦ At-Will
- **Attack:** Melee 1 (one creature); +9 vs. AC
- **Hit:** The target takes ongoing 5 damage (save ends).
- **First Failed Saving Throw:** The target takes ongoing 10 damage (save ends).
- **Second Failed Saving Throw:** The target takes ongoing 15 damage (save ends).
- **Str** 10 (+2) **Dex** 13 (+3) **Wis** 11 (+2)
- **Con** 13 (+3) **Int** 2 (–2) **Cha** 4 (–1)
- **Alignment** unaligned **Languages** —

##### Symbol of Death — Level 29 Minion Trap (DMB p. 39) [MM3/MV Updated Math]
- **Object** · **XP 3,750**
- **Detect** Arcana or **Perception** DC 41 **Initiative** —
- **Immune** attacks
- **Triggered Actions**
- **Attack** (necrotic) [close] ✦ Encounter
- **Trigger:** A creature enters a square containing the symbol of death.
- **Attack (Immediate Reaction):** Close burst 3 (living creatures in the burst); +32 vs. Fortitude
- **Hit:** 10d10 necrotic damage. If this reduces the target to 30 hit points or fewer, the target dies.
- **Miss:** Half damage.
- **Countermeasures**
  - **Disable:** Thievery DC 41. Failure (36 or less): The glyph is triggered. Allies can use Thievery or Arcana to aid the Thievery check, using the aid another action.

## DEMON: Demonomicon

### Corrosive Salt Stream — Level 20 Obstacle Hazard, XP 500 (DEMON p. 60) [MM3/MV Updated Math]

- **Hazard:** A crystalline salt flow attacks any creature that falls into it. **Perception:** no check needed.
- **Attack (Opportunity Action):** Melee 0; **Target:** one creature in the stream; **Attack:** +23 vs. Fortitude. **Hit:** 3d6 + 6 damage, and the target is slowed (save ends). **Miss:** Half damage, and the target is slowed until the end of its next turn.
- **Special:** Whenever a creature starts its turn in the stream, the current moves it 5 squares downstream.
- **Countermeasures:** A DC 26 Acrobatics or Athletics check (minor action) floats a character atop the stream until the end of its turn; the stream does not attack at the end of that turn.

### Viper Tree — Level 22 Obstacle Hazard, XP 500 (DEMON p. 60) [MM3/MV Updated Math]

- **Hazard:** Fills a space up to 3 squares on a side and lashes out at any creature within 3 squares. **Perception:** DC 16 — branches look like snakes. **Arcana:** DC 24 — recognizes the viper tree.
- **Initiative +11.** Activates and rolls initiative when any creature comes within 3 squares.
- **Attack (Standard Action):** Close burst 3; **Target:** creatures in burst; **Attack:** +27 vs. AC. **Hit:** 2d6 + 7 poison damage, and the target is immobilized and takes ongoing 15 poison damage (save ends both).
- **Countermeasures:** The viper tree fears fire: −4 penalty to attack rolls against any creature carrying open flame. It can be attacked (AC 26, Reflex 24, Fortitude 24, 12 hit points, vulnerable 10 fire); destroying it ends the threat.

### Necroclasm Cloud — Level 20 Obstacle Hazard, XP 500 (DEMON p. 70) [MM3/MV Updated Math]

- **Hazard:** Fills an area 4 squares on a side. **Perception:** DC 27 — notices the exceptional darkness in the water.
- **Trigger:** attacks when a creature enters any of its squares. **Attack (Immediate Interrupt):** Melee; **Target:** the triggering creature; **Attack:** +23 vs. Fortitude. **Hit:** 2d8 + 6 necrotic damage, the target is blinded and takes ongoing 15 necrotic damage, and the cloud shrinks from its space to occupy the target's square (save ends all). When the target saves, the cloud expands in a close burst 4 from the target's square.

### Abyssal Portal — Obstacle Hazard, XP by level (DEMON p. 83) [MM3/MV Updated Math]

*A portal to the Abyss whispers in your mind, drawing you forward as it compels you to revel in chaos and murder.* Scales to any party level.

- **Hazard:** A demon hole, demongate, or dimensional passageway; the DM determines its size. It provides no cover and does not block movement.
- **Perception:** DC 10 + one-half the portal's level notices it (demongates and demon holes might require no check; a dimensional passageway might not be noticed). **Insight:** DC 15 + one-half the portal's level — an unknown evil taints the area, whispering of murder.
- **Trigger:** When any creature moves within 5 squares of the portal, the hazard attacks.
- **Attack (Opportunity Action):** Ranged 5; **Target:** the triggering creature; **Attack:** the portal's level + 4 vs. Will. **Hit:** The target makes a melee basic or ranged attack as a free action against a random creature determined by the DM. **Aftereffect:** The portal pulls the target 2 squares.
- **Special:** A target pulled into the portal leaves the plane and enters the Abyss; its location there and any option to return are the DM's decision.
- **Countermeasures:** As a minor action a creature can make a Charisma check (DC 15 + one-half the portal's level) to ignore the hazard's effect until the start of its next turn. If a creature closes the portal, it cannot attack.
