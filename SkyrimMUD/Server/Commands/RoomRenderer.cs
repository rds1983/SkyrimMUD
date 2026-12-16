using SkyrimMUD.World;

namespace SkyrimMUD.Server.Commands;

internal static class RoomRenderer
{
	public static void Show(CommandContext context)
	{
		var room = context.CurrentRoom;
		var others = context.GetOtherOccupants(room).Select(session => session.Name).ToArray();
		Show(context.Session.Connection, room, others);
	}

	public static void Show(IClientConnection connection, Room room, IEnumerable<string> otherOccupants)
	{
		var names = otherOccupants.ToArray();
		var exits = Directions.All
			.Where(direction => room.Exits.ContainsKey(direction))
			.Select(Directions.ToKey)
			.ToArray();
		var exitList = exits.Length > 0 ? string.Join(", ", exits) : "none";

		connection.SendLine(room.Name);
		connection.SendLine(room.Description);
		connection.SendLine($"Exits: {exitList}");
		connection.SendLine(names.Length > 0
			? $"Also here: {string.Join(", ", names)}"
			: "Also here: no one.");
	}
}
