using System.Globalization;

namespace SkyrimMUD.Server.Commands;

internal static class ItemCommandSupport
{
	public static bool TryParseItemAndCount(
		string argument,
		bool defaultToAll,
		ItemQuery query)
	{
		query.Item = string.Empty;
		query.Count = 0;
		if (string.IsNullOrWhiteSpace(argument))
		{
			return false;
		}

		var trimmed = argument.Trim();
		var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var hasCount = false;
		var count = 0;
		var queryText = trimmed;
		if (parts.Length >= 2
			&& int.TryParse(parts[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
		{
			hasCount = true;
			count = parsed;
			queryText = string.Join(' ', parts[..^1]);
		}

		query.Item = queryText;
		query.Count = hasCount ? count : (defaultToAll ? 0 : 1);
		return queryText.Length > 0 && (!hasCount || count > 0);
	}

	public sealed class ItemQuery
	{
		public string Item { get; set; } = string.Empty;

		public int Count { get; set; }
	}
}
