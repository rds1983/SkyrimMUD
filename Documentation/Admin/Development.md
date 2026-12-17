# Development

## Requirements

- .NET SDK capable of targeting `net10.0` (the projects target .NET 10).
- NuGet access for package restore.

## Build

```text
dotnet build SkyrimMUD.slnx
```

## Test

```text
dotnet test SkyrimMUD.slnx
```

Tests are xUnit tests in `SkyrimMUD.Tests/`. They cover NLog configuration, two-phase game-data loading and reference resolution, character rules and derived stats, skill catalogue validation, progression costs and leveling, perk definitions/prerequisites/effects, progression commands, account and character JSON persistence, item and loot-table validation, inventory limits and stacking, equipment requirements and stat effects, pickup/drop/equip commands, loot generation, gold and inventory persistence, direction parsing, server binding, session limits, idle timeouts, command rate limiting, overlong input validation, Telnet framing, multi-client cleanup, deterministic activity scheduling and regeneration using a controllable clock, mobile templates, room spawns, respawn timers, aggro, pursuit, attacks, leash resets, combat hit/miss resolution, armor, criticals, stamina, cooldowns, death, recovery, loot hooks, kill XP, cross-area town and hunting-ground data validation, the starter-world move/fight/gain-XP/return loop, player logs, and real TCP server integration using temporary data directories. Server tests assert game state and behavior through published snapshots rather than verbatim reply text.

## Run

```text
dotnet run --project SkyrimMUD/SkyrimMUD.csproj -- Data
```

The application initializes NLog, validates and loads the JSON game data from the required first command-line argument, starts the TCP server using the host and port from `config.json`, and stays running until Ctrl+C or `SIGTERM`. On shutdown it closes the listener and connected clients cleanly. Invalid or missing game data is logged at `Fatal` level and returns exit code `1`; omitting the data-directory argument prints usage to standard error and returns exit code `1`.

Start the server with the data directory as the first command-line argument; it is required. Local development can use `SkyrimMUD/Properties/launchSettings.json` (ignored by git) to point at the repository-root `Data/` folder. Machine-local configuration overrides belong in `Data/config.local.json`, which is also git-ignored. See [JSON game data](DataFormat.md) for the file layout, schema, ID rules, and validation behavior, and [Server protocol](ServerProtocol.md) for the client-facing command protocol.

## Game Context

`SkyrimMUD/GameContext.cs` is a static singleton holder modeled on AbarimMUD2's `GameContext`. It exposes the loaded `GameData`, the `AccountStore`, the `ActivityScheduler`, the `MobileManager`, the `CombatEngine`, and the active `MudServer`, plus separate `PlayerInstances` and `MobileInstances` lists and their combined `GetAllCreatures`/`GetRoomCreatures` queries. Startup sets `GameContext.GameData` and `GameContext.Accounts` before constructing `MudServer`; `MudServer` registers itself as `GameContext.Server` and initializes `GameContext.Activities` and `GameContext.Mobiles`. Sessions, handlers, and commands read these singletons from `GameContext` instead of receiving them as constructor parameters.

## Commands

Each game command is implemented as its own class under `SkyrimMUD/Server/Commands/`, derived from `BaseCommand`. `CommandContext.Actor` is any `Creature`, so commands run for players and mobiles alike; the context provides the current room plus `TellRoom`, `TellGame`, and `SendTo` notification helpers. Game text is emitted using internal rich-text markup; the connection renders it to ANSI color codes or strips the tags according to the session's color setting before sending.

## Server Threading Model

The main thread runs the pulse loop in `MudServer.Run`. On each pulse it:

1. Turns newly accepted TCP connections into sessions, rejecting those above `server.maxConnections`.
2. Drains queued input lines, enforces length and per-session command rate limits, and processes accepted input synchronously.
3. Checks idle timeouts, saving and disconnecting expired sessions.
4. Ticks registered world activities and due scheduled work on the game-loop thread.
5. Queues output for flushing and publishes an immutable state snapshot.

Network helper threads only accept connections, parse incoming bytes into per-connection input queues (stripping Telnet negotiation sequences and enforcing `server.maxInputLength`), and write queued output to sockets. They do not access or mutate session or game state. Keep session/world state ownership on the game-loop thread; do not add locks around game data.

## World Tick

`MudServer` owns an `ActivityScheduler` that is driven by the injected `TimeProvider` and ticked once per pulse on the game-loop thread. Due work runs synchronously ordered by due time, with registration order breaking ties.

Recurring systems derive from `BaseActivity` and register with `AddActivity`; the activity runs again after its `Period` from its previous due time. `RegenActivity` handles per-second regeneration, `MobileAiActivity` advances mobile aggro, pursuit, attacks, and leash resets every second, `RecoveryActivity` restores dead players after the recovery delay, and `RespawnActivity` runs the due-area repop check every second. One-shot events such as timed effect expirations and timed delays use `Schedule` or `ScheduleAt`; each returns a handle that cancels the pending work when disposed. Exceptions from callbacks or activities are reported to the server logger without stopping other due work. On shutdown, `Stop` clears pending callbacks and activities and rejects new work.

`MobileManager` spawns area slots at startup, repopulates empty slots when an area's `repopPeriodSeconds` elapses, and runs mobile AI on the world tick. Player and mobile instances share the `Creature` base class for names, room position, health, gold, inventory, equipment, damage cooldowns, and death time. Item and equipped-item slots use the `EquipmentSlot` enum, serialized as lowercase strings. `CombatEngine` resolves hit rolls, armor mitigation, criticals, stamina, cooldowns, death, loot hooks, and kill XP for both creature types; `AttackCommand` is the shared attack path. On a mobile kill, `LootGenerator` rolls the mobile's resolved loot tables, drops generated item stacks into the room's runtime ground inventory, and awards rolled gold to the player killer. Equipped items contribute bonuses through `EquipmentEffectCalculator` into `CharacterStatsCalculator`. Inventory and equipment commands enforce `inventory.capacity`, item `maxStack`, equipment slot uniqueness, and item level/skill requirements; inventory, equipment, and gold persist in `player.json` with item references resolved on account load. `RecoveryActivity` restores dead players at the starting room after the configured recovery delay. `MudServer.Snapshot` publishes active mobiles (definition id, room, current health, and target name) alongside sessions. `Player` saves its room through the inherited `Creature.CurrentRoom` reference; account loading resolves the JSON room reference to the canonical room.

Player runtime resources live in `Player.Resources` (current health, magicka, and stamina plus fractional regeneration carry). They are initialized to the character's derived maxima when a character is created or loaded and are not persisted in `player.json`. The heartbeat applies per-second regeneration from `character-rules.json` and active perk and equipment modifiers, capped at the derived maxima.

## Logging

NLog is configured programmatically in `SkyrimMUD/Logging.cs` with a console target named `console`. Rules log `Info` through `Fatal` using the shared layout defined in that file. Unhandled startup exceptions are logged at `Fatal` level and return exit code `1`. Server logs include session context where available: traveler number, remote endpoint, session/character/account names, connection rejections, idle timeouts, and disconnect reasons.

Each character also has an in-game transcript log under their character folder: `Data/Accounts/<bucket>/<account>/<character>/logs/yyyy-MM-dd.txt`. Input lines are prefixed with `> `, entries carry `HH:mm:ss` timestamps, and rich-text markup and ANSI codes are stripped. A character's log opens when entering the world and closes on quit to the main menu, disconnect, reconnect takeover, or server shutdown. Log write failures are ignored so they cannot interrupt gameplay.
