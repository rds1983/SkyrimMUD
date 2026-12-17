using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed record CombatAttackResult(
	Creature Attacker,
	Creature Defender,
	bool Hit,
	bool Critical,
	int Damage,
	int StaminaSpent,
	bool LowStamina,
	bool DefenderDied,
	long ExperienceAwarded,
	IReadOnlyList<string> LootHooks,
	IReadOnlyList<ItemStack> DroppedItems,
	int GoldAwarded);
