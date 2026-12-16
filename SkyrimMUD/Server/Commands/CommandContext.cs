using SkyrimMUD.World;

namespace SkyrimMUD.Server.Commands;

internal sealed class CommandContext
{
	private readonly MudServer _server;

	public CommandContext(MudServer server, ClientSession session, string command, string argument)
	{
		ArgumentNullException.ThrowIfNull(server);
		ArgumentNullException.ThrowIfNull(session);
		ArgumentNullException.ThrowIfNull(command);
		ArgumentNullException.ThrowIfNull(argument);

		_server = server;
		Session = session;
		Command = command;
		Argument = argument;
	}

	public ClientSession Session { get; }

	public string Command { get; }

	public string Argument { get; }

	public Room CurrentRoom
	{
		get => Session.CurrentRoom;
		set => Session.CurrentRoom = value;
	}

	public void WriteLine(string text)
	{
		Session.Connection.SendLine(text);
	}

	public IReadOnlyList<ClientSession> GetOtherOccupants(Room room)
	{
		return _server.GetOtherOccupants(room, Session);
	}

	public void TellRoom(Room room, string text)
	{
		foreach (var occupant in _server.GetOtherOccupants(room, Session))
		{
			occupant.Connection.SendLine(text);
		}
	}
}
