using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class GetCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["get", "take"];

	public override string Usage => "get <item> [count] (take)";

	public override string Description => "pick up an item from the ground";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		var query = new ItemCommandSupport.ItemQuery();
		if (!ItemCommandSupport.TryParseItemAndCount(context.Argument, defaultToAll: true, query))
		{
			context.WriteLine("[red]Get what?[/red]");
			return;
		}

		var room = context.CurrentRoom;
		var groundStack = room.GroundItems.FindStack(query.Item);
		if (groundStack is null)
		{
			context.WriteLine("[red]You do not see that here.[/red]");
			return;
		}

		var item = groundStack.Item;
		var available = room.GroundItems.CountOf(item);
		var amount = query.Count > 0 ? query.Count : available;
		if (amount > available)
		{
			context.WriteLine("[red]There is not that much " + item.Name + " here.[/red]");
			return;
		}

		var addable = player.Inventory.GetAddableCount(item, amount);
		if (addable < amount)
		{
			context.WriteLine("[red]You cannot carry that much.[/red]");
			return;
		}

		var added = player.Inventory.Add(item, amount);
		room.GroundItems.Remove(item, added);
		context.WriteLine("[green]You pick up " + item.Name + (added > 1 ? " x" + added : string.Empty) + ".[/green]");
		context.TellRoom(room, player, player.Name + " picks up " + item.Name + ".");
	}
}
