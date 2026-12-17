using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public static class RoomPathfinder
{
	public static int? GetDistance(Room from, Room to)
	{
		ArgumentNullException.ThrowIfNull(from);
		ArgumentNullException.ThrowIfNull(to);
		return TryFindPath(from, to, out var distance, out _) ? distance : null;
	}

	public static Room? GetNextRoom(Room from, Room to)
	{
		ArgumentNullException.ThrowIfNull(from);
		ArgumentNullException.ThrowIfNull(to);
		return TryFindPath(from, to, out _, out var nextRoom) ? nextRoom : null;
	}

	public static Direction? GetDirection(Room from, Room to)
	{
		ArgumentNullException.ThrowIfNull(from);
		ArgumentNullException.ThrowIfNull(to);
		foreach (var direction in Directions.All)
		{
			if (from.Exits.TryGetValue(direction, out var destination)
				&& ReferenceEquals(destination, to))
			{
				return direction;
			}
		}

		return null;
	}

	private static bool TryFindPath(Room from, Room to, out int distance, out Room? nextRoom)
	{
		distance = 0;
		nextRoom = null;
		if (ReferenceEquals(from, to))
		{
			return true;
		}

		var queue = new Queue<Room>();
		var distances = new Dictionary<Room, int> { [from] = 0 };
		var firstSteps = new Dictionary<Room, Room>();
		queue.Enqueue(from);

		while (queue.Count > 0)
		{
			var current = queue.Dequeue();
			var currentDistance = distances[current];
			foreach (var direction in Directions.All)
			{
				if (!current.Exits.TryGetValue(direction, out var neighbor)
					|| distances.ContainsKey(neighbor))
				{
					continue;
				}

				var neighborDistance = currentDistance + 1;
				distances[neighbor] = neighborDistance;
				firstSteps[neighbor] = ReferenceEquals(current, from)
					? neighbor
					: firstSteps[current];

				if (ReferenceEquals(neighbor, to))
				{
					distance = neighborDistance;
					nextRoom = firstSteps[neighbor];
					return true;
				}

				queue.Enqueue(neighbor);
			}
		}

		return false;
	}
}
