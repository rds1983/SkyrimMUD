using System.Text.Json;
using System.Text.Json.Serialization;
using SkyrimMUD.Model;

namespace SkyrimMUD.Data;

public sealed class MobileSpawnsJsonConverter : JsonConverter<List<MobileSpawnSlot>>
{
	public override List<MobileSpawnSlot> Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
		{
			return [];
		}

		if (reader.TokenType != JsonTokenType.StartArray)
		{
			throw new JsonException("mobileSpawns must be an array of mobile ids.");
		}

		var slots = new List<MobileSpawnSlot>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
			{
				return slots;
			}

			if (reader.TokenType != JsonTokenType.String)
			{
				throw new JsonException("mobileSpawns entries must be mobile id strings.");
			}

			var mobileId = reader.GetString();
			if (string.IsNullOrWhiteSpace(mobileId))
			{
				throw new JsonException("mobileSpawns entries must not be blank.");
			}

			slots.Add(new MobileSpawnSlot { Mobile = new MobileDefinition { Id = mobileId } });
		}

		throw new JsonException("Unexpected end of mobileSpawns array.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		List<MobileSpawnSlot> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var slot in value)
		{
			writer.WriteStringValue(slot.Mobile?.Id ?? string.Empty);
		}

		writer.WriteEndArray();
	}
}
