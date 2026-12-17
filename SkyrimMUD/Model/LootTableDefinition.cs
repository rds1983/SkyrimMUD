using System.Text.Json.Serialization;
using SkyrimMUD.Data;
using SkyrimMUD.Model;

namespace SkyrimMUD.Model;

public sealed class LootTableDefinition
{
	public string Id { get; set; } = string.Empty;

	public int GoldMin { get; set; }

	public int GoldMax { get; set; }

	public List<LootEntryDefinition> Entries { get; set; } = [];
}
