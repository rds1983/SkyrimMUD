using SkyrimMUD.Data;
using SkyrimMUD.Model;
using SkyrimMUD.Server;
using SkyrimMUD.Server.Commands;

namespace SkyrimMUD.Tests;

internal sealed class ProgressionCommandContext : IDisposable
{
	public ProgressionCommandContext()
	{
		GameContext.Reset();
		DataDirectory = new TempDataDirectory();
		DataDirectory.WriteValidGame();
		Data = GameDataLoader.Load(DataDirectory.Root);
		GameContext.GameData = Data;
		GameContext.Accounts = new AccountStore(Data);
		Connection = new TestClientConnection();
		Session = new ClientSession(Connection, 1);
		Player = new Player
		{
			Name = "Hero",
			CharacterLevel = Data.ProgressionRules.Leveling.StartingLevel,
			Inventory = new Inventory { Capacity = Data.CharacterRules.Inventory.Capacity }
		};
		Player.MoveTo(Data.Config.StartRoom);
		Session.Player = Player;
		Session.Name = Player.Name;
		Session.CurrentRoom = Data.Config.StartRoom;
	}

	public TempDataDirectory DataDirectory { get; }

	public GameData Data { get; }

	public TestClientConnection Connection { get; }

	public ClientSession Session { get; }

	public Player Player { get; }

	public IReadOnlyList<string> Execute(BaseCommand command, string argument = "")
	{
		Connection.Lines.Clear();
		var context = new CommandContext(Session, command.Names.First(), argument);
		command.Execute(context);
		return Connection.Lines;
	}

	public void Dispose()
	{
		DataDirectory.Dispose();
		GameContext.Reset();
	}
}
