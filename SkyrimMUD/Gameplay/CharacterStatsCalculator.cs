using SkyrimMUD.Model;
namespace SkyrimMUD.Gameplay;

public static class CharacterStatsCalculator
{
	public static CharacterStats Derive(CharacterRules rules, Player player)
	{
		ArgumentNullException.ThrowIfNull(rules);
		ArgumentNullException.ThrowIfNull(player);

		var modifiers = PerkEffectCalculator.CalculateModifiers(player);
		EquipmentEffectCalculator.AddModifiers(modifiers, player.Equipment);
		return Derive(rules, player.AttributePoints, modifiers);
	}

	public static CharacterStats Derive(
		CharacterRules rules,
		CharacterAttributePoints attributePoints,
		CharacterStatModifiers? modifiers = null)
	{
		ArgumentNullException.ThrowIfNull(rules);
		ArgumentNullException.ThrowIfNull(attributePoints);
		attributePoints.Validate();
		modifiers ??= new CharacterStatModifiers();

		var attributes = rules.Attributes;
		var regeneration = rules.Regeneration;
		var offense = rules.Offense;
		var defense = rules.Defense;
		var resistances = rules.Resistances;

		return new CharacterStats
		{
			MaxHealth = Math.Max(1, attributes.BaseHealth + attributePoints.Health * attributes.HealthPerPoint + modifiers.BonusHealth),
			MaxMagicka = Math.Max(1, attributes.BaseMagicka + attributePoints.Magicka * attributes.MagickaPerPoint + modifiers.BonusMagicka),
			MaxStamina = Math.Max(1, attributes.BaseStamina + attributePoints.Stamina * attributes.StaminaPerPoint + modifiers.BonusStamina),
			HealthRegenerationPercentPerMinute = Math.Max(0d, regeneration.HealthPercentPerMinute + modifiers.BonusHealthRegenPercentPerMinute),
			MagickaRegenerationPercentPerMinute = Math.Max(0d, regeneration.MagickaPercentPerMinute + modifiers.BonusMagickaRegenPercentPerMinute),
			StaminaRegenerationPercentPerMinute = Math.Max(0d, regeneration.StaminaPercentPerMinute + modifiers.BonusStaminaRegenPercentPerMinute),
			AttackPower = Math.Max(0, offense.BaseAttackPower + modifiers.BonusAttackPower),
			CriticalChancePercent = Math.Clamp(offense.BaseCriticalChancePercent + modifiers.BonusCriticalChancePercent, 0d, 100d),
			Armor = Math.Max(0, defense.BaseArmor + modifiers.BonusArmor),
			Defense = Math.Max(0, defense.BaseDefense + modifiers.BonusDefense),
			MagicResistancePercent = Math.Min(resistances.MaximumPercent, resistances.BaseMagicResistancePercent + modifiers.BonusMagicResistancePercent),
			FireResistancePercent = Math.Min(resistances.MaximumPercent, resistances.BaseFireResistancePercent + modifiers.BonusFireResistancePercent),
			FrostResistancePercent = Math.Min(resistances.MaximumPercent, resistances.BaseFrostResistancePercent + modifiers.BonusFrostResistancePercent),
			ShockResistancePercent = Math.Min(resistances.MaximumPercent, resistances.BaseShockResistancePercent + modifiers.BonusShockResistancePercent),
			PoisonResistancePercent = Math.Min(resistances.MaximumPercent, resistances.BasePoisonResistancePercent + modifiers.BonusPoisonResistancePercent)
		};
	}
}
