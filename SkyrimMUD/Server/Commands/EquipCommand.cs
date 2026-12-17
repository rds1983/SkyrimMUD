using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal sealed class EquipCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = ["equip", "wear", "wield"];

	public override string Usage => "equip <item> (wear, wield)";

	public override string Description => "equip an item from your inventory";

	protected override void ExecuteCore(CommandContext context)
	{
		var player = ProgressionCommandSupport.RequirePlayer(context);
		if (player is null)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(context.Argument))
		{
			context.WriteLine("[red]Equip what?[/red]");
			return;
		}

		var stack = player.Inventory.FindStack(context.Argument);
		if (stack is null)
		{
			context.WriteLine("[red]You do not have that.[/red]");
			return;
		}

		var item = stack.Item;
		if (!item.IsEquippable)
		{
			context.WriteLine("[red]You cannot equip that.[/red]");
			return;
		}

		if (player.CharacterLevel < item.RequiredLevel)
		{
			context.WriteLine("[red]You must be at least level " + item.RequiredLevel + " to equip that.[/red]");
			return;
		}

		if (item.RequiredSkill is not null && item.RequiredSkillLevel > 0)
		{
			var progression = new ProgressionEngine(GameContext.GameData.ProgressionRules);
			var skillLevel = progression.GetSkillLevel(player, item.RequiredSkill);
			if (skillLevel < item.RequiredSkillLevel)
			{
				context.WriteLine(
					"[red]You need " + item.RequiredSkill.Name + " " + item.RequiredSkillLevel
					+ " to equip that.[/red]");
				return;
			}
		}

		var slot = item.Slot!.Value;
		if (player.Equipment.Any(equipped => equipped.Slot == slot))
		{
			context.WriteLine("[red]You already have something equipped in the " + EquipmentSlots.ToKey(slot) + " slot.[/red]");
			return;
		}

		player.Inventory.Remove(item, 1);
		player.Equipment.Add(new EquippedItem(slot, item));
		context.WriteLine("[green]You equip " + item.Name + ".[/green]");
		context.TellRoom(context.CurrentRoom, player, player.Name + " equips " + item.Name + ".");
	}
}
