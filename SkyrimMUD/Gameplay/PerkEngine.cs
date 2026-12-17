using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed record PerkLearnResult(
	PerkDefinition Perk,
	int PreviousRank,
	int NewRank,
	int PerkPointsSpent,
	int PerkPointsRemaining);

public sealed class PerkEngine
{
	private readonly ProgressionEngine _progression;

	public PerkEngine(ProgressionRules progressionRules)
	{
		ArgumentNullException.ThrowIfNull(progressionRules);
		_progression = new ProgressionEngine(progressionRules);
	}

	public int GetPerkRank(Player player, PerkDefinition perk)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(perk);
		if (player.Perks is not null && player.Perks.TryGetValue(perk.Id, out var entry) && entry is not null)
		{
			return entry.Rank;
		}

		return 0;
	}

	public PerkLearnResult LearnNextRank(Player player, PerkDefinition perk)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(perk);

		if (perk.Skill is null)
		{
			throw new GameActionException($"Perk '{perk.Name}' has no skill definition.");
		}

		var currentRank = GetPerkRank(player, perk);
		var nextRank = currentRank + 1;
		if (nextRank > perk.Ranks.Count)
		{
			throw new GameActionException($"Perk '{perk.Name}' is already at maximum rank.");
		}

		var rank = perk.Ranks[nextRank - 1];
		if (player.AvailablePerkPoints < rank.Cost)
		{
			throw new GameActionException(
				$"Not enough perk points to learn {perk.Name} rank {nextRank}: need {rank.Cost}, have {player.AvailablePerkPoints}.");
		}

		var skillLevel = _progression.GetSkillLevel(player, perk.Skill);
		if (skillLevel < rank.SkillRequirement)
		{
			throw new GameActionException(
				$"Requires {perk.Skill.Name} skill level {rank.SkillRequirement} (current {skillLevel}).");
		}

		foreach (var prerequisite in rank.Prerequisites)
		{
			var currentPrerequisiteRank = GetPerkRank(player, prerequisite.Perk);
			if (currentPrerequisiteRank < prerequisite.Rank)
			{
				throw new GameActionException(
					$"Requires {prerequisite.Perk.Name} rank {prerequisite.Rank} (current {currentPrerequisiteRank}).");
			}
		}

		player.Perks ??= new Dictionary<string, PlayerPerk>(StringComparer.Ordinal);
		player.AvailablePerkPoints -= rank.Cost;
		if (player.Perks.TryGetValue(perk.Id, out var entry) && entry is not null)
		{
			entry.Perk = perk;
			entry.Rank = nextRank;
		}
		else
		{
			player.Perks[perk.Id] = new PlayerPerk(perk, nextRank);
		}

		return new PerkLearnResult(
			perk,
			currentRank,
			nextRank,
			rank.Cost,
			player.AvailablePerkPoints);
	}
}
