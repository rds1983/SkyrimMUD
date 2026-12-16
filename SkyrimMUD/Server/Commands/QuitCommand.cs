namespace SkyrimMUD.Server.Commands;

internal sealed class QuitCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["quit", "logout"];

	public override string Usage => "quit (logout)";

	public override string Description => "leave the game";

	public override bool AllowsPrefixMatch => false;

	public override bool IsTerminating => true;

	protected override void ExecuteCore(CommandContext context)
	{
	}
}
