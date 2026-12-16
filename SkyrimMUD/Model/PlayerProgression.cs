using System.Text.Json.Serialization;

namespace SkyrimMUD.Model;

public sealed class PlayerSkill
{
	public PlayerSkill()
	{
	}

	public PlayerSkill(SkillDefinition skill, int level)
	{
		Skill = skill ?? throw new ArgumentNullException(nameof(skill));
		Level = level;
	}

	[JsonIgnore]
	public SkillDefinition Skill { get; set; } = new();

	public int Level { get; set; }
}

public sealed class PlayerPerk
{
	public PlayerPerk()
	{
	}

	public PlayerPerk(PerkDefinition perk, int rank)
	{
		Perk = perk ?? throw new ArgumentNullException(nameof(perk));
		Rank = rank;
	}

	[JsonIgnore]
	public PerkDefinition Perk { get; set; } = new();

	public int Rank { get; set; }
}
