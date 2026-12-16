using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.World;

namespace SkyrimMUD.Data;

public sealed class RoomRefConverter : JsonConverter<Room>
{
	public override Room? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var id))
		{
			throw new JsonException("Room reference must be an integer room id.");
		}

		return new Room { Id = id };
	}

	public override void Write(Utf8JsonWriter writer, Room value, JsonSerializerOptions options)
	{
		writer.WriteNumberValue(value.Id);
	}
}
