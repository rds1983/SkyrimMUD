using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal static class Movement
{
	public static void Move(CommandContext context, Direction direction)
	{
		var outwardKey = Directions.ToKey(direction);
		var inwardKey = Directions.ToKey(Directions.Opposite(direction));
		var from = context.CurrentRoom;
		var actor = context.Actor;

		if (!actor.IsAlive)
		{
			context.WriteLine("[red]You are dead.[/red]");
			return;
		}

		if (!from.Exits.TryGetValue(direction, out var destination))
		{
			context.WriteLine("[red]You cannot go " + outwardKey + " from here.[/red]");
			return;
		}

		context.TellRoom(from, actor, "[gray]" + actor.Name + " leaves " + outwardKey + ".[/gray]");
		context.CurrentRoom = destination;
		context.TellRoom(destination, actor, "[gray]" + actor.Name + " arrives from the " + inwardKey + ".[/gray]");
		context.WriteLine("[gray]You go " + outwardKey + ".[/gray]");
		RoomRenderer.Show(context);
	}
}
