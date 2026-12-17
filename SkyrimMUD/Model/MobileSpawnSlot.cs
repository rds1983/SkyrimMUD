using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class MobileSpawnSlot
{
	[JsonConverter(typeof(MobileRefConverter))]
	public MobileDefinition Mobile { get; set; } = new();

	[JsonIgnore]
	public Room? Room { get; set; }

	[JsonIgnore]
	public MobileInstance? Instance { get; set; }

	[JsonIgnore]
	public bool IsEmpty => Instance is null;
}
