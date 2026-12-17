using System.Net;
using System.Net.Sockets;
using SkyrimMUD.Data;
using SkyrimMUD.Model;
using SkyrimMUD.Server;

namespace SkyrimMUD.Tests;

public class MudServerTests
{
	[Fact]
	public async Task Clients_walk_all_six_directions_see_occupants_and_handle_invalid_exits()
	{
		await using var fixture = await MudServerFixture.StartAsync();

		using var first = await fixture.RegisterCharacterAsync("account1", "secret1", "Hero");
		var oneClient = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);
		var firstSession = Assert.Single(oneClient.Sessions, session => session.Name == "Hero");
		Assert.Equal(1, firstSession.CurrentRoomId);

		using var second = await fixture.RegisterCharacterAsync("account2", "secret2", "Scout");
		var twoClients = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 2);
		var secondSession = Assert.Single(
			twoClients.Sessions,
			session => session.Name == "Scout");
		Assert.All(twoClients.Sessions, session => Assert.Equal(1, session.CurrentRoomId));

		await fixture.ExecuteAsync(first, "look");
		await fixture.ExecuteAsync(first, "say hello there");

		var trips = new (string Direction, string ReturnDirection, int DestinationRoomId)[]
		{
			("west", "east", 2),
			("east", "west", 3),
			("north", "south", 4),
			("south", "north", 5),
			("up", "down", 6),
			("down", "up", 7)
		};

		foreach (var (direction, returnDirection, destinationRoomId) in trips)
		{
			await fixture.ExecuteAsync(first, direction);
			var moved = await fixture.WaitForAsync(
				snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == destinationRoomId);
			Assert.Equal(1, RoomOf(moved, secondSession.TravelerNumber));

			await fixture.ExecuteAsync(first, returnDirection);
			var returned = await fixture.WaitForAsync(
				snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == 1);
			Assert.Equal(1, RoomOf(returned, secondSession.TravelerNumber));
		}

		await fixture.ExecuteAsync(first, "west");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == 2);

		var blocked = await fixture.ExecuteAsync(first, "north");
		Assert.Equal(2, RoomOf(blocked, firstSession.TravelerNumber));

		var unknownDirection = await fixture.ExecuteAsync(first, "northeast");
		Assert.Equal(2, RoomOf(unknownDirection, firstSession.TravelerNumber));

		await fixture.ExecuteAsync(first, "east");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, firstSession.TravelerNumber) == 1);

		await first.SendLinesAsync("quit", "q", "q");
		var afterFirstDisconnect = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);
		Assert.DoesNotContain(afterFirstDisconnect.Sessions, session => session.TravelerNumber == firstSession.TravelerNumber);

		await second.SendLinesAsync("quit", "q", "q");
		var afterSecondDisconnect = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
		Assert.Empty(afterSecondDisconnect.Sessions);
	}

	[Fact]
	public async Task Stop_closes_active_clients_and_releases_listener()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		var endpoint = fixture.EndPoint;
		using var client = await fixture.RegisterCharacterAsync("stopaccount", "secret1", "Stopper");
		Assert.Single(fixture.Server.Snapshot.Sessions);

		await fixture.StopAsync();

		Assert.Empty(fixture.Server.Snapshot.Sessions);
		using var reconnect = new TcpClient();
		await Assert.ThrowsAnyAsync<SocketException>(
			() => reconnect.ConnectAsync(endpoint.Address, endpoint.Port));
	}

	[Fact]
	public async Task Shortened_commands_work_but_quit_must_be_typed_in_full()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		using var client = await fixture.RegisterCharacterAsync("shortaccount", "secret1", "Runner");
		var initial = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);
		var session = Assert.Single(initial.Sessions, entry => entry.Name == "Runner");

		await fixture.ExecuteAsync(client, "nor");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 4);

		await fixture.ExecuteAsync(client, "sou");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 1);

		await fixture.ExecuteAsync(client, "lo");

		var beforeShortened = fixture.Server.Snapshot.ProcessedCommands;
		await client.SendAsync("qui");
		var afterQui = await fixture.WaitForAsync(snapshot => snapshot.ProcessedCommands > beforeShortened);
		Assert.Single(afterQui.Sessions);

		var beforeQ = afterQui.ProcessedCommands;
		await client.SendAsync("q");
		var afterQ = await fixture.WaitForAsync(snapshot => snapshot.ProcessedCommands > beforeQ);
		Assert.Single(afterQ.Sessions);

		await client.SendLinesAsync("quit", "q", "q");
		var afterQuit = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
		Assert.Empty(afterQuit.Sessions);
	}


	[Fact]
	public async Task Character_state_is_saved_on_logout_and_resumed_on_login()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		using var first = await fixture.RegisterCharacterAsync("saveaccount", "secret1", "Saver");
		var loggedIn = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Any(entry => entry.Name == "Saver"));
		var session = Assert.Single(loggedIn.Sessions, entry => entry.Name == "Saver");

		await fixture.ExecuteAsync(first, "north");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 4);

		await first.SendLinesAsync("quit", "q", "q");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);

		using var resumed = await fixture.LoginCharacterAsync("saveaccount", "secret1", "Saver", expectedRoomId: 4);
		var afterLogin = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Saver" && entry.CurrentRoomId == 4));
		Assert.Contains(afterLogin.Sessions, entry => entry.Name == "Saver" && entry.CurrentRoomId == 4);
	}

	[Fact]
	public async Task Character_state_is_saved_on_disconnect()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		var client = await fixture.RegisterCharacterAsync("discaccount", "secret1", "Drifter");
		var loggedIn = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Any(entry => entry.Name == "Drifter"));
		var session = Assert.Single(loggedIn.Sessions, entry => entry.Name == "Drifter");

		await fixture.ExecuteAsync(client, "east");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 3);

		client.Dispose();
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);

		using var resumed = await fixture.LoginCharacterAsync("discaccount", "secret1", "Drifter", expectedRoomId: 3);
		var afterLogin = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Drifter" && entry.CurrentRoomId == 3));
		Assert.Contains(afterLogin.Sessions, entry => entry.Name == "Drifter" && entry.CurrentRoomId == 3);
	}

	[Fact]
	public async Task Reconnect_confirmation_replaces_existing_session()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		using var first = await fixture.RegisterCharacterAsync("reconnectaccount", "secret1", "Hero");
		var firstState = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Any(entry => entry.Name == "Hero"));
		var original = Assert.Single(firstState.Sessions, entry => entry.Name == "Hero");

		await fixture.ExecuteAsync(first, "north");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, original.TravelerNumber) == 4);

		using var second = await TestMudClient.ConnectAsync(fixture.EndPoint);
		await second.SendLinesAsync("login", "reconnectaccount", "secret1", "1", "Hero", "y");

		var afterTakeover = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Count == 1
			&& snapshot.Sessions[0].Name == "Hero"
			&& snapshot.Sessions[0].CurrentRoomId == 4
			&& snapshot.Sessions[0].TravelerNumber != original.TravelerNumber);
		Assert.Single(afterTakeover.Sessions);

		await fixture.ExecuteAsync(second, "south");
		await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.All(entry => entry.Name == "Hero" && entry.CurrentRoomId == 1));

		await second.SendLinesAsync("quit", "q", "q");
		var empty = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
		Assert.Empty(empty.Sessions);
	}

	[Fact]
	public async Task DefaultPlayer_auto_logs_in_first_connection_when_no_one_is_logged_in()
	{
		await using var fixture = await MudServerFixture.StartAsync(dataDirectory =>
		{
			dataDirectory.Write("config.json", """
				{
					"gameName": "Test Game",
					"startRoomId": 1,
					"defaultPlayer": "Hero",
					"server": {
						"host": "127.0.0.1",
						"port": 4000
					}
				}
				""");
			var data = GameDataLoader.Load(dataDirectory.Root);
			var store = new AccountStore(data);
			var account = store.RegisterAccount("defaultaccount", "secret1");
			store.CreatePlayer(account, "Hero");
		});

		using var first = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var firstState = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero" && entry.CurrentRoomId == 1));
		Assert.Single(firstState.Sessions, entry => entry.Name == "Hero");

		using var second = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var twoSessions = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 2);
		Assert.Single(twoSessions.Sessions, entry => entry.Name == "Hero");
		Assert.Contains(twoSessions.Sessions, entry => entry.Name.StartsWith("Traveler ", StringComparison.Ordinal));

		await second.SendLinesAsync("q");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 1);

		await first.SendLinesAsync("quit", "q", "q");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
	}

	[Fact]
	public async Task Player_session_writes_transcript_under_character_logs_folder()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		using var client = await fixture.RegisterCharacterAsync("logaccount", "secret1", "Logger");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Any(entry => entry.Name == "Logger"));

		await fixture.ExecuteAsync(client, "say logtest");
		await client.SendLinesAsync("quit");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.All(entry => entry.Name != "Logger"));

		var logsDirectory = AccountPaths.GetPlayerLogsDirectory(fixture.DataDirectory, "logaccount", "Logger");
		Assert.True(Directory.Exists(logsDirectory));
		var files = Directory.GetFiles(logsDirectory);
		var logFile = Assert.Single(files);
		Assert.True(new FileInfo(logFile).Length > 0);
	}

	[Fact]
	public async Task Server_rejects_connections_above_max_connections()
	{
		await using var fixture = await MudServerFixture.StartAsync(dataDirectory =>
		{
			dataDirectory.Write("config.json", """
				{
					"gameName": "Test Game",
					"startRoomId": 1,
					"server": {
						"host": "127.0.0.1",
						"port": 4000,
						"maxConnections": 2,
						"maxInputLength": 512,
						"idleTimeoutSeconds": 300,
						"maxCommandsPerSecond": 20
					}
				}
				""");
		});

		using var first = await TestMudClient.ConnectAsync(fixture.EndPoint);
		using var second = await TestMudClient.ConnectAsync(fixture.EndPoint);
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 2);

		using var third = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var response = await third.ReadUntilAsync(line => !string.IsNullOrWhiteSpace(line));
		Assert.NotEmpty(response);

		var after = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 2);
		Assert.Equal(2, after.Sessions.Count);
	}

	[Fact]
	public async Task Idle_timeout_disconnects_inactive_session_and_saves_character()
	{
		var clock = new ManualTimeProvider();
		await using var fixture = await MudServerFixture.StartAsync(
			dataDirectory => ConfigureDefaultPlayer(dataDirectory, idleTimeoutSeconds: 30),
			clock);

		using var first = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var entered = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero"));
		var session = Assert.Single(entered.Sessions, entry => entry.Name == "Hero");

		await fixture.ExecuteAsync(first, "north");
		await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 4);

		clock.Advance(TimeSpan.FromSeconds(31));
		var timedOut = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
		Assert.Empty(timedOut.Sessions);

		using var second = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var resumed = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero" && entry.CurrentRoomId == 4));
		Assert.Contains(resumed.Sessions, entry => entry.Name == "Hero" && entry.CurrentRoomId == 4);
	}

	[Fact]
	public async Task Rate_limit_ignores_excess_commands_until_time_passes()
	{
		var clock = new ManualTimeProvider();
		await using var fixture = await MudServerFixture.StartAsync(
			dataDirectory => ConfigureDefaultPlayer(dataDirectory, maxCommandsPerSecond: 1),
			clock);

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var entered = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero"));
		var session = Assert.Single(entered.Sessions, entry => entry.Name == "Hero");
		var rejectedBefore = fixture.Server.Snapshot.RejectedInputs;

		await client.SendLinesAsync("east", "west");
		var limited = await fixture.WaitForAsync(snapshot =>
			snapshot.RejectedInputs > rejectedBefore && RoomOf(snapshot, session.TravelerNumber) == 3);
		Assert.Equal(3, RoomOf(limited, session.TravelerNumber));

		clock.Advance(TimeSpan.FromSeconds(1));
		await fixture.ExecuteAsync(client, "west");
		var returned = await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 1);
		Assert.Equal(1, RoomOf(returned, session.TravelerNumber));
	}

	[Fact]
	public async Task Overlong_input_is_rejected_and_session_remains_usable()
	{
		await using var fixture = await MudServerFixture.StartAsync(
			dataDirectory => ConfigureDefaultPlayer(dataDirectory, maxInputLength: 4));

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var entered = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero"));
		var session = Assert.Single(entered.Sessions, entry => entry.Name == "Hero");

		var rejectedBefore = fixture.Server.Snapshot.RejectedInputs;
		var processedBefore = fixture.Server.Snapshot.ProcessedCommands;
		await client.SendLinesAsync("south", "look");
		var after = await fixture.WaitForAsync(snapshot =>
			snapshot.RejectedInputs > rejectedBefore
			&& snapshot.ProcessedCommands > processedBefore);
		Assert.Equal(1, RoomOf(after, session.TravelerNumber));
	}

	[Fact]
	public async Task Telnet_negotiation_bytes_are_ignored_in_command_input()
	{
		await using var fixture = await MudServerFixture.StartAsync(
			dataDirectory => ConfigureDefaultPlayer(dataDirectory));

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var entered = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero"));
		var session = Assert.Single(entered.Sessions, entry => entry.Name == "Hero");

		var payload = new byte[]
		{
			255, 251, 1,
			255, 253, 3,
			255, 250, 24, 80, 24, 30, 255, 240,
			(byte)'n', (byte)'o', (byte)'r', (byte)'t', (byte)'h', (byte)'\r', (byte)'\n'
		};

		await client.SendRawAsync(payload);

		var moved = await fixture.WaitForAsync(snapshot => RoomOf(snapshot, session.TravelerNumber) == 4);
		Assert.Equal(4, RoomOf(moved, session.TravelerNumber));
	}

	[Fact]
	public async Task Multiple_disconnected_clients_cleanup_removes_only_their_sessions()
	{
		await using var fixture = await MudServerFixture.StartAsync();
		var clients = new List<TestMudClient>();
		try
		{
			for (var index = 0; index < 4; index++)
			{
				clients.Add(await TestMudClient.ConnectAsync(fixture.EndPoint));
			}

			await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 4);

			clients[0].Dispose();
			clients[2].Dispose();
			var remaining = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 2);
			Assert.Equal(2, remaining.Sessions.Count);

			await clients[1].SendAsync("q");
			await clients[3].SendAsync("q");
			var empty = await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
			Assert.Empty(empty.Sessions);
		}
		finally
		{
			foreach (var client in clients)
			{
				client.Dispose();
			}
		}
	}

	[Fact]
	public async Task Progression_commands_work_through_server_dispatch()
	{
		await using var fixture = await MudServerFixture.StartAsync(dataDirectory =>
			ConfigureDefaultPlayer(dataDirectory, configurePlayer: player =>
			{
				var data = GameDataLoader.Load(dataDirectory.Root);
				player.Experience = 5000;
				player.AvailableAttributePoints = 1;
				player.AvailablePerkPoints = 1;
				player.Skills["one-handed"] = new PlayerSkill(data.Skills["one-handed"], 20);
			}));

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Any(entry => entry.Name == "Hero"));
		var player = GameContext.Accounts.FindPlayer("Hero")
			?? throw new InvalidOperationException("Missing default player.");

		await fixture.ExecuteAsync(client, "raise one-handed");
		Assert.Equal(3950, player.Experience);
		Assert.Equal(21, player.Skills["one-handed"].Level);

		await fixture.ExecuteAsync(client, "allocate health");
		Assert.Equal(1, player.AttributePoints.Health);
		Assert.Equal(0, player.AvailableAttributePoints);

		await fixture.ExecuteAsync(client, "learn weapon-mastery");
		Assert.Equal(1, player.Perks["weapon-mastery"].Rank);
		Assert.Equal(0, player.AvailablePerkPoints);

		var beforeViewCommands = fixture.Server.Snapshot.ProcessedCommands;
		await client.SendLinesAsync("stats", "skills", "perks");
		await fixture.WaitForAsync(snapshot =>
			snapshot.ProcessedCommands >= beforeViewCommands + 3);
	}

	[Fact]
	public async Task World_tick_regenerates_resources_for_online_players()
	{
		var clock = new ManualTimeProvider();
		await using var fixture = await MudServerFixture.StartAsync(
			dataDirectory => ConfigureDefaultPlayer(dataDirectory),
			clock);

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Any(entry => entry.Name == "Hero"));
		var player = GameContext.Accounts.FindPlayer("Hero");
		Assert.NotNull(player);
		Assert.Equal(120, player.Resources.Health);
		Assert.Equal(80, player.Resources.Magicka);
		Assert.Equal(90, player.Resources.Stamina);

		player.Resources.Health = 60;
		player.Resources.Magicka = 70;
		player.Resources.Stamina = 80;
		clock.Advance(TimeSpan.FromSeconds(60));

		await fixture.WaitForAsync(_ =>
			player.Resources.Health == 61
			&& player.Resources.Magicka == 72
			&& player.Resources.Stamina == 85);
		Assert.Equal(61, player.Resources.Health);
		Assert.Equal(72, player.Resources.Magicka);
		Assert.Equal(85, player.Resources.Stamina);

		await client.SendLinesAsync("quit", "q", "q");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
	}

	[Fact]
	public async Task Server_spawns_mobiles_and_runs_ai_on_world_tick()
	{
		var clock = new ManualTimeProvider();
		await using var fixture = await MudServerFixture.StartAsync(dataDirectory =>
		{
			dataDirectory.Write("Mobiles/test-wolf.json", TempDataDirectory.ValidMobile);
			dataDirectory.Write("world/areas/test-area.json", """
				{
					"id": "test-area",
					"name": "Test Area",
					"roomIdRange": { "min": 1, "max": 100 },
					"rooms": [
						{ "id": 1, "name": "Hub", "description": "A hub.", "exits": { "west": 2 } },
						{ "id": 2, "name": "Den", "description": "A den.", "exits": { "east": 1 }, "mobileSpawns": [ "test-wolf" ] }
					]
				}
				""");
			ConfigureDefaultPlayer(dataDirectory);
		}, clock);

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		var entered = await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero")
			&& snapshot.Mobiles.Any(mobile => mobile.DefinitionId == "test-wolf" && mobile.CurrentRoomId == 2));
		var wolf = Assert.Single(entered.Mobiles, mobile => mobile.DefinitionId == "test-wolf");
		Assert.Equal(50, wolf.CurrentHealth);
		Assert.Null(wolf.TargetName);
		var player = GameContext.Accounts.FindPlayer("Hero")
			?? throw new InvalidOperationException("Default player was not created.");
		Assert.Equal(120, player.Resources.Health);

		await fixture.ExecuteAsync(client, "west");
		await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(session => session.Name == "Hero" && session.CurrentRoomId == 2));
		await fixture.ExecuteAsync(client, "look wolf");

		clock.Advance(TimeSpan.FromSeconds(1));
		await fixture.WaitForAsync(snapshot =>
			snapshot.Mobiles.Any(mobile => mobile.DefinitionId == "test-wolf" && mobile.TargetName == "Hero"));

		clock.Advance(TimeSpan.FromSeconds(1));
		await fixture.WaitForAsync(_ => player.Resources.Health == 115);
		Assert.Equal(115, player.Resources.Health);

		await client.SendLinesAsync("quit", "q", "q");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
	}

	[Fact]
	public async Task Server_attack_kills_mobile_and_awards_xp()
	{
		await using var fixture = await MudServerFixture.StartAsync(dataDirectory =>
		{
			dataDirectory.Write("Mobiles/test-wolf.json", """
				{
					"id": "test-wolf",
					"name": "test wolf",
					"description": "A lean wolf with grey fur.",
					"level": 1,
					"maxHealth": 5,
					"armor": 0,
					"defense": 0,
					"minDamage": 5,
					"maxDamage": 5,
					"attackIntervalSeconds": 3,
					"aggroRange": 0,
					"leashRange": 2,
					"criticalChancePercent": 5,
					"experienceReward": 77,
					"skills": [ { "skill": "one-handed", "level": 5 } ],
					"loot": [ "wolf-pelt" ]
				}
				""");
			dataDirectory.Write("world/areas/test-area.json", """
				{
					"id": "test-area",
					"name": "Test Area",
					"roomIdRange": { "min": 1, "max": 100 },
					"repopPeriodSeconds": 600,
					"rooms": [
						{ "id": 1, "name": "Hub", "description": "A hub.", "exits": { "west": 2 } },
						{ "id": 2, "name": "Den", "description": "A den.", "exits": { "east": 1 }, "mobileSpawns": [ "test-wolf" ] }
					]
				}
				""");
			ConfigureDefaultPlayer(dataDirectory);
		});

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero")
			&& snapshot.Mobiles.Any(mobile => mobile.DefinitionId == "test-wolf" && mobile.CurrentRoomId == 2));
		await fixture.ExecuteAsync(client, "west");
		await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(session => session.Name == "Hero" && session.CurrentRoomId == 2));

		await fixture.ExecuteAsync(client, "attack wolf");
		await fixture.WaitForAsync(snapshot =>
			snapshot.Mobiles.All(mobile => mobile.DefinitionId != "test-wolf"));

		var player = GameContext.Accounts.FindPlayer("Hero")
			?? throw new InvalidOperationException("Default player was not created.");
		var pelt = GameContext.GameData.Items["wolf-pelt"];
		Assert.Equal(77, player.Experience);
		Assert.Empty(GameContext.Mobiles.Instances);
		Assert.True(player.IsAlive);
		Assert.Equal(1, GameContext.GameData.Rooms[2].GroundItems.CountOf(pelt));

		await fixture.ExecuteAsync(client, "get wolf-pelt");
		await fixture.WaitForAsync(_ =>
			player.Inventory.CountOf(pelt) == 1
			&& GameContext.GameData.Rooms[2].GroundItems.CountOf(pelt) == 0);

		await client.SendLinesAsync("quit", "q", "q");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
		var reloaded = new AccountStore(GameContext.GameData);
		var reloadedAccount = reloaded.Login("defaultaccount", "secret1");
		var savedPlayer = Assert.Single(reloaded.GetPlayers(reloadedAccount));
		Assert.Equal(1, savedPlayer.Inventory.CountOf(pelt));
	}

	[Fact]
	public async Task Starter_world_playable_loop_moves_to_hunting_ground_kills_and_returns()
	{
		var clock = new ManualTimeProvider();
		await using var fixture = await MudServerFixture.StartAsync(dataDirectory =>
		{
			File.Delete(Path.Combine(dataDirectory.Root, "world", "areas", "test-area.json"));
			dataDirectory.Write("Mobiles/test-wolf.json", """
				{
					"id": "test-wolf",
					"name": "test wolf",
					"description": "A lean wolf with grey fur.",
					"level": 1,
					"maxHealth": 5,
					"armor": 0,
					"defense": 0,
					"minDamage": 5,
					"maxDamage": 5,
					"attackIntervalSeconds": 3,
					"aggroRange": 0,
					"leashRange": 2,
					"criticalChancePercent": 5,
					"experienceReward": 77,
					"skills": [ { "skill": "one-handed", "level": 5 } ],
					"loot": [ "wolf-pelt" ]
				}
				""");
			dataDirectory.Write("world/areas/starter-town.json", """
				{
					"id": "starter-town",
					"name": "Test Town",
					"roomIdRange": { "min": 1, "max": 100 },
					"repopPeriodSeconds": 300,
					"rooms": [
						{ "id": 1, "name": "Gate", "description": "The town gate.", "exits": { "north": 2 } },
						{ "id": 2, "name": "Square", "description": "The market square.", "exits": { "south": 1, "east": 101 } }
					]
				}
				""");
			dataDirectory.Write("world/areas/hunting-grounds.json", """
				{
					"id": "hunting-grounds",
					"name": "Test Hunting Grounds",
					"roomIdRange": { "min": 101, "max": 200 },
					"repopPeriodSeconds": 120,
					"rooms": [
						{ "id": 101, "name": "Old Road", "description": "A road south of town.", "exits": { "west": 2, "east": 102 } },
						{ "id": 102, "name": "Pinewood Edge", "description": "A clearing in the pines.", "exits": { "west": 101 }, "mobileSpawns": [ "test-wolf" ] }
					]
				}
				""");
			ConfigureDefaultPlayer(dataDirectory);
		}, clock);

		using var client = await TestMudClient.ConnectAsync(fixture.EndPoint);
		await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(entry => entry.Name == "Hero" && entry.CurrentRoomId == 1)
			&& snapshot.Mobiles.Any(mobile => mobile.DefinitionId == "test-wolf" && mobile.CurrentRoomId == 102));

		await fixture.ExecuteAsync(client, "north");
		await fixture.ExecuteAsync(client, "east");
		await fixture.ExecuteAsync(client, "east");
		await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(session => session.Name == "Hero" && session.CurrentRoomId == 102));

		await fixture.ExecuteAsync(client, "attack wolf");
		await fixture.WaitForAsync(snapshot =>
			snapshot.Mobiles.All(mobile => mobile.DefinitionId != "test-wolf"));
		var player = GameContext.Accounts.FindPlayer("Hero")
			?? throw new InvalidOperationException("Default player was not created.");
		Assert.Equal(77, player.Experience);
		Assert.True(player.IsAlive);

		await fixture.ExecuteAsync(client, "west");
		await fixture.ExecuteAsync(client, "west");
		await fixture.ExecuteAsync(client, "south");
		await fixture.WaitForAsync(snapshot =>
			snapshot.Sessions.Any(session => session.Name == "Hero" && session.CurrentRoomId == 1));
		Assert.Equal(1, player.CurrentRoom?.Id);

		await client.SendLinesAsync("quit", "q", "q");
		await fixture.WaitForAsync(snapshot => snapshot.Sessions.Count == 0);
	}

	private static void ConfigureDefaultPlayer(
		TempDataDirectory dataDirectory,
		int maxConnections = 100,
		int maxInputLength = 512,
		int idleTimeoutSeconds = 300,
		int maxCommandsPerSecond = 20,
		Action<Player>? configurePlayer = null)
	{
		dataDirectory.Write("config.json", $$"""
			{
				"gameName": "Test Game",
				"startRoomId": 1,
				"defaultPlayer": "Hero",
				"server": {
					"host": "127.0.0.1",
					"port": 4000,
					"maxConnections": {{maxConnections}},
					"maxInputLength": {{maxInputLength}},
					"idleTimeoutSeconds": {{idleTimeoutSeconds}},
					"maxCommandsPerSecond": {{maxCommandsPerSecond}}
				}
			}
			""");
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("defaultaccount", "secret1");
		var player = store.CreatePlayer(account, "Hero");
		if (configurePlayer is not null)
		{
			configurePlayer(player);
			store.SavePlayer(account, player);
		}
	}

	private static int RoomOf(ServerSnapshot snapshot, int travelerNumber)
	{
		return snapshot.Sessions.Single(session => session.TravelerNumber == travelerNumber).CurrentRoomId;
	}

	private sealed class MudServerFixture : IAsyncDisposable
	{
		private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);
		private readonly TempDataDirectory _dataDirectory;
		private readonly CancellationTokenSource _cancellation;
		private readonly Task _runTask;

		private MudServerFixture(
			TempDataDirectory dataDirectory,
			TestLogTarget logTarget,
			MudServer server,
			CancellationTokenSource cancellation,
			Task runTask)
		{
			_dataDirectory = dataDirectory;
			LogTarget = logTarget;
			Server = server;
			_cancellation = cancellation;
			_runTask = runTask;
		}

		public string DataDirectory => _dataDirectory.Root;

		public TestLogTarget LogTarget { get; }

		public MudServer Server { get; }

		public IPEndPoint EndPoint =>
			Server.LocalEndPoint ?? throw new InvalidOperationException("Server is not listening.");

		public async Task<TestMudClient> RegisterCharacterAsync(
			string accountName,
			string password,
			string characterName)
		{
			var client = await TestMudClient.ConnectAsync(EndPoint);
			await client.SendLinesAsync(
				"register",
				accountName,
				password,
				password,
				"2",
				characterName,
				"1",
				characterName);
			await WaitForAsync(snapshot =>
				snapshot.Sessions.Any(entry => entry.Name == characterName && entry.CurrentRoomId == 1));
			return client;
		}

		public async Task<TestMudClient> LoginCharacterAsync(
			string accountName,
			string password,
			string characterName,
			int expectedRoomId = 1)
		{
			var client = await TestMudClient.ConnectAsync(EndPoint);
			await client.SendLinesAsync("login", accountName, password, "1", characterName);
			await WaitForAsync(snapshot =>
				snapshot.Sessions.Any(entry => entry.Name == characterName && entry.CurrentRoomId == expectedRoomId));
			return client;
		}

		public static async Task<MudServerFixture> StartAsync(
			Action<TempDataDirectory>? configure = null,
			TimeProvider? timeProvider = null,
			Random? random = null)
		{
			GameContext.Reset();
			var dataDirectory = new TempDataDirectory();
			dataDirectory.WriteValidGame();
			configure?.Invoke(dataDirectory);
			var data = GameDataLoader.Load(dataDirectory.Root);
			GameContext.GameData = data;
			GameContext.Accounts = new AccountStore(data);
			var logTarget = new TestLogTarget();
			var logger = logTarget.CreateLogger();
			var server = new MudServer(IPAddress.Loopback, 0, logger, timeProvider, random ?? new TestRandom());
			var cancellation = new CancellationTokenSource();
			var runTask = Task.Run(() => server.Run(cancellation.Token));
			var fixture = new MudServerFixture(dataDirectory, logTarget, server, cancellation, runTask);
			await fixture.WaitUntilAsync(() => server.LocalEndPoint is not null, "Server did not start listening.");
			return fixture;
		}

		public async Task<ServerSnapshot> WaitForAsync(Func<ServerSnapshot, bool> predicate)
		{
			var deadline = DateTime.UtcNow + WaitTimeout;
			while (true)
			{
				var snapshot = Server.Snapshot;
				if (predicate(snapshot))
				{
					return snapshot;
				}

				if (_runTask.IsCompleted)
				{
					await _runTask;
					throw new InvalidOperationException("Server stopped before the expected state was reached.");
				}

				if (DateTime.UtcNow >= deadline)
				{
					throw new TimeoutException("Timed out waiting for server state.");
				}

				await Task.Delay(10);
			}
		}

		public async Task<ServerSnapshot> ExecuteAsync(TestMudClient client, string command)
		{
			var before = Server.Snapshot.ProcessedCommands;
			await client.SendAsync(command);
			return await WaitForAsync(snapshot => snapshot.ProcessedCommands > before);
		}

		public async Task StopAsync()
		{
			_cancellation.Cancel();
			try
			{
				await _runTask.WaitAsync(WaitTimeout);
			}
			catch (TimeoutException exception)
			{
				var logs = string.Join(Environment.NewLine, LogTarget.Snapshot());
				throw new TimeoutException($"Server did not stop within {WaitTimeout}.{Environment.NewLine}{logs}", exception);
			}
		}

		public async ValueTask DisposeAsync()
		{
			await StopAsync();
			_cancellation.Dispose();
			_dataDirectory.Dispose();
			GameContext.Reset();
		}

		private async Task WaitUntilAsync(Func<bool> predicate, string failureMessage)
		{
			var deadline = DateTime.UtcNow + WaitTimeout;
			while (!predicate())
			{
				if (_runTask.IsCompleted)
				{
					await _runTask;
					throw new InvalidOperationException(failureMessage);
				}

				if (DateTime.UtcNow >= deadline)
				{
					throw new TimeoutException(failureMessage);
				}

				await Task.Delay(10);
			}
		}
	}
}
