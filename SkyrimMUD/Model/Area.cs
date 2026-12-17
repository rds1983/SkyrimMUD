using System.Text.Json.Serialization;

namespace SkyrimMUD.Model;

public sealed class Area
{
	public required string Id { get; init; }

	public required string Name { get; init; }

	public required RoomIdRange RoomIdRange { get; init; }

	public int RepopPeriodSeconds { get; set; } = 300;

	public required List<Room> Rooms { get; init; }

	[JsonIgnore]
	public DateTimeOffset? LastRespawn { get; set; }

	[JsonIgnore]
	public TimeSpan RepopPeriod => TimeSpan.FromSeconds(RepopPeriodSeconds);
}
