namespace SkyrimMUD.Server.Commands;

internal static class CommandResolver
{
	public readonly record struct Result(BaseCommand? Command, IReadOnlyList<BaseCommand> Ambiguous)
	{
		public bool IsAmbiguous => Ambiguous.Count > 1;
	}

	public static Result Resolve(IReadOnlyList<BaseCommand> commands, string word)
	{
		ArgumentNullException.ThrowIfNull(commands);

		if (string.IsNullOrEmpty(word))
		{
			return new Result(null, Array.Empty<BaseCommand>());
		}

		foreach (var command in commands)
		{
			if (command.Names.Any(name => string.Equals(name, word, StringComparison.OrdinalIgnoreCase)))
			{
				return new Result(command, Array.Empty<BaseCommand>());
			}
		}

		var matches = commands.Where(command => command.Matches(word)).ToList();
		return matches.Count == 1
			? new Result(matches[0], Array.Empty<BaseCommand>())
			: new Result(null, matches);
	}

	public static IReadOnlyList<BaseCommand> ExactOnlyPrefixMatches(
		IReadOnlyList<BaseCommand> commands,
		string word)
	{
		if (string.IsNullOrEmpty(word))
		{
			return Array.Empty<BaseCommand>();
		}

		return commands
			.Where(command => !command.AllowsPrefixMatch
				&& command.Names.Any(name => name.StartsWith(word, StringComparison.OrdinalIgnoreCase)))
			.ToList();
	}
}
