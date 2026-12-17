using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class ItemStack
{
	public ItemStack()
	{
	}

	public ItemStack(ItemDefinition item, int count)
	{
		Item = item ?? throw new ArgumentNullException(nameof(item));
		Count = count;
	}

	[JsonConverter(typeof(ItemRefConverter))]
	public ItemDefinition Item { get; set; } = new();

	public int Count { get; set; }
}
