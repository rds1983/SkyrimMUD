using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed record LootGenerationResult(
	IReadOnlyList<ItemStack> Items,
	int Gold);
