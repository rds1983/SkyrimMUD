using SkyrimMUD.Gameplay;

namespace SkyrimMUD.Server.Commands;

internal sealed class SkillsCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["skills", "skill"];

	public override string Usage => "skills (skill)";

	public override string Description => "list your skill levels and experience cost to raise each skill";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		var data = GameContext.GameData;
		var progression = new ProgressionEngine(data.ProgressionRules);
		context.WriteLine("[boldcyan]Skills:[/boldcyan]");

		foreach (var group in data.SkillGroups.Values.OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase))
		{
			var groupSkills = data.Skills.Values
				.Where(skill => string.Equals(skill.Group.Id, group.Id, StringComparison.Ordinal))
				.OrderBy(skill => skill.Name, StringComparer.OrdinalIgnoreCase)
				.ToArray();
			if (groupSkills.Length == 0)
			{
				continue;
			}

			context.WriteLine("[boldcyan]" + group.Name + "[/boldcyan]");
			foreach (var skill in groupSkills)
			{
				var level = progression.GetSkillLevel(player, skill);
				var nextCost = level >= data.ProgressionRules.Skills.MaximumLevel
					? "max"
					: progression.GetSkillCost(level) + " XP";
				context.WriteLine("  " + skill.Name + " (" + skill.Id + "): " + level + " - next: " + nextCost);
			}
		}
	}
}
