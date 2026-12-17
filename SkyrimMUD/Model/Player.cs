using System.Text.Json.Serialization;
using SkyrimMUD.Gameplay;

namespace SkyrimMUD.Model;

public sealed class Player
{
	public string Name { get; set; } = string.Empty;

	public int CurrentRoomId { get; set; }

	public DateTime CreatedAtUtc { get; set; }

	public DateTime? LastLoginAtUtc { get; set; }

	public CharacterAttributePoints AttributePoints { get; set; } = new();

	[JsonIgnore]
	public PlayerResources Resources { get; } = new();

	public long Experience { get; set; }

	public int CharacterLevel { get; set; } = 1;

	public int LevelProgress { get; set; }

	public int AvailableAttributePoints { get; set; }

	public int AvailablePerkPoints { get; set; }

	public Dictionary<string, PlayerSkill> Skills { get; set; } = new(StringComparer.Ordinal);

	public Dictionary<string, PlayerPerk> Perks { get; set; } = new(StringComparer.Ordinal);

	[JsonIgnore]
	public Account? Account { get; set; }

	public void Validate()
	{
		Name = NameRules.Normalize(Name);
		if (!NameRules.IsValid(Name))
		{
			throw new GameActionException(
				$"Invalid character name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");
		}

		if (AttributePoints is null)
		{
			throw new GameActionException($"Character '{Name}' has invalid attribute points.");
		}

		AttributePoints.Validate();

		if (Experience < 0)
		{
			throw new GameActionException($"Character '{Name}' has negative experience.");
		}

		if (CharacterLevel < 1)
		{
			throw new GameActionException($"Character '{Name}' has an invalid character level.");
		}

		if (LevelProgress < 0)
		{
			throw new GameActionException($"Character '{Name}' has invalid level progress.");
		}

		if (AvailableAttributePoints < 0 || AvailablePerkPoints < 0)
		{
			throw new GameActionException($"Character '{Name}' has negative available points.");
		}

		if (Skills is null)
		{
			throw new GameActionException($"Character '{Name}' has invalid skills.");
		}

		foreach (var (skillId, skill) in Skills)
		{
			if (string.IsNullOrWhiteSpace(skillId)
				|| skill is null
				|| skill.Skill is null
				|| string.IsNullOrWhiteSpace(skill.Skill.Id)
				|| !string.Equals(skillId, skill.Skill.Id, StringComparison.Ordinal)
				|| skill.Level < 0)
			{
				throw new GameActionException($"Character '{Name}' has invalid skill progress.");
			}
		}

		if (Perks is null)
		{
			throw new GameActionException($"Character '{Name}' has invalid perks.");
		}

		foreach (var (perkId, perk) in Perks)
		{
			if (string.IsNullOrWhiteSpace(perkId)
				|| perk is null
				|| perk.Perk is null
				|| string.IsNullOrWhiteSpace(perk.Perk.Id)
				|| !string.Equals(perkId, perk.Perk.Id, StringComparison.Ordinal)
				|| perk.Rank < 0)
			{
				throw new GameActionException($"Character '{Name}' has invalid perk progress.");
			}
		}

		if (CurrentRoomId <= 0)
		{
			throw new GameActionException($"Character '{Name}' has an invalid current room id.");
		}
	}
}
