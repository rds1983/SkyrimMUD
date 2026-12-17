using System.Text.Json.Serialization;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Server;

namespace SkyrimMUD.Model;

public sealed class Player : Creature
{
	public DateTime CreatedAtUtc { get; set; }

	public DateTime? LastLoginAtUtc { get; set; }

	public CharacterAttributePoints AttributePoints { get; set; } = new();

	[JsonIgnore]
	public PlayerResources Resources { get; } = new();

	[JsonIgnore]
	public override int MaxHealth
	{
		get
		{
			var stats = CharacterStatsCalculator.Derive(GameContext.GameData.CharacterRules, this);
			return stats.MaxHealth;
		}
	}

	[JsonIgnore]
	public override int CurrentHealth
	{
		get => Resources.Health;
		set => Resources.Health = value;
	}

	public long Experience { get; set; }

	public int CharacterLevel { get; set; } = 1;

	public int LevelProgress { get; set; }

	public int AvailableAttributePoints { get; set; }

	public int AvailablePerkPoints { get; set; }

	public Dictionary<string, PlayerSkill> Skills { get; set; } = new(StringComparer.Ordinal);

	public Dictionary<string, PlayerPerk> Perks { get; set; } = new(StringComparer.Ordinal);

	[JsonIgnore]
	public Account? Account { get; set; }

	[JsonIgnore]
	internal ClientSession? Session { get; set; }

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

		if (CurrentRoom is null || CurrentRoom.Id <= 0)
		{
			throw new GameActionException($"Character '{Name}' has an invalid current room id.");
		}

		if (Gold < 0)
		{
			throw new GameActionException($"Character '{Name}' has negative gold.");
		}

		if (Inventory is null)
		{
			throw new GameActionException($"Character '{Name}' has an invalid inventory.");
		}

		try
		{
			Inventory.Validate();
		}
		catch (GameActionException exception)
		{
			throw new GameActionException($"Character '{Name}' has an invalid inventory: {exception.Message}");
		}

		if (Equipment is null)
		{
			throw new GameActionException($"Character '{Name}' has invalid equipment.");
		}

		var equippedSlots = new HashSet<EquipmentSlot>();
		foreach (var equipped in Equipment)
		{
			if (equipped is null
				|| !Enum.IsDefined(equipped.Slot)
				|| equipped.Item is null
				|| string.IsNullOrWhiteSpace(equipped.Item.Id)
				|| !equipped.Item.IsEquippable
				|| equipped.Slot != equipped.Item.Slot
				|| !equippedSlots.Add(equipped.Slot))
			{
				throw new GameActionException($"Character '{Name}' has invalid equipment.");
			}
		}
	}
}
