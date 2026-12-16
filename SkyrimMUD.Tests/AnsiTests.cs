using SkyrimMUD.Console;

namespace SkyrimMUD.Tests;

public class AnsiTests
{
	[Fact]
	public void Wrap_adds_color_and_reset()
	{
		var wrapped = Ansi.Wrap("hello", Ansi.Red);

		Assert.StartsWith(Ansi.Red, wrapped);
		Assert.EndsWith(Ansi.Reset, wrapped);
		Assert.Contains("hello", wrapped);
		Assert.Equal("hello", Ansi.Strip(wrapped));
	}

	[Fact]
	public void Wrap_with_color_disabled_returns_plain_text()
	{
		Assert.Equal("hello", Ansi.Wrap("hello", Ansi.Red, false));
	}

	[Fact]
	public void Strip_removes_nested_ansi_sequences()
	{
		var text = Ansi.Wrap("Hello ", Ansi.BoldCyan) + Ansi.Wrap("world", Ansi.Cyan);

		Assert.Equal("Hello world", Ansi.Strip(text));
	}
}
