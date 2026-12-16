using System.Net;
using SkyrimMUD.Server;

namespace SkyrimMUD.Tests;

public class ServerBindingTests
{
	[Fact]
	public void ResolveAddress_localhost_returns_loopback()
	{
		Assert.Equal(IPAddress.Loopback, ServerBinding.ResolveAddress("localhost"));
		Assert.Equal(IPAddress.Loopback, ServerBinding.ResolveAddress("LOCALHOST"));
	}

	[Theory]
	[InlineData("127.0.0.1")]
	[InlineData("0.0.0.0")]
	[InlineData("::1")]
	public void ResolveAddress_parses_ip_literals(string host)
	{
		Assert.Equal(IPAddress.Parse(host), ServerBinding.ResolveAddress(host));
	}

	[Fact]
	public void ResolveAddress_rejects_unknown_host()
	{
		var exception = Assert.Throws<InvalidOperationException>(() => ServerBinding.ResolveAddress("not a host"));
		Assert.Contains("must be an IP address or 'localhost'", exception.Message, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData(" ")]
	public void ResolveAddress_rejects_blank_host(string? host)
	{
		Assert.ThrowsAny<ArgumentException>(() => ServerBinding.ResolveAddress(host!));
	}
}
