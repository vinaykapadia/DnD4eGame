# Rules Brief 01: Dice and Attack Rolls

Status: **approved 2026-12-13**. The user accepted all four proposed readings; they are recorded in §4 as decisions.

Scope: rolling dice, the d20 check, ability modifiers, bonus and penalty stacking, defenses and the attack modifier as numbers, and resolving one attack roll into miss / hit / critical hit. Damage, conditions, cover geometry, combat advantage sources and turn structure get their own briefs later; this one only takes their modifiers as inputs.

## 1. Corpus files consulted

| File | Section | Used for |
|---|---|---|
| `00_SYSTEM_INDEX.md` | §1 What to Load, §2 Precedence, §3 Markers, §4 Section map | Routing, RC-wins precedence, marker meanings |
| `01_core_mechanics_and_skills.md` | §1 Making Checks (RC pp. 22–26) | The d20 check, modifier sources, opposed checks |
| `01_core_mechanics_and_skills.md` | §1 Bonuses and Penalties (RC pp. 27–28) | Bonus types and stacking |
| `01_core_mechanics_and_skills.md` | §1 Core Principles (RC p. 29) | Specific beats general; always round down |
| `01_core_mechanics_and_skills.md` | §1 Dice Notation (PHB p. 8) | Die sizes, `XdY + Z`, percentile roll |
| `01_core_mechanics_and_skills.md` | §2 Ability Scores (RC pp. 62–65) | Ability modifier formula |
| `01_core_mechanics_and_skills.md` | §3 Opposed Checks, Taking 10, Passive Checks (RC pp. 127–128) | Opposed check ties |
| `02_combat_and_conditions.md` | §6 Making Attacks (RC pp. 214–217) | Attack procedure, natural 20 / natural 1, critical hit |
| `02_combat_and_conditions.md` | §6 Attack Roll Modifiers (RC pp. 217–221) | Standard situational modifiers |
| `02_combat_and_conditions.md` | §4 Terrain Features (Blood rock row) | Example of an expanded critical range |
| `02b_glossary_and_keywords.md` | Part A: attack roll, automatic hit, critical hit, defenses, basic attack, high crit | Cross-check of the RC rules |
| `04_character_creation_and_classes/00_creation_powers_hybrid_multiclass.md` | Filling in the Numbers (RC pp. 79–80) | Defense and base attack modifier formulas |
| `06_equipment_and_magic_items/01_mundane_equipment.md` | Weapon properties (High Crit), weapon table (Prof.) | Proficiency bonus, extra critical dice |
| `10_runtime/01_gm_procedure.md` | §3 Dice; Resolving an Attack | Order of resolution; no-fudging convention |
| `03_math_and_design_chassis.md` | §8 Optional house rules (DMG p. 189, Fumble) | Confirms fumbles are off by default |

## 2. Rules extracted

### 2.1 Dice
- Dice are written `d4, d6, d8, d10, d12, d20`; `XdY + Z` means roll X dice with Y sides and add Z. (`01` §1 Dice Notation, PHB p. 8)
- **Percentile:** a d10 for tens and a d10 for ones gives 1–100; two 10s is 100, otherwise a 10 on the tens die counts as 0. (same)
- The corpus also uses `1d2`, `1d3` and `NdX × M` forms in treasure tables (`03` §2, e.g. lines 683–690).
- Results are never changed after rolling: the GM rolls with a fair random source and does not fudge. (`10_runtime/01` §3 Rolling Dice; corpus convention over DMG p. 15)

### 2.2 The d20 check
1. Roll a d20. 2. Add all relevant modifiers. 3. Compare with the target number; **equal or higher succeeds**. (`01` §1 Making Checks, RC pp. 22–26)
- Modifier sources: one-half level (rounded down; already in monster stat blocks), ability modifier, persistent modifiers, temporary modifiers. (same)
- **Opposed check:** higher result wins; tie goes to the higher modifier; if still tied, reroll. (`01` §3, RC pp. 127–128)
- A natural 20 or natural 1 on a skill check, ability check or saving throw has **no special effect** unless a rule says so. (`10_runtime/01` §3; `02` §7 Saving Throws)

### 2.3 Rounding and ability modifiers
- **Always round down**, even for ½ or more, unless told otherwise. (`01` §1 Core Principles, RC p. 29)
- Ability modifier = (score − 10) ÷ 2, rounded down; the pattern continues past the printed table. (`01` §2 Ability Scores, RC pp. 62–65)
- Implementation note: "round down" is floor, so a score of 9 gives −1 and 7 gives −2. C# integer division truncates toward zero, so the code must use floor division.

### 2.4 Bonuses and penalties
- Typed bonuses (armor, enhancement, feat, item, power, proficiency, racial, shield) **don't stack with the same type**; only the highest applies. (`01` §1 Bonuses and Penalties, RC pp. 27–28)
- **Untyped bonuses stack**, except two from the same named game element (only the highest applies). (same)
- **Penalties have no type and add together**, except penalties from the same named game element (only the worst applies). Bonuses and penalties offset each other. (same)
- Monster stat blocks already include their bonuses. (same)

### 2.5 Defenses and the attack modifier (as numbers)
- Each defense = **10 + one-half level** + (`04/00` Filling in the Numbers, RC pp. 79–80):
  - AC: armor bonus + shield bonus; plus the higher of Dex or Int modifier if in light or no armor.
  - Fortitude: higher of Str or Con modifier.
  - Reflex: higher of Dex or Int modifier + shield bonus.
  - Will: higher of Wis or Cha modifier.
  - Plus class, racial, feat, enhancement and other modifiers.
- **Base attack modifier** (adventurer) = one-half level + the power's ability modifier + racial, feat, enhancement, proficiency (weapon power with a proficient weapon) and other modifiers. A monster uses the bonus printed in its stat block. (`04/00`; `02` §6 Making Attacks)
- Glossary form: `1d20 + base attack bonus + attack modifiers + power effects`. (`02b` Part A, "Attack roll", PHB pp. 26, 273)

### 2.6 Situational attack roll modifiers (inputs from later systems)
| Circumstance | Modifier |
|---|---|
| Combat advantage against target | +2 |
| Attacker prone | −2 |
| Attacker restrained | −2 |
| Target has partial cover | −2 |
| Target has superior cover | −5 |
| Target has partial concealment (melee and ranged only) | −2 |
| Target has total concealment (melee and ranged only) | −5 |
| Long range (weapon attacks only) | −2 |

(`02` §6 Attack Roll Modifiers, RC pp. 217–221.) This brief only defines how these numbers are summed; deciding *when* each applies (flanking, cover lines, obscurement) belongs to the grid and conditions briefs.

### 2.7 Resolving one attack roll
(`02` §6 Making Attacks, RC pp. 214–217; `10_runtime/01` Resolving an Attack steps 3–4)
1. Roll a d20 **once per target**. For close or area attacks, one attack roll per target but damage is rolled once for all targets.
2. Total = natural roll + attack modifier + applicable bonuses and penalties.
3. **Natural 1:** automatic miss.
4. **Natural 20:** automatic hit. It is a **critical hit only if the total would also hit** the defense; otherwise it is a normal hit.
5. Otherwise: total ≥ defense hits; below misses.
6. Some abilities let other natural rolls score critical hits (e.g. blood rock: natural 19–20, `02` §4), but **only a natural 20 hits automatically**.
7. **Critical hit damage:** maximum damage with no damage roll; an attack that deals no damage still deals none. Extra critical dice (magic weapon or implement, high crit) are **rolled, not maximized**. (`02` §6; `02b` "critical hit", HOFL)
8. High crit weapon: extra 1[W] (levels 1–10), 2[W] (11–20), 3[W] (21–30) on a critical hit. (`06/01` weapon properties)
9. Optional fumble rule (natural 1 ends your turn) is **off** unless adopted. (`03` §8, DMG p. 189)

## 3. Proposed code shape (for approval, not yet written)

All in `Assets/Scripts/Core/Rules/` (pure C#), with NUnit tests in `Assets/Tests/EditMode/`:
- `IRandomProvider` with one method, roll an integer in an inclusive range; a seeded default implementation and a scripted test implementation that returns queued values.
- `DiceExpression` (`XdY + Z`, any Y ≥ 2 so d2 and d3 work), `DiceRoll` result that keeps each die, the modifier and the total; `Maximum()` for critical damage; percentile roll per PHB p. 8.
- `AbilityScore.Modifier(score)` with floor division; `HalfLevel(level)` rounded down.
- `ModifierSet`: add typed bonuses, untyped bonuses and penalties tagged by source; computes the net value by the stacking rules in 2.4.
- `CheckResolver` for d20 checks and opposed checks (with the tie rule).
- `AttackRollResolver`: input natural roll, total modifier, defense value, critical range (default 20); output Miss / Hit / CriticalHit plus the flags auto-hit and auto-miss and the full breakdown for the combat log.

Tests will cover each rule above, including: natural 20 that would miss (hit, not crit), natural 1 with a total above the defense (miss), a 19 in a 19–20 crit range that hits (crit) and one that misses (miss), tie with the defense (hit), score 9 → −1, two same-type bonuses (highest only), two penalties from the same element (worst only), opposed check ties.

## 4. Decisions on gaps and ambiguities (approved by the user, 2026-12-13)

These are project rulings where the corpus is silent or unclear. Code that relies on one cites it as `Brief 01 §4 D<n>`.

- **D1. Critical hit "maximum damage".** Maximize every damage die of the attack (including extra damage dice from features), except dice granted *only* on a critical hit (magic weapon or implement critical dice, high crit, empowered crit), which are rolled.
- **D2. Expanded critical range.** A natural roll inside an expanded range (e.g. 19 on 19–20) is a critical hit only if its total hits the defense; otherwise it is a miss. Only a natural 20 hits automatically.
- **D3. Optional house rules.** The DMG p. 189 fumble and critical skill check rules are not implemented (no toggle).
- **D4. Other die sizes.** Any dN (including d2 and d3) is a uniform roll from 1 to N.
- **Open, deferred to the damage brief:** no minimum-damage rule was found; only resistance states "minimum 0".
