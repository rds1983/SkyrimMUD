using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class RaiseSkillCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["raise", "train"];

	public override string Usage => "raise <skill> (train)";

	public override string Description => "spend experience to raise a skill by one";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(context.Argument))
		{
			context.WriteLine("[red]Usage: " + Usage + "[/red]");
			return;
		}

		var skill = ProgressionCommandSupport.FindSkill(context.Argument);
		if (skill is null)
		{
			context.WriteLine("[red]Unknown skill '" + context.Argument + "'. See 'skills'.[/red]");
			return;
		}

		var progression = new ProgressionEngine(GameContext.GameData.ProgressionRules);
		try
		{
			var result = progression.RaiseSkill(player, skill);
			context.WriteLine(
				"[green]Raised " + skill.Name + " to " + result.NewSkillLevel
				+ " for " + result.ExperienceSpent + " XP (" + result.ExperienceRemaining + " XP remaining).[/green]");
			if (result.LevelsGained > 0)
			{
				context.WriteLine(
					"[boldyellow]Character level " + result.CharacterLevel
					+ "! Gained " + result.LevelsGained
					+ " attribute point(s) and perk point(s).[/boldyellow]");
			}
		}
		catch (GameActionException exception)
		{
			context.WriteLine("[red]" + exception.Message + "[/red]");
		}
	}
}