namespace SkyrimMUD.Server.Commands;

internal sealed class ColorCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["color", "colour"];

	public override string Usage => "color (colour)";

	public override string Description => "turn ANSI color output on or off";

	protected override void ExecuteCore(CommandContext context)
	{
		if (context.Session is not { } session)
		{
			return;
		}

		var connection = session.Connection;
		connection.SupportsColor = !connection.SupportsColor;
		context.WriteLine(connection.SupportsColor
			? "[green]Color enabled.[/green]"
			: "[gray]Color disabled.[/gray]");
	}
}
