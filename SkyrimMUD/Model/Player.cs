using System.Text.Json.Serialization;

namespace SkyrimMUD.Model;

public sealed class Player
{
	public string Name { get; set; } = string.Empty;

	public int CurrentRoomId { get; set; }

	public DateTime CreatedAtUtc { get; set; }

	public DateTime? LastLoginAtUtc { get; set; }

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

		if (CurrentRoomId <= 0)
		{
			throw new GameActionException($"Character '{Name}' has an invalid current room id.");
		}
	}
}
