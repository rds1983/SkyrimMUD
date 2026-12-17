using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class LootGeneratorTests
{
	[Fact]
	public void Generate_rolls_item_chance_count_and_gold_deterministically()
	{
		var first = new ItemDefinition { Id = "first", Name = "first", MaxStack = 5 };
		var second = new ItemDefinition { Id = "second", Name = "second" };
		var table = new LootTableDefinition
		{
			Id = "test-table",
			GoldMin = 4,
			GoldMax = 9,
			Entries =
			[
				new LootEntryDefinition
				{
					Item = first,
					MinCount = 2,
					MaxCount = 4,
					ChancePercent = 50
				},
				new LootEntryDefinition
				{
					Item = second,
					MinCount = 1,
					MaxCount = 1,
					ChancePercent = 0
				}
			]
		};
		var random = new TestRandom();
		var rolls = new Queue<int>([3, 7]);
		random.IntHandler = (_, _) => rolls.Dequeue();
		random.DoubleHandler = () => 0.2d;
		var generator = new LootGenerator(random);

		var result = generator.Generate(table);

		var stack = Assert.Single(result.Items);
		Assert.Same(first, stack.Item);
		Assert.Equal(3, stack.Count);
		Assert.Equal(7, result.Gold);

		rolls.Enqueue(8);
		random.DoubleHandler = () => 0.9d;
		var empty = generator.Generate(table);

		Assert.Empty(empty.Items);
		Assert.Equal(8, empty.Gold);
	}
}
