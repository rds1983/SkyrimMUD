using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed class LootGenerator
{
	private readonly Random _random;

	public LootGenerator(Random? random = null)
	{
		_random = random ?? Random.Shared;
	}

	public LootGenerationResult Generate(LootTableDefinition table)
	{
		ArgumentNullException.ThrowIfNull(table);

		var items = new List<ItemStack>();
		if (table.Entries is not null)
		{
			foreach (var entry in table.Entries)
			{
				if (entry?.Item is null)
				{
					continue;
				}

				if (!RollChance(entry.ChancePercent))
				{
					continue;
				}

				var count = RollRange(entry.MinCount, entry.MaxCount);
				if (count > 0)
				{
					items.Add(new ItemStack(entry.Item, count));
				}
			}
		}

		return new LootGenerationResult(items, RollRange(table.GoldMin, table.GoldMax));
	}

	private bool RollChance(double chancePercent)
	{
		if (chancePercent <= 0d)
		{
			return false;
		}

		if (chancePercent >= 100d)
		{
			return true;
		}

		return _random.NextDouble() * 100d < chancePercent;
	}

	private int RollRange(int min, int max)
	{
		if (max <= min)
		{
			return min;
		}

		return _random.Next(min, max + 1);
	}
}
