using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.World;

namespace SkyrimMUD.Data;

public sealed class ExitsJsonConverter : JsonConverter<Dictionary<Direction, Room>>
{
	private static readonly string ValidDirections = string.Join(", ", Directions.All.Select(Directions.ToKey));

	public override Dictionary<Direction, Room>? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return null;
		}

		if (reader.TokenType != JsonTokenType.StartObject)
		{
			throw new JsonException("Exits must be an object when present.");
		}

		var exits = new Dictionary<Direction, Room>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndObject)
			{
				return exits;
			}

			if (reader.TokenType != JsonTokenType.PropertyName)
			{
				throw new JsonException("Expected an exit direction property.");
			}

			var directionName = reader.GetString();
			if (directionName is null || !Directions.TryParse(directionName, out var direction))
			{
				throw new JsonException(
					$"Exit '{directionName}' has an unknown direction. Valid directions are {ValidDirections}.");
			}

			if (!reader.Read())
			{
				throw new JsonException("Unexpected end of exits object.");
			}

			if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var targetRoomId))
			{
				throw new JsonException($"Exit '{directionName}' destination must be a room id.");
			}

			if (!exits.TryAdd(direction, new Room { Id = targetRoomId }))
			{
				throw new JsonException($"Duplicate exit direction '{directionName}'.");
			}
		}

		throw new JsonException("Unexpected end of exits object.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		Dictionary<Direction, Room> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		foreach (var (direction, target) in value)
		{
			writer.WritePropertyName(Directions.ToKey(direction));
			writer.WriteNumberValue(target.Id);
		}

		writer.WriteEndObject();
	}
}
