using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal static class RoomRenderer
{
	public static void Show(CommandContext context)
	{
		var room = context.CurrentRoom;
		var names = context.GetOtherOccupants(room)
			.Select(session => session.Name)
			.Concat(context.GetRoomMobiles(room).Select(mobile => mobile.Name))
			.ToArray();
		var exits = new List<string>();
		foreach (var direction in Directions.All)
		{
			if (room.Exits.ContainsKey(direction))
			{
				exits.Add(Directions.ToKey(direction));
			}
		}

		context.WriteLine(string.Empty);
		context.WriteLine("[boldcyan]" + room.Name + "[/boldcyan]");
		context.WriteLine(string.Empty);
		context.WriteLine(room.Description);
		context.WriteLine(string.Empty);

		if (names.Length > 0)
		{
			context.WriteLine("[boldyellow]Also here: " + string.Join(", ", names) + "[/boldyellow]");
		}

		if (exits.Count > 0)
		{
			context.WriteLine("[boldgreen]Exits: " + string.Join(", ", exits) + ".[/boldgreen]");
		}
		else
		{
			context.WriteLine("[gray]Exits: none.[/gray]");
		}
	}
}
