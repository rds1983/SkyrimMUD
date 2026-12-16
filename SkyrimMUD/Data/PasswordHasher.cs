using System.Security.Cryptography;

namespace SkyrimMUD.Data;

public static class PasswordHasher
{
	private const string Prefix = "pbkdf2-sha256";
	private const int SaltSize = 16;
	private const int HashSize = 32;
	private const int DefaultIterations = 100_000;

	public static string Hash(string password)
	{
		ArgumentNullException.ThrowIfNull(password);

		var salt = RandomNumberGenerator.GetBytes(SaltSize);
		var hash = Rfc2898DeriveBytes.Pbkdf2(
			password,
			salt,
			DefaultIterations,
			HashAlgorithmName.SHA256,
			HashSize);

		return $"{Prefix}${DefaultIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
	}

	public static bool Verify(string password, string? storedHash)
	{
		ArgumentNullException.ThrowIfNull(password);

		if (!TryParse(storedHash, out var iterations, out var salt, out var expected))
		{
			return false;
		}

		var actual = Rfc2898DeriveBytes.Pbkdf2(
			password,
			salt,
			iterations,
			HashAlgorithmName.SHA256,
			expected.Length);

		return CryptographicOperations.FixedTimeEquals(actual, expected);
	}

	public static bool IsValid(string? storedHash)
	{
		return TryParse(storedHash, out _, out _, out _);
	}

	private static bool TryParse(
		string? storedHash,
		out int iterations,
		out byte[] salt,
		out byte[] hash)
	{
		iterations = 0;
		salt = Array.Empty<byte>();
		hash = Array.Empty<byte>();

		if (string.IsNullOrEmpty(storedHash))
		{
			return false;
		}

		var parts = storedHash.Split('$');
		if (parts.Length != 4 || parts[0] != Prefix)
		{
			return false;
		}

		if (!int.TryParse(parts[1], out iterations) || iterations <= 0)
		{
			return false;
		}

		try
		{
			salt = Convert.FromBase64String(parts[2]);
			hash = Convert.FromBase64String(parts[3]);
		}
		catch (FormatException)
		{
			return false;
		}

		return salt.Length > 0 && hash.Length > 0;
	}
}
