using System.Text.Json.Serialization;
using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public abstract class Creature
{
	private int _currentHealth;

	public virtual string Name { get; set; } = string.Empty;

	public int Gold { get; set; }

	public Inventory Inventory { get; set; } = new();

	public List<EquippedItem> Equipment { get; set; } = [];

	[JsonConverter(typeof(RoomRefConverter))]
	[JsonPropertyName("currentRoomId")]
	public Room? CurrentRoom { get; set; }

	[JsonIgnore]
	public bool IsInWorld => CurrentRoom is not null;

	public abstract int MaxHealth { get; }

	public virtual int CurrentHealth
	{
		get => _currentHealth;
		set => _currentHealth = Math.Max(0, value);
	}

	[JsonIgnore]
	public bool IsAlive => CurrentHealth > 0;

	[JsonIgnore]
	public DateTimeOffset? NextAttackAt { get; internal set; }

	[JsonIgnore]
	public DateTimeOffset? DiedAt { get; internal set; }

	[JsonIgnore]
	public virtual string LookDescription => string.Empty;

	[JsonIgnore]
	public virtual string HealthDescription
	{
		get
		{
			if (!IsAlive)
			{
				return "dead";
			}

			var max = MaxHealth;
			var fraction = max <= 0 ? 1.0 : (double)CurrentHealth / max;
			return fraction switch
			{
				>= 0.95 => "in excellent condition",
				>= 0.75 => "scratched",
				>= 0.5 => "wounded",
				>= 0.25 => "badly wounded",
				_ => "near death"
			};
		}
	}

	public virtual void MoveTo(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);
		CurrentRoom = room;
	}

	public virtual void LeaveWorld()
	{
		CurrentRoom = null;
	}

	public void TakeDamage(int amount)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException(nameof(amount));
		}

		CurrentHealth = Math.Max(0, CurrentHealth - amount);
	}

	public virtual void RestoreHealth()
	{
		CurrentHealth = MaxHealth;
		DiedAt = null;
	}

	public virtual string GetRoomDescription()
	{
		return Name;
	}

	public virtual bool MatchesKeyword(string keyword)
	{
		if (string.IsNullOrWhiteSpace(keyword))
		{
			return false;
		}

		var query = keyword.Trim();
		if (Name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}

		foreach (var word in Name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
		{
			if (word.StartsWith(query, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}

		return false;
	}

	public static Creature? FindByKeyword(IEnumerable<Creature> creatures, string keyword)
	{
		ArgumentNullException.ThrowIfNull(creatures);
		if (string.IsNullOrWhiteSpace(keyword))
		{
			return null;
		}

		foreach (var creature in creatures)
		{
			if (creature is not null && creature.MatchesKeyword(keyword))
			{
				return creature;
			}
		}

		return null;
	}
}
