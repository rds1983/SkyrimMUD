using SkyrimMUD.World;

namespace SkyrimMUD.Server.Commands;

internal static class RoomRenderer
{
	public static void Show(CommandContext context)
	{
		var room = context.CurrentRoom;
		var names = context.GetOtherOccupants(room).Select(session => session.Name).ToArray();
		Show(context.Session.Connection, room, names);
	}

	public static void Show(IClientConnection connection, Room room, IEnumerable<string> otherOccupants)
	{
		var names = otherOccupants.ToArray();
		var exits = new List<string>();
		foreach (var direction in Directions.All)
		{
			if (room.Exits.ContainsKey(direction))
			{
				exits.Add(Directions.ToKey(direction));
			}
		}

		connection.SendLine(string.Empty);
		connection.SendLine("[boldcyan]" + room.Name + "[/boldcyan]");
		connection.SendLine(string.Empty);
		connection.SendLine(room.Description);
		connection.SendLine(string.Empty);

		if (names.Length > 0)
		{
			connection.SendLine("[boldyellow]Also here: " + string.Join(", ", names) + "[/boldyellow]");
		}
		else
		{
			connection.SendLine("[gray]Also here: no one.[/gray]");
		}

		if (exits.Count > 0)
		{
			connection.SendLine("[boldgreen]Exits: " + string.Join(", ", exits) + ".[/boldgreen]");
		}
		else
		{
			connection.SendLine("[gray]Exits: none.[/gray]");
		}
	}
}
