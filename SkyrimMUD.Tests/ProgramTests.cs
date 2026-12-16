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
		await target.WaitForAsync("Server listening on").WaitAsync(TimeSpan.FromSeconds(5));
		cancellation.Cancel();
		var exitCode = await runTask.WaitAsync(TimeSpan.FromSeconds(5));

		Assert.Equal(0, exitCode);

		var logs = target.Snapshot();
		Assert.Contains(logs, entry => entry.Contains("SkyrimMUD starting", StringComparison.Ordinal));
		Assert.Contains(logs, entry => entry.Contains("Loaded game 'Test Game': 1 area(s), 7 room(s)", StringComparison.Ordinal));
		Assert.Contains(logs, entry => entry.Contains("Using config file", StringComparison.Ordinal));
		Assert.Contains(logs, entry => entry.Contains($"Server listening on 127.0.0.1:{port}", StringComparison.Ordinal));
		Assert.Contains(logs, entry => entry.Contains("Server stopped", StringComparison.Ordinal));
		Assert.Contains(logs, entry => entry.Contains("SkyrimMUD stopped", StringComparison.Ordinal));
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
