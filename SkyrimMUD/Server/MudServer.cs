using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using NLog;
using SkyrimMUD.Data;
using SkyrimMUD.Model;
using SkyrimMUD.Server.Commands;
using SkyrimMUD.Server.Handlers;
using SkyrimMUD.World;

namespace SkyrimMUD.Server;

public sealed class MudServer
{
	private static readonly TimeSpan Pulse = TimeSpan.FromMilliseconds(50);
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

	public MudServer(IPAddress address, int port, ILogger logger)
	{
		ArgumentNullException.ThrowIfNull(address);
		ArgumentOutOfRangeException.ThrowIfNegative(port);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
		ArgumentNullException.ThrowIfNull(logger);
		_address = address;
		_port = port;
		_logger = logger;
		GameContext.Server = this;
		ResolveDefaultPlayer();
		_commands = CreateCommands();
		_logger.Info(
			"Loaded {AccountCount} account(s) and {PlayerCount} character(s).",
			Accounts.AccountCount,
			Accounts.PlayerCount);
	}

	public IPEndPoint? LocalEndPoint => _localEndPoint;

	public ServerSnapshot Snapshot => _snapshot;

	private static GameData Data => GameContext.GameData;

	private static AccountStore Accounts => GameContext.Accounts;

	internal IReadOnlyList<BaseCommand> Commands => _commands;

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
			var session = new ClientSession(connection, version);
			_sessions.Add(session);
			_logger.Info("Client {Traveler} connected from {RemoteEndPoint}", session.Name, remoteEndPoint);

			var defaultPlayer = GetDefaultPlayerForNewSession();
			if (defaultPlayer?.Account is { } account)
			{
				EnterDefaultPlayer(session, account, defaultPlayer);
				continue;
			}

			session.SetHandler(new LoginHandler(session));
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
				session.Process(line);
			}

			if (!session.Connection.IsConnected)
			{
				session.End();
			}
		}
	}

	internal bool IsPlayerOnline(Player player)
	{
		return FindPlayerSession(player) is not null;
	}

	internal ClientSession? FindPlayerSession(Player player)
	{
		return _sessions.FirstOrDefault(session => session.IsActive && ReferenceEquals(session.Player, player));
	}

	internal void DisconnectForReconnect(ClientSession session)
	{
		SavePlayerState(session);
		session.StopLogging();
		session.Player = null;
		session.Account = null;
		session.Name = "Traveler " + session.TravelerNumber;
		session.SendLine("[red]Your connection was replaced by a new login.[/red]");
		session.End();
	}

	internal void SavePlayerState(ClientSession session)
	{
		if (session.Player is not { } player || session.Account is null)
		{
			return;
		}

		player.CurrentRoomId = session.CurrentRoom.Id;
		try
		{
			Accounts.SavePlayer(session.Account, player);
		}
		catch (Exception exception)
		{
			_logger.Error(exception, "Failed to save character {Character}.", player.Name);
		}
	}

	private void ResolveDefaultPlayer()
	{
		if (Data.Config.DefaultPlayer is not { } stub)
		{
			return;
		}

		var player = Accounts.FindPlayer(stub.Name);
		if (player is null)
		{
			_logger.Warn("DefaultPlayer '{DefaultPlayer}' was not found; normal login will be used.", stub.Name);
			Data.Config.DefaultPlayer = null;
			return;
		}

		Data.Config.DefaultPlayer = player;
	}

	private Player? GetDefaultPlayerForNewSession()
	{
		if (Data.Config.DefaultPlayer is not { } player)
		{
			return null;
		}

		return _sessions.Any(session =>
				session.IsActive && (session.Account is not null || session.Player is not null))
			? null
			: player;
	}

	private void EnterDefaultPlayer(ClientSession session, Account account, Player player)
	{
		player.LastLoginAtUtc = DateTime.UtcNow;
		try
		{
			Accounts.SavePlayer(account, player);
		}
		catch (GameActionException exception)
		{
			_logger.Error(exception, "Failed to save default player {Player}.", player.Name);
		}

		session.Account = account;
		session.Player = player;
		session.Name = player.Name;
		session.CurrentRoom = Data.Rooms.TryGetValue(player.CurrentRoomId, out var savedRoom)
			? savedRoom
			: Data.Config.StartRoom;
		_logger.Info("Auto-playing default player {Player}.", player.Name);
		session.StartLogging(account, player);
		session.SendLine("[gray]Auto-login as " + player.Name + " (DefaultPlayer).[/gray]");
		session.SetHandler(new GameHandler(session));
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
				SavePlayerState(session);
				session.StopLogging();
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
			SavePlayerState(session);
			session.StopLogging();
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
