using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class MoveCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } =
	[
		"west", "w",
		"east", "e",
		"north", "n",
		"south", "s",
		"up", "u",
		"down", "d"
	];

	public override string Usage => "west (w), east (e), north (n), south (s), up (u), down (d)";

	public override string Description => "move through an exit in that direction";

	protected override void ExecuteCore(CommandContext context)
	{
		if (!Directions.TryParseCommand(context.Command, out var direction))
		{
			return;
		}

		Movement.Move(context, direction);
	}
}
