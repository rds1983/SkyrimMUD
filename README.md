# SkyrimMUD

Action RPG MUD engine inspired by *The Elder Scrolls V: Skyrim* and the **Skyrim Requiem** overhaul rather than vanilla Skyrim. Players connect over the network, explore a persistent JSON-defined world, and grow stronger by defeating enemies and spending XP on skills.

## Tech Stack

- C# / .NET 10
- NLog
- xUnit

## Game Rules

- The world uses six directions: west, east, north, south, up, down.
- Design follows Skyrim Requiem rather than vanilla Skyrim: dangerous de-leveled encounters, scarce resources and regeneration, meaningful equipment, and Requiem-style perks, adapted for MUD play.
- All game data is stored as JSON under `Data/`: areas, mobiles, items, player data, configuration, and content.
- XP is earned by killing mobiles. XP is spent to raise skills, and higher skills cost more XP per increase.
- Raising skills grants character level(s), as in Skyrim.
- Each character level grants one attribute point for health, magicka, or stamina and one perk point.
- The world contains at least 10 areas, including a level/hub area with guilds and shops.

## Project Layout

| Path | Purpose |
| --- | --- |
| `SkyrimMUD.slnx` | Solution |
| `SkyrimMUD/` | Game engine, server, and `SkyrimMUD.csproj` |
| `SkyrimMUD.Tests/` | xUnit tests |
| `Data/` | JSON configuration and game data |
| `Documentation/Admin/` | Administration and operations documentation |
| `Documentation/Player/` | Player-facing documentation |
| `TASKS.md` | Roadmap and task tracking |
| `AGENTS.md` | Agent development workflow |

## Code metrics

C# source in `SkyrimMUD/` and `SkyrimMUD.Tests/`, excluding `bin/` and `obj/`. Lines are split into blank, comment and code; "Code" is the non-blank, non-comment total.

| Project | Files | Lines | Blank | Comment | Code | Size |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `SkyrimMUD` | 85 | 7,447 | 1,140 | 0 | 6,307 | 182.3 KiB |
| `SkyrimMUD.Tests` | 24 | 5,044 | 672 | 2 | 4,370 | 158.5 KiB |
| **Total** | **109** | **12,491** | **1,812** | **2** | **10,677** | **340.8 KiB** |

## Documentation

- Roadmap: [TASKS.md](TASKS.md)
- Agent workflow: [AGENTS.md](AGENTS.md)
- Admin documentation: `Documentation/Admin/`
- Player documentation: `Documentation/Player/`
