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

Tests are xUnit tests in `SkyrimMUD.Tests/`. They cover NLog configuration, two-phase game-data loading and reference resolution, direction parsing, server binding, and real TCP server integration using temporary data directories. Server tests assert game state and behavior through published snapshots rather than verbatim reply text.

## Run

```text
dotnet run --project SkyrimMUD/SkyrimMUD.csproj
```

The application initializes NLog, validates and loads the JSON game data from the `Data/` folder in the output directory, starts the TCP server using the host and port from `config.json`, and stays running until Ctrl+C or `SIGTERM`. On shutdown it closes the listener and connected clients cleanly. Invalid or missing game data is logged at `Fatal` level and returns exit code `1`.

During build, files under `Data/` are copied to the output directory. See [JSON game data](DataFormat.md) for the file layout, schema, ID rules, and validation behavior, and [Server protocol](ServerProtocol.md) for the client-facing command protocol.

## Commands

Each game command is implemented as its own class under `SkyrimMUD/Server/Commands/`, derived from `BaseCommand`. `MudServer` resolves the command word through `CommandResolver`, creates a `CommandContext`, and executes the selected command synchronously on the game-loop thread. Shared room rendering and movement behavior live in `RoomRenderer` and `Movement`. Game text is emitted using internal rich-text markup; the connection renders it to ANSI color codes or strips the tags according to the session's color setting before sending.

## Server Threading Model

The main thread runs the pulse loop in `MudServer.Run`. On each pulse it:

1. Turns newly accepted TCP connections into sessions.
2. Drains queued input lines and processes all commands synchronously.
3. Mutates session and world state.
4. Queues output for flushing and publishes an immutable state snapshot.

Network helper threads only accept connections, read bytes into per-connection input queues, and write queued output to sockets. They do not access or mutate session or game state. Keep session/world state ownership on the game-loop thread; do not add locks around game data.

## Logging

NLog is configured programmatically in `SkyrimMUD/Logging.cs` with a console target named `console`. Rules log `Info` through `Fatal` using the shared layout defined in that file. Unhandled startup exceptions are logged at `Fatal` level and return exit code `1`.
