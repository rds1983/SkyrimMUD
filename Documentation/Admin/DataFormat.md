# JSON Game Data

All game configuration and content lives under the `Data/` folder as JSON. At startup the server loads the data directory supplied as the first command-line argument.

## Directory Layout

```text
Data/
	config.json
	config.local.json
	world/
		areas/
			starter-area.json
			<more-area-files>.json
```

- `config.json` contains game and server configuration.
- `config.local.json` is an optional, git-ignored local override for `config.json`.
- `world/areas/` contains one area per top-level `.json` file. At least one area file is required.

## Serializer Conventions

- Property names use camelCase; reading is case-insensitive.
- Comments and trailing commas are allowed.
- Unknown properties are rejected.
- Required properties must be present.
- Validation collects errors for the whole data set and reports them with relative file paths. Loading fails if any error is found.

## IDs and Room ID Ranges

- Area IDs are slugs matching `[a-z0-9]+(?:-[a-z0-9]+)*` and must be unique.
- Room IDs are positive integers and must be unique across the entire world.
- Every area declares an inclusive `roomIdRange` with `min` and `max`:
  - `min` must be positive.
  - `max` must be greater than or equal to `min`.
  - Ranges must not overlap between areas. For example, one area may use `1-100` and another `101-200`.
  - Every room in an area must have an ID inside that area's range.

## Configuration: `config.json`

```json
{
	"gameName": "SkyrimMUD",
	"startRoomId": 1,
	"server": {
		"host": "0.0.0.0",
		"port": 4000,
		"maxConnections": 100,
		"maxInputLength": 512,
		"idleTimeoutSeconds": 300,
		"maxCommandsPerSecond": 20
	}
}
```

Rules:

- `gameName`: required, cannot be blank.
- `startRoomId`: required positive room ID; must match a room in the loaded world.
- `defaultPlayer`: optional character name. When present and no active session has an account or character logged in, a newly accepted connection enters the world directly as that character. If the name does not match a loaded character, startup logs a warning and normal login is used. Omit this property when not needed.
- `server`: required object.
- `server.host`: required; must be an IP address or `localhost`.
- `server.port`: required integer from `1` to `65535`.
- `server.maxConnections`: optional integer from `1` to `10000`; defaults to `100`. Connections beyond this active session limit receive a full-server response and are disconnected.
- `server.maxInputLength`: optional integer from `1` to `4096`; defaults to `512`. Maximum input line length in bytes, excluding line endings. Longer lines are rejected without executing a command.
- `server.idleTimeoutSeconds`: optional integer from `0` to `86400`; defaults to `300`. Sessions with no input for this many seconds are disconnected and their character is saved. `0` disables idle timeouts.
- `server.maxCommandsPerSecond`: optional integer from `1` to `1000`; defaults to `20`. Per-session token bucket limit on accepted input lines. Excess lines are ignored until the bucket refills.

### Local config overrides

If `config.local.json` exists in the data directory, it is loaded on top of `config.json`: each top-level property it defines replaces the base property of the same name (case-insensitively), while properties it omits keep their `config.json` values. Because top-level properties are replaced whole, a `server` override must include `host`, `port`, and any limit values you want to carry over (omitted optional limit fields use their defaults). The file is git-ignored for machine-local settings, and the server logs which config file supplied the final values.

## Areas: `world/areas/*.json`

Each file defines one area:

```json
{
	"id": "crossroads-vale",
	"name": "Crossroads Vale",
	"roomIdRange": {
		"min": 1,
		"max": 100
	},
	"rooms": [
		{
			"id": 1,
			"name": "The Crossroads",
			"description": "A weathered signpost marks the meeting of four roads.",
			"exits": {
				"west": 2,
				"east": 3,
				"north": 4,
				"south": 5,
				"up": 6,
				"down": 7
			}
		},
		{
			"id": 2,
			"name": "West Road",
			"description": "A rutted road winds west between grey boulders.",
			"exits": {
				"east": 1
			}
		}
	]
}
```

Rules:

- `id`: required unique area slug.
- `name`: required, cannot be blank.
- `roomIdRange`: required object with `min` and `max` as described above.
- `rooms`: required, non-empty array.
- Room `id`: required positive integer inside the area's `roomIdRange`; unique across the world.
- Room `name` and `description`: required, cannot be blank.
- Room `exits`: optional object; omitted means no exits. Keys must be exactly one of `west`, `east`, `north`, `south`, `up`, `down` in lowercase. Values are positive destination room IDs that must exist in any loaded area. An exit cannot point to its own room. Exits may connect rooms in different areas.

## Accounts and Character Data

Runtime accounts and characters are stored as JSON under `Data/Accounts`:

```text
Accounts/
	<bucket>/
		<account-name>/
			account.json
			<character-name>/
				player.json
				logs/
					yyyy-MM-dd.txt
```

- Directory names are trimmed and lowercased; `<bucket>` is the first character of the normalized account name.
- `account.json` contains `name`, `passwordHash`, `createdAtUtc`, and `lastLoginAtUtc`. Passwords are stored only as salted PBKDF2-SHA256 hashes (`pbkdf2-sha256$<iterations>$<salt>$<hash>`).
- `player.json` contains `name`, `currentRoomId`, `createdAtUtc`, and `lastLoginAtUtc`. The owning account is defined by the directory, not repeated in the file.
- `logs/yyyy-MM-dd.txt` is the character's daily in-game transcript. Entries are timestamped (`HH:mm:ss`), input lines are prefixed with `> `, and rich-text markup and ANSI codes are removed. Logs are written only while the character is in the world.
- Account names are 2-20 ASCII letters or digits and must start with a letter. Character names are 2-20 ASCII letters or digits. Names are unique case-insensitively. Passwords are 4-128 characters.
- Account and character files are optional at startup: a missing `Accounts` directory means no accounts exist yet. Malformed JSON, duplicate names, invalid password hashes, and character files whose `currentRoomId` does not exist are reported as file-scoped load errors.
- Character state, including the current room, is saved on quit to the main menu, logout, disconnect, reconnect takeover, and server shutdown.

## Loading Phases

`SkyrimMUD/Data/GameDataLoader.cs` loads data in two phases.

1. **Object loading.** It deserializes `config.json` (with `config.local.json` overlaid when present) and every `world/areas/*.json` file. `startRoomId` and exit targets are represented by room-reference stubs holding only the numeric room ID. Structural validation checks config fields, area IDs and room ID ranges, room IDs, names, descriptions, duplicate definitions, and overlapping ranges. Loading stops before reference resolution if this phase reports errors.
2. **Reference resolution.** The starting room and every room exit are resolved to the canonical `Room` objects loaded in phase 1. Unknown start room IDs, unknown exit targets, non-positive exit destinations, self-exits, and exits to rooms outside the loaded world are reported as errors. Loading fails if any reference cannot be resolved.

`GameDataLoadException` exposes each collected error through `Errors` and includes them in the exception message.

On startup, the application loads the game data directory supplied as the required first command-line argument, logs the config file used, the game name, area count, room count, and account count, starts the TCP server, and keeps running until Ctrl+C or `SIGTERM`. Invalid data is logged at `Fatal` level and returns exit code `1`.
