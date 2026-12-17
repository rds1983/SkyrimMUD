using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class MobileSkill
{
	[JsonConverter(typeof(SkillRefConverter))]
	public SkillDefinition Skill { get; set; } = new();

	public int Level { get; set; }
}
