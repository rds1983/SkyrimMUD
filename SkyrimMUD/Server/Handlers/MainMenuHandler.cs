using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Handlers;

internal sealed class MainMenuHandler : SessionHandler
{
	private enum Mode
	{
		Top,
		SelectCharacter,
		CreateCharacter,
		ConfirmReconnect
	}

	private Mode _mode = Mode.Top;
	private Player? _pendingReconnect;

	public MainMenuHandler(ClientSession session)
		: base(session)
	{
	}

	public override void OnEnter()
	{
		ShowMainMenu();
	}

	public override void Process(string input)
	{
		var trimmed = input.Trim();
		switch (_mode)
		{
			case Mode.Top:
				ProcessTop(trimmed);
				break;
			case Mode.SelectCharacter:
				ProcessSelectCharacter(trimmed);
				break;
			case Mode.CreateCharacter:
				ProcessCreateCharacter(trimmed);
				break;
			case Mode.ConfirmReconnect:
				ProcessConfirmReconnect(trimmed);
				break;
		}
	}

	private void ShowMainMenu()
	{
		_mode = Mode.Top;
		_pendingReconnect = null;
		SendLine();
		SendLine("[boldcyan]== Main menu (" + Session.Account!.Name + ") ==[/boldcyan]");
		SendLine("1) Play an existing character");
		SendLine("2) Create a new character");
		SendLine("q) Log out");
		Send("> ");
	}

	private void ProcessTop(string input)
	{
		switch (input.ToLowerInvariant())
		{
			case "":
				Send("> ");
				break;
			case "1":
			case "play":
				ShowCharacterList();
				break;
			case "2":
			case "create":
				_mode = Mode.CreateCharacter;
				Send("New character name (blank to cancel): ");
				break;
			case "q":
			case "quit":
			case "logout":
				Logout();
				break;
			default:
				SendLine("[red]Unknown command.[/red]");
				Send("> ");
				break;
		}
	}

	private void Logout()
	{
		Session.Account = null;
		Session.Player = null;
		SendLine("Logged out.");
		Session.SetHandler(new LoginHandler(Session));
	}

	private void ShowCharacterList()
	{
		var account = Session.Account!;
		var players = GameContext.Accounts.GetPlayers(account);
		if (players.Count == 0)
		{
			SendLine("You have no characters yet. Create one first.");
			ShowMainMenu();
			return;
		}

		_mode = Mode.SelectCharacter;
		SendLine("Your characters:");
		for (var index = 0; index < players.Count; index++)
		{
			SendLine("  " + (index + 1) + ") " + players[index].Name);
		}

		Send("Choose a character (blank to go back): ");
	}

	private void ProcessSelectCharacter(string input)
	{
		if (input.Length == 0)
		{
			ShowMainMenu();
			return;
		}

		var account = Session.Account!;
		var players = GameContext.Accounts.GetPlayers(account);
		Player? selected = null;

		if (int.TryParse(input, out var index) && index >= 1 && index <= players.Count)
		{
			selected = players[index - 1];
		}
		else
		{
			selected = players.FirstOrDefault(player =>
				string.Equals(player.Name, input, StringComparison.OrdinalIgnoreCase));
		}

		if (selected is null)
		{
			SendLine("[red]No such character.[/red]");
			ShowCharacterList();
			return;
		}

		var existingSession = GameContext.Server.FindPlayerSession(selected);
		if (existingSession is not null)
		{
			_pendingReconnect = selected;
			_mode = Mode.ConfirmReconnect;
			SendLine("[yellow]" + selected.Name + " is already in the game.[/yellow]");
			Send("Reconnect and disconnect the existing session? (y/n): ");
			return;
		}

		EnterWorld(account, selected);
	}

	private void ProcessConfirmReconnect(string input)
	{
		switch (input.ToLowerInvariant())
		{
			case "y":
			case "yes":
				var player = _pendingReconnect!;
				_pendingReconnect = null;
				var existingSession = GameContext.Server.FindPlayerSession(player);
				if (existingSession is not null)
				{
					GameContext.Server.DisconnectForReconnect(existingSession);
				}

				EnterWorld(Session.Account!, player);
				break;
			case "":
			case "n":
			case "no":
				_pendingReconnect = null;
				ShowMainMenu();
				break;
			default:
				SendLine("[red]Please answer y or n.[/red]");
				Send("Reconnect and disconnect the existing session? (y/n): ");
				break;
		}
	}

	private void ProcessCreateCharacter(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			ShowMainMenu();
			return;
		}

		try
		{
			var player = GameContext.Accounts.CreatePlayer(Session.Account!, input);
			SendLine("[green]Character '" + player.Name + "' created.[/green]");
			ShowMainMenu();
		}
		catch (GameActionException exception)
		{
			SendLine("[red]" + exception.Message + "[/red]");
			Send("New character name (blank to cancel): ");
		}
	}

	private void EnterWorld(Account account, Player player)
	{
		var store = GameContext.Accounts;
		var room = GameContext.GameData.Rooms.TryGetValue(player.CurrentRoomId, out var savedRoom)
			? savedRoom
			: GameContext.GameData.Config.StartRoom;

		player.Account = account;
		player.LastLoginAtUtc = DateTime.UtcNow;
		try
		{
			store.SavePlayer(account, player);
		}
		catch (GameActionException exception)
		{
			SendLine("[red]" + exception.Message + "[/red]");
			ShowMainMenu();
			return;
		}

		Session.Player = player;
		Session.Name = player.Name;
		Session.CurrentRoom = room;
		Session.StartLogging(account, player);
		GameContext.Server.LogSessionEntered(Session);
		Session.SetHandler(new GameHandler(Session));
	}
}
