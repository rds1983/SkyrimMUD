using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class SkillGroupDefinition
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;
}

public sealed class SkillDefinition
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	[JsonPropertyName("group")]
	[JsonConverter(typeof(SkillGroupRefConverter))]
	public SkillGroupDefinition Group { get; set; } = new();
}

public sealed class SkillsData
{
	public required List<SkillGroupDefinition> Groups { get; init; }

	public required List<SkillDefinition> Skills { get; init; }
}
