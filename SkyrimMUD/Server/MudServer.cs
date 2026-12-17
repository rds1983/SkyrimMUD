using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using NLog;
using SkyrimMUD.Activities;
using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;
using SkyrimMUD.Server.Commands;
using SkyrimMUD.Server.Handlers;

namespace SkyrimMUD.Server;

public sealed class MudServer
{
	private static readonly TimeSpan Pulse = TimeSpan.FromMilliseconds(50);
	private readonly IReadOnlyList<BaseCommand> _commands;
	private readonly IPAddress _address;
	private readonly int _port;
	private readonly ILogger _logger;
	private readonly TimeProvider _timeProvider;
	private readonly ConcurrentQueue<TcpClient> _newClients = new();
	private readonly List<ClientSession> _sessions = [];
	private readonly List<Task> _cleanupTasks = [];
	private TcpListener? _listener;
	private CancellationTokenSource? _acceptCts;
	private Task? _acceptTask;
	private volatile bool _stopping;
	private volatile ServerSnapshot _snapshot = new(
		0,
		Array.Empty<SessionSnapshot>(),
		0,
		Array.Empty<MobileSnapshot>());
	private volatile IPEndPoint? _localEndPoint;
	private int _nextTravelerNumber;
	private long _processedCommands;
	private long _rejectedInputs;
	private bool _started;

	public MudServer(IPAddress address, int port, ILogger logger, TimeProvider? timeProvider = null)
	{
		ArgumentNullException.ThrowIfNull(address);
		ArgumentOutOfRangeException.ThrowIfNegative(port);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
		ArgumentNullException.ThrowIfNull(logger);
		_address = address;
		_port = port;
		_logger = logger;
		_timeProvider = timeProvider ?? TimeProvider.System;
		var activities = new ActivityScheduler(
			_timeProvider,
			exception => _logger.Error(exception, "Scheduled world activity failed."));
		var mobiles = new MobileManager(Data, activities, GetOnlineCreatures, notify: NotifyCreature);
		GameContext.Activities = activities;
		GameContext.Mobiles = mobiles;
		mobiles.SpawnAll();
		activities.AddActivity(new RegenActivity(GetOnlineCreatures, Data.CharacterRules));
		activities.AddActivity(new MobileAiActivity(mobiles));
		activities.AddActivity(new RespawnActivity(mobiles));
		GameContext.Server = this;
		ResolveDefaultPlayer();
		_commands = CreateCommands();
		_logger.Info(
			"Loaded {AccountCount} account(s) and {PlayerCount} character(s).",
			Accounts.AccountCount,
			Accounts.PlayerCount);
		_logger.Info(
			"Server limits: maxConnections={MaxConnections}, maxInputLength={MaxInputLength}, idleTimeoutSeconds={IdleTimeoutSeconds}, maxCommandsPerSecond={MaxCommandsPerSecond}.",
			Data.Config.Server.MaxConnections,
			Data.Config.Server.MaxInputLength,
			Data.Config.Server.IdleTimeoutSeconds,
			Data.Config.Server.MaxCommandsPerSecond);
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
				CheckIdleTimeouts();
				GameContext.Activities.Tick();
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
		var serverConfig = Data.Config.Server;
		while (!_stopping && _newClients.TryDequeue(out var client))
		{
			var remoteEndPoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
			var connection = new TcpClientConnection(client, serverConfig.MaxInputLength);
			if (_sessions.Count(session => session.IsActive) >= serverConfig.MaxConnections)
			{
				_logger.Warn(
					"Rejected connection from {RemoteEndPoint}: maxConnections {MaxConnections} reached.",
					remoteEndPoint,
					serverConfig.MaxConnections);
				connection.SendLine("[red]Server is full. Try again later.[/red]");
				_cleanupTasks.Add(FlushAndDisposeAsync(connection));
				continue;
			}

			var version = ++_nextTravelerNumber;
			var session = new ClientSession(connection, version);
			session.RemoteEndPoint = remoteEndPoint;
			var now = _timeProvider.GetUtcNow();
			session.LastActivityAt = now;
			session.CommandBudgetUpdatedAt = now;
			session.CommandBudget = serverConfig.MaxCommandsPerSecond;
			_sessions.Add(session);
			_logger.Info(
				"Client {TravelerNumber} connected from {RemoteEndPoint}",
				session.TravelerNumber,
				session.RemoteEndPoint);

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

			while (session.IsActive && session.Connection.TryTakeInput() is { } input)
			{
				var now = _timeProvider.GetUtcNow();
				session.LastActivityAt = now;
				if (input.TooLong)
				{
					_rejectedInputs++;
					session.SendLine($"[red]Input line exceeds {Data.Config.Server.MaxInputLength} bytes.[/red]");
					continue;
				}

				if (!TryConsumeCommand(session, now))
				{
					_rejectedInputs++;
					NotifyRateLimit(session, now);
					continue;
				}

				_processedCommands++;
				session.Process(input.Text);
			}

			if (!session.Connection.IsConnected)
			{
				session.End();
			}
		}
	}

	private bool TryConsumeCommand(ClientSession session, DateTimeOffset now)
	{
		var limit = Data.Config.Server.MaxCommandsPerSecond;
		var elapsedSeconds = Math.Max(0d, (now - session.CommandBudgetUpdatedAt).TotalSeconds);
		session.CommandBudget = Math.Min(limit, session.CommandBudget + elapsedSeconds * limit);
		session.CommandBudgetUpdatedAt = now;
		if (session.CommandBudget < 1d)
		{
			return false;
		}

		session.CommandBudget -= 1d;
		return true;
	}

	private void NotifyRateLimit(ClientSession session, DateTimeOffset now)
	{
		if (now - session.LastRateLimitWarningAt < TimeSpan.FromSeconds(1))
		{
			return;
		}

		session.LastRateLimitWarningAt = now;
		session.SendLine("[red]You are sending commands too quickly. Please slow down.[/red]");
	}

	private void CheckIdleTimeouts()
	{
		var idleTimeoutSeconds = Data.Config.Server.IdleTimeoutSeconds;
		if (idleTimeoutSeconds <= 0)
		{
			return;
		}

		var timeout = TimeSpan.FromSeconds(idleTimeoutSeconds);
		var now = _timeProvider.GetUtcNow();
		foreach (var session in _sessions)
		{
			if (!session.IsActive || now - session.LastActivityAt < timeout)
			{
				continue;
			}

			_logger.Info(
				"Client {TravelerNumber} ({SessionName}) timed out after {IdleTimeoutSeconds}s of inactivity.",
				session.TravelerNumber,
				session.Name,
				idleTimeoutSeconds);
			session.SendLine("[red]Disconnected due to inactivity.[/red]");
			session.End();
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
		_logger.Info(
			"Client {TravelerNumber} disconnected for reconnect takeover of {CharacterName}.",
			session.TravelerNumber,
			session.Player?.Name);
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

		player.MoveTo(session.CurrentRoom);
		try
		{
			Accounts.SavePlayer(session.Account, player);
		}
		catch (Exception exception)
		{
			_logger.Error(
				exception,
				"Failed to save character {Character} for account {AccountName} (client {TravelerNumber}).",
				player.Name,
				session.Account.Name,
				session.TravelerNumber);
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
		session.CurrentRoom = player.CurrentRoom ?? Data.Config.StartRoom;
		player.MoveTo(session.CurrentRoom);
		_logger.Info(
			"Client {TravelerNumber} auto-playing DefaultPlayer {Player}.",
			session.TravelerNumber,
			player.Name);
		session.StartLogging(account, player);
		session.SendLine("[gray]Auto-login as " + player.Name + " (DefaultPlayer).[/gray]");
		LogSessionEntered(session);
		session.SetHandler(new GameHandler(session));
	}

	internal void LogSessionEntered(ClientSession session)
	{
		_logger.Info(
			"Client {TravelerNumber} entered the world as {CharacterName} (account {AccountName}) in room {RoomId}.",
			session.TravelerNumber,
			session.Player?.Name,
			session.Account?.Name,
			session.CurrentRoom.Id);
	}

	private void NotifyCreature(Creature creature, string message)
	{
		if (creature is not Player player)
		{
			return;
		}

		var session = FindPlayerSession(player);
		if (session is null)
		{
			return;
		}

		session.SendLine(message);
		session.Prompt();
	}

	private IEnumerable<Creature> GetOnlineCreatures()
	{
		return _sessions
			.Where(session => session.IsActive && session.Player is not null)
			.Select(session => (Creature)session.Player!)
			.ToArray();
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
			new StatsCommand(),
			new SkillsCommand(),
			new PerksCommand(),
			new RaiseSkillCommand(),
			new AllocateAttributeCommand(),
			new LearnPerkCommand(),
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
				_logger.Info(
					"Client {TravelerNumber} ({RemoteEndPoint}) disconnected as {SessionName}.",
					session.TravelerNumber,
					session.RemoteEndPoint,
					session.Name);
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
		var mobiles = GameContext.Mobiles.Instances
			.Select(mobile => new MobileSnapshot(
				mobile.Definition.Id,
				mobile.CurrentRoom?.Id ?? 0,
				mobile.CurrentHealth,
				mobile.Target?.Name))
			.ToArray();
		_snapshot = new ServerSnapshot(_processedCommands, sessions, _rejectedInputs, mobiles);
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
		GameContext.Activities.Stop();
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
			_logger.Info(
				"Client {TravelerNumber} ({RemoteEndPoint}) disconnected during shutdown as {SessionName}.",
				session.TravelerNumber,
				session.RemoteEndPoint,
				session.Name);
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
		_snapshot = new ServerSnapshot(
			_processedCommands,
			Array.Empty<SessionSnapshot>(),
			_rejectedInputs,
			Array.Empty<MobileSnapshot>());
		_logger.Info("Server stopped");
	}
}
