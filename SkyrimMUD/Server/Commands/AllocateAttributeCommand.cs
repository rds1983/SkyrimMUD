using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class AllocateAttributeCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["allocate"];

	public override string Usage => "allocate <health|magicka|stamina>";

	public override string Description => "spend one available attribute point on health, magicka, or stamina";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		if (!ProgressionCommandSupport.TryParseAttribute(context.Argument, out var attribute))
		{
			context.WriteLine("[red]Usage: " + Usage + "[/red]");
			return;
		}

		var progression = new ProgressionEngine(GameContext.GameData.ProgressionRules);
		try
		{
			var remaining = progression.AllocateAttributePoint(player, attribute);
			context.WriteLine(
				"[green]Allocated 1 attribute point to " + attribute
				+ ". Available attribute points: " + remaining + ".[/green]");
		}
		catch (GameActionException exception)
		{
			context.WriteLine("[red]" + exception.Message + "[/red]");
		}
	}
}
