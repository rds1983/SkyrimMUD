using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class InventoryCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["inventory", "inv", "i"];

	public override string Usage => "inventory (inv, i)";

	public override string Description => "view your carried items, equipment, and gold";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		context.WriteLine("[boldcyan]Inventory[/boldcyan]");
		context.WriteLine("Gold: " + player.Gold);
		context.WriteLine("[bold]Equipped[/bold]");
		if (player.Equipment.Count == 0)
		{
			context.WriteLine("Nothing equipped.");
		}
		else
		{
			foreach (var equipped in player.Equipment)
			{
				context.WriteLine("  " + EquipmentSlots.ToKey(equipped.Slot) + ": " + equipped.Item.Name);
			}
		}

		context.WriteLine("[bold]Carried[/bold]");
		if (player.Inventory.Items.Count == 0)
		{
			context.WriteLine("You are carrying nothing.");
		}
		else
		{
			foreach (var stack in player.Inventory.Items)
			{
				context.WriteLine("  " + stack.Item.Name + " x" + stack.Count);
			}
		}
	}
}
