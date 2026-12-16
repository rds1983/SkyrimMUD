# Getting Started

## Connect

Connect to the SkyrimMUD server with any TCP client (for example, a MUD client, `telnet`, or `netcat`) using the host and port provided by the server administrator. The default configuration uses port `4000`.

When you connect, the welcome menu accepts:

- `1`, `login`, or `l`: log in with an existing account.
- `2`, `register`, or `r`: create a new account.
- `q`, `quit`, or `exit`: disconnect.

Account names are 2-20 ASCII letters or digits and start with a letter. Passwords are 4-128 characters. Registration asks for the password twice.

After logging in or registering, the main menu accepts:

- `1` or `play`: list your characters and choose one by number or name.
- `2` or `create`: create a new character (you are prompted for the name; leave it blank to cancel).
- `q`, `quit`, or `logout`: log out and return to the welcome menu.

If the server administrator configured a default player, your first connection may enter the world directly as that character. Character names are 2-20 ASCII letters or digits and are unique across all accounts. If you choose a character that is already in the game, you are asked whether to reconnect; answering `y` disconnects the old session and resumes the character in its saved room. Output includes ANSI color codes; use the `color` command in the world to turn them on or off.

## In-Game Commands

| Command | What it does |
| --- | --- |
| `look` or `l` | Describe your current room, its exits, and other characters present. |
| `west`, `east`, `north`, `south`, `up`, `down` | Move through that exit if it exists. |
| `w`, `e`, `n`, `s`, `u`, `d` | Short aliases for the six directions. |
| `say <message>` | Talk to other characters in the same room. |
| `help` or `h` | Show the command list. |
| `color` or `colour` | Turn ANSI color output on or off. |
| `quit` or `logout` | Save the character and return to the main menu. Must be typed in full. |

Most commands can be shortened to a unique prefix, such as `nor` for north, `lo` for look, or `sa` for say. Directions also accept `w`, `e`, `n`, `s`, `u`, `d`; look accepts `l`. `quit` and `logout` cannot be shortened.

## Progress and Saving

Character progress, including the current room, is saved when you quit to the main menu, disconnect, are replaced by a reconnect, time out from inactivity, and when the server shuts down. Logging in again resumes in the saved room. From the main menu, `q` logs out to the welcome menu, and `q` at the welcome menu closes the connection.

By default an inactive connection is disconnected after 5 minutes without input, saving your character. Overly long input lines and messages sent too quickly may be rejected; wait briefly and try again.

## Example Session

```text
look
north
say Hello, travelers.
quit
```
