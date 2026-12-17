# Server Protocol

The server accepts TCP connections on the host and port configured in `Data/config.json` (`server.host` and `server.port`), with any `config.local.json` override applied. The current implementation is a minimal plain-text protocol.

## Framing

- UTF-8 text, one command per line.
- Input lines may end with `\n` or `\r\n`; output lines use `\r\n`.
- Backspace (`8`) and delete (`127`) remove the last byte from the current input line.
- Telnet command sequences (`IAC WILL/WONT/DO/DONT` and subnegotiations framed by `IAC SB ... IAC SE`) are consumed and ignored; no Telnet options are negotiated.
- Lines are processed on the server's game-loop pulse; input arriving between pulses is queued.
- Input lines longer than `server.maxInputLength` bytes are rejected without executing a command. Accepted input is rate-limited per session by `server.maxCommandsPerSecond`; excess lines are ignored until capacity refills.
- Game output uses internal rich-text markup such as `[red]text[/red]`. It is rendered to ANSI SGR color codes before sending, or tags are stripped when color is disabled.

## Session Limits and Timeouts

The active config (`config.json` with any `config.local.json` override) controls session limits:

| Setting | Default | Behavior |
| --- | --- | --- |
| `server.maxConnections` | `100` | Maximum simultaneous active sessions. Connections above this limit receive a full-server notice and are disconnected. |
| `server.maxInputLength` | `512` | Maximum input line length in bytes, excluding line endings. Longer lines are rejected without executing a command. |
| `server.idleTimeoutSeconds` | `300` | Sessions with no input for this long receive an inactivity notice, are disconnected, and have their character saved. `0` disables the timeout. |
| `server.maxCommandsPerSecond` | `20` | Per-session token bucket refill rate. Excess input lines are ignored with a throttled warning until capacity refills. |

## Authentication and Character Selection

When a connection is accepted, the server shows the welcome menu unless `defaultPlayer` in the active config (`config.json` with any `config.local.json` override) names an existing character and no active session has an account or character logged in. In that case the first connection enters the world directly as that character and receives a notice that the default-player auto-login was used before the room view. If the configured character cannot be found at startup, a warning is logged and normal login is used.

The welcome menu accepts:

- `1`, `login`, or `l`: log in with an account name and password.
- `2`, `register`, or `r`: register an account name and password, with confirmation.
- `q`, `quit`, or `exit`: close the connection.

Account names are 2-20 ASCII letters or digits and start with a letter. Passwords are 4-128 characters. Unknown accounts and incorrect passwords receive the same generic rejection.

After authentication, the main menu shows the account name and accepts:

| Menu input | Behavior |
| --- | --- |
| `1` or `play` | Lists the account's characters and prompts for a character number or name. A blank line returns to the main menu. |
| `2` or `create` | Prompts for a new character name. A blank line cancels back to the main menu. |
| `q`, `quit`, or `logout` | Logs out and returns to the welcome menu. |

Character names are 2-20 ASCII letters or digits and are unique across all accounts. Entering with a character that is already online asks for confirmation to reconnect. Answering `y` or `yes` saves and disconnects the existing session, then enters the world in the new session at the character's saved room. Answering `n`, `no`, or blank returns to the main menu. The replaced session receives a disconnect notice before its connection closes.

## In-Game Commands

| Command | Aliases | Behavior |
| --- | --- | --- |
| `look` | `l` | Shows the current room name, description, exits, and other characters and mobiles present. With a target argument, shows the matching creature's name, description, and condition instead. |
| `west`, `east`, `north`, `south`, `up`, `down` | `w`, `e`, `n`, `s`, `u`, `d` | Moves through the named exit if present. |
| `attack <target>` | `kill` | Attacks a creature in the room. Enforces the combat cooldown, stamina cost, hit roll, armor mitigation, and criticals. |
| `get <item> [count]` | `take` | Picks up a matching ground item stack from the current room, subject to inventory capacity and item stack limits. Without a count, picks up as much as fits. |
| `drop <item> [count]` | | Drops one matching carried item (or the requested count) onto the current room floor. |
| `equip <item>` | `wear`, `wield` | Equips a carried item into its slot after validating slot availability, required level, and required skill level. |
| `unequip <slot>` | | Moves an equipped item back into the inventory when space allows. |
| `inventory` | `inv`, `i` | Lists carried items, equipped items, and gold. |
| `say <message>` | | Sends a message to other characters in the same room. |
| `stats` | `score` | Shows level, XP, level progress, available points, resources, regeneration, attack power, critical chance, armor, defense, allocated attribute points, and resistances (including active perk and equipment effects). |
| `skills` | `skill` | Lists skills by group with current levels and the XP cost for the next increase. |
| `perks` | `perk` | Lists perks by group with current/max ranks and the next rank's cost, skill requirement, and prerequisites. |
| `raise <skill>` | `train` | Spends XP to raise a skill by one level. Unknown skills, insufficient XP, and maximum-level skills are rejected without changing state. |
| `allocate <health\|magicka\|stamina>` | | Spends one available attribute point on the named attribute. Rejects unknown attributes and missing points without changing state. |
| `learn <perk>` | | Spends perk points to learn or upgrade a perk. Validates available perk points, skill requirement, previous rank, and prerequisites atomically before changing state. |
| `help` | `h`, `?` | Lists available commands. |
| `color` | `colour` | Toggles ANSI color output for the session. |
| `quit` | `logout` | Saves the character, closes their transcript log, and returns to the main menu. Must be typed in full. |

Command matching is case-insensitive. Exact aliases take priority. Otherwise a unique prefix of one or more letters selects a command, for example `nor` for north, `lo` for look, and `sa` for say. Ambiguous prefixes are rejected. Direction commands accept prefixes of the six directions. Unknown directions and exits that are not present leave the character in the current room and return an error response.

## Movement and Room View

- A successful move changes the character's current room, notifies other characters in the old room that the character left, notifies characters in the destination room that the character arrived, and sends a room view to the moving character.
- A blocked or unknown exit does not change room state.
- A room view contains the room name and description from JSON, the available exits, and the names of other characters and mobiles in the room. The occupants line is omitted when the room has no other characters or mobiles.
- When multiple characters share a room, they appear in session order in room views and movement notifications; mobiles follow in spawn order.
- Mobile movement is announced like player movement: players in the old room see the mobile leave in the travel direction, and players in the destination room see it arrive from the opposite direction. A reset announces movement direction when the home room is directly connected; otherwise the old room sees the mobile vanish and the destination sees it appear.
- Mobile spawns are present at startup. Empty spawn slots are refilled together when their area's `repopPeriodSeconds` elapses; living mobiles remain. The world tick runs hostile AI: aggro within the template's `aggroRange`, pursuit within `leashRange`, attacks at the configured interval, and leash resets to the home spawn room. Aggro, attack, and leash-reset messages are sent to every player in the affected room, with second-person wording for the target and third-person wording for onlookers.

## Combat and Recovery

- Attacks against a living creature in the same room use the combat rules in `character-rules.json`. Hit chance starts from the base value and is reduced by the defender's defense; armor reduces damage by its configured percentage, capped by the maximum mitigation; critical hits multiply damage.
- Player attacks cost stamina and share a cooldown from `combat.attackIntervalSeconds`. Attackers below the stamina cost spend what remains and deal reduced damage.
- Killing a mobile removes its spawn instance, grants the killer's account character the template's XP reward, rolls every loot table listed by the template, drops generated items on the room floor, and awards rolled gold to the killer. Mobile attacks use the same damage, mitigation, critical, and death rules.
- A player reaching zero health dies and cannot act. After `combat.playerRecoverySeconds`, the player recovers at the starting room with full health, magicka, and stamina.
- Combat messages are sent to every player in the room, with second-person wording for the target and third-person wording for onlookers; player attack messages also report cooldown, misses, criticals, death, and XP gains.

## Status Prompt

While a character is in the world, the server shows a status prompt after room views, command output, errors, and room notifications. Before new output is written, any pending prompt is terminated with a line break; a fresh prompt is sent after the output batch.

The prompt shows current health, magicka, and stamina followed by `->`, for example `120hp 80ma 90st ->`. When color is enabled, each value is colored by its fraction of maximum: green at 75% or more, bold yellow below 75%, yellow below 50%, and red below 25%. When color is disabled, plain text is sent.

## Character Persistence

- Accounts and characters are stored as JSON under `Data/Accounts`; see [JSON game data](DataFormat.md).
- Passwords are hashed with salted PBKDF2-SHA256 and are never stored or logged in plaintext.
- Character state, including the current room, progression, inventory, equipment, and gold, is saved on quit to the main menu, logout, idle timeout, network disconnect, reconnect takeover, and server shutdown. Logging in again resumes the saved room, items, equipment, and gold.
- Current health, magicka, and stamina are runtime resources; they start at their derived maxima when the character is created or loaded and regenerate on the world tick. They are not persisted in `player.json`.
- While a character is in the world, their input and output are appended to `logs/yyyy-MM-dd.txt` in that character's folder under `Data/Accounts`. Transcripts are timestamped, include `> ` before input lines, and contain no rich-text markup or ANSI codes.
