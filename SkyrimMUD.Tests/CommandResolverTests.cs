using SkyrimMUD.Server.Commands;

namespace SkyrimMUD.Tests;

public class CommandResolverTests
{
	[Fact]
	public void Resolve_exact_alias_wins()
	{
		var result = CommandResolver.Resolve(Commands(), "s");
		Assert.IsType<MoveCommand>(result.Command);

		result = CommandResolver.Resolve(Commands(), "l");
		Assert.IsType<LookCommand>(result.Command);
	}

	[Theory]
	[InlineData("no")]
	[InlineData("nor")]
	[InlineData("nort")]
	[InlineData("sou")]
	[InlineData("eas")]
	[InlineData("wes")]
	[InlineData("up")]
	[InlineData("down")]
	public void Resolve_shortened_direction_commands(string word)
	{
		var result = CommandResolver.Resolve(Commands(), word);
		Assert.IsType<MoveCommand>(result.Command);
	}

	[Theory]
	[InlineData("lo", typeof(LookCommand))]
	[InlineData("loo", typeof(LookCommand))]
	[InlineData("sa", typeof(SayCommand))]
	[InlineData("say", typeof(SayCommand))]
	public void Resolve_shortened_other_commands(string word, Type expected)
	{
		var result = CommandResolver.Resolve(Commands(), word);
		Assert.NotNull(result.Command);
		Assert.IsType(expected, result.Command);
	}

	[Fact]
	public void Resolve_reports_ambiguity()
	{
		var commands = new List<BaseCommand>
		{
			new AlphaCommand(),
			new AlbumCommand()
		};

		var result = CommandResolver.Resolve(commands, "al");

		Assert.Null(result.Command);
		Assert.True(result.IsAmbiguous);
		Assert.Equal(2, result.Ambiguous.Count);
	}

	[Fact]
	public void Resolve_unknown_when_no_match()
	{
		var result = CommandResolver.Resolve(Commands(), "zzz");

		Assert.Null(result.Command);
		Assert.False(result.IsAmbiguous);
	}

	[Fact]
	public void Resolve_exact_only_command_is_not_shortened()
	{
		var commands = new List<BaseCommand> { new QuitCommand() };

		Assert.IsType<QuitCommand>(CommandResolver.Resolve(commands, "quit").Command);
		Assert.IsType<QuitCommand>(CommandResolver.Resolve(commands, "logout").Command);
		Assert.Null(CommandResolver.Resolve(commands, "qui").Command);
		Assert.Null(CommandResolver.Resolve(commands, "q").Command);
	}

	[Fact]
	public void Exact_only_prefix_matches_finds_shortened_exact_only_commands()
	{
		var commands = new List<BaseCommand> { new QuitCommand(), new LookCommand() };

		var matches = CommandResolver.ExactOnlyPrefixMatches(commands, "qui");
		Assert.Single(matches);
		Assert.IsType<QuitCommand>(matches[0]);
		Assert.Empty(CommandResolver.ExactOnlyPrefixMatches(commands, "loo"));
	}

	private static IReadOnlyList<BaseCommand> Commands()
	{
		return new List<BaseCommand>
		{
			new LookCommand(),
			new MoveCommand(),
			new SayCommand(),
			new QuitCommand()
		};
	}

	private sealed class AlphaCommand : BaseCommand
	{
		public override IReadOnlyCollection<string> Names { get; } = ["alpha"];

		public override string Usage => "alpha";

		public override string Description => "alpha";

		protected override void ExecuteCore(CommandContext context)
		{
		}
	}

	private sealed class AlbumCommand : BaseCommand
	{
		public override IReadOnlyCollection<string> Names { get; } = ["album"];

		public override string Usage => "album";

		public override string Description => "album";

		protected override void ExecuteCore(CommandContext context)
		{
		}
	}
}
