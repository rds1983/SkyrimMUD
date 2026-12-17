namespace SkyrimMUD.Model;

public sealed class CharacterRules
{
	public required AttributeRules Attributes { get; init; }

	public required RegenerationRules Regeneration { get; init; }

	public required OffenseRules Offense { get; init; }

	public required DefenseRules Defense { get; init; }

	public required ResistanceRules Resistances { get; init; }

	public CombatRules Combat { get; init; } = new();

	public InventoryRules Inventory { get; init; } = new();
}

public sealed class AttributeRules
{
	public required int BaseHealth { get; init; }

	public required int HealthPerPoint { get; init; }

	public required int BaseMagicka { get; init; }

	public required int MagickaPerPoint { get; init; }

	public required int BaseStamina { get; init; }

	public required int StaminaPerPoint { get; init; }
}

public sealed class RegenerationRules
{
	public required double HealthPercentPerMinute { get; init; }

	public required double MagickaPercentPerMinute { get; init; }

	public required double StaminaPercentPerMinute { get; init; }
}

public sealed class OffenseRules
{
	public required int BaseAttackPower { get; init; }

	public required double BaseCriticalChancePercent { get; init; }
}

public sealed class DefenseRules
{
	public required int BaseArmor { get; init; }

	public required int BaseDefense { get; init; }
}

public sealed class ResistanceRules
{
	public required double BaseMagicResistancePercent { get; init; }

	public required double BaseFireResistancePercent { get; init; }

	public required double BaseFrostResistancePercent { get; init; }

	public required double BaseShockResistancePercent { get; init; }

	public required double BasePoisonResistancePercent { get; init; }

	public required double MaximumPercent { get; init; }
}
