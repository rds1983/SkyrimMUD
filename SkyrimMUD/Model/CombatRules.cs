namespace SkyrimMUD.Model;

public sealed class CombatRules
{
	public int AttackIntervalSeconds { get; init; } = 2;

	public int StaminaCostPerAttack { get; init; } = 10;

	public double LowStaminaDamageMultiplier { get; init; } = 0.5;

	public int BaseHitChancePercent { get; init; } = 75;

	public int DefensePenaltyPerPoint { get; init; } = 2;

	public int MinimumHitChancePercent { get; init; } = 5;

	public int MaximumHitChancePercent { get; init; } = 95;

	public double ArmorMitigationPerPointPercent { get; init; } = 2;

	public double MaximumArmorMitigationPercent { get; init; } = 80;

	public double CriticalDamageMultiplier { get; init; } = 2;

	public int PlayerRecoverySeconds { get; init; } = 5;
}
