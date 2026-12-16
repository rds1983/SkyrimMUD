using NLog;
using SkyrimMUD.Data;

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
		return Run(logger, GameDataLoader.DefaultDataDirectory);
	}

	public static int Run(ILogger logger, string dataDirectory)
	{
		ArgumentNullException.ThrowIfNull(logger);
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

		logger.Info("SkyrimMUD starting");
		var data = GameDataLoader.Load(dataDirectory);
		logger.Info(
			"Loaded game '{GameName}': {AreaCount} area(s), {RoomCount} room(s) from {DataDirectory}",
			data.Config.GameName,
			data.Areas.Count,
			data.Rooms.Count,
			dataDirectory);
		return 0;
	}
}
