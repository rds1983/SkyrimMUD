using NLog;
using NLog.Config;
using NLog.Targets;
using SkyrimMUD.Data;

namespace SkyrimMUD.Tests;

public class ProgramTests
{
	[Fact]
	public void Run_logs_startup_and_loaded_world_then_returns_success()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var (logger, target) = CreateLogger();

		var exitCode = Program.Run(logger, dataDirectory.Root);

		Assert.Equal(0, exitCode);
		Assert.Contains(target.Logs, entry => entry.Contains("SkyrimMUD starting", StringComparison.Ordinal));
		Assert.Contains(
			target.Logs,
			entry => entry.Contains("Loaded game 'Test Game'", StringComparison.Ordinal)
				&& entry.Contains("1 area(s)", StringComparison.Ordinal)
				&& entry.Contains("7 room(s)", StringComparison.Ordinal));
	}

	[Fact]
	public void Run_throws_when_game_data_is_invalid()
	{
		using var dataDirectory = new TempDataDirectory();
		var (logger, _) = CreateLogger();

		var exception = Assert.Throws<GameDataLoadException>(() => Program.Run(logger, dataDirectory.Root));

		Assert.NotEmpty(exception.Errors);
	}

	[Fact]
	public void Run_rejects_missing_logger()
	{
		Assert.Throws<ArgumentNullException>(() => Program.Run(null!));
	}

	private static (ILogger Logger, MemoryTarget Target) CreateLogger()
	{
		var target = new MemoryTarget("memory");
		var configuration = new LoggingConfiguration();
		configuration.AddRule(LogLevel.Info, LogLevel.Fatal, target);

		var logFactory = new LogFactory();
		logFactory.Configuration = configuration;
		return (logFactory.GetLogger("SkyrimMUD.Tests"), target);
	}
}
