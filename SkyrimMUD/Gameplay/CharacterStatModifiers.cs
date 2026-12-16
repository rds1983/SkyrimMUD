namespace SkyrimMUD.Gameplay;

public sealed class CharacterStatModifiers
{
	public int BonusHealth { get; set; }

	public int BonusMagicka { get; set; }

	public int BonusStamina { get; set; }

	public double BonusHealthRegenPercentPerMinute { get; set; }

	public double BonusMagickaRegenPercentPerMinute { get; set; }

	public double BonusStaminaRegenPercentPerMinute { get; set; }

	public int BonusAttackPower { get; set; }

	public double BonusCriticalChancePercent { get; set; }

	public int BonusArmor { get; set; }

	public int BonusDefense { get; set; }

	public double BonusMagicResistancePercent { get; set; }

	public double BonusFireResistancePercent { get; set; }

	public double BonusFrostResistancePercent { get; set; }

	public double BonusShockResistancePercent { get; set; }

	public double BonusPoisonResistancePercent { get; set; }
}
