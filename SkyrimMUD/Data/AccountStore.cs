using System.Text.Json;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Data;

public sealed class AccountStore
{
	private readonly string _dataDirectory;
	private readonly IReadOnlyDictionary<int, Room> _rooms;
	private readonly int _startRoomId;
	private readonly ProgressionRules _progressionRules;
	private readonly CharacterRules _characterRules;
	private readonly IReadOnlyDictionary<string, SkillDefinition> _skills;
	private readonly IReadOnlyDictionary<string, PerkDefinition> _perks;
	private readonly IReadOnlyDictionary<string, ItemDefinition> _items;
	private readonly Dictionary<string, Account> _accounts = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Player> _players = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, List<Player>> _playersByAccount = new(StringComparer.OrdinalIgnoreCase);

	public AccountStore(GameData data)
	{
		ArgumentNullException.ThrowIfNull(data);

		_dataDirectory = data.DataDirectory;
		_rooms = data.Rooms;
		_startRoomId = data.Config.StartRoom.Id;
		_progressionRules = data.ProgressionRules;
		_characterRules = data.CharacterRules;
		_skills = data.Skills;
		_perks = data.Perks;
		_items = data.Items;
		Load();
	}

	public int AccountCount => _accounts.Count;

	public int PlayerCount => _players.Count;

	public Account? FindAccount(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}

		return _accounts.GetValueOrDefault(NameRules.Normalize(name));
	}

	public Player? FindPlayer(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}

		return _players.GetValueOrDefault(NameRules.Normalize(name));
	}

	public IReadOnlyList<Player> GetPlayers(Account account)
	{
		ArgumentNullException.ThrowIfNull(account);

		if (!_playersByAccount.TryGetValue(account.Name, out var players))
		{
			return Array.Empty<Player>();
		}

		return players
			.OrderBy(player => player.Name, StringComparer.OrdinalIgnoreCase)
			.ToArray();
	}

	public Account RegisterAccount(string name, string password)
	{
		var normalized = NameRules.Normalize(name);
		if (!NameRules.IsValidAccountName(normalized))
		{
			throw new GameActionException(
				$"Invalid account name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits, starting with a letter.");
		}

		if (!PasswordRules.IsValid(password))
		{
			throw new GameActionException(
				$"Invalid password. Use {PasswordRules.MinLength}-{PasswordRules.MaxLength} characters.");
		}

		if (_accounts.ContainsKey(normalized))
		{
			throw new GameActionException($"Account '{normalized}' already exists.");
		}

		var account = new Account
		{
			Name = normalized,
			CreatedAtUtc = DateTime.UtcNow
		};
		account.SetPassword(password);
		SaveAccount(account);

		_accounts.Add(account.Name, account);
		_playersByAccount[account.Name] = [];
		return account;
	}

	public Account Login(string name, string password)
	{
		if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(password))
		{
			throw new GameActionException("Invalid account name or password.");
		}

		var normalized = NameRules.Normalize(name);
		if (!_accounts.TryGetValue(normalized, out var account) || !account.VerifyPassword(password))
		{
			throw new GameActionException("Invalid account name or password.");
		}

		account.LastLoginAtUtc = DateTime.UtcNow;
		SaveAccount(account);
		return account;
	}

	public Player CreatePlayer(Account account, string name)
	{
		ArgumentNullException.ThrowIfNull(account);

		var normalized = NameRules.Normalize(name);
		if (!NameRules.IsValid(normalized))
		{
			throw new GameActionException(
				$"Invalid character name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");
		}

		if (_players.ContainsKey(normalized))
		{
			throw new GameActionException($"A character named '{normalized}' already exists.");
		}

		var player = new Player
		{
			Name = normalized,
			CreatedAtUtc = DateTime.UtcNow,
			CharacterLevel = _progressionRules.Leveling.StartingLevel,
			Account = account,
			Inventory = new Inventory { Capacity = _characterRules.Inventory.Capacity }
		};
		player.MoveTo(_rooms[_startRoomId]);
		RestoreResources(player);
		SavePlayer(account, player);

		_players.Add(player.Name, player);
		if (!_playersByAccount.TryGetValue(account.Name, out var players))
		{
			players = [];
			_playersByAccount[account.Name] = players;
		}

		players.Add(player);
		return player;
	}

	public void SaveAccount(Account account)
	{
		ArgumentNullException.ThrowIfNull(account);
		account.Validate();

		var path = AccountPaths.GetAccountFilePath(_dataDirectory, account.Name);
		WriteJson(path, account, $"Could not save account '{account.Name}'");
	}

	public void SavePlayer(Account account, Player player)
	{
		ArgumentNullException.ThrowIfNull(account);
		ArgumentNullException.ThrowIfNull(player);
		player.Validate();

		var roomId = player.CurrentRoom?.Id ?? 0;
		if (!_rooms.ContainsKey(roomId))
		{
			throw new GameActionException($"Character '{player.Name}' room {roomId} does not exist.");
		}

		player.Account = account;
		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, account.Name, player.Name);
		WriteJson(path, player, $"Could not save character '{player.Name}'");
	}

	private void Load()
	{
		var accountsRoot = AccountPaths.GetAccountsRoot(_dataDirectory);
		if (!Directory.Exists(accountsRoot))
		{
			return;
		}

		var errors = new List<string>();
		IReadOnlyList<string> accountFiles;
		try
		{
			accountFiles = Directory
				.EnumerateFiles(accountsRoot, AccountPaths.AccountFileName, SearchOption.AllDirectories)
				.OrderBy(path => path, StringComparer.Ordinal)
				.ToArray();
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			throw new GameDataLoadException([$"Accounts directory could not be read: {exception.Message}"]);
		}

		foreach (var accountFile in accountFiles)
		{
			var displayPath = ToDisplayPath(accountFile);
			var account = Deserialize<Account>(accountFile, displayPath, errors);
			if (account is null)
			{
				continue;
			}

			try
			{
				account.Validate();
			}
			catch (GameActionException exception)
			{
				errors.Add($"{displayPath}: {exception.Message}");
				continue;
			}

			if (!_accounts.TryAdd(account.Name, account))
			{
				errors.Add($"{displayPath}: duplicate account name '{account.Name}'.");
				continue;
			}

			_playersByAccount[account.Name] = [];
			var accountDirectory = Path.GetDirectoryName(accountFile)!;
			foreach (var playerFile in Directory
				.EnumerateFiles(accountDirectory, AccountPaths.PlayerFileName, SearchOption.AllDirectories)
				.OrderBy(path => path, StringComparer.Ordinal))
			{
				var playerPath = ToDisplayPath(playerFile);
				var player = Deserialize<Player>(playerFile, playerPath, errors);
				if (player is null)
				{
					continue;
				}

				if (!ResolvePlayerProgressionReferences(player, playerPath, errors))
				{
					continue;
				}

				if (!ResolvePlayerItemReferences(player, playerPath, errors))
				{
					continue;
				}

				if (player.Inventory is not null)
				{
					player.Inventory.Capacity = _characterRules.Inventory.Capacity;
				}

				try
				{
					player.Validate();
				}
				catch (GameActionException exception)
				{
					errors.Add($"{playerPath}: {exception.Message}");
					continue;
				}

				var roomId = player.CurrentRoom?.Id ?? 0;
				if (!_rooms.TryGetValue(roomId, out var playerRoom))
				{
					errors.Add($"{playerPath}: current room {roomId} does not exist.");
					continue;
				}

				player.MoveTo(playerRoom);

				try
				{
					RestoreResources(player);
				}
				catch (GameActionException exception)
				{
					errors.Add($"{playerPath}: {exception.Message}");
					continue;
				}

				if (!_players.TryAdd(player.Name, player))
				{
					errors.Add($"{playerPath}: duplicate character name '{player.Name}'.");
					continue;
				}

				player.Account = account;
				_playersByAccount[account.Name].Add(player);
			}
		}

		if (errors.Count > 0)
		{
			throw new GameDataLoadException(errors);
		}
	}

	private void RestoreResources(Player player)
	{
		var stats = CharacterStatsCalculator.Derive(_characterRules, player);
		player.Resources.RestoreAll(stats.MaxHealth, stats.MaxMagicka, stats.MaxStamina);
	}

	private bool ResolvePlayerProgressionReferences(
		Player player,
		string displayPath,
		List<string> errors)
	{
		var valid = true;
		if (player.Skills is not null)
		{
			foreach (var (skillId, entry) in player.Skills)
			{
				if (entry is null)
				{
					errors.Add($"{displayPath}: skill '{skillId}' entry is missing.");
					valid = false;
					continue;
				}

				if (!_skills.TryGetValue(skillId, out var skill))
				{
					errors.Add($"{displayPath}: unknown skill '{skillId}'.");
					valid = false;
					continue;
				}

				entry.Skill = skill;
			}
		}

		if (player.Perks is not null)
		{
			foreach (var (perkId, entry) in player.Perks)
			{
				if (entry is null)
				{
					errors.Add($"{displayPath}: perk '{perkId}' entry is missing.");
					valid = false;
					continue;
				}

				if (!_perks.TryGetValue(perkId, out var perk))
				{
					errors.Add($"{displayPath}: unknown perk '{perkId}'.");
					valid = false;
					continue;
				}

				entry.Perk = perk;
			}
		}

		return valid;
	}

	private bool ResolvePlayerItemReferences(
		Player player,
		string displayPath,
		List<string> errors)
	{
		var valid = true;
		if (player.Inventory is null)
		{
			errors.Add($"{displayPath}: inventory is invalid.");
			valid = false;
		}
		else if (player.Inventory.Items is null)
		{
			errors.Add($"{displayPath}: inventory items are invalid.");
			valid = false;
		}
		else
		{
			foreach (var stack in player.Inventory.Items)
			{
				if (stack is null || stack.Item is null || string.IsNullOrWhiteSpace(stack.Item.Id))
				{
					errors.Add($"{displayPath}: inventory contains an invalid item stack.");
					valid = false;
					continue;
				}

				if (!_items.TryGetValue(stack.Item.Id, out var item))
				{
					errors.Add($"{displayPath}: unknown item '{stack.Item.Id}'.");
					valid = false;
					continue;
				}

				stack.Item = item;
			}
		}

		if (player.Equipment is null)
		{
			errors.Add($"{displayPath}: equipment is invalid.");
			valid = false;
		}
		else
		{
			foreach (var equipped in player.Equipment)
			{
				if (equipped is null
					|| !Enum.IsDefined(equipped.Slot)
					|| equipped.Item is null
					|| string.IsNullOrWhiteSpace(equipped.Item.Id))
				{
					errors.Add($"{displayPath}: equipment contains an invalid entry.");
					valid = false;
					continue;
				}

				if (!_items.TryGetValue(equipped.Item.Id, out var item))
				{
					errors.Add($"{displayPath}: unknown equipped item '{equipped.Item.Id}'.");
					valid = false;
					continue;
				}

				equipped.Item = item;
			}
		}

		return valid;
	}

	private T? Deserialize<T>(string path, string displayPath, List<string> errors)
	{
		string json;
		try
		{
			json = File.ReadAllText(path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			errors.Add($"{displayPath}: Could not read file: {exception.Message}");
			return default;
		}

		try
		{
			var value = JsonSerializer.Deserialize<T>(json, JsonDefaults.Options);
			if (value is null)
			{
				errors.Add($"{displayPath}: Expected a JSON object.");
			}

			return value;
		}
		catch (JsonException exception)
		{
			errors.Add($"{displayPath}: Invalid JSON: {exception.Message}");
			return default;
		}
	}

	private void WriteJson<T>(string path, T value, string errorPrefix)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, JsonSerializer.Serialize(value, JsonDefaults.Options));
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			throw new GameActionException($"{errorPrefix}: {exception.Message}");
		}
	}

	private string ToDisplayPath(string path)
	{
		return Path.GetRelativePath(_dataDirectory, path).Replace('\\', '/');
	}
}
