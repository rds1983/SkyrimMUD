using SkyrimMUD.Configuration;
using SkyrimMUD.World;

namespace SkyrimMUD.Data;

public sealed class GameData
{
	public required string DataDirectory { get; init; }

	public required string ConfigFileUsed { get; init; }

	public required GameConfig Config { get; init; }

	public required IReadOnlyList<Area> Areas { get; init; }

	public required IReadOnlyDictionary<int, Room> Rooms { get; init; }
}
