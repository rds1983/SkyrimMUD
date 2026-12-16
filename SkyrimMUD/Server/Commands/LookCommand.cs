namespace SkyrimMUD.Server.Commands;

internal sealed class LookCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["look", "l"];

	public override string Usage => "look (l)";

	public override string Description => "describe your current room, exits, and occupants";

	protected override void ExecuteCore(CommandContext context)
	{
		RoomRenderer.Show(context);
	}
}
