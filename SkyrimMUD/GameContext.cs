using SkyrimMUD.Activities;
using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;
using SkyrimMUD.Server;

namespace SkyrimMUD;

public static class GameContext
{
	private static GameData? _gameData;
	private static AccountStore? _accounts;
	private static ActivityScheduler? _activities;
	private static MobileManager? _mobiles;
	private static CombatEngine? _combat;
	private static MudServer? _server;
	private static readonly List<Player> _playerInstances = [];
	private static readonly List<MobileInstance> _mobileInstances = [];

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

	public static ActivityScheduler Activities
	{
		get => _activities ?? throw new InvalidOperationException("GameContext.Activities has not been set.");
		set => _activities = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static MobileManager Mobiles
	{
		get => _mobiles ?? throw new InvalidOperationException("GameContext.Mobiles has not been set.");
		set => _mobiles = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static CombatEngine Combat
	{
		get => _combat ?? throw new InvalidOperationException("GameContext.Combat has not been set.");
		set => _combat = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static MudServer Server
	{
		get => _server ?? throw new InvalidOperationException("GameContext.Server has not been set.");
		set => _server = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static IReadOnlyList<Player> PlayerInstances => _playerInstances;

	public static IReadOnlyList<MobileInstance> MobileInstances => _mobileInstances;

	public static IReadOnlyList<Creature> GetAllCreatures()
	{
		var creatures = new List<Creature>(_playerInstances.Count + _mobileInstances.Count);
		creatures.AddRange(_playerInstances);
		creatures.AddRange(_mobileInstances);
		return creatures;
	}

	public static IReadOnlyList<Creature> GetRoomCreatures(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);
		var creatures = new List<Creature>();
		foreach (var mobile in _mobileInstances)
		{
			if (ReferenceEquals(mobile.CurrentRoom, room))
			{
				creatures.Add(mobile);
			}
		}

		foreach (var player in _playerInstances)
		{
			if (ReferenceEquals(player.CurrentRoom, room))
			{
				creatures.Add(player);
			}
		}

		return creatures;
	}

	internal static void RegisterPlayer(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);
		if (!_playerInstances.Contains(player))
		{
			_playerInstances.Add(player);
		}
	}

	internal static void UnregisterPlayer(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);
		_playerInstances.Remove(player);
	}

	internal static void RegisterMobile(MobileInstance mobile)
	{
		ArgumentNullException.ThrowIfNull(mobile);
		if (!_mobileInstances.Contains(mobile))
		{
			_mobileInstances.Add(mobile);
		}
	}

	internal static void UnregisterMobile(MobileInstance mobile)
	{
		ArgumentNullException.ThrowIfNull(mobile);
		_mobileInstances.Remove(mobile);
	}

	public static void Reset()
	{
		_gameData = null;
		_accounts = null;
		_activities = null;
		_mobiles = null;
		_combat = null;
		_server = null;
		_playerInstances.Clear();
		_mobileInstances.Clear();
	}
}
