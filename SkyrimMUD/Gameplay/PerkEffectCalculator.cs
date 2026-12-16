using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public static class PerkEffectCalculator
{
	public static IReadOnlySet<string> SupportedEffectTypes { get; } = new HashSet<string>(StringComparer.Ordinal)
	{
		"max-health",
		"max-magicka",
		"max-stamina",
		"health-regen-percent-per-minute",
		"magicka-regen-percent-per-minute",
		"stamina-regen-percent-per-minute",
		"attack-power",
		"critical-chance-percent",
		"armor",
		"defense",
		"magic-resistance-percent",
		"fire-resistance-percent",
		"frost-resistance-percent",
		"shock-resistance-percent",
		"poison-resistance-percent"
	};

	public static bool IsSupportedEffectType(string? type)
	{
		return !string.IsNullOrWhiteSpace(type) && SupportedEffectTypes.Contains(type);
	}

	public static CharacterStatModifiers CalculateModifiers(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);
		return CalculateModifiers(player.Perks);
	}

	public static CharacterStatModifiers CalculateModifiers(
		IReadOnlyDictionary<string, PlayerPerk> learnedPerks)
	{
		ArgumentNullException.ThrowIfNull(learnedPerks);

		var modifiers = new CharacterStatModifiers();
		foreach (var pair in learnedPerks.OrderBy(pair => pair.Key, StringComparer.Ordinal))
		{
			var entry = pair.Value;
			if (entry is null || entry.Rank <= 0)
			{
				continue;
			}

			if (entry.Perk is null || string.IsNullOrWhiteSpace(entry.Perk.Id))
			{
				throw new GameActionException($"Learned perk '{pair.Key}' has no perk definition.");
			}

			if (entry.Rank > entry.Perk.Ranks.Count)
			{
				throw new GameActionException($"Perk '{entry.Perk.Name}' does not have rank {entry.Rank}.");
			}

			var rankDefinition = entry.Perk.Ranks[entry.Rank - 1];
			foreach (var effect in rankDefinition.Effects)
			{
				ApplyEffect(modifiers, effect);
			}
		}

		return modifiers;
	}

	private static void ApplyEffect(CharacterStatModifiers modifiers, PerkEffectDefinition effect)
	{
		switch (effect.Type)
		{
			case "max-health":
				modifiers.BonusHealth += ToInt(effect.Value);
				break;
			case "max-magicka":
				modifiers.BonusMagicka += ToInt(effect.Value);
				break;
			case "max-stamina":
				modifiers.BonusStamina += ToInt(effect.Value);
				break;
			case "health-regen-percent-per-minute":
				modifiers.BonusHealthRegenPercentPerMinute += effect.Value;
				break;
			case "magicka-regen-percent-per-minute":
				modifiers.BonusMagickaRegenPercentPerMinute += effect.Value;
				break;
			case "stamina-regen-percent-per-minute":
				modifiers.BonusStaminaRegenPercentPerMinute += effect.Value;
				break;
			case "attack-power":
				modifiers.BonusAttackPower += ToInt(effect.Value);
				break;
			case "critical-chance-percent":
				modifiers.BonusCriticalChancePercent += effect.Value;
				break;
			case "armor":
				modifiers.BonusArmor += ToInt(effect.Value);
				break;
			case "defense":
				modifiers.BonusDefense += ToInt(effect.Value);
				break;
			case "magic-resistance-percent":
				modifiers.BonusMagicResistancePercent += effect.Value;
				break;
			case "fire-resistance-percent":
				modifiers.BonusFireResistancePercent += effect.Value;
				break;
			case "frost-resistance-percent":
				modifiers.BonusFrostResistancePercent += effect.Value;
				break;
			case "shock-resistance-percent":
				modifiers.BonusShockResistancePercent += effect.Value;
				break;
			case "poison-resistance-percent":
				modifiers.BonusPoisonResistancePercent += effect.Value;
				break;
			default:
				throw new GameActionException($"Unsupported perk effect type '{effect.Type}'.");
		}
	}

	private static int ToInt(double value)
	{
		return (int)Math.Round(value, MidpointRounding.AwayFromZero);
	}
}
