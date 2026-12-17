using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class CommandContext
{
	public CommandContext(ClientSession session, string command, string argument)
	{
		ArgumentNullException.ThrowIfNull(session);
		ArgumentNullException.ThrowIfNull(command);
		ArgumentNullException.ThrowIfNull(argument);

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
		Session.SendLine(text);
	}

	public IReadOnlyList<ClientSession> GetOtherOccupants(Room room)
	{
		return GameContext.Server.GetOtherOccupants(room, Session);
	}

	public void TellRoom(Room room, string text)
	{
		foreach (var occupant in GameContext.Server.GetOtherOccupants(room, Session))
		{
			occupant.SendLine(text);
			occupant.Prompt();
		}
	}
}
