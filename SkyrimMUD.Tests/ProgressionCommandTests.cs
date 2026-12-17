using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;
using SkyrimMUD.Server.Commands;

namespace SkyrimMUD.Tests;

public class ProgressionCommandTests
{
	[Fact]
	public void Color_command_toggles_connection_color_setting()
	{
		using var host = new ProgressionCommandContext();
		Assert.True(host.Connection.SupportsColor);

		host.Execute(new ColorCommand());

		Assert.False(host.Connection.SupportsColor);

		host.Execute(new ColorCommand());

		Assert.True(host.Connection.SupportsColor);
	}

	[Fact]
	public void RaiseSkill_command_spends_xp_and_can_level_up()
	{
		using var host = new ProgressionCommandContext();
		var oneHanded = host.Data.Skills["one-handed"];
		host.Player.Experience = 500;

		var firstLines = host.Execute(new RaiseSkillCommand(), "one-handed");

		Assert.NotEmpty(firstLines);
		Assert.Equal(400, host.Player.Experience);
		Assert.Same(oneHanded, host.Player.Skills["one-handed"].Skill);
		Assert.Equal(2, host.Player.Skills["one-handed"].Level);
		Assert.Equal(1, host.Player.LevelProgress);

		var secondLines = host.Execute(new RaiseSkillCommand(), "One-Handed");

		Assert.NotEmpty(secondLines);
		Assert.Equal(250, host.Player.Experience);
		Assert.Equal(2, host.Player.CharacterLevel);
		Assert.Equal(0, host.Player.LevelProgress);
		Assert.Equal(1, host.Player.AvailableAttributePoints);
		Assert.Equal(1, host.Player.AvailablePerkPoints);
		Assert.Equal(3, host.Player.Skills["one-handed"].Level);
	}

	[Fact]
	public void RaiseSkill_command_rejects_insufficient_xp_unknown_skill_and_maxed_skill()
	{
		using var host = new ProgressionCommandContext();
		var oneHanded = host.Data.Skills["one-handed"];

		host.Player.Experience = 99;
		var insufficientLines = host.Execute(new RaiseSkillCommand(), "one-handed");
		Assert.NotEmpty(insufficientLines);
		Assert.Equal(99, host.Player.Experience);
		Assert.Empty(host.Player.Skills);

		host.Player.Experience = 100;
		var unknownLines = host.Execute(new RaiseSkillCommand(), "missing-skill");
		Assert.NotEmpty(unknownLines);
		Assert.Equal(100, host.Player.Experience);
		Assert.Empty(host.Player.Skills);

		var missingArgumentLines = host.Execute(new RaiseSkillCommand());
		Assert.NotEmpty(missingArgumentLines);
		Assert.Equal(100, host.Player.Experience);

		host.Player.Experience = 1000;
		var maximumLevel = host.Data.ProgressionRules.Skills.MaximumLevel;
		host.Player.Skills["one-handed"] = new PlayerSkill(oneHanded, maximumLevel);
		var maxLines = host.Execute(new RaiseSkillCommand(), "one-handed");
		Assert.NotEmpty(maxLines);
		Assert.Equal(1000, host.Player.Experience);
		Assert.Equal(maximumLevel, host.Player.Skills["one-handed"].Level);
	}

	[Fact]
	public void AllocateAttribute_command_spends_points_and_rejects_invalid_requests()
	{
		using var host = new ProgressionCommandContext();

		var noPointsLines = host.Execute(new AllocateAttributeCommand(), "health");
		Assert.NotEmpty(noPointsLines);
		Assert.Equal(0, host.Player.AvailableAttributePoints);
		Assert.Equal(0, host.Player.AttributePoints.Health);

		host.Player.AvailableAttributePoints = 1;
		var missingLines = host.Execute(new AllocateAttributeCommand());
		Assert.NotEmpty(missingLines);
		Assert.Equal(1, host.Player.AvailableAttributePoints);
		var invalidLines = host.Execute(new AllocateAttributeCommand(), "wisdom");
		Assert.NotEmpty(invalidLines);
		Assert.Equal(1, host.Player.AvailableAttributePoints);

		var healthLines = host.Execute(new AllocateAttributeCommand(), "health");
		Assert.NotEmpty(healthLines);
		Assert.Equal(1, host.Player.AttributePoints.Health);
		Assert.Equal(0, host.Player.AvailableAttributePoints);

		host.Player.AvailableAttributePoints = 2;
		host.Execute(new AllocateAttributeCommand(), "magicka");
		host.Execute(new AllocateAttributeCommand(), "stamina");
		Assert.Equal(1, host.Player.AttributePoints.Magicka);
		Assert.Equal(1, host.Player.AttributePoints.Stamina);
		Assert.Equal(0, host.Player.AvailableAttributePoints);
	}

	[Fact]
	public void LearnPerk_command_validates_points_skill_and_prerequisites_atomically()
	{
		using var host = new ProgressionCommandContext();
		var oneHanded = host.Data.Skills["one-handed"];
		var destructionSkill = host.Data.Skills["destruction"];

		host.Player.AvailablePerkPoints = 1;
		var blankLines = host.Execute(new LearnPerkCommand());
		Assert.NotEmpty(blankLines);
		var unknownLines = host.Execute(new LearnPerkCommand(), "missing-perk");
		Assert.NotEmpty(unknownLines);
		Assert.Equal(1, host.Player.AvailablePerkPoints);
		host.Player.AvailablePerkPoints = 0;
		host.Player.Skills["one-handed"] = new PlayerSkill(oneHanded, 20);
		var noPointsLines = host.Execute(new LearnPerkCommand(), "weapon-mastery");
		Assert.NotEmpty(noPointsLines);
		Assert.Empty(host.Player.Perks);

		host.Player.AvailablePerkPoints = 1;
		host.Player.Skills["one-handed"] = new PlayerSkill(oneHanded, 1);
		var skillLines = host.Execute(new LearnPerkCommand(), "weapon-mastery");
		Assert.NotEmpty(skillLines);
		Assert.Equal(1, host.Player.AvailablePerkPoints);
		Assert.Empty(host.Player.Perks);

		host.Player.Skills["one-handed"] = new PlayerSkill(oneHanded, 20);
		host.Player.Skills["destruction"] = new PlayerSkill(destructionSkill, 20);
		var prerequisiteLines = host.Execute(new LearnPerkCommand(), "destruction-mastery");
		Assert.NotEmpty(prerequisiteLines);
		Assert.Equal(1, host.Player.AvailablePerkPoints);
		Assert.Empty(host.Player.Perks);

		host.Player.AvailablePerkPoints = 5;
		var weaponLearnLines = host.Execute(new LearnPerkCommand(), "weapon-mastery");
		var destructionLearnLines = host.Execute(new LearnPerkCommand(), "destruction-mastery");

		Assert.NotEmpty(weaponLearnLines);
		Assert.NotEmpty(destructionLearnLines);
		Assert.Equal(3, host.Player.AvailablePerkPoints);
		Assert.Equal(1, host.Player.Perks["weapon-mastery"].Rank);
		Assert.Equal(1, host.Player.Perks["destruction-mastery"].Rank);
		Assert.Same(host.Data.Perks["weapon-mastery"], host.Player.Perks["weapon-mastery"].Perk);
	}

	[Fact]
	public void LearnPerk_command_upgrades_ranks_and_stops_at_maximum()
	{
		using var host = new ProgressionCommandContext();
		var oneHanded = host.Data.Skills["one-handed"];
		host.Player.AvailablePerkPoints = 10;
		host.Player.Skills["one-handed"] = new PlayerSkill(oneHanded, 40);

		var firstLines = host.Execute(new LearnPerkCommand(), "weapon-mastery");
		Assert.NotEmpty(firstLines);
		Assert.Equal(1, host.Player.Perks["weapon-mastery"].Rank);
		Assert.Equal(9, host.Player.AvailablePerkPoints);

		var secondLines = host.Execute(new LearnPerkCommand(), "Weapon Mastery");
		Assert.NotEmpty(secondLines);
		Assert.Equal(2, host.Player.Perks["weapon-mastery"].Rank);
		Assert.Equal(7, host.Player.AvailablePerkPoints);

		var maxLines = host.Execute(new LearnPerkCommand(), "weapon-mastery");
		Assert.NotEmpty(maxLines);
		Assert.Equal(2, host.Player.Perks["weapon-mastery"].Rank);
		Assert.Equal(7, host.Player.AvailablePerkPoints);
	}
}