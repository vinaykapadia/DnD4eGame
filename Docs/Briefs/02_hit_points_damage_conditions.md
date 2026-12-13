# Rules Brief 02: Hit Points, Damage, and Conditions

Status: **approved 2026-12-13**. The user accepted all seven proposed readings; they are recorded in §4 as decisions D1–D7.

Scope: a creature's hit point pool (current, maximum, temporary, bloodied, healing surges), turning an attack's damage into hit point loss (types, resistance, vulnerability, immunity, halving, minions), ongoing damage and regeneration, healing, dying and death, conditions, effect durations, and saving throws.

Out of scope, for later briefs: rolling initiative and the turn and action structure (this brief only supplies the start-of-turn and end-of-turn steps), movement and forced movement, flanking and cover geometry, marks' punishments, grab and escape, how each class computes maximum hit points and surges per day (character creation), and rests outside combat.

## 1. Corpus files consulted

| File | Section | Used for |
|---|---|---|
| `00_SYSTEM_INDEX.md` | §1, §2 Precedence, §4 Section map | Routing; RC wins over PHB; errata and glossary precedence |
| `02_combat_and_conditions.md` | §7 Damage (RC pp. 222–226) | Damage bonuses, types, extra damage, ongoing damage, resistance, vulnerability, immunity, half damage, insubstantial |
| `02_combat_and_conditions.md` | §7 Durations (RC pp. 226–227) | Duration kinds, sustain, overlapping effects |
| `02_combat_and_conditions.md` | §7 Saving Throws (RC pp. 227–228) | Saves |
| `02_combat_and_conditions.md` | §8 Conditions (RC pp. 229–235) | The condition list and each condition's effects |
| `02_combat_and_conditions.md` | §11 Hit Points and Healing; Dying and Death (RC pp. 256–261) | HP, bloodied, surges, temporary HP, regeneration, dying, death saves, death |
| `01_core_mechanics_and_skills.md` | §3 Heal (RC pp. 145–146) | Stabilizing the dying (DC 15) |
| `01_core_mechanics_and_skills.md` | §8 Dungeon Master's Screen Updates (RU12 p. 49) | Healing a dying character with no surges left; prone and surprised wording |
| `02b_glossary_and_keywords.md` | Part A: bloodied, damage roll, damage type, extra damage, half damage, healing surge, immune, immunity, insubstantial, minion, ongoing damage, regeneration, resist, resistance, saving throw, temporary hit points, vulnerability, vulnerable | Cross-checks and the 0-damage floor |
| `10_runtime/01_gm_procedure.md` | Each Turn (start-of-turn and end-of-turn steps); Resolving an Attack step 5; Hit Points, Dying and Death; §9 conventions R1, R2 | Order of steps; failed-save chains; order of simultaneous events |

## 2. Rules extracted

### 2.1 Hit points
- Current hit points can't exceed maximum. (`02` §11, RC pp. 256–260)
- **Bloodied** at one-half maximum hit points or fewer; bloodied value is one-half maximum, rounded down. (`02` §11; `02b` "Bloodied", PHB p. 293; rounding per Brief 01 §2.3)
- A creature killed outright from unbloodied never becomes bloodied; a 1-hp minion is bloodied only if knocked unconscious. (`02` §11)
- **Healing surge value:** one-quarter maximum hit points, rounded down. Surges per day come from class and Constitution modifier. Spending a surge restores the surge value. Healing "as if you had spent a healing surge" costs no surge. (`02` §11; `02b` "Healing surge")
- Monsters and DM characters have 1 surge (heroic), 2 (paragon), 3 (epic), though they rarely can use them. (`02` §11)
- **Temporary hit points:** a separate pool, lost first; they don't count toward current or maximum hit points or bloodied; they don't add together (keep the higher value); they last until used up or until a short or extended rest. (`02` §11; `02b`)
- **Regeneration:** regain the amount at the start of your turn only if you have at least 1 hit point; only the largest regeneration applies. (`02` §11; `02b`)

### 2.2 Damage
(`02` §7 Damage, RC pp. 222–226, unless noted)
- A damage bonus applies once per damage roll, not per die, including every roll of a multiattack power. (`02b` "damage roll", RC p. 310)
- `[W]` is the weapon's damage die: 2[W] with a d4 is 2d4; with 2d6 it is 4d6.
- Damage types: acid, cold, fire, force, lightning, necrotic, poison, psychic, radiant, thunder. A power without a stated type deals untyped damage. (`02b` "damage type", RC p. 310)
- **Extra damage** adds to the other damage and shares its types unless noted; it needs damage to be dealt (not necessarily a hit).
- **Resistance (resist X type):** reduce that damage by X, minimum 0. Same-type resistances don't add; use the highest; resist all doesn't add to a specific resistance. Against combined types, you need resistance to **every** type, and only the **lowest** applies.
- **Vulnerability (vulnerable X type):** take X extra damage; applies even when the type is combined with others. Same-type vulnerabilities don't add; use the highest.
- Resistance and vulnerability to the same type: subtract the smaller from the larger.
- **Immunity:** immune to a damage type, take none of it; immune to charm, fear, illusion, poison or sleep, unaffected by the nondamaging effects of powers with that keyword; immune to a condition or effect, unaffected by it. Other parts of the power still apply. (`02` §7; `02b` "immune", PHB3 p. 221)
- **Half damage** (misses, weakened, and so on): apply all modifiers including resistance and vulnerability first, then halve, rounding down.
- **Insubstantial:** half damage from attacks and from ongoing damage.
- **Weakened:** attacks deal half damage; not ongoing damage or damage not generated by an attack roll. (`02` §8)
- **Floor:** "An attack can't do less than 0 damage." (`02b` "resistance", HOFL)
- **Minion:** destroyed by any damage; takes no damage from a miss. (`02b` "minion", RC p. 313)
- Close and area attacks roll damage once for all targets. Temporary hit points are lost first. (`10_runtime/01`, Resolving an Attack step 5)
- **Critical hit:** maximum damage; dice granted only on a critical hit are rolled. (Brief 01 §2.7, §4 D1)

### 2.3 Ongoing damage
- Taken at the start of each of your turns, not when applied; lasts until a successful save unless noted. (`02` §7)
- Different types (untyped counts as a type) all apply, each with its own save. Same type: only the highest applies. (`02` §7)
- Resistance and vulnerability apply to ongoing damage. (`02b` "resist", "vulnerable", PHB3)

### 2.4 Healing
- Healing can't raise current hit points above maximum. (`02` §11)
- **Healing the dying:** any healing first counts you as at 0 hit points, then adds the healing, so you reach at least 1. If the healing needs a surge and you have none, you are restored to 1 hit point. Above 0 you are conscious and no longer dying, but still prone. (`02` §11; `01` §8, RU12 p. 49)

### 2.5 Dying and death
(`02` §11, RC pp. 260–261)
- An adventurer at 0 hit points or fewer is unconscious and **dying**; further damage lowers hit points further. Monsters and DM characters usually die at 0.
- **Death saving throw** at the end of your turn (a normal save): 9 or lower is a failure, and the third failure before a short or extended rest means death; 10–19 no change; 20 or higher, you may spend a healing surge: count as 0 hit points, regain the surge value, conscious but still prone.
- **Death:** damage that takes you to a negative hit point total equal to your bloodied value kills you.
- **Stabilize** (Heal, DC 15, standard action, adjacent): the subject stops making death saves until it takes damage; hit points don't change. (`01` §3 Heal)
- A stabilized character who gets no healing regains hit points after an extended rest.
- **Knocking out:** an adventurer who drops a monster or DM character to 0 may knock it unconscious instead. Healing wakes it; without healing it regains 1 hit point and wakes after a short rest.

### 2.6 Conditions
(`02` §8, RC pp. 229–235; RU12 p. 49 updates applied)
- Conditions have no degrees: applying one twice adds nothing. Some include others (dying includes unconscious; unconscious includes helpless; petrified includes unconscious; grabbed includes immobilized).
- The list: blinded, dazed, deafened, dominated, dying, grabbed, helpless, immobilized, marked, petrified, prone, removed from play, restrained, slowed, stunned, surprised, unconscious, weakened. Effects of each are tabulated in `02` §8 lines 905–924.
- Numeric effects this brief will implement directly:

| Condition | Numeric effect |
|---|---|
| Blinded, dazed, dominated, helpless, restrained, stunned, surprised, unconscious | Grants combat advantage (+2 to attackers, Brief 01 §2.6) |
| Prone | Grants combat advantage to melee attackers; +2 to all defenses against ranged attacks from nonadjacent attackers; −2 to its own attack rolls |
| Restrained | −2 to its own attack rolls |
| Marked | −2 to attack rolls for attacks that don't include the marker; one mark at a time (new replaces old); ends if the marker dies or falls unconscious |
| Unconscious | −5 to all defenses |
| Petrified | Resist 20 to all damage |
| Weakened | Its attacks deal half damage |
| Blinded, deafened | −10 Perception |

- Action and movement restrictions (dazed, dominated, stunned, immobilized, slowed, and so on) will be stored on the creature and exposed as queries; enforcing them belongs to the turn and grid briefs.

### 2.7 Durations
(`02` §7, RC pp. 226–227)
- Kinds: until the start of a creature's next turn; until the end of a creature's next turn; until the end of the encounter (or after 5 minutes, whichever comes first); save ends; sustain (minor, move or standard).
- **Sustain:** can't be sustained on the turn it is created; it lasts to the end of your next turn, and from then on you take the stated action to extend it to the end of your next turn. Once per round, for at most 5 minutes.
- **Identical effects with different end times:** only the one with the most time left matters. Save-ends effects are tracked separately from timed ones.
- "Until the start/end of X's next turn" ends on **X's** turn, whoever X is, not the target's. (`10_runtime/01`, Each Turn steps 1b and 3c)

### 2.8 Saving throws
(`02` §7, RC pp. 227–228; `10_runtime/01` Each Turn step 3a)
- d20 with no level or ability modifier, only bonuses and penalties specific to saves; **10 or higher saves**.
- Made at the end of your turn against each effect a save can end, in any order; some rules call for immediate saves.
- "Save ends both/all" is one effect with one save. A granted single save: you choose the effect. Identical save-ends effects don't stack; non-identical ones are saved against separately, even if they share a condition.
- No exception for unconscious, dying or dominated creatures.
- Aftereffects start when the target saves against the initial effect. (`02b` "Aftereffect")
- **Failed-save chains (corpus convention R1):** the power's effect is one effect with one save; on each failed save at the end of the target's turn, apply the next "Failed Saving Throw" line; its conditions replace the earlier ones unless it says "also" or similar; its ongoing damage replaces ongoing damage of that type. (`10_runtime/01` §9 R1)

### 2.9 Order within a turn (from the runtime procedure)
- **Start of turn:** end effects that last until the start of this creature's turn; ongoing damage, each type separately; then regeneration if at 1 hit point or more. (`10_runtime/01`, Each Turn step 1b–1c)
- **End of turn:** saving throws; then the death saving throw if dying; then end effects that last until the end of this creature's turn, and unsustained effects. (step 3a–3c)
- **Within one attack:** damage, then triggers on damage or a hit-point threshold, then the hit's other effects. (§9 R2)

## 3. Proposed code shape (for approval, not yet written)

Pure C# in `Assets/Scripts/Core/Rules/` and `Assets/Scripts/Core/Combat/`, with NUnit tests:
- `HitPoints`: maximum, current, temporary, surges remaining, death-save failures, stabilized; derived bloodied, surge value, dying, dead. Methods to take damage, heal, spend a surge, gain temporary hit points.
- `DamagePacket`: an amount plus its set of damage types (empty means untyped), with flags for "from an attack", "from a miss", "is ongoing".
- `DamageResolver`: applies immunity, resistance, vulnerability, halving (weakened, insubstantial, miss effects), the 0 floor, then temporary hit points, then hit points; returns a breakdown for the combat log.
- `Condition` enum plus `ConditionSet` that expands implied conditions (dying → unconscious → helpless, and so on) and answers queries such as "grants combat advantage", "defense modifier vs this attack", "attack roll modifier".
- `Effect`: source, conditions, ongoing damage, modifiers, duration kind and the creature whose turn ends it, save-ends state, failed-save chain, aftereffect.
- `TurnBoundaryProcessor`: the start-of-turn and end-of-turn steps of §2.9 (ongoing damage, regeneration, saves, death saves, expiring effects), with the random source from Brief 01.

## 4. Decisions on gaps and ambiguities (approved by the user, 2026-12-13)

These are project rulings where the corpus is silent or unclear. Code that relies on one cites it as `Brief 02 §4 D<n>`.

- **D1. Minimum damage.** Damage from any source, after all modifiers, is never below 0 (glossary "resistance", HOFL: "An attack can't do less than 0 damage"). There is no minimum of 1. Damage reduced to 0 counts as no damage dealt, so extra damage that needs damage to be dealt doesn't apply.
- **D2. Two halvings.** Each halving rule (weakened, insubstantial, half damage on a miss) applies separately, rounding down each time.
- **D3. Immunity vs combined types.** Combined-type damage is negated only if the creature is immune to every type in it; otherwise immunity doesn't reduce it.
- **D4. Vulnerability vs combined types.** Each type present adds its own highest vulnerability. Resistance is then subtracted as one number: the lowest across all the types, or 0 if any type is unresisted.
- **D5. Death save of 20 with no surges.** The character is restored to 1 hit point, conscious but still prone (by analogy with RU12 p. 49, healing the dying).
- **D6. Monsters at 0 hit points.** Monsters and DM characters die at 0 by default. The adventurer's knock-out choice is exposed for the presentation layer to offer. Monsters don't make death saves.
- **D7. Out-of-combat time.** "End of encounter" effects end when the encounter ends. The 5-minute limits (end of encounter, sustain) come with the exploration brief.
