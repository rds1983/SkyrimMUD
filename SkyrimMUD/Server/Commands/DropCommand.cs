using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class DropCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["drop"];

	public override string Usage => "drop <item> [count]";

	public override string Description => "drop an item from your inventory";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		var query = new ItemCommandSupport.ItemQuery();
		if (!ItemCommandSupport.TryParseItemAndCount(context.Argument, defaultToAll: false, query))
		{
			context.WriteLine("[red]Drop what?[/red]");
			return;
		}

		var stack = player.Inventory.FindStack(query.Item);
		if (stack is null)
		{
			context.WriteLine("[red]You do not have that.[/red]");
			return;
		}

		var item = stack.Item;
		var available = player.Inventory.CountOf(item);
		if (query.Count > available)
		{
			context.WriteLine("[red]You do not have that many.[/red]");
			return;
		}

		var removed = player.Inventory.Remove(item, query.Count);
		var room = context.CurrentRoom;
		room.GroundItems.Add(item, removed);
		context.WriteLine("[gray]You drop " + item.Name + (removed > 1 ? " x" + removed : string.Empty) + ".[/gray]");
		context.TellRoom(room, player, player.Name + " drops " + item.Name + ".");
	}
}
