using SkyrimMUD.Data;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class ItemDataLoaderTests
{
	[Fact]
	public void Load_resolves_item_skill_and_loot_entry_references()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();

		var data = GameDataLoader.Load(dataDirectory.Root);

		var sword = data.Items["test-sword"];
		Assert.Equal(EquipmentSlot.Weapon, sword.Slot);
		Assert.Equal(5, sword.AttackPower);
		Assert.Same(data.Skills["one-handed"], sword.RequiredSkill);
		Assert.Equal(2, sword.RequiredSkillLevel);

		var table = data.LootTables["wolf-pelt"];
		var entry = Assert.Single(table.Entries);
		Assert.Same(data.Items["wolf-pelt"], entry.Item);
		Assert.Equal(1, entry.MinCount);
		Assert.Equal(1, entry.MaxCount);
		Assert.Equal(100d, entry.ChancePercent);
	}

	[Fact]
	public void Load_reports_invalid_item_and_loot_table_definitions()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Items/invalid.json", """
			{
				"id": "Bad Id",
				"name": "",
				"description": "",
				"armor": -1,
				"attackPower": -1,
				"defense": -1,
				"maxHealth": -1,
				"maxMagicka": -1,
				"maxStamina": -1,
				"criticalChancePercent": 101,
				"requiredLevel": 0,
				"requiredSkillLevel": 2,
				"weight": -1,
				"value": -1,
				"maxStack": 0
			}
			""");
		dataDirectory.Write("LootTables/invalid.json", """
			{
				"id": "Bad Table",
				"goldMin": 5,
				"goldMax": 2,
				"entries": [
					{
						"item": "",
						"minCount": 0,
						"maxCount": 0,
						"chancePercent": 101
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error.Contains("id must contain only lowercase letters", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("name is required and cannot be blank.", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("armor cannot be negative (got -1).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("criticalChancePercent must be between 0 and 100 (got 101).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("requiredLevel must be positive (got 0).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("requiredSkillLevel requires requiredSkill.", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("maxStack must be positive (got 0).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("goldMax must be greater than or equal to goldMin (got 5-2).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("minCount must be positive (got 0).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("chancePercent must be between 0 and 100 (got 101).", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_invalid_equipment_slot()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Items/invalid-slot.json", """
			{
				"id": "bad-slot",
				"name": "bad slot",
				"description": "Uses an unknown equipment slot.",
				"slot": "hat"
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(
			exception.Errors,
			error => error.StartsWith("Items/invalid-slot.json: Invalid JSON:", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_unknown_item_and_loot_references()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Items/bad-skill.json", """
			{
				"id": "bad-skill",
				"name": "bad skill item",
				"description": "References a missing skill.",
				"slot": "weapon",
				"requiredSkill": "missing-skill"
			}
			""");
		dataDirectory.Write("LootTables/bad-item.json", """
			{
				"id": "bad-item",
				"goldMin": 0,
				"goldMax": 0,
				"entries": [
					{ "item": "missing-item", "minCount": 1, "maxCount": 1, "chancePercent": 100 }
				]
			}
			""");
		dataDirectory.Write("Mobiles/bad-loot.json", """
			{
				"id": "bad-loot",
				"name": "bad loot",
				"description": "References a missing loot table.",
				"level": 1,
				"maxHealth": 10,
				"armor": 0,
				"defense": 0,
				"minDamage": 1,
				"maxDamage": 1,
				"attackIntervalSeconds": 1,
				"aggroRange": 0,
				"leashRange": 0,
				"skills": [],
				"loot": [ "missing-table" ]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(
			exception.Errors,
			error => error == "Items/bad-skill.json: item 'bad-skill': requiredSkill 'missing-skill' references unknown skill.");
		Assert.Contains(
			exception.Errors,
			error => error == "LootTables/bad-item.json: loot table 'bad-item': entry item 'missing-item' references unknown item.");
		Assert.Contains(
			exception.Errors,
			error => error == "Mobiles/bad-loot.json: mobile 'bad-loot': loot 'missing-table' references unknown loot table.");
	}
}
