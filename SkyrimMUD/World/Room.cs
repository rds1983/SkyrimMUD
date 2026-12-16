namespace SkyrimMUD.World;

public sealed class Room
{
	public required int Id { get; init; }

	public required string Name { get; init; }

	public required string Description { get; init; }

	public Dictionary<string, int> Exits { get; init; } = [];
}
