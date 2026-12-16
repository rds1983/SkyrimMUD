namespace SkyrimMUD.Model;

public static class PasswordRules
{
	public const int MinLength = 4;
	public const int MaxLength = 128;

	public static bool IsValid(string? password)
	{
		return !string.IsNullOrEmpty(password) && password.Length is >= MinLength and <= MaxLength;
	}
}
