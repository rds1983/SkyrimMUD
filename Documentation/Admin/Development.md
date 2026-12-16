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

Tests are xUnit tests in `SkyrimMUD.Tests/`. They cover NLog configuration and startup logging, game-data loading and validation, direction parsing, and progression of the loading path through temporary data directories.

## Run

```text
dotnet run --project SkyrimMUD/SkyrimMUD.csproj
```

The application initializes NLog, validates and loads the JSON game data from the `Data/` folder in the output directory, logs the game name and loaded area/room counts, then exits with code `0`. Invalid or missing data is logged at `Fatal` level and returns exit code `1`.

During build, files under `Data/` are copied to the output directory. See [JSON game data](DataFormat.md) for the file layout, schema, ID rules, and validation behavior.

## Logging

NLog is configured programmatically in `SkyrimMUD/Logging.cs` with a console target named `console`. Rules log `Info` through `Fatal` using the shared layout defined in that file. Unhandled startup exceptions are logged at `Fatal` level and return exit code `1`.
