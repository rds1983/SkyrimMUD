using System.Text.Json;
using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class PerkSystemTests
{
	[Fact]
	public void Perk_effects_apply_current_rank_only_and_feed_derived_stats()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var player = new Player
		{
			Name = "Hero",
			CurrentRoomId = 1
		};
		player.Perks["weapon-mastery"] = new PlayerPerk(data.Perks["weapon-mastery"], 1);
		var rankOne = PerkEffectCalculator.CalculateModifiers(player);
		Assert.Equal(4, rankOne.BonusAttackPower);
		Assert.Equal(0d, rankOne.BonusCriticalChancePercent);

		player.Perks["weapon-mastery"] = new PlayerPerk(data.Perks["weapon-mastery"], 2);
		var rankTwo = PerkEffectCalculator.CalculateModifiers(player);
		Assert.Equal(8, rankTwo.BonusAttackPower);
		Assert.Equal(2d, rankTwo.BonusCriticalChancePercent);

		player.Perks["destruction-mastery"] = new PlayerPerk(data.Perks["destruction-mastery"], 1);
		var combined = PerkEffectCalculator.CalculateModifiers(player);
		var stats = CharacterStatsCalculator.Derive(data.CharacterRules, new CharacterAttributePoints(), combined);
		Assert.Equal(19, stats.AttackPower);
		Assert.Equal(7d, stats.CriticalChancePercent);
		Assert.Equal(90, stats.MaxMagicka);
		Assert.Equal(4d, stats.MagickaRegenerationPercentPerMinute);
	}

	[Fact]
	public void CalculateModifiers_supports_every_catalogue_effect_type()
	{
		var perk = new PerkDefinition
		{
			Id = "all-effects",
			Name = "All Effects",
			Description = "Desc",
			Ranks =
			[
				new PerkRankDefinition
				{
					Rank = 1,
					SkillRequirement = 0,
					Cost = 1,
					Effects =
					[
						new PerkEffectDefinition { Type = "max-health", Value = 10 },
						new PerkEffectDefinition { Type = "max-magicka", Value = 20 },
						new PerkEffectDefinition { Type = "max-stamina", Value = 30 },
						new PerkEffectDefinition { Type = "health-regen-percent-per-minute", Value = 0.5 },
						new PerkEffectDefinition { Type = "magicka-regen-percent-per-minute", Value = 1.5 },
						new PerkEffectDefinition { Type = "stamina-regen-percent-per-minute", Value = 2.5 },
						new PerkEffectDefinition { Type = "attack-power", Value = 7 },
						new PerkEffectDefinition { Type = "critical-chance-percent", Value = 3.5 },
						new PerkEffectDefinition { Type = "armor", Value = 12 },
						new PerkEffectDefinition { Type = "defense", Value = 6 },
						new PerkEffectDefinition { Type = "magic-resistance-percent", Value = 4 },
						new PerkEffectDefinition { Type = "fire-resistance-percent", Value = 5 },
						new PerkEffectDefinition { Type = "frost-resistance-percent", Value = 6 },
						new PerkEffectDefinition { Type = "shock-resistance-percent", Value = 7 },
						new PerkEffectDefinition { Type = "poison-resistance-percent", Value = 8 }
					]
				}
			]
		};
		var learned = new Dictionary<string, PlayerPerk>
		{
			["all-effects"] = new PlayerPerk(perk, 1)
		};

		var modifiers = PerkEffectCalculator.CalculateModifiers(learned);

		Assert.Equal(10, modifiers.BonusHealth);
		Assert.Equal(20, modifiers.BonusMagicka);
		Assert.Equal(30, modifiers.BonusStamina);
		Assert.Equal(0.5, modifiers.BonusHealthRegenPercentPerMinute);
		Assert.Equal(1.5, modifiers.BonusMagickaRegenPercentPerMinute);
		Assert.Equal(2.5, modifiers.BonusStaminaRegenPercentPerMinute);
		Assert.Equal(7, modifiers.BonusAttackPower);
		Assert.Equal(3.5, modifiers.BonusCriticalChancePercent);
		Assert.Equal(12, modifiers.BonusArmor);
		Assert.Equal(6, modifiers.BonusDefense);
		Assert.Equal(4, modifiers.BonusMagicResistancePercent);
		Assert.Equal(5, modifiers.BonusFireResistancePercent);
		Assert.Equal(6, modifiers.BonusFrostResistancePercent);
		Assert.Equal(7, modifiers.BonusShockResistancePercent);
		Assert.Equal(8, modifiers.BonusPoisonResistancePercent);
	}

	[Fact]
	public void CalculateModifiers_ignores_zero_ranks_and_rejects_invalid_perk_state()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var player = new Player { Name = "Hero", CurrentRoomId = 1 };

		player.Perks["weapon-mastery"] = new PlayerPerk(data.Perks["weapon-mastery"], 0);
		var zero = PerkEffectCalculator.CalculateModifiers(player);
		Assert.Equal(0, zero.BonusAttackPower);

		player.Perks["weapon-mastery"] = new PlayerPerk(data.Perks["weapon-mastery"], 3);
		Assert.Throws<GameActionException>(() => PerkEffectCalculator.CalculateModifiers(player));

		player.Perks["strange"] = new PlayerPerk { Rank = 1 };
		Assert.Throws<GameActionException>(() => PerkEffectCalculator.CalculateModifiers(player));
	}

	[Fact]
	public void Perk_definitions_serialize_and_deserialize()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);

		var json = JsonSerializer.Serialize(data.Perks, JsonDefaults.Options);
		var roundTripped = JsonSerializer.Deserialize<Dictionary<string, PerkDefinition>>(json, JsonDefaults.Options);
		Assert.NotNull(roundTripped);
		Assert.Equal(2, roundTripped.Count);

		var weaponMastery = roundTripped["weapon-mastery"];
		Assert.Equal("one-handed", weaponMastery.Skill.Id);
		Assert.Equal(2, weaponMastery.Ranks.Count);
		Assert.Equal(20, weaponMastery.Ranks[0].SkillRequirement);
		Assert.Equal("attack-power", weaponMastery.Ranks[0].Effects[0].Type);
		Assert.Equal(4d, weaponMastery.Ranks[0].Effects[0].Value);

		var destructionMastery = roundTripped["destruction-mastery"];
		var prerequisite = Assert.Single(destructionMastery.Ranks[0].Prerequisites);
		Assert.Equal("weapon-mastery", prerequisite.Perk.Id);
		Assert.Equal(1, prerequisite.Rank);
	}

}
