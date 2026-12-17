namespace SkyrimMUD.Server.Commands;

internal sealed class SayCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["say"];

	public override string Usage => "say <message>";

	public override string Description => "speak to everyone in the room";

	protected override void ExecuteCore(CommandContext context)
	{
		if (string.IsNullOrWhiteSpace(context.Argument))
		{
			context.WriteLine("[red]Say what?[/red]");
			return;
		}

		var message = "'" + context.Argument + "'";
		context.TellRoom(
			context.CurrentRoom,
			context.Actor,
			"[boldcyan]" + context.Actor.Name + "[/boldcyan] says, [cyan]" + message + "[/cyan]");
		context.WriteLine("[gray]You say,[/gray] [cyan]" + message + "[/cyan]");
	}
}
