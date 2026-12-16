using SkyrimMUD.Data;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class GameDataLoaderTests
{
	[Fact]
	public void Load_parses_optional_default_player_reference()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"defaultPlayer": "Hero",
				"server": {
					"host": "127.0.0.1",
					"port": 4000
				}
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.NotNull(data.Config.DefaultPlayer);
		Assert.Equal("Hero", data.Config.DefaultPlayer.Name);
	}

	[Fact]
	public void Load_uses_config_local_overrides_when_present()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.local.json", """
			{
				// Local machine overrides
				"gameName": "Local Game",
				"server": {
					"host": "127.0.0.1",
					"port": 5555,
				},
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal("Local Game", data.Config.GameName);
		Assert.Equal("127.0.0.1", data.Config.Server.Host);
		Assert.Equal(5555, data.Config.Server.Port);
		Assert.Equal(1, data.Config.StartRoom.Id);
		Assert.EndsWith("config.local.json", data.ConfigFileUsed);
	}

	[Fact]
	public void Load_config_local_keeps_omitted_properties()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Base Game",
				"startRoomId": 1,
				"defaultPlayer": "Hero",
				"server": {
					"host": "127.0.0.1",
					"port": 4000
				}
			}
			""");
		dataDirectory.Write("config.local.json", """
			{
				"server": {
					"host": "127.0.0.1",
					"port": 5555
				}
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal("Base Game", data.Config.GameName);
		Assert.Equal("Hero", data.Config.DefaultPlayer?.Name);
		Assert.Equal(1, data.Config.StartRoom.Id);
		Assert.Equal(5555, data.Config.Server.Port);
	}

	[Fact]
	public void Load_config_local_overrides_properties_case_insensitively()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.local.json", """
			{
				"GAMENAME": "Cased Game"
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal("Cased Game", data.Config.GameName);
	}

	[Fact]
	public void Load_config_local_replaces_top_level_object_whole()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.local.json", """
			{
				"server": {
					"port": 5555
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("config.local.json: Invalid JSON:", error);
		Assert.Contains("host", error, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Load_config_local_reports_invalid_json()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.local.json", "{ not valid json");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("config.local.json: Invalid JSON:", error);
	}

	[Fact]
	public void Load_config_local_rejects_non_object()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.local.json", "[]");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("config.local.json: Expected a JSON object.", error);
	}

	[Fact]
	public void Load_config_local_rejects_unknown_properties()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.local.json", """
			{
				"unexpected": true
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("config.local.json: Invalid JSON:", error);
		Assert.Contains("unexpected", error, StringComparison.Ordinal);
	}

	[Fact]
	public void Load_valid_data_returns_config_areas_and_room_index()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal("Test Game", data.Config.GameName);
		Assert.Null(data.Config.DefaultPlayer);
		Assert.Equal("127.0.0.1", data.Config.Server.Host);
		Assert.Equal(4000, data.Config.Server.Port);
		Assert.EndsWith("config.json", data.ConfigFileUsed);

		var area = Assert.Single(data.Areas);
		Assert.Equal("test-area", area.Id);
		Assert.Equal("Test Area", area.Name);
		Assert.Equal(1, area.RoomIdRange.Min);
		Assert.Equal(100, area.RoomIdRange.Max);
		Assert.Equal(7, area.Rooms.Count);
		Assert.Equal(7, data.Rooms.Count);
		Assert.Same(data.Rooms[1], data.Config.StartRoom);

		var hub = data.Rooms[1];
		Assert.Equal(6, hub.Exits.Count);
		Assert.Same(data.Rooms[2], hub.Exits[Direction.West]);
		Assert.Same(data.Rooms[3], hub.Exits[Direction.East]);
		Assert.Same(data.Rooms[4], hub.Exits[Direction.North]);
		Assert.Same(data.Rooms[5], hub.Exits[Direction.South]);
		Assert.Same(data.Rooms[6], hub.Exits[Direction.Up]);
		Assert.Same(data.Rooms[7], hub.Exits[Direction.Down]);
	}

	[Fact]
	public void Load_resolves_exit_references_across_areas()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/area-a.json", """
			{
				"id": "area-a",
				"name": "Area A",
				"roomIdRange": {
					"min": 1,
					"max": 10
				},
				"rooms": [
					{
						"id": 1,
						"name": "Room A",
						"description": "A room.",
						"exits": { "east": 11 }
					}
				]
			}
			""");
		dataDirectory.Write("world/areas/area-b.json", """
			{
				"id": "area-b",
				"name": "Area B",
				"roomIdRange": {
					"min": 11,
					"max": 20
				},
				"rooms": [
					{
						"id": 11,
						"name": "Room B",
						"description": "Another room.",
						"exits": { "west": 1 }
					}
				]
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Same(data.Rooms[11], data.Rooms[1].Exits[Direction.East]);
		Assert.Same(data.Rooms[1], data.Rooms[11].Exits[Direction.West]);
	}

	[Fact]
	public void Load_allows_room_without_exits()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/dead-end.json", """
			{
				"id": "dead-end",
				"name": "Dead End",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": [
					{
						"id": 1,
						"name": "Quiet Room",
						"description": "A quiet dead end."
					}
				]
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Empty(data.Rooms[1].Exits);
	}

	[Fact]
	public void Load_accepts_comments_and_trailing_commas()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				// Game settings
				"gameName": "Test Game",
				"startRoomId": 1,
				"server": {
					"host": "127.0.0.1",
					"port": 4000,
				},
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal("Test Game", data.Config.GameName);
	}

	[Fact]
	public void Load_uses_server_limit_defaults_when_omitted()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(100, data.Config.Server.MaxConnections);
		Assert.Equal(512, data.Config.Server.MaxInputLength);
		Assert.Equal(300, data.Config.Server.IdleTimeoutSeconds);
		Assert.Equal(20, data.Config.Server.MaxCommandsPerSecond);
	}

	[Fact]
	public void Load_reads_server_limit_settings()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"server": {
					"host": "127.0.0.1",
					"port": 4000,
					"maxConnections": 7,
					"maxInputLength": 128,
					"idleTimeoutSeconds": 45,
					"maxCommandsPerSecond": 3
				}
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(7, data.Config.Server.MaxConnections);
		Assert.Equal(128, data.Config.Server.MaxInputLength);
		Assert.Equal(45, data.Config.Server.IdleTimeoutSeconds);
		Assert.Equal(3, data.Config.Server.MaxCommandsPerSecond);
	}

	[Theory]
	[InlineData(1, 1, 0, 1)]
	[InlineData(10000, 4096, 86400, 1000)]
	public void Load_accepts_server_limit_boundaries(
		int maxConnections,
		int maxInputLength,
		int idleTimeoutSeconds,
		int maxCommandsPerSecond)
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", $$"""
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"server": {
					"host": "127.0.0.1",
					"port": 4000,
					"maxConnections": {{maxConnections}},
					"maxInputLength": {{maxInputLength}},
					"idleTimeoutSeconds": {{idleTimeoutSeconds}},
					"maxCommandsPerSecond": {{maxCommandsPerSecond}}
				}
			}
			""");

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(maxConnections, data.Config.Server.MaxConnections);
		Assert.Equal(maxInputLength, data.Config.Server.MaxInputLength);
		Assert.Equal(idleTimeoutSeconds, data.Config.Server.IdleTimeoutSeconds);
		Assert.Equal(maxCommandsPerSecond, data.Config.Server.MaxCommandsPerSecond);
	}

	[Theory]
	[InlineData("maxConnections", 0)]
	[InlineData("maxConnections", 10001)]
	[InlineData("maxInputLength", 0)]
	[InlineData("maxInputLength", 4097)]
	[InlineData("idleTimeoutSeconds", -1)]
	[InlineData("idleTimeoutSeconds", 86401)]
	[InlineData("maxCommandsPerSecond", 0)]
	[InlineData("maxCommandsPerSecond", 1001)]
	public void Load_reports_invalid_server_limits(string field, int value)
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", $$"""
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"server": {
					"host": "127.0.0.1",
					"port": 4000,
					"{{field}}": {{value}}
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith($"config.json: server.{field} must be ", error);
	}

	[Fact]
	public void Load_valid_data_loads_character_rules_and_skills()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(120, data.CharacterRules.Attributes.BaseHealth);
		Assert.Equal(12, data.CharacterRules.Attributes.HealthPerPoint);
		Assert.Equal(80, data.CharacterRules.Attributes.BaseMagicka);
		Assert.Equal(8, data.CharacterRules.Attributes.MagickaPerPoint);
		Assert.Equal(90, data.CharacterRules.Attributes.BaseStamina);
		Assert.Equal(9, data.CharacterRules.Attributes.StaminaPerPoint);
		Assert.Equal(1d, data.CharacterRules.Regeneration.HealthPercentPerMinute);
		Assert.Equal(3d, data.CharacterRules.Regeneration.MagickaPercentPerMinute);
		Assert.Equal(6d, data.CharacterRules.Regeneration.StaminaPercentPerMinute);
		Assert.Equal(11, data.CharacterRules.Offense.BaseAttackPower);
		Assert.Equal(5d, data.CharacterRules.Offense.BaseCriticalChancePercent);
		Assert.Equal(5, data.CharacterRules.Defense.BaseArmor);
		Assert.Equal(2, data.CharacterRules.Defense.BaseDefense);
		Assert.Equal(5d, data.CharacterRules.Resistances.BaseMagicResistancePercent);
		Assert.Equal(10d, data.CharacterRules.Resistances.BaseFireResistancePercent);
		Assert.Equal(-5d, data.CharacterRules.Resistances.BaseShockResistancePercent);
		Assert.Equal(80d, data.CharacterRules.Resistances.MaximumPercent);

		Assert.Equal(2, data.SkillGroups.Count);
		var combat = data.SkillGroups["combat"];
		Assert.Equal("Combat", combat.Name);
		Assert.Equal(2, data.Skills.Count);
		var oneHanded = data.Skills["one-handed"];
		Assert.Equal("One-Handed", oneHanded.Name);
		Assert.Same(combat, oneHanded.Group);
		Assert.Equal("magic", data.Skills["destruction"].Group?.Id);
	}

	[Fact]
	public void Load_reports_missing_character_rules_and_skills_files()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		File.Delete(Path.Combine(dataDirectory.Root, "character-rules.json"));
		File.Delete(Path.Combine(dataDirectory.Root, "skills.json"));

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "character-rules.json: File not found.");
		Assert.Contains(exception.Errors, error => error == "skills.json: File not found.");
	}

	[Fact]
	public void Load_reports_malformed_character_rules_and_skills()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("character-rules.json", "{ not valid json");
		dataDirectory.Write("skills.json", "{ not valid json");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error.StartsWith("character-rules.json: Invalid JSON:", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.StartsWith("skills.json: Invalid JSON:", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_invalid_character_rules()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("character-rules.json", """
			{
				"attributes": {
					"baseHealth": 0,
					"healthPerPoint": 0,
					"baseMagicka": -1,
					"magickaPerPoint": 0,
					"baseStamina": 0,
					"staminaPerPoint": 0
				},
				"regeneration": {
					"healthPercentPerMinute": -1,
					"magickaPercentPerMinute": -1,
					"staminaPercentPerMinute": -1
				},
				"offense": {
					"baseAttackPower": -1,
					"baseCriticalChancePercent": 101
				},
				"defense": {
					"baseArmor": -1,
					"baseDefense": -1
				},
				"resistances": {
					"baseMagicResistancePercent": -101,
					"baseFireResistancePercent": 101,
					"baseFrostResistancePercent": 0,
					"baseShockResistancePercent": 0,
					"basePoisonResistancePercent": 0,
					"maximumPercent": 101
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "character-rules.json: attributes.baseHealth must be positive (got 0).");
		Assert.Contains(exception.Errors, error => error == "character-rules.json: regeneration.healthPercentPerMinute cannot be negative (got -1).");
		Assert.Contains(exception.Errors, error => error == "character-rules.json: offense.baseCriticalChancePercent must be between 0 and 100 (got 101).");
		Assert.Contains(exception.Errors, error => error == "character-rules.json: resistances.baseMagicResistancePercent must be between -100 and 100 (got -101).");
		Assert.Contains(exception.Errors, error => error == "character-rules.json: resistances.maximumPercent must be between 0 and 100 (got 101).");
	}

	[Fact]
	public void Load_reports_invalid_skill_definitions_and_groups()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("skills.json", """
			{
				"groups": [
					{ "id": "combat", "name": "Combat" },
					{ "id": "combat", "name": "Duplicate" },
					{ "id": "Bad Id", "name": "" }
				],
				"skills": [
					{ "id": "one-handed", "name": "One-Handed", "group": "combat" },
					{ "id": "one-handed", "name": "Duplicate", "group": "combat" },
					{ "id": "Bad Id", "name": "", "group": "" }
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "skills.json: group 'combat': duplicate group id 'combat'.");
		Assert.Contains(exception.Errors, error => error == "skills.json: skill 'one-handed': duplicate skill id 'one-handed'.");
		Assert.Contains(exception.Errors, error => error.Contains("id must contain only lowercase letters", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("name is required and cannot be blank.", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.EndsWith("group is required and cannot be blank.", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_empty_skill_catalogue()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("skills.json", """
			{
				"groups": [],
				"skills": []
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "skills.json: groups must contain at least one group.");
		Assert.Contains(exception.Errors, error => error == "skills.json: skills must contain at least one skill.");
	}

	[Fact]
	public void Load_reports_unknown_skill_group_reference()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("skills.json", """
			{
				"groups": [
					{ "id": "combat", "name": "Combat" },
					{ "id": "magic", "name": "Magic" }
				],
				"skills": [
					{ "id": "one-handed", "name": "One-Handed", "group": "combat" },
					{ "id": "destruction", "name": "Destruction", "group": "magic" },
					{ "id": "lost-skill", "name": "Lost Skill", "group": "missing" }
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("skills.json: skill 'lost-skill' references unknown group 'missing'.", error);
	}

	[Fact]
	public void Load_valid_data_loads_progression_rules()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(1, data.ProgressionRules.Skills.StartingLevel);
		Assert.Equal(100, data.ProgressionRules.Skills.MaximumLevel);
		Assert.Equal(100, data.ProgressionRules.Skills.BaseCost);
		Assert.Equal(50, data.ProgressionRules.Skills.CostIncreasePerLevel);
		Assert.Equal(1, data.ProgressionRules.Leveling.StartingLevel);
		Assert.Equal(1, data.ProgressionRules.Leveling.ProgressPerSkillIncrease);
		Assert.Equal(2, data.ProgressionRules.Leveling.BaseProgressRequired);
		Assert.Equal(1, data.ProgressionRules.Leveling.ProgressRequiredIncreasePerLevel);
	}

	[Fact]
	public void Load_reports_missing_progression_rules_file()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		File.Delete(Path.Combine(dataDirectory.Root, "progression-rules.json"));

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "progression-rules.json: File not found.");
	}

	[Fact]
	public void Load_reports_malformed_progression_rules()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("progression-rules.json", "{ not valid json");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error.StartsWith("progression-rules.json: Invalid JSON:", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_invalid_progression_rules()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("progression-rules.json", """
			{
				"skills": {
					"startingLevel": 0,
					"maximumLevel": 0,
					"baseCost": 0,
					"costIncreasePerLevel": -1
				},
				"leveling": {
					"startingLevel": 0,
					"progressPerSkillIncrease": 0,
					"baseProgressRequired": 0,
					"progressRequiredIncreasePerLevel": -1
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "progression-rules.json: skills.startingLevel must be positive (got 0).");
		Assert.Contains(exception.Errors, error => error == "progression-rules.json: skills.maximumLevel must be greater than skills.startingLevel (got 0-0).");
		Assert.Contains(exception.Errors, error => error == "progression-rules.json: skills.baseCost must be positive (got 0).");
		Assert.Contains(exception.Errors, error => error == "progression-rules.json: skills.costIncreasePerLevel cannot be negative (got -1).");
		Assert.Contains(exception.Errors, error => error == "progression-rules.json: leveling.startingLevel must be positive (got 0).");
		Assert.Contains(exception.Errors, error => error == "progression-rules.json: leveling.progressPerSkillIncrease must be positive (got 0).");
		Assert.Contains(exception.Errors, error => error == "progression-rules.json: leveling.baseProgressRequired must be positive (got 0).");
		Assert.Contains(exception.Errors, error => error == "progression-rules.json: leveling.progressRequiredIncreasePerLevel cannot be negative (got -1).");
	}

	[Fact]
	public void Load_valid_data_loads_and_resolves_perks()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();

		var data = GameDataLoader.Load(dataDirectory.Root);

		Assert.Equal(2, data.Perks.Count);
		var weaponMastery = data.Perks["weapon-mastery"];
		Assert.Equal("Weapon Mastery", weaponMastery.Name);
		Assert.Equal("one-handed", weaponMastery.Skill?.Id);
		Assert.Equal(2, weaponMastery.Ranks.Count);
		Assert.Equal(20, weaponMastery.Ranks[0].SkillRequirement);
		Assert.Equal(1, weaponMastery.Ranks[0].Cost);
		Assert.Equal("attack-power", weaponMastery.Ranks[0].Effects[0].Type);
		Assert.Equal(4d, weaponMastery.Ranks[0].Effects[0].Value);
		Assert.Equal(2, weaponMastery.Ranks[1].Cost);

		var destructionMastery = data.Perks["destruction-mastery"];
		Assert.Equal("destruction", destructionMastery.Skill?.Id);
		var prerequisite = Assert.Single(destructionMastery.Ranks[0].Prerequisites);
		Assert.Equal("weapon-mastery", prerequisite.Perk?.Id);
		Assert.Equal(1, prerequisite.Rank);
		Assert.Same(weaponMastery, prerequisite.Perk);
		Assert.Equal("max-magicka", destructionMastery.Ranks[0].Effects[0].Type);
	}

	[Fact]
	public void Load_reports_missing_perks_file()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		File.Delete(Path.Combine(dataDirectory.Root, "perks.json"));

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "perks.json: File not found.");
	}

	[Fact]
	public void Load_reports_malformed_perks_json()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("perks.json", "{ not valid json");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error.StartsWith("perks.json: Invalid JSON:", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_invalid_perk_definitions()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("perks.json", """
			{
				"perks": [
					{
						"id": "weapon-mastery",
						"name": "Weapon Mastery",
						"description": "Desc",
						"skill": "one-handed",
						"ranks": [
							{ "rank": 2, "skillRequirement": -1, "cost": 0, "effects": [] }
						]
					},
					{
						"id": "weapon-mastery",
						"name": "",
						"description": "",
						"skill": "",
						"ranks": []
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'weapon-mastery' rank 1: rank must be 1 (got 2).");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'weapon-mastery' rank 1: skillRequirement cannot be negative (got -1).");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'weapon-mastery' rank 1: cost must be positive (got 0).");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'weapon-mastery' rank 1: effects must contain at least one effect.");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'weapon-mastery': duplicate perk id 'weapon-mastery'.");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'weapon-mastery': name is required and cannot be blank.");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'weapon-mastery': ranks must contain at least one rank.");
	}

	[Fact]
	public void Load_reports_unknown_perk_effect_type()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("perks.json", """
			{
				"perks": [
					{
						"id": "strange-perk",
						"name": "Strange Perk",
						"description": "Desc",
						"skill": "one-handed",
						"ranks": [
							{ "rank": 1, "skillRequirement": 20, "cost": 1, "effects": [ { "type": "teleport", "value": 5 } ] }
						]
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("perks.json: perk 'strange-perk' rank 1: effects[0] has unknown type 'teleport'.", error);
	}

	[Fact]
	public void Load_reports_broken_perk_references()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("perks.json", """
			{
				"perks": [
					{
						"id": "weapon-mastery",
						"name": "Weapon Mastery",
						"description": "Desc",
						"skill": "one-handed",
						"ranks": [
							{ "rank": 1, "skillRequirement": 20, "cost": 1, "effects": [ { "type": "attack-power", "value": 4 } ] }
						]
					},
					{
						"id": "perk-a",
						"name": "Perk A",
						"description": "Desc",
						"skill": "missing-skill",
						"ranks": [
							{ "rank": 1, "skillRequirement": 20, "cost": 1, "prerequisites": [ { "perk": "missing-perk", "rank": 1 } ], "effects": [ { "type": "armor", "value": 5 } ] }
						]
					},
					{
						"id": "perk-b",
						"name": "Perk B",
						"description": "Desc",
						"skill": "one-handed",
						"ranks": [
							{ "rank": 1, "skillRequirement": 20, "cost": 1, "prerequisites": [ { "perk": "weapon-mastery", "rank": 3 } ], "effects": [ { "type": "defense", "value": 5 } ] }
						]
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'perk-a' references unknown skill 'missing-skill'.");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'perk-a' rank 1 references unknown prerequisite perk 'missing-perk'.");
		Assert.Contains(exception.Errors, error => error == "perks.json: perk 'perk-b' rank 1 references missing rank 3 of perk 'weapon-mastery'.");
	}

	[Fact]
	public void Load_reports_missing_data_directory()
	{
		var missingDirectory = Path.Combine(Path.GetTempPath(), $"SkyrimMUD.Tests-missing-{Guid.NewGuid():N}");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(missingDirectory));

		Assert.Contains(exception.Errors, error => error.Contains("Data directory not found", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_missing_config_and_areas_directory()
	{
		using var dataDirectory = new TempDataDirectory();

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "config.json: File not found.");
		Assert.Contains(exception.Errors, error => error == "world/areas: Directory not found.");
	}

	[Fact]
	public void Load_reports_empty_areas_directory()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		Directory.CreateDirectory(Path.Combine(dataDirectory.Root, "world", "areas"));

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "world/areas: No area JSON files found.");
	}

	[Theory]
	[InlineData(0)]
	[InlineData(65536)]
	public void Load_reports_invalid_config_values(int port)
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", $$"""
			{
				"gameName": "",
				"startRoomId": 0,
				"server": {
					"host": " ",
					"port": {{port}}
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "config.json: gameName is required and cannot be blank.");
		Assert.Contains(exception.Errors, error => error == "config.json: startRoomId must be a positive room id (got 0).");
		Assert.Contains(exception.Errors, error => error == "config.json: server.host is required and cannot be blank.");
		Assert.Contains(exception.Errors, error => error == $"config.json: server.port must be between 1 and 65535 (got {port}).");
	}

	[Fact]
	public void Load_reports_null_server()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"server": null
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "config.json: server is required.");
	}

	[Fact]
	public void Load_reports_malformed_json_with_file_path()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("world/areas/broken.json", "{ not valid json");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("world/areas/broken.json: Invalid JSON:", error);
	}

	[Fact]
	public void Load_rejects_unknown_json_properties()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("world/areas/extra.json", """
			{
				"id": "extra-area",
				"name": "Extra Area",
				"roomIdRange": {
					"min": 101,
					"max": 200
				},
				"rooms": [],
				"unexpected": true
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("world/areas/extra.json: Invalid JSON:", error);
		Assert.Contains("unexpected", error, StringComparison.Ordinal);
	}

	[Fact]
	public void Load_reports_missing_required_properties()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"server": {
					"host": "127.0.0.1"
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("config.json: Invalid JSON:", error);
		Assert.Contains("port", error, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Load_reports_missing_start_room_id()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"server": {
					"host": "127.0.0.1",
					"port": 4000
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("config.json: Invalid JSON:", error);
		Assert.Contains("startRoomId", error, StringComparison.Ordinal);
	}

	[Fact]
	public void Load_reports_start_room_missing_from_world()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"startRoomId": 99,
				"server": {
					"host": "127.0.0.1",
					"port": 4000
				}
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("config.json: startRoomId 99 does not match any room.", error);
	}

	[Fact]
	public void Load_reports_duplicate_area_and_room_ids()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/duplicate-a.json", """
			{
				"id": "duplicate-area",
				"name": "First Area",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": [
					{
						"id": 100,
						"name": "Shared Room",
						"description": "The first copy."
					}
				]
			}
			""");
		dataDirectory.Write("world/areas/duplicate-b.json", """
			{
				"id": "duplicate-area",
				"name": "Second Area",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": [
					{
						"id": 100,
						"name": "Shared Room",
						"description": "The second copy."
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "world/areas/duplicate-b.json: duplicate area id 'duplicate-area'.");
		Assert.Contains(exception.Errors, error => error == "world/areas/duplicate-b.json: room 100: duplicate room id 100.");
	}

	[Fact]
	public void Load_reports_invalid_area_and_room_fields()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/invalid-fields.json", """
			{
				"id": "Bad_ID",
				"name": "",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": [
					{
						"id": 0,
						"name": "",
						"description": "",
						"exits": null
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-fields.json: area id 'Bad_ID' must contain only lowercase letters, digits, and single hyphens (for example, 'starter-area').");
		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-fields.json: area 'Bad_ID': name is required and cannot be blank.");
		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-fields.json: rooms[0]: id must be a positive integer.");
		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-fields.json: rooms[0]: name is required and cannot be blank.");
		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-fields.json: rooms[0]: description is required and cannot be blank.");
		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-fields.json: rooms[0]: exits must be an object when present.");
	}

	[Fact]
	public void Load_reports_area_without_rooms()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/empty-area.json", """
			{
				"id": "empty-area",
				"name": "Empty Area",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": []
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "world/areas/empty-area.json: area 'empty-area': rooms must contain at least one room.");
	}

	[Fact]
	public void Load_reports_unknown_direction()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/bad-direction.json", """
			{
				"id": "bad-direction",
				"name": "Bad Direction",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": [
					{
						"id": 90,
						"name": "Room",
						"description": "A room.",
						"exits": { "northeast": 1 }
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("world/areas/bad-direction.json: Invalid JSON:", error);
		Assert.Contains("northeast", error, StringComparison.Ordinal);
		Assert.Contains("unknown direction", error, StringComparison.Ordinal);
	}

	[Fact]
	public void Load_reports_invalid_exit_destinations()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/invalid-exits.json", """
			{
				"id": "invalid-exits",
				"name": "Invalid Exits",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": [
					{
						"id": 50,
						"name": "Exit Room",
						"description": "A room with bad exits.",
						"exits": {
							"north": 999,
							"east": 0,
							"south": 50
						}
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-exits.json: room 50: exit 'north' points to unknown room 999.");
		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-exits.json: room 50: exit 'east' destination must be a positive room id (got 0).");
		Assert.Contains(exception.Errors, error => error == "world/areas/invalid-exits.json: room 50: exit 'south' cannot point to the same room.");
	}

	[Fact]
	public void Load_reports_invalid_room_id_ranges()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/bad-min.json", """
			{
				"id": "bad-min",
				"name": "Bad Min",
				"roomIdRange": {
					"min": 0,
					"max": 100
				},
				"rooms": [
					{
						"id": 1,
						"name": "Room",
						"description": "A room."
					}
				]
			}
			""");
		dataDirectory.Write("world/areas/bad-max.json", """
			{
				"id": "bad-max",
				"name": "Bad Max",
				"roomIdRange": {
					"min": 200,
					"max": 100
				},
				"rooms": [
					{
						"id": 2,
						"name": "Room",
						"description": "A room."
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "world/areas/bad-max.json: area 'bad-max': roomIdRange.max must be greater than or equal to roomIdRange.min (got 200-100).");
		Assert.Contains(exception.Errors, error => error == "world/areas/bad-min.json: area 'bad-min': roomIdRange.min must be a positive integer (got 0).");
	}

	[Fact]
	public void Load_reports_null_room_id_range()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/null-range.json", """
			{
				"id": "null-range",
				"name": "Null Range",
				"roomIdRange": null,
				"rooms": [
					{
						"id": 1,
						"name": "Room",
						"description": "A room."
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		Assert.Contains(exception.Errors, error => error == "world/areas/null-range.json: area 'null-range': roomIdRange is required.");
	}

	[Fact]
	public void Load_reports_overlapping_room_id_ranges()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", TempDataDirectory.ValidConfig);
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/overlap-a.json", """
			{
				"id": "overlap-a",
				"name": "Overlap A",
				"roomIdRange": {
					"min": 1,
					"max": 100
				},
				"rooms": [
					{
						"id": 1,
						"name": "Room A",
						"description": "A room."
					}
				]
			}
			""");
		dataDirectory.Write("world/areas/overlap-b.json", """
			{
				"id": "overlap-b",
				"name": "Overlap B",
				"roomIdRange": {
					"min": 50,
					"max": 150
				},
				"rooms": [
					{
						"id": 120,
						"name": "Room B",
						"description": "A room."
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("world/areas/overlap-b.json: area 'overlap-b': roomIdRange 50-150 overlaps roomIdRange 1-100 of area 'overlap-a'.", error);
	}

	[Fact]
	public void Load_reports_room_outside_area_room_id_range()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"startRoomId": 11,
				"server": {
					"host": "127.0.0.1",
					"port": 4000
				}
			}
			""");
		dataDirectory.WriteValidCharacterData();
		dataDirectory.Write("world/areas/out-of-range.json", """
			{
				"id": "out-of-range",
				"name": "Out Of Range",
				"roomIdRange": {
					"min": 1,
					"max": 10
				},
				"rooms": [
					{
						"id": 11,
						"name": "Room",
						"description": "A room."
					}
				]
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(() => GameDataLoader.Load(dataDirectory.Root));

		var error = Assert.Single(exception.Errors);
		Assert.Equal("world/areas/out-of-range.json: room 11: id is outside the area's roomIdRange 1-10.", error);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData(" ")]
	public void Load_rejects_blank_data_directory(string? dataDirectory)
	{
		Assert.ThrowsAny<ArgumentException>(() => GameDataLoader.Load(dataDirectory!));
	}
}
