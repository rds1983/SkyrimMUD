namespace SkyrimMUD.Data;

public static class AccountPaths
{
	public const string AccountsFolderName = "Accounts";
	public const string AccountFileName = "account.json";
	public const string PlayerFileName = "player.json";
	public const string LogsFolderName = "logs";

	public static string GetAccountsRoot(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		return Path.Combine(dataDirectory, AccountsFolderName);
	}

	public static string GetAccountDirectory(string dataDirectory, string accountName)
	{
		var normalizedAccount = NormalizeName(accountName, "account");
		var bucket = normalizedAccount[..1];
		return Path.Combine(GetAccountsRoot(dataDirectory), bucket, normalizedAccount);
	}

	public static string GetAccountFilePath(string dataDirectory, string accountName)
	{
		return Path.Combine(GetAccountDirectory(dataDirectory, accountName), AccountFileName);
	}

	public static string GetPlayerDirectory(string dataDirectory, string accountName, string playerName)
	{
		var normalizedPlayer = NormalizeName(playerName, "player");
		return Path.Combine(GetAccountDirectory(dataDirectory, accountName), normalizedPlayer);
	}

	public static string GetPlayerFilePath(string dataDirectory, string accountName, string playerName)
	{
		return Path.Combine(GetPlayerDirectory(dataDirectory, accountName, playerName), PlayerFileName);
	}

	public static string GetPlayerLogsDirectory(string dataDirectory, string accountName, string playerName)
	{
		return Path.Combine(GetPlayerDirectory(dataDirectory, accountName, playerName), LogsFolderName);
	}

	public static string GetPlayerLogFilePath(
		string dataDirectory,
		string accountName,
		string playerName,
		DateOnly date)
	{
		return Path.Combine(
			GetPlayerLogsDirectory(dataDirectory, accountName, playerName),
			$"{date:yyyy-MM-dd}.txt");
	}

	private static string NormalizeName(string name, string label)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);

		var trimmed = name.Trim();
		if (trimmed is "." or "..")
		{
			throw new ArgumentException($"Invalid {label} name '{name}'.", nameof(name));
		}

		if (trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
		{
			throw new ArgumentException($"Invalid {label} name '{name}'.", nameof(name));
		}

		return trimmed.ToLowerInvariant();
	}
}
