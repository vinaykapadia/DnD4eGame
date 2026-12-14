# Brief 10: First playtest feedback

The user's playtest notes (2026-12-14): nine changes, three questions, and one idea about learning monster defenses.
Each item, what was done, and the readings taken where the corpus or the request left room.

## Changes

- **F1. Starting ability scores.** A new hero starts at 10 in every score and 8 in Constitution. The point-buy rules
  start from 10, 10, 10, 10, 10 and 8 and leave which score gets the 8 to the player
  (`04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md`, point buy); `PointBuy.Start()` now puts
  it in Constitution. "Reset" goes back to the same scores.
- **F2. Nothing pre-selected.** A new hero has no race, class, skills, feats, powers or gear. Choosing or changing the
  class no longer copies the class's example build; it clears the skills, feats, powers, class options and gear picked
  for the old class (a Dilettante power from another class stays). The race step still fills in the race's first
  ability option and trait so a race is complete when picked.
- **F3. Descriptions on hover, every step.** Races, racial ability and trait options, classes and class options,
  ability scores (what each one affects, from `01_core_mechanics_and_skills.md` §2's table), skills, feat choices,
  powers, gear (from the equipment entries; light armor and shield text from
  `06_equipment_and_magic_items/01_mundane_equipment.md`), alignment, deities and the step list all describe themselves
  in the box under the choices. The text is built from the content entries; nothing new is written into the rules data.
- **F4. Twin strike, one or two creatures.** "Targets: One or two creatures" (ranger.md "Twin Strike"). The rules engine
  already allowed two targets; the screen now picks targets one click at a time: click a creature, then a second one
  for an attack on each, or the first one again for both attacks on it.
- **F5. Following the computer's turns.** On a monster's turn (or a hero handed to the computer) the game holds each step
  longer, walks more slowly, and writes each log line above the action bar as it happens. Autoplay checks keep the
  quick pace.
- **F6. Split the tree showed no targets.** It needs exactly two creatures within 3 squares of each other (ranger.md
  "Split the Tree"); the screen only offered creatures that could be a power's only target. Same fix as F4: the first
  click picks one, then the creatures that fit with it light up.
- **F7. Party statistics.** Pointing at a name in the turn order shows that creature's panel: for a hero, hit points,
  bloodied value, surges and surge value, action points, second wind, defenses, speed, initiative, Heal, weapons,
  expended powers, conditions and effects; for a monster, only what the heroes can see (bloodied or not, conditions,
  effects) and its defenses as far as they are known (F8).
- **F8. Monster defenses are never shown.** Attack rolls against a monster read "d20 9 + 7 = 16: hit"; against a hero
  the defense is still shown. The roll's parts are listed (combat advantage, cover, concealment and other modifiers).
  Target hints and the monster panel show what the party has learned instead (the user's idea): `??` until attacked,
  `>12` after a miss with a total of 12, `≤17` after a hit with 17 (a tie hits), `13–17` with both, and the exact number once the
  range closes. Readings (`DefenseKnowledge`):
  - a natural 1 misses whatever the total, so it teaches nothing; a natural 20 always hits, but it is a critical hit only
    if the total would hit (02 §6 "Making Attacks"), so a critical hit teaches "at most" and a plain natural-20 hit
    teaches "at least";
  - the bounds are on the monster's printed defense: a roll against a defense changed by an effect (total defense, a
    ranged attack from a non-adjacent attacker against a creature with that trait...) is shifted back by the change;
  - every monster built from the same stat block shares what is known; it lasts for the fight;
  - only heroes' attacks teach the party; "Reveal monster stats" (test) still shows everything.
- **F9. Choosing the dice (test).** A "Choose dice (test)" toggle beside "I control the monsters (test)": while on, every
  die rolled asks for its result, with a "Random" button. Off, rolls are fair as the rules require
  (`10_runtime/01_gm_procedure.md` §3).

## Questions answered

- **Moving, acting, then moving again with the same move action.** No. A turn is a standard, a move and a minor action
  in any order (02 §2 "The Structure of a Turn"), and walking is one move action: "move up to speed"
  (02 §9 "Walk"). Nothing lets one move action be split around another action. You can walk, attack, then use another
  move action (for example by giving up the standard action for a second move action), but that is a second action.
- **Beacon of hope healed 9, 4 and 9 instead of 5.** A bug. Healer's Lore was added to the 5 hit points, but after the
  08/2012 errata it applies only when the power lets the creature spend a healing surge (cleric.md "Healer's Lore"), and
  beacon of hope spends none. Fixed: it restores 5 (the 4 was a hero 4 short of full).
- **Sacred flame shown as +4 but rolled + 0 or + 2.** The +4 on the power is its own bonus; the roll also takes
  situational modifiers, which the log didn't list: an enemy between the cleric and the target gives the target cover
  against ranged attacks (−2, 02 §6 "Cover"), and so on. The log now lists each one, for example
  "d20 5 + 4 − 2 (cover) − 2 (concealment) = 5".

## Found while checking

- The sandbox player paused whenever another window had the focus, so unattended checks sometimes stalled. With
  `-screenshot` it now keeps running in the background.
