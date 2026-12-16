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

Tests are xUnit tests in `SkyrimMUD.Tests/`.

## Run

```text
dotnet run --project SkyrimMUD/SkyrimMUD.csproj
```

The application initializes NLog and writes an informational startup message to the console, then exits with code `0`.

## Logging

NLog is configured programmatically in `SkyrimMUD/Logging.cs` with a console target named `console`. Rules log `Info` through `Fatal` using the shared layout defined in that file. Unhandled startup exceptions are logged at `Fatal` level and return exit code `1`.
