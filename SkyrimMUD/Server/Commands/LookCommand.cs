namespace SkyrimMUD.Server.Commands;

internal sealed class LookCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["look", "l"];

	public override string Usage => "look (l) [target]";

	public override string Description => "describe your current room, or look at a creature you name";

	protected override void ExecuteCore(CommandContext context)
	{
		if (string.IsNullOrWhiteSpace(context.Argument))
		{
			RoomRenderer.Show(context);
			return;
		}

		var target = context.FindCreature(context.Argument);
		if (target is null)
		{
			context.WriteLine("[red]You do not see that here.[/red]");
			return;
		}

		context.WriteLine("[gray]You look at " + target.Name + ".[/gray]");
		context.WriteLine(string.Empty);
		context.WriteLine("[boldyellow]" + target.Name + "[/boldyellow]");
		context.WriteLine(
			string.IsNullOrWhiteSpace(target.LookDescription)
				? "You see nothing special about " + target.Name + "."
				: target.LookDescription);
		context.WriteLine(target.Name + " is " + target.HealthDescription + ".");
	}
}
