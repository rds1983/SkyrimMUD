using SkyrimMUD.Data;

namespace SkyrimMUD.Tests;

public class MobileDataLoaderTests
{
	private const string AreaWithSpawn = """
		{
			"id": "test-area",
			"name": "Test Area",
			"roomIdRange": { "min": 1, "max": 100 },
			"rooms": [
				{ "id": 1, "name": "Den", "description": "A den.", "mobileSpawns": [ "test-wolf" ] }
			]
		}
		""";

	[Fact]
	public void Load_resolves_mobile_skills_and_room_spawn_references()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.WriteValidMobiles();
		dataDirectory.Write("world/areas/test-area.json", AreaWithSpawn);

		var data = GameDataLoader.Load(dataDirectory.Root);

		var mobile = Assert.Single(data.Mobiles).Value;
		Assert.Equal("test-wolf", mobile.Id);
		Assert.Equal("test wolf", mobile.Name);
		Assert.Equal(1, mobile.Level);
		Assert.Equal(50, mobile.MaxHealth);
		Assert.Equal(5, mobile.MinDamage);
		Assert.Equal(5, mobile.MaxDamage);
		Assert.Equal(3, mobile.AttackIntervalSeconds);
		Assert.Equal(0, mobile.AggroRange);
		Assert.Equal(2, mobile.LeashRange);
		Assert.Equal(5d, mobile.CriticalChancePercent);
		Assert.Equal(40, mobile.ExperienceReward);
		Assert.Equal("wolf-pelt", Assert.Single(mobile.Loot));
		var skill = Assert.Single(mobile.Skills);
		Assert.Same(data.Skills["one-handed"], skill.Skill);
		Assert.Equal(5, skill.Level);

		var room = data.Rooms[1];
		var slot = Assert.Single(room.MobileSpawns);
		Assert.Equal("test-wolf", slot.Mobile.Id);
		Assert.Same(mobile, slot.Mobile);
		Assert.Same(room, slot.Room);
		Assert.True(slot.IsEmpty);
	}

	[Fact]
	public void Load_without_mobiles_file_has_no_mobile_templates()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Empty(data.Mobiles);
	}

	[Fact]
	public void Load_reports_invalid_mobile_definitions()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Mobiles/invalid.json", """
			{
				"id": "Bad Id",
				"name": "",
				"description": "",
				"level": 0,
				"maxHealth": 0,
				"armor": -1,
				"defense": -1,
				"minDamage": -1,
				"maxDamage": -2,
				"attackIntervalSeconds": 0,
				"aggroRange": 2,
				"leashRange": 1,
				"skills": [ { "skill": "", "level": -1 } ],
				"loot": [ "" ]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error.Contains("id must contain only lowercase letters", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("name is required and cannot be blank.", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("level must be positive (got 0).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("maxHealth must be positive (got 0).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("leashRange must be greater than or equal to aggroRange (2).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.Contains("skill is required and cannot be blank", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("loot[0] cannot be blank.", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_unknown_skill_reference_in_mobile()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Mobiles/test-wolf.json", """
			{
				"id": "test-wolf",
				"name": "test wolf",
				"description": "A wolf.",
				"level": 1,
				"maxHealth": 10,
				"armor": 0,
				"defense": 0,
				"minDamage": 1,
				"maxDamage": 1,
				"attackIntervalSeconds": 1,
				"aggroRange": 0,
				"leashRange": 0,
				"skills": [ { "skill": "missing-skill", "level": 5 } ],
				"loot": []
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("Mobiles/test-wolf.json: mobile 'test-wolf': skill 'missing-skill' references unknown skill.", error);
	}

	[Fact]
	public void Load_reports_unknown_mobile_spawn_reference()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.WriteValidMobiles();
		dataDirectory.Write("world/areas/test-area.json", """
			{
				"id": "test-area",
				"name": "Test Area",
				"roomIdRange": { "min": 1, "max": 100 },
				"rooms": [
					{ "id": 1, "name": "Den", "description": "A den.", "mobileSpawns": [ "missing-mobile" ] }
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("world/areas/test-area.json: room 1: mobile spawn references unknown mobile 'missing-mobile'.", error);
	}

	[Fact]
	public void Load_combines_separate_mobile_files_and_rejects_duplicate_ids()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.WriteValidMobiles();
		const string secondMobile = """
			{
				"id": "second-wolf",
				"name": "second wolf",
				"description": "Another wolf.",
				"level": 1,
				"maxHealth": 20,
				"armor": 0,
				"defense": 0,
				"minDamage": 1,
				"maxDamage": 2,
				"attackIntervalSeconds": 1,
				"aggroRange": 0,
				"leashRange": 0,
				"skills": [],
				"loot": []
			}
			""";
		dataDirectory.Write("Mobiles/second-wolf.json", secondMobile);

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(2, data.Mobiles.Count);
		Assert.Contains("test-wolf", data.Mobiles.Keys);
		Assert.Contains("second-wolf", data.Mobiles.Keys);

		dataDirectory.Write("Mobiles/z-duplicate.json", secondMobile.Replace("\"second-wolf\"", "\"test-wolf\"", StringComparison.Ordinal));
		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));
		var error = Assert.Single(exception.Errors);
		Assert.Equal("Mobiles/z-duplicate.json: mobile 'test-wolf': duplicate mobile id 'test-wolf'.", error);
	}

	[Fact]
	public void Load_reports_invalid_area_repop_period()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("world/areas/test-area.json", """
			{
				"id": "test-area",
				"name": "Test Area",
				"roomIdRange": { "min": 1, "max": 100 },
				"repopPeriodSeconds": 0,
				"rooms": [
					{ "id": 1, "name": "Den", "description": "A den." }
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("world/areas/test-area.json: area 'test-area': repopPeriodSeconds must be positive (got 0).", error);
	}

	[Fact]
	public void Load_reports_invalid_mobile_combat_rewards()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Mobiles/test-wolf.json", """
			{
				"id": "test-wolf",
				"name": "test wolf",
				"description": "A wolf.",
				"level": 1,
				"maxHealth": 10,
				"armor": 0,
				"defense": 0,
				"minDamage": 1,
				"maxDamage": 1,
				"attackIntervalSeconds": 1,
				"aggroRange": 0,
				"leashRange": 0,
				"criticalChancePercent": 101,
				"experienceReward": -1,
				"skills": [],
				"loot": []
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error.EndsWith("criticalChancePercent must be between 0 and 100 (got 101).", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("experienceReward cannot be negative (got -1).", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_malformed_mobiles_file()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Mobiles/test-wolf.json", "{ not valid json");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("Mobiles/test-wolf.json: Invalid JSON:", error);
	}
}
