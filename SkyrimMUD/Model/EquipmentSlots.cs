namespace SkyrimMUD.Model;

public static class EquipmentSlots
{
	public static bool TryParse(string? input, out EquipmentSlot slot)
	{
		slot = default;
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}

		var normalized = input.Trim().Replace(' ', '-');
		if (int.TryParse(normalized, out _))
		{
			return false;
		}

		return Enum.TryParse(normalized, ignoreCase: true, out slot) && Enum.IsDefined(slot);
	}

	public static string ToKey(EquipmentSlot slot)
	{
		return slot.ToString().ToLowerInvariant();
	}
}
