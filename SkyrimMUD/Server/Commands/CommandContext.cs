using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class CommandContext
{
	private readonly ClientSession? _session;
	private DateTimeOffset? _now;

	public CommandContext(ClientSession session, string command, string argument)
		: this(
			session?.Player ?? throw new InvalidOperationException("Session has no player in the world."),
			command,
			argument,
			session)
	{
	}

	public CommandContext(
		Creature actor,
		string command,
		string argument,
		ClientSession? session = null,
		DateTimeOffset? now = null)
	{
		ArgumentNullException.ThrowIfNull(actor);
		ArgumentNullException.ThrowIfNull(command);
		ArgumentNullException.ThrowIfNull(argument);

		Actor = actor;
		_session = session;
		Command = command;
		Argument = argument;
		_now = now;
	}

	public Creature Actor { get; }

	public ClientSession? Session => _session;

	public string Command { get; }

	public string Argument { get; }

	public DateTimeOffset Now => _now ??= GameContext.Activities.Now;

	public Room CurrentRoom
	{
		get => Actor.CurrentRoom
			?? throw new InvalidOperationException($"Creature '{Actor.Name}' is not in a room.");
		set
		{
			ArgumentNullException.ThrowIfNull(value);
			Actor.MoveTo(value);
			if (_session is not null)
			{
				_session.CurrentRoom = value;
			}
		}
	}

	public void WriteLine(string text)
	{
		_session?.SendLine(text);
	}

	public IReadOnlyList<Creature> GetRoomCreatures(Room room)
	{
		return GameContext.GetRoomCreatures(room);
	}

	public IReadOnlyList<Creature> GetAllCreatures()
	{
		return GameContext.GetAllCreatures();
	}

	public Creature? FindCreature(string keyword)
	{
		return string.IsNullOrWhiteSpace(keyword)
			? null
			: Creature.FindByKeyword(GetRoomCreatures(CurrentRoom), keyword);
	}

	public void TellRoom(Room room, Creature except, string text)
	{
		TellRoom(room, except, _ => text);
	}

	public void TellRoom(Room room, Creature except, Func<Creature, string> render)
	{
		ArgumentNullException.ThrowIfNull(room);
		ArgumentNullException.ThrowIfNull(except);
		ArgumentNullException.ThrowIfNull(render);

		foreach (var creature in GetRoomCreatures(room))
		{
			if (ReferenceEquals(creature, except) || creature is not Player player)
			{
				continue;
			}

			SendTo(player, render);
		}
	}

	public void TellGame(Creature except, string text)
	{
		TellGame(except, _ => text);
	}

	public void TellGame(Creature except, Func<Creature, string> render)
	{
		ArgumentNullException.ThrowIfNull(except);
		ArgumentNullException.ThrowIfNull(render);

		foreach (var creature in GetAllCreatures())
		{
			if (ReferenceEquals(creature, except) || creature is not Player player)
			{
				continue;
			}

			SendTo(player, render);
		}
	}

	public void SendTo(Creature target, string text)
	{
		SendTo(target, _ => text);
	}

	public void SendTo(Creature target, Func<Creature, string> render)
	{
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(render);
		if (target is not Player player || player.Session is not { } session)
		{
			return;
		}

		session.SendLine(render(player));
		session.Prompt();
	}

	public CommandContext WithCommand(string command, string argument)
	{
		return new CommandContext(Actor, command, argument, _session, _now);
	}
}
