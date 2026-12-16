using NLog;
using NLog.Config;
using NLog.Targets;

namespace SkyrimMUD.Tests;

public class ProgramTests
{
    [Fact]
    public void Run_logs_startup_message_and_returns_success()
    {
        var target = new MemoryTarget("memory");
        var configuration = new LoggingConfiguration();
        configuration.AddRule(LogLevel.Info, LogLevel.Fatal, target);

        var logFactory = new LogFactory();
        logFactory.Configuration = configuration;
        var logger = logFactory.GetLogger("SkyrimMUD.Tests");

        var exitCode = Program.Run(logger);

        Assert.Equal(0, exitCode);
        Assert.Contains(target.Logs, entry => entry.Contains("SkyrimMUD starting", StringComparison.Ordinal));
    }

    [Fact]
    public void Run_rejects_missing_logger()
    {
        Assert.Throws<ArgumentNullException>(() => Program.Run(null!));
    }
}
