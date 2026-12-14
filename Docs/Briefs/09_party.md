# Brief 09: The Party

Status: **approved** (2026-12-14): the user took every suggested default in §4 (P1–P8).

Goal: you pick several heroes and control all of them in one fight against a group of monsters sized for that party.
Everything the heroes do for each other (flanking, healing word, inspiring word, commander's strike, auras, ally
moves) already works in the rules engine and is tested with allies placed by hand (Brief 07 G5, Brief 08). This brief
covers choosing the party, encounters built for it, whose turn it is, and helping a dying ally.

## 1. Corpus files consulted

| File | Sections used |
|---|---|
| `03_math_and_design_chassis.md` | §1 "Building a Combat Encounter (RC pp. 285–288)", "Encounter Level (DMG p. 56–57)", "Target XP Reward (DMG p. 57)", "Spending Your XP Budget (DMG p. 57)", "Group Size (DMG p. 31)", "Encounters for Small Groups (DMG2 p. 51)", "Allies as Extra Characters (DMG p. 116)" |
| `01_core_mechanics_and_skills.md` | §"Heal (Wisdom) (RC pp. 145–146)", First aid |
| `02_combat_and_conditions.md` | §9 Delay and Ready (already built in `Encounter`), dying and death saves (already built) |
| Brief 03 | D1 (house rule: consecutive allies choose their order), D2 |

## 2. Rules extracted

- **Party size.** The rules assume four to six player characters. With fewer, the baseline is one monster of the
  party's level per character; with two, a striker plus a leader works best; with one, a defender or leader.
- **Encounter budget.** XP budget = number of characters × XP per character at the encounter level (level 1: 100,
  level 2: 125, level 3: 150, level 4: 175, level 5: 200). Easy = party level −1 or −2, standard = party level or +1,
  hard = party level +2 to +4. Spend it on monsters within 3 levels of the encounter level; four heroic-tier minions
  count as one standard monster. An ally who fights earns a share and counts as a character.
- **Small groups.** Use more, weaker monsters rather than fewer strong ones; if using minions, at least 4 at heroic tier.
- **Turn order.** Already built: one initiative per hero, ties by Dexterity score then roll-off (D1). Heroes who sit
  next to each other in the order may take their turns in any order they like (D1). Delay and Ready are in the rules
  engine but have no button yet.
- **First aid (Heal, Wisdom).** A standard action on an adjacent creature: DC 10 lets it use its second wind without
  an action (no defense bonus); DC 15 grants a saving throw now, or +2 to a save at the end of its next turn; DC 15
  stabilizes a dying creature, which stops making death saves until it takes damage (hit points unchanged).

## 3. What gets built

1. **Choosing the party.** The hero screen lets you tick up to five heroes (saved or example) instead of one, with
   the order you tick them as their starting order on the map. The last party is remembered in your save data.
   The screen shows the fight's difficulty for that party from the budget table (easy, standard, hard, or "too hard").
2. **Encounters for a party.** A bigger map (about 16 × 12 squares, room for five heroes and eight monsters) and
   three kobold fights built from the budget for four heroes: easy (under the level 1 budget, about 300 XP, since the table has no level 0), standard (level 1–2,
   about 400–500 XP) and hard (level 3, about 600 XP). Each lists five hero start squares. The existing one-hero
   fights stay.
3. **Your turn, whichever hero.** The HUD follows the hero whose turn it is: the camera pans to it, its name and hit
   points head the action bar, and the turn order panel shows every hero's hit points and conditions. When two or
   more heroes are next in the order together, buttons let you pick which acts first (D1). A **Delay** button is added.
4. **Helping the dying.** A **First aid** button on an adjacent ally (standard action, Heal check), and the computer
   uses it too.
5. **Computer-run heroes (optional per hero).** A toggle on each hero in the turn order panel hands that hero to the
   computer's tactics, as autoplay already does for the whole party.
6. Tests for the budget math, party building and placement, consecutive turns, delay and first aid; autoplay runs
   with a four-hero party.

## 4. Questions and suggested defaults

| # | Question | Suggestion |
|---|---|---|
| P1 | How many heroes can a party have? | 1 to 5. The rules assume 4 to 6; 5 keeps the board readable and matches the printed encounter levels. |
| P2 | Encounters: write fixed fights for a four-hero party and show the difficulty for other sizes, or scale monster counts automatically? | Fixed fights, with the difficulty shown from the budget table. Scaling automatically would be our own rule, not the corpus's. |
| P3 | Monsters: only the four kobolds we have, or add more level 1–3 MM3 monsters now? | Kobolds only for now; a second monster family can come with exploration. |
| P4 | Consecutive heroes: should the game ask who goes next, or just offer "act with someone else first" buttons? | Buttons, no extra prompt: the hero first in the order is selected, and you can switch to any other hero who is next in line. |
| P5 | Ready an action needs a trigger the player describes ("when an enemy comes next to me"). Build it now? | Delay now; Ready later, with a short list of triggers to pick from. |
| P6 | First aid is a skill check in combat (Brief 08 G3 said "no skill checks in combat yet"). Add it now? | Yes, only first aid, since a party makes it matter. Other skills in combat stay for later. |
| P7 | Should you be able to hand a hero to the computer during a fight? | Yes, a per-hero toggle, off by default. |
| P8 | Where do heroes start? | On the encounter's start squares in the order you picked them. Placing them yourself waits for exploration. |

## 5. Defaults taken while building (2026-12-14)

- **Who goes first (P4).** Replaced by §6.
- **Delay.** A hero delays from the action bar before doing anything else. After each later turn, a yes/no prompt asks
  whether the delaying hero acts now. The computer never delays.
- **First aid.** Only allies, not yourself, and only when it would do something. "Grant a saving throw" offers both
  forms: a saving throw now, or +2 to the next one; either goes against the most hampering save-ends effect (as for
  powers, Brief 08 G13). Second wind from first aid works on a dying ally and heals it from 0. Monsters don't give
  first aid. The computer uses it on an adjacent dying ally (second wind if it has one, otherwise stabilize) before
  attacking.
- **Computer-run heroes (P7).** Each hero's row in the turn order has a You/Computer switch. Handing the hero whose turn
  it is to the computer lets the computer finish that turn.
- **Difficulty.** The hero screen shows each fight's XP, its level for the chosen party size and whether it is easy,
  standard, hard or harder than hard; party level is the average of the heroes' levels. The last party is remembered.

## 6. Split turns for heroes next in line (user's house rule, 2026-12-14)

The user asked for no "who goes first" prompt: the first hero in line is ready to act, clicking another hero's name in
the turn order switches to that hero, and heroes next in line can split their turns (A moves and takes a minor action,
B moves and takes a standard action, A takes its standard action, B its minor action). This extends Brief 03 D1; the
corpus has no rule for it, so these readings keep every hero's turn intact:
- **Each hero still has one turn.** Its start (ongoing damage, regeneration, recharges, zones that hurt at the start of
  a turn) happens the first time the hero acts: for the first hero in line, as soon as the group comes up. Its end
  (saving throws, effects that end, sustaining, guardian attacks, the death saving throw) happens only when you press
  End turn for that hero. Switching away pauses the turn; nothing starts or ends.
- **Actions carry over.** A paused hero keeps the actions it has left. So does everything used "this turn": once-per-turn
  powers and features (Sneak Attack, Hunter's Quarry, the warlock's curse), and each enemy's one opportunity action per
  turn, which counts per hero's turn, so an enemy that made an opportunity attack during A's turn can't make another
  when A picks its turn up again.
- **Who can be switched to:** only allies right after the acting hero in the order who haven't ended their turns this
  round. Monsters and computer-run heroes play their turns straight through. A hero can still delay if it hasn't taken
  an action; a delaying hero steps back in only after a turn ends, not at a pause.
