using SkyrimMUD.World;

namespace SkyrimMUD.Tests;

public class DirectionsTests
{
	[Fact]
	public void All_contains_the_six_directions_in_declared_order()
	{
		var expected = new[]
		{
			Direction.West,
			Direction.East,
			Direction.North,
			Direction.South,
			Direction.Up,
			Direction.Down
		};

		Assert.Equal(expected, Directions.All);
	}

	[Theory]
	[InlineData("west", Direction.West)]
	[InlineData("east", Direction.East)]
	[InlineData("north", Direction.North)]
	[InlineData("south", Direction.South)]
	[InlineData("up", Direction.Up)]
	[InlineData("down", Direction.Down)]
	public void TryParse_recognizes_lowercase_direction_names(string value, Direction expected)
	{
		Assert.True(Directions.TryParse(value, out var actual));
		Assert.Equal(expected, actual);
	}

	[Theory]
	[InlineData("")]
	[InlineData("north-east")]
	[InlineData("North")]
	[InlineData("northeast")]
	[InlineData("up ")]
	[InlineData(null)]
	public void TryParse_rejects_unknown_or_non_lowercase_directions(string? value)
	{
		Assert.False(Directions.TryParse(value, out _));
	}

	[Theory]
	[InlineData("w", Direction.West)]
	[InlineData("e", Direction.East)]
	[InlineData("n", Direction.North)]
	[InlineData("s", Direction.South)]
	[InlineData("u", Direction.Up)]
	[InlineData("d", Direction.Down)]
	[InlineData(" W ", Direction.West)]
	[InlineData("NORTH", Direction.North)]
	public void TryParseCommand_recognizes_aliases_and_flexible_case(string value, Direction expected)
	{
		Assert.True(Directions.TryParseCommand(value, out var actual));
		Assert.Equal(expected, actual);
	}

	[Theory]
	[InlineData("no", Direction.North)]
	[InlineData("nor", Direction.North)]
	[InlineData("nort", Direction.North)]
	[InlineData("sou", Direction.South)]
	[InlineData("eas", Direction.East)]
	[InlineData("wes", Direction.West)]
	[InlineData("do", Direction.Down)]
	[InlineData("UP", Direction.Up)]
	public void TryParseCommand_recognizes_unambiguous_prefixes(string value, Direction expected)
	{
		Assert.True(Directions.TryParseCommand(value, out var actual));
		Assert.Equal(expected, actual);
	}

	[Theory]
	[InlineData("")]
	[InlineData("northeast")]
	[InlineData("go")]
	[InlineData(null)]
	public void TryParseCommand_rejects_unknown_directions(string? value)
	{
		Assert.False(Directions.TryParseCommand(value, out _));
	}

	[Theory]
	[InlineData(Direction.West, Direction.East)]
	[InlineData(Direction.East, Direction.West)]
	[InlineData(Direction.North, Direction.South)]
	[InlineData(Direction.South, Direction.North)]
	[InlineData(Direction.Up, Direction.Down)]
	[InlineData(Direction.Down, Direction.Up)]
	public void Opposite_returns_reverse_direction(Direction direction, Direction expected)
	{
		Assert.Equal(expected, Directions.Opposite(direction));
	}

	[Theory]
	[InlineData(Direction.West, "west")]
	[InlineData(Direction.East, "east")]
	[InlineData(Direction.North, "north")]
	[InlineData(Direction.South, "south")]
	[InlineData(Direction.Up, "up")]
	[InlineData(Direction.Down, "down")]
	public void ToKey_returns_lowercase_direction_name(Direction direction, string expected)
	{
		Assert.Equal(expected, Directions.ToKey(direction));
	}
}
