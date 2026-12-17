# Agent Workflow

This project is developed by coding agents under developer supervision. Follow this workflow exactly for every task.

## Standing Rules

- Read `README.md`, `AGENTS.md`, `TASKS.md`, and the documentation relevant to the task before changing anything.
- Check `git status` before starting work and do not overwrite or discard unrelated changes.
- Use C#/.NET 10, NLog, and xUnit.
- Follow `.editorconfig`: use tabs for indentation in C#, JSON, XML/project files, and documentation code examples.
- Game data and configuration must be JSON under `Data/`; do not hardcode content that belongs in data.
- Store process-global singletons in the static `GameContext` class, modeled on AbarimMUD2's `GameContext`, instead of passing them through constructors or keeping parallel static holders.
- Each mobile template lives in its own JSON file under `Data/Mobiles/`.
- Load game data in two phases: deserialize all objects first, then resolve references between them.
- Do not store object IDs where an object reference belongs; store the object instead (for example `Room`, `MobileDefinition`, `SkillDefinition`, `PerkDefinition`) and resolve JSON references during the two-phase loading process.
- Work with players and mobiles uniformly through the shared `Creature` base class; do not keep parallel code paths for the same behavior when a `Creature`-based path is possible.
- Implement each game command as its own class derived from `BaseCommand`, using `CommandContext` for session and world access.
- Preserve the six directions: west, east, north, south, up, down.
- Keep all session and game state mutations on the single main game-loop thread; network threads may only accept connections, queue input, and flush output.
- Preserve the progression rules: XP comes from killing mobiles; XP is spent to raise skills at increasing cost; raising skills grants character level(s); each level grants one attribute point (health, magicka, or stamina) and one perk point.
- Base gameplay, balance, combat, economy, perks, and encounter design on Skyrim Requiem rather than vanilla Skyrim, adapted to MUD mechanics; keep Requiem-inspired values in JSON.
- Keep `README.md` brief. Put lasting documentation in `Documentation/Admin/` or `Documentation/Player/`.
- Never mark a task finished without explicit developer confirmation.

## Guidelines

- **Keep `README.md` brief.** Substantive documentation belongs in `Documentation/`, split by audience (Player, Admin). Do not expand the README into a manual.
- **Do not write filler or implementation trivia in docs.** Include only information readers need to use, operate, or administer the game; omit obvious statements and internal restatements.
- **Game data is JSON, always.** Do not hardcode areas, mobiles, items, player data, configuration, or other game content in C#. Read and write it through the JSON data layer under `Data/`.
- **New game content goes in `Data/`** as JSON, following the existing file shapes and naming conventions in that tree.
- **Every behavior change gets tests.** Add or update xUnit tests in `SkyrimMUD.Tests/`.
- **Never add tests that may fail because of randomness.** Seed the random source (or inject a fixed `Random`) and assert deterministic outcomes; a test must not pass or fail based on dice rolls.
- **Never add tests that require `Data/` to hold specific values.** The shipped game data is expected to change; test loaders and behavior with self-contained temporary data instead. If you find a test that does either of these, remove it.
- **Never add tests that assert exact user-facing output text.** Do not match rendered messages, room descriptions, prompts, menus or logs against literal strings; assert observable state instead. If you find such a test, remove it.
- **Do not recompute expensive values on every access; cache and invalidate.** Derive a value on demand and cache it, clearing the cache when its inputs change. Never recompute a costly calculation eagerly or repeatedly when it could be done lazily.
- **Do not add enums, flags or options unless they are asked for.** Do not invent flags, settings or configurable switches to model behavior; put the required logic where it is used. Only add one when the user explicitly requests it.
- **Do not check CI.** After pushing, do not poll GitHub Actions or otherwise inspect the CI status; if the build fails, the user will say so.
- **Use NLog for logging.** No `Console.WriteLine` debugging left behind.
- **Keep README and docs in sync** with any structural changes. When a change affects how the game is run, configured, or administered, update the matching doc under `Documentation/` — in particular `Documentation/Admin/` for server and settings changes (`Data/config.json` fields and their behavior and the other JSON schemas under `Data/`).
- **Update the README code metrics** whenever you add, remove or rename C# files, or change a source file's size materially. Recompute the table in `README.md` → "Code metrics" (files, lines, blank, comment, code, size) from `SkyrimMUD/` and `SkyrimMUD.Tests/`, excluding `bin/` and `obj/`, so it stays accurate rather than drifting.
- **Follow the existing code style** — nullable reference types enabled, async APIs suffixed with `Async`, one public type per file, standard .NET naming conventions.

## Task Cycle

### 1. Select the task

Read `TASKS.md` and choose the first open `[ ]` task in order unless the developer explicitly directs you to another task. If any task is `[~]` (awaiting confirmation), address that task or wait for feedback instead of starting a new one, unless the developer says otherwise. Read the task's acceptance criteria and inspect the relevant code, data, and documentation.

Before starting implementation, change the chosen task from `[ ]` to `[~]`.

### 2. Implement the task

Implement only what the task requires while satisfying its acceptance criteria. Follow existing architecture and conventions, keep changes focused, and update data models, loaders, validation, and examples together. If implementation reveals that the task is too large or blocked, report that to the developer before silently expanding scope.

### 3. Test thoroughly

Testing is part of the task, not an optional follow-up.

- Add or update xUnit tests in `SkyrimMUD.Tests/` for every new behavior and important failure path.
- Run `dotnet build SkyrimMUD.slnx` and `dotnet test SkyrimMUD.slnx`; fix all failures and build errors before continuing.
- Test negative cases, boundary conditions, invalid JSON/data, and persistence round trips where relevant.
- For server or client-facing changes, run an end-to-end smoke test against a real server process and stop the server when finished.
- Confirm each acceptance criterion explicitly rather than assuming it passes.
- Report the exact verification performed and its results.

### 4. Update documentation

Update the docs affected by the change before requesting confirmation:

- Player-facing changes go in `Documentation/Player/`.
- Administration, configuration, data schemas, commands, operations, and server protocol go in `Documentation/Admin/`.
- Update `README.md` only when essential, and keep it brief.
- Keep examples and documented commands aligned with the implementation.

### 5. Ask the developer

Summarize what changed, what was tested, what documentation was updated, and any remaining concerns. Then ask explicitly whether the task is finished, for example: "Is T004 finished?"

Leave the task marked `[~]`. Do not mark it `[x]`, commit, or push yet. If the developer requests changes, make them, re-run the relevant tests, update docs, and ask for confirmation again.

### 6. After explicit confirmation

Only after the developer explicitly confirms the task is finished:

1. Mark the task `[x]` in `TASKS.md`.
2. Review `TASKS.md` and reorganize the remaining tasks as needed: add discovered work, split oversized tasks, remove obsolete tasks, and improve ordering while preserving the project goal and required features.
3. Review `git status` and `git diff` to ensure only intended changes are included.
4. Commit the task with a concise message such as `Txxx: short summary`, ending with:

   ```text
   Co-authored-by: CommandCodeBot <noreply@commandcode.ai>
   ```

   Use a heredoc for the commit message so formatting is preserved.
5. Push the commit to the current branch. If pushing is impossible (no remote, authentication failure, etc.), report the exact reason instead of claiming success.

## Testing Expectations

- Unit tests belong in `SkyrimMUD.Tests/` and must be deterministic; do not depend on external services or wall-clock timing.
- Assert observable state and behavior, not rendered messages, room descriptions, prompts, menus, or logs against literal strings. If you find a test that asserts exact user-facing output text, remove it.
- JSON loading/validation tests must cover both valid and malformed data.
- Progression tests must verify XP costs, level gains, attribute/perk points, caps, and atomic failure behavior.
- Server tests must exercise real connections where practical and clean up listeners, clients, tasks, and temporary data.
- Persistence tests must use isolated temporary directories and verify full round trips.
- Never leave background server processes or occupied ports behind after testing.

## Documentation Expectations

- `Documentation/Player/` explains how to connect and play: commands, progression, combat, resources, inventory, magic, guilds, shops, quests, and world reference.
- `Documentation/Admin/` explains how to build, configure, run, operate, back up, and troubleshoot the server, plus the protocol, JSON data schemas, content authoring, and admin commands.
- Documentation must describe implemented behavior, not planned behavior, unless clearly labeled as planned.
