namespace SkyrimMUD.Model;

public sealed class PlayerResources
{
	private int _health;
	private int _magicka;
	private int _stamina;
	private double _healthFraction;
	private double _magickaFraction;
	private double _staminaFraction;

	public int Health
	{
		get => _health;
		set => _health = Math.Max(0, value);
	}

	public int Magicka
	{
		get => _magicka;
		set => _magicka = Math.Max(0, value);
	}

	public int Stamina
	{
		get => _stamina;
		set => _stamina = Math.Max(0, value);
	}

	public double HealthFraction
	{
		get => _healthFraction;
		private set => _healthFraction = value;
	}

	public double MagickaFraction
	{
		get => _magickaFraction;
		private set => _magickaFraction = value;
	}

	public double StaminaFraction
	{
		get => _staminaFraction;
		private set => _staminaFraction = value;
	}

	public void RestoreAll(int maxHealth, int maxMagicka, int maxStamina)
	{
		_health = Math.Max(0, maxHealth);
		_magicka = Math.Max(0, maxMagicka);
		_stamina = Math.Max(0, maxStamina);
		HealthFraction = 0d;
		MagickaFraction = 0d;
		StaminaFraction = 0d;
	}

	public void ClampToMaximum(CharacterStats stats)
	{
		ArgumentNullException.ThrowIfNull(stats);
		_health = Math.Min(_health, stats.MaxHealth);
		_magicka = Math.Min(_magicka, stats.MaxMagicka);
		_stamina = Math.Min(_stamina, stats.MaxStamina);

		if (_health >= stats.MaxHealth)
		{
			HealthFraction = 0d;
		}

		if (_magicka >= stats.MaxMagicka)
		{
			MagickaFraction = 0d;
		}

		if (_stamina >= stats.MaxStamina)
		{
			StaminaFraction = 0d;
		}
	}

	public void Regenerate(CharacterStats stats, TimeSpan elapsed)
	{
		ArgumentNullException.ThrowIfNull(stats);
		if (elapsed < TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException(nameof(elapsed));
		}

		ClampToMaximum(stats);
		var seconds = elapsed.TotalSeconds;
		if (seconds <= 0d)
		{
			return;
		}

		Advance(
			ref _health,
			ref _healthFraction,
			stats.MaxHealth,
			stats.MaxHealth * stats.HealthRegenerationPercentPerMinute / 100d / 60d * seconds);
		Advance(
			ref _magicka,
			ref _magickaFraction,
			stats.MaxMagicka,
			stats.MaxMagicka * stats.MagickaRegenerationPercentPerMinute / 100d / 60d * seconds);
		Advance(
			ref _stamina,
			ref _staminaFraction,
			stats.MaxStamina,
			stats.MaxStamina * stats.StaminaRegenerationPercentPerMinute / 100d / 60d * seconds);
	}

	private static void Advance(ref int value, ref double fraction, int max, double amount)
	{
		if (value >= max)
		{
			value = Math.Min(value, max);
			fraction = 0d;
			return;
		}

		if (amount <= 0d)
		{
			return;
		}

		fraction += amount;
		if (fraction < 1d)
		{
			return;
		}

		var whole = Math.Floor(fraction);
		var updated = value + whole;
		if (updated >= max)
		{
			value = max;
			fraction = 0d;
			return;
		}

		value = (int)updated;
		fraction -= whole;
	}
}
