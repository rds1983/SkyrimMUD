using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class CharacterStatsTests
{
	[Fact]
	public void Derive_uses_loaded_json_rules_for_baseline()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);

		var stats = CharacterStatsCalculator.Derive(data.CharacterRules, new CharacterAttributePoints());

		Assert.Equal(120, stats.MaxHealth);
		Assert.Equal(80, stats.MaxMagicka);
		Assert.Equal(90, stats.MaxStamina);
		Assert.Equal(1d, stats.HealthRegenerationPercentPerMinute);
		Assert.Equal(3d, stats.MagickaRegenerationPercentPerMinute);
		Assert.Equal(6d, stats.StaminaRegenerationPercentPerMinute);
		Assert.Equal(11, stats.AttackPower);
		Assert.Equal(5d, stats.CriticalChancePercent);
		Assert.Equal(5, stats.Armor);
		Assert.Equal(2, stats.Defense);
		Assert.Equal(5d, stats.MagicResistancePercent);
		Assert.Equal(10d, stats.FireResistancePercent);
		Assert.Equal(0d, stats.FrostResistancePercent);
		Assert.Equal(-5d, stats.ShockResistancePercent);
		Assert.Equal(0d, stats.PoisonResistancePercent);
	}

	[Fact]
	public void Derive_applies_attribute_points()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var points = new CharacterAttributePoints
		{
			Health = 2,
			Magicka = 3,
			Stamina = 4
		};

		var stats = CharacterStatsCalculator.Derive(data.CharacterRules, points);

		Assert.Equal(144, stats.MaxHealth);
		Assert.Equal(104, stats.MaxMagicka);
		Assert.Equal(126, stats.MaxStamina);
		Assert.Equal(11, stats.AttackPower);
	}

	[Fact]
	public void Derive_applies_modifiers_and_caps()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var modifiers = new CharacterStatModifiers
		{
			BonusHealth = 15,
			BonusMagicka = 5,
			BonusStamina = -10,
			BonusHealthRegenPercentPerMinute = 2,
			BonusMagickaRegenPercentPerMinute = -3.5,
			BonusStaminaRegenPercentPerMinute = 1,
			BonusAttackPower = -20,
			BonusCriticalChancePercent = 120,
			BonusArmor = 20,
			BonusDefense = 4,
			BonusMagicResistancePercent = 10,
			BonusFireResistancePercent = 90,
			BonusFrostResistancePercent = -15,
			BonusShockResistancePercent = 5,
			BonusPoisonResistancePercent = 80
		};

		var stats = CharacterStatsCalculator.Derive(data.CharacterRules, new CharacterAttributePoints(), modifiers);

		Assert.Equal(135, stats.MaxHealth);
		Assert.Equal(85, stats.MaxMagicka);
		Assert.Equal(80, stats.MaxStamina);
		Assert.Equal(3d, stats.HealthRegenerationPercentPerMinute);
		Assert.Equal(0d, stats.MagickaRegenerationPercentPerMinute);
		Assert.Equal(7d, stats.StaminaRegenerationPercentPerMinute);
		Assert.Equal(0, stats.AttackPower);
		Assert.Equal(100d, stats.CriticalChancePercent);
		Assert.Equal(25, stats.Armor);
		Assert.Equal(6, stats.Defense);
		Assert.Equal(15d, stats.MagicResistancePercent);
		Assert.Equal(80d, stats.FireResistancePercent);
		Assert.Equal(-15d, stats.FrostResistancePercent);
		Assert.Equal(0d, stats.ShockResistancePercent);
		Assert.Equal(80d, stats.PoisonResistancePercent);
	}

	[Fact]
	public void Derive_applies_equipment_modifiers()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var player = new Player();
		player.Equipment.Add(new EquippedItem(EquipmentSlot.Weapon, new ItemDefinition
		{
			Id = "test-blade",
			Slot = EquipmentSlot.Weapon,
			AttackPower = 5
		}));
		player.Equipment.Add(new EquippedItem(EquipmentSlot.Chest, new ItemDefinition
		{
			Id = "test-cuirass",
			Slot = EquipmentSlot.Chest,
			Armor = 5,
			Defense = 2,
			MaxHealth = 10,
			MaxMagicka = 5,
			MaxStamina = 7,
			CriticalChancePercent = 3
		}));

		var stats = CharacterStatsCalculator.Derive(data.CharacterRules, player);

		Assert.Equal(16, stats.AttackPower);
		Assert.Equal(8d, stats.CriticalChancePercent);
		Assert.Equal(10, stats.Armor);
		Assert.Equal(4, stats.Defense);
		Assert.Equal(130, stats.MaxHealth);
		Assert.Equal(85, stats.MaxMagicka);
		Assert.Equal(97, stats.MaxStamina);
	}

	[Fact]
	public void Derive_rejects_negative_attribute_points()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var points = new CharacterAttributePoints { Health = -1 };

		Assert.Throws<GameActionException>(
			() => CharacterStatsCalculator.Derive(data.CharacterRules, points));
	}
}
