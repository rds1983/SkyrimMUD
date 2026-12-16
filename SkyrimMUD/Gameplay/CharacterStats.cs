namespace SkyrimMUD.Gameplay;

public sealed class CharacterStats
{
	public required int MaxHealth { get; init; }

	public required int MaxMagicka { get; init; }

	public required int MaxStamina { get; init; }

	public required double HealthRegenerationPercentPerMinute { get; init; }

	public required double MagickaRegenerationPercentPerMinute { get; init; }

	public required double StaminaRegenerationPercentPerMinute { get; init; }

	public required int AttackPower { get; init; }

	public required double CriticalChancePercent { get; init; }

	public required int Armor { get; init; }

	public required int Defense { get; init; }

	public required double MagicResistancePercent { get; init; }

	public required double FireResistancePercent { get; init; }

	public required double FrostResistancePercent { get; init; }

	public required double ShockResistancePercent { get; init; }

	public required double PoisonResistancePercent { get; init; }
}
