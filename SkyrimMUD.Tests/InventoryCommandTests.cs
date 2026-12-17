using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;
using SkyrimMUD.Server.Commands;

namespace SkyrimMUD.Tests;

public class InventoryCommandTests
{
	[Fact]
	public void Get_and_drop_move_items_between_room_and_inventory()
	{
		using var world = new ProgressionCommandContext();
		var pelt = world.Data.Items["wolf-pelt"];
		var room = world.Player.CurrentRoom!;
		room.GroundItems.Add(pelt, 2);

		world.Execute(new GetCommand(), "wolf-pelt");

		Assert.Equal(2, world.Player.Inventory.CountOf(pelt));
		Assert.Equal(0, room.GroundItems.CountOf(pelt));

		world.Execute(new DropCommand(), "wolf-pelt 1");

		Assert.Equal(1, world.Player.Inventory.CountOf(pelt));
		Assert.Equal(1, room.GroundItems.CountOf(pelt));

		world.Execute(new DropCommand(), "pelt 1");

		Assert.Equal(0, world.Player.Inventory.CountOf(pelt));
		Assert.Equal(2, room.GroundItems.CountOf(pelt));
	}

	[Fact]
	public void Get_respects_inventory_capacity_and_stack_limit()
	{
		using var world = new ProgressionCommandContext();
		var pelt = world.Data.Items["wolf-pelt"];
		var sword = world.Data.Items["test-sword"];
		var room = world.Player.CurrentRoom!;
		world.Player.Inventory.Capacity = 1;
		room.GroundItems.Add(pelt, 7);

		world.Execute(new GetCommand(), "pelt");

		Assert.Equal(0, world.Player.Inventory.CountOf(pelt));
		Assert.Equal(7, room.GroundItems.CountOf(pelt));

		world.Execute(new GetCommand(), "pelt 5");

		Assert.Equal(5, world.Player.Inventory.CountOf(pelt));
		Assert.Equal(2, room.GroundItems.CountOf(pelt));

		world.Execute(new GetCommand(), "pelt 3");

		Assert.Equal(2, room.GroundItems.CountOf(pelt));

		room.GroundItems.Add(sword, 1);
		world.Execute(new GetCommand(), "test-sword");

		Assert.Equal(0, world.Player.Inventory.CountOf(sword));
		Assert.Equal(1, room.GroundItems.CountOf(sword));
	}

	[Fact]
	public void Equip_and_unequip_update_equipment_and_stats()
	{
		using var world = new ProgressionCommandContext();
		var sword = world.Data.Items["test-sword"];
		world.Player.Inventory.Add(sword, 1);
		var baseline = CharacterStatsCalculator.Derive(world.Data.CharacterRules, world.Player);
		Assert.Equal(11, baseline.AttackPower);

		world.Execute(new EquipCommand(), "test-sword");

		Assert.Empty(world.Player.Equipment);
		Assert.Equal(1, world.Player.Inventory.CountOf(sword));

		world.Player.Skills["one-handed"] = new PlayerSkill(world.Data.Skills["one-handed"], 2);
		world.Player.Inventory.Add(sword, 1);
		world.Execute(new EquipCommand(), "test-sword");

		var equipped = Assert.Single(world.Player.Equipment);
		Assert.Equal(EquipmentSlot.Weapon, equipped.Slot);
		Assert.Same(sword, equipped.Item);
		Assert.Equal(1, world.Player.Inventory.CountOf(sword));
		var withSword = CharacterStatsCalculator.Derive(world.Data.CharacterRules, world.Player);
		Assert.Equal(16, withSword.AttackPower);

		world.Execute(new EquipCommand(), "test-sword");

		Assert.Single(world.Player.Equipment);
		Assert.Equal(1, world.Player.Inventory.CountOf(sword));

		world.Execute(new UnequipCommand(), "weapon");

		Assert.Empty(world.Player.Equipment);
		Assert.Equal(2, world.Player.Inventory.CountOf(sword));
		var afterUnequip = CharacterStatsCalculator.Derive(world.Data.CharacterRules, world.Player);
		Assert.Equal(11, afterUnequip.AttackPower);
	}

	[Fact]
	public void Equip_validates_requirements_and_unequip_requires_inventory_space()
	{
		using var world = new ProgressionCommandContext();
		var armor = world.Data.Items["test-armor"];
		var pelt = world.Data.Items["wolf-pelt"];
		world.Player.Inventory.Add(armor, 1);

		world.Execute(new EquipCommand(), "test-armor");

		Assert.Empty(world.Player.Equipment);
		Assert.Equal(1, world.Player.Inventory.CountOf(armor));

		world.Player.CharacterLevel = 2;
		world.Player.Inventory.Capacity = 1;
		world.Execute(new EquipCommand(), "test-armor");

		var equipped = Assert.Single(world.Player.Equipment);
		Assert.Equal(EquipmentSlot.Chest, equipped.Slot);
		Assert.Equal(0, world.Player.Inventory.CountOf(armor));
		var stats = CharacterStatsCalculator.Derive(world.Data.CharacterRules, world.Player);
		Assert.Equal(10, stats.Armor);
		Assert.Equal(130, stats.MaxHealth);

		world.Player.Inventory.Add(pelt, 1);
		world.Execute(new UnequipCommand(), "chest");

		Assert.Single(world.Player.Equipment);
		Assert.Equal(0, world.Player.Inventory.CountOf(armor));

		world.Execute(new EquipCommand(), "pelt");

		Assert.Single(world.Player.Equipment);
		Assert.Equal(1, world.Player.Inventory.CountOf(pelt));
	}
}
