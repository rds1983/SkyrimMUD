using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal static class Movement
{
	public static void Move(CommandContext context, Direction direction)
	{
		var outwardKey = Directions.ToKey(direction);
		var inwardKey = Directions.ToKey(Directions.Opposite(direction));
		var from = context.CurrentRoom;

		if (!from.Exits.TryGetValue(direction, out var destination))
		{
			context.WriteLine("[red]You cannot go " + outwardKey + " from here.[/red]");
			return;
		}

		context.TellRoom(from, "[gray]" + context.Session.Name + " leaves " + outwardKey + ".[/gray]");
		context.CurrentRoom = destination;
		if (context.Session.Player is { } player)
		{
			player.MoveTo(destination);
		}

		context.TellRoom(destination, "[gray]" + context.Session.Name + " arrives from the " + inwardKey + ".[/gray]");
		RoomRenderer.Show(context);
	}
}
