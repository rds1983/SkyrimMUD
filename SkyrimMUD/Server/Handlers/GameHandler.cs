using SkyrimMUD.Server.Commands;

namespace SkyrimMUD.Server.Handlers;

internal sealed class GameHandler : SessionHandler
{
	public GameHandler(ClientSession session)
		: base(session)
	{
	}

	private static MudServer Server => GameContext.Server;

	public override void OnEnter()
	{
		RoomRenderer.Show(new CommandContext(Session, string.Empty, string.Empty));
		Session.Prompt();
	}

	public override void Process(string input)
	{
		var trimmed = input.Trim();
		if (trimmed.Length == 0)
		{
			SendLine("[red]Please enter a command.[/red]");
			Session.Prompt();
			return;
		}

		Session.Log?.WriteInput(trimmed);

		var space = trimmed.IndexOf(' ');
		var word = (space < 0 ? trimmed : trimmed[..space]).ToLowerInvariant();
		var argument = space < 0 ? string.Empty : trimmed[(space + 1)..].Trim();
		var resolution = CommandResolver.Resolve(Server.Commands, word);

		if (resolution.IsAmbiguous)
		{
			var options = string.Join(", ", resolution.Ambiguous.Select(candidate => candidate.Names.First()));
			SendLine("[red]Which command? '" + word + "' is ambiguous: " + options + ".[/red]");
			Session.Prompt();
			return;
		}

		var command = resolution.Command;
		if (command is null)
		{
			var exactOnly = CommandResolver.ExactOnlyPrefixMatches(Server.Commands, word);
			if (exactOnly.Count > 0)
			{
				var names = string.Join(", ", exactOnly.Select(candidate => candidate.Names.First()));
				SendLine("[red]Unknown command. Did you mean '" + names + "'? Type it in full.[/red]");
			}
			else
			{
				SendLine("[red]Unknown command. Type 'help' for a list of commands.[/red]");
			}

			Session.Prompt();
			return;
		}

		if (command.IsTerminating)
		{
			Server.SavePlayerState(Session);
			Session.StopLogging();
			Session.Player = null;
			Session.CurrentRoom = GameContext.GameData.Config.StartRoom;
			Session.Name = "Traveler " + Session.TravelerNumber;
			SendLine("[green]You return to the main menu.[/green]");
			Session.SetHandler(new MainMenuHandler(Session));
			return;
		}

		var context = new CommandContext(Session, word, argument);
		command.Execute(context);
	}
}
