# JSON Game Data

All game configuration and content lives under the `Data/` folder as JSON. At startup the server loads the data directory supplied as the first command-line argument.

## Directory Layout

```text
Data/
	config.json
	config.local.json
	character-rules.json
	progression-rules.json
	skills.json
	perks.json
	Mobiles/
		hungry-wolf.json
		road-bandit.json
	Items/
		wolf-pelt.json
		bandit-blade.json
	LootTables/
		wolf-pelt.json
		bandit-blade.json
		bandit-purse.json
	world/
		areas/
			starter-town.json
			hunting-grounds.json
			<more-area-files>.json
```

- `config.json` contains game and server configuration.
- `config.local.json` is an optional, git-ignored local override for `config.json`.
- `character-rules.json` contains character attribute, regeneration, offense, defense, and resistance rules.
- `progression-rules.json` contains skill cost scaling and character leveling thresholds.
- `skills.json` contains skill groups and skill definitions.
- `perks.json` contains perk definitions, ranks, prerequisites, costs, and effects.
- `Mobiles/` is optional and contains one JSON file per hostile mobile template, including its static Requiem-inspired stats, skills, loot table references, AI ranges, and respawn timer.
- `Items/` is optional and contains one JSON file per item definition, including equipment slots, Requiem-inspired stats, requirements, weight, value, and stack limits.
- `LootTables/` is optional and contains one JSON file per loot table consumed by mobile loot hooks.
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
- `startRoomId`: required positive room ID; must match a room in the loaded world. New characters spawn in this room, and dead players recover there after their recovery delay.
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

## Character Rules: `character-rules.json`

```json
{
	"attributes": {
		"baseHealth": 100,
		"healthPerPoint": 10,
		"baseMagicka": 100,
		"magickaPerPoint": 5,
		"baseStamina": 100,
		"staminaPerPoint": 10
	},
	"regeneration": {
		"healthPercentPerMinute": 0,
		"magickaPercentPerMinute": 2,
		"staminaPercentPerMinute": 5
	},
	"offense": {
		"baseAttackPower": 10,
		"baseCriticalChancePercent": 5
	},
	"defense": {
		"baseArmor": 0,
		"baseDefense": 0
	},
	"resistances": {
		"baseMagicResistancePercent": 0,
		"baseFireResistancePercent": 0,
		"baseFrostResistancePercent": 0,
		"baseShockResistancePercent": 0,
		"basePoisonResistancePercent": 0,
		"maximumPercent": 85
	},
	"combat": {
		"attackIntervalSeconds": 2,
		"staminaCostPerAttack": 10,
		"lowStaminaDamageMultiplier": 0.5,
		"baseHitChancePercent": 75,
		"defensePenaltyPerPoint": 2,
		"minimumHitChancePercent": 5,
		"maximumHitChancePercent": 95,
		"armorMitigationPerPointPercent": 2,
		"maximumArmorMitigationPercent": 80,
		"criticalDamageMultiplier": 2,
		"playerRecoverySeconds": 5
	},
	"inventory": {
		"capacity": 20
	}
}
```

Rules:

- Every field except `combat` and `inventory` is required. Omitted combat or inventory fields use the defaults shown.
- `attributes.baseHealth`, `baseMagicka`, and `baseStamina` must be positive integers; `healthPerPoint`, `magickaPerPoint`, and `staminaPerPoint` must be positive integers added per allocated attribute point.
- `regeneration.*PercentPerMinute` must be non-negative. A value of `0` disables natural regeneration for that resource; Requiem-style settings keep health regeneration at zero.
- `offense.baseAttackPower` must be non-negative; `offense.baseCriticalChancePercent` must be between `0` and `100`.
- `defense.baseArmor` and `defense.baseDefense` must be non-negative.
- Resistance base percentages must be between `-100` and `100` (negative values represent weakness); `resistances.maximumPercent` must be between `0` and `100` and caps derived resistances.
- `inventory.capacity` is optional, defaults to `20`, and must be positive. It is the maximum number of item stacks a character can carry; each item's `maxStack` limits how many of that item fit in one stack.
- Derived maximum resources add `attributePoints * perPoint` plus perk and equipment modifiers to the base value and clamp to at least `1`. Regeneration and derived offense/defense values clamp to non-negative; critical chance clamps to `0-100`; resistances cap at `maximumPercent` while weaknesses may be negative.
- Combat fields: `attackIntervalSeconds` must be positive; `staminaCostPerAttack` and `defensePenaltyPerPoint` cannot be negative; `lowStaminaDamageMultiplier` is between `0` and `1`; hit chances are percentages with `minimumHitChancePercent <= maximumHitChancePercent`; armor mitigation is a non-negative percentage per armor point capped by `maximumArmorMitigationPercent` (0-100); `criticalDamageMultiplier` is at least `1`; `playerRecoverySeconds` must be positive.
- Current health, magicka, and stamina are runtime values initialized to their derived maxima when a character is created or loaded. The world tick applies regeneration once per second: each resource recovers `max * percentPerMinute / 100 / 60` per second, accumulating fractional points until a whole point is gained, including active perk and equipment modifiers. Values are capped at their derived maxima. Runtime resources are not stored in `player.json`.

## Skills: `skills.json`

```json
{
	"groups": [
		{
			"id": "combat",
			"name": "Combat"
		},
		{
			"id": "magic",
			"name": "Magic"
		}
	],
	"skills": [
		{
			"id": "one-handed",
			"name": "One-Handed",
			"group": "combat"
		},
		{
			"id": "destruction",
			"name": "Destruction",
			"group": "magic"
		}
	]
}
```

Rules:

- `groups` and `skills` are required and each must contain at least one entry.
- Group and skill IDs are unique slugs matching `[a-z0-9]+(?:-[a-z0-9]+)*`; names are required and cannot be blank.
- Each skill's `group` is required and must reference a declared skill group. Group references are resolved during the second loading phase; unknown groups are reported as `skills.json` errors.
- The shipped catalogue uses the Requiem-style skill groups Combat, Magic, and Stealth.

## Progression Rules: `progression-rules.json`

```json
{
	"skills": {
		"startingLevel": 1,
		"maximumLevel": 100,
		"baseCost": 100,
		"costIncreasePerLevel": 50
	},
	"leveling": {
		"startingLevel": 1,
		"progressPerSkillIncrease": 1,
		"baseProgressRequired": 5,
		"progressRequiredIncreasePerLevel": 1
	}
}
```

Rules:

- `skills.startingLevel` and `leveling.startingLevel` must be positive integers; `skills.maximumLevel` must be greater than `skills.startingLevel`.
- `skills.baseCost` must be positive; `skills.costIncreasePerLevel` cannot be negative.
- `leveling.progressPerSkillIncrease` and `leveling.baseProgressRequired` must be positive; `leveling.progressRequiredIncreasePerLevel` cannot be negative.
- Skill raise cost for the current skill level is `baseCost + (currentSkillLevel - skills.startingLevel) * costIncreasePerLevel`.
- Progress required for the next character level at the current character level is `baseProgressRequired + (characterLevel - leveling.startingLevel) * progressRequiredIncreasePerLevel`.
- A successful skill raise spends the XP cost, increases that skill by one level (up to `maximumLevel`), and adds `progressPerSkillIncrease` progress. While progress meets the threshold, the character gains a level, the threshold is subtracted, and one available attribute point and one available perk point are granted; remaining progress carries toward the next level. XP is awarded only from killing mobiles via `AwardKillExperience`.

## Perks: `perks.json`

```json
{
	"perks": [
		{
			"id": "weapon-mastery",
			"name": "Weapon Mastery",
			"description": "Training with single-handed weapons turns strength into precise, brutal strikes.",
			"skill": "one-handed",
			"ranks": [
				{
					"rank": 1,
					"skillRequirement": 20,
					"cost": 1,
					"effects": [
						{ "type": "attack-power", "value": 4 }
					]
				},
				{
					"rank": 2,
					"skillRequirement": 40,
					"cost": 2,
					"prerequisites": [
						{ "perk": "shield-wall", "rank": 1 }
					],
					"effects": [
						{ "type": "attack-power", "value": 8 },
						{ "type": "critical-chance-percent", "value": 2 }
					]
				}
			]
		}
	]
}
```

Rules:

- `perks` is required and must contain at least one perk. Perk IDs are unique slugs; names, descriptions, and skills are required.
- `skill` references a skill definition and is resolved during the second loading phase; unknown skills are reported as errors.
- `ranks` is required and non-empty. Rank numbers must be consecutive starting at `1`.
- Each rank requires `skillRequirement` (non-negative minimum skill level; `0` means none), `cost` (positive perk point cost), and a non-empty `effects` array. `prerequisites` is optional and defaults to an empty array.
- Prerequisites reference another perk ID and rank; broken perk references or missing target ranks are reported during the second loading phase.
- Effects use `{ "type", "value" }` objects. Supported types are `max-health`, `max-magicka`, `max-stamina`, `health-regen-percent-per-minute`, `magicka-regen-percent-per-minute`, `stamina-regen-percent-per-minute`, `attack-power`, `critical-chance-percent`, `armor`, `defense`, `magic-resistance-percent`, `fire-resistance-percent`, `frost-resistance-percent`, `shock-resistance-percent`, and `poison-resistance-percent`. Integer-valued stats round the effect value to the nearest integer.
- A learned perk contributes only its currently active rank's effects (higher ranks replace lower-rank effects rather than adding to them). `PerkEffectCalculator` sums active effects into `CharacterStatModifiers` for `CharacterStatsCalculator`.

## Mobiles: `Mobiles/*.json`

Each file in `Mobiles/` defines one mobile as a top-level JSON object:

```json
{
	"id": "hungry-wolf",
	"name": "hungry wolf",
	"description": "A gaunt grey wolf with ribs showing through matted fur.",
	"level": 3,
	"maxHealth": 65,
	"armor": 2,
	"defense": 4,
	"minDamage": 5,
	"maxDamage": 9,
	"attackIntervalSeconds": 3,
	"aggroRange": 0,
	"leashRange": 2,
	"criticalChancePercent": 5,
	"experienceReward": 35,
	"skills": [
		{ "skill": "one-handed", "level": 15 }
	],
	"loot": [ "wolf-pelt" ]
}
```

Rules:

- The directory is optional; when absent or empty the game loads with no mobile templates. Files are loaded in relative-path order, and each file must contain exactly one mobile object.
- Mobile IDs are unique across all files and are lowercase slugs matching `[a-z0-9]+(?:-[a-z0-9]+)*`. Names and descriptions are required and cannot be blank. Use the mobile ID as the file name for readability, for example `Mobiles/hungry-wolf.json`.
- `level`, `maxHealth`, and `attackIntervalSeconds` must be positive. `armor`, `defense`, and `minDamage` cannot be negative, and `maxDamage` must be at least `minDamage`. These values define static Requiem-inspired danger; mobiles never scale to the player's level.
- `criticalChancePercent` is optional, defaults to `5`, and must be between `0` and `100`. `experienceReward` is optional, defaults to `0`, and cannot be negative; it is granted to a player who kills the mobile.
- `aggroRange` cannot be negative and is measured in room transitions from the mobile's current room (`0` means only a player in the same room triggers aggro). `leashRange` must be at least `aggroRange` and is measured in room transitions from the mobile's home spawn room.
- `skills` is optional and lists `{ "skill", "level" }` entries. Skill IDs reference `skills.json` and resolve during the second loading phase; unknown skills, duplicate skills on one mobile, blank IDs, and negative levels are errors. Levels are non-negative integers.
- `loot` is optional and lists loot table IDs declared under `LootTables/`. Table references resolve during the second loading phase; blank IDs and unknown tables are errors. Each table is rolled when the mobile dies.
- Mobs spawn in every declared room slot at server startup. On each one-second AI tick, an idle mob picks the nearest living online player within `aggroRange`; an aggroed mob pursues along the shortest exit path while staying within `leashRange` of its home room, attacks once per `attackIntervalSeconds` for random damage between `minDamage` and `maxDamage` (inclusive), and stops attacking if the target dies. A mob resets to its home room with full health and clears its target when the target leaves its leash, goes offline, or has no route.
- When a mobile is removed, its room slot becomes empty. Empty slots in an area are refilled together when that area's `repopPeriodSeconds` elapses; living mobiles in the area are left untouched.

## Items: `Items/*.json`

Each file in `Items/` defines one item as a top-level JSON object:

```json
{
	"id": "bandit-blade",
	"name": "bandit blade",
	"description": "A notched iron blade with a leather-wrapped grip.",
	"slot": "weapon",
	"attackPower": 5,
	"requiredLevel": 1,
	"requiredSkill": "one-handed",
	"requiredSkillLevel": 0,
	"weight": 3,
	"value": 30
}
```

Rules:

- The directory is optional; when absent or empty the game loads with no item definitions. Files are loaded in relative-path order, and each file must contain exactly one item object.
- Item IDs are unique lowercase slugs matching `[a-z0-9]+(?:-[a-z0-9]+)*`. Names and descriptions are required and cannot be blank.
- `slot` is optional. When present it must be one of `weapon`, `offhand`, `head`, `chest`, `hands`, `feet`, `ring`, or `amulet`; the item can then be equipped in that slot. Items without a slot cannot be equipped.
- `armor`, `attackPower`, `defense`, `maxHealth`, `maxMagicka`, `maxStamina`, `weight`, and `value` are optional non-negative integers defaulting to `0`. `criticalChancePercent` is optional, defaults to `0`, and must be between `0` and `100`.
- `requiredLevel` is optional, defaults to `1`, and must be positive. `requiredSkill` is an optional skill ID resolved during the second loading phase; `requiredSkillLevel` is a non-negative integer defaulting to `0` and requires `requiredSkill` when greater than zero.
- `maxStack` is optional, defaults to `1`, and must be positive. Items with the same ID stack up to `maxStack` per stack; additional stacks consume additional inventory capacity.
- Equipping an item requires the item's slot to be empty, the character level to meet `requiredLevel`, and the matching skill level (or the progression starting level when the skill is unlearned) to meet `requiredSkillLevel`. Equipped items add their armor, attack power, defense, maximum resources, and critical chance to derived character stats.

## Loot Tables: `LootTables/*.json`

Each file in `LootTables/` defines one loot table as a top-level JSON object:

```json
{
	"id": "bandit-purse",
	"goldMin": 10,
	"goldMax": 25,
	"entries": []
}
```

Rules:

- The directory is optional; when absent or empty the game loads with no loot tables. Files are loaded in relative-path order, and each file must contain exactly one table object.
- Table IDs are unique lowercase slugs matching `[a-z0-9]+(?:-[a-z0-9]+)*` and are referenced by mobile `loot` hooks.
- `goldMin` and `goldMax` are optional non-negative integers defaulting to `0`; `goldMax` must be at least `goldMin`. The awarded amount is rolled uniformly between them.
- `entries` is optional and defaults to an empty array. Each entry has an `item` ID resolved during the second loading phase, optional `minCount` and `maxCount` defaulting to `1`, and optional `chancePercent` defaulting to `100` (range `0-100`).
- `minCount` must be positive and `maxCount` at least `minCount`. When a mobile dies, each table rolls every entry independently by chance and count. Generated items drop on the ground in the mobile's current room; rolled gold is added directly to the player killer's purse. Ground items are runtime state and are cleared when the server restarts.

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
	"repopPeriodSeconds": 300,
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
- `repopPeriodSeconds`: optional positive integer; defaults to `300`. When this many seconds have elapsed since the area's last repop, empty mobile spawn slots in the area are refilled together; living mobiles are left untouched. Areas are checked once per second on the world tick.
- `rooms`: required, non-empty array.
- Room `id`: required positive integer inside the area's `roomIdRange`; unique across the world.
- Room `name` and `description`: required, cannot be blank.
- Room `exits`: optional object; omitted means no exits. Keys must be exactly one of `west`, `east`, `north`, `south`, `up`, `down` in lowercase. Values are positive destination room IDs that must exist in any loaded area. An exit cannot point to its own room. Exits may connect rooms in different areas.
- Room `mobileSpawns`: optional array of mobile template IDs; omitted means no spawns. Each occurrence is one spawn slot, so repeat an ID to spawn multiples. IDs resolve to templates under `Mobiles/` during the second loading phase; unknown or blank IDs are reported as area-file errors.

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
- `player.json` contains `name`, `currentRoomId` (a room reference resolved to the canonical room object during account loading), `createdAtUtc`, `lastLoginAtUtc`, `gold`, `inventory` (`items`, each `{ "item": "<item-id>", "count": n }`), `equipment` (entries `{ "slot": "<slot>", "item": "<item-id>" }`), `attributePoints` (`health`, `magicka`, and `stamina` allocated point counts), `experience`, `characterLevel`, `levelProgress`, `availableAttributePoints`, `availablePerkPoints`, `skills` (skill id mapped to `{ "level": n }`), and `perks` (perk id mapped to `{ "rank": n }`). Item, skill, and perk entries resolve to the loaded definitions during account loading; unknown IDs, mismatched equipment slots, and duplicate equipped slots are load errors. Omitted fields default to zero, character level `1`, empty inventory/equipment, and empty skill/perk maps. Inventory capacity comes from the loaded `character-rules.json`, not `player.json`. The owning account is defined by the directory, not repeated in the file.
- `logs/yyyy-MM-dd.txt` is the character's daily in-game transcript. Entries are timestamped (`HH:mm:ss`), input lines are prefixed with `> `, and rich-text markup and ANSI codes are removed. Logs are written only while the character is in the world.
- Account names are 2-20 ASCII letters or digits and must start with a letter. Character names are 2-20 ASCII letters or digits. Names are unique case-insensitively. Passwords are 4-128 characters.
- Account and character files are optional at startup: a missing `Accounts` directory means no accounts exist yet. Malformed JSON, duplicate names, invalid password hashes, negative attribute points or gold, invalid progression/inventory/equipment state, unknown item IDs, and character files whose `currentRoomId` does not exist are reported as file-scoped load errors.
- Character state, including the current room, progression, inventory, equipment, and gold, is saved on quit to the main menu, logout, disconnect, reconnect takeover, and server shutdown.

## Loading Phases

`SkyrimMUD/Data/GameDataLoader.cs` loads data in two phases.

1. **Object loading.** It deserializes `config.json` (with `config.local.json` overlaid when present), `character-rules.json`, `progression-rules.json`, `skills.json`, `perks.json`, every `Mobiles/*.json` file when present, every `Items/*.json` file when present, every `LootTables/*.json` file when present, and every `world/areas/*.json` file. `startRoomId` and exit targets are represented by room-reference stubs holding only the numeric room ID; item, skill, loot table, and mobile references use ID stubs in the same way. Structural validation checks config fields, character rules, progression rules, skill groups and definitions, perk definitions and effects, mobile definitions, item definitions, loot table definitions, area IDs and room ID ranges, room IDs, names, descriptions, mobile spawn entries, duplicate definitions, and overlapping ranges. Loading stops before reference resolution if this phase reports errors.
2. **Reference resolution.** The starting room, every room exit, every skill's skill group, every perk's skill, every perk prerequisite, every mobile's skills and loot tables, every item's required skill, every loot entry's item, and every room mobile spawn are resolved to the canonical objects loaded in phase 1. Unknown start room IDs, unknown exit targets, non-positive exit destinations, self-exits, exits to rooms outside the loaded world, unknown skill groups, unknown perk skills, broken perk prerequisite references, unknown mobile skill/loot-table references, unknown item skill references, unknown loot entry item references, and unknown mobile spawn references are reported as errors. Loading fails if any reference cannot be resolved.

`GameDataLoadException` exposes each collected error through `Errors` and includes them in the exception message.

On startup, the application loads the game data directory supplied as the required first command-line argument, logs the config file used, the game name, area count, room count, and account count, starts the TCP server, and keeps running until Ctrl+C or `SIGTERM`. Invalid data is logged at `Fatal` level and returns exit code `1`.
