# Brief 06: The First Combat Scene (Presentation)

Status: **approved 2026-12-13**. The user accepted D2–D7 as suggested and answered D1, D8 and D9; the decisions are recorded in §5.

Scope: the first playable scene. It is one tactical fight on a small map: a fighter against a few of the Brief 05 kobolds. It covers drawing the grid and the creatures, a camera, mouse input for moving and using powers, the prompts the rules need answered (opportunity attacks, triggered powers, push and shift squares), a combat log, and turns for the monsters. Everything it does goes through the existing `Core` rules; the scene adds no rules of its own.

Out of scope, for later briefs: exploration and free roam, character creation, more than one hero, art, models, sound and animation, saving and loading, and menus.

## 1. Corpus files consulted

| File | Section | Used for |
|---|---|---|
| `01_core_mechanics_and_skills.md` | Informing Players (DMG pp. 26–27) | What the game must tell the player: when an enemy is bloodied, gains or loses a condition or effect, or heals; and monster abilities that change the basic rules ("gotcha" abilities) before they matter |
| `03_math_and_design_chassis.md` | Monster Roles (RC pp. 286–288); Monster Roles in Detail (DMG pp. 54–55) | How each role fights, which guides the monster turns (§3.6) |
| `07_monsters_and_traps/03_lairs_encounters_hoards_part1of4.md` | Kobold Hall Adventure (DMG pp. 210–219), Area 1. Sludge Pit | A published level 1 kobold fight and its tactics notes ("the kobolds never cluster unless they can flank") |
| `04_character_creation_and_classes/02_classes_martial/fighter.md` | Fighter class traits table and class features (PHB pp. 75–77), with the 08/2012 errata | What a level 1 fighter has: hit points 15 + Constitution score, +2 Fortitude, Combat Challenge, Combat Superiority, Fighter Weapon Talent |
| `04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md` | Creating an Adventurer; Generating Ability Scores; Filling in the Numbers (RC pp. 75–80) | How a hero's numbers are built (for the stand-in fighter, §3.5) |
| Briefs 01–05 | All | The rules the scene drives: action economy, movement and provoking, targeting, forced movement, the power resolver and trigger offers |

The corpus has no rules for cameras, controls or screen layout, so those parts of this brief are design choices rather than rules, and are listed for approval in §4.

## 2. What the rules ask of the screen

- **Turn flow (Brief 03):** initiative order, whose turn it is, and the actions left this turn (standard, move, minor, free, plus the immediate and opportunity actions that refresh each round).
- **Moving (Brief 04):** a path the player picks square by square, with its cost in squares, difficult terrain, and a warning when a step provokes an opportunity attack. Shifting, running, crawling, standing up and charging are separate choices.
- **Powers (Brief 05):** a list of the hero's powers with which are usable now (expended, wrong action left, no shield for Tide of Iron), valid targets highlighted for the chosen power, and the attack roll shown as d20 + bonus against the defense.
- **Choices the rules leave to the player:** where a push, pull or slide goes, where a shift goes, whether to take an optional step, which adjacent enemy Cleave's extra damage hits, whether to make an opportunity attack when an enemy provokes one, and whether to use a triggered power when it is offered.
- **What the player is told (DMG pp. 26–27):** when an enemy becomes bloodied, gains or loses a condition, or heals; monster abilities that change the basic rules, before they matter (the Dragonshield's mark and its shift after an adjacent enemy shifts, the Tunneler's escape from close and area attacks).

## 3. Proposed design (for approval, not yet written)

### 3.1 Look and camera
- A **3D board viewed from above at an angle**, with plain placeholder shapes: flat tiles for the floor, raised blocks for walls, colored discs or capsules for creatures (party blue, monsters red), and a small label over each with its name. Art can replace the shapes later without touching the rules.
- A camera that pans (keyboard edges or right-drag), zooms (wheel) and turns in 90° steps, and moves to the active creature at the start of each turn.

### 3.2 Engine setup
- **Universal Render Pipeline (URP).** The project currently has Unity's older built-in pipeline, which Unity marks as deprecated from 6.5 and does not recommend for new games (Unity's "Render Pipelines strategy for 2026" post).
- **The Input System package** for mouse and keyboard, in place of the older Input Manager the project has now.
- **UI Toolkit** for the on-screen panels (turn order, action bar, power list, prompts, log).
- **Scenes are generated, not hand-edited.** CLAUDE.md forbids hand-editing `.unity` files, so an editor script (a menu item, also callable in batch mode) builds `Assets/Scenes/CombatSandbox.unity` with only a camera, a light and one bootstrap object. Everything else (board, creatures, UI) is spawned at runtime from content data.

### 3.3 Keeping the logic testable
- A pure C# **combat controller** in `Core` turns player intents into rules calls: "select this power", "which squares and creatures are valid now", "preview this path" (cost, provoked attacks, legality), "confirm". It also queues the questions the rules raise (opportunity attack? use Dragonshield Tactics? where does the push go?) as pending prompts. This is unit-tested like the rest of `Core`.
- `Presentation` only draws state and forwards clicks. It answers the `IPowerChoices` prompts by asking the player or, for monsters, the monster turn logic (§3.6).

### 3.4 Controls
- Click the hero's square or its portrait to select it. Hover a square to see the path and its cost; click to set waypoints, then click again to move. Hold a key to switch to shift.
- Action bar: the powers grouped by action, with usage (at-will or encounter) and why a power is unavailable. Pick a power, then click a target (or a burst origin). Valid targets glow; out-of-range ones are greyed.
- Buttons for Stand Up, Second Wind, Total Defense, Action Point and End Turn (the rules already exist from Brief 03).
- Prompts appear as a small panel with Yes / No, or ask the player to click squares for forced movement and shifts.

### 3.5 The first fight
- **Map:** a small hand-made room, about 12 × 10 squares, with a few walls, a patch of difficult terrain and a pillar for cover. Maps are stored as JSON under `Assets/Content/maps/`. Because they are our own design rather than corpus rules, they carry a `design` note instead of a corpus citation, and the citation test skips them.
- **Monsters:** from the Brief 05 kobolds (MV versions), chosen per §4 D6.
- **The hero:** the corpus has no ready-made level 1 fighter, and character creation is a later brief. A stand-in fighter is built by the corpus rules from the Balanced standard array (RC pp. 77–78) with no race, a longsword, chainmail and a heavy shield, and its two chosen at-wills (§4 D5). Its numbers are derived and shown in the brief for checking before code.

### 3.6 Monster turns
- Rules give no monster tactics engine, only role descriptions (DMG pp. 54–55) and per-encounter tactics notes. A simple, deterministic turn routine per role, using the same rules calls a player does:
  - **Skirmisher (Quickblade):** shift with Shifty and Fleet Feet before attacking to add its per-square damage; avoid provoking.
  - **Artillery (Slinger):** stay at range, shift away if adjacent, use Special Shot while it has uses, otherwise the sling.
  - **Soldier (Dragonshield):** close to the nearest hero, mark it, use Dirty Tactics first, take Dragonshield Tactics when offered.
  - **Minion (Tunneler):** move to flank when it can, otherwise attack the nearest hero; take Narrow Escape when offered.
- A toggle lets the player control the monsters by hand instead, for testing.

### 3.7 Log and feedback
- A scrolling combat log with every roll: "Slinger attacks Fighter: 15 + 8 = 23 vs AC 18, hit", damage, conditions gained and ended, saves, and marks. It uses the existing `TurnLog` lines.
- Floating damage numbers, a bloodied tint on a creature, and condition icons over each creature.

### 3.8 Verifying it
- EditMode tests for the combat controller (selections, previews, prompts, a full scripted fight to the end).
- The scene-generator menu runs in batch mode, and a Windows build of the sandbox takes a screenshot on a command-line flag, so I can check that the scene renders without opening the editor by hand.

## 4. Gaps and decisions for the user

| # | Question | Suggestion |
|---|---|---|
| D1 | 3D board with an angled top-down camera, or a flat 2D board with sprites (the 2D Tilemap package is already installed)? | 3D with placeholder shapes. Free-roam exploration later is easier to share with a 3D world, and art can come later. |
| D2 | Switch the project to URP now? | Yes, before any scene exists, since the built-in pipeline is deprecated. |
| D3 | Input System package and UI Toolkit? | Yes to both; they are Unity's current recommended tools. |
| D4 | Generate scenes with an editor script rather than hand-editing them? (This also suggests a CLAUDE.md line: "Scenes are built by editor scripts in `Assets/Editor/`; content is spawned at runtime from data.") | Yes, and add the line. |
| D5 | The stand-in fighter: which build and at-wills? | A guardian fighter (sword and heavy shield) with Cleave and Tide of Iron, the RC's Balanced array (16, 14, 14, 11, 10, 10) placed Str 16, Con 14, Wis 14, Dex 11, Int 10, Cha 10, and no racial bonuses until character creation. That gives 29 hit points (15 + Con 14). Class features (Combat Challenge, Combat Superiority, Fighter Weapon Talent) are part of this brief as data-driven features of the stand-in. |
| D6 | One hero against which kobolds? (The level 1 budget is about 100 XP per hero. The four kobolds together are 350 XP.) | Fighter vs. 1 Quickblade + 2 Tunnelers (150 XP), with the encounter list in JSON so it is easy to change; a harder setup with the Dragonshield and the Slinger is also included. |
| D7 | How much of the monsters' numbers to show? The corpus says to tell players about bloodied, conditions and healing, and says nothing about exact hit points or defenses. | Show monster names, bloodied state, conditions and marks, but not exact HP or defenses; the hero's own numbers are all shown. A debug toggle reveals everything. |
| D8 | Monster turns: the simple role-based routine in §3.6, with a manual toggle? | Yes. It is a design choice guided by DMG pp. 54–55, not a corpus rule. |
| D9 | Opportunity attacks and triggered powers for the hero: always ask, or decide automatically? | Always ask, with a setting to auto-take opportunity attacks. |

## 5. Decisions (2026-12-13)

- **D1:** Exploration and combat share one 3D view and camera, in the style of party-based 3D RPGs: the same world, with a square grid drawn over the ground and turn-based play once combat starts. This scene builds that combat half, so the board is a 3D floor with a grid overlay that can be switched off, not a separate board view, and the camera is the free camera exploration will use later.
- **D2–D7:** as suggested (URP; Input System and UI Toolkit; generated scenes plus the CLAUDE.md line; the stand-in fighter; Quickblade and 2 Tunnelers, with a harder setup available; monsters show bloodied state and conditions, not HP or defenses).
- **D8:** role-based monster turns. The manual monster control is a test and debug toggle only; in the game, monsters are always run by the computer.
- **D9:** always ask for now. Later, a setting will let the player choose which interrupting powers and opportunity attacks they handle themselves.
