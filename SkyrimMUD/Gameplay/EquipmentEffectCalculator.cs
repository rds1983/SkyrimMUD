using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public static class EquipmentEffectCalculator
{
	public static CharacterStatModifiers CalculateModifiers(IEnumerable<EquippedItem>? equipment)
	{
		var modifiers = new CharacterStatModifiers();
		AddModifiers(modifiers, equipment);
		return modifiers;
	}

	public static void AddModifiers(
		CharacterStatModifiers modifiers,
		IEnumerable<EquippedItem>? equipment)
	{
		ArgumentNullException.ThrowIfNull(modifiers);
		if (equipment is null)
		{
			return;
		}

		foreach (var equipped in equipment)
		{
			var item = equipped?.Item;
			if (item is null)
			{
				continue;
			}

			modifiers.BonusArmor += item.Armor;
			modifiers.BonusAttackPower += item.AttackPower;
			modifiers.BonusDefense += item.Defense;
			modifiers.BonusHealth += item.MaxHealth;
			modifiers.BonusMagicka += item.MaxMagicka;
			modifiers.BonusStamina += item.MaxStamina;
			modifiers.BonusCriticalChancePercent += item.CriticalChancePercent;
		}
	}
}
