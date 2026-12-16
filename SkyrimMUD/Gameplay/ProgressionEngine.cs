using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed record SkillRaiseResult(
	string SkillId,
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
	private readonly IReadOnlyDictionary<string, SkillDefinition> _skills;

	public ProgressionEngine(ProgressionRules rules, IReadOnlyDictionary<string, SkillDefinition> skills)
	{
		ArgumentNullException.ThrowIfNull(rules);
		ArgumentNullException.ThrowIfNull(skills);
		_rules = rules;
		_skills = skills;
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

	public int GetSkillLevel(Player player, string skillId)
	{
		ArgumentNullException.ThrowIfNull(player);
		GetSkillDefinition(skillId);
		if (player.Skills is not null && player.Skills.TryGetValue(skillId, out var level))
		{
			return level;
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

	public SkillRaiseResult RaiseSkill(Player player, string skillId)
	{
		ArgumentNullException.ThrowIfNull(player);
		var skill = GetSkillDefinition(skillId);
		var previousLevel = GetSkillLevel(player, skillId);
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
		player.Skills ??= new Dictionary<string, int>(StringComparer.Ordinal);
		var newSkillLevel = previousLevel + 1;
		player.Skills[skillId] = newSkillLevel;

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
			skillId,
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

	private SkillDefinition GetSkillDefinition(string skillId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(skillId);
		if (!_skills.TryGetValue(skillId, out var skill))
		{
			throw new GameActionException($"Unknown skill '{skillId}'.");
		}

		return skill;
	}
}
