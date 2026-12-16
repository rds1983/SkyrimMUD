using SkyrimMUD.World;

namespace SkyrimMUD.Server;

internal sealed class ClientSession
{
	public ClientSession(IClientConnection connection, int travelerNumber, string name, Room startRoom)
	{
		Connection = connection;
		TravelerNumber = travelerNumber;
		Name = name;
		CurrentRoom = startRoom;
	}

	public IClientConnection Connection { get; }

	public int TravelerNumber { get; }

	public string Name { get; }

	public Room CurrentRoom { get; set; }

	public bool IsActive { get; private set; } = true;

	public void End()
	{
		IsActive = false;
	}
}
