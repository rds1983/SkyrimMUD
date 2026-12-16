using System.Text.Json.Serialization;
using SkyrimMUD.Data;
using SkyrimMUD.Model;
using SkyrimMUD.World;

namespace SkyrimMUD.Configuration;

public sealed class GameConfig
{
	public required string GameName { get; init; }

	[JsonPropertyName("startRoomId")]
	[JsonConverter(typeof(RoomRefConverter))]
	public required Room StartRoom { get; set; }

	[JsonPropertyName("defaultPlayer")]
	[JsonConverter(typeof(PlayerRefConverter))]
	public Player? DefaultPlayer { get; set; }

	public required ServerConfig Server { get; init; }
}

public sealed class ServerConfig
{
	public required string Host { get; init; }

	public required int Port { get; init; }

	public int MaxConnections { get; init; } = 100;

	public int MaxInputLength { get; init; } = 512;

	public int IdleTimeoutSeconds { get; init; } = 300;

	public int MaxCommandsPerSecond { get; init; } = 20;
}
