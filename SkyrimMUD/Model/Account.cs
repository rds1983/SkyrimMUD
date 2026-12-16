using SkyrimMUD.Data;

namespace SkyrimMUD.Model;

public sealed class Account
{
	public string Name { get; set; } = string.Empty;

	public string PasswordHash { get; set; } = string.Empty;

	public DateTime CreatedAtUtc { get; set; }

	public DateTime? LastLoginAtUtc { get; set; }

	public void SetPassword(string password)
	{
		PasswordHash = PasswordHasher.Hash(password);
	}

	public bool VerifyPassword(string password)
	{
		return PasswordHasher.Verify(password, PasswordHash);
	}

	public void Validate()
	{
		Name = NameRules.Normalize(Name);
		if (!NameRules.IsValidAccountName(Name))
		{
			throw new GameActionException(
				$"Invalid account name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits, starting with a letter.");
		}

		if (!PasswordHasher.IsValid(PasswordHash))
		{
			throw new GameActionException($"Account '{Name}' has an invalid password hash.");
		}
	}
}
