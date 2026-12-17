using SkyrimMUD.Model;

namespace SkyrimMUD.Gameplay;

public sealed class CombatEngine
{
	private readonly CharacterRules _rules;
	private readonly ProgressionRules _progressionRules;
	private readonly Random _random;
	private readonly LootGenerator _lootGenerator;

	public CombatEngine(CharacterRules rules, ProgressionRules progressionRules, Random? random = null)
	{
		ArgumentNullException.ThrowIfNull(rules);
		ArgumentNullException.ThrowIfNull(progressionRules);
		_rules = rules;
		_progressionRules = progressionRules;
		_random = random ?? Random.Shared;
		_lootGenerator = new LootGenerator(_random);
	}

	public CombatAttackResult? TryAttack(Creature attacker, Creature defender, DateTimeOffset now)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(defender);
		if (ReferenceEquals(attacker, defender) || !attacker.IsAlive || !defender.IsAlive)
		{
			return null;
		}

		if (attacker.NextAttackAt is { } nextAttackAt && now < nextAttackAt)
		{
			return null;
		}

		attacker.NextAttackAt = now + TimeSpan.FromSeconds(GetAttackIntervalSeconds(attacker));
		var attackerStats = attacker is Player attackerPlayer ? DeriveStats(attackerPlayer) : null;
		var defenderStats = defender is Player defenderPlayer ? DeriveStats(defenderPlayer) : null;

		var staminaSpent = 0;
		var lowStamina = false;
		var damageMultiplier = 1d;
		if (attacker is Player player)
		{
			var cost = Math.Max(0, _rules.Combat.StaminaCostPerAttack);
			if (player.Resources.Stamina >= cost)
			{
				player.Resources.Stamina -= cost;
				staminaSpent = cost;
			}
			else
			{
				staminaSpent = player.Resources.Stamina;
				player.Resources.Stamina = 0;
				lowStamina = cost > 0;
				damageMultiplier = _rules.Combat.LowStaminaDamageMultiplier;
			}
		}

		var hitChance = Math.Clamp(
			_rules.Combat.BaseHitChancePercent - GetDefense(defender, defenderStats) * _rules.Combat.DefensePenaltyPerPoint,
			_rules.Combat.MinimumHitChancePercent,
			_rules.Combat.MaximumHitChancePercent);
		var hitRoll = _random.Next(1, 101);
		if (hitRoll > hitChance)
		{
			return new CombatAttackResult(
				attacker,
				defender,
				Hit: false,
				Critical: false,
				Damage: 0,
				staminaSpent,
				lowStamina,
				DefenderDied: false,
				ExperienceAwarded: 0,
				LootHooks: Array.Empty<string>(),
				DroppedItems: Array.Empty<ItemStack>(),
				GoldAwarded: 0);
		}

		var (minDamage, maxDamage) = GetDamageRange(attacker, attackerStats);
		var rawDamage = minDamage == maxDamage
			? minDamage
			: _random.Next(minDamage, maxDamage + 1);
		var critical = _random.NextDouble() * 100d < GetCriticalChance(attacker, attackerStats);
		var damage = rawDamage * damageMultiplier;
		if (critical)
		{
			damage *= _rules.Combat.CriticalDamageMultiplier;
		}

		var armor = GetArmor(defender, defenderStats);
		var mitigation = Math.Min(
			_rules.Combat.MaximumArmorMitigationPercent,
			armor * _rules.Combat.ArmorMitigationPerPointPercent);
		var finalDamage = Math.Max(
			0,
			(int)Math.Round(damage * (100d - mitigation) / 100d, MidpointRounding.AwayFromZero));
		defender.TakeDamage(finalDamage);

		var died = !defender.IsAlive;
		long experienceAwarded = 0;
		IReadOnlyList<string> lootHooks = Array.Empty<string>();
		IReadOnlyList<ItemStack> droppedItems = Array.Empty<ItemStack>();
		var goldAwarded = 0;
		if (died)
		{
			defender.DiedAt = now;
			defender.NextAttackAt = null;
			if (defender is MobileInstance mobile)
			{
				var room = mobile.CurrentRoom;
				lootHooks = mobile.Definition.Loot.Select(table => table.Id).ToArray();
				var generatedItems = new List<ItemStack>();
				foreach (var table in mobile.Definition.Loot)
				{
					if (table is null)
					{
						continue;
					}

					var loot = _lootGenerator.Generate(table);
					foreach (var stack in loot.Items)
					{
						generatedItems.Add(stack);
						if (room is not null)
						{
							room.GroundItems.Add(stack.Item, stack.Count);
						}
					}

					goldAwarded += loot.Gold;
				}

				droppedItems = generatedItems;
				if (goldAwarded > 0)
				{
					attacker.Gold += goldAwarded;
				}

				if (attacker is Player killer)
				{
					experienceAwarded = mobile.Definition.ExperienceReward;
					if (experienceAwarded > 0)
					{
						new ProgressionEngine(_progressionRules).AwardKillExperience(killer, experienceAwarded);
					}
				}

				GameContext.Mobiles.RemoveMobile(mobile);
			}
		}

		return new CombatAttackResult(
			attacker,
			defender,
			Hit: true,
			critical,
			finalDamage,
			staminaSpent,
			lowStamina,
			died,
			experienceAwarded,
			lootHooks,
			droppedItems,
			goldAwarded);
	}

	private CharacterStats DeriveStats(Player player)
	{
		return CharacterStatsCalculator.Derive(_rules, player);
	}

	private int GetAttackIntervalSeconds(Creature creature)
	{
		return creature is MobileInstance mobile
			? Math.Max(1, mobile.Definition.AttackIntervalSeconds)
			: Math.Max(1, _rules.Combat.AttackIntervalSeconds);
	}

	private static (int Min, int Max) GetDamageRange(Creature creature, CharacterStats? stats)
	{
		return creature switch
		{
			Player => (Math.Max(1, stats?.AttackPower ?? 1), Math.Max(1, stats?.AttackPower ?? 1)),
			MobileInstance mobile => (
				Math.Max(0, mobile.Definition.MinDamage),
				Math.Max(Math.Max(0, mobile.Definition.MinDamage), mobile.Definition.MaxDamage)),
			_ => (1, 1)
		};
	}

	private static int GetDefense(Creature creature, CharacterStats? stats)
	{
		return creature switch
		{
			Player => stats?.Defense ?? 0,
			MobileInstance mobile => mobile.Definition.Defense,
			_ => 0
		};
	}

	private static int GetArmor(Creature creature, CharacterStats? stats)
	{
		return creature switch
		{
			Player => stats?.Armor ?? 0,
			MobileInstance mobile => mobile.Definition.Armor,
			_ => 0
		};
	}

	private static double GetCriticalChance(Creature creature, CharacterStats? stats)
	{
		return creature switch
		{
			Player => stats?.CriticalChancePercent ?? 0d,
			MobileInstance mobile => mobile.Definition.CriticalChancePercent,
			_ => 0d
		};
	}
}
