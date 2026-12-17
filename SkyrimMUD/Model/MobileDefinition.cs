using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class MobileDefinition
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public int Level { get; set; }

	public int MaxHealth { get; set; }

	public int Armor { get; set; }

	public int Defense { get; set; }

	public int MinDamage { get; set; }

	public int MaxDamage { get; set; }

	public int AttackIntervalSeconds { get; set; }

	public int AggroRange { get; set; }

	public int LeashRange { get; set; }

	public double CriticalChancePercent { get; set; } = 5;

	public int ExperienceReward { get; set; }

	public List<MobileSkill> Skills { get; set; } = [];

	[JsonConverter(typeof(LootTableRefsJsonConverter))]
	public List<LootTableDefinition> Loot { get; set; } = [];
}
