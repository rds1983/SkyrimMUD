namespace SkyrimMUD.World;

public sealed class Area
{
	public required string Id { get; init; }

	public required string Name { get; init; }

	public required RoomIdRange RoomIdRange { get; init; }

	public required List<Room> Rooms { get; init; }
}
