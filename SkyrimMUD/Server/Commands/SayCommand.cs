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
			context.WriteLine("Say what?");
			return;
		}

		context.WriteLine($"You say, '{context.Argument}'");
		context.TellRoom(context.CurrentRoom, $"{context.Session.Name} says, '{context.Argument}'");
	}
}
