namespace SkyrimMUD.Model;

public static class NameRules
{
	public const int MinLength = 2;
	public const int MaxLength = 20;

	public static string Normalize(string? name)
	{
		return name?.Trim() ?? string.Empty;
	}

	public static bool IsValid(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return false;
		}

		var trimmed = name.Trim();
		return trimmed.Length is >= MinLength and <= MaxLength
			&& trimmed.All(char.IsAsciiLetterOrDigit);
	}

	public static bool IsValidAccountName(string? name)
	{
		return IsValid(name) && char.IsAsciiLetter(name!.Trim()[0]);
	}
}
