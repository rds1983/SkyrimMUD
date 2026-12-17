using System.Net;
using System.Net.Sockets;
using SkyrimMUD.Data;

namespace SkyrimMUD.Tests;

public class ProgramTests
{
	[Fact]
	public async Task Run_loads_game_starts_server_and_shuts_down_on_cancel()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var port = GetAvailablePort();
		dataDirectory.Write("config.json", $$"""
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"server": {
					"host": "127.0.0.1",
					"port": {{port}}
				}
			}
			""");
		var target = new TestLogTarget();
		var logger = target.CreateLogger();
		using var cancellation = new CancellationTokenSource();

		var runTask = Task.Run(() => Program.Run(logger, dataDirectory.Root, cancellation.Token));
		await WaitUntilListeningAsync(port);
		cancellation.Cancel();
		var exitCode = await runTask.WaitAsync(TimeSpan.FromSeconds(5));

		Assert.Equal(0, exitCode);
		Assert.NotEmpty(target.Snapshot());
	}

	[Fact]
	public void Run_throws_when_game_data_is_invalid()
	{
		using var dataDirectory = new TempDataDirectory();
		var logger = new TestLogTarget().CreateLogger();

		var exception = Assert.Throws<GameDataLoadException>(
			() => Program.Run(logger, dataDirectory.Root, CancellationToken.None));

		Assert.NotEmpty(exception.Errors);
	}

	[Fact]
	public void Run_rejects_missing_logger()
	{
		Assert.Throws<ArgumentNullException>(
			() => Program.Run(null!, "unused", CancellationToken.None));
	}

	[Fact]
	public void ResolveDataDirectory_uses_first_argument()
	{
		var path = Path.Combine(Path.GetTempPath(), "SkyrimMUD-custom-data");
		Assert.Equal(Path.GetFullPath(path), Program.ResolveDataDirectory([path]));
	}

	[Fact]
	public void ResolveDataDirectory_throws_when_argument_missing()
	{
		Assert.Throws<ArgumentException>(() => Program.ResolveDataDirectory([]));
		Assert.Throws<ArgumentException>(() => Program.ResolveDataDirectory([""]));
		Assert.Throws<ArgumentException>(() => Program.ResolveDataDirectory(["   "]));
	}

	private static async Task WaitUntilListeningAsync(int port)
	{
		var deadline = DateTime.UtcNow.AddSeconds(5);
		while (true)
		{
			using var client = new TcpClient();
			try
			{
				await client.ConnectAsync(IPAddress.Loopback, port);
				return;
			}
			catch (SocketException)
			{
				if (DateTime.UtcNow >= deadline)
				{
					throw new TimeoutException("Server did not start listening.");
				}

				await Task.Delay(10);
			}
		}
	}

	private static int GetAvailablePort()
	{
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		try
		{
			return ((IPEndPoint)listener.LocalEndpoint).Port;
		}
		finally
		{
			listener.Stop();
		}
	}
}
