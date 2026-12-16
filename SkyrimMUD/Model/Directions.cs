namespace SkyrimMUD.Model;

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

	public static bool TryParseCommand(string? value, out Direction direction)
	{
		var normalized = value?.Trim().ToLowerInvariant();
		if (string.IsNullOrEmpty(normalized))
		{
			direction = default;
			return false;
		}

		foreach (var candidate in All)
		{
			if (ToKey(candidate).StartsWith(normalized, StringComparison.Ordinal))
			{
				direction = candidate;
				return true;
			}
		}

		direction = default;
		return false;
	}

	public static Direction Opposite(Direction direction)
	{
		return direction switch
		{
			Direction.West => Direction.East,
			Direction.East => Direction.West,
			Direction.North => Direction.South,
			Direction.South => Direction.North,
			Direction.Up => Direction.Down,
			Direction.Down => Direction.Up,
			_ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown direction.")
		};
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
