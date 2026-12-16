using NLog;

namespace SkyrimMUD;

public static class Program
{
    public static int Main(string[] args)
    {
        Logging.Configure();
        var logger = LogManager.GetCurrentClassLogger();

        try
        {
            return Run(logger);
        }
        catch (Exception exception)
        {
            logger.Fatal(exception, "SkyrimMUD terminated unexpectedly");
            return 1;
        }
        finally
        {
            LogManager.Shutdown();
        }
    }

    public static int Run(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        logger.Info("SkyrimMUD starting");
        return 0;
    }
}
