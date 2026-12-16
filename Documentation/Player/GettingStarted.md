# Getting Started

## Connect

Connect to the SkyrimMUD server with any TCP client (for example, a MUD client, `telnet`, or `netcat`) using the host and port provided by the server administrator. The default configuration uses port `4000`.

The server assigns you a temporary traveler name and sends a welcome message followed by a view of your starting room. Type a command and press Enter. Output includes ANSI color codes; use the `color` command to turn them on or off.

## Basic Commands

| Command | What it does |
| --- | --- |
| `look` or `l` | Describe your current room, its exits, and other characters present. |
| `west`, `east`, `north`, `south`, `up`, `down` | Move through that exit if it exists. |
| `w`, `e`, `n`, `s`, `u`, `d` | Short aliases for the six directions. |
| `say <message>` | Talk to other characters in the same room. |
| `help` or `h` | Show the command list. |
| `color` or `colour` | Turn ANSI color output on or off. |
| `quit` or `logout` | Leave the game and close the connection. Must be typed in full. |

Most commands can be shortened to a unique prefix, such as `nor` for north, `lo` for look, or `sa` for say. Directions also accept `w`, `e`, `n`, `s`, `u`, `d`; look accepts `l`. `quit` and `logout` cannot be shortened.

## Example Session

```text
look
north
say Hello, travelers.
quit
```

Movement is limited to exits defined by the current room. If a direction is not available, you remain where you are.
