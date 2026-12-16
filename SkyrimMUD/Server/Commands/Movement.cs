using SkyrimMUD.World;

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
			context.WriteLine($"You cannot go {outwardKey} from here.");
			return;
		}

		context.TellRoom(from, $"{context.Session.Name} leaves {outwardKey}.");
		context.CurrentRoom = destination;
		context.TellRoom(destination, $"{context.Session.Name} arrives from the {inwardKey}.");
		RoomRenderer.Show(context);
	}
}
