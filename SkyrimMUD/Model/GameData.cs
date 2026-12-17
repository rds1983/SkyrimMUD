using SkyrimMUD.Model;
using SkyrimMUD.Gameplay;

namespace SkyrimMUD.Model;

public sealed class GameData
{
	public required string DataDirectory { get; init; }

	public required string ConfigFileUsed { get; init; }

	public required GameConfig Config { get; init; }

	public required CharacterRules CharacterRules { get; init; }

	public required ProgressionRules ProgressionRules { get; init; }

	public required IReadOnlyDictionary<string, PerkDefinition> Perks { get; init; }

	public required IReadOnlyDictionary<string, MobileDefinition> Mobiles { get; init; }

	public required IReadOnlyDictionary<string, ItemDefinition> Items { get; init; }

	public required IReadOnlyDictionary<string, LootTableDefinition> LootTables { get; init; }

	public required IReadOnlyDictionary<string, SkillGroupDefinition> SkillGroups { get; init; }

	public required IReadOnlyDictionary<string, SkillDefinition> Skills { get; init; }

	public required IReadOnlyList<Area> Areas { get; init; }

	public required IReadOnlyDictionary<int, Room> Rooms { get; init; }
}
