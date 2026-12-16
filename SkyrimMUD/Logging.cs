using NLog;
using NLog.Config;
using NLog.Targets;

namespace SkyrimMUD;

public static class Logging
{
    public const string ConsoleTargetName = "console";

    public const string Layout =
        "${longdate} [${uppercase:${level}}] ${logger}: ${message}${onexception:${newline}${exception:format=tostring}}";

    public static LoggingConfiguration CreateConfiguration()
    {
        var configuration = new LoggingConfiguration();
        var consoleTarget = new ConsoleTarget(ConsoleTargetName)
        {
            Layout = Layout
        };

        configuration.AddRule(LogLevel.Info, LogLevel.Fatal, consoleTarget);
        return configuration;
    }

    public static void Configure()
    {
        LogManager.Configuration = CreateConfiguration();
    }
}
