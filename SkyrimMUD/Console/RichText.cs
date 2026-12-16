using System.Text;
using System.Text.RegularExpressions;

namespace SkyrimMUD.Console;

internal static class RichText
{
	private static readonly Regex TagPattern = new(
		@"\[(?<close>/)?(?<name>boldred|boldgreen|boldyellow|boldcyan|bold|red|green|yellow|blue|magenta|cyan|white|gray)\]",
		RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Dictionary<string, string> Styles = new(StringComparer.OrdinalIgnoreCase)
	{
		["red"] = Ansi.Red,
		["green"] = Ansi.Green,
		["yellow"] = Ansi.Yellow,
		["blue"] = Ansi.Blue,
		["magenta"] = Ansi.Magenta,
		["cyan"] = Ansi.Cyan,
		["white"] = Ansi.White,
		["gray"] = Ansi.Gray,
		["bold"] = Ansi.Bold,
		["boldred"] = Ansi.BoldRed,
		["boldgreen"] = Ansi.BoldGreen,
		["boldyellow"] = Ansi.BoldYellow,
		["boldcyan"] = Ansi.BoldCyan
	};

	public static string Render(string? text, bool supportsColor)
	{
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}

		var result = new StringBuilder(text.Length);
		var stack = new List<string>();
		var position = 0;

		foreach (Match match in TagPattern.Matches(text))
		{
			result.Append(text, position, match.Index - position);
			position = match.Index + match.Length;

			var name = match.Groups["name"].Value;
			if (!Styles.TryGetValue(name, out var style))
			{
				result.Append(match.Value);
				continue;
			}

			if (!supportsColor)
			{
				continue;
			}

			if (match.Groups["close"].Success)
			{
				var index = stack.FindLastIndex(entry => string.Equals(entry, name, StringComparison.OrdinalIgnoreCase));
				if (index < 0)
				{
					continue;
				}

				stack.RemoveRange(index, stack.Count - index);
			}
			else
			{
				stack.Add(name);
			}

			result.Append(Ansi.Reset);
			foreach (var activeStyle in stack)
			{
				result.Append(Styles[activeStyle]);
			}
		}

		result.Append(text, position, text.Length - position);
		if (supportsColor && stack.Count > 0)
		{
			result.Append(Ansi.Reset);
		}

		return result.ToString();
	}
}
