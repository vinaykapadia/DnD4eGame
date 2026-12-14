# Brief 08: Class Features and the Remaining PHB Powers

Status: **approved** (2026-12-14): the user took every suggested default in §4 (G1–G11). Step 1 (weapon-mode powers) is done.

Goal: every 1st-level PHB hero is fully playable. All eight classes' features work in combat, and the 67 powers the
engine still can't run (of 113 imported) become playable. The party (several heroes you control) is the next brief, so
ally-facing parts are built and tested with allies placed by hand (Brief 07 G5).

## 1. Corpus files consulted

| File | Sections used |
|---|---|
| `04_character_creation_and_classes/02_classes_martial/ranger.md` | "Ranger Class Features (PHB p. 104)" with the 08/2012 errata; the level 1 exploits (PHB pp. 105–107) |
| `04_character_creation_and_classes/02_classes_martial/rogue.md` | "Rogue Class Features (PHB p. 117)" with the 08/2012 errata; the level 1 exploits (PHB pp. 118–120) |
| `04_character_creation_and_classes/02_classes_martial/warlord.md` | "Warlord Class Features (PHB p. 144)"; *inspiring word*; the level 1 exploits (PHB pp. 145–147) |
| `04_character_creation_and_classes/02_classes_martial/fighter.md` | the level 1 exploits (covering attack) |
| `04_character_creation_and_classes/03_classes_arcane/warlock.md` | "Warlock Class Features (PHB pp. 130–131)" with the pact boon table and errata; the level 1 spells (PHB pp. 131–135) |
| `04_character_creation_and_classes/03_classes_arcane/wizard_part1of2.md` | "Wizard Class Features (PHB pp. 157–158)" (Arcane Implement Mastery); the level 1 spells |
| `04_character_creation_and_classes/04_classes_divine/cleric.md` | "Cleric Class Features (PHB pp. 61–62)"; *divine fortune*, *turn undead*; the level 1 prayers |
| `04_character_creation_and_classes/04_classes_divine/paladin.md` | "Paladin Class Features (PHB p. 91)"; *divine mettle*, *divine strength*, *divine challenge*, *lay on hands*; the level 1 prayers |
| `04_character_creation_and_classes/01a_races.md` | the racial powers: Dragon Breath (HOFK p. 240), Dwarven Resilience (HOFL p. 248), Fey Step (HOFL p. 254), Elven Accuracy (HOFL p. 260), Knack for Success (HOFK p. 252), Second Chance (HOFL p. 266), Heroic Effort (HOFL p. 272), Infernal Wrath (HOFK p. 270) |
| `02_combat_and_conditions.md` | §5 "Conjuration (RC p. 117)", "Zone (RC p. 121)", Sustain; §6 "Combat Advantage and Flanking", "Concealment" (Invisible); "Action Points (RC pp. 235–236)" |
| `10_runtime/01_gm_procedure.md` | §9 conventions (R1 failed-save chains, already in use) |

## 2. Rules extracted

### 2.1 Class features

- **Ranger.** *Hunter's Quarry* (errata): once per turn, minor action, designate the nearest enemy you can see. Once per
  round, when you hit your quarry, +1d6 damage at levels 1–10; with several attacks, decide which gets it after all are
  rolled; not again until the start of your next turn. Lasts until the encounter ends, the quarry is defeated or you
  pick another; one quarry at a time. *Prime Shot*: +1 to ranged attack rolls against a target no ally is nearer to.
  *Two-Blade Style* (already built) lets a one-handed weapon count as an off-hand weapon.
- **Rogue.** *First Strike*: combat advantage against creatures that haven't acted yet in the encounter. *Artful
  Dodger*: +Charisma modifier to AC against opportunity attacks. *Brutal Scoundrel*: +Strength modifier to Sneak Attack
  damage. *Rogue Weapon Talent* (errata): shuriken damage die one size larger; +1 to weapon attack rolls with daggers.
  *Sneak Attack* (errata): hitting an enemy that grants you combat advantage with a light blade, hand crossbow, shortbow
  or sling deals +2d6 (levels 1–10), once per turn, decided after the damage roll.
- **Warlock.** *Warlock's Curse* (errata): once per turn, minor action, curse the nearest enemy you can see; +1d6 when you
  hit a cursed enemy, once per turn, decided after the damage roll; lasts until the encounter ends or the enemy drops;
  several curses over an encounter; never on a creature already cursed. *Pact boons*, when a cursed enemy drops to 0 hp:
  Misty Step (fey) teleport 3 squares as a free action; Dark One's Blessing (infernal) temporary hp equal to your level;
  Fate of the Void (star) +1 to one d20 roll during your next turn, cumulative. *Prime Shot* as the ranger. *Shadow
  Walk*: if on your turn you move at least 3 squares away from where you started it, concealment until the end of your
  next turn. Pact riders on spells ("Infernal Pact: ...", "Fey Pact: ...", "Star Pact: ...").
- **Warlord.** *Combat Leader*: you and allies within 10 squares who can see and hear you, +2 power bonus to initiative.
  *Inspiring Presence*: an ally who can see you and spends an action point for an extra action regains ½ level + Cha
  hit points. *Tactical Presence*: an ally you can see who spends an action point to make an extra attack gets +½ Int
  to that attack roll. Neither stacks between warlords. Power riders in "Inspiring/Tactical Presence" lines.
- **Cleric.** *Channel Divinity*: one Channel Divinity power per encounter (*divine fortune*: +1 to your next attack roll
  or saving throw before the end of your next turn; *turn undead*: each undead creature in close burst 2). *Healer's
  Lore* (errata): +Wisdom modifier when a cleric healing power lets a creature spend a healing surge.
- **Paladin.** *Channel Divinity* (*divine mettle*: one creature in burst 10 saves with +Cha; *divine strength*: +Str to
  the damage of your next attack this turn). *Divine Challenge* (errata text): mark one creature in close burst 5; the
  mark lasts until you use the power again, or ends at the end of your turn if you neither attacked it nor end adjacent
  to it; the first time each round it attacks any of your allies without including you, it takes 3 + Cha radiant
  damage; once per turn. *Lay on Hands*: Wisdom modifier uses per day (minimum 1), once per round; you spend a surge,
  regain nothing, and the touched creature regains hp as if it spent one; you need a surge left.
- **Wizard** (Arcane Implement Mastery, needs the implement in hand). *Orb of Imposition* (errata), once per encounter,
  free action on your turn: a creature with a save-ends effect from your wizard power takes −Wis to its next save
  against it, or one of your at-will effects ending at the end of this turn ends at the end of your next turn instead.
  *Staff of Defense*: +1 AC (built), and once per encounter as an immediate interrupt, +Con to one defense against one
  attack, declared after the damage total is known. *Wand of Accuracy*: once per encounter, free action, +Dex to one
  attack roll.

### 2.2 Power mechanics still missing

- **Melee or ranged weapon powers** (ranger, rogue): the user picks melee (Strength) or ranged (Dexterity) at use; the
  weapon follows the choice. Ranger requirement: two melee weapons or a ranged weapon.
- **Two attacks** (twin strike, two-fanged strike, jaws of the wolf): melee uses main and off-hand weapon; ranged two
  attacks with the ranged weapon; "if both attacks hit"; "half damage per attack" on a miss.
- **Split the tree**: two attack rolls, the higher applies to both targets, two creatures within 3 squares of each other.
- **Move or shift before or after the attack** (deft strike, nimble strike, evasive strike); **attack bonus per adjacent
  enemy** (valiant strike); **swap places with a willing adjacent ally** (king's castle).
- **Granted or delayed attacks by allies** (commander's strike, hammer and anvil, furious smash's ally bonus); **ally
  moves** (covering attack, wolf pack tactics, leaf on the wind, white raven onslaught).
- **Event riders**: riposte strike (interrupt if the target attacks you), hellish rebuke (first time you take damage),
  dire radiance (first time the target moves closer), viper's strike (target shifts: an ally's opportunity attack), on
  pain of death (damage after it attacks), avenging flame (no save if it attacked), armor of agathys (enemies starting
  their turn adjacent), hit and run (no opportunity attack for leaving), pin the foe.
- **Other riders**: invisibility to one creature (eyebite), cause fear's flee movement, vulnerability to your attacks
  (cascade of light), +5 to your healing powers (beacon of hope), an ally's choice (sacred flame), allies in the blast
  (divine glow), marking enemies adjacent to you (piercing smite), a granted minor-action slide (curse of the dark dream).
- **Zones and conjurations**: cloud of daggers, icy terrain, freezing cloud, flaming sphere, guardian of faith; moved,
  sustained or dismissed with granted actions.
- **Racial powers**: dragon breath's damage type choice, dwarven resilience (second wind as a minor action), fey step
  (teleport 5), elven accuracy and second chance (rerolls), heroic effort (+4 after a miss or failed save), infernal
  wrath (free action when hit), knack for success (choose one of four).

## 3. Plan

1. Weapon-mode powers (§2.2 first four bullets) and the importer lines for them.
2. Class features (§2.1), with the minor-action designations, pact boons, Channel Divinity and the rider lines.
3. Event riders, ally attacks and moves, the other riders.
4. Racial powers and triggered rerolls.
5. Zones and conjurations.

Each step: engine, importer, tests, re-import, build, commit. The computer-run heroes (autoplay) learn to use the new
minor actions (quarry, curse, divine challenge).

## 4. Gaps and defaults (approved as suggested, 2026-12-14)

- **G1. "Decide after the roll" extras.** Sneak Attack, Warlock's Curse and Hunter's Quarry let you choose which hit gets
  the extra damage. Suggested: the game applies it to the first hit that qualifies each turn, since the extra dice are
  the same on every hit. (Alternative: ask after every qualifying hit.)
- **G2. When rerolls and bonuses are offered.** "Dislike the result" (elven accuracy), heroic effort, Staff of Defense's
  interrupt and the wand's bonus have no fixed moment. Suggested: the game offers each one only when it could change the
  result (a miss that could still hit, a hit on you that the bonus could turn into a miss, a failed save the +4 could
  pass). Second chance is offered whenever you're hit.
- **G3. Skill checks in combat.** Knack for success's "+4 to the next skill check" and Fate of the Void's "any d20 roll"
  include skill checks, which fights don't use yet. Suggested: leave knack's skill option out for now; Fate of the Void
  applies to your next attack roll or saving throw during your next turn.
- **G4. Shadow Walk distance.** Suggested: the straight grid distance from the square where you started your turn to
  where you are after a move, not the number of squares walked.
- **G5. Dire radiance, "moves closer to you".** Suggested: the first move of any kind during the target's next turn that
  ends nearer to you than it started (its own moves or being pulled or pushed).
- **G6. On pain of death, "after making any attacks on its turn".** Suggested: at the end of each of the target's turns in
  which it made at least one attack, once per round.
- **G7. Cause fear's flee.** The corpus doesn't define "moves away" for a creature's own move. Suggested: every square
  of its path is farther from you than the one before (as in a push); the game picks the path that ends farthest, and
  avoids unsafe squares and difficult terrain where it can; it provokes opportunity attacks.
- **G8. Choices made by allies.** Sacred flame lets "one ally" choose temporary hp or a save; the commanding powers let
  an ally attack or move. Suggested: the ally's controller decides; for now that's always the player.
- **G9. Lay on hands per day.** With each fight a fresh day (Brief 07 G3), suggested: Wisdom modifier uses per fight.
- **G10. Turn undead.** None of the current monsters are undead, so it can be used but will hit nothing until undead
  monsters are added. Suggested: build and test it anyway, with an undead test creature.
- **G11. Weapons in hand.** Heroes don't carry their ranged weapon into fights yet. The rules: drawing or sheathing a
  weapon is a minor action each (drawing needs a free hand); dropping a held item is free and leaves it in your square;
  picking it up is a minor action (02 "Manipulating Objects (RC pp. 244–246)"). Suggested: track what each hero holds
  and follow those rules; a hero starts each fight holding the weapons picked in the gear step (default: the melee
  weapons). Alternative: one minor action swaps between the melee weapons and the ranged weapon.

### 4.1 Built for G11, and a new gap

Weapons in hand are built (`Core/Combat/Hands.cs`, `HandsTests`): draw and sheathe (minor), drop (free, lands in your
space), pick up (minor, in reach or your space, not from an enemy's space unless it is helpless), load a crossbow (minor,
before each power that shoots it), and the load rule that any load weapon needs two hands to load, so a sling needs the
other hand empty (01_mundane_equipment.md weapon properties). A ranged weapon held in melee is an improvised melee
weapon (1d4 one-handed, 1d8 two-handed); with empty hands it is an unarmed attack; a ranged basic attack with a heavy
thrown weapon uses Strength. Readings the corpus leaves open, taken as plain defaults:
- A shield fills the off hand (the gear step's existing rule "a shield needs a free hand").
- With a weapon only in the off hand, that weapon becomes the main weapon.
- A versatile weapon held in both hands frees a hand whenever one is needed.
- Players choose in the gear step whether a hero starts holding its melee weapons or its ranged weapon (a hero with no
  melee weapon starts with the ranged one). The example ranger (an archer) starts with its bow.
- **G12. Where a thrown weapon lands.** The corpus says magic thrown weapons return (or land in your space if not caught)
  but not where a mundane thrown weapon ends up. Default used: in the first target's square, to be picked up later.

### 4.2 Defaults taken while building step 2 (2026-12-14)

- **G13. A granted saving throw** (divine mettle, later knack for success): the rules let the creature choose which
  effect it saves against (02 §7 "Saving Throws"). The game picks the most hampering save-ends effect (stunned,
  dominated, unconscious first; then dazed, restrained, immobilized, blinded, weakened; then the rest; ongoing damage
  by amount).
- **Implements in hand.** Arcane Implement Mastery needs the matching implement; for now the hero's chosen implement
  counts as wielded (implements don't take a hand yet).
- **Orb of imposition** is offered when a wizard power puts a save-ends effect on an enemy (the saving-throw option).
  The extended-duration option isn't offered yet.
- **Divine challenge** damage happens after the marked creature's attack power resolves.
- **Ally attacks** (commander's strike, hammer and anvil): the ally must be able to act and have the target in reach of
  its melee basic attack; the attack is reported after the power. Effects that end "after the ally's next attack against
  the target" (furious smash) end once that attack's damage is dealt.
- **Swapping places** (leaf on the wind, and switching places with an ally): the two creatures' spaces must be the same
  size, so a Small and a Medium creature can swap.
- **Sacred flame:** the ally is asked only when it has a save-ends effect to save against; otherwise it takes the
  temporary hit points.

### 4.3 Defaults taken while building step 3 (2026-12-14)

- **Event riders.** Damage from hellish rebuke, dire radiance, on pain of death and armor of agathys isn't attack damage
  (a weakened warlock still deals it in full). Riposte strike's riposte is offered when the target makes an attack power
  that includes the rogue. Viper's strike's opportunity attack comes from an ally the warlord picks.
- **Eyebite.** "Invisible to the target": the target has total concealment (-5) against the warlock with melee and ranged
  attacks, grants it combat advantage, and gets no opportunity attacks from it. The warlock isn't hidden, so the target
  still knows its square.
- **Cascade of light.** "Vulnerability 5 to all your attacks" isn't a damage type, so it adds to any vulnerability the
  target has to the attack's damage type.
- **Beacon of hope.** Healer's Lore adds to the 5 hit points it restores; its +5 to later healing powers starts after
  that, so it doesn't boost its own healing.
- **Cause fear (G7).** The path keeps out of difficult terrain if it can, then ends as far away as it can, then provokes
  the fewest opportunity attacks. An opportunity attack that stops movement (Combat Superiority) ends the flight.
- **Curse of the dark dream.** The slide is a "Dark dream slide" button (minor action), usable once in each of the
  warlock's turns from its next turn while the effect lasts. The computer uses it to slide a dreaming enemy that's
  next to its warlock.

### 4.4 Defaults taken while building step 4 (2026-12-14)

- **Dwarven resilience** is the hero's second wind taken as a minor action, so it uses up the second wind (and can't be
  used once the second wind is spent).
- **Knack for success** offers its three combat options (G3 leaves out the skill check). The player picks; the computer
  picks the saving throw when an ally has a save-ends effect, otherwise the attack bonus.
- **Rerolls (G2).** After a miss, heroic effort is offered first when +4 would hit, then elven accuracy (any miss). Second
  chance is offered on every hit while the halfling has its immediate action. Heroic effort is also offered after a failed
  saving throw against an effect when +4 would pass it; death saving throws don't offer it yet.
- **Infernal wrath** is a free action offered when an enemy within 10 squares hits the tiefling; it deals its damage with
  no attack roll. **Fox's cunning** is offered after any melee attack against the ranger (hit or miss): an optional
  1-square shift, then a melee basic attack if the enemy is in reach, otherwise a ranged basic attack.
- The computer uses dwarven resilience when bloodied, and fey step to get out of melee when bloodied or when it's a
  controller or artillery.

### 4.5 Defaults taken while building step 5 (2026-12-14)

Zones and conjurations follow 02 §5 "Conjuration (RC p. 117)" and "Zone (RC p. 121)" and §8 "Durations" (Sustain). Readings
the corpus leaves open, taken as plain defaults:
- **Conjurations don't block.** The rules say a conjuration occupies no squares; the flaming sphere and guardian say they
  occupy a square. The game shows them on that square, never lets a creature be blocked by them, and won't put or move
  one into a creature's space or onto another conjuration.
- **The flaming sphere appears next to its target.** The player picks the square (within 10 squares of the wizard, in
  line of effect, next to the target); the computer picks the square next to the most enemies and fewest allies. Using
  the power provokes like any ranged power; the sphere's later attacks (a standard action each) don't.
- **"Enters the zone"** counts any way in: walking, shifting, being pushed, pulled or slid, or teleporting, and walking
  through it without stopping. Damage happens after the move.
- **Moving a conjuration** goes square by square up to its distance (diagonals allowed), around blocking terrain but
  past creatures. The guardian moves at most once between the start of one of the cleric's turns and the next.
- **"Until the end of your next turn"** zones made on your own turn last through your next turn; the sphere ends at the
  end of any of your turns (after the one it appeared in) in which you didn't sustain it.
- The computer sustains its sphere, attacks with it when an enemy is next to it, moves it or the guardian toward more
  enemies after attacking, and conjures the guardian next to an enemy. It now also uses blasts and bursts that catch two
  or more enemies and no allies.
