namespace SkyrimMUD.World;

public enum Direction
{
	West,
	East,
	North,
	South,
	Up,
	Down
}

public static class Directions
{
	public static IReadOnlyList<Direction> All { get; } =
	[
		Direction.West,
		Direction.East,
		Direction.North,
		Direction.South,
		Direction.Up,
		Direction.Down
	];

	public static bool TryParse(string? value, out Direction direction)
	{
		switch (value)
		{
			case "west":
				direction = Direction.West;
				return true;
			case "east":
				direction = Direction.East;
				return true;
			case "north":
				direction = Direction.North;
				return true;
			case "south":
				direction = Direction.South;
				return true;
			case "up":
				direction = Direction.Up;
				return true;
			case "down":
				direction = Direction.Down;
				return true;
			default:
				direction = default;
				return false;
		}
	}

	public static string ToKey(Direction direction)
	{
		return direction switch
		{
			Direction.West => "west",
			Direction.East => "east",
			Direction.North => "north",
			Direction.South => "south",
			Direction.Up => "up",
			Direction.Down => "down",
			_ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown direction.")
		};
	}
}
