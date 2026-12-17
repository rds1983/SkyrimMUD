using SkyrimMUD.Gameplay;

namespace SkyrimMUD.Server.Commands;

internal sealed class PerksCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["perks", "perk"];

	public override string Usage => "perks (perk)";

	public override string Description => "list your perk ranks and next-rank requirements";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		var data = GameContext.GameData;
		var perks = new PerkEngine(data.ProgressionRules);
		context.WriteLine("[boldcyan]Perks:[/boldcyan]");

		foreach (var group in data.SkillGroups.Values.OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase))
		{
			var groupPerks = data.Perks.Values
				.Where(perk => string.Equals(perk.Skill?.Group?.Id, group.Id, StringComparison.Ordinal))
				.OrderBy(perk => perk.Name, StringComparer.OrdinalIgnoreCase)
				.ToArray();
			if (groupPerks.Length == 0)
			{
				continue;
			}

			context.WriteLine("[boldcyan]" + group.Name + "[/boldcyan]");
			foreach (var perk in groupPerks)
			{
					var currentRank = perks.GetPerkRank(player, perk);
					if (currentRank >= perk.Ranks.Count)
					{
						context.WriteLine("  " + perk.Name + " (" + perk.Id + "): rank " + currentRank + "/" + perk.Ranks.Count + " (max)");
						continue;
					}

					var nextRank = perk.Ranks[currentRank];
					var prereqText = nextRank.Prerequisites.Count == 0
						? "none"
						: string.Join(", ", nextRank.Prerequisites.Select(p => p.Perk.Name + " rank " + p.Rank));
					context.WriteLine(
						"  " + perk.Name + " (" + perk.Id + "): rank " + currentRank + "/" + perk.Ranks.Count
						+ " - next rank " + nextRank.Rank
						+ " (" + nextRank.Cost + " PP, " + (perk.Skill?.Name ?? "unknown") + " " + nextRank.SkillRequirement
						+ ", prereqs: " + prereqText + ")");
				}
			}
		}
	}
