# Roadmap and Tasks

Status key:

- `[~]` In progress / awaiting developer confirmation
- `[ ]` Open
- `[x]` Finished and explicitly confirmed by the developer

Rules:

- Take the first `[ ]` task in order unless the developer directs otherwise.
- Do not start a new task while a task is `[~]` unless the developer directs otherwise.
- Only explicit developer confirmation changes a task from `[~]` to `[x]`.
- After confirmation, review and reorganize remaining tasks as described in `AGENTS.md`.

## Design Direction

- Base the MUD's rules, balance, combat, economy, perks, and encounter design on Skyrim Requiem rather than vanilla Skyrim, adapted to the MUD format. The fixed progression rules in `AGENTS.md` still apply.

## Phase 0 — Foundation and earliest playable server

- [x] **T001 — Project documentation and workflow.**
  Write `README.md`, `TASKS.md`, and `AGENTS.md` with the project vision, roadmap, and agent workflow.
  Done when all three documents exist and are ready for developer review.

- [x] **T002 — Solution scaffold and logging baseline.**
  Create `SkyrimMUD.slnx`, the `.NET 10` application project in `SkyrimMUD/`, an xUnit test project in `SkyrimMUD.Tests/`, NLog integration, and a proper `.gitignore`.
  Done when `dotnet build SkyrimMUD.slnx` and `dotnet test SkyrimMUD.slnx` pass and application startup is logged through NLog.

- [x] **T003 — JSON configuration and world-data loading.**
  Define the `Data/` layout, JSON configuration, serializer settings, models, and a validating loader for game configuration and an initial world schema (areas with non-overlapping numeric room ID ranges, rooms, and six-direction exits). Validation failures must produce clear, actionable errors.
  Done when the application loads a minimal JSON starter world and tests cover valid and invalid data.

- [x] **T004 — Minimal TCP server and six-direction movement.**
  Start a configurable TCP listener and line-command loop with `look`, `west`, `east`, `north`, `south`, `up`, `down`, `say`, and `quit` (plus sensible aliases). Load rooms and exits from JSON; display room descriptions, exits, and occupants; reject blocked or unknown exits cleanly; support multiple connected clients and graceful shutdown.
  Done when an integration test connects real clients, walks through all six directions, sees other occupants, handles invalid exits, and shuts the server down cleanly, with a manual smoke test also completed.

- [x] **T005 — Accounts, characters, JSON persistence, session menus, and player logs.**
  Add account registration/login and character creation/selection with an AbarimMUD2-style main menu, reconnect confirmation, optional `DefaultPlayer` auto-login (with a player notice), required first-argument game-data path, `config.json`/`config.local.json` config layering, per-character transcript logs, and static `GameContext` singletons. Store accounts and player data as JSON, use safe credential handling, save character state on quit/logout/disconnect/reconnect/shutdown, and handle missing or malformed files cleanly.
  Done when tests cover registration, login, character creation, main menu and reconnect flows, default-player auto-login and notice, CLI data path, local config overrides, player logs, save/load round trips, rejected credentials, and malformed data. Player data remains JSON.

- [x] **T006 — Refine session and server behavior.**
  Hardened the server with configurable `maxConnections`, `maxInputLength`, `idleTimeoutSeconds`, and `maxCommandsPerSecond` limits; input-size validation; idle disconnect with character save; per-session command rate limiting; Telnet negotiation/subnegotiation stripping; reliable multi-client cleanup; snapshot rejection tracking; and session-context NLog messages. Documented protocol limits and session behavior.
  Done when automated tests cover concurrency, timeouts, limits, rejection handling, Telnet framing, snapshot accounting, and disconnect cleanup, and protocol documentation is current.

## Phase 1 — Early playable Requiem-style RPG loop

- [x] **T007 — Character stats, skills, and resources.**
  Define JSON-backed models and rules modeled on Skyrim Requiem rather than vanilla Skyrim: skill definitions and groups, derived health/magicka/stamina, scarce regeneration, resistances, armor/defense, and basic offensive/defensive stats. Keep tunable values in JSON configuration.
  Done with `character-rules.json`, `skills.json`, derived-stat calculation with modifiers and caps, persisted attribute points, validation, and tests covering baseline values, modifiers, malformed data, and invalid rules.

- [x] **T008 — Progression engine: XP, skills, levels, and points.**
  Implement the core progression rules: killing mobiles is the XP source; spending XP raises a skill with a cost that rises as the skill level rises; skill increases advance character level progress and can grant one or more character levels; every level grants one attribute point (health, magicka, or stamina) and one perk point. Use Requiem-inspired values and curves; formulas and thresholds must be configurable in JSON.
  Done with `progression-rules.json`, `ProgressionEngine`, persisted progression state, atomic rejection paths, and tests covering skill cost scaling, insufficient XP, level thresholds, multi-level gains, point grants, malformed/invalid rules, and save/reload persistence.

- [x] **T009 — Requiem-inspired perks and initial skill/perk catalogue.**
  Add JSON-defined skills and perks modeled on Skyrim Requiem rather than vanilla Skyrim, adapted to MUD mechanics and tick-based combat: prerequisites, costs, ranks, and effects, plus an initial catalogue with enough depth for character builds. Implement the effects required by the initial catalogue.
  Done with `perks.json`, object-referenced perk/skill/prerequisite models and converters, `PerkEffectCalculator`, learned-perk persistence, and tests covering catalogue validation, prerequisites, rank upgrades, effect aggregation, all supported effect types, and serialization.

- [x] **T010 — Character and progression commands.**
  Add player commands for viewing stats/skills/perks and spending progression resources, including raising skills, allocating attribute points, and learning perks. Commands must validate currency, points, prerequisites, and caps atomically and explain failures clearly.
  Done when command tests cover successful purchases, every rejection path, and no partial state changes on failure.

- [x] **T011 — Real-time tick and effect scheduler.**
  Add a deterministic real-time world tick for cooldowns, regeneration, timed effects, spawning, AI updates, and respawns, with safe startup/shutdown behavior.
  Done when tests use a controllable clock to verify ordering, cooldowns, regeneration, expiration, and clean task shutdown.

- [x] **T012 — Mobiles, spawning, and AI.**
  Implemented JSON mobile templates (one per file under `Data/Mobiles/`), room spawn points, static Requiem-style stats/skills/loot hooks, area-wide repop, hostile aggro, pursuit, attacks, leash resets, and the shared `Creature` base for players and mobiles.
  Done when spawns, area repop, aggro, pursuit, attacks, leash resets, and invalid references are tested.

- [x] **T013 — Combat, death, respawn, and kill XP.**
  Implement player-facing combat commands and real-time combat using tick-based cooldowns with Requiem-inspired lethality: attacks, armor and defense mitigation, criticals, stamina-aware actions, shared `Creature` damage/death handling, hostile attacks integrated with combat, player death and recovery, loot hook handoff, and XP rewards granted only from killing mobiles. Connect the progression engine to kill rewards.
  Done when tests cover hit resolution, mitigation, cooldowns, player and mobile death, recovery, loot hooks, and XP awards, and an integration test completes a kill through the server.

- [x] **T014 — Starter town and hunting ground.**
  Build an early playable town area and at least one connected hunting area where mobiles spawn and can be fought, using the new mobile, combat, and progression systems with Requiem-inspired static danger and resource scarcity. Include basic town landmarks and services that later shop, guild, and quest tasks expand, and connect the areas to the starting world so a new character can reach town, fight mobiles, gain XP, and return.
  Done when a new character can reach the town, travel to the hunting ground, defeat at least one mobile, gain XP, and return, with tests for the playable loop and world-data validation.

- [ ] **T015 — Inventory, equipment, loot, and currency.**
  Add JSON item definitions, inventories, pickup/drop, equip/unequip with slot and requirement validation, Requiem-inspired equipment stats and loot values, loot tables consuming the mobile loot hooks handed off by combat, gold/currency, item stacking where applicable, and persistence.
  Done when tests cover inventory limits, equipment effects on stats, loot generation, stacking, and save/load round trips.

- [ ] **T016 — Magic, abilities, and status effects.**
  Add JSON-defined spells/abilities with Requiem-inspired magicka or stamina costs, cooldowns, targeting, damage/healing/buffs/debuffs, status effects, and resource/regeneration interactions.
  Done when tests cover costs, cooldowns, targeting failures, stacking/refresh rules, effect expiration, and resource interactions.

## Phase 2 — Requiem-inspired world, economy, and content

- [ ] **T017 — Shops and economy.**
  Implement JSON-defined merchants with stock, restocking, buy/sell pricing, merchant gold, scarcity, and validation for item ownership and funds, using Requiem-inspired economy and loot values.
  Done when tests cover buying, selling, insufficient funds/stock, restock timing, and persistence.

- [ ] **T018 — Guilds.**
  Implement JSON-defined guilds with joining/leaving rules, ranks and requirements, benefits/services, and persistent membership, modeled on Skyrim Requiem's dangerous world and training mechanics where appropriate.
  Done when tests cover requirements, rank progression, benefits, leaving/rejoining, and persistence.

- [ ] **T019 — NPC dialogue and quests.**
  Add JSON-driven NPC dialogue and a basic quest system: acceptance, objectives/progress, completion, rewards, and persistence. Quests should work with kills, items, and locations already in the engine, supporting Requiem-inspired exploration and quest rewards.
  Done when tests cover dialogue branches, quest state transitions, objective updates, rewards, and reload recovery.

- [ ] **T020 — Expand town with guilds, shops, and services.**
  Expand the early town/hub area from T014 with guild locations, shops, services, and enough NPCs and points of interest to serve as the player's home base. Connect it to the surrounding world, using Requiem-style hub services without making the wilderness safe.
  Done when a new character can reach and use the hub, join at least one guild, buy/sell at a shop, and progress through the area in a playthrough test.

- [ ] **T021 — World content: at least 10 areas.**
  Build and connect at least 10 JSON areas, including the early town and hunting ground from T014, with varied Requiem-inspired static difficulty tiers, mobiles, loot, items, shops/guilds where relevant, and links covering the six directions. Add a world-validation test that checks references, exits, and reachability.
  Done when the world has at least 10 valid areas, every area is reachable from the hub (or has a documented reason otherwise), and an end-to-end progression path exists for a new character in a Requiem-inspired de-leveled world.

## Phase 3 — Administration, hardening, and release

- [ ] **T022 — Admin commands and permissions.**
  Add role-based admin access and commands for inspecting players/mobiles/rooms, teleporting, spawning, broadcasting, reloading game data, and moderation actions such as kick/ban. Log every admin action.
  Done when non-admins are rejected, admin actions are audited, reloads validate data before activation, and tests cover the commands.

- [ ] **T023 — Server hardening and operations.**
  Harden persistence and runtime behavior: atomic/backed-up saves, crash/restart recovery, concurrent-session stress tests, configurable logging with rotation and retention (including player transcripts), metrics or operational log summaries, security review, and graceful shutdown/reload.
  Done when tests include persistence recovery and concurrent client load, logs are operationally useful and bounded, and a restart smoke test preserves player state.

- [ ] **T024 — Complete player documentation.**
  Fill `Documentation/Player/` with getting started, commands, connection instructions, progression, combat/resources, inventory, magic, guilds, shops, quests, world reference, and the Requiem-inspired survival and difficulty rules.
  Done when every player-facing command and system is documented and matches implemented behavior.

- [ ] **T025 — Complete admin documentation.**
  Fill `Documentation/Admin/` with build/run/deployment instructions, server protocol, configuration and JSON data schemas, content-authoring workflow, admin commands, permissions, backups, logging, and troubleshooting.
  Done when an administrator can install, configure, operate, back up, and troubleshoot the server using the docs alone.

- [ ] **T026 — Release QA and Requiem-style balance pass.**
  Run a full acceptance audit against `README.md` and the requested Requiem-based game rules, validate all JSON data, run the complete test suite, perform a fresh-world end-to-end playthrough, and tune balance so combat, resources, and rewards feel Requiem-inspired: dangerous, de-leveled, and resource-scarce but fair.
  Done when all tests and data validation pass, all required features are demonstrated, no critical defects remain, and the developer confirms release readiness.
