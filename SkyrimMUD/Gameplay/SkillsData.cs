using System.Text.Json.Serialization;

namespace SkyrimMUD.Gameplay;

public sealed class SkillGroupDefinition
{
	public required string Id { get; init; }

	public required string Name { get; init; }
}

public sealed class SkillDefinition
{
	public required string Id { get; init; }

	public required string Name { get; init; }

	[JsonPropertyName("group")]
	public required string GroupId { get; init; }

	[JsonIgnore]
	public SkillGroupDefinition? Group { get; set; }
}

public sealed class SkillsData
{
	public required List<SkillGroupDefinition> Groups { get; init; }

	public required List<SkillDefinition> Skills { get; init; }
}
