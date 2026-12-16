namespace SkyrimMUD.Configuration;

public sealed class GameConfig
{
	public required string GameName { get; init; }

	public required ServerConfig Server { get; init; }
}

public sealed class ServerConfig
{
	public required string Host { get; init; }

	public required int Port { get; init; }
}
