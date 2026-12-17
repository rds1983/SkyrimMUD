using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class EquippedItem
{
	public EquippedItem()
	{
	}

	public EquippedItem(EquipmentSlot slot, ItemDefinition item)
	{
		Slot = slot;
		Item = item ?? throw new ArgumentNullException(nameof(item));
	}

	public EquipmentSlot Slot { get; set; }

	[JsonConverter(typeof(ItemRefConverter))]
	public ItemDefinition Item { get; set; } = new();
}
