using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class UnequipCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["unequip"];

	public override string Usage => "unequip <slot>";

	public override string Description => "unequip an item into your inventory";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		if (!EquipmentSlots.TryParse(context.Argument, out var slot))
		{
			context.WriteLine("[red]Unequip which slot?[/red]");
			return;
		}

		var equipped = player.Equipment.FirstOrDefault(entry => entry.Slot == slot);
		if (equipped is null)
		{
			context.WriteLine("[red]You have nothing equipped in that slot.[/red]");
			return;
		}

		var item = equipped.Item;
		if (player.Inventory.GetAddableCount(item, 1) < 1)
		{
			context.WriteLine("[red]Your inventory is full.[/red]");
			return;
		}

		player.Equipment.Remove(equipped);
		player.Inventory.Add(item, 1);
		context.WriteLine("[gray]You unequip " + item.Name + ".[/gray]");
		context.TellRoom(context.CurrentRoom, player, player.Name + " unequips " + item.Name + ".");
	}
}
