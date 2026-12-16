using System.Runtime.InteropServices;
using NLog;
using SkyrimMUD.Data;
using SkyrimMUD.Server;

using SkyrimMUD.Model;
namespace SkyrimMUD;

public static class Program
{
	public static int Main(string[] args)
	{
		ArgumentNullException.ThrowIfNull(args);
		if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
		{
			System.Console.Error.WriteLine("Usage: SkyrimMUD <data-directory>");
			return 1;
		}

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
			return Run(logger, ResolveDataDirectory(args), shutdown.Token);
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

	public static string ResolveDataDirectory(string[] args)
	{
		ArgumentNullException.ThrowIfNull(args);
		if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
		{
			throw new ArgumentException(
				"A game data directory must be supplied as the first command-line argument.",
				nameof(args));
		}

		return Path.GetFullPath(args[0]);
	}

	public static int Run(ILogger logger, string dataDirectory, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(logger);
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

		logger.Info("SkyrimMUD starting");
		var data = GameDataLoader.Load(dataDirectory);
		GameContext.GameData = data;
		GameContext.Accounts = new AccountStore(data);
		logger.Info("Using config file {ConfigFileUsed}.", data.ConfigFileUsed);
		logger.Info(
			"Loaded game '{GameName}': {AreaCount} area(s), {RoomCount} room(s) from {DataDirectory}",
			data.Config.GameName,
			data.Areas.Count,
			data.Rooms.Count,
			dataDirectory);

		var address = ServerBinding.ResolveAddress(data.Config.Server.Host);
		var server = new MudServer(address, data.Config.Server.Port, logger);
		server.Run(cancellationToken);
		logger.Info("SkyrimMUD stopped");
		return 0;
	}
}
