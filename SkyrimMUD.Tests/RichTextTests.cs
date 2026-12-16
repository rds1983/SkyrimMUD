using SkyrimMUD.Console;

namespace SkyrimMUD.Tests;

public class RichTextTests
{
	[Fact]
	public void Render_strips_known_tags_when_color_is_unsupported()
	{
		var text = RichText.Render("[red]hello[/red]", supportsColor: false);

		Assert.Equal("hello", text);
	}

	[Fact]
	public void Render_adds_ansi_when_color_is_supported()
	{
		var text = RichText.Render("[red]hello[/red]", supportsColor: true);

		Assert.Contains(Ansi.Red, text);
		Assert.Contains("hello", text);
		Assert.DoesNotContain("[red]", text);
	}

	[Fact]
	public void Render_leaves_unknown_tags_alone()
	{
		var text = RichText.Render("[nope]hi[/nope]", supportsColor: true);

		Assert.Contains("[nope]", text);
		Assert.Contains("hi", text);
	}

	[Fact]
	public void Render_handles_nested_styles()
	{
		var text = RichText.Render("[red]a[bold]b[/bold]c[/red]", supportsColor: true);

		Assert.Contains(Ansi.Red, text);
		Assert.Contains(Ansi.Bold, text);
		Assert.DoesNotContain("[red]", text);
		Assert.DoesNotContain("[bold]", text);
		Assert.Equal("abc", RichText.Render("[red]a[bold]b[/bold]c[/red]", supportsColor: false));
	}
}
