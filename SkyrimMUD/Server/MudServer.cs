using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using NLog;
using SkyrimMUD.Data;
using SkyrimMUD.Server.Commands;
using SkyrimMUD.World;

namespace SkyrimMUD.Server;

public sealed class MudServer
{
	private static readonly TimeSpan Pulse = TimeSpan.FromMilliseconds(50);

	private readonly GameData _data;
	private readonly IReadOnlyList<BaseCommand> _commands;
	private readonly IPAddress _address;
	private readonly int _port;
	private readonly ILogger _logger;
	private readonly ConcurrentQueue<TcpClient> _newClients = new();
	private readonly List<ClientSession> _sessions = [];
	private readonly List<Task> _cleanupTasks = [];
	private TcpListener? _listener;
	private CancellationTokenSource? _acceptCts;
	private Task? _acceptTask;
	private volatile bool _stopping;
	private volatile ServerSnapshot _snapshot = new(0, Array.Empty<SessionSnapshot>());
	private volatile IPEndPoint? _localEndPoint;
	private int _nextTravelerNumber;
	private long _processedCommands;
	private bool _started;

	public MudServer(GameData data, IPAddress address, int port, ILogger logger)
	{
		ArgumentNullException.ThrowIfNull(data);
		ArgumentNullException.ThrowIfNull(address);
		ArgumentOutOfRangeException.ThrowIfNegative(port);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
		ArgumentNullException.ThrowIfNull(logger);

		_data = data;
		_address = address;
		_port = port;
		_logger = logger;
		_commands = CreateCommands();
	}

	public IPEndPoint? LocalEndPoint => _localEndPoint;

	public ServerSnapshot Snapshot => _snapshot;

	public void Run(CancellationToken cancellationToken = default)
	{
		if (_started)
		{
			throw new InvalidOperationException("Server has already been started.");
		}

		_started = true;
		_stopping = false;

		var listener = new TcpListener(_address, _port);
		listener.Start();
		_listener = listener;
		_localEndPoint = (IPEndPoint)listener.LocalEndpoint;
		_acceptCts = new CancellationTokenSource();
		_logger.Info("Server listening on {EndPoint}", _localEndPoint);
		_acceptTask = AcceptLoopAsync(listener, _acceptCts.Token);

		using var registration = cancellationToken.Register(Stop);
		try
		{
			while (!_stopping)
			{
				var started = Stopwatch.GetTimestamp();
				AddNewSessions();
				ProcessInput();
				FlushOutput();
				PublishSnapshot();
				var remaining = Pulse - Stopwatch.GetElapsedTime(started);
				if (remaining > TimeSpan.Zero)
				{
					Thread.Sleep(remaining);
				}
			}
		}
		finally
		{
			Shutdown();
		}
	}

	public void Stop()
	{
		_stopping = true;
	}

	private async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancellationToken)
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			TcpClient client;
			try
			{
				client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				break;
			}
			catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
			{
				break;
			}
			catch (SocketException) when (cancellationToken.IsCancellationRequested)
			{
				break;
			}

			client.NoDelay = true;
			_newClients.Enqueue(client);
		}
	}

	private void AddNewSessions()
	{
		while (!_stopping && _newClients.TryDequeue(out var client))
		{
			var remoteEndPoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
			var connection = new TcpClientConnection(client);
			var version = ++_nextTravelerNumber;
			var session = new ClientSession(connection, version, $"Traveler {version}", _data.Config.StartRoom);
			_sessions.Add(session);
			_logger.Info("Client {Traveler} connected from {RemoteEndPoint}", session.Name, remoteEndPoint);
			connection.SendLine("[boldcyan]Welcome to " + _data.Config.GameName + ", " + session.Name + ".[/boldcyan]");
			connection.SendLine("[gray]Type 'look' to see your surroundings, or 'help' for commands.[/gray]");
			RoomRenderer.Show(
				connection,
				session.CurrentRoom,
				GetOtherOccupants(session.CurrentRoom, session).Select(occupant => occupant.Name));
		}
	}

	private void ProcessInput()
	{
		foreach (var session in _sessions)
		{
			if (!session.IsActive)
			{
				continue;
			}

			if (!session.Connection.IsConnected)
			{
				session.End();
				continue;
			}

			while (session.IsActive && session.Connection.TryTakeLine() is { } line)
			{
				_processedCommands++;
				ProcessCommand(session, line);
			}

			if (!session.Connection.IsConnected)
			{
				session.End();
			}
		}
	}

	private void ProcessCommand(ClientSession session, string line)
	{
		var input = line.Trim();
		if (input.Length == 0)
		{
			session.Connection.SendLine("[red]Please enter a command.[/red]");
			return;
		}

		var separator = input.IndexOf(' ');
		var command = (separator < 0 ? input : input[..separator]).ToLowerInvariant();
		var argument = separator < 0 ? string.Empty : input[(separator + 1)..].Trim();
		var resolution = CommandResolver.Resolve(_commands, command);
		if (resolution.IsAmbiguous)
		{
			var options = string.Join(", ", resolution.Ambiguous.Select(candidate => candidate.Names.First()));
			session.Connection.SendLine("[red]Which command? '" + command + "' is ambiguous: " + options + ".[/red]");
			return;
		}

		var resolved = resolution.Command;
		if (resolved is null)
		{
			var exactOnly = CommandResolver.ExactOnlyPrefixMatches(_commands, command);
			if (exactOnly.Count > 0)
			{
				var names = string.Join(", ", exactOnly.Select(candidate => candidate.Names.First()));
				session.Connection.SendLine("[red]Unknown command. Did you mean '" + names + "'? Type it in full.[/red]");
			}
			else
			{
				session.Connection.SendLine("[red]Unknown command. Type 'help' for a list of commands.[/red]");
			}
			return;
		}

		if (resolved.IsTerminating)
		{
			session.Connection.SendLine("[green]Goodbye, " + session.Name + ".[/green]");
			session.End();
			return;
		}

		var context = new CommandContext(this, session, command, argument);
		resolved.Execute(context);
	}

	internal ClientSession[] GetOtherOccupants(Room room, ClientSession except)
	{
		return _sessions
			.Where(s => s.IsActive && s != except && s.CurrentRoom == room)
			.OrderBy(s => s.TravelerNumber)
			.ToArray();
	}

	private static List<BaseCommand> CreateCommands()
	{
		var commands = new List<BaseCommand>
		{
			new LookCommand(),
			new MoveCommand(),
			new SayCommand(),
			new ColorCommand(),
			new QuitCommand()
		};
		commands.Add(new HelpCommand(commands));
		return commands;
	}

	private void FlushOutput()
	{
		for (var index = _sessions.Count - 1; index >= 0; index--)
		{
			var session = _sessions[index];
			if (!session.IsActive)
			{
				_sessions.RemoveAt(index);
				_logger.Info("Client {Traveler} disconnected", session.Name);
				_cleanupTasks.Add(FlushAndDisposeAsync(session.Connection));
				continue;
			}

			_ = session.Connection.FlushAsync();
		}

		for (var index = _cleanupTasks.Count - 1; index >= 0; index--)
		{
			if (_cleanupTasks[index].IsCompleted)
			{
				_cleanupTasks.RemoveAt(index);
			}
		}
	}

	private void PublishSnapshot()
	{
		var sessions = _sessions
			.Where(s => s.IsActive)
			.Select(s => new SessionSnapshot(s.TravelerNumber, s.Name, s.CurrentRoom.Id))
			.ToArray();
		_snapshot = new ServerSnapshot(_processedCommands, sessions);
	}

	private async Task FlushAndDisposeAsync(IClientConnection connection)
	{
		try
		{
			await connection.FlushAsync().ConfigureAwait(false);
		}
		catch (Exception exception)
		{
			_logger.Error(exception, "Failed to flush client connection.");
		}
		finally
		{
			await DisposeConnectionAsync(connection).ConfigureAwait(false);
		}
	}

	private async Task DisposeConnectionAsync(IClientConnection connection)
	{
		try
		{
			await connection.DisposeAsync().ConfigureAwait(false);
		}
		catch (Exception exception)
		{
			_logger.Error(exception, "Failed to dispose client connection.");
		}
	}

	private void Shutdown()
	{
		_stopping = true;
		_acceptCts?.Cancel();
		_listener?.Stop();

		if (_acceptTask is not null)
		{
			try
			{
				_acceptTask.ConfigureAwait(false).GetAwaiter().GetResult();
			}
			catch (OperationCanceledException)
			{
			}
			catch (ObjectDisposedException)
			{
			}
			catch (SocketException)
			{
			}
			catch (Exception exception)
			{
				_logger.Error(exception, "Accept loop stopped unexpectedly.");
			}
		}

		while (_newClients.TryDequeue(out var client))
		{
			client.Dispose();
		}

		var cleanupTasks = new List<Task>(_cleanupTasks);
		foreach (var session in _sessions)
		{
			_logger.Info("Client {Traveler} disconnected", session.Name);
			session.End();
			cleanupTasks.Add(DisposeConnectionAsync(session.Connection));
		}

		_sessions.Clear();
		_cleanupTasks.Clear();

		if (cleanupTasks.Count > 0)
		{
			try
			{
				Task.WhenAll(cleanupTasks).ConfigureAwait(false).GetAwaiter().GetResult();
			}
			catch (Exception exception)
			{
				_logger.Error(exception, "Error while cleaning up client connections.");
			}
		}

		_acceptCts?.Dispose();
		_acceptCts = null;
		_acceptTask = null;
		_listener = null;
		_localEndPoint = null;
		_snapshot = new ServerSnapshot(_processedCommands, Array.Empty<SessionSnapshot>());
		_logger.Info("Server stopped");
	}
}
