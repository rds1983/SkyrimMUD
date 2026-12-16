using System.Net;

namespace SkyrimMUD.Server;

public static class ServerBinding
{
	public static IPAddress ResolveAddress(string host)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(host);

		if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
		{
			return IPAddress.Loopback;
		}

		if (IPAddress.TryParse(host, out var address))
		{
			return address;
		}

		throw new InvalidOperationException($"Server host '{host}' must be an IP address or 'localhost'.");
	}
}
