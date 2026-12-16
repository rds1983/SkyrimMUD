using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class PerksData
{
	public required List<PerkDefinition> Perks { get; init; }
}

public sealed class PerkDefinition
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	[JsonPropertyName("skill")]
	[JsonConverter(typeof(SkillRefConverter))]
	public SkillDefinition Skill { get; set; } = new();

	public List<PerkRankDefinition> Ranks { get; set; } = [];
}

public sealed class PerkRankDefinition
{
	public required int Rank { get; init; }

	public required int SkillRequirement { get; init; }

	public required int Cost { get; init; }

	public List<PerkPrerequisiteDefinition> Prerequisites { get; init; } = [];

	public required List<PerkEffectDefinition> Effects { get; init; }
}

public sealed class PerkPrerequisiteDefinition
{
	[JsonPropertyName("perk")]
	[JsonConverter(typeof(PerkRefConverter))]
	public PerkDefinition Perk { get; set; } = new();

	public required int Rank { get; init; }
}

public sealed class PerkEffectDefinition
{
	public required string Type { get; init; }

	public required double Value { get; init; }
}
