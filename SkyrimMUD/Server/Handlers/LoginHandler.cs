using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Handlers;

internal sealed class LoginHandler : SessionHandler
{
	private enum Mode
	{
		Welcome,
		LoginName,
		LoginPassword,
		RegisterName,
		RegisterPassword,
		RegisterConfirm
	}

	private Mode _mode = Mode.Welcome;
	private string? _pendingName;
	private string? _pendingPassword;

	public LoginHandler(ClientSession session)
		: base(session)
	{
	}

	public override void OnEnter()
	{
		ShowWelcome();
	}

	public override void Process(string input)
	{
		var trimmed = input.Trim();
		switch (_mode)
		{
			case Mode.Welcome:
				ProcessWelcome(trimmed);
				break;
			case Mode.LoginName:
				ProcessLoginName(trimmed);
				break;
			case Mode.LoginPassword:
				ProcessLoginPassword(trimmed);
				break;
			case Mode.RegisterName:
				ProcessRegisterName(trimmed);
				break;
			case Mode.RegisterPassword:
				ProcessRegisterPassword(trimmed);
				break;
			case Mode.RegisterConfirm:
				ProcessRegisterConfirm(trimmed);
				break;
		}
	}

	private void ShowWelcome()
	{
		_mode = Mode.Welcome;
		_pendingName = null;
		_pendingPassword = null;
		SendLine();
		SendLine("[boldcyan]== SkyrimMUD ==[/boldcyan]");
		SendLine("1) Log in");
		SendLine("2) Register");
		SendLine("q) Quit");
		Send("> ");
	}

	private void ProcessWelcome(string input)
	{
		switch (input.ToLowerInvariant())
		{
			case "":
				Send("> ");
				break;
			case "1":
			case "login":
			case "l":
				_mode = Mode.LoginName;
				Send("Account name (blank to cancel): ");
				break;
			case "2":
			case "register":
			case "r":
				_mode = Mode.RegisterName;
				Send("Account name (blank to cancel): ");
				break;
			case "q":
			case "quit":
			case "exit":
				Session.End();
				break;
			default:
				SendLine("[red]Unknown command.[/red]");
				Send("> ");
				break;
		}
	}

	private void ProcessLoginName(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			ShowWelcome();
			return;
		}

		_pendingName = input;
		_mode = Mode.LoginPassword;
		Send("Password: ");
	}

	private void ProcessLoginPassword(string input)
	{
		try
		{
			var account = GameContext.Accounts.Login(_pendingName!, input);
			SendLine("[green]Welcome, " + account.Name + ".[/green]");
			Session.Account = account;
			Session.SetHandler(new MainMenuHandler(Session));
		}
		catch (GameActionException exception)
		{
			SendLine("[red]" + exception.Message + "[/red]");
			ShowWelcome();
		}
		finally
		{
			_pendingName = null;
			_pendingPassword = null;
		}
	}

	private void ProcessRegisterName(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			ShowWelcome();
			return;
		}

		var name = NameRules.Normalize(input);
		if (!NameRules.IsValidAccountName(name))
		{
			SendLine("[red]Invalid account name. Use 2-20 letters or digits, starting with a letter.[/red]");
			Send("Account name: ");
			return;
		}

		_pendingName = name;
		_mode = Mode.RegisterPassword;
		Send("Password: ");
	}

	private void ProcessRegisterPassword(string input)
	{
		if (!PasswordRules.IsValid(input))
		{
			SendLine("[red]Invalid password. Use 4-128 characters.[/red]");
			Send("Password: ");
			return;
		}

		_pendingPassword = input;
		_mode = Mode.RegisterConfirm;
		Send("Confirm password: ");
	}

	private void ProcessRegisterConfirm(string input)
	{
		if (!string.Equals(input, _pendingPassword, StringComparison.Ordinal))
		{
			SendLine("[red]Passwords do not match. Registration cancelled.[/red]");
			ShowWelcome();
			return;
		}

		try
		{
			var account = GameContext.Accounts.RegisterAccount(_pendingName!, _pendingPassword!);
			SendLine("[green]Account '" + account.Name + "' created.[/green]");
			Session.Account = account;
			Session.SetHandler(new MainMenuHandler(Session));
		}
		catch (GameActionException exception)
		{
			SendLine("[red]" + exception.Message + "[/red]");
			ShowWelcome();
		}
		finally
		{
			_pendingName = null;
			_pendingPassword = null;
		}
	}
}
