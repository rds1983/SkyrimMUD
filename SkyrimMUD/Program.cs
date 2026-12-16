using System.Runtime.InteropServices;
using NLog;
using SkyrimMUD.Data;
using SkyrimMUD.Server;

namespace SkyrimMUD;

public static class Program
{
	public static int Main(string[] args)
	{
		Logging.Configure();
		var logger = LogManager.GetCurrentClassLogger();
		using var shutdown = new CancellationTokenSource();

		ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
		{
			eventArgs.Cancel = true;
			shutdown.Cancel();
		};
		System.Console.CancelKeyPress += cancelHandler;

		using var sigTerm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
		{
			context.Cancel = true;
			shutdown.Cancel();
		});

		try
		{
			return Run(logger, GameDataLoader.DefaultDataDirectory, shutdown.Token);
		}
		catch (Exception exception)
		{
			logger.Fatal(exception, "SkyrimMUD terminated unexpectedly");
			return 1;
		}
		finally
		{
			System.Console.CancelKeyPress -= cancelHandler;
			LogManager.Shutdown();
		}
	}

	public static int Run(ILogger logger, string dataDirectory, CancellationToken cancellationToken)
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

		var address = ServerBinding.ResolveAddress(data.Config.Server.Host);
		var server = new MudServer(data, address, data.Config.Server.Port, logger);
		server.Run(cancellationToken);
		logger.Info("SkyrimMUD stopped");
		return 0;
	}
}
