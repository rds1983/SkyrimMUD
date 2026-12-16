# Server Protocol

The server accepts TCP connections on the host and port configured in `Data/config.json` (`server.host` and `server.port`). The current implementation is a minimal plain-text protocol.

## Framing

- UTF-8 text, one command per line.
- Input lines may end with `\n` or `\r\n`; output lines use `\r\n`.
- Backspace (`8`) and delete (`127`) remove the last byte from the current input line.
- Lines are processed on the server's game-loop pulse; input arriving between pulses is queued.
- Game output uses internal rich-text markup such as `[red]text[/red]`. It is rendered to ANSI SGR color codes before sending, or tags are stripped when color is disabled.

## Session Start

When a connection is accepted, the server assigns a temporary session name (`Traveler 1`, `Traveler 2`, ...) and starts the session in the room identified by `startRoomId`. The client receives a greeting and an initial room view.

## Commands

| Command | Aliases | Behavior |
| --- | --- | --- |
| `look` | `l` | Shows the current room name, description, exits, and other characters present. |
| `west`, `east`, `north`, `south`, `up`, `down` | `w`, `e`, `n`, `s`, `u`, `d` | Moves through the named exit if present. |
| `say <message>` | | Sends a message to other characters in the same room. |
| `help` | `h`, `?` | Lists available commands. |
| `color` | `colour` | Toggles ANSI color output for the session. |
| `quit` | `logout` | Ends the session and closes the connection. Must be typed in full. |

Command matching is case-insensitive. Exact aliases take priority. Otherwise a unique prefix of one or more letters selects a command, for example `nor` for north, `lo` for look, and `sa` for say. Ambiguous prefixes are rejected. Direction commands accept prefixes of the six directions. Unknown directions and exits that are not present leave the character in the current room and return an error response.

## Movement and Room View

- A successful move changes the character's current room, notifies other characters in the old room that the character left, notifies characters in the destination room that the character arrived, and sends a room view to the moving character.
- A blocked or unknown exit does not change room state.
- A room view contains the room name and description from JSON, the available exits, and the names of other characters in the room.
- When multiple characters share a room, they appear in session order in room views and movement notifications.

## Future Refinement

Protocol limits, idle timeouts, rate limiting, prompts, and Telnet negotiation are not yet implemented; they are planned for later server refinement tasks.
