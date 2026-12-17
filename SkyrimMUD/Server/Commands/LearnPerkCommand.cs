using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class LearnPerkCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["learn"];

	public override string Usage => "learn <perk>";

	public override string Description => "spend perk points to learn or upgrade a perk";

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

		var perk = ProgressionCommandSupport.FindPerk(context.Argument);
		if (perk is null)
		{
			context.WriteLine("[red]Unknown perk '" + context.Argument + "'. See 'perks'.[/red]");
			return;
		}

		var perks = new PerkEngine(GameContext.GameData.ProgressionRules);
		try
		{
			var result = perks.LearnNextRank(player, perk);
			context.WriteLine(
				"[green]Learned " + perk.Name + " rank " + result.NewRank
				+ " for " + result.PerkPointsSpent + " perk point(s) (" + result.PerkPointsRemaining + " remaining).[/green]");
		}
		catch (GameActionException exception)
		{
			context.WriteLine("[red]" + exception.Message + "[/red]");
		}
	}
}