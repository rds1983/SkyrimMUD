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
	private static MudServer? _server;
	private static readonly List<Creature> Creatures = [];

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

	public static MudServer Server
	{
		get => _server ?? throw new InvalidOperationException("GameContext.Server has not been set.");
		set => _server = value ?? throw new ArgumentNullException(nameof(value));
	}

	public static IReadOnlyList<Creature> GetAllCreatures()
	{
		return Creatures;
	}

	public static IReadOnlyList<Creature> GetRoomCreatures(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);
		return Creatures
			.Where(creature => ReferenceEquals(creature.CurrentRoom, room))
			.ToArray();
	}

	internal static void RegisterCreature(Creature creature)
	{
		ArgumentNullException.ThrowIfNull(creature);
		if (!Creatures.Contains(creature))
		{
			Creatures.Add(creature);
		}
	}

	internal static void UnregisterCreature(Creature creature)
	{
		ArgumentNullException.ThrowIfNull(creature);
		Creatures.Remove(creature);
	}

	public static void Reset()
	{
		_gameData = null;
		_accounts = null;
		_activities = null;
		_mobiles = null;
		_server = null;
		Creatures.Clear();
	}
}
