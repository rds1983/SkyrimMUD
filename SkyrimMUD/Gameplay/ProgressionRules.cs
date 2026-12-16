namespace SkyrimMUD.Gameplay;

public sealed class ProgressionRules
{
	public required SkillProgressionRules Skills { get; init; }

	public required LevelingRules Leveling { get; init; }
}

public sealed class SkillProgressionRules
{
	public required int StartingLevel { get; init; }

	public required int MaximumLevel { get; init; }

	public required long BaseCost { get; init; }

	public required long CostIncreasePerLevel { get; init; }
}

public sealed class LevelingRules
{
	public required int StartingLevel { get; init; }

	public required int ProgressPerSkillIncrease { get; init; }

	public required int BaseProgressRequired { get; init; }

	public required int ProgressRequiredIncreasePerLevel { get; init; }
}
