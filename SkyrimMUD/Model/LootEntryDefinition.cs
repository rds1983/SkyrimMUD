using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class LootEntryDefinition
{
	[JsonConverter(typeof(ItemRefConverter))]
	public ItemDefinition Item { get; set; } = new();

	public int MinCount { get; set; } = 1;

	public int MaxCount { get; set; } = 1;

	public double ChancePercent { get; set; } = 100;
}
