using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class ProgressionEngineTests
{
	private static ProgressionEngine CreateEngine(
		TempDataDirectory dataDirectory,
		out GameData data,
		string? progressionRulesJson = null)
	{
		dataDirectory.WriteValidGame();
		if (progressionRulesJson is not null)
		{
			dataDirectory.Write("progression-rules.json", progressionRulesJson);
		}

		data = GameDataLoader.Load(dataDirectory.Root);
		return new ProgressionEngine(data.ProgressionRules);
	}

	private static Player CreatePlayer() => new()
	{
		Name = "Hero",
		CurrentRoomId = 1
	};

	[Fact]
	public void Skill_cost_increases_with_skill_level()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out _);

		Assert.Equal(100, engine.GetSkillCost(1));
		Assert.Equal(150, engine.GetSkillCost(2));
		Assert.Equal(300, engine.GetSkillCost(5));
	}

	[Fact]
	public void AwardKillExperience_accumulates_and_rejects_negative_values()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out _);
		var player = CreatePlayer();

		engine.AwardKillExperience(player, 75);
		engine.AwardKillExperience(player, 25);

		Assert.Equal(100, player.Experience);
		Assert.Throws<GameActionException>(() => engine.AwardKillExperience(player, -1));
		Assert.Equal(100, player.Experience);
	}

	[Fact]
	public void RaiseSkill_spends_experience_and_advances_level_progress()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out var data);
		var player = CreatePlayer();
		var oneHanded = data.Skills["one-handed"];
		engine.AwardKillExperience(player, 300);

		var result = engine.RaiseSkill(player, oneHanded);

		Assert.Same(oneHanded, result.Skill);
		Assert.Equal(1, result.PreviousSkillLevel);
		Assert.Equal(2, result.NewSkillLevel);
		Assert.Equal(100, result.ExperienceSpent);
		Assert.Equal(200, result.ExperienceRemaining);
		Assert.Equal(0, result.LevelsGained);
		Assert.Equal(1, result.CharacterLevel);
		Assert.Equal(1, result.LevelProgress);
		Assert.Equal(2, engine.GetSkillLevel(player, oneHanded));
		Assert.Equal(1, engine.GetSkillLevel(player, data.Skills["destruction"]));
		Assert.Same(oneHanded, player.Skills["one-handed"].Skill);
		Assert.Equal(2, player.Skills["one-handed"].Level);
		Assert.Equal(1, player.LevelProgress);
	}

	[Fact]
	public void RaiseSkill_rejects_insufficient_experience_without_partial_changes()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out var data);
		var player = CreatePlayer();
		var oneHanded = data.Skills["one-handed"];
		engine.AwardKillExperience(player, 99);

		Assert.Throws<GameActionException>(() => engine.RaiseSkill(player, oneHanded));

		Assert.Equal(99, player.Experience);
		Assert.Equal(1, player.CharacterLevel);
		Assert.Equal(0, player.LevelProgress);
		Assert.Equal(0, player.AvailableAttributePoints);
		Assert.Equal(0, player.AvailablePerkPoints);
		Assert.Empty(player.Skills);
		Assert.Equal(1, engine.GetSkillLevel(player, oneHanded));
	}

	[Fact]
	public void RaiseSkill_grants_level_points_when_progress_threshold_is_reached()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out var data);
		var player = CreatePlayer();
		var oneHanded = data.Skills["one-handed"];
		engine.AwardKillExperience(player, 500);

		var first = engine.RaiseSkill(player, oneHanded);
		Assert.Equal(0, first.LevelsGained);
		Assert.Equal(1, first.LevelProgress);

		var second = engine.RaiseSkill(player, oneHanded);

		Assert.Equal(1, second.LevelsGained);
		Assert.Equal(2, second.CharacterLevel);
		Assert.Equal(0, second.LevelProgress);
		Assert.Equal(1, second.AvailableAttributePoints);
		Assert.Equal(1, second.AvailablePerkPoints);
		Assert.Equal(250, second.ExperienceRemaining);
		Assert.Equal(3, second.NewSkillLevel);
	}

	[Fact]
	public void Level_progress_threshold_increases_with_character_level()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out _);

		Assert.Equal(2, engine.GetLevelProgressRequired(1));
		Assert.Equal(3, engine.GetLevelProgressRequired(2));
		Assert.Equal(4, engine.GetLevelProgressRequired(3));
	}

	[Fact]
	public void RaiseSkill_can_grant_multiple_levels_in_one_increase()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out var data, SingleStepMultiLevelRules);
		var player = CreatePlayer();
		var oneHanded = data.Skills["one-handed"];
		engine.AwardKillExperience(player, 100);

		var result = engine.RaiseSkill(player, oneHanded);

		Assert.Equal(5, result.LevelsGained);
		Assert.Equal(6, result.CharacterLevel);
		Assert.Equal(0, result.LevelProgress);
		Assert.Equal(5, result.AvailableAttributePoints);
		Assert.Equal(5, result.AvailablePerkPoints);
	}

	[Fact]
	public void RaiseSkill_stops_at_maximum_skill_level()
	{
		var rulesJson = """
			{
				"skills": {
					"startingLevel": 1,
					"maximumLevel": 2,
					"baseCost": 100,
					"costIncreasePerLevel": 0
				},
				"leveling": {
					"startingLevel": 1,
					"progressPerSkillIncrease": 1,
					"baseProgressRequired": 1,
					"progressRequiredIncreasePerLevel": 0
				}
			}
			""";
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out var data, rulesJson);
		var player = CreatePlayer();
		var oneHanded = data.Skills["one-handed"];
		engine.AwardKillExperience(player, 500);

		var result = engine.RaiseSkill(player, oneHanded);

		Assert.Equal(2, result.NewSkillLevel);
		Assert.Equal(400, player.Experience);
		Assert.Throws<GameActionException>(() => engine.RaiseSkill(player, oneHanded));
		Assert.Equal(400, player.Experience);
		Assert.Equal(2, engine.GetSkillLevel(player, oneHanded));
	}

	[Fact]
	public void RaiseSkill_rejects_null_skill()
	{
		using var dataDirectory = new TempDataDirectory();
		var engine = CreateEngine(dataDirectory, out _);
		var player = CreatePlayer();
		engine.AwardKillExperience(player, 100);

		Assert.Throws<ArgumentNullException>(() => engine.RaiseSkill(player, null!));
		Assert.Equal(100, player.Experience);
	}

	[Fact]
	public void Progression_state_survives_save_and_reload()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var engine = new ProgressionEngine(data.ProgressionRules);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		var oneHanded = data.Skills["one-handed"];
		var destruction = data.Skills["destruction"];
		engine.AwardKillExperience(player, 1000);

		engine.RaiseSkill(player, oneHanded);
		engine.RaiseSkill(player, oneHanded);
		engine.RaiseSkill(player, destruction);
		player.AttributePoints.Health = 1;
		player.Perks["weapon-mastery"] = new PlayerPerk(data.Perks["weapon-mastery"], 2);
		store.SavePlayer(account, player);

		var reloadedStore = new AccountStore(data);
		var reloadedAccount = reloadedStore.Login("hero", "secret1");
		var reloadedPlayer = Assert.Single(reloadedStore.GetPlayers(reloadedAccount));
		var reloadedEngine = new ProgressionEngine(data.ProgressionRules);

		Assert.Equal(650, reloadedPlayer.Experience);
		Assert.Equal(2, reloadedPlayer.CharacterLevel);
		Assert.Equal(1, reloadedPlayer.LevelProgress);
		Assert.Equal(1, reloadedPlayer.AvailableAttributePoints);
		Assert.Equal(1, reloadedPlayer.AvailablePerkPoints);
		Assert.Equal(1, reloadedPlayer.AttributePoints.Health);
		Assert.Equal(3, reloadedEngine.GetSkillLevel(reloadedPlayer, oneHanded));
		Assert.Same(oneHanded, reloadedPlayer.Skills["one-handed"].Skill);
		Assert.Equal(2, reloadedEngine.GetSkillLevel(reloadedPlayer, destruction));
		Assert.Same(data.Perks["weapon-mastery"], reloadedPlayer.Perks["weapon-mastery"].Perk);
		Assert.Equal(2, reloadedPlayer.Perks["weapon-mastery"].Rank);
	}

	private static readonly string SingleStepMultiLevelRules = """
		{
			"skills": {
				"startingLevel": 1,
				"maximumLevel": 100,
				"baseCost": 100,
				"costIncreasePerLevel": 0
			},
			"leveling": {
				"startingLevel": 1,
				"progressPerSkillIncrease": 5,
				"baseProgressRequired": 1,
				"progressRequiredIncreasePerLevel": 0
			}
		}
		""";
}
