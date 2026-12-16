# CLAUDE.md

## 1. Project Overview & Architecture
- **Engine & Language:** Unity (C#).
- **Gameplay Loop:** Party-based PC graphical RPG featuring free-roam world exploration that transitions into turn-based tactical grid combat.
- **Rules Corpus:** Located at `Docs/RulesCorpus/` (~18.4 MB across 131 Markdown files, max 240 KB per file).
- **Unity Version:** Unity 6, editor `6000.7.0f1`, installed at `D:\Program Files\Unity Editor\6000.7.0f1\Editor\Unity.exe`.
- **Separation of Concerns:** Keep all D&D game rules, combat resolution, stats, and state machines in pure C# under `Assets/Scripts/Core/`, decoupled from Unity `MonoBehaviour` presentation, UI, and grid rendering under `Assets/Scripts/Presentation/`. This keeps mechanics testable in EditMode without scene overhead. See the folder layout in §4.

## 2. Rules Corpus Governance (CRITICAL)
- **Single Source of Truth:** The Markdown files in `Docs/RulesCorpus/` are the **sole authoritative source** for all game mechanics, math, classes, powers, conditions, monsters, items, and combat resolution.
- **Strictly Read-Only:** NEVER modify, delete, rename, reformat, or move any file inside `Docs/RulesCorpus/`. Treat the entire directory as immutable reference data.
- **No Training-Data Guessing:** Do NOT rely on pre-trained D&D knowledge (5e, 3.5e, or generic assumptions) to fill in mechanics. Every formula, action economy rule, condition effect, and stat block must be verified against `Docs/RulesCorpus/`.
- **Book Scope (user decision 2026-12-16):** The corpus holds many books; only some are in the game's scope. **Core (in scope):** PHB, PHB2, PHB3, DMG, DMG2, AV (Adventurer's Vault) and MV (Monster Vault), plus RC and RU12 for general rules and errata. **Optional (maybe later, only if the user asks):** MP, MP2, AP, DP, PrP, PSP, AV2, MME and further monster books (not yet chosen). **Everything else is far later,** if at all. Do not add content from Optional or later books without the user's go-ahead. The corpus prints 7 of the 8 PHB races from HOFL/HOFK (Essentials printings); those count as Core. MM/MM2 monsters use pre-MM3 math, so check the corpus era notes before using them.
- **Escalation Rule (Stop & Ask):** If a mechanic, edge case, stat block, or rule interaction is missing, incomplete, or ambiguous after searching `Docs/RulesCorpus/`, **stop and ask the user** before writing code or inventing defaults. Never silently invent homebrew fallbacks.

## 3. Searching the 4.6M-Token Corpus Safely
Because the corpus totals ~3.1 million words across 131 files, **never attempt to read all files or load large batches into context at once**:
0. Start with `Docs/RulesCorpus/00_SYSTEM_INDEX.md` (routing table: which file to load for which task, precedence rules, book codes) and `00b_file_map.md`. Use them to pick files before searching.
1. Use `Glob` first to locate candidate files by topic/filename inside `Docs/RulesCorpus/`.
2. Use `Grep` with targeted keywords (e.g., condition names, action types, calculation formulas) to find exact file paths and line numbers.
3. Use `Read` with `offset` and `limit` to inspect only the relevant sections.
4. Cite the exact source file and section heading in code comments (e.g., `// Ref: Docs/RulesCorpus/02_combat_and_conditions.md §<n> <Section Heading>`) whenever implementing a rule.

## 4. Unity & C# Engineering Standards
- **Data-Driven Content:** Do not hardcode monsters, spells, powers, or items inside C# switch statements. Model rules as data structures generated from verified corpus entries.
- **Content Files:** Rules content (monsters, powers, equipment and other game data) lives as JSON under `Assets/Content/` and is the single source of truth. Each entry cites the corpus file and heading it came from, and carries the source book code as `source.book` (PHB, MV, HOFL...), filled from the heading's `(BOOK p. N)` cite. `SourceBooks` (`Assets/Scripts/Core/Content/SourceBooks.cs`) maps each code to a Core/Optional/Later tier so a "books in use" setting can filter content later. New content must carry the tag. Unity assets (`ScriptableObject`s, prefabs) hold presentation only (models, portraits, sounds, effects) and refer to rules entries by ID. If Inspector editing of rules data is ever wanted, generate the assets from the JSON with an editor tool; never maintain rules data in two places.
- **Tactical Grid & Exploration Split:**
  - Exploration state manages party movement, world triggers, and encounter initiation.
  - Combat state freezes world roam, initializes the tactical grid, rolls initiative, and enforces strict turn/action economy from the corpus.
- **Deterministic Rules Engine:** Core combat math (attack rolls, defenses, damage, area templates, line-of-sight/effect, status durations) must be deterministic and injectable with an RNG interface (`IRandomProvider`) so edge cases can be unit-tested cleanly.
- **Unity File Hygiene:**
  - Never hand-edit `.meta`, `.unity`, or `.prefab` YAML files unless explicitly instructed.
  - Scenes are built by editor scripts in `Assets/Editor/` (runnable in batch mode), holding only a camera, lights and a bootstrap object; boards, creatures and UI are spawned at runtime from content data.
  - Place new scripts in this layout under `Assets/Scripts/`:
    - `Core/` (pure C#, own assembly definition with no `UnityEngine` references): `Rules/`, `Combat/`, `Grid/`, `Exploration/`, plus shared stats and state machines. All game logic lives here.
    - `Data/` (Unity assembly): `ScriptableObject` definitions and JSON/YAML loaders that convert content into the plain C# types `Core` uses.
    - `Presentation/` (Unity assembly): `MonoBehaviour`s, `UI/`, grid rendering, input, camera, and scene glue. It may reference `Core` and `Data`; `Core` never references either.
  - `.gitignore` must exclude Unity-generated and local folders: `Library/`, `Temp/`, `obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `MemoryCaptures/`, and IDE files (`.vs/`, `.idea/`, `*.csproj`, `*.sln`, `*.user`). Never commit them.

## 5. Workflow & Verification
- **Plan Before Coding:** Before implementing any new game system or rule module, list the exact corpus files consulted, summarize the extracted rules, and flag any gaps or ambiguities for user approval.
- **Testing:** Write NUnit unit tests (`Assets/Tests/EditMode/`) for all pure C# rules logic, condition interactions, and combat math.
- **Running Tests:** Run EditMode tests from the project root with the Unity editor in batch mode (close the editor first, since the project can't be open twice):
  `& "D:\Program Files\Unity Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode-results.xml -logFile Logs/editmode.log`
  (PowerShell; drop the leading `&` in cmd.) Check the results XML for failures.
- **Scope Discipline:** You may freely create and edit code, tests, configs, and documentation outside `Docs/RulesCorpus/`. Keep commits/changes focused on one system or feature at a time.
- **Improving These Rules:** This file is not immutable. If a change to these project rules would make the project better, suggest it to the user with the reason. Change this file only after the user agrees.