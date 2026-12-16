# JSON Game Data

All game configuration and content lives under `Data/` as JSON. During build, the `Data/` folder is copied to the application output directory, and startup loads it from there.

## Directory Layout

```text
Data/
	config.json
	world/
		areas/
			starter-area.json
			<more-area-files>.json
```

- `config.json` contains game and server configuration.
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
	"server": {
		"host": "0.0.0.0",
		"port": 4000
	}
}
```

Rules:

- `gameName`: required, cannot be blank.
- `server`: required object.
- `server.host`: required, cannot be blank.
- `server.port`: required integer from `1` to `65535`.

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

## Loader Behavior

`SkyrimMUD/Data/GameDataLoader.cs` loads `config.json` and every `world/areas/*.json` file, validates all values and cross-references, and builds indexes for areas and rooms by ID. `GameDataLoadException` exposes each collected error through `Errors` and includes them in the exception message.

On startup, the application loads the `Data/` directory next to the executable, logs the game name, area count, and room count, and exits with code `0`. Invalid data is logged at `Fatal` level and exits with code `1`.
