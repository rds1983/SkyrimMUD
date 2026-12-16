namespace SkyrimMUD.Server.Commands;

internal sealed class HelpCommand : BaseCommand
{
	private readonly IReadOnlyList<BaseCommand> _commands;

	public HelpCommand(IReadOnlyList<BaseCommand> commands)
	{
		ArgumentNullException.ThrowIfNull(commands);
		_commands = commands;
	}

	public override IReadOnlyCollection<string> Names { get; } = ["help", "h", "?"];

	public override string Usage => "help (h, ?)";

	public override string Description => "list available commands";

	protected override void ExecuteCore(CommandContext context)
	{
		context.WriteLine("Available commands:");
		foreach (var command in _commands.OrderBy(command => command.Usage, StringComparer.Ordinal))
		{
			context.WriteLine($"  {command.Usage} - {command.Description}");
		}
	}
}
