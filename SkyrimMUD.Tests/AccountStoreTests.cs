using System.Text.Json;
using SkyrimMUD.Data;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Tests;

public class AccountStoreTests
{
	[Fact]
	public void RegisterAndLogin_persist_account_and_verify_password()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);

		var account = store.RegisterAccount("HeroAccount", "secret1");

		Assert.Equal("HeroAccount", account.Name);
		Assert.True(account.VerifyPassword("secret1"));
		Assert.False(account.VerifyPassword("wrong"));
		Assert.DoesNotContain("secret1", account.PasswordHash);

		var accountPath = AccountPaths.GetAccountFilePath(dataDirectory.Root, account.Name);
		Assert.True(File.Exists(accountPath));
		Assert.DoesNotContain("secret1", File.ReadAllText(accountPath));

		var reloaded = new AccountStore(data);
		Assert.Equal(1, reloaded.AccountCount);
		var loggedIn = reloaded.Login("heroaccount", "secret1");
		Assert.Equal("HeroAccount", loggedIn.Name);
		Assert.NotNull(loggedIn.LastLoginAtUtc);
	}

	[Fact]
	public void Login_rejects_unknown_account_and_wrong_password()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		store.RegisterAccount("hero", "secret1");

		Assert.Throws<GameActionException>(() => store.Login("hero", "wrong"));
		Assert.Throws<GameActionException>(() => store.Login("nobody", "secret1"));
		Assert.Throws<GameActionException>(() => store.Login("", "secret1"));
		Assert.Throws<GameActionException>(() => store.Login("hero", ""));
	}

	[Fact]
	public void Register_rejects_duplicate_account_names_case_insensitively()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var store = new AccountStore(GameDataLoader.Load(dataDirectory.Root));
		store.RegisterAccount("Hero", "secret1");

		Assert.Throws<GameActionException>(() => store.RegisterAccount("hero", "secret2"));
	}

	[Theory]
	[InlineData("a")]
	[InlineData("1abc")]
	[InlineData("bad name")]
	[InlineData("bad-name")]
	[InlineData("abcdefghijklmnopqrstu")]
	public void Register_rejects_invalid_account_name(string name)
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var store = new AccountStore(GameDataLoader.Load(dataDirectory.Root));

		Assert.Throws<GameActionException>(() => store.RegisterAccount(name, "secret1"));
	}

	[Theory]
	[InlineData("")]
	[InlineData("abc")]
	[InlineData("123")]
	public void Register_rejects_invalid_password(string password)
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var store = new AccountStore(GameDataLoader.Load(dataDirectory.Root));

		Assert.Throws<GameActionException>(() => store.RegisterAccount("hero", password));
	}

	[Fact]
	public void CreatePlayer_spawns_in_configured_start_room()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("config.json", """
			{
				"gameName": "Test Game",
				"startRoomId": 2,
				"server": {
					"host": "127.0.0.1",
					"port": 4000
				}
			}
			""");
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");

		var player = store.CreatePlayer(account, "Adventurer");

		Assert.Equal(2, player.CurrentRoom?.Id);
	}

	[Fact]
	public void CreatePlayer_persists_and_reloads_character_state()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");

		var player = store.CreatePlayer(account, "Adventurer");
		Assert.Equal(1, player.CurrentRoom?.Id);
		Assert.Equal(1, player.CharacterLevel);
		Assert.Equal(0, player.Experience);
		Assert.Same(account, player.Account);
		Assert.Same(player, Assert.Single(store.GetPlayers(account)));

		var playerPath = AccountPaths.GetPlayerFilePath(dataDirectory.Root, account.Name, player.Name);
		var json = File.ReadAllText(playerPath);
		Assert.Contains("Adventurer", json);
		Assert.Contains("attributePoints", json);
		Assert.DoesNotContain("password", json);

		player.MoveTo(data.Rooms[4]);
		player.AttributePoints.Health = 2;
		player.AttributePoints.Magicka = 1;
		player.AttributePoints.Stamina = 3;
		player.Perks["weapon-mastery"] = new PlayerPerk(data.Perks["weapon-mastery"], 2);
		store.SavePlayer(account, player);

		var reloaded = new AccountStore(data);
		var reloadedAccount = reloaded.Login("hero", "secret1");
		var reloadedPlayer = Assert.Single(reloaded.GetPlayers(reloadedAccount));
		Assert.Equal("Adventurer", reloadedPlayer.Name);
		Assert.Equal(4, reloadedPlayer.CurrentRoom?.Id);
		Assert.Equal(2, reloadedPlayer.AttributePoints.Health);
		Assert.Equal(1, reloadedPlayer.AttributePoints.Magicka);
		Assert.Equal(3, reloadedPlayer.AttributePoints.Stamina);
		Assert.Equal(2, reloadedPlayer.Perks["weapon-mastery"].Rank);
		Assert.Same(data.Perks["weapon-mastery"], reloadedPlayer.Perks["weapon-mastery"].Perk);
		Assert.Same(reloadedAccount, reloadedPlayer.Account);
	}

	[Fact]
	public void CreatePlayer_initializes_resources_and_reload_uses_derived_maxima()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");

		var player = store.CreatePlayer(account, "Adventurer");
		Assert.Equal(120, player.Resources.Health);
		Assert.Equal(80, player.Resources.Magicka);
		Assert.Equal(90, player.Resources.Stamina);

		player.AttributePoints.Health = 2;
		player.AttributePoints.Magicka = 1;
		player.AttributePoints.Stamina = 3;
		store.SavePlayer(account, player);

		var reloaded = new AccountStore(data);
		var reloadedAccount = reloaded.Login("hero", "secret1");
		var reloadedPlayer = Assert.Single(reloaded.GetPlayers(reloadedAccount));
		Assert.Equal(144, reloadedPlayer.Resources.Health);
		Assert.Equal(88, reloadedPlayer.Resources.Magicka);
		Assert.Equal(117, reloadedPlayer.Resources.Stamina);
	}

	[Fact]
	public void CreatePlayer_uses_configured_starting_character_level()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		dataDirectory.Write("progression-rules.json", """
			{
				"skills": {
					"startingLevel": 1,
					"maximumLevel": 100,
					"baseCost": 100,
					"costIncreasePerLevel": 50
				},
				"leveling": {
					"startingLevel": 2,
					"progressPerSkillIncrease": 1,
					"baseProgressRequired": 2,
					"progressRequiredIncreasePerLevel": 1
				}
			}
			""");
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");

		var player = store.CreatePlayer(account, "Adventurer");

		Assert.Equal(2, player.CharacterLevel);
	}

	[Fact]
	public void Load_reports_negative_attribute_points()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		player.AttributePoints.Health = -1;
		var path = AccountPaths.GetPlayerFilePath(dataDirectory.Root, account.Name, player.Name);
		File.WriteAllText(path, JsonSerializer.Serialize(player, JsonDefaults.Options));

		var exception = Assert.Throws<GameDataLoadException>(() => new AccountStore(data));

		var error = Assert.Single(exception.Errors);
		Assert.Contains("Attribute points cannot be negative.", error);
	}

	[Fact]
	public void Load_reports_negative_progression_state()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		player.Experience = -1;
		var path = AccountPaths.GetPlayerFilePath(dataDirectory.Root, account.Name, player.Name);
		File.WriteAllText(path, JsonSerializer.Serialize(player, JsonDefaults.Options));

		var exception = Assert.Throws<GameDataLoadException>(() => new AccountStore(data));

		var error = Assert.Single(exception.Errors);
		Assert.Contains("negative experience", error);
	}

	[Fact]
	public void Load_defaults_missing_attribute_and_progression_fields()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		var path = AccountPaths.GetPlayerFilePath(dataDirectory.Root, account.Name, player.Name);
		File.WriteAllText(path, """
			{
				"name": "Adventurer",
				"currentRoomId": 1,
				"createdAtUtc": "2026-01-01T00:00:00Z",
				"lastLoginAtUtc": null
			}
			""");

		var reloaded = new AccountStore(data);
		var reloadedAccount = reloaded.Login("hero", "secret1");
		var reloadedPlayer = Assert.Single(reloaded.GetPlayers(reloadedAccount));
		Assert.Equal(0, reloadedPlayer.AttributePoints.Health);
		Assert.Equal(0, reloadedPlayer.AttributePoints.Magicka);
		Assert.Equal(0, reloadedPlayer.AttributePoints.Stamina);
		Assert.Equal(0, reloadedPlayer.Experience);
		Assert.Equal(1, reloadedPlayer.CharacterLevel);
		Assert.Equal(0, reloadedPlayer.LevelProgress);
		Assert.Equal(0, reloadedPlayer.AvailableAttributePoints);
		Assert.Equal(0, reloadedPlayer.AvailablePerkPoints);
		Assert.Empty(reloadedPlayer.Skills);
		Assert.Empty(reloadedPlayer.Perks);
		Assert.Equal(120, reloadedPlayer.Resources.Health);
		Assert.Equal(80, reloadedPlayer.Resources.Magicka);
		Assert.Equal(90, reloadedPlayer.Resources.Stamina);
	}

	[Fact]
	public void CreatePlayer_persists_inventory_equipment_and_gold()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		var sword = data.Items["test-sword"];
		var pelt = data.Items["wolf-pelt"];
		player.Gold = 17;
		player.Inventory.Add(sword, 1);
		player.Inventory.Remove(sword, 1);
		player.Equipment.Add(new EquippedItem(EquipmentSlot.Weapon, sword));
		player.Inventory.Add(pelt, 3);
		store.SavePlayer(account, player);

		var reloaded = new AccountStore(data);
		var reloadedAccount = reloaded.Login("hero", "secret1");
		var reloadedPlayer = Assert.Single(reloaded.GetPlayers(reloadedAccount));

		Assert.Equal(17, reloadedPlayer.Gold);
		Assert.Equal(20, reloadedPlayer.Inventory.Capacity);
		Assert.Equal(3, reloadedPlayer.Inventory.CountOf(data.Items["wolf-pelt"]));
		Assert.Same(data.Items["wolf-pelt"], reloadedPlayer.Inventory.Items[0].Item);
		var equipped = Assert.Single(reloadedPlayer.Equipment);
		Assert.Equal(EquipmentSlot.Weapon, equipped.Slot);
		Assert.Same(sword, equipped.Item);
	}

	[Fact]
	public void Load_reports_unknown_inventory_and_equipment_items()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		player.Inventory.Items.Add(new ItemStack(new ItemDefinition { Id = "missing-item" }, 1));
		player.Equipment.Add(new EquippedItem(EquipmentSlot.Weapon, new ItemDefinition { Id = "missing-sword", Slot = EquipmentSlot.Weapon }));
		var path = AccountPaths.GetPlayerFilePath(dataDirectory.Root, account.Name, player.Name);
		File.WriteAllText(path, JsonSerializer.Serialize(player, JsonDefaults.Options));

		var exception = Assert.Throws<GameDataLoadException>(() => new AccountStore(data));

		Assert.Contains(exception.Errors, error => error.Contains("unknown item 'missing-item'", StringComparison.Ordinal));
		Assert.Contains(exception.Errors, error => error.Contains("unknown equipped item 'missing-sword'", StringComparison.Ordinal));
	}

	[Fact]
	public void Load_reports_negative_perk_rank()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		player.Perks["weapon-mastery"] = new PlayerPerk(data.Perks["weapon-mastery"], -1);
		var path = AccountPaths.GetPlayerFilePath(dataDirectory.Root, account.Name, player.Name);
		File.WriteAllText(path, JsonSerializer.Serialize(player, JsonDefaults.Options));

		var exception = Assert.Throws<GameDataLoadException>(() => new AccountStore(data));

		var error = Assert.Single(exception.Errors);
		Assert.Contains("invalid perk progress", error);
	}

	[Fact]
	public void CreatePlayer_rejects_duplicate_names_across_accounts()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var store = new AccountStore(GameDataLoader.Load(dataDirectory.Root));
		var first = store.RegisterAccount("first", "secret1");
		var second = store.RegisterAccount("second", "secret2");
		store.CreatePlayer(first, "Hero");

		Assert.Throws<GameActionException>(() => store.CreatePlayer(second, "hero"));
	}

	[Theory]
	[InlineData("a")]
	[InlineData("bad name")]
	[InlineData("bad-name")]
	[InlineData("abcdefghijklmnopqrstu")]
	public void CreatePlayer_rejects_invalid_name(string name)
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var store = new AccountStore(GameDataLoader.Load(dataDirectory.Root));
		var account = store.RegisterAccount("hero", "secret1");

		Assert.Throws<GameActionException>(() => store.CreatePlayer(account, name));
	}

	[Fact]
	public void Load_returns_empty_store_when_accounts_directory_is_missing()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var store = new AccountStore(GameDataLoader.Load(dataDirectory.Root));

		Assert.Equal(0, store.AccountCount);
		Assert.Equal(0, store.PlayerCount);
	}

	[Fact]
	public void Load_reports_malformed_account_json()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var path = AccountPaths.GetAccountFilePath(dataDirectory.Root, "hero");
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, "{ bad json");

		var exception = Assert.Throws<GameDataLoadException>(
			() => new AccountStore(GameDataLoader.Load(dataDirectory.Root)));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("Accounts/h/hero/account.json: Invalid JSON:", error);
	}

	[Fact]
	public void Load_reports_malformed_player_json()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		_ = store.RegisterAccount("hero", "secret1");
		var path = AccountPaths.GetPlayerFilePath(dataDirectory.Root, "hero", "Rogue");
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, "{ bad json");

		var exception = Assert.Throws<GameDataLoadException>(() => new AccountStore(data));

		var error = Assert.Single(exception.Errors);
		Assert.StartsWith("Accounts/h/hero/rogue/player.json: Invalid JSON:", error);
	}

	[Fact]
	public void Load_reports_invalid_password_hash()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var path = AccountPaths.GetAccountFilePath(dataDirectory.Root, "hero");
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, """
			{
				"name": "hero",
				"passwordHash": "not-a-valid-hash",
				"createdAtUtc": "2026-01-01T00:00:00Z",
				"lastLoginAtUtc": null
			}
			""");

		var exception = Assert.Throws<GameDataLoadException>(
			() => new AccountStore(GameDataLoader.Load(dataDirectory.Root)));

		var error = Assert.Single(exception.Errors);
		Assert.Contains("invalid password hash", error);
	}

	[Fact]
	public void Load_reports_player_with_unknown_room()
	{
		using var dataDirectory = new TempDataDirectory();
		dataDirectory.WriteValidGame();
		var data = GameDataLoader.Load(dataDirectory.Root);
		var store = new AccountStore(data);
		var account = store.RegisterAccount("hero", "secret1");
		var player = store.CreatePlayer(account, "Adventurer");
		player.MoveTo(new Room { Id = 999 });
		var path = AccountPaths.GetPlayerFilePath(dataDirectory.Root, account.Name, player.Name);
		File.WriteAllText(path, JsonSerializer.Serialize(player, JsonDefaults.Options));

		var exception = Assert.Throws<GameDataLoadException>(() => new AccountStore(data));

		var error = Assert.Single(exception.Errors);
		Assert.Contains("current room 999 does not exist", error);
	}

	[Fact]
	public void PasswordHasher_hashes_are_salted_and_verifiable()
	{
		var first = PasswordHasher.Hash("secret1");
		var second = PasswordHasher.Hash("secret1");

		Assert.NotEqual(first, second);
		Assert.True(PasswordHasher.IsValid(first));
		Assert.True(PasswordHasher.Verify("secret1", first));
		Assert.False(PasswordHasher.Verify("wrong", first));
		Assert.False(PasswordHasher.IsValid("not-a-hash"));
	}
}
