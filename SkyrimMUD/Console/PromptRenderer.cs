using SkyrimMUD.Model;

namespace SkyrimMUD.Console;

internal static class PromptRenderer
{
	public static string Render(CharacterStats stats, bool supportsColor, int? targetHealthPercent = null)
	{
		ArgumentNullException.ThrowIfNull(stats);
		return Render(
			stats.MaxHealth,
			stats.MaxHealth,
			stats.MaxMagicka,
			stats.MaxMagicka,
			stats.MaxStamina,
			stats.MaxStamina,
			supportsColor,
			targetHealthPercent);
	}

	public static string Render(
		int currentHealth,
		int maxHealth,
		int currentMagicka,
		int maxMagicka,
		int currentStamina,
		int maxStamina,
		bool supportsColor,
		int? targetHealthPercent = null)
	{
		string Paint(string text, string color) => supportsColor ? Ansi.Wrap(text, color) : text;

		string Stat(int value, int max, string unit) =>
			Paint(value.ToString(), ColorFor(value, max)) + Paint(unit, Ansi.White);

		var parts = new List<string>
		{
			Stat(currentHealth, maxHealth, "hp"),
			Stat(currentMagicka, maxMagicka, "ma"),
			Stat(currentStamina, maxStamina, "st")
		};

		if (targetHealthPercent is { } targetPercent)
		{
			parts.Add(Stat(Math.Clamp(targetPercent, 0, 100), 100, "%"));
		}

		parts.Add(Paint("->", Ansi.Gray));
		return string.Join(' ', parts);
	}

	private static string ColorFor(int value, int max)
	{
		var fraction = max <= 0 ? 1.0 : (double)value / max;
		return fraction switch
		{
			< 0.25 => Ansi.Red,
			< 0.50 => Ansi.Yellow,
			< 0.75 => Ansi.BoldYellow,
			_ => Ansi.Green
		};
	}
}
