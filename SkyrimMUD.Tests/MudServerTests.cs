using System.Net;
using System.Net.Sockets;
using SkyrimMUD.Data;
using SkyrimMUD.Server;

namespace SkyrimMUD.Tests;

public class MudServerTests
{
	[Fact]
	public async Task Clients_walk_all_six_directions_see_occupants_and_handle_invalid_exits()
	{
		await using var fixture = await MudServerFixture.StartAsync();

		using var first = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var oneClient = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);
		var firstSession = Assert.Single(oneClient.Sessions);
		Assert.Equal(1, firstSession.CurrentRoomId);

		using var second = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var twoClients = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 2);
		var secondSession = Assert.Single(
			twoClients.Sessions,
			session => session.TravelerNumber != firstSession.TravelerNumber);
		Assert.All(twoClients.Sessions, session => Assert.Equal(1, session.CurrentRoomId));

		await fixture.ExecuteAsync(first, "look");
		var lookLines = await first.ReadUntilAsync(
			line => line.Contains(secondSession.Name, StringComparison.Ordinal));
		var lookOutput = string.Join("\n", lookLines);
		Assert.Contains("Hub", lookOutput);
		Assert.Contains("A hub room.", lookOutput);
		Assert.Contains("west", lookOutput);
		Assert.Contains(lookLines, line => line.Contains('\u001b'));
		Assert.Contains(secondSession.Name, lookOutput);

		await fixture.ExecuteAsync(first, "say hello there");
		var sayLines = await second.ReadUntilAsync(
			line => line.Contains("hello there", StringComparison.Ordinal));
		Assert.Contains(sayLines, line => line.Contains("hello there", StringComparison.Ordinal));

		var trips = new (string Direction, string ReturnDirection, int DestinationRoomId)[]
		{
			("west", "east", 2),
			("east", "west", 3),
			("north", "south", 4),
			("south", "north", 5),
			("up", "down", 6),
			("down", "up", 7)
		};

		foreach (var (direction, returnDirection, destinationRoomId) in trips)
		{
			await fixture.ExecuteAsync(first, direction);
			var moved = await fixture.WaitForAsync(
				snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == destinationRoomId);
			Assert.Equal(1, RoomOf(moved, secondSession.TravelerNumber));

			await fixture.ExecuteAsync(first, returnDirection);
			var returned = await fixture.WaitForAsync(
				snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == 1);
			Assert.Equal(1, RoomOf(returned, secondSession.TravelerNumber));
		}

		await fixture.ExecuteAsync(first, "west");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == 2);

		var blocked = await fixture.ExecuteAsync(first, "north");
		Assert.Equal(2, RoomOf(blocked, firstSession.TravelerNumber));

		var unknownDirection = await fixture.ExecuteAsync(first, "northeast");
		Assert.Equal(2, RoomOf(unknownDirection, firstSession.TravelerNumber));

		await fixture.ExecuteAsync(first, "east");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == 1);

		var beforeQuit = fixture.Server.Snapshot.ProcessedCommands;
		await first.SendAsync("quit");
		var afterQuit = await fixture.WaitForAsync(
			snapshot => snapshot.ProcessedCommands > beforeQuit && snapshot.Sessions.Count == 1);
		Assert.DoesNotContain(afterQuit.Sessions, session => session.TravelerNumber == firstSession.TravelerNumber);

		var beforeSecondQuit = afterQuit.ProcessedCommands;
		await second.SendAsync("quit");
		var afterSecondQuit = await fixture.WaitForAsync(
			snapshot => snapshot.ProcessedCommands > beforeSecondQuit && snapshot.Sessions.Count == 0);
		Assert.Empty(afterSecondQuit.Sessions);
	}

	[Fact]
	public async Task Stop_closes_active_clients_and_releases_listener()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		var endpoint = fixture.EndPoint;
		using var client = await TestMudClient.ConnectAsync(endpoint);
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);

		await fixture.StopAsync();

		Assert.Empty(fixture.Server.Snapshot.Sessions);
		using var reconnect = new TcpClient();
		await Assert.ThrowsAnyAsync<SocketException>(
			() => reconnect.ConnectAsync(endpoint.Address, endpoint.Port));
	}

	[Fact]
	public async Task Shortened_commands_work_but_quit_must_be_typed_in_full()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var initial = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);
		var session = Assert.Single(initial.Sessions);

		await fixture.ExecuteAsync(client, "nor");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 4);

		await fixture.ExecuteAsync(client, "sou");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 1);

		await fixture.ExecuteAsync(client, "lo");

		var beforeShortened = fixture.Server.Snapshot.ProcessedCommands;
		await client.SendAsync("qui");
		var afterQui = await fixture.WaitForAsync(snapshot => snapshot.ProcessedCommands > beforeShortened);
		Assert.Single(afterQui.Sessions);

		var beforeQ = afterQui.ProcessedCommands;
		await client.SendAsync("q");
		var afterQ = await fixture.WaitForAsync(snapshot => snapshot.ProcessedCommands > beforeQ);
		Assert.Single(afterQ.Sessions);

		var beforeQuit = afterQ.ProcessedCommands;
		await client.SendAsync("quit");
		var afterQuit = await fixture.WaitForAsync(
			snapshot => snapshot.ProcessedCommands > beforeQuit && snapshot.Sessions.Count == 0);
		Assert.Empty(afterQuit.Sessions);
	}

	[Fact]
	public async Task Color_command_toggles_ansi_output_and_strips_markup_when_off()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);
		await client.ReadUntilAsync(line => line.Contains("west"));

		await fixture.ExecuteAsync(client, "color");
		await fixture.ExecuteAsync(client, "look");
		var colorOffLines = await client.ReadUntilAsync(line => line.Contains("west"));
		Assert.DoesNotContain(colorOffLines, line => line.Contains('\u001b'));
		Assert.DoesNotContain(colorOffLines, line => line.Contains("[bold"));

		await fixture.ExecuteAsync(client, "color");
		await fixture.ExecuteAsync(client, "look");
		var colorOnLines = await client.ReadUntilAsync(line => line.Contains("west"));
		Assert.Contains(colorOnLines, line => line.Contains('\u001b'));
	}

	private static int RoomOf(ServerSnapshot snapshot, int travelerNumber)
	{
		return snapshot.Sessions.Single(session => session.TravelerNumber == travelerNumber).CurrentRoomId;
	}

	private sealed class MudServerFixture : IAsyncDisposable
	{
		private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);
		private readonly TempDataDirectory _dataDirectory;
		private readonly CancellationTokenSource _cancellation;
		private readonly Task _runTask;

		private MudServerFixture(
			TempDataDirectory dataDirectory,
			TestLogTarget logTarget,
			MudServer server,
			CancellationTokenSource cancellation,
			Task runTask)
		{
			_dataDirectory = dataDirectory;
			LogTarget = logTarget;
			Server = server;
			_cancellation = cancellation;
			_runTask = runTask;
		}

		public TestLogTarget LogTarget { get; }

		public MudServer Server { get; }

		public IPEndPoint EndPoint =>
			Server.LocalEndPoint ?? throw new InvalidOperationException("Server is not listening.");

		public static async Task<MudServerFixture> StartAsync()
		{
			var dataDirectory = new TempDataDirectory();
			dataDirectory.WriteValidGame();
			var data = GameDataLoader.Load(dataDirectory.Root);
			var logTarget = new TestLogTarget();
			var logger = logTarget.CreateLogger();
			var server = new MudServer(data, IPAddress.Loopback, 0, logger);
			var cancellation = new CancellationTokenSource();
			var runTask = Task.Run(() => server.Run(cancellation.Token));
			var fixture = new MudServerFixture(dataDirectory, logTarget, server, cancellation, runTask);
			await fixture.WaitUntilAsync(() => server.LocalEndPoint is not null, "Server did not start listening.");
			return fixture;
		}

		public async Task<ServerSnapshot> WaitForAsync(Func<ServerSnapshot, bool> predicate)
		{
			var deadline = DateTime.UtcNow + WaitTimeout;
			while (true)
			{
				var snapshot = Server.Snapshot;
				if (predicate(snapshot))
				{
					return snapshot;
				}

				if (_runTask.IsCompleted)
				{
					await _runTask;
					throw new InvalidOperationException("Server stopped before the expected state was reached.");
				}

				if (DateTime.UtcNow >= deadline)
				{
					throw new TimeoutException("Timed out waiting for server state.");
				}

				await Task.Delay(10);
			}
		}

		public async Task<ServerSnapshot> ExecuteAsync(TestMudClient client, string command)
		{
			var before = Server.Snapshot.ProcessedCommands;
			await client.SendAsync(command);
			return await WaitForAsync(snapshot => snapshot.ProcessedCommands > before);
		}

		public async Task StopAsync()
		{
			_cancellation.Cancel();
			try
			{
				await _runTask.WaitAsync(WaitTimeout);
			}
			catch (TimeoutException exception)
			{
				var logs = string.Join(Environment.NewLine, LogTarget.Snapshot());
				throw new TimeoutException($"Server did not stop within {WaitTimeout}.{Environment.NewLine}{logs}", exception);
			}
		}

		public async ValueTask DisposeAsync()
		{
			await StopAsync();
			_cancellation.Dispose();
			_dataDirectory.Dispose();
		}

		private async Task WaitUntilAsync(Func<bool> predicate, string failureMessage)
		{
			var deadline = DateTime.UtcNow + WaitTimeout;
			while (!predicate())
			{
				if (_runTask.IsCompleted)
				{
					await _runTask;
					throw new InvalidOperationException(failureMessage);
				}

				if (DateTime.UtcNow >= deadline)
				{
					throw new TimeoutException(failureMessage);
				}

				await Task.Delay(10);
			}
		}
	}
}
