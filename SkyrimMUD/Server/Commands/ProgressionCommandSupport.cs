using System.Globalization;
using SkyrimMUD.Gameplay;
using SkyrimMUD.Model;

namespace SkyrimMUD.Server.Commands;

internal static class ProgressionCommandSupport
{
	public static Player? RequirePlayer(CommandContext context)
	{
		if (context.Session.Player is { } player)
		{
			return player;
		}

		context.WriteLine("[red]You are not in the world.[/red]");
		return null;
	}

	public static SkillDefinition? FindSkill(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return null;
		}

		var query = input.Trim();
		var normalized = query.Replace(' ', '-');
		return GameContext.GameData.Skills.Values.FirstOrDefault(skill =>
			string.Equals(skill.Id, query, StringComparison.OrdinalIgnoreCase)
			|| string.Equals(skill.Id, normalized, StringComparison.OrdinalIgnoreCase)
			|| string.Equals(skill.Name, query, StringComparison.OrdinalIgnoreCase));
	}

	public static PerkDefinition? FindPerk(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return null;
		}

		var query = input.Trim();
		var normalized = query.Replace(' ', '-');
		return GameContext.GameData.Perks.Values.FirstOrDefault(perk =>
			string.Equals(perk.Id, query, StringComparison.OrdinalIgnoreCase)
			|| string.Equals(perk.Id, normalized, StringComparison.OrdinalIgnoreCase)
			|| string.Equals(perk.Name, query, StringComparison.OrdinalIgnoreCase));
	}

	public static bool TryParseAttribute(string input, out string attribute)
	{
		attribute = string.Empty;
		if (string.IsNullOrWhiteSpace(input))
		{
			return false;
		}

		switch (input.Trim().ToLowerInvariant())
		{
			case "health":
			case "hp":
				attribute = "health";
				return true;
			case "magicka":
			case "mp":
				attribute = "magicka";
				return true;
			case "stamina":
			case "sp":
				attribute = "stamina";
				return true;
			default:
				return false;
		}
	}

	public static string FormatNumber(double value)
	{
		return value.ToString("0.##", CultureInfo.InvariantCulture);
	}
}
