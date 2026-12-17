using SkyrimMUD.Activities;
using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class MobileManagerTests
{
	private const string LinearArea = """
		{
			"id": "test-area",
			"name": "Test Area",
			"roomIdRange": { "min": 1, "max": 100 },
			"repopPeriodSeconds": 10,
			"rooms": [
				{ "id": 1, "name": "Camp", "description": "A camp.", "exits": { "east": 2 } },
				{ "id": 2, "name": "Den", "description": "A den.", "exits": { "west": 1, "east": 3 }, "mobileSpawns": [ "test-wolf" ] },
				{ "id": 3, "name": "Trail", "description": "A trail.", "exits": { "west": 2, "east": 4 } },
				{ "id": 4, "name": "Deep Woods", "description": "Deep woods.", "exits": { "west": 3 } }
			]
		}
		""";

	[Fact]
	public void SpawnAll_spawns_configured_mobile_and_area_repop_restores_empty_slots()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2);
		var player = CreatePlayer(data);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));

		mobiles.SpawnAll();

		var area = Assert.Single(data.Areas);
		Assert.Equal(clock.GetUtcNow(), area.LastRespawn);
		var wolf = Assert.Single(mobiles.Instances);
		Assert.Equal("test-wolf", wolf.Definition.Id);
		Assert.Same(data.Mobiles["test-wolf"], wolf.Definition);
		Assert.Equal(2, wolf.CurrentRoom?.Id);
		Assert.Equal(50, wolf.CurrentHealth);
		Assert.Same(wolf, Assert.Single(mobiles.GetMobilesInRoom(data.Rooms[2])));
		Assert.Same(wolf, data.Rooms[2].MobileSpawns[0].Instance);

		Assert.True(mobiles.RemoveMobile(wolf));
		Assert.Empty(mobiles.Instances);
		Assert.True(data.Rooms[2].MobileSpawns[0].IsEmpty);

		scheduler.AddActivity(new RespawnActivity(mobiles));
		clock.Advance(TimeSpan.FromSeconds(9));
		scheduler.Tick();
		Assert.Empty(mobiles.Instances);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		var respawned = Assert.Single(mobiles.Instances);
		Assert.NotSame(wolf, respawned);
		Assert.Equal(2, respawned.CurrentRoom?.Id);
		Assert.Equal(50, respawned.CurrentHealth);
		Assert.Same(respawned, data.Rooms[2].MobileSpawns[0].Instance);
		Assert.Equal(clock.GetUtcNow(), area.LastRespawn);
		Assert.False(mobiles.RemoveMobile(wolf));
	}

	[Fact]
	public void Area_repop_refills_all_empty_slots_and_leaves_living_mobiles_untouched()
	{
		using var dataDirectory = new TempDataDirectory();
		var twoSpawns = LinearArea.Replace(
			"\"mobileSpawns\": [ \"test-wolf\" ]",
			"\"mobileSpawns\": [ \"test-wolf\", \"test-wolf\" ]",
			StringComparison.Ordinal);
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2, twoSpawns);
		var player = CreatePlayer(data);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));

		mobiles.SpawnAll();
		Assert.Equal(2, mobiles.Instances.Count);
		var removed = mobiles.Instances[0];
		var living = mobiles.Instances[1];
		living.CurrentHealth = 10;

		Assert.True(mobiles.RemoveMobile(removed));
		scheduler.AddActivity(new RespawnActivity(mobiles));
		clock.Advance(TimeSpan.FromSeconds(10));
		scheduler.Tick();

		Assert.Equal(2, mobiles.Instances.Count);
		Assert.Contains(living, mobiles.Instances);
		Assert.Equal(10, living.CurrentHealth);
		Assert.Contains(mobiles.Instances, mobile => mobile != removed && mobile != living);
	}

	[Fact]
	public void Hostile_mobile_aggroes_and_pursues_target_then_attacks()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 1, leashRange: 2);
		var player = CreatePlayer(data);
		player.MoveTo(data.Rooms[1]);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);
		scheduler.AddActivity(new MobileAiActivity(mobiles));

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Same(player, wolf.Target);
		Assert.Equal(2, wolf.CurrentRoom?.Id);
		Assert.Equal(120, player.Resources.Health);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Same(player, wolf.Target);
		Assert.Equal(1, wolf.CurrentRoom?.Id);
		Assert.Equal(120, player.Resources.Health);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Equal(1, wolf.CurrentRoom?.Id);
		Assert.Equal(115, player.Resources.Health);
	}

	[Fact]
	public void Mobile_attacks_at_configured_interval()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2);
		var player = CreatePlayer(data);
		player.MoveTo(data.Rooms[2]);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);
		scheduler.AddActivity(new MobileAiActivity(mobiles));

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Same(player, wolf.Target);
		Assert.Equal(120, player.Resources.Health);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Equal(115, player.Resources.Health);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Equal(115, player.Resources.Health);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Equal(115, player.Resources.Health);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Equal(110, player.Resources.Health);
	}

	[Fact]
	public void Mobile_resets_to_home_when_target_exceeds_leash_range()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 1, leashRange: 1);
		var player = CreatePlayer(data);
		player.MoveTo(data.Rooms[1]);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);
		scheduler.AddActivity(new MobileAiActivity(mobiles));

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Same(player, wolf.Target);

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Equal(1, wolf.CurrentRoom?.Id);
		Assert.Same(player, wolf.Target);

		wolf.CurrentHealth = 10;
		player.MoveTo(data.Rooms[4]);
		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();

		Assert.Null(wolf.Target);
		Assert.Equal(2, wolf.CurrentRoom?.Id);
		Assert.Equal(50, wolf.CurrentHealth);
	}

	[Fact]
	public void Mobile_does_not_aggro_outside_aggro_range()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2);
		var player = CreatePlayer(data);
		player.MoveTo(data.Rooms[1]);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);
		scheduler.AddActivity(new MobileAiActivity(mobiles));

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();

		Assert.Null(wolf.Target);
		Assert.Equal(2, wolf.CurrentRoom?.Id);
		Assert.Equal(120, player.Resources.Health);
	}

	[Fact]
	public void Players_and_mobiles_share_the_creature_contract()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2);
		var player = CreatePlayer(data);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);

		Assert.IsAssignableFrom<Creature>(player);
		Assert.IsAssignableFrom<Creature>(wolf);
		Assert.Equal(player.Name, ((Creature)player).Name);
		Assert.Equal(wolf.Name, ((Creature)wolf).Name);

		player.TakeDamage(10);
		wolf.TakeDamage(15);
		Assert.Equal(110, player.Resources.Health);
		Assert.Equal(110, player.CurrentHealth);
		Assert.Equal(35, wolf.CurrentHealth);
		Assert.True(player.IsAlive);
		Assert.True(wolf.IsAlive);
		Assert.Same(data.Rooms[1], player.CurrentRoom);
		Assert.Same(data.Rooms[2], wolf.CurrentRoom);
	}

	[Fact]
	public void Combat_messages_are_sent_to_everyone_in_the_room()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2);
		var player = CreatePlayer(data, "hero1", "Hero");
		var ally = CreatePlayer(data, "hero2", "Ally");
		player.MoveTo(data.Rooms[2]);
		ally.MoveTo(data.Rooms[2]);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var notifications = new List<(Creature Recipient, string Message)>();
		var mobiles = new MobileManager(
			data,
			scheduler,
			() => [player, ally],
			new Random(1),
			(recipient, message) => notifications.Add((recipient, message)));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);
		scheduler.AddActivity(new MobileAiActivity(mobiles));

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Contains(notifications, entry => ReferenceEquals(entry.Recipient, player));
		Assert.Contains(notifications, entry => ReferenceEquals(entry.Recipient, ally));
		Assert.All(notifications, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Message)));

		notifications.Clear();
		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Contains(notifications, entry => ReferenceEquals(entry.Recipient, player));
		Assert.Contains(notifications, entry => ReferenceEquals(entry.Recipient, ally));
		Assert.All(notifications, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Message)));
		Assert.Equal(115, player.Resources.Health);
		Assert.Equal(120, ally.Resources.Health);
		Assert.Same(player, wolf.Target);
	}

	[Fact]
	public void Players_and_mobiles_are_found_by_keyword()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2);
		var player = CreatePlayer(data);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var mobiles = new MobileManager(data, scheduler, () => [player], new Random(1));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);
		var candidates = new Creature[] { player, wolf };

		Assert.Same(wolf, Creature.FindByKeyword(candidates, "wolf"));
		Assert.Same(wolf, Creature.FindByKeyword(candidates, "wo"));
		Assert.Same(wolf, Creature.FindByKeyword(candidates, "test"));
		Assert.Same(player, Creature.FindByKeyword(candidates, "adv"));
		Assert.Null(Creature.FindByKeyword(candidates, "missing"));
		Assert.Null(Creature.FindByKeyword(candidates, " "));
		Assert.False(wolf.MatchesKeyword("cat"));
	}

	[Fact]
	public void Mobile_movement_is_announced_to_old_and_destination_rooms()
	{
		using var dataDirectory = new TempDataDirectory();
		var data = WriteGame(dataDirectory, aggroRange: 0, leashRange: 2);
		var target = CreatePlayer(data, "hero1", "Hero");
		var observer = CreatePlayer(data, "hero2", "Ally");
		target.MoveTo(data.Rooms[2]);
		observer.MoveTo(data.Rooms[2]);
		var clock = new ManualTimeProvider();
		using var scheduler = new ActivityScheduler(clock);
		var notifications = new List<(Creature Recipient, string Message)>();
		var mobiles = new MobileManager(
			data,
			scheduler,
			() => [target, observer],
			new Random(1),
			(recipient, message) => notifications.Add((recipient, message)));
		mobiles.SpawnAll();
		var wolf = Assert.Single(mobiles.Instances);
		scheduler.AddActivity(new MobileAiActivity(mobiles));

		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();
		Assert.Same(target, wolf.Target);
		notifications.Clear();

		target.MoveTo(data.Rooms[1]);
		clock.Advance(TimeSpan.FromSeconds(1));
		scheduler.Tick();

		Assert.Equal(1, wolf.CurrentRoom?.Id);
		Assert.Same(target, wolf.Target);
		Assert.Contains(notifications, entry => ReferenceEquals(entry.Recipient, observer));
		Assert.Contains(notifications, entry => ReferenceEquals(entry.Recipient, target));
		Assert.All(notifications, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Message)));
	}

	private static GameData WriteGame(
		TempDataDirectory dataDirectory,
		int aggroRange,
		int leashRange,
		string areaJson = LinearArea)
	{
		dataDirectory.WriteValidGame();
		dataDirectory.Write("Mobiles/test-wolf.json", $$"""
			{
				"id": "test-wolf",
				"name": "test wolf",
				"description": "A lean wolf with grey fur.",
				"level": 1,
				"maxHealth": 50,
				"armor": 0,
				"defense": 0,
				"minDamage": 5,
				"maxDamage": 5,
				"attackIntervalSeconds": 3,
				"aggroRange": {{aggroRange}},
				"leashRange": {{leashRange}},
				"skills": [ { "skill": "one-handed", "level": 5 } ],
				"loot": [ "wolf-pelt" ]
			}
			""");
		dataDirectory.Write("world/areas/test-area.json", areaJson);
		return GameDataLoader.Load(dataDirectory.Root);
	}

	private static Player CreatePlayer(
		GameData data,
		string accountName = "hero",
		string characterName = "Adventurer")
	{
		var store = new AccountStore(data);
		var account = store.RegisterAccount(accountName, "secret1");
		return store.CreatePlayer(account, characterName);
	}
}
