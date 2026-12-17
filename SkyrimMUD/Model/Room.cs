using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class Room
{
	public int Id { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	[JsonConverter(typeof(ExitsJsonConverter))]
	public Dictionary<Direction, Room> Exits { get; set; } = [];

	[JsonConverter(typeof(MobileSpawnsJsonConverter))]
	public List<MobileSpawnSlot> MobileSpawns { get; set; } = [];

	[JsonIgnore]
	public Inventory GroundItems { get; } = new() { Capacity = int.MaxValue };
}
