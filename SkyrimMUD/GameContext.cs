using SkyrimMUD.Data;
using SkyrimMUD.Model;
using SkyrimMUD.Server;

namespace SkyrimMUD;

public static class GameContext
{
	private static GameData? _gameData;
	private static AccountStore? _accounts;
	private static MudServer? _server;

	public static GameData GameData
	{
		get => _gameData ?? throw new InvalidOperationException("GameContext.GameData has not been set.");
		set => _gameData = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static AccountStore Accounts
	{
		get => _accounts ?? throw new InvalidOperationException("GameContext.Accounts has not been set.");
		set => _accounts = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static MudServer Server
	{
		get => _server ?? throw new InvalidOperationException("GameContext.Server has not been set.");
		set => _server = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static void Reset()
	{
		_gameData = null;
		_accounts = null;
		_server = null;
	}
}
