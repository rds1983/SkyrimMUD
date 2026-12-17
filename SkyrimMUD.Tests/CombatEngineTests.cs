using SkyrimMUD.Activities;
using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class CombatEngineTests
{
	private const string Area = """
		{
			"id": "test-area",
			"name": "Test Area",
			"roomIdRange": { "min": 1, "max": 100 },
			"repopPeriodSeconds": 600,
			"rooms": [
				{ "id": 1, "name": "Hub", "description": "A hub.", "exits": { "east": 2 } },
				{ "id": 2, "name": "Den", "description": "A den.", "exits": { "west": 1 }, "mobileSpawns": [ "test-wolf" ] }
			]
		}
		""";

	[Fact]
	public void Attack_uses_defense_hit_threshold_and_cooldown()
	{
		using var world = new CombatTestWorld();
		var now = world.Clock.GetUtcNow();
		world.Random.IntHandler = (_, max) => max - 1;

		var miss = world.Combat.TryAttack(world.Wolf, world.Player, now);

		Assert.NotNull(miss);
		Assert.False(miss.Hit);
		Assert.Equal(0, miss.Damage);
		Assert.Equal(120, world.Player.Resources.Health);
		Assert.Null(world.Combat.TryAttack(world.Wolf, world.Player, now));

		world.Clock.Advance(TimeSpan.FromSeconds(3));
		world.Random.IntHandler = (_, _) => 71;
		var hit = world.Combat.TryAttack(world.Wolf, world.Player, world.Clock.GetUtcNow());

		Assert.NotNull(hit);
		Assert.True(hit.Hit);
		Assert.Equal(5, hit.Damage);
		Assert.Equal(115, world.Player.Resources.Health);
	}

	[Fact]
	public void Armor_mitigates_damage_and_critical_hits_multiply_damage()
	{
		using var world = new CombatTestWorld(MobileJson(armor: 10, defense: 0));
		world.Random.DoubleHandler = () => 0d;
		var now = world.Clock.GetUtcNow();

		var critical = world.Combat.TryAttack(world.Player, world.Wolf, now);

		Assert.NotNull(critical);
		Assert.True(critical.Hit);
		Assert.True(critical.Critical);
		Assert.Equal(18, critical.Damage);
		Assert.Equal(32, world.Wolf.CurrentHealth);

		world.Clock.Advance(TimeSpan.FromSeconds(2));
		world.Random.DoubleHandler = () => 1d;
		var normal = world.Combat.TryAttack(world.Player, world.Wolf, world.Clock.GetUtcNow());

		Assert.NotNull(normal);
		Assert.True(normal.Hit);
		Assert.False(normal.Critical);
		Assert.Equal(9, normal.Damage);
		Assert.Equal(23, world.Wolf.CurrentHealth);
	}

	[Fact]
	public void Player_attacks_spend_stamina_and_are_weakened_when_exhausted()
	{
		using var world = new CombatTestWorld();
		world.Player.Resources.Stamina = 5;
		var now = world.Clock.GetUtcNow();

		var exhausted = world.Combat.TryAttack(world.Player, world.Wolf, now);

		Assert.NotNull(exhausted);
		Assert.True(exhausted.Hit);
		Assert.True(exhausted.LowStamina);
		Assert.Equal(5, exhausted.StaminaSpent);
		Assert.Equal(0, world.Player.Resources.Stamina);
		Assert.Equal(6, exhausted.Damage);
		Assert.Equal(44, world.Wolf.CurrentHealth);

		world.Clock.Advance(TimeSpan.FromSeconds(2));
		world.Player.Resources.Stamina = 20;
		var rested = world.Combat.TryAttack(world.Player, world.Wolf, world.Clock.GetUtcNow());

		Assert.NotNull(rested);
		Assert.False(rested.LowStamina);
		Assert.Equal(10, rested.StaminaSpent);
		Assert.Equal(10, world.Player.Resources.Stamina);
		Assert.Equal(11, rested.Damage);
		Assert.Equal(33, world.Wolf.CurrentHealth);
	}

	[Fact]
	public void Killing_mobile_grants_xp_loot_hooks_and_removes_it()
	{
		using var world = new CombatTestWorld();
		world.Wolf.CurrentHealth = 5;
		var now = world.Clock.GetUtcNow();

		var result = world.Combat.TryAttack(world.Player, world.Wolf, now);

		Assert.NotNull(result);
		Assert.True(result.Hit);
		Assert.True(result.DefenderDied);
		Assert.Equal(40, result.ExperienceAwarded);
		Assert.Equal(["wolf-pelt"], result.LootHooks);
		Assert.Equal(40, world.Player.Experience);
		Assert.Empty(world.Mobiles.Instances);
		Assert.DoesNotContain(world.Wolf, GameContext.GetAllCreatures());
	}

	[Fact]
	public void Killing_mobile_drops_loot_and_awards_currency()
	{
		using var world = new CombatTestWorld();
		var table = world.Data.LootTables["wolf-pelt"];
		table.GoldMin = 5;
		table.GoldMax = 5;
		world.Wolf.CurrentHealth = 5;

		var result = world.Combat.TryAttack(world.Player, world.Wolf, world.Clock.GetUtcNow());

		Assert.NotNull(result);
		Assert.True(result.DefenderDied);
		Assert.Equal(5, result.GoldAwarded);
		Assert.Equal(5, world.Player.Gold);
		var dropped = Assert.Single(result.DroppedItems);
		Assert.Same(world.Data.Items["wolf-pelt"], dropped.Item);
		Assert.Equal(1, dropped.Count);
		Assert.Equal(1, world.Data.Rooms[2].GroundItems.CountOf(world.Data.Items["wolf-pelt"]));
	}

	[Fact]
	public void Player_death_starts_recovery_and_recovery_activity_restores_at_start()
	{
		using var world = new CombatTestWorld(MobileJson(minDamage: 200, maxDamage: 200, maxHealth: 500));
		world.Player.MoveTo(world.Data.Rooms[2]);
		var now = world.Clock.GetUtcNow();
		var result = world.Combat.TryAttack(world.Wolf, world.Player, now);

		Assert.NotNull(result);
		Assert.True(result.DefenderDied);
		Assert.False(world.Player.IsAlive);
		Assert.Equal(0, world.Player.Resources.Health);
		Assert.NotNull(world.Player.DiedAt);

		world.Scheduler.AddActivity(new RecoveryActivity(world.Data.CharacterRules, world.Data.Config.StartRoom));
		world.Clock.Advance(TimeSpan.FromSeconds(2));
		world.Scheduler.Tick();
		Assert.False(world.Player.IsAlive);

		world.Clock.Advance(TimeSpan.FromSeconds(1));
		world.Scheduler.Tick();
		Assert.True(world.Player.IsAlive);
		Assert.Equal(120, world.Player.Resources.Health);
		Assert.Equal(80, world.Player.Resources.Magicka);
		Assert.Equal(90, world.Player.Resources.Stamina);
		Assert.Equal(1, world.Player.CurrentRoom?.Id);
		Assert.Null(world.Player.DiedAt);
	}

	private static string MobileJson(
		int maxHealth = 50,
		int armor = 0,
		int defense = 0,
		int minDamage = 5,
		int maxDamage = 5,
		int attackIntervalSeconds = 3,
		double criticalChancePercent = 5,
		int experienceReward = 40)
	{
		return $$"""
			{
				"id": "test-wolf",
				"name": "test wolf",
				"description": "A lean wolf with grey fur.",
				"level": 1,
				"maxHealth": {{maxHealth}},
				"armor": {{armor}},
				"defense": {{defense}},
				"minDamage": {{minDamage}},
				"maxDamage": {{maxDamage}},
				"attackIntervalSeconds": {{attackIntervalSeconds}},
				"aggroRange": 0,
				"leashRange": 2,
				"criticalChancePercent": {{criticalChancePercent}},
				"experienceReward": {{experienceReward}},
				"skills": [ { "skill": "one-handed", "level": 5 } ],
				"loot": [ "wolf-pelt" ]
			}
			""";
	}

	private sealed class CombatTestWorld : IDisposable
	{
		public CombatTestWorld(string? mobileJson = null, TestRandom? random = null)
		{
			GameContext.Reset();
			Directory = new TempDataDirectory();
			Directory.WriteValidGame();
			Directory.Write("Mobiles/test-wolf.json", mobileJson ?? TempDataDirectory.ValidMobile);
			Directory.Write("world/areas/test-area.json", Area);
			Data = GameDataLoader.Load(Directory.Root);
			GameContext.GameData = Data;
			Store = new AccountStore(Data);
			GameContext.Accounts = Store;
			Player = Store.CreatePlayer(Store.RegisterAccount("hero", "secret1"), "Hero");
			GameContext.RegisterPlayer(Player);
			Clock = new ManualTimeProvider();
			Scheduler = new ActivityScheduler(Clock);
			GameContext.Activities = Scheduler;
			Mobiles = new MobileManager(Data, Scheduler);
			Mobiles.SpawnAll();
			Wolf = Assert.Single(Mobiles.Instances);
			Random = random ?? new TestRandom();
			Combat = new CombatEngine(Data.CharacterRules, Data.ProgressionRules, Random);
			GameContext.Combat = Combat;
		}

		public TempDataDirectory Directory { get; }

		public GameData Data { get; }

		public AccountStore Store { get; }

		public Player Player { get; }

		public ManualTimeProvider Clock { get; }

		public ActivityScheduler Scheduler { get; }

		public MobileManager Mobiles { get; }

		public MobileInstance Wolf { get; }

		public TestRandom Random { get; }

		public CombatEngine Combat { get; }

		public void Dispose()
		{
			Scheduler.Dispose();
			GameContext.Reset();
			Directory.Dispose();
		}
	}
}
