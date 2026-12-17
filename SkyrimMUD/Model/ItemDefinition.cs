using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class ItemDefinition
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public EquipmentSlot? Slot { get; set; }

	public int Armor { get; set; }

	public int AttackPower { get; set; }

	public int Defense { get; set; }

	public int MaxHealth { get; set; }

	public int MaxMagicka { get; set; }

	public int MaxStamina { get; set; }

	public double CriticalChancePercent { get; set; }

	public int RequiredLevel { get; set; } = 1;

	[JsonConverter(typeof(SkillRefConverter))]
	public SkillDefinition? RequiredSkill { get; set; }

	public int RequiredSkillLevel { get; set; }

	public int Weight { get; set; }

	public int Value { get; set; }

	public int MaxStack { get; set; } = 1;

	public bool IsEquippable => Slot.HasValue;

	public bool MatchesKeyword(string keyword)
	{
		if (string.IsNullOrWhiteSpace(keyword))
		{
			return false;
		}

		var query = keyword.Trim();
		if (Id.StartsWith(query, StringComparison.OrdinalIgnoreCase)
			|| Name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}

		foreach (var word in Id.Split('-', StringSplitOptions.RemoveEmptyEntries)
			.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)))
		{
			if (word.StartsWith(query, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}

		return false;
	}
}
