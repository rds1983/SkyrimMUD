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

## Starting World

New characters begin at Ravenshold Gate. North is the Market Square, with the Wounded Stag Inn to the west, Blackiron Smithy to the east, and Raven Hall to the north. South through the gate lies the Old South Road and the Pinewood Hunting Grounds, where hungry wolves and road bandits live. Return north to town to recover between fights.

## In-Game Commands

| Command | What it does |
| --- | --- |
| `look` or `l` | Describe your current room, its exits, and other characters and creatures present. `look <target>` examines a character or creature in the room. |
| `west`, `east`, `north`, `south`, `up`, `down` | Move through that exit if it exists. |
| `w`, `e`, `n`, `s`, `u`, `d` | Short aliases for the six directions. |
| `say <message>` | Talk to other characters in the same room. |
| `attack <target>` or `kill <target>` | Attack a creature in the room. Attacks have a cooldown and cost stamina. |
| `get <item> [count]` or `take <item> [count]` | Pick up an item from the room floor. Without a count, picks up as much of that item as fits. |
| `drop <item> [count]` | Drop an item from your inventory onto the room floor. Defaults to one. |
| `equip <item>` or `wear <item>`, `wield <item>` | Equip an equippable item in its slot if level and skill requirements are met. |
| `unequip <slot>` | Return an equipped item to your inventory. |
| `inventory` or `inv`, `i` | View your carried items, equipped items, and gold. |
| `stats` or `score` | View your level, XP, current/maximum resources, derived stats, resistances, and available points. |
| `skills` or `skill` | View skill levels and the XP cost for the next raise. |
| `perks` or `perk` | View perk ranks and next-rank requirements. |
| `raise <skill>` or `train <skill>` | Spend XP to raise a skill by one. |
| `allocate <health\|magicka\|stamina>` | Spend one point on health, magicka, or stamina. |
| `learn <perk>` | Spend perk points to learn or upgrade a perk. |
| `help` or `h` | Show the command list. |
| `color` or `colour` | Turn ANSI color output on or off. |
| `quit` or `logout` | Save the character and return to the main menu. Must be typed in full. |

Most commands can be shortened to a unique prefix, such as `nor` for north, `lo` for look, or `sa` for say. Directions also accept `w`, `e`, `n`, `s`, `u`, `d`; look accepts `l`. `quit` and `logout` cannot be shortened.

`<skill>` accepts a skill id or display name (spaces or hyphens, case-insensitive), and `<perk>` accepts a perk id or display name. Spending XP, attribute points, and perk points is atomic: if validation fails, no state changes.

## Status Prompt

While you are in the world, the server shows a prompt after room views, command responses, and notifications. It lists current health, magicka, and stamina followed by `->`, for example `120hp 80ma 90st ->`. With color enabled, each value changes color as it falls: green, bold yellow, yellow, then red.

## Progress and Saving

Character progress, including the current room, inventory, equipment, and gold, is saved when you quit to the main menu, disconnect, are replaced by a reconnect, time out from inactivity, and when the server shuts down. Logging in again resumes in the saved room. From the main menu, `q` logs out to the welcome menu, and `q` at the welcome menu closes the connection.

By default an inactive connection is disconnected after 5 minutes without input, saving your character. Overly long input lines and messages sent too quickly may be rejected; wait briefly and try again.

While you are in the world, health, magicka, and stamina regenerate slowly according to the server's per-minute rates, capped at their derived maxima. Requiem-style settings may disable health regeneration entirely.

Hostile creatures occupy some rooms. They notice you within their aggro range, pursue you while you remain near their home, and attack at set intervals. You and everyone else in the room see these attacks, including the damage dealt, and see creatures leave and arrive in nearby rooms as they move. If you flee beyond their leash range or leave them without a reachable target, they return to their home room and recover their strength.

Combat is dangerous. Attacks can miss or land as critical hits, armor reduces damage, and player attacks consume stamina; attacking while exhausted weakens your strike. Killing a hostile creature grants experience, awards any gold from its loot tables, and drops its loot on the room floor for you to pick up. Equipped weapons and armor improve your attack power, critical chance, armor, defense, and maximum resources; item slots, level, and skill requirements must be met to equip them. If your health reaches zero, you fall and awaken at the starting room after a short recovery with your resources restored.

## Example Session

```text
look
north
say Hello, travelers.
quit
```
