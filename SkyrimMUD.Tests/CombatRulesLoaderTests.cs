using SkyrimMUD.Data;

namespace SkyrimMUD.Tests;

public class CombatRulesLoaderTests
{
	[Fact]
	public void Load_rejects_invalid_combat_rules()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("character-rules.json", """
			{
				"attributes": {
					"baseHealth": 100,
					"healthPerPoint": 10,
					"baseMagicka": 100,
					"magickaPerPoint": 5,
					"baseStamina": 100,
					"staminaPerPoint": 10
				},
				"regeneration": {
					"healthPercentPerMinute": 0,
					"magickaPercentPerMinute": 2,
					"staminaPercentPerMinute": 5
				},
				"offense": {
					"baseAttackPower": 10,
					"baseCriticalChancePercent": 5
				},
				"defense": {
					"baseArmor": 0,
					"baseDefense": 0
				},
				"resistances": {
					"baseMagicResistancePercent": 0,
					"baseFireResistancePercent": 0,
					"baseFrostResistancePercent": 0,
					"baseShockResistancePercent": 0,
					"basePoisonResistancePercent": 0,
					"maximumPercent": 85
				},
				"combat": {
					"attackIntervalSeconds": 0,
					"staminaCostPerAttack": -1,
					"lowStaminaDamageMultiplier": 1.5,
					"baseHitChancePercent": 0,
					"defensePenaltyPerPoint": -1,
					"minimumHitChancePercent": 10,
					"maximumHitChancePercent": 5,
					"armorMitigationPerPointPercent": -1,
					"maximumArmorMitigationPercent": 101,
					"criticalDamageMultiplier": 0.5,
					"playerRecoverySeconds": 0
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error.EndsWith("combat.attackIntervalSeconds must be positive (got 0).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("combat.staminaCostPerAttack cannot be negative (got -1).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("combat.lowStaminaDamageMultiplier must be between 0 and 1 (got 1.5).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("combat.maximumHitChancePercent must be between minimumHitChancePercent and 100 (got 5).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("combat.criticalDamageMultiplier must be at least 1 (got 0.5).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("combat.playerRecoverySeconds must be positive (got 0).", StringComparison.Ordinal));
	}
}
