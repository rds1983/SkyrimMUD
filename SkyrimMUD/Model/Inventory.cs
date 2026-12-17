using System.Text.Json.Serialization;

namespace SkyrimMUD.Model;

public sealed class Inventory
{
	[JsonIgnore]
	public int Capacity { get; set; } = 20;

	public List<ItemStack> Items { get; set; } = [];

	public int GetAddableCount(ItemDefinition item, int requested)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (requested <= 0)
		{
			return 0;
		}

		if (Capacity == int.MaxValue)
		{
			return requested;
		}

		var maxStack = Math.Max(1, item.MaxStack);
		var existingSpace = 0;
		foreach (var stack in Items)
		{
			if (stack is not null && ItemMatches(stack.Item, item))
			{
				existingSpace += Math.Max(0, maxStack - stack.Count);
			}
		}

		if (existingSpace >= requested)
		{
			return requested;
		}

		var remaining = requested - existingSpace;
		var freeSlots = Math.Max(0, Capacity - Items.Count);
		var extraCapacity = freeSlots * maxStack;
		return existingSpace + Math.Min(remaining, extraCapacity);
	}

	public int Add(ItemDefinition item, int count)
	{
		ArgumentNullException.ThrowIfNull(item);
		var addable = GetAddableCount(item, count);
		if (addable <= 0)
		{
			return 0;
		}

		var remaining = addable;
		var maxStack = Math.Max(1, item.MaxStack);
		foreach (var stack in Items)
		{
			if (remaining <= 0)
			{
				break;
			}

			if (stack is null || !ItemMatches(stack.Item, item) || stack.Count >= maxStack)
			{
				continue;
			}

			var take = Math.Min(remaining, maxStack - stack.Count);
			stack.Count += take;
			remaining -= take;
		}

		while (remaining > 0)
		{
			var stackCount = Math.Min(remaining, maxStack);
			Items.Add(new ItemStack(item, stackCount));
			remaining -= stackCount;
		}

		return addable;
	}

	public int Remove(ItemDefinition item, int count)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (count <= 0)
		{
			return 0;
		}

		var removed = 0;
		for (var index = 0; index < Items.Count && removed < count;)
		{
			var stack = Items[index];
			if (stack is null || !ItemMatches(stack.Item, item))
			{
				index++;
				continue;
			}

			var take = Math.Min(stack.Count, count - removed);
			stack.Count -= take;
			removed += take;
			if (stack.Count <= 0)
			{
				Items.RemoveAt(index);
			}
			else
			{
				index++;
			}
		}

		return removed;
	}

	public int CountOf(ItemDefinition item)
	{
		ArgumentNullException.ThrowIfNull(item);
		var total = 0;
		foreach (var stack in Items)
		{
			if (stack is not null && ItemMatches(stack.Item, item))
			{
				total += stack.Count;
			}
		}

		return total;
	}

	public ItemStack? FindStack(string keyword)
	{
		if (string.IsNullOrWhiteSpace(keyword))
		{
			return null;
		}

		return Items.FirstOrDefault(stack => stack?.Item is not null && stack.Item.MatchesKeyword(keyword));
	}

	public void Validate()
	{
		if (Items is null)
		{
			throw new GameActionException("Inventory items are invalid.");
		}

		foreach (var stack in Items)
		{
			if (stack is null
				|| stack.Item is null
				|| string.IsNullOrWhiteSpace(stack.Item.Id)
				|| stack.Count < 1)
			{
				throw new GameActionException("Inventory contains an invalid item stack.");
			}
		}
	}

	private static bool ItemMatches(ItemDefinition? candidate, ItemDefinition item)
	{
		return candidate is not null
			&& (ReferenceEquals(candidate, item)
				|| string.Equals(candidate.Id, item.Id, StringComparison.Ordinal));
	}
}
