using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed record SkillRaiseResult(
	SkillDefinition Skill,
	int PreviousSkillLevel,
	int NewSkillLevel,
	long ExperienceSpent,
	long ExperienceRemaining,
	int LevelsGained,
	int CharacterLevel,
	int LevelProgress,
	int AvailableAttributePoints,
	int AvailablePerkPoints);

public sealed class ProgressionEngine
{
	private readonly ProgressionRules _rules;

	public ProgressionEngine(ProgressionRules rules)
	{
		ArgumentNullException.ThrowIfNull(rules);
		_rules = rules;
	}

	public long GetSkillCost(int currentSkillLevel)
	{
		if (currentSkillLevel < _rules.Skills.StartingLevel)
		{
			throw new ArgumentOutOfRangeException(nameof(currentSkillLevel));
		}

		return _rules.Skills.BaseCost +
			(currentSkillLevel - _rules.Skills.StartingLevel) * _rules.Skills.CostIncreasePerLevel;
	}

	public int GetLevelProgressRequired(int characterLevel)
	{
		if (characterLevel < _rules.Leveling.StartingLevel)
		{
			throw new ArgumentOutOfRangeException(nameof(characterLevel));
		}

		return _rules.Leveling.BaseProgressRequired +
			(characterLevel - _rules.Leveling.StartingLevel) * _rules.Leveling.ProgressRequiredIncreasePerLevel;
	}

	public int GetSkillLevel(Player player, SkillDefinition skill)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(skill);
		if (player.Skills is not null && player.Skills.TryGetValue(skill.Id, out var entry) && entry is not null)
		{
			return entry.Level;
		}

		return _rules.Skills.StartingLevel;
	}

	public void AwardKillExperience(Player player, long amount)
	{
		ArgumentNullException.ThrowIfNull(player);
		if (amount < 0)
		{
			throw new GameActionException("Experience reward cannot be negative.");
		}

		player.Experience += amount;
	}

	public int AllocateAttributePoint(Player player, string attribute)
	{
		ArgumentNullException.ThrowIfNull(player);
		if (player.AttributePoints is null)
		{
			throw new GameActionException($"Character '{player.Name}' has invalid attribute points.");
		}

		if (player.AvailableAttributePoints < 1)
		{
			throw new GameActionException("No attribute points are available.");
		}

		switch (attribute?.Trim().ToLowerInvariant())
		{
			case "health":
				player.AttributePoints.Health++;
				break;
			case "magicka":
				player.AttributePoints.Magicka++;
				break;
			case "stamina":
				player.AttributePoints.Stamina++;
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(attribute));
		}

		player.AvailableAttributePoints--;
		return player.AvailableAttributePoints;
	}

	public SkillRaiseResult RaiseSkill(Player player, SkillDefinition skill)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(skill);
		var previousLevel = GetSkillLevel(player, skill);
		if (previousLevel >= _rules.Skills.MaximumLevel)
		{
			throw new GameActionException($"Skill '{skill.Name}' is already at maximum level.");
		}

		var cost = GetSkillCost(previousLevel);
		if (player.Experience < cost)
		{
			throw new GameActionException(
				$"Not enough experience to raise {skill.Name}: need {cost}, have {player.Experience}.");
		}

		player.Experience -= cost;
		player.Skills ??= new Dictionary<string, PlayerSkill>(StringComparer.Ordinal);
		if (!player.Skills.TryGetValue(skill.Id, out var entry) || entry is null)
		{
			entry = new PlayerSkill(skill, previousLevel);
			player.Skills[skill.Id] = entry;
		}

		entry.Skill = skill;
		var newSkillLevel = previousLevel + 1;
		entry.Level = newSkillLevel;

		player.LevelProgress += _rules.Leveling.ProgressPerSkillIncrease;
		var levelsGained = 0;
		while (true)
		{
			var required = GetLevelProgressRequired(player.CharacterLevel);
			if (player.LevelProgress < required)
			{
				break;
			}

			player.LevelProgress -= required;
			player.CharacterLevel++;
			levelsGained++;
		}

		if (levelsGained > 0)
		{
			player.AvailableAttributePoints += levelsGained;
			player.AvailablePerkPoints += levelsGained;
		}

		return new SkillRaiseResult(
			skill,
			previousLevel,
			newSkillLevel,
			cost,
			player.Experience,
			levelsGained,
			player.CharacterLevel,
			player.LevelProgress,
			player.AvailableAttributePoints,
			player.AvailablePerkPoints);
	}
}
