using SkyrimMUD.Console;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;
using SkyrimMUD.Server.Handlers;

namespace SkyrimMUD.Server;

internal sealed class ClientSession
{
	private bool _promptPending;
	private Player? _player;

	public ClientSession(IClientConnection connection, int travelerNumber)
	{
		Connection = connection;
		TravelerNumber = travelerNumber;
		Name = "Traveler " + travelerNumber;
		CurrentRoom = GameContext.GameData.Config.StartRoom;
	}

	public IClientConnection Connection { get; }

	public string RemoteEndPoint { get; set; } = "unknown";

	public DateTimeOffset LastActivityAt { get; set; }

	public DateTimeOffset CommandBudgetUpdatedAt { get; set; }

	public DateTimeOffset LastRateLimitWarningAt { get; set; } = DateTimeOffset.MinValue;

	public double CommandBudget { get; set; }

	public int TravelerNumber { get; }

	public string Name { get; set; }

	public Room CurrentRoom { get; set; }

	public Account? Account { get; set; }

	public Player? Player
	{
		get => _player;
		set
		{
			if (ReferenceEquals(_player, value))
			{
				return;
			}

			if (_player is not null)
			{
				_player.Session = null;
				GameContext.UnregisterCreature(_player);
			}

			_player = value;
			if (_player is not null)
			{
				_player.Session = this;
				GameContext.RegisterCreature(_player);
			}
		}
	}

	public PlayerLog? Log { get; private set; }

	public SessionHandler? CurrentHandler { get; private set; }

	public bool IsActive { get; private set; } = true;

	public void SetHandler(SessionHandler handler)
	{
		ArgumentNullException.ThrowIfNull(handler);
		CurrentHandler = handler;
		handler.OnEnter();
	}

	public void Process(string line)
	{
		CurrentHandler?.Process(line);
	}

	public void StartLogging(Account account, Player player)
	{
		StopLogging();
		Log = new PlayerLog(
			GameContext.GameData.DataDirectory,
			account.Name,
			player.Name);
		Log.WriteOutput("=== " + player.Name + " entered the game ===");
	}

	public void StopLogging()
	{
		if (Log is null)
		{
			return;
		}

		Log.WriteOutput("=== " + (Player?.Name ?? Name) + " left the game ===");
		Log.Dispose();
		Log = null;
	}

	public void Send(string text)
	{
		TerminatePrompt();
		Connection.Send(text);
		Log?.WriteOutput(RichText.Render(text, false));
	}

	public void SendLine(string text)
	{
		TerminatePrompt();
		Connection.SendLine(text);
		Log?.WriteOutput(RichText.Render(text, false));
	}

	public void Prompt()
	{
		if (Player is null)
		{
			return;
		}

		TerminatePrompt();
		Connection.SendLine(string.Empty);
		var data = GameContext.GameData;
		var modifiers = PerkEffectCalculator.CalculateModifiers(Player);
		var stats = CharacterStatsCalculator.Derive(data.CharacterRules, Player.AttributePoints, modifiers);
		Player.Resources.ClampToMaximum(stats);
		Connection.Send(PromptRenderer.Render(
			Player.Resources.Health,
			stats.MaxHealth,
			Player.Resources.Magicka,
			stats.MaxMagicka,
			Player.Resources.Stamina,
			stats.MaxStamina,
			Connection.SupportsColor));
		_promptPending = true;
	}

	private void TerminatePrompt()
	{
		if (!_promptPending)
		{
			return;
		}

		Connection.SendLine(string.Empty);
		_promptPending = false;
	}

	public void End()
	{
		IsActive = false;
	}
}
